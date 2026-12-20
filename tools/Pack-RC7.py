"""Build the owner's RC7 pack offline. Python 3.12, standard library only.

Run this script from a checkout restored with RC6 inputs. The default paths
expect sibling PlayerSkills v5 and v6 checkouts with their private caches.
Only the frozen statistical release, v5.1 and the old evidence ledger are read.
No experiment, forecast or external repository is a build input.
"""
from argparse import ArgumentParser
from base64 import b64decode, b64encode
from collections import Counter, defaultdict
from gzip import GzipFile, decompress
from hashlib import file_digest, sha256
from io import BytesIO, TextIOWrapper
from pathlib import Path
from zipfile import ZipFile
import csv
import json

ROOT = Path(__file__).resolve().parents[1]
AS_OF = "|2026-08-01|3760|3623"
OLD = "PlayerSkills-v5/28-20/2" + AS_OF
NEW = "PlayerSkills-v6/24-17/3" + AS_OF
SKATERS = ("dribbling reception passing long_shot finishing net_front faceoff stick_check "
           "shot_block shootout hockey_sense positioning off_puck creativity teamwork "
           "concentration discipline speed acceleration agility balance strength endurance puck_battle").split()
GOALIES = ("g_hands g_pads g_stick g_behind_net g_rebound_control g_puck_freeze g_positioning "
           "g_post g_breakaway g_shootout g_shot_read g_pass_read g_concentration "
           "g_reaction g_lateral g_balance g_endurance").split()
ARCHIVE = "831558dbaf23f4700da4329c5caf06a882f6e87196130ff2bc0cf86ef8158fe0"
RC6 = "edcc8732b36bfc4daacc865f0c4c4472eeb225e562bcbd4b30bab264718475b5"
EVIDENCE = "d15a002a18fcedad61d9a9e85ebb6ccd0b25e8823ff9087ea833a177e0a308ee"
BASE = "0dbb0e7f3a7029822b6e9c272b14db4c77dda5bb50070b38d634b3294141e359"
FROZEN = {
    "Profiles6": "6877c1c3cceb8a715d2a720adbd91c15232c8102e3ff75bcc95d83668ef30061",
    "Ratings6": "43d7d4df4c755244a41502edb4c089d0326ac7fd38c0491adb2f48eca77bc845",
    "Skills6": "8d9e91956e288221e1d93fd263a665ad69e0be60a687b0cf5ada380b87640669",
    "Weights6": "e80baee648d8ea29c49132219944b53f7b34a87f3a0dd869dbe3499f998287d1",
    "Roles6": "f166c6645a95a103657715f473af94fe24998926f14ebeae1f4bc1fdc7c4bf73",
    "Physiology6": "b3a34b278a0c8acaf2dcfe3727b48ef736e436fbe29b2b4eb26121ea82535c6c",
    "MigrationFlags": "975dab46d97d3686434073ee317c448263573802ee4af173eb025ee2b40d515e",
}


def check(condition, message):
    if not condition:
        raise ValueError(message)


def verify(path, expected):
    with path.open("rb") as src:
        check(file_digest(src, "sha256").hexdigest() == expected, "Unexpected input: " + path.name)


def rows(path):
    with path.open(encoding="utf-8-sig") as src:
        for line in src:
            yield json.loads(line)


def indexed(records, key="rating_id"):
    result = {}
    for r in records:
        check(r[key] not in result, "Duplicate " + key)
        result[r[key]] = r
    return result


def frozen(folder):
    archive = folder / "outputs/skills6/HockeyOffice-PlayerSkills-v6.zip"
    verify(archive, ARCHIVE)
    paths = {name: folder / "local/tables" / (name + ".jsonl") for name in FROZEN}
    for name, path in paths.items():
        verify(path, FROZEN[name])
    with ZipFile(archive) as src:
        for name in ("Ratings6", "Roles6"):
            check(src.read(name + ".jsonl") == paths[name].read_bytes(), "Archive differs: " + name)
        for name in ("Profiles6", "Skills6", "Weights6"):
            with src.open("csv/" + name + ".csv") as data:
                table = csv.DictReader(TextIOWrapper(data, encoding="utf-8-sig", newline=""), delimiter=";")
                for released, local in zip(table, rows(paths[name]), strict=True):
                    check(released == {k: "" if v is None else str(v) for k, v in local.items()},
                          "CSV and JSONL differ: " + name)
    # Physiology6 and MigrationFlags are Parquet-only in the ZIP. Their private
    # JSONL files are pinned above and also checked field by field against RC6.
    return paths


def score(points, weights):
    # Half weights (D) are exact in this scale. Positive half ties round up.
    den = sum(weights.values())
    total = sum(v * points[key] for key, v in weights.items())
    return (200 * total + den) // (2 * den)


def bridge(position, order, points, grades, features, stats):
    """Pure mechanical conversion of the player's own integer v5.1 marks."""
    # The denominator gives the secondary share 1/d. No new observations.
    secondary = {
        "agility": ("coordination", 4 if position == "F" else 5),
        "reception": ("coordination", 6 if position == "F" else 9),
        "concentration": ("composure", 4),
        "g_concentration": ("g_composure", 4),
    }
    out = {}
    for k in order:
        if k == "g_hands":
            out[k] = (points["g_glove"] + points["g_blocker"] + 1) // 2
            continue
        out[k] = points[k]
        if k not in secondary:
            continue
        other, d = secondary[k]
        if features[k] & features[other]:
            stats["shared"] += 1
        elif grades[other] == "E" and grades[k] != "E":
            stats["weak"] += 1
        else:
            out[k] = ((d - 1) * points[k] + points[other] + d // 2) // d
    return out


def build(v5, v6):
    old_pack = ROOT / "artifacts/Skills343.gz"
    verify(old_pack, RC6)
    verify(v5 / "Evidence.jsonl", EVIDENCE)
    verify(v5 / "Profiles51.jsonl", BASE)
    source = decompress(old_pack.read_bytes()).decode("utf-8").splitlines()
    check(source[0] == OLD, "Wrong RC6 format")
    old_order = [x.split("|") for x in source[1:3]]
    old = [x.split("|") for x in source[3:]]
    before = indexed(rows(v5 / "Profiles51.jsonl"), "id")
    by_id = {r[0]: r for r in old}
    check(len(old) == len(by_id) == 3760 and by_id.keys() == before.keys(), "RC6 records")
    for r in old:
        main = by_id[r[2]]
        check(r[2:5] == main[2:5] and r[10:18] == main[10:18] and r[23:] == main[23:],
              "Inconsistent alias")
    paths = frozen(v6)
    ratings, profiles, flags, hidden = (indexed(rows(paths[name])) for name in
                                        ("Ratings6", "Profiles6", "MigrationFlags", "Physiology6"))
    check(len(ratings) == 2428 and ratings.keys() == profiles.keys() == flags.keys() == hidden.keys(),
          "Club coverage")
    clubs = {x["rating_id"]: x["id"] for x in before.values()
             if x["scope"] == "1" and x["status"] != "dated_UFA"}
    check(clubs == {rid: x["id"] for rid, x in ratings.items()}, "Roster identities")
    check(sum(rid != x["id"] for rid, x in ratings.items()) == 15, "Rating aliases")
    features = defaultdict(dict)
    for x in rows(v5 / "Evidence.jsonl"):
        if x["rating_id"] not in ratings:
            p = before[x["id"]]
            check(p["rating_id"] == x["rating_id"] and int(p[x["skill"]]) == x["v51"],
                  "Bridge evidence mismatch")
            features[x["id"]][x["skill"]] = set(x["features"].split(",")) - {""}
    grades6 = defaultdict(dict)
    for x in rows(paths["Skills6"]):
        rid, sk = x["rating_id"], x["skill"]
        check(sk not in grades6[rid] and x["v6"] == ratings[rid][sk], "Skill mismatch")
        grades6[rid][sk] = x["grade"]
    check(sum(map(len, grades6.values())) == 56501, "Marks")
    weights = {}
    for x in rows(paths["Weights6"]):
        terms = json.loads(x["new"])
        weights[x["role"]] = {k: int(2 * v) for k, v in terms.items()}
        check(sum(weights[x["role"]].values()) == x["den"] * 2, "Inexact weight")
    check([sum(weights[k].values()) for k in "FDG"] == [196, 196, 198], "Denominators")
    for x in rows(paths["Roles6"]):
        rid = x["rating_id"]
        points = {**ratings[rid], hidden[rid]["key"]: hidden[rid]["value"]}
        check(score(points, weights[x["role"]]) == x["score100"], "Role score")

    stats = Counter()
    prepared = {}
    for r in old:
        ident, league, rid, pos = r[:4]
        if rid in prepared:
            continue
        goalie = pos == "G"
        order = GOALIES if goalie else SKATERS
        rec = "g_recovery" if goalie else "recovery"
        points = dict(zip(old_order[goalie], b64decode(r[15], validate=True), strict=True))
        grades = dict(zip(old_order[goalie], r[10], strict=True))
        base, adjusted = int(r[12]), int(r[13])
        previous = int(r[11])
        if rid in ratings:
            kind = "v6"
            row, profile = ratings[rid], profiles[rid]
            assignment = by_id[row["id"]]
            check(assignment[1:4] == [row["league"], rid, row["position"]] and
                  row["id"] == profile["id"] and (profile["age"] or 0) == int(r[25]),
                  "Identity, position or age")
            check(row["overall100"] == profile["overall100"] and
                  row["overall"] == profile["overall"] == (row["overall100"] + 50) // 100 and
                  round(profile["overall51"] * 100) == previous, "Profile score")
            check(list(row)[10:] == order and list(grades6[rid]) == order, "Skill order")
            check(hidden[rid] == dict(rating_id=rid, key=rec, value=points[rec], grade=grades[rec]),
                  "Recovery")
            marks = {k: row[k] for k in order}
            evidence = "".join(grades6[rid][k] for k in order)
            current = row["overall100"]
            check(score(marks, weights[pos]) == current, "Ready rating")
            check(flags[rid] == dict(rating_id=rid, conflict51=int(previous * 10 > base),
                                     conflict6=int(current * 10 > base)), "Conflict flags")
        else:
            kind = "bridge"
            check(ident == rid and features[ident].keys() == points.keys(), "Bridge identity")
            marks = bridge(pos, order, points, grades, features[ident], stats)
            evidence = "".join(grades["g_glove" if k == "g_hands" else k] for k in order)
            current = score(marks, weights[pos])
            if before[ident]["scope"] == "1":
                stats["ufa"] += 1
                stats["ufa.base"] += int(current * 10 > base)
                stats["ufa.adjusted"] += int(current * 10 > adjusted)
        check(all(1 <= n <= 99 for n in marks.values()), "Out of range")
        stats[kind] += 1
        stats[kind + ".G"] += int(goalie)
        stats[kind + ".base"] += int(current * 10 > base)
        stats[kind + ".adjusted"] += int(current * 10 > adjusted)
        stats[kind + ".equal"] += int(current * 10 == adjusted)
        stats[kind + ".opened"] += int(previous * 10 >= adjusted > current * 10)
        stats[kind + ".closed"] += int(previous * 10 < adjusted <= current * 10)
        vector = b64encode(bytes(marks[k] for k in order)).decode("ascii")
        prepared[rid] = (evidence, str(current), vector, kind, str(points[rec]), grades[rec],
                         str(int(current * 10 > base)), str(previous))

    check(len(prepared) == 3623 and stats["v6"] == 2428 and stats["bridge"] == 1195 and
          stats["v6.G"] == 253 and stats["ufa"] == 14 and stats["v6.base"] == 458 and
          stats["v6.adjusted"] == 455 and stats["v6.equal"] == 14, "Pack totals")
    lines = [NEW, "|".join(SKATERS), "|".join(GOALIES)]
    for src in old:
        r = src.copy()
        rid = r[2]
        r[10], r[11], r[15], r[21], *tail = prepared[rid]
        r[16] = r[11]
        r.extend(tail)
        # Keep the separate hand on historical aliases, including those with
        # better archive coverage than the public club record. Never infer it.
        if rid in ratings and ratings[rid]["id"] == r[0]:
            side = ratings[rid]["catches" if r[3] == "G" else "shoots"]
            check(side in ("?", "L", "R") and r[7] in ("?", side), "Hand conflict")
            stats["additional_sides"] += int(r[7] != side)
            r[7] = side
        stats[r[21] + ".rows"] += 1
        stats[r[21] + ".flaggedRows"] += int(r[28])
        lines.append("|".join(r))
    raw = ("\n".join(lines) + "\n").encode("utf-8")
    buf = BytesIO()
    with GzipFile(fileobj=buf, mode="wb", filename="", mtime=0, compresslevel=9) as stream:
        stream.write(raw)
    packed = buf.getvalue()
    check(decompress(packed) == raw, "Round trip")
    print(json.dumps(stats, sort_keys=True))
    for label, blob in (("raw", raw), ("compressed", packed)):
        print(label, len(blob), sha256(blob).hexdigest())
    return packed


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("--v5", type=Path, default=ROOT.parent / "Research-PlayerSkills-v5/research/skills5/local")
    parser.add_argument("--v6", type=Path, default=ROOT.parent / "Research-PlayerSkills-v6/research/skills6")
    args = parser.parse_args()
    output = ROOT / "artifacts/Skills344.gz"
    result = build(args.v5, args.v6)
    if output.exists():
        check(output.read_bytes() == result, "Different pack already exists. Use a fresh checkout.")
    else:
        with output.open("xb") as file:
            file.write(result)
