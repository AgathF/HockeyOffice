"""NHL EDGE. Join dated, hash-pinned research inputs without creating roster links."""
from collections import defaultdict, Counter
import csv
import gzip
import hashlib
import json
import math
from pathlib import Path
import sys
import urllib.request

ROOT = Path(__file__).resolve().parent
CACHE = ROOT.parents[1] / "local" / "skills"
SOURCES = {k["file"]: k for k in json.loads((ROOT / "sources.json").read_text(encoding="utf-8"))}
LAST = "20252026"
YEARS = {str(y * 10000 + y + 1) for y in range(2021, 2026)}
RETRIEVED = "2026-12-18"


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def verify(fetch=False):
    for name, spec in SOURCES.items():
        dest = CACHE / name
        if not dest.exists() and fetch:
            url = f'https://raw.githubusercontent.com/{spec["repo"]}/{spec["ref"]}/{spec["path"]}'
            with urllib.request.urlopen(url, timeout=40) as response:
                raw = response.read()
            require(hashlib.sha256(raw).hexdigest() == spec["sha256"], f"hash mismatch {name}")
            dest.parent.mkdir(parents=True, exist_ok=True)
            dest.write_bytes(raw)
        require(hashlib.sha256(dest.read_bytes()).hexdigest() == spec["sha256"], f"hash mismatch {name}")


def load(path, sep=";"):
    with Path(path).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter=sep))


def save(path, records):
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open("w", encoding="utf-8", newline="") as stream:
        out = csv.DictWriter(stream, fieldnames=list(dict.fromkeys(k for row in records for k in row)),
                             delimiter=";", lineterminator="\n")
        out.writeheader()
        out.writerows(records)


def number(x):
    return float(x) if x not in ("", "NaN", None) else None


def source_rows(file):
    rows = load(CACHE / file, ",")
    id_col = "goalie_id" if file.startswith("goalie") else "skater_id"
    data = {x[id_col]: x for x in rows}
    require(len(data) == len(rows), f"duplicate id in {file}")
    return data


def build_tracking(src, out):
    verify()
    regular = {(r["nhl_id"], r["season"]): r for r in load(src / "SeasonStats.csv") if r["game_type"] == "2"}
    goalies = {r["nhl_id"]: r for r in load(src / "GoalieStats.csv")
               if r["game_type"] == "2" and r["season"] == LAST}
    stats = {}
    audit = Counter()
    for r in load(src / "TrackingStats.csv"):
        key = (r["nhl_id"], r["season"], r["game_type"], r["metric"])
        require(key not in stats and key[1] in YEARS and key[2] in ("2", "3"), key)
        stats[key] = dict(r, source_file="v1", supporting_url="")

    def add(pid, metric, value, file, unit="count", year=LAST, day=""):
        if value in ("", None):
            return
        key = (pid, year, "2", metric)
        require((pid, year) in regular and year in YEARS, key)
        require(not day or (year[:4] + "-09-01" <= day <= year[4:] + "-04-30"), key)
        value = float(value)
        require(math.isfinite(value) and value >= 0, (key, value))
        if unit == "count":
            require(value.is_integer(), key)
            value = int(value)
        if unit == "fraction":
            require(value <= 1, key)
        url = SOURCES[file]["source_url"]
        if key in stats:
            old = stats[key]
            require(old["unit"] == unit and abs(float(old["value"]) - value) < .0051,
                    (key, old["value"], value))
            require(not (day and old["event_date"]) or day == old["event_date"], (key, day, old["event_date"]))
            if day and not old["event_date"]:
                old["event_date"] = day
            if old["source_file"] == "v1":
                old.update(value=value, source_file=file, supporting_url=old["source_url"],
                           source_url=url, published_at="")
            if url != old["source_url"] and url not in old["supporting_url"].split("|"):
                old["supporting_url"] = (old["supporting_url"] + "|" + url).strip("|")
            audit["cross_checks"] += 1
            return
        stats[key] = dict(nhl_id=pid, season=year, game_type="2", metric=metric, value=value,
                          unit=unit, event_date=day, published_at="", retrieved_at=RETRIEVED,
                          source_url=url, source_file=file, supporting_url="")

    hist = "edge_hist.json.gz"
    with gzip.open(CACHE / hist, "rt", encoding="utf-8") as f:
        data = json.load(f)
    require(set(data) == YEARS, "unexpected seasons")
    fields = {1:("max_speed", "mph"), 2:("bursts_20plus", "count"), 4:("max_shot", "mph"),
              5:("oz_time_ev", "fraction"), 7:("high_sog", "count"), 8:("high_goals", "count"),
              9:("mid_sog", "count"), 10:("long_sog", "count"), 11:("distance_mi", "mi"),
              14:("mid_goals", "count"), 15:("long_goals", "count")}
    for season, table in sorted(data.items()):
        for pid, row in table.items():
            r = regular.get((pid, season))
            if not r or not row or row[1] is None:
                audit["unmatched_or_empty_history"] += 1
                continue
            require(len(row) == 16 and (row[0], row[12], row[13]) == tuple(number(r[k]) for k in
                    ("gp", "shots", "goals")), (season, pid, "GP/SOG/G"))
            audit["hist_" + season] += 1
            for index, (key, unit) in fields.items():
                if key == "oz_time_ev" and not .25 <= row[index] <= .60:
                    audit["extreme_oz_excluded"] += 1
                    continue
                add(pid, key, row[index], hist, unit, season)

    speeds = "skating_speed_data.csv"
    locs = "shot_location_data.csv"
    starts = "zone_start_data.csv"
    speed_table = source_rows(speeds)
    for pid, r in speed_table.items():
        require(pid not in goalies, pid)
        add(pid, "max_speed", r["max_speed_imp"], speeds, "mph")
        add(pid, "bursts_18_20", r["bursts_18_to_20"], speeds)
        add(pid, "bursts_22plus", r["bursts_over_22"], speeds)
        add(pid, "bursts_20plus", int(r["bursts_20_to_22"]) + int(r["bursts_over_22"]), speeds)
    for file, metric in [("max_skating_speed_burst.csv", "max_speed"), ("max_shot_speed.csv", "max_shot")]:
        for pid, r in source_rows(file).items():
            if number(r["max_speed_imp"]):
                add(pid, metric, r["max_speed_imp"], file, "mph", day=r["game_date"])
            else:
                audit["missing_or_zero_" + metric] += 1
    for pid, r in source_rows(starts).items():
        if abs(sum(float(r[k + "_zone_pctg"]) for k in "ond") - 1) > .00016:
            audit["zone_start_excluded"] += 1
            continue
        for k in "ond":
            add(pid, k + "z_start", r[k + "_zone_pctg"], starts, "fraction")
    for pid, r in source_rows(locs).items():
        for suffix, key in [("sog", "shots"), ("goals", "goals")]:
            total = sum(int(v) for k,v in r.items() if k.endswith("_" + suffix))
            require(total == number(regular[pid, LAST][key]), (pid, key, total))
            for zone, regions in {"crease": ("crease",), "slot_low": ("low_slot",),
                                  "point": ("l_point", "center_point", "r_point"),
                                  "side_net": ("l_net_side", "r_net_side")}.items():
                add(pid, zone + "_" + suffix, sum(int(r[z + "_" + suffix]) for z in regions), locs)
        audit["skater_locations"] += 1

    snap = "edge_snapshot_20252026.json"
    detail = json.loads((CACHE / snap).read_text(encoding="utf-8"))
    require(detail["season"] == LAST and detail["gameType"] == 2, "wrong game type")
    seen = set()
    for r in detail["players"]:
        pid = str(r["id"])
        reg = regular[pid, LAST]
        require(r["gp"] == number(reg["gp"]) and pid not in goalies, (pid, r["gp"]))
        # An archived roster may list the same player twice. The team is not an affiliation here.
        audit["repeated_snapshot_id"] += int(pid in seen)
        seen.add(pid)
        top = r["top"]
        day = top[0][0] if pid not in speed_table and top and abs(top[0][1] - r["vmax_mph"]) <= .0051 else ""
        add(pid, "max_speed", r["vmax_mph"], snap, "mph", day=day)
        if r.get("shot_mph"):
            add(pid, "max_shot", r["shot_mph"], snap, "mph")
        add(pid, "bursts_22plus", r["b22"], snap)
        add(pid, "bursts_20plus", r["b20"] + r["b22"], snap)
        add(pid, "bursts_18_20", r["b18"], snap)
        for flag in ("es", "pp", "pk"):
            add(pid, "distance_" + flag + "_km", r.get("dist_" + flag), snap, "km")
            add(pid, "distance_" + flag + "_km60", r.get("p60_" + flag), snap, "km/60")
        add(pid, "distance_km60", r["p60_km"], snap, "km/60")
        for code in ("oz", "nz", "dz"):
            add(pid, code + "_time", r[code], snap, "fraction")

    gfile = "goalie_shot_location_data.csv"
    gsource = source_rows(gfile)
    check = source_rows("goalie_detail_data.csv")
    require(set(check) == set(gsource) == set(goalies), "goalie roster mismatch")
    for pid, r in gsource.items():
        g = goalies[pid]
        require(int(check[pid]["games_played"]) == number(g["gp"]), (pid, "gp"))
        for suffix, key in [("shots_against", "shots_against"), ("saves", "saves")]:
            total = sum(int(v) for k,v in r.items() if k.endswith("_"+suffix) and not k.startswith("total_"))
            require(total == number(g[key]) == int(r["total_" + suffix]), (pid, key, total))
        if int(r["total_goals_against"]) != number(g["goals_against"]):
            audit["goalie_ga_mismatch"] += 1
        for zone, regions in {"near": ("crease", "low_slot"),
                              "sharp": ("l_net_side","r_net_side","l_corner","r_corner","behind_the_net"),
                              "mid": ("l_circle","r_circle","high_slot"),
                              "point": ("l_point","r_point","center_point")}.items():
            sa = sum(int(r[z + "_shots_against"]) for z in regions)
            sv = sum(int(r[z + "_saves"]) for z in regions)
            require(sv <= sa, (pid, zone))
            add(pid, "g_" + zone + "_sa", sa, gfile)
            add(pid, "g_" + zone + "_saves", sv, gfile)
        audit["goalie_locations"] += 1
    five = "goalie_5v5_details.csv"
    # Save percentages and exposures appear shifted in this table. Exclude the entire series.
    for pid, r in source_rows(five).items():
        sa, pct = number(r["shots"]), number(r["save_pctg"])
        if not sa or pct is None or abs(sa*pct-round(sa*pct)) > .000051*sa:
            audit["invalid_five_on_five"] += 1
    metrics = defaultdict(dict)
    for (pid, year, kind, key), r in stats.items():
        if kind == "2":
            metrics[pid, year][key] = float(r["value"])
    require({pid for (pid, year), m in metrics.items() if year == LAST and "max_speed" in m} ==
            {pid for (pid, year) in regular if year == LAST} - set(goalies), "missing 2025-26 speeds")
    save(out / "TrackingStats.csv", [stats[k] for k in sorted(stats)])
    print("EDGE", len(stats), len(set(k[0] for k in stats)), dict(audit))
    return metrics


if __name__ == "__main__":
    if sys.argv[1:] == ["--fetch"]:
        verify(fetch=True)
    else:
        build_tracking(Path(sys.argv[1]), Path(sys.argv[2]))
