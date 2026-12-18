"""Run from research/skills3 with python -m ru.test_inputs, with the local source package."""
from collections import Counter
from unittest.mock import patch
import ru


def check():
    players, seasons, games = ru.load()
    assert len({p["id"] for p in players}) == len(players)
    assert len({(x["id"],x["season"],x["observedLeague"]) for x in seasons}) == len(seasons)
    assert len({(x["id"],x["game"],x["observedLeague"]) for x in games}) == len(games)
    assert all(not x["club"] or "1900" < x["registrationPublished"] < ru.CUT for x in players)
    assert all(not x["contractThrough"] or x["club"] for x in players)
    assert all(x["hand"] in {"L","R",None} for x in players)
    assert all(x["date"] < ru.CUT and x["season"] <= 2025 for x in games)
    assert all(x["season"] <= 2025 and x["gp"] > 0 for x in seasons)
    assert all(0 < x["seconds"] <= x["gp"]*3900 for x in seasons if "seconds" in x)
    assert all(x["shots"] >= x["goals"] for x in seasons if {"goals","shots"} <= x.keys())
    holds = {x["id"] for x in players if x["identityStatus"].startswith("PAIR_REVIEW")}
    assert holds.isdisjoint(x["id"] for x in seasons+games)
    assert {x["id"] for x in seasons+games} <= {p["id"] for p in players}
    old = {(x["id"],x["season"],x["observedLeague"]):x for x in seasons}
    assert old["aim",2024,"KHL"]["seconds"] == 66 * (18*60+18)
    assert old["aim",2024,"KHL"]["assists"] == 26
    assert old["sim100126",2025,"KHL"]["seconds"] == 50108
    current = ru.future()
    assert len({x["id"] for x in current}) == len(current)
    assert all(x["season"] == 2026 and not {"club","sourceClub","team","status","award","injury"} & x.keys() for x in current)
    original = ru._game

    def altered(name):
        assert name not in {"PlayerEvidence","PlayerContext","LeagueSkillInputs","PlayerMeasurements"}
        for r in original(name):
            if name == "PlayerRates" and r["season"] == "2026":
                continue
            if name == "VhlAudit":
                r.update(status="excluded",vhl="excluded",jersey="excluded")
            if name == "SeasonReview":
                r.update(start020="excluded")
            yield r

    with patch.object(ru, "_game", altered):
        assert ru.future() == []
        assert ru.load() == (players, seasons, games)
    print("PASS", Counter(p["league"] for p in players), len(seasons), len(games), len(current))


if __name__ == "__main__":
    check()
