"""Build the owner's separate RC11 input. No installation or archive modification."""
import argparse
import base64
import csv
import gzip
import hashlib
import io
import json
import runpy
import zipfile
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "artifacts"
rc7 = runpy.run_path(str(ROOT / "tools/Pack-RC7.py"))
check, verify, rows, indexed = (rc7[x] for x in ("check", "verify", "rows", "indexed"))
ARCHIVE = "b528b9fce271c14fe48f71015cfdc139e018f00d8ff82b24f0fb75a6a39264a5"
INDEX = "a0144bae5e6941d88e76c242a27dc6fbf75f811e8083c08bd0a205fa37542c79"
BASE = "fceca0420c340a797cb8a92edc937cd2f1d5efe65c0e6b63c9b4957352aa3c51"
OPENING = "97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b"
ASOF = "2026-08-01T00:00:00+03:00"
HEADER = "PlayerSkills-v6.1-full/24-17/1"
digest = lambda b: hashlib.sha256(b).hexdigest()


def sources(parent):
    old = parent / "Work-042-RC10-Integration/artifacts"
    candidate = old / "candidate"
    archive = old / "HockeyOffice-Candidate-0.42.0-rc10-integration.zip"
    verify(archive, ARCHIVE)
    verify(candidate / "SHA256.txt", INDEX)
    with zipfile.ZipFile(archive) as z:
        for line in (candidate / "SHA256.txt").read_text(encoding="utf-8-sig").splitlines():
            sha, rel = line.split("  ")
            verify(candidate / rel, sha)
            check(digest(z.read(rel)) == sha, "RC10 archive " + rel)
    verify(OUT / "OpeningRC8.dat", OPENING)
    verify(OUT / "Skills344.gz", BASE)
    s = candidate / "PlayerSkills"
    v = candidate / "VHL"
    release = parent / "Research-PlayerSkills-v6/research/skills6/local/tables"
    full = parent / "Research-PlayerSkills-v61/research/skills61/local"
    package = parent / "Research-VHL-Opening-v2/artifacts/vhl2/package"
    meta = json.loads((s / "manifest.json").read_bytes())
    check(meta["base"] == rc7["FROZEN"] and meta["cutoff"] == ASOF and meta["conditional"]
          and not meta["import_authorized"] and meta["base"].keys() == meta["full"].keys(), "RC10 scope")
    for f in ("manifest.json", "changes.jsonl"):
        check((full / "patch" / f).read_bytes() == (s / f).read_bytes(), "research " + f)
    for f in ("manifest.json", "forward.csv", "reverse.csv", "proposal.json", "patch.py"):
        check((package / f).read_bytes() == (v / f).read_bytes(), "research " + f)
    for name in meta["full"]:
        f = name + ".jsonl"
        verify(release / f, meta["base"][name])
        verify(s / "v61" / f, meta["full"][name])
        verify(full / "model/full" / f, meta["full"][name])
    return release, s, v, package


def read_csv(path, delimiter=";"):
    with path.open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f, delimiter=delimiter))


def tables(folder):
    def records(key):
        return rows(folder / (key + ".jsonl"))
    ratings, profiles, phys, flags = (indexed(records(key)) for key in
                                    ("Ratings6", "Profiles6", "Physiology6", "MigrationFlags"))
    check(len(ratings) == 2428 and ratings.keys() == profiles.keys() == phys.keys() == flags.keys(),
          "Missing or duplicate identity")
    marks, results = defaultdict(dict), defaultdict(dict)
    weights = {x["role"]: {k: int(v * 2) for k, v in json.loads(x["new"]).items()}
               for x in records("Weights6")}
    for x in records("Skills6"):
        rid, key = x["rating_id"], x["skill"]
        check(key not in marks[rid] and ratings[rid][key] == x["v6"], "Skill " + rid)
        marks[rid][key] = x["grade"]
    for x in records("Roles6"):
        rid, key = x["rating_id"], x["role"]
        points = {**ratings[rid], phys[rid]["key"]: phys[rid]["value"]}
        check(key not in results[rid] and rc7["score"](points, weights[key]) == x["score100"], "Role " + rid)
        results[rid][key] = x["score100"]
    check(sum(map(len, marks.values())) == 56501 and sum(map(len, results.values())) == 38263, "Coverage")
    for rid, r in ratings.items():
        p = profiles[rid]
        order = rc7["GOALIES"] if r["position"] == "G" else rc7["SKATERS"]
        check(list(r)[10:] == list(marks[rid]) == order and r["id"] == p["id"] and
              r["overall100"] == p["overall100"] == results[rid][r["position"]] and
              r["overall"] == p["overall"] == (r["overall100"] + 50) // 100, "Profile " + rid)
    return ratings, profiles, phys, flags, marks, results


def pack_skills(release, s):
    before = indexed(rows(release / "Ratings6.jsonl"))
    ratings, _, phys, flags, marks, _ = tables(s / "v61")
    aliases = {k: r["id"] for k, r in ratings.items() if k != r["id"]}
    check(len(aliases) == 15 and aliases == {x["rating_id"]: x["id"] for x in read_csv(s / "Aliases.csv", ",")},
          "Aliases")
    raw = gzip.decompress((OUT / "Skills344.gz").read_bytes()).decode().splitlines()
    check(raw[0] == rc7["NEW"], "Wrong v6 header")
    raw[0] = HEADER + rc7["AS_OF"]
    seen = set()
    changed = 0
    for i in range(3, len(raw)):
        row = raw[i].split("|")
        source, league, rid, position = row[:4]
        if row[21] == "bridge":
            check(rid not in ratings and source == rid, "Bridge overlap")
            continue
        r, old = ratings[rid], before[rid]
        if source == r["id"]:
            check(league == r["league"] and rid not in seen, "Opening ID")
            seen.add(rid)
        keys = list(marks[rid])
        check(row[21] == "v6" and position == r["position"] and old["id"] == r["id"] and
              int(row[11]) == old["overall100"] and list(base64.b64decode(row[15])) == [old[k] for k in keys] and
              (int(row[26]), row[27]) == (phys[rid]["value"], phys[rid]["grade"]) and
              flags[rid]["conflict6"] == int(r["overall100"] * 10 > int(row[12])), "Base mismatch " + source)
        vector = bytes(r[k] for k in keys)
        changed += vector != base64.b64decode(row[15])
        row[10] = "".join(marks[rid].values())
        row[11] = row[16] = str(r["overall100"])
        row[15] = base64.b64encode(vector).decode()
        row[28] = str(flags[rid]["conflict6"])
        raw[i] = "|".join(row)
    check(seen == ratings.keys() and changed == 420, "Historical aliases")
    body = ("\n".join(raw) + "\n").encode()
    buf = io.BytesIO()
    with gzip.GzipFile(fileobj=buf, mode="wb", filename="", mtime=0, compresslevel=9) as f:
        f.write(body)
    print("full", digest(body), "packed", digest(buf.getvalue()), "changed rows", changed)
    return buf.getvalue(), digest(body)


def pack_vhl(v, package):
    patch = runpy.run_path(str(v / "patch.py"))["project"]
    meta = json.loads((v / "manifest.json").read_bytes())
    base = (package / "RC8.json").read_bytes()
    target = patch(base, (v / "forward.csv").read_bytes(), meta, "forward")
    check(target == (v / "proposal.json").read_bytes() and
          patch(target, (v / "reverse.csv").read_bytes(), meta, "reverse") == base, "VHL reverse")
    a, b = [indexed(json.loads(data)["rows"], "id") for data in (base, target)]
    ops = read_csv(v / "forward.csv")
    # Order is fixed by the signed-off SHA of forward.csv. Years are separate
    # from the three-field ownership projection. Zero keeps a model estimate.
    ends = dict(zip([x["id"] for x in ops], [2027, 2027, 2028, 2027, 2027, 0, 0, 2027], strict=True))
    check({key for key in a if a[key] != b[key]} == ends.keys() and
          sum(a[k]["club"] != b[k]["club"] for k in ends) == 6 and
          len({d[k]["club"] for d in (a, b) for k in ends}) == 10, "VHL operation set")
    lines = ["RC11|VHL-v2|2026-08-01|878|8"]
    for data, loans, charge in [(a, 46, 2841), (b, 48, 2840)]:
        check(len({x["club"] for x in data.values()}) == 30 and sum(bool(x["loan"]) for x in data.values()) == loans
              and sum(x["wage"] for x in data.values()) == 2988
              and sum(x["wage"] for x in data.values() if not x["loan"]) == charge, "VHL totals")
    for k in sorted(a):
        x, y = a[k], b[k]
        lines.append("|".join(map(str, [k, x["rating_id"], x["club"], x["owner"], x["loan"],
            x["role"], x["wage"], x["term"], x["yearAge"], y["club"], y["owner"], y["loan"], ends.get(k, 0)])))
    blob = ("\n".join(lines) + "\n").encode()
    print("VHL", digest(blob))
    return blob


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=ROOT.parent)
    parser.add_argument("--skills", choices=["v6", "v61-full"], required=True)
    parser.add_argument("--opening", choices=["rc8", "v2"], required=True)
    args = parser.parse_args()
    release, s, v, package = sources(args.root)
    pack, raw = pack_skills(release, s)
    layer = pack_vhl(v, package)
    meta = dict(format="HockeyOffice-RC11/1", scope="owner-local-new-careers", cutoff=ASOF,
                skills=args.skills, opening=args.opening, baseline=BASE, rc8=OPENING,
                full=digest(pack), raw=raw, vhl=digest(layer), candidate=ARCHIVE)
    manifest = (json.dumps(meta, sort_keys=True, indent=2) + "\n").encode()
    print("Manifest", args.skills, args.opening, digest(manifest))
    for name, blob in (("Skills61.gz", pack), ("Opening11.dat", layer), ("Snapshots11.json", manifest)):
        destination = OUT / name
        if destination.exists():
            check(destination.read_bytes() == blob, "Existing input differs. Use a fresh checkout: " + name)
        else:
            with destination.open("xb") as f:
                f.write(blob)


if __name__ == "__main__":
    main()
