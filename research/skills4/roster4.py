"""Separate game slots, playing teams and dated registration evidence on 2026-08-01.

Read-only join. The game and rating calculations never read this table.
"""
from collections import Counter, defaultdict
from datetime import date
import gzip

from inputs4 import GAME, L, PREV, csvout, index, load, people

NHL_ROSTER = {"regular", "bench", "reserve"}


def clubs():
    # LeagueData.Teams preserves LeagueClubs order. Registry7.Keys appends
    # Regions7 sorted by persistent VHL key, not VhlClubs file order.
    top = [r["club"] for r in load(GAME / "LeagueClubs.csv", ";")]
    farms = {int(r["id"]): r for r in load(GAME / "VhlClubs.csv", ";")}
    lower = sorted(int(r["vhl"]) for r in load(GAME / "Regions7.csv", ";"))
    assert len(top) == 22 and lower == sorted(farms) == list(range(77, 107))
    keys = list(range(len(top))) + lower
    names = top + [farms[k]["name"] for k in lower]
    assert len(set(names)) == len(keys)
    return keys, names, farms


def bottom_clubs(cohorts, nhl):
    # Same frozen, in-club denominator as the NHL rows in review4.py.
    selected = defaultdict(list)
    flags = {}
    for i, c in cohorts.items():
        if c["league"] != "NHL":
            flags[i] = int(c["bottom"])
        elif nhl[i]["status"] in NHL_ROSTER:
            selected[c["position"]].append((float(c["v3"]), i))
    assert sum(map(len, selected.values())) == 996
    for group in selected.values():
        for number, (_, i) in enumerate(sorted(group)):
            flags[i] = int(number < len(group) // 3)
    return flags


def build():
    keys, names, farms = clubs()
    old = index(load(PREV / "old341/g42.csv", ";"))
    players = index(load(GAME / "LeaguePlayers.csv", ";"))
    reserves = index(load(GAME / "VhlReserve.csv", ";"))
    profiles = index(load(L / "Profiles.csv"))
    nhl = index(load(L / "NhlScope.csv"))
    flags = bottom_clubs(index(load(L / "Cohorts.csv")), nhl)
    raw = gzip.decompress((GAME / "artifacts/Skills342.gz").read_bytes()).decode().splitlines()
    assert raw[0] == "PlayerSkills-v4/28-20/2|2026-08-01|3760|3623"
    prior = gzip.decompress((PREV / "Skills341.gz").read_bytes()).decode().splitlines()
    frozen = {r[0]: r[18] for r in (line.split("|") for line in prior[3:])}
    rows = []
    for line in raw[3:]:
        r = line.split("|")
        i, league, rid, position = r[:4]
        p, identity = profiles[i], people[i]
        assert (league, rid, position) == (p["league"], p["rating_id"], p["position"])
        assert frozen[i] == r[18]
        slot = key = farm = None
        farm_club = evidence_club = publication = source = None
        if league == "NHL":
            x = nhl[i]
            assert x["club"] == p["club"] and x["status"] == p["status"]
            # Club codes and rights in NhlScope do not prove a dated announcement.
            game_club = x["club"] or None
            playing_club = game_club if x["status"] in NHL_ROSTER else None
            origin = "NhlScope"
            mismatch = None
        else:
            slot = int(r[18])
            assert 0 <= slot < len(keys)
            key, game_club = keys[slot], names[slot]
            origin = "Skills342"
            old_farm = int(old[i]["farm"])
            if league == "KHL":
                assert old_farm == 0 and slot == int(old[i]["team"]) == int(players[i]["club"])
                playing_club = game_club
            else:
                assert league == "VHL"
                farm = old_farm
                parent = int(farms[farm]["khl"])
                assert int(old[i]["team"]) == parent and key in (farm, parent)
                # The three reassigned KHL entries originate in LeaguePlayers.
                if i in reserves:
                    assert int(reserves[i]["vhl"]) == farm
                else:
                    assert int(players[i]["club"]) == parent and i in {"sim100464", "sim100465", "sim100467"}
                farm_club = farms[farm]["name"]
                # PlayingV7 uses AffiliateId while a player is assigned there.
                # A KHL office slot is not a mismatch with its own VHL squad.
                playing_club = farm_club
            assert p["club"] == (identity.get("club") or "")
            evidence_club = p["club"] or None
            publication = identity.get("registrationPublished")
            source = identity.get("registrationSource")
            assert bool(evidence_club) == bool(publication) == bool(source)
            if publication:
                assert date.fromisoformat(publication) < date(2026, 8, 1)
                assert p["status"] in {"dated_announcement", "dated_report"}
            mismatch = int(playing_club != evidence_club) if evidence_club else None
        rows.append(dict(id=i, rating_id=rid, league=league, position=position, name=p["name"],
                         game_slot=slot, club_key=key, game_club=game_club, game_source=origin,
                         farm_id=farm, farm_club=farm_club, playing_club=playing_club,
                         profile_club=p["club"], dated_club=evidence_club, status=p["status"],
                         published=publication, source=source, mismatch=mismatch, bottom_clubs=flags.get(i)))
    assert len(rows) == len(index(rows)) == len(profiles) == 3760
    assert all(r["game_club"] for r in rows if r["league"] != "NHL")
    csvout("Roster", rows)
    for league in ("KHL", "VHL", "NHL"):
        group = [r for r in rows if r["league"] == league]
        print(league, "profiles", len(group), "game", sum(bool(r["game_club"]) for r in group),
              "playing", sum(bool(r["playing_club"]) for r in group),
              "farm", sum(bool(r["farm_club"]) for r in group),
              "dated match/mismatch (0/1), unavailable (None)", Counter(r["mismatch"] for r in group),
              "bottom", sum(r["bottom_clubs"] == 1 for r in group))


if __name__ == "__main__":
    build()
