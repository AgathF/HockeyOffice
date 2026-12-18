"""Read-only audit of G31-start-v2 evidence, with separate day-zero game probes."""
from __future__ import annotations

import csv
from collections import Counter
import os
from pathlib import Path
import re
from statistics import mean

HERE = Path(__file__).resolve().parent
GAME = HERE.parents[2]
G31 = Path(os.environ.get("G34_G31", GAME.parent / "Data-G31-v2/private/verified"))
LOCAL = HERE / "local"


def read(path, sep=","):
    with Path(path).open("r", encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter=sep))


def keys():
    fields = re.findall(r'new Skill31\(\d+, "([a-z0-9_]+)"', (GAME / "SkillKeys31.cs").read_text(encoding="utf-8-sig"))
    result = {g: [s for s in fields if s.startswith('g_') == g] for g in (False, True)}
    if len(set(fields)) != 58 or [len(result[g]) for g in (False, True)] != [34, 24]:
        raise ValueError("SkillKeys31 / v1 schema mismatch")
    return result


def identities(mode="archive"):
    return {r["player_id"]: r for r in read(G31 / mode / "id-map.csv")
            if r["league"] in ("KHL", "VHL") and r["start_day"] == "0"}


def coverage(mode="archive", player_ids=None):
    """Classify the *specific evidence* available in the prior G31 export.
    No game scores, undated inputs or post-cut statistics enter this report.
    """
    if mode not in ("strict", "archive"):
        raise ValueError("Use one G31 snapshot")
    roster = identities(mode)
    fields = keys()
    used = {}
    for r in read(G31 / mode / "skills-start.csv"):
        key = r["player_id"], r["key"]
        if key[0] not in roster:
            continue
        row = roster[key[0]]
        if (row["action"] != "REVIEW" or key in used or
                key[1] not in fields[row["game_position"] == "G"] or
                r["season"] != "2026/27" or r["as_of"] != "2026-08-01" or
                r["method"] != "estimated"):
            raise ValueError(f"Unexpected G31 row {key}")
        used[key] = "A" if key[1] in ("faceoff", "shootout", "g_shootout") else "B"
    counts = Counter()
    for pid, row in roster.items():
        if player_ids is not None and pid not in player_ids:
            continue
        for skill in fields[row["game_position"] == "G"]:
            counts[row["league"], skill, used.get((pid, skill), "E")] += 1
    return [dict(league=league, skill=skill, category=category, count=counts[league, skill, category])
            for league in ("KHL", "VHL") for skill in fields[False] + fields[True] for category in "ABCDE"]


def _snapshot(mode):
    roster = identities()
    rows = read(LOCAL / f"{mode}.csv")
    result = {row["id"]: row for row in rows if row["id"] in roster}
    excluded = [r["id"] for r in rows if r["id"] not in roster]
    if (len(excluded) != 21 or any(not pid.startswith("academy-") for pid in excluded)
            or result.keys() != roster.keys() or len({r["id"] for r in rows}) != len(rows)
            or any((row["league"], row["position"]) != (roster[pid]["league"], roster[pid]["game_position"])
                   for pid, row in result.items())):
        raise ValueError("Career roster or position changed. Review manually.")
    return result


def leakage():
    baseline = _snapshot("full")
    fields = keys()
    totals, by_skill = [], []
    for mode in ("L", "R", "LR", "E", "C", "LREC"):
        variant = _snapshot(mode)
        for league in ("KHL", "VHL"):
            pairs = [(r, variant[k]) for k, r in baseline.items() if r["league"] == league]
            delta = [int(b["overall"]) - int(a["overall"]) for a, b in pairs]
            changes = {key: [] for key in fields[False] + fields[True]}
            for a, b in pairs:
                for key, x, y in zip(fields[a["position"] == "G"], a["points"].split(), b["points"].split(), strict=True):
                    changes[key].append(int(y) - int(x))
            for key, scores in changes.items():
                by_skill.append(dict(mode=mode, league=league, skill=key, count=len(scores),
                                     changed=sum(x != 0 for x in scores), mean_abs=round(mean(map(abs, scores)), 5),
                                     min_delta=min(scores), max_delta=max(scores)))
            def changed(col):
                return sum(a[col] != b[col] for a, b in pairs)
            totals.append(dict(mode=mode, league=league, players=len(pairs), overall=changed("overall"),
                               mean_abs=round(mean(map(abs, delta)), 5), min_delta=min(delta), max_delta=max(delta),
                               ceiling=changed("ceiling"), wage=changed("wage"), years=changed("years"),
                               profiles=changed("points"), changed_skills=sum(x != 0 for scores in changes.values() for x in scores),
                               skills=sum(map(len, changes.values()))))
    return totals, by_skill


def neutral_vhl():
    """Compare FromVhl before/after removal of the ID term only. Never used in G3.4."""
    baseline = _snapshot("full")
    deltas, changed, count = [], 0, 0
    for r in read(GAME / "VhlReserve.csv", ";"):
        row = baseline[r["id"]]
        pos = row["position"]
        g, d = pos == "G", pos == "D"
        gp, value = int(r["games25"]), float(r["pointsOrSavePct25"])
        bonus = (1.6 * ((value - 91) * gp / (gp + 22) if value > 0 else 0)
                 if g else (value - (0.25 if d else 0.45) * gp) / (gp + 24) * (16 if d else 13))
        ready = 64 + min(6, gp / (5 if g else 9)) + min(2, max(-2, 2005-int(r["birth"]))) + bonus
        plain = [round(min(83, max(48, ready + (3 if d and i == 4 or g and i == 1 else -6 if g and i == 2 else 0))))
                 for i in range(6)]
        weights = {"G": (2,4,1,3,4,2), "D": (2,1,3,2,5,2), "F": (3,3,3,2,1,1)}[pos]
        rating = round(sum(x * w for x, w in zip(plain, weights)) / sum(weights))
        deltas.append(rating - int(row["overall"]))
        indexes = [int(a) != b for a, b in zip(row["attrs"].split(), plain, strict=True)]
        changed += sum(indexes)
        count += any(indexes)
    return dict(players=len(deltas), profiles=count, channels=changed, overall=sum(x != 0 for x in deltas),
                mean_abs=round(mean(map(abs, deltas)), 5), min_delta=min(deltas), max_delta=max(deltas))


def inspect_sources():
    skills, rates = ({(r["id"], r["season"]): r for r in read(GAME / f"{name}.csv", ";")}
                     for name in ("LeagueSkillInputs", "PlayerRates"))
    for y in ("2025","2026"):
        overlap = [k for k in skills if k in rates and k[1] == y]
        print(y, "rows in L and R", sum(k[1]==y for k in skills), sum(k[1]==y for k in rates),
              "shared keys", len(overlap), "identical projected rows",
              sum(all(v == rates[k][field] for field,v in skills[k].items()) for k in overlap))
    by_source = {(r["sourcePlayerId"], r["season"]): r for r in rates.values()}
    if len(by_source) != len(rates):
        raise ValueError("Duplicate provider/season in PlayerRates")
    matches = 0
    aliases = set()
    for a in skills.values():
        b = by_source[a["sourcePlayerId"], a["season"]]
        matches += all(a[k] == b[k] for k in a if k != "id")
        if a["id"] != b["id"]:
            aliases.add((a["id"], b["id"]))
    if matches != len(skills) or aliases != {("sim100385","sim100121")}:
        raise ValueError("Skill input crosswalk changed")
    print("Match by provider and year except game ID", matches, "of", len(skills), aliases)
    for mode in ("archive","strict"):
        for league in ("KHL","VHL"):
            rows = [r for r in coverage(mode) if r["league"] == league]
            print(mode, league, {k:sum(r["count"] for r in rows if r["category"]==k) for k in "ABCDE"})


if __name__ == "__main__":
    inspect_sources()
    baseline, filtered = _snapshot("full"), _snapshot("LR")
    print("Same KHL rating, modified wage",
          sum(r["league"] == "KHL" and r["overall"] == filtered[pid]["overall"]
              and r["wage"] != filtered[pid]["wage"] for pid, r in baseline.items()))
    for pos in "FDG":
        d = [int(filtered[pid]["overall"]) - int(r["overall"]) for pid, r in baseline.items()
             if r["league"] == "KHL" and r["position"] == pos]
        print("LR", pos, len(d), sum(x != 0 for x in d), mean(map(abs,d)), min(d), max(d))
    totals, by_skill = leakage()
    for name, rows in (("impact", totals), ("impact_by_skill", by_skill), ("vhl_neutral", [neutral_vhl()])):
        with (LOCAL / f"{name}.csv").open("w", encoding="utf-8", newline="") as f:
            writer = csv.DictWriter(f, fieldnames=rows[0])
            writer.writeheader()
            writer.writerows(rows)
        if name != "impact_by_skill":
            print(name, rows)
