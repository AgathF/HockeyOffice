"""Historical KHL/VHL inputs. future() is a separate, potential-only projection."""
from collections import defaultdict
from datetime import date
from pathlib import Path
import csv
import json
import re

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
BASE = REPO.parent
G3 = BASE / "Research-G3"
DATA = BASE / "Data-G31-v2/private"
SNAP = DATA / "baseline/snapshot"
VER = DATA / "verified"
NHL = BASE / "Research-NHL-v2/research/nhl/local/NHL-Opening-v2/exports/csv"
CUT = "2026-08-01"
LEAGUES = {"KHL", "VHL"}
STATS = "games seconds goals assists shots saves minor blocks hits draws wins takeaways intercepts".split()


def _read(folder, name, sep=","):
    with (folder / (name + ".csv")).open(encoding="utf-8-sig", newline="") as stream:
        yield from csv.DictReader(stream, delimiter=sep)


def _game(name):
    return _read(REPO, name, ";")


def _index(rows, key="player_id"):
    result = {}
    for row in rows:
        assert row[key] not in result, row[key]
        result[row[key]] = row
    return result


def _seasons(people, observations, vhl):
    history = _historic(people)
    for r in _game("VhlReserve"):
        k = r["id"]
        if int(r["games25"]) <= 0 or people[k]["identityStatus"].startswith("PAIR_REVIEW"):
            continue
        row = dict(id=k, season=2025, observedLeague="VHL", source=r["source"],
                   gp=int(r["games25"]), feed="VhlReserve:games25")
        val = _num(r["pointsOrSavePct25"])
        if people[k]["position"] == "G":
            row["svPct"] = val / 100
        else:
            row["points"] = val
        history.setdefault((k, 2025, "VHL"), row)

    cross = _index((x for x in _read(NHL, "ScaleProfiles", ";") if x["league"] == "KHL"
                    and x["season"] == "20252026" and x["points_basis"] == "club_match_centre"), "person_id")
    times = _index(_read(HERE.parent / "khl", "goalie_toi"), "id")
    rates = _index((x for x in _game("PlayerRates") if x["season"] == "2025"), "id")
    peers = []
    for obs in observations:
        k, lg = obs["player_id"], obs["league"]
        if obs["feed"] not in ("K25", "S25"):
            continue
        row = dict(id=k, season=2025, observedLeague=lg, source=obs["reference"],
                   feed=obs["feed"], **_select(obs, STATS))
        if lg == "KHL":
            x = rates[k]
            assert obs["event"] == "R" + x["sourcePlayerId"]
            row.update(_select(x, ("pim","shifts","ppGoals","plusMinus","shutouts")))
            if k in cross:
                # Replace the whole score/exposure block, never average two reports.
                r = cross[k]
                assert r["source_key"] == obs["rec_id"]
                row.update(_select(r, ("games","goals","assists","shots","hits","blocks")))
                row["seconds"] = round(_num(r["minutes"])*60)
                row.update(feed="K25+club_match_centre", source=obs["reference"]+" | "+r["crosscheck_url"])
                if row["gp"] != int(x["games"]):
                    for f in ("minor","pim","shifts","ppGoals","plusMinus","draws","drawsWon"):
                        row.pop(f, None)  # do not mix different GP denominators
            if k in times:
                t = times[k]
                assert t["season"] == "2025" and all(row[f] == int(t[f]) for f in ("gp","shots","saves"))
                row["seconds"] = int(t["seconds"])
                row.update(feed="K25+goalie_toi", source=obs["reference"]+" | "+t["source"])
            peers.append((row, obs["team"]))
        history[k,2025,lg] = row
    for r in vhl.extra():
        k = r["id"]
        if k not in people or people[k]["identityStatus"].startswith("PAIR_REVIEW"):
            continue
        assert r["role"] == people[k]["position"] and r["season"] <= 2025
        row = {f:v for f,v in r.items() if f not in ("team","role")}
        row.update(observedLeague="VHL", feed="VHL_annual")
        history[k, r["season"], "VHL"] = row
        if "partnerP60" not in row:
            peers.append((row, r["team"]))
    _peers(peers)
    return {key:row for key,row in sorted(history.items())
            if not people[key[0]]["identityStatus"].startswith("PAIR_REVIEW")}


def _games(people, observations, vhl):
    canonical = {r["event"]:r["canonical"] for r in _read(SNAP,"events")}
    matches = {}
    shootouts = defaultdict(list)
    for r in observations:
        if r["feed"] not in ("protocol", "club", "series"):
            continue
        k, day, lg = r["player_id"], r["observed_on"], r["league"]
        code = canonical[r["event"]]
        # Keep the canonical protocol ID. H-prefixed boxes only have a club ID.
        game = code[1:] if code.startswith("P") else code
        key = (k, lg, day)
        if r["feed"] == "series":
            shootouts[key].append(r)
            continue
        assert "2025-08-01" <= day < CUT and key not in matches
        matches[key] = dict(id=k, season=2025, date=day, game=game,
                            observedLeague=lg, source=r["reference"], **_select(r, STATS))
    for r in vhl.games():
        k = r["id"]
        if k not in people or people[k]["identityStatus"].startswith("PAIR_REVIEW"):
            continue
        key = (k, "VHL", r["date"])
        assert "2025-08-01" <= r["date"] < CUT and r["season"] == 2025
        if key in matches:
            assert matches[key]["game"] == str(r["game"])
        matches[key] = dict(r, observedLeague="VHL", game=str(r["game"]))
    for key, rows in shootouts.items():
        first = rows[0]
        item = matches.setdefault(key, dict(id=key[0], observedLeague=key[1], date=key[2],
                                            season=2025, game=first["event"][1:],
                                            source=first["reference"], segment="shootout_only"))
        item.update(shootoutAttempts=sum(int(x["attempts"]) for x in rows),
                    shootoutWon=sum(int(x["successful"]) for x in rows),
                    shootoutSource=first["reference"])
    return list(matches.values())


def _details(seasons, games, observations):
    # Subsamples provide only metrics absent from full-season rows. No repeated shots/GP.
    boxes = defaultdict(list)
    for game in games:
        boxes[game["id"],game["season"],game["observedLeague"]].append(game)
    career = {r["player_id"]:r for r in observations if r["feed"] == "career"}
    review = _index((x for x in _game("SeasonReview") if x["league"] == "КХЛ"
                     and x["takeaways"] and x["intercepts"] and int(x["iceSeconds"]) > 0), "id")
    for r in _capture("hawk"):
        k = r["id"]
        row = seasons.get((k,2025,"KHL"))
        parts = [s for s in r["splits"] if s[0] == 2025]
        if not parts or k in review or row is None:
            continue
        if any(row.get(field) != sum(s[i] for s in parts) for i,field in enumerate(("gp","goals","assists"),2)):
            continue
        if all(s[10] > 0 and s[13] is not None and s[14] is not None for s in parts):
            review[k] = dict(takeaways=sum(s[13] for s in parts), intercepts=sum(s[14] for s in parts),
                             games=row["gp"], iceSeconds=sum(s[10] for s in parts), source=r["source"])
    for (k, year, lg), row in seasons.items():
        games_in_scope = boxes[k,year,lg]
        for field in ("takeaways","intercepts"):
            if lg == "KHL" and year == 2025 and k in review:
                # The club's full regular season has its own exposure; start020 never enters.
                r = review[k]
                row[field] = int(r[field])
                row[field+"Seconds"] = int(r["iceSeconds"])
                row[field+"Games"] = int(r["games"])
                row[field+"Source"] = r["source"]
                continue
            sample = [g for g in games_in_scope if field in g and g.get("seconds",0)>0]
            if sample:
                row[field] = sum(g[field] for g in sample)
                row[field+"Seconds"] = sum(g["seconds"] for g in sample)
                row[field+"Games"] = len(sample)
                row[field+"Source"] = "PlayerGameStats: " + field
        if year == 2025 and k in career and lg == "KHL":
            r = career[k]
            assert r["observed_on"] == "2026-07-22"
            row.update(shootoutWon=int(r["successful"]), shootoutAttempts=int(r["attempts"]),
                       shootoutScope="career_through_2025_26", shootoutSource=r["reference"])
        else:
            series = [g for g in games_in_scope if "shootoutAttempts" in g]
            if series:
                row.update(shootoutWon=sum(g["shootoutWon"] for g in series),
                           shootoutAttempts=sum(g["shootoutAttempts"] for g in series),
                           shootoutScope="sample", shootoutSource=" | ".join(sorted({g["shootoutSource"] for g in series})))
        captained = [g for g in games_in_scope if g.get("captain")]
        if captained:
            row.update(captain=1, captainGames=len(captained), captainSource=captained[0]["source"])


def load():
    """Return candidates, one regular-season record per year and league, and individual match evidence."""
    import vhl
    people = _players()
    if hasattr(vhl, "announcements"):
        for r in vhl.announcements():
            assert "1900" < r["published"] < CUT
            p = people[r["id"]]
            assert p["league"] == "VHL" and p["club"] in (None, r["club"])
            p.update(club=r["club"], registrationStatus="dated_announcement",
                     registrationSource=r["source"], registrationPublished=r["published"],
                     contractThrough=r.get("contractThrough"))
    observations = [r for r in _read(SNAP,"observations")
                    if r["league"] in LEAGUES and r["player_id"] in people
                    and r["source_season"] == "2025/26" and r["observed_on"] < CUT
                    and not people[r["player_id"]]["identityStatus"].startswith("PAIR_REVIEW")]
    seasons = _seasons(people, observations, vhl)
    games = _games(people, observations, vhl)
    _details(seasons, games, observations)
    for row in seasons.values():
        assert row["gp"] > 0 and row["season"] <= 2025, row
        for a,b in (("drawsWon","draws"), ("saves","shots"), ("shootoutWon","shootoutAttempts")):
            if a in row:
                assert 0 <= row[a] <= row[b], row
    return list(people.values()), list(seasons.values()), sorted(games,key=lambda x:(x["date"],x["game"],x["id"]))


def _num(v):
    x = float(v)
    return int(x) if x.is_integer() else x


def _select(row, fields):
    return {{"games": "gp", "wins": "drawsWon"}.get(f, f): _num(row[f])
            for f in fields if row.get(f) not in (None, "")}


def _capture(name):
    with (HERE/"local"/(name+".jsonl")).open(encoding="utf-8-sig") as src:
        for line in src:
            if line.strip():
                yield json.loads(line)


def _panel(people, result):
    """Official tournament period 03 Sep 2024–23 Mar 2025, no playoffs."""
    tournament = "https://www.championat.com/hockey/_superleague/tournament/5974/"
    for r in _capture("khl24"):
        k = r["id"]
        assert k in people and people[k]["position"] != "G"
        assert 0 < r["gp"] <= 72 and 0 <= r["goals"] + r["assists"] <= 100
        teams = r.pop("teams")
        urls = [tournament+"statistic/player/goalpass/"] + [
            tournament+f"teams/{t}/{page}/" for t in teams for page in ("players","pstat")
            if page == "players" or "pim" in r]
        result[k,2024,"KHL"] = dict(r, season=2024, observedLeague="KHL", feed="Championat24",
                                    source=" | ".join(urls), identity_rule="name_dob_position_club")
    hawk = HERE/"local/hawk.jsonl"
    if not hawk.exists():
        return
    for sample in _capture("hawk"):
        k = sample["id"]
        anchor = result[k,2024,"KHL"]
        seasons = defaultdict(list)
        for split in sample["splits"]:
            y = int(split[0])
            assert 2022 <= y <= 2025
            if split[1]:  # no unlabelled rows, including duplicate Dragons totals
                seasons[y].append(split[1:])
        for y in (2024,2023,2022):
            rows = seasons.get(y)
            if not rows:
                if y == 2024:
                    break
                continue
            if len({r[0] for r in rows}) != len(rows):
                raise ValueError(f"{k}: repeated club split")
            cols = ("gp","goals","assists","plusMinus","pim","shots","draws","drawsWon",
                    "seconds","hits","blocks","takeaways","intercepts")
            totals = {f:sum(vs) for f,vs in zip(cols,zip(*(r[1:] for r in rows))) if None not in vs}
            assert totals["gp"] > 0 and totals["gp"] <= 72
            if y == 2024 and any(anchor[f] != totals.get(f) for f in ("gp","goals","assists")):
                break
            if not totals.get("seconds"):
                continue
            if totals.get("drawsWon",0) > totals.get("draws",0) or totals.get("shots",999) < totals["goals"]:
                raise ValueError(f"{k}: inconsistent totals")
            if y == 2022:
                totals.pop("intercepts",None)  # all-zero column without a confirmed recording policy
            src = sample["source"]
            if y == 2024:
                src += " | " + anchor["source"]
            result[k,y,"KHL"] = dict(id=k, season=y, observedLeague="KHL",
                                     source=src, identity_rule="G31_match_or_key+2024_gp_g_a",
                                     feed="Hawk_REG", **totals)


def _body():
    # G3 already reconciled names between archives. Do not copy the 2026/27 roster values.
    archive = defaultdict(set)
    for league in ("KHL", "VHL", "MHL"):
        data = json.loads((G3 / f"inputs/history-{league}.json").read_text(encoding="utf-8-sig"))
        for club in data:
            if club.get("season") != "2025-2026":
                continue
            for name, pos, year, size, mass, *_ in club["players"]:
                if not mass.isdigit():
                    continue
                ft = re.fullmatch(r"(\d)'(\d+)\"", size)
                if ft:
                    cm = round((int(ft[1])*12 + int(ft[2])) * 2.54)
                    kg = round(int(mass) * .45359237)
                elif size.isdigit():
                    cm, kg = int(size), int(mass)
                else:
                    continue
                if 150 <= cm <= 220 and 50 <= kg <= 135:
                    archive[club["url"], name, year, pos].add((cm, kg))
    values = defaultdict(list)
    for r in _read(G3 / "opening", "position-evidence"):
        if (r["field"], r["source_season"], r["precision"]) != ("profile", "2025/26", "season"):
            continue
        name, year, h, _, pos = r["observation"].split(" · ")
        pairs = archive[r["url"], name, year, pos]
        if len(pairs) == 1:
            cm, kg = next(iter(pairs))
            if abs(cm - int(h.split()[0])) <= 1:
                values[r["player_id"]].append((cm, kg, r["url"]))
    result = {}
    for k, entries in values.items():
        hs, ws, _ = zip(*entries)
        if max(hs)-min(hs) <= 1 and max(ws)-min(ws) <= 1:
            result[k] = entries[0]
    return result


def _players():
    card = _index(_read(VER / "archive", "id-map"))
    fit = _index(_read(VER / "archive", "position-fit"))
    holds = {(r["player_id"], r["field"]) for r in _read(VER / "archive", "field-holds")}
    sources = _index(_read(VER / "archive", "sources"), "source_id")
    proofs = defaultdict(list)
    for r in _read(VER / "archive", "position-proof"):
        src = sources[r["source_id"]]
        if src["observed_on"] < CUT and src["source_season"] <= "2025/26":
            proofs[r["player_id"], r["field"]].append(src["reference"])
    deals = _index(r for r in _read(BASE / "Research-G4-Pay", "contracts")
                   if r["cutoff"] == "dated" and r["confidence"] == "official"
                   and r["as_of"] == CUT and "1900" < r["published_on"] < CUT)
    registry = _index(_read(NHL, "Players", ";"), "nhl_id")
    links = _index((x for x in _read(NHL, "PlayerIdentities", ";")
                    if x["status"] == "matched" and x["existing_id"]), "existing_id")
    bodies = _body()
    people = {}
    for r in _read(VER / "inputs", "people"):
        if r["league"] not in LEAGUES:
            continue
        k = r["player_id"]
        info, slots = card[k], fit.get(k)
        if slots is None:
            assert info["action"] == "PAIR_REVIEW"
            slots = {"as_of": CUT}
        assert slots["as_of"] == CUT and r["start_day"] == "0"
        pos = r["game_position"]
        born = date.fromisoformat("-".join(r["birth_source_raw"].split(".")[::-1])).isoformat()
        if info["age_status"] == "date_conflict":
            born = born[:4]
        n = links.get(k, {}).get("nhl_id")
        if n and registry[n]["birth_date"] != born:
            n = None
        deal = deals.get(k, {})
        cm, kg, url = bodies.get(k, (None, None, None))
        if info["action"] != "REVIEW":
            cm = kg = url = None
        hand_field = "catches" if pos == "G" else "shoots"

        def accepted(field):
            return slots[field] if proofs[k, field] and (k, field) not in holds else ""

        hand = accepted(hand_field) or None
        strengths = {f: accepted(f) for f in ("LW", "C", "RW", "LD", "RD", "G")}
        primary = [f for f in ("LW", "C", "RW") if strengths[f] == "3"]
        role = primary[0] if pos == "F" and len(primary) == 1 else pos
        people[k] = dict(id=k, name=r["name"], league=r["league"], position=pos,
                         birth=born, height=cm, weight=kg, hand=hand, club=deal.get("club"),
                         source=info["birth_reference"], physicalSource=url,
                         handSource=proofs[k, hand_field][0] if hand else None,
                         position_raw=role, positionFit="".join(v or "?" for v in strengths.values()),
                         positionSource=proofs[k, role][0] if role != pos else None,
                         identityStatus=info["action"] + ("|" + info["flags"] if info["flags"] else ""),
                         registrationStatus="dated_announcement" if deal else "candidate_unverified",
                         registrationSource=deal.get("source"), registrationPublished=deal.get("published_on"),
                         contractThrough=int(deal["verified_end"]) if deal.get("verified_end") else None,
                         nhl_id=n)
    # Every VhlAudit alias is a pointer only. No December status or club is used.
    assert all((r["khlId"] or r["id"]) in people for r in _game("VhlAudit"))
    return people


def _peers(rows):
    """Leave-one-out rates for the available teammates, not a reconstruction of lines."""
    peers = defaultdict(list)
    for row, team in rows:
        if team and team != "Все команды" and {"goals","assists","seconds"} <= row.keys() and "saves" not in row:
            peers[row["observedLeague"], row["season"], team].append(row)
    for row, team in rows:
        others = [p for p in peers[row["observedLeague"], row["season"], team] if p["id"] != row["id"]]
        seconds = sum(p["seconds"] for p in others)
        if len(others) >= 8 and seconds >= 36000:
            row["partnerP60"] = round(3600 * sum(p["goals"]+p["assists"] for p in others) / seconds, 6)
            row["partnerCount"] = len(others)


def future():
    """The ONLY projection of ongoing-season performance. No identities beyond game ID."""
    data = []
    for r in _game("PlayerRates"):
        if r["season"] != "2026":
            continue
        row = dict(id=r["id"], season=2026, observedLeague="KHL", source="PlayerRates.csv#2026",
                   **_select(r, "games goals assists shots saves seconds hits blocks draws drawsWon pim shifts ppGoals plusMinus shutouts".split()))
        if "saves" in row:
            row.pop("goals", None)
            row.pop("assists", None)
            if r["sourceClub"] == "Все команды":
                row.pop("seconds", None)  # aggregated goalie time is unreliable
        data.append((row, r["sourceClub"]))
    _peers(data)
    return [row for row, _ in data]


def _historic(people):
    """Regular season only. Aggregate separate team splits, not overlapping sources."""
    result = {}
    by_nhl = {p["nhl_id"]: p for p in people.values() if p["nhl_id"]}
    career = _index(_read(NHL, "EqCareers", ";"), "nhl_id")
    for r in _read(NHL, "EqObservations", ";"):
        n, season = r["nhl_id"], int(r["year"])
        if n not in by_nhl or r["league"] != "KHL" or season > 2025 or int(r["gp"]) <= 0:
            continue
        p, source = by_nhl[n], career[n]
        if source["birth_date"] != p["birth"] or source["position"] != p["position"]:
            continue
        k = p["id"]
        row = dict(id=k, season=season, observedLeague="KHL", source=source["source_url"],
                   feed="EqObservations", **_select(r, ("gp","goals","assists")))
        if r["minutes"]:
            row["seconds"] = _num(r["minutes"]) * 60
        if r["save_pct"]:
            row["svPct"] = _num(r["save_pct"])
        result[k,season,"KHL"] = row
    for table, fieldmap in [("PlayerHistory", {"gp":"gp","g":"goals","a":"assists","pim":"pim"}),
                            ("GoalieHistory", {"games":"gp","shots":"shots","saves":"saves","seconds":"seconds"})]:
        grouped = defaultdict(list)
        for r in _game(table):
            k = r.get("id") or r["player"]
            lg = {"КХЛ":"KHL", "ВХЛ":"VHL"}.get(r.get("league", "КХЛ"))
            season = int(r["season"].split("/")[0])
            if k not in people or not lg or season > 2025 or r["stage"] != "РЧ":
                continue
            if (people[k]["position"] == "G") != (table == "GoalieHistory"):
                continue
            grouped[k, season, lg].append(r)
        for (k, season, lg), rows in grouped.items():
            if len({r["club"] for r in rows}) != len(rows):
                raise ValueError(f"duplicate club split: {k} {season}")
            summed = {v:sum(_num(r[f]) for r in rows) for f,v in fieldmap.items() if all(r[f] for r in rows)}
            if summed.get("gp", 0) > 0:
                result[k,season,lg] = dict(id=k, season=season, observedLeague=lg,
                                            source=" | ".join(sorted({x["source"] for x in rows})),
                                            feed=table, **summed)
    _panel(people, result)
    for r in _read(NHL, "EqMinutes", ";"):
        n = r["nhl_id"]
        if r["league"] != "KHL" or n not in by_nhl or int(r["year"]) >= 2025:
            continue
        key = (by_nhl[n]["id"], int(r["year"]), "KHL")
        row = result.get(key)
        if row and row["gp"] == int(r["gp"]) and "seconds" not in row and r["atoi_seconds"]:
            row["seconds"] = _num(r["atoi_seconds"]) * row["gp"]
            row["source"] += " | " + r["source_url"]
    return result
