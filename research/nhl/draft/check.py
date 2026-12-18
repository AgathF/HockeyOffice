"""Self-contained checks for HockeyOffice draft event tables, Python 3.10+."""
from __future__ import annotations

import csv
import json
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from urllib.parse import urlparse

ROOT = Path(__file__).resolve().parent
LIMIT = date(2026, 8, 1)
CLUBS = set("ANA BOS BUF CAR CBJ CGY CHI COL DAL DET EDM FLA LAK MIN MTL NJD NSH NYI NYR OTT PHI PIT SEA SJS STL TBL TOR UTA VAN VGK WPG WSH".split())


def load(name: str) -> list[dict[str, str]]:
    with (ROOT / name).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def validate() -> dict:
    events, links = {}, {}
    people = defaultdict(set)
    dates = defaultdict(set)
    slots = Counter()
    for file in ("picks.csv", "archive.csv", "links.csv", "archive_links.csv",
                 "signings.csv", "archive_signings.csv", "forfeited.csv"):
        for i, row in enumerate(load(file), start=2):
            token = f"{file}#{i}"
            require(None not in row and None not in row.values(), token)
            for column, value in row.items():
                if column.endswith("url") and value:
                    uri = urlparse(value)
                    require(uri.scheme == "https" and uri.hostname, (token, column))
            cutoff = date.fromisoformat(row["retrieved_at"])
            if row.get("event_date"):
                played = date.fromisoformat(row["event_date"])
                require(played <= min(cutoff, LIMIT), token)
                if row["published_at"]:
                    require(played <= date.fromisoformat(row["published_at"]) <= cutoff, token)
            if row.get("birth_source_published_at"):
                require(date.fromisoformat(row["birth_source_published_at"]) <= cutoff, token)
            key = int(row["year"]), int(row["overall"])
            if file == "forfeited.csv":
                require(key == (2026, 63) and row["club"] == "VGK" and key not in events, token)
                continue
            pid = row["nhl_id"]
            require(pid.isdecimal() and len(pid) == 7 and pid.startswith("84"), token)
            require(row["person_id"], token)
            if "club" in row:
                require(row["club"] in (CLUBS - {"UTA"} | {"ARI"} if key[0] == 2023
                                         and file == "archive.csv" else CLUBS), token)
            if file in ("picks.csv", "archive.csv"):
                require(key not in events and pid in row["player_url"], token)
                require(row["first_name"] and row["last_name"], token)
                require(row["position"] in {"L", "R", "C", "D", "G"}, token)
                require(row["shoots_catches"] in {"L", "R"}, token)
                require(date.fromisoformat(row["birth_date"]) < played and played.year == key[0], token)
                extra = int(key[0] == 2024 and key[1] > 64)
                require((key[1] - 1 - extra) // 32 + 1 == int(row["round"]), token)
                events[key] = row
                people[pid].add(row["person_id"])
                dates[pid].add(row["birth_date"])
                slots[key[0]] += 1
            else:
                rec = events[key]
                require(pid == rec["nhl_id"] and row["person_id"] == rec["person_id"], token)
                if "name_ru" in row:
                    require(row["birth_date"] == rec["birth_date"] and key not in links, token)
                    links[key] = row
                if "contract_type" in row:
                    require(row["contract_type"] == "ELC" and 1 <= int(row["years"]) <= 3, token)
                    require(row["event_date"] >= rec["event_date"], token)
    for yr in (2023, 2024, 2025, 2026):
        expected = set(range(1, 226 if yr == 2024 else 225))
        if yr == 2026:
            expected.remove(63)
        require({n for y, n in events if y == yr} == expected, yr)
    require(len(load("forfeited.csv")) == 1, "forfeiture")
    require(len(people) == 895 and all(len(v) == 1 for v in people.values()), "person IDs")
    require(all(len(v) == 1 for v in dates.values()), "birth dates")
    require(len({next(iter(v)) for v in people.values()}) == len(people), "shared game ID")
    require(set(links) == {k for k, r in events.items() if not r["person_id"].startswith("nhl:")}, "links")
    require(events[2023, 160]["nhl_id"] == events[2025, 141]["nhl_id"] == "8484434", "re-entry")
    require(events[2026, 12]["club"] == "NJD", "post-cutoff trade leaked into draft")
    require(events[2025, 199]["person_id"] == "sim100041", "G3 alias")
    require(events[2026, 99]["person_id"] == "sim100138", "middle initial")
    require(events[2026, 55]["position"] == "R", "position conflict")
    require(events[2026, 224]["shoots_catches"] == "R", "hand conflict")
    signed = load("signings.csv") + load("archive_signings.csv")
    require(len({(r["nhl_id"], r["event_date"]) for r in signed}) == len(signed), "duplicate signing")
    trades = load("prospect_trades.csv")
    require(len({(t["nhl_id"], t["event_date"]) for t in trades}) == len(trades), "duplicate trade")
    for t in trades:
        require(t["from_club"] in CLUBS and t["to_club"] in CLUBS and
                t["from_club"] != t["to_club"], t)
        require(t["event_type"] in {"trade", "rights_trade"}, t)
        event = date.fromisoformat(t["event_date"])
        require(event <= LIMIT and people[t["nhl_id"]] == {t["person_id"]}, t)
        require(any(r["nhl_id"] == t["nhl_id"] and r["event_date"] <= t["event_date"]
                    for r in events.values()), t)
        for prefix in ("", "tracker_"):
            source = prefix + "published_at"
            require(event <= date.fromisoformat(t[source]) <= date.fromisoformat(t["retrieved_at"]), t)
        for key in ("source_url", "tracker_url"):
            require(urlparse(t[key]).scheme == "https", t)
    g3file = ROOT.parents[3] / "Research-G3" / "players.csv"
    if g3file.is_file():
        with g3file.open(encoding="utf-8-sig", newline="") as stream:
            g3 = {r["player_id"]: r for r in csv.DictReader(stream)}
        for key, r in links.items():
            older = g3[r["person_id"]]
            require(older["name"] == r["name_ru"], (key, "name"))
            require("-".join(older["birth_source_raw"].split(".")[::-1]) == r["birth_date"], (key, "date"))
            pos = events[key]["position"]
            require(older["game_position"] == (pos if pos in {"G", "D"} else "F"), (key, "position"))
    return {"draft_events": dict(sorted(slots.items())), "unique_people": len(people),
            "links": len(links), "verified_against_G3": g3file.is_file(), "elc_events": len(signed),
            "goalie_events": sum(p["position"] == "G" for p in events.values()),
            "trade_events": len(trades),
            "explicit_rights_trades": sum(t["event_type"] == "rights_trade" for t in trades)}


if __name__ == "__main__":
    print(json.dumps(validate(), indent=2))
