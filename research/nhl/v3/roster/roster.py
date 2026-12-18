"""Close-of-day snapshot, 2026-08-01. Run after v2's 24 dossier corrections."""
import csv
import os
import sys
from collections import Counter
from datetime import date
from pathlib import Path

HERE = Path(__file__).resolve().parent
RAW = Path(os.environ.get("NHL_ROSTER3", HERE.parents[1] / "local/roster3"))
DAY = "2026-08-01"
SEASON = "20262027"
PULLED = "2026-12-18"
NEW = {"8484183": "DET", "8483841": "NJD"}  # Kiiskinen, Parent
EXTRA_AAV = {"8484183": "938333", "8483841": "850000"}
VGK = "8474565"
NYI = "8473575"


def read(base, name):
    with (base / (name + ".csv")).open(encoding="utf-8-sig", newline="") as src:
        return list(csv.DictReader(src, delimiter=";"))


def idx(base, name, key="nhl_id"):
    seq = read(base, name)
    rows = {r[key]: r for r in seq}
    assert len(rows) == len(seq) and "" not in rows, name
    return rows


def write(folder, name, seq):
    rows = list(seq)
    assert rows and len({r.get("nhl_id", r["club"]) for r in rows}) == len(rows), name
    with (folder / (name + ".csv")).open("w", encoding="utf-8-sig", newline="") as dest:
        out = csv.DictWriter(dest, rows[0], delimiter=";", lineterminator="\n")
        out.writeheader()
        out.writerows(rows)


def terms(clubs, players, contracts):
    """External observations, only the 2026/27 column of a pre-cutoff agreement."""
    data = idx(RAW, "verified_terms")
    for k, row in data.items():
        club = NEW[k] if k in NEW else contracts[k]["club"]
        assert row["club"] == club and club in clubs
        assert row["start_season"] <= SEASON <= row["end_season"]
        assert row["signed_date"] and row["signed_date"] <= DAY
        assert row["source_url"].startswith(("https://puckpedia.com/", "https://ad-migration.puckpedia.com/"))
        assert int(row["base_usd"]) + int(row["signing_bonus_usd"] or 0) == int(row["cash_usd"])
        assert min(int(row[x]) for x in ("cash_usd", "cap_hit_usd", "minor_salary_usd")) > 0
        assert row["one_way"] == str(int(row["minor_salary_usd"] == row["cash_usd"]))
        old = contracts.get(k, {})
        if row["usable"] == "1":
            assert not old.get("cash_usd") or old["cash_usd"] == row["cash_usd"], k
            assert not old.get("cap_hit_usd") or old["cap_hit_usd"] == row["cap_hit_usd"], k
        row.update(person_id=players[k]["person_id"], as_of=DAY, season=SEASON, currency="USD",
                   event_date=row["signed_date"], prior_end_season=old.get("end_season", ""),
                   prior_cap_hit_usd=old.get("cap_hit_usd", ""), prior_cash_usd=old.get("cash_usd", ""),
                   confidence="medium" if row["usable"] == "1" else "disputed",
                   method="secondary_contract_schedule", effective_scope="season_2026_27",
                   contract_type=("ELC" if k == "8484183" else "standard") if k in NEW else old["contract_type"],
                   guaranteed_min_usd="200000" if k == "8483841" else "",
                   aav_usd=EXTRA_AAV[k] if k in NEW else old["aav_usd"])
    return data


def health(k, r, injured, loans, decision):
    event = injured.get(k) or loans.get(k) or {}
    status = r["inactive_flag"] or "unknown"
    if k in injured:
        status = "reported_absence"
    if k == NYI:
        status, event = "recovery_conditional", decision
    if k == VGK:
        status, event = "ltir_reported", dict(decision, event_date="2026-07-01")
    if not event and r["availability_reference"] and r["availability_publication"] <= DAY:
        event = dict(source_url=r["availability_reference"], published_at=r["availability_publication"])
    assert event.get("published_at", "") <= DAY and event.get("event_date", "") <= DAY
    return dict(health_or_inactivity=status, availability_event_date=event.get("event_date", ""),
                availability_published_at=event.get("published_at", ""),
                availability_url=event.get("source_url", ""),
                ltir_status="reported_only" if k == VGK else "not_verified",
                ltir_approved="", auto_relief=0,
                abs_min_months=event.get("expected_absence_min_months", ""),
                abs_max_months=event.get("expected_absence_max_months", ""))


def main(src, dst):
    assert src.resolve() != dst.resolve()
    dst.mkdir(parents=True, exist_ok=True)
    clubs = idx(src, "Clubs", "club")
    p, ro, profiles, checks, co, lines, elig, injuries, loans, rights = [
        idx(src, t) for t in ("Players", "Roster", "ImportProfiles", "OrganizationReview",
                               "Contracts", "OpeningLines", "OpeningPlayers", "Injuries", "Loans", "PlayerRights")]
    assert p.keys() == ro.keys() == profiles.keys() == checks.keys()
    assert len(p) == 2328 and len(clubs) == 32 and len(co) == 1304
    assert {k for k, r in ro.items() if r["organization"]} == co.keys()
    assert sum(r["organization_basis"] == "reserve_dual_source" for r in ro.values()) == 24
    assert len(elig) == 996 and len(lines) == 727 and lines.keys() <= elig.keys()
    assert NEW.keys().isdisjoint(co) and profiles["8484183"]["name_en"] == "Jesse Kiiskinen"
    assert profiles["8483841"]["name_en"] == "Xavier Parent" and p["8483841"]["birth_date"] == "2001-03-23"
    assert rights["8483841"]["status"] == "candidate" and rights["8483841"]["qualifying_offer"] == "1"
    assert sum(x["name_as_reported"] == profiles["8484183"]["name_en"] and x["signing_club"] == "DET"
               and x["published_at"] == "2025-06-03" for x in read(src, "UnmatchedContracts")) == 1
    decisions = idx(HERE, "decisions")
    observations = terms(clubs, p, co)
    assert all(observations[k]["usable"] == "1" for k in NEW)
    placements = idx(HERE, "placements")
    market = idx(HERE, "market")
    assert set(placements) <= p.keys() and set(placements).isdisjoint(co.keys() | NEW.keys())
    assert all(x["published_at"] <= DAY and x["status"] in ("external", "retired") for x in placements.values())
    drafts = {}
    for pick in sorted(read(src, "Draft"), key=lambda x: x["event_date"]):
        assert pick["event_date"] <= DAY
        drafts[pick["nhl_id"]] = pick  # Kipkie was selected twice. Earlier picks remain in Draft.
    rights_moves = {}
    for event in sorted(read(src, "RightsTransactions"), key=lambda x: x["event_date"]):
        assert event["event_date"] <= DAY
        rights_moves[event["nhl_id"]] = event
    for k, d in decisions.items():
        assert d["club"] in clubs and d["published_at"] <= DAY
        if d["action"] == "rights_transaction":
            assert rights_moves[k]["to_club"] == d["club"] and k not in co
        else:
            assert d["club"] == (NEW[k] if k in NEW else co[k]["club"])
    active, projections, people, audits, ledger = [], [], [], [], []
    for k, r in ro.items():
        t, a, person = profiles[k], checks[k], p[k]
        club = NEW[k] if k in NEW else r["organization"]
        owner = club or r["rights_club"]
        decision, money, contract = decisions.get(k, {}), observations.get(k, {}), co.get(k, {})
        assert r["as_of"] == a["as_of"] == t["as_of"] == DAY
        assert a["latest_move"] <= DAY and a["prior_game"] <= DAY
        if k in co:
            assert club == contract["club"] == r["contract_owner"] == r["rights_club"] == a["organization"]
            assert contract["organization_status"] == "reported" and not r["free_agent_status"]
        if r["free_agent_status"]:
            assert not club and rights[k]["status"] == "reported" and rights[k]["event_date"] <= DAY
            assert bool(owner) == (r["free_agent_status"] == "RFA")
        if r["outside_contract"] == "1":
            assert not club and r["actual_team"] and r["availability_publication"] <= DAY
        signed = "active_spc" if k in NEW else r["rights_basis"]
        state = "contract" if k in NEW else t["state"]
        basis = "club_and_schedule" if k in NEW else r["organization_basis"]
        conf = "medium" if k == "8483841" else "high" if k in NEW else r["confidence"]
        group = "reserve" if k in NEW else t["projected_group"]
        role = lines.get(k, {})
        assert bool(role) == (group in ("regular", "bench"))
        assert k not in lines or role["club"] == club
        availability = t["availability"]
        if not club:
            camp = "outside_organization"
        elif k in loans:
            camp = "external_hold"
        elif state == "inactive":
            camp = "unavailable_or_medical_review"
        elif k in elig:
            camp = "projected_candidate"
        else:
            camp = "reserve_review"
        context = dict(nhl_id=k, person_id=person["person_id"], club=club, organization=club,
                       org_id=clubs.get(club, {}).get("org_id", ""), as_of=DAY)
        birth = date.fromisoformat(person["birth_date"])
        age = 2026 - birth.year - int((birth.month, birth.day) > (8, 1))
        assert person["age"] == str(age), k
        entry = dict(context, name_en=t["name_en"], name_ru=t["name_ru"], position=person["position"],
                     birth_date=person["birth_date"], age=age, state=state,
                     contract_owner=club, rights_owner=owner, rights_basis=signed,
                     free_agent_status=r["free_agent_status"], actual_team=r["actual_team"],
                     loan_status=r["loan_status"], outside_contract=r["outside_contract"],
                     is_prospect=t["is_prospect"], availability=availability, camp_status=camp,
                     organization_basis=basis, organization_confidence=conf,
                     **health(k, r, injuries, loans, decision))
        placement = placements.get(k, {})
        entry.update(external_league=placement.get("league", loans.get(k, {}).get("league", "")),
                     retrieved_at=PULLED)
        if placement:
            external = placement["status"] == "external"
            entry.update(state="outside_contract" if external else "historical",
                         actual_team=placement["team"], outside_contract=str(int(external)),
                         availability="external" if external else "not_available",
                         health_or_inactivity="unknown" if external else "retired",
                         availability_url=placement["source_url"], availability_published_at=placement["published_at"])
        # A later tracker can verify the July class only. No later destination,
        # retirement or physical clearance is inferred from this evidence.
        if k in market:
            proof=market[k]
            assert entry["state"]=="unresolved" and not owner and not club and not placement
            assert proof["player_name"]==entry["name_en"] and proof["event_date"]<=DAY
            signed=proof["basis"]
            rights[k]=proof
            r["free_agent_status"]="UFA"
            entry.update(state="UFA",free_agent_status="UFA",rights_basis=signed,availability="review")
        people.append(entry)
        move = rights_moves.get(k, {})
        pick = drafts.get(k, {})
        draft_club = pick.get("club", person["draft_club"])
        prospect_ref = (move.get("to_club") or draft_club) if t["is_prospect"] == "1" else ""
        if prospect_ref == "ARI":
            prospect_ref = "UTA"  # review queue only, preserve historical draft club
        rights_source = rights.get(k, {}) if r["free_agent_status"] else {}
        if club or r["free_agent_status"] or prospect_ref:
            ledger.append(dict(context, rights_owner=owner, free_agent_status=r["free_agent_status"],
                               rights_basis=signed or ("unrestricted" if r["free_agent_status"] == "UFA" else
                                   "prior_trade_review" if move else "draft_review"),
                               review_club=owner or ("" if r["free_agent_status"] else prospect_ref),
                               is_prospect=t["is_prospect"], last_trade_to=move.get("to_club", ""),
                               last_trade_date=move.get("event_date", ""), trade_url=move.get("source_url", ""),
                               rights_url=rights_source.get("source_url", ""),
                               rights_event_date=rights_source.get("event_date", ""),
                               rights_published_at=rights_source.get("published_at", ""),
                               draft_club=draft_club, draft_year=pick.get("year", person["draft_year"]),
                               draft_url=pick.get("source_url", ""), draft_date=pick.get("event_date", ""),
                               trade_confirmation_url=decision["source_url"] if decision.get("action") == "rights_transaction" else "",
                               trade_confirmation_published_at=decision["published_at"] if decision.get("action") == "rights_transaction" else "",
                               market_confidence=market.get(k,{}).get("confidence",""),
                               market_support_url=market.get(k,{}).get("support_url",""),
                               market_support_published_at=market.get(k,{}).get("support_published_at",""),
                               automatic_assignment=0, retrieved_at=PULLED))
        if not club:
            continue
        if k in elig:
            assert camp == "projected_candidate" and availability == "projected_only"
            projections.append(dict(context, position=person["position"], name_en=t["name_en"], name_ru=t["name_ru"],
                                    projected_group=group, line=role.get("line", ""), slot=role.get("slot", ""),
                                    is_prospect=t["is_prospect"], camp_status=camp, availability=availability,
                                    rights_owner=owner, actual_team=r["actual_team"], loan_status=r["loan_status"],
                                    organization_confidence=conf, selected=int(k in lines),
                                    projected_season=SEASON, projection_basis="v2_sporting_selection",
                                    confirmed_registration=0, auto_import=0))
        direct = decision.get("action") in ("waiver", "trade", "club_signing")
        supported = basis in ("supported_by_club", "supported_by_signing")
        evidence = decision if direct else (dict(source_url=a["verification"], published_at=a["reference_date"])
                                             if supported else contract)
        assert evidence["source_url"] and evidence["published_at"] <= DAY
        checked = money.get("usable") == "1"
        assert not supported or (a["pa_match"] == "1" and a["prior_compensation_club"] and
                                  a["reference_date"] and (a["moved_to"] or a["prior_compensation_club"]) == club)
        if supported:
            assert checked, k
        start = money["start_season"] if checked else contract["start_season"]
        end = money["end_season"] if checked else contract["end_season"]
        assert start <= SEASON and (not end or end >= SEASON)
        signature = contract.get("signed_date") or (money["signed_date"] if checked else "")
        assert signature <= DAY
        signing_team = NEW[k] if k in NEW else contract["signing_club"]
        item = dict(entry, signed_date=signature, signing_club=signing_team, start_season=start, end_season=end,
                    term_basis="secondary_schedule" if checked else contract["term_basis"],
                    organization_url=evidence["source_url"], organization_published_at=evidence["published_at"],
                    schedule_url=money.get("source_url", ""), last_move_date=a["latest_move"],
                    last_move_to=a["moved_to"], confirmed_registration=0, auto_import=0)
        active.append(item)
        if supported or direct or basis == "reserve_dual_source":
            audits.append(dict(context, scope="continuity" if supported else "reserve24" if basis == "reserve_dual_source"
                               else "new_spc" if k in NEW else "payroll_conflict",
                               selected=int(k in lines), prior_team=a["prior_team"], last_game=a["prior_game"],
                               prior_payroll_club=a["prior_compensation_club"], payroll_match=a["pa_match"],
                               archive_match=a["archive_match"], last_move_date=a["latest_move"],
                               moved_to=a["moved_to"], old_issue=a["issue"], contract_end_season=end,
                               finding="earlier_club_evidence_controls" if direct else
                               "dated_org_and_schedule" if supported else "v2_correction_applied",
                               source_url=evidence["source_url"], published_at=evidence["published_at"],
                               schedule_url=money.get("source_url", "") or a["verification"],
                               retrieved_at=PULLED, confirms_registration=0))
    lineup_issues = {x["nhl_id"]: x for x in read(src, "ImportBlockers") if x["severity"] == "lineup_review"}
    assert len(lineup_issues) == 455 and set(lineup_issues) <= observations.keys()
    for k, item in observations.items():
        item.update(old_lineup_issue=lineup_issues.get(k, {}).get("reason", ""),
                    organization_url=decisions[k]["source_url"] if k in NEW else "",
                    organization_published_at=decisions[k]["published_at"] if k in NEW else "")
    assert len(active) == 1306 and len(people) == 2328 and len(projections) == 996
    assert Counter(x["scope"] for x in audits) == dict(continuity=122, reserve24=24, new_spc=2, payroll_conflict=10)
    assert Counter(x["projected_group"] for x in projections) == dict(regular=640, bench=87, reserve=269)
    assert len({x["person_id"] for x in people}) == len(people)
    assert sum(x["ltir_status"] == "reported_only" for x in people) == 1
    summary = []
    for club in clubs:
        team = [x for x in active if x["club"] == club]
        camp = Counter(x["camp_status"] for x in team)
        picks = Counter(x["projected_group"] for x in projections if x["club"] == club)
        assert picks["regular"] == 20 and picks["bench"] <= 3 and sum(picks.values()) == camp["projected_candidate"]
        summary.append(dict(club=club, as_of=DAY, spcs=len(team), camp_candidates=sum(picks.values()),
                            regular=picks["regular"], bench=picks["bench"], additional=picks["reserve"],
                            reserve_review=camp["reserve_review"], medical_hold=camp["unavailable_or_medical_review"],
                            external=camp["external_hold"], signed_prospects=sum(int(x["is_prospect"]) for x in team),
                            rfa_rights=sum(x["rights_owner"] == club and x["free_agent_status"] == "RFA" for x in ledger),
                            prospect_rights_review=sum(x["review_club"] == club and not x["rights_owner"] for x in ledger),
                            registration_verified=0))
    for name, rows in (("OpeningRosterAugust", active), ("ProjectedSeasonRoster", projections),
                       ("PlayerAvailability", people), ("AugustRights", ledger),
                       ("AugustOrganizationAudit", audits), ("AugustClubSummary", summary),
                       ("AugustTermReviews", observations.values())):
        write(dst, name, rows)
    print("Organizations", len(active), "candidates", len(projections), "audits", len(audits),
          "verified schedules", sum(x["usable"] == "1" for x in observations.values()))


if __name__ == "__main__":
    main(*map(Path, sys.argv[1:3]))
