"""Read back the v3 roster tables without rebuilding v2 or consulting today's rosters."""
import csv
import sys
from collections import Counter
from pathlib import Path


def check(path):
    def index(name, key="nhl_id"):
        with (path / (name + ".csv")).open(encoding="utf-8-sig", newline="") as src:
            rows = list(csv.DictReader(src, delimiter=";"))
        table = {r[key]: r for r in rows}
        assert len(rows) == len(table) and "" not in table, name
        return table

    persons, teams, projection, terms, audit, rights = [index(t) for t in
        ("PlayerAvailability", "OpeningRosterAugust", "ProjectedSeasonRoster",
         "AugustTermReviews", "AugustOrganizationAudit", "AugustRights")]
    summary = index("AugustClubSummary", "club")
    assert len(summary) == 32 and len(persons) == 2328 and len(teams) == 1306
    assert len(audit) == 158 and len(terms) == 566 and len(rights) == 2027
    assert projection.keys() <= teams.keys() <= rights.keys() <= persons.keys()
    assert len({r["person_id"] for r in persons.values()}) == len(persons)
    for k, row in teams.items():
        assert row["club"] == row["rights_owner"] == row["contract_owner"] == rights[k]["rights_owner"]
        assert row["as_of"] == "2026-08-01" and not row["free_agent_status"]
        assert row["confirmed_registration"] == row["auto_import"] == row["auto_relief"] == "0"
        assert not row["ltir_approved"] and row["organization_url"]
        assert row["start_season"] <= "20262027" <= row["end_season"]
        for col in ("availability_event_date", "availability_published_at", "signed_date",
                    "organization_published_at", "last_move_date"):
            assert row[col] <= row["as_of"], (k, col)
    assert Counter(x["camp_status"] for x in teams.values()) == dict(
        projected_candidate=996, reserve_review=301, external_hold=2, unavailable_or_medical_review=7)
    for club, row in summary.items():
        candidates = [x for x in projection.values() if x["club"] == club]
        play = [x for x in candidates if x["selected"] == "1"]
        assert len(candidates) == int(row["camp_candidates"])
        assert len(play) == len({(x["slot"], x["line"]) for x in play})
        assert Counter(x["slot"] for x in play) == Counter(
            LW=4, C=4, RW=4, LD=3, RD=3, G=2, BENCH=int(row["bench"]))
        assert sum(x["club"] == club for x in teams.values()) == int(row["spcs"])
    assert sum(x["selected"] == "1" for x in projection.values()) == 727
    assert sum(x["scope"] == "continuity" and x["old_issue"] == "term_unverified" for x in audit.values()) == 82
    assert sum(x["usable"] == "0" for x in terms.values()) == 26
    assert sum(bool(x["old_lineup_issue"]) for x in terms.values()) == 455
    assert sum("cap_proxy" in x["old_lineup_issue"] and x["usable"] == "1" for x in terms.values()) == 375
    assert teams["8485470"]["club"] == "WSH" and teams["8485470"]["signing_club"] == "BUF"
    assert teams["8484183"]["club"] == "DET" and rights["8484183"]["draft_club"] == "NSH"
    assert teams["8483841"]["club"] == "NJD" and terms["8483841"]["guaranteed_min_usd"] == "200000"
    assert teams["8473575"]["availability_published_at"] == "2026-06-28"
    assert teams["8474565"]["ltir_status"] == "reported_only"
    assert not any(k in projection for k in ("8473575", "8474565", "8484183", "8483841"))
    assert rights["8484434"]["draft_club"] == "MIN"
    assert persons["8484325"]["free_agent_status"] == "UFA" and persons["8484325"]["actual_team"] == "SC Bern"
    assert persons["8485035"]["outside_contract"] == "1" and not persons["8485035"]["contract_owner"]
    assert sum(x["state"] == "unresolved" for x in persons.values()) == 0
    for i in ("8475763","8476899","8479383","8481004","8476856"):
        assert persons[i]["state"]=="UFA" and not persons[i]["actual_team"] and not rights[i]["rights_owner"]
        assert persons[i]["availability"]=="review" and i not in projection
    assert rights["8476856"]["market_confidence"]=="low"
    print("Roster readback OK: 32 clubs, 2328 people, 1306 agreements, 996 candidates, 727 slots.")


if __name__ == "__main__":
    check(Path(sys.argv[1]))
