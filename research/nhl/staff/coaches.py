"""Reproduce the G8.1 research estimates for NHL head coaches. No network or game writes."""
from __future__ import annotations

import argparse
import csv
import io
import math
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from statistics import median, pstdev

HERE = Path(__file__).resolve().parent
LIMIT = date(2026, 8, 1)
YEARS = ("20232024", "20242025", "20252026")
KEYS = ("control", "transition", "forecheck", "neutralZone", "adaptability",
        "communication", "dialogue", "youth", "veterans", "stars")
QUANT = ("control", "transition", "youth", "veterans", "stars")
TOPICS = (*KEYS, "player_interaction", "continuity", "structure")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(file):
    with (HERE / file).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def output(filename, rows, write):
    buf = io.StringIO(newline="")
    out = csv.DictWriter(buf, fieldnames=rows[0].keys(), lineterminator="\n")
    out.writeheader()
    out.writerows(rows)
    path = HERE / filename
    if write:
        path.write_text(buf.getvalue(), encoding="utf-8", newline="")
    require(path.read_text(encoding="utf-8-sig") == buf.getvalue(), f"drift in {filename}")


def check_sources():
    staff = {r["staff_id"]: r for r in read("staff.csv") if r["staff_id"]}
    ids = {key for key, r in staff.items() if r["role"] == "head_coach"}
    market = read("market.csv")
    require(len(ids) == 32 and len(market) == 7, "staff scope")
    for r in market:
        key = r["staff_id"]
        require(key not in staff and key not in ids, key)
        require(r["auto_hire"] == "0" and r["hire_clearance"] == "unverified", key)
        ids.add(key)
    career = read("career.csv")
    require(Counter(r["staff_id"] for r in career) == Counter(ids), "career identity")
    for r in career:
        gp, w, l, t, ot, points = (int(r[k]) for k in
            ("nhl_gp", "nhl_w", "nhl_l", "nhl_t", "nhl_otl", "points"))
        require(gp == w + l + t + ot and points == 2*w + t + ot, r["staff_id"])
        require((gp and abs(float(r["points_pct"]) - points / (2 * gp)) < 0.000006)
                or (gp == 0 and not r["points_pct"]), "point percentage")
        require(min(int(r["playoff_w"]), int(r["playoff_l"])) >= 0, "playoffs")
    ahl = read("ahl_head.csv")
    require(len(ahl) == 5, "AHL experience")
    for r in ahl:
        require(r["staff_id"] in ids and r["season"] in YEARS, "AHL scope")
        w, l, ot, so = (int(r[k]) for k in ("wins", "losses", "ot_losses", "so_losses"))
        require(w + l + ot + so == int(r["gp"]) == 72, "AHL games")
        require(2*w + ot + so == int(r["points"]), "AHL points")
    honours = read("market_honours.csv")
    require(len(honours) == 8 and all(r["staff_id"] in (ids - set(staff))
            and r["award"] in ("Stanley_Cup", "Jack_Adams")
            and int(r["season"]) <= 20252026 for r in honours), "market honours")
    specs = read("specialists.csv")
    specialty_keys = set()
    for r in specs:
        key = r["staff_id"]
        if key in staff:
            require((staff[key]["name_en"], staff[key]["club"]) == (r["name_en"], r["club"]), key)
        signature = (key, r["season"], r["specialty"])
        require(signature not in specialty_keys, signature)
        specialty_keys.add(signature)
        require(r["season"] in ("20252026", "20262027"), key)
    terms = read("terms.csv")
    notes = read("observations.csv")
    clubs = {(r["club"], r["season"]): r for r in read("../clubs/results.csv")}
    totals = defaultdict(Counter)
    full = {}
    seen = set()
    for r in terms:
        key = (r["club"], r["season"])
        k = (key, r["staff_id"])
        require(r["staff_id"] in ids and key in clubs and k not in seen, k)
        seen.add(k)
        stats = {f: int(r[f]) for f in ("gp", "wins", "losses", "ot_losses")}
        require(stats["gp"] == stats["wins"] + stats["losses"] + stats["ot_losses"]
                and min(stats.values()) >= 0, k)
        require(r["event_date"] == clubs[key]["event_date"], k)
        totals[key].update(stats)
        if stats["gp"] == 82:
            full[key] = r["staff_id"]
    for key, counts in totals.items():
        require(all(counts[f] <= int(clubs[key][f]) for f in counts), key)
    require({r["staff_id"] for r in notes} == ids, "missing interview")
    for r in notes:
        require(set(r["topics"].split("|")) <= set(TOPICS), r)
    for r in market + career + specs + terms + notes + ahl + honours:
        retrieved = date.fromisoformat(r["retrieved_at"])
        if r["event_date"]:
            require(date.fromisoformat(r["event_date"]) <= LIMIT <= retrieved, r)
        else:
            require(r in honours, r)
        require(r["source_url"].startswith("https://"), r)
        for k, v in r.items():
            if k.endswith("published_at") and v:
                published = date.fromisoformat(v)
                require(published <= retrieved, r)
                require(published <= LIMIT or r.get("event_kind") == "historical_confirmation", r)
    return ids, full, notes


def eligible(players, stats):
    """No club splits inferred. Player identity and age must be known."""
    data = {}
    for r in stats:
        key = r["nhl_id"]
        year = r["season"]
        if r["game_type"] != "2" or year not in YEARS or len(r["clubs"]) != 3:
            continue
        bio = players.get(key)
        if not bio or bio["position"] not in ("D", "C", "L", "R") or not bio["birth_date"]:
            continue
        if not all(r.get(f) for f in ("gp", "toi_seconds", "cf_pct", "rush_attempts", "points")):
            continue
        gp, toi = int(r["gp"]), int(r["toi_seconds"])
        if gp < 20 or toi < 12000:
            continue
        birth = date.fromisoformat(bio["birth_date"])
        age = int(year[:4]) - birth.year - ((birth.month, birth.day) > (8, 1))
        require((key, year) not in data and 0 <= float(r["cf_pct"]) <= 100, key)
        data[key, year] = dict(club=r["clubs"], position="D" if bio["position"] == "D" else "F",
            gp=gp, toi=toi, age=age, control=float(r["cf_pct"]),
            transition=3600 * float(r["rush_attempts"]) / toi, minutes=toi / (60 * gp),
            rate=3600 * float(r["points"]) / toi)
    return data


def paired_samples(data):
    """Same player, consecutive seasons. Prior scoring tier is frozen before the comparison."""
    rankings = defaultdict(list)
    for (_, season), p in data.items():
        if p["gp"] >= 40:
            rankings[season, p["position"]].append(p["rate"])
    threshold = {k: sorted(v)[math.ceil(.90 * len(v))-1] for k, v in rankings.items()}
    groups = defaultdict(list)
    for (pid, season), p in data.items():
        if season == YEARS[0]:
            continue
        prev = YEARS[YEARS.index(season)-1]
        q = data.get((pid, prev))
        if not q:
            continue
        role = p["position"]
        metrics = {"control": "control", "transition": "transition"}
        if p["age"] <= 22:
            metrics["youth"] = "minutes"
        if p["age"] >= 32:
            metrics["veterans"] = "minutes"
        if q["gp"] >= 40 and q["rate"] >= threshold[prev, role]:
            metrics["stars"] = "minutes"
        for metric, stat in metrics.items():
            groups[season, role, metric].append(
                (p["club"], pid, p[stat] - q[stat], min(p["toi"], q["toi"], 54000) / 54000))
    return groups


def contrasts(groups, full):
    """Leave the target club out of the reference. Never use a post-cutoff standing."""
    contrasts = defaultdict(list)
    for (season, _, metric), obs in groups.items():
        for club in sorted({x[0] for x in obs}):
            coach = full.get((club, season))
            if not coach:
                continue
            other = [x[2] for x in obs if x[0] != club]
            if len(other) < 12:
                continue
            center = median(other)
            scale = pstdev(other)
            if not scale:
                continue
            for team, pid, delta, w in obs:
                if team == club:
                    z = max(-2.0, min(2.0, (delta - center) / scale))
                    contrasts[coach, metric].append((pid, season, team, z, w))
    return contrasts


def estimate(metric, samples):
    if not samples:
        return None, 0, None, None
    by_person = defaultdict(float)
    numerator = 0.0
    for pid, _, _, z, weight in samples:
        by_person[pid] += weight
        numerator += z * weight
    total_weight = sum(by_person.values())
    effective_n = total_weight**2 / sum(w*w for w in by_person.values())
    effect = numerator / total_weight
    tactical = metric in ("control", "transition")
    if len(by_person) < (8 if tactical else 2) or effective_n < (6 if tactical else 1.5):
        return None, effective_n, effect, None
    reliability = effective_n / (effective_n + (16 if tactical else 6))
    score = 75 + round(max(-8, min(8, 12 * effect * reliability)))
    return score, effective_n, effect, reliability


def render(ids, full, notes, data):
    groups = paired_samples(data)
    effects = contrasts(groups, full)
    evidence = defaultdict(list)
    for r in notes:
        for topic in r["topics"].split("|"):
            evidence[r["staff_id"], topic].append(r)
    rows, audit = [], []
    for coach in sorted(ids):
        row = dict(staff_id=coach, as_of=LIMIT.isoformat(), assessment_type="research_estimate",
                   confidence="low")
        for metric in (*KEYS, "player_interaction"):
            samples = effects[coach, metric]
            score, n, z, reliability = estimate(metric, samples)
            refs = evidence[coach, metric]
            if score is not None:
                method = "paired_usage" if metric in QUANT[2:] else "paired_style"
            elif refs:
                # A cautious game prior about a documented emphasis, not measured success.
                method = "reported_emphasis"
                score = 75 + max(1 if r["evidence_type"] in ("match", "management", "analysis")
                                 else 2 for r in refs)
            else:
                method = "no_estimate"
            row[metric] = score
            audit.append(dict(staff_id=coach, metric=metric, score=score, method=method,
                players=len({x[0] for x in samples}), player_pairs=len(samples),
                terms="|".join(sorted({f"{x[2]}-{x[1]}" for x in samples})),
                effective_n=round(n, 4), adjusted_z=None if z is None else round(z, 5),
                shrinkage_weight=None if reliability is None else round(reliability, 5),
                reports=len(refs), as_of=LIMIT.isoformat()))
        row["estimated_keys"] = sum(row[k] is not None for k in KEYS)
        rows.append(row)
    return rows, audit


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--write", action="store_true", help="refresh derived staff tables only")
    args = parser.parse_args()
    ids, full, notes = check_sources()
    players = {r["nhl_id"]: r for r in read("../local/players.csv")}
    data = eligible(players, read("../local/stats.csv"))
    rows, audit = render(ids, full, notes, data)
    require(len(rows) == 39 and len(audit) == len(rows) * 11, "coverage")
    require(all(any(r[k] is not None for r in rows) for k in KEYS), "missing dimension")
    require(all(r["score"] is None or 67 <= r["score"] <= 83 for r in audit), "range")
    require(all(r["method"] != "no_estimate" or r["score"] is None for r in audit), "nulls")
    require(all(r["method"] != "paired_style" or r["metric"] in QUANT[:2] for r in audit), "style")
    output("profiles.csv", rows, args.write)
    output("profile_evidence.csv", audit, args.write)
    print("head coaches:", len(ids), "full seasons:", len(full), "skater seasons:", len(data))
    print("methods:", dict(Counter(r["method"] for r in audit)))
    print("nonempty keys:", {k: sum(r[k] is not None for r in rows) for k in (*KEYS, "player_interaction")})


if __name__ == "__main__":
    main()
