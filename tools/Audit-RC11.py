"""Independent live host export + saved XML vs the frozen full reference. Local outputs only."""
import argparse
import base64
import csv
import gzip
import json
import runpy
import xml.etree.ElementTree as ET
import zipfile
from collections import Counter
from pathlib import Path

pack = runpy.run_path(str(Path(__file__).with_name("Pack-RC11.py")))
check = pack["check"]
fields = ("id rating source pool team position model marks grades base adjusted weight opening overall peak room recovery "
          "recoveryGrade history age season tactic roles wage term contact decision birth country map catches shoots").split()


def read(path):
    with path.open(encoding="utf-8-sig") as f:
        return [dict(zip(fields, r, strict=True)) for r in csv.reader(f, delimiter="\t")]


def csv_out(path, data):
    with path.open("w", encoding="utf-8-sig", newline="") as f:
        writer = csv.DictWriter(f, fieldnames=data[0].keys(), delimiter=";")
        writer.writeheader()
        writer.writerows(data)


def audit(work, parent):
    old, source, vhl, package = pack["sources"](parent)
    ratings, profiles, phys, flags, marks, roles = pack["tables"](source / "v61")
    base, prior, _, _, _, old_roles = pack["tables"](old)
    live = read(work / "loaded.tsv")
    check(len(live) == len({p["id"] for p in live}), "duplicate in running game")
    dest = work / "audit"
    dest.mkdir(exist_ok=True)
    slot, = work.rglob("auto-*.xml")
    with zipfile.ZipFile(slot) as z:
        saved = ET.parse(z.open("career.xml")).getroot()
    receipt = json.loads((pack["OUT"] / "Snapshots11.json").read_bytes())
    check(saved.get("SkillsHash341") == receipt["raw"] and saved.get("OpeningHash11") == receipt["vhl"]
          and saved.get("DataStamp11") == pack["digest"]((pack["OUT"] / "Snapshots11.json").read_bytes()), "slot stamp")
    saved_ids = {x.findtext("Id"): x for x in saved.findall(".//Player") if x.find("Profile31") is not None}
    resource = {}
    for name in ("Skills344.gz", "Skills61.gz"):
        raw = gzip.decompress((pack["OUT"] / name).read_bytes()).decode().splitlines()[3:]
        resource[name] = {r[0]:r for r in (line.split("|") for line in raw)}
    six, full = resource.values()
    check(len(six) == len(full) == 3760 and six.keys() == full.keys(), "resources")
    for k, row in six.items():
        check(all(a == b for i, (a, b) in enumerate(zip(row, full[k], strict=True))
                  if i not in (10, 11, 15, 16, 28)), "metadata " + k)
        if row[21] == "bridge":
            check(full[k] == row, "bridge " + k)
    club = {p["rating"]: p for p in live if p["rating"] in ratings}
    check(len(club) == sum(p["rating"] in ratings for p in live) == 2428 and club.keys() == ratings.keys(),
          "active club set")
    check(all(p["pool"] in ("farm", "active", "reserve") for p in club.values()), "club alias leaked")
    for p in live:
        if not p["rating"] or p["rating"] in club:
            continue
        r = full[p["source"]]
        check(r[21] == "bridge" and r[2] == p["rating"] and r[15] == p["marks"] and
              p["id"] in (r[0], r[5], "nhl:" + r[0][3:]), "wrong external identity " + p["id"])
    changes, changes_by_player = [], []
    counts = Counter()
    for rid, p in sorted(club.items()):
        r, pr, b, oldpr = ratings[rid], profiles[rid], base[rid], prior[rid]
        xml = saved_ids[p["id"]]
        origin = xml.find("Profile31/Origin341")
        row = full[p["source"]]
        check(p["source"] == r["id"] == origin.get("SourceId") and rid == row[2] == origin.get("RatingId")
              and p["id"] in (row[0], row[5], "nhl:" + row[0][3:]), "ID " + rid)
        counts["aliases"] += p["source"] != rid
        keys = list(r)[10:]
        expected = bytes(r[k] for k in keys)
        check(base64.b64decode(row[15]) == expected, "resource " + rid)
        check(base64.b64decode(p["marks"]) == expected and p["marks"] == xml.find("Profile31").get("Points")
              and p["grades"] == "".join(marks[rid].values()), "live marks " + rid)
        check((int(p["recovery"]), p["recoveryGrade"]) == (phys[rid]["value"], phys[rid]["grade"]), "recovery")
        calculated = {k:int(n) for k,n in (s.split("=") for s in p["roles"].split(","))}
        check(calculated == roles[rid] and p["tactic"] == pr["tactic6"], "roles " + rid)
        check(int(p["opening"]) == r["overall100"] == calculated[r["position"]] and
              int(p["overall"]) == r["overall"] == int(xml.findtext("Overall")), "strength " + rid)
        low, cap, weight = (int(p[k]) for k in ("base", "adjusted", "weight"))
        opening = 10 * r["overall100"]
        room, old_room = max(0, cap - opening), max(0, cap - b["overall100"] * 10)
        check((low, cap, weight) == tuple(map(int, six[r["id"]][12:15])) and
              int(p["room"]) == room and origin.get("Used100343") == "0" and origin.get("Lost343") == "0"
              and (opening > low) == bool(flags[rid]["conflict6"]) and origin.get("Full11") == "true", "room " + rid)
        counts.update(players=1, marks=len(keys), results=len(calculated), adjusted=weight > 0,
                      above_original=opening > low, above_adjusted=opening > cap, equal=opening == cap,
                      exact=b["overall100"] != r["overall100"], integer=b["overall"] != r["overall"],
                      tactic=p["tactic"] != oldpr["tactic6"], role=calculated[pr["role"]] != old_roles[rid][pr["role"]],
                      room=room != old_room, opened=old_room == 0 < room, closed=room == 0 < old_room)
        changed = [key for key in keys if b[key] != r[key]]
        if not changed:
            continue
        check(r["position"] != "G" and r["league"] != "VHL", "unexpected change " + rid)
        counts[r["league"]] += 1
        for key in changed:
            counts[key] += 1
            changes.append(dict(rating_id=rid, id=p["id"], name=r["name"], league=r["league"], skill=key,
                                v6=b[key], full=r[key], live=base64.b64decode(p["marks"])[keys.index(key)]))
        changes_by_player.append(dict(rating_id=rid, id=p["id"], name=r["name"], league=r["league"],
            blocking_v6=b["shot_block"], blocking_full=r["shot_block"], positioning_v6=b["positioning"],
            positioning_full=r["positioning"], v6_100=b["overall100"], full_100=r["overall100"],
            overall_v6=b["overall"], overall_full=r["overall"], role=pr["role"],
            role_v6_100=old_roles[rid][pr["role"]], role_full_100=calculated[pr["role"]],
            tactic_v6=oldpr["tactic6"], tactic_full=p["tactic"], room_v6_1000=old_room, room_full_1000=room))
    print("live", dict(counts))
    check(counts == Counter(players=2428, marks=56501, results=38263, aliases=15, adjusted=25,
        above_original=464, above_adjusted=461, equal=10, exact=396, integer=31, tactic=14, role=74,
        room=245, opened=18, closed=20, NHL=372, KHL=24, shot_block=388, positioning=56), "live projection")
    check(len(changes) == 444 and len(changes_by_player) == 396, "delta")
    csv_out(dest / "Skills.csv", changes)
    csv_out(dest / "Players.csv", changes_by_player)
    before = json.loads((package / "RC8.json").read_bytes())["rows"]
    after = json.loads((vhl / "proposal.json").read_bytes())["rows"]
    changes = []
    for a, b in zip(before, after, strict=True):
        p = club[b["rating_id"]]
        xml = saved_ids[p["id"]]
        check((p["source"], int(p["team"]), int(xml.findtext("AffiliateId")), int(p["wage"])) ==
              (b["id"], b["owner"], b["loan"], b["wage"]), "VHL " + p["id"])
        if a != b:
            changes.append(dict(id=p["id"], name=ratings[p["rating"]]["name"], old_club=a["club"],
                new_club=b["club"], old_payer=a["owner"], payer=b["owner"], old_loan=a["loan"], loan=b["loan"],
                model_pay_million=b["wage"], rc8_end=a["term"], end=p["term"],
                estimated_end=xml.get("EstimatedEnd41", xml.findtext("EstimatedEnd41"))))
        else:
            check(int(p["term"]) == a["term"], "unrelated term")
    check(len(changes) == 8 and sum(x["old_club"] != x["new_club"] for x in changes) == 6, "VHL")
    csv_out(dest / "VHL.csv", changes)
    print("PASS 878 VHL rows, 8 owners · opening modifiers: 0 · live and saved vectors match")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("work", type=Path)
    cli.add_argument("--root", type=Path, default=pack["ROOT"].parent)
    args = cli.parse_args()
    audit(args.work, args.root)
