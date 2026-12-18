"""Offline integrity checks for the G8.1 club snapshot. Python 3.10+."""
import csv
from collections import Counter
from datetime import date
from pathlib import Path

HERE = Path(__file__).resolve().parent
CUTOFF = date(2026, 8, 1)


def required(condition, *details):
    if not condition:
        raise ValueError(details)


def rows(table):
    with (HERE / f"{table}.csv").open(encoding="utf-8-sig", newline="") as f:
        data = list(csv.DictReader(f))
    for n, item in enumerate(data, 2):
        required(None not in item and None not in item.values(), table, n)
        retrieved = date.fromisoformat(item["retrieved_at"])
        for key, value in item.items():
            if key.endswith("source_url") and value:
                required(value.startswith("https://") and " " not in value, table, n, key)
            if value and (key.endswith("published_at") or key == "event_date"):
                # No post-start publications are used as dated inputs in these nine tables.
                required(date.fromisoformat(value) <= min(retrieved, CUTOFF), table, n, key)
        if table != "affiliations" or item["echl"]:
            required(item["source_url"], table, n)
    return data


def unique(data, *keys):
    mapping = {tuple(item[k] for k in keys): item for item in data}
    required(len(mapping) == len(data), "duplicate", keys)
    return mapping


def check():
    clubs = rows("clubs")
    active = {r["club"] for r in clubs}
    for key in ("club", "nhl_team_id", "name_en", "name_ru", "org_id"):
        required(len(unique(clubs, key)) == 32, key)
    required(Counter(r["conference"] for r in clubs) == {"Eastern": 16, "Western": 16}, "conference")
    required(Counter(r["country"] for r in clubs) == {"USA": 25, "CAN": 7}, "country")
    required(Counter(r["division"] for r in clubs) ==
             dict.fromkeys(["Atlantic", "Metropolitan", "Central", "Pacific"], 8), "divisions")
    for table in ("affiliations", "arenas", "owners"):
        required(unique(rows(table), "club").keys() == {(c,) for c in active}, table)
    farm = rows("affiliations")
    required(len(unique(farm, "ahl")) == 32, "AHL")
    required(len(unique([r for r in farm if r["echl"]], "echl")) == 28, "ECHL")
    for r in farm:
        required(r["ahl"] and r["ahl_source_url"], r)
        required(bool(r["echl"]) == (r["echl_evidence"] in {"agreement", "reported"}), r)
    for r in rows("arenas"):
        required(25 < float(r["latitude"]) < 55 and -125 < float(r["longitude"]) < -70, r)
        required(14000 < int(r["hockey_capacity"]) < 22000 and r["time_zone"].startswith("America/"), r)
    history = rows("history")
    unique(history, "club", "from_year")
    required({r["club"] for r in history} == active, "history")
    for club in clubs:
        seq = sorted((r for r in history if r["club"] == club["club"]), key=lambda r: r["from_year"])
        required(seq[0]["from_year"] == club["founded_year"], club)
        required(seq[-1]["name_en"] == club["name_en"] and not seq[-1]["until_year_exclusive"], club)
        required(seq[-1]["nhl_team_id"] == club["nhl_team_id"], club)
        required(next(r["from_year"] for r in seq if r["league"] == "NHL") == club["nhl_debut"], club)
        required(all(a["until_year_exclusive"] == b["from_year"] for a, b in zip(seq, seq[1:])), club)
        required(int(club["cup_final_appearances"]) >= int(club["stanley_cups"]) >= 0, club)

    result = unique(rows("results"), "club", "season")
    attendance = unique(rows("attendance"), "club", "season")
    summary = unique(rows("attendance_check"), "season")
    review = rows("attendance_review")
    unique(review, "club", "event_date")
    reviewed = Counter((r["club"], r["season"]) for r in review)
    required(len(result) == len(attendance) == 96 and result.keys() == attendance.keys(), "seasons")
    required(len(summary) == 3 and len(review) == 35, "audit size")
    for r in review:
        required((r["visitor"], r["season"]) in result and (r["club"], r["season"]) in result, r)
        required(r["resolved"] in (r["reported_home"], r["reported_away"]), r)
    for key, r in result.items():
        w, l, ot = map(int, (r["wins"], r["losses"], r["ot_losses"]))
        required(w + l + ot == int(r["gp"]) == 82 and w * 2 + ot == int(r["points"]), r)
        required(0 <= int(r["regulation_wins"]) <= w, r)
        required(int(r["playoff_wins"]) // 4 == int(r["playoff_series_won"]), r)
        a = attendance[key]
        required(int(a["designated_home_gp"]) == 41 and int(a["games_crosschecked"]) == reviewed[key], a)
        required(int(a["p10"]) <= int(a["median"]) <= int(a["p90"]), a)
        required(round(int(a["attendance_total"]) / 41, 2) == float(a["attendance_per_game"]), a)
    for season, winner, playoff_games in (("20232024", "FLA", 88), ("20242025", "FLA", 86), ("20252026", "CAR", 82)):
        season_clubs = (active - {"UTA"}) | {"ARI"} if season == "20232024" else active
        required({c for c, s in result if s == season} == season_clubs, season)
        def total(data, key):
            return sum(int(data[c, season][key]) for c in season_clubs)
        required(total(result, "goals_for") == total(result, "goals_against"), season, "goals")
        required(total(result, "wins") == 1312, season, "wins")
        required(total(result, "playoff_qualified") == 16 and total(result, "playoff_series_won") == 15, season)
        required(total(result, "playoff_wins") == total(result, "playoff_losses") == playoff_games, season, "playoffs")
        required(int(result[winner, season]["playoff_wins"]) == 16, winner, season)
        a = summary[season,]
        required(int(a["official_gp"]) == int(a["sample_gp"]) == total(attendance, "designated_home_gp"), season)
        required(int(a["computed_attendance"]) == total(attendance, "attendance_total"), season)
        required(int(a["games_crosschecked"]) == total(attendance, "games_crosschecked"), season)
        required(int(a["computed_attendance"]) - int(a["official_attendance"]) == int(a["delta"]), season)
        required(abs(int(a["delta"])) / int(a["official_attendance"]) < .0001, season, "attendance mismatch")
    return "32 clubs, 32 arenas, 32 AHL, 28 ECHL, 96 team-seasons, 3936 games, 35 attendance reviews"


if __name__ == "__main__":
    print(check())
