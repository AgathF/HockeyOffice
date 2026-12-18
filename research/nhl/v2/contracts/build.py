"""Merge salary information into the caller's dated NHL contract roster, without mutating it."""
from pathlib import Path
from statistics import median
import csv
import sys
import unicodedata
import json

import events
import sources

HERE = Path(__file__).resolve().parent
SEASON, DATE, RETRIEVAL = "20262027", "2026-08-01", "2026-12-18"
CASH = ("cash_usd", "base_usd", "signing_bonus_usd", "minor_salary_usd", "one_way")
MONEY = ("aav_usd", "cap_hit_usd", *CASH)
SEASONAL = (*MONEY, "clauses", "performance_bonus_usd")
PA = "https://www.nhlpa.com/compensation-by-team"
MIRROR = f"{sources.UPSTREAM}/blob/{sources.PIN}/data/"
LATER_CONTRACT = {"8475184", "8481030", "8480800"}
DEFERRED = {"8478366", "8482809"}


def read(folder, name, key=None):
    with (folder / f"{name}.csv").open(encoding="utf-8-sig", newline="") as stream:
        result = list(csv.DictReader(stream, delimiter=";"))
    if key is None:
        return result
    by_id = {i[key]: i for i in result}
    assert len(by_id) == len(result), name
    return by_id


def write(folder, name, rows):
    fields = list(dict.fromkeys(k for row in rows for k in row))
    with (folder / f"{name}.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields, delimiter=";", lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def season(year):
    return f"{year}{year + 1}"


def year(value):
    return int(value[:4]) if value else 2026


def term_pair(record):
    return record["start_season"][:4], record["end_season"][:4]


def money(record):
    assert int(record["total_salary_usd"]) == int(record["base_salary_usd"]) + int(record["signing_bonus_usd"])
    return {
        "aav_usd": record["aav_usd"], "cash_usd": record["total_salary_usd"],
        "base_usd": record["base_salary_usd"], "signing_bonus_usd": record["signing_bonus_usd"],
        "minor_salary_usd": record["minor_league_salary_usd"], "one_way": str(int(record["two_way"] == "False"))
    }


def namekey(name):
    return "".join(c for c in unicodedata.normalize("NFKD", name.lower()) if c.isalpha())


def penalties():
    out = []
    for row in sources.read("all_cap_penalties"):
        # Retention for active deals is already on the player's contract year.
        kind = row["penalty_type"]
        if row["event_date"] > DATE or kind == "retained_salary":
            continue
        out.append(dict(club=row["team"], season=SEASON,
                        kind="prior_overage" if kind == "bonus_overage" else kind,
                        player_name=row["player_name"], event_date=row["event_date"],
                        amount_usd=row["current_season_cap_hit_usd"], source_url=row["source_url"],
                        confidence="medium", review_required=1, currency="USD", retrieved_at=RETRIEVAL))
    return out


def protection(n, yr):
    for start, end, clause, count in events.PROTECTION.get(n, []):
        if start <= yr <= end:
            return dict(clauses=clause, trade_list_size=count, clause_url=events.OILERS,
                        clause_published_at="2026-08-11", clause_change_date=events.CHANGE_DATE.get((n, yr)))
    return {}


def extension_rows(n, deal, blank):
    if n not in events.EXTENSIONS:
        return []
    club, day, last, aav, hit, cash, url = events.EXTENSIONS[n]
    assert club == deal["club"] and deal["end_season"] == SEASON, (n, deal["club"], deal["end_season"])
    if cash:
        assert len(cash) == last - 2026 and sum(cash) == aav * len(cash)
    out = []
    for yr in range(2027, last + 1):
        out.append(dict(blank, nhl_id=n, season=season(yr), currency="USD", snapshot_club=club, signing_club=club,
                        organization_status=deal["organization_status"], financial_status_at_snapshot=deal["financial_status"],
                        aav_usd=aav, cap_hit_usd=hit, cash_usd=cash[yr - 2027] if cash else None,
                        segment_end_season=season(last), segment_start_season=season(2027),
                        contract_segment="extension_2027", source_url="https://www.nhl.com/" + url,
                        published_at=f"2026-07-{day:02d}", retrieved_at=RETRIEVAL,
                        cap_basis="club_reported" if hit else "", salary_basis="club_schedule" if cash else "",
                        term_basis="club_extension", future_terms_review=int(n in ("8482487", "8484984") or not aav)))
    return out


def deal_info(n, row, active, pay, terms, capchecks, audit):
    def record(field, before, after, action, url):
        audit.append(dict(nhl_id=n, season=SEASON, field=field, v1_or_input=before, selected=after,
                          resolution=action, source_url=url, retrieved_at=RETRIEVAL))

    before = row.copy()
    flags = set(filter(None, row["flags"].split("|")))
    term_url = row["source_url"]
    term_basis = "existing_term" if row["end_season"] else "observed_year_only"
    mirror = active.get(n, {})
    if mirror and (mirror["signed_date"] > DATE or n in LATER_CONTRACT):
        mirror = {}
        record("contract", "", "", "exclude_later_snapshot", row["source_url"])
    if n in ("8484984", "8482487"):  # the mirror links to the NEXT contract for these players
        mirror = {}
    if row["contract_type"] == "unknown" and mirror and "term_secondary" in flags:
        if mirror["signing_status"] == "ELC":
            row["contract_type"] = "ELC"
            flags.add("slide_unknown")
        elif mirror["signing_status"] in ("RFA", "UFA"):
            row["contract_type"] = "standard"
        term_basis = "secondary_report"
    if n in terms and terms[n].get("contract_type"):
        item = terms[n]
        if row["contract_type"] in ("unknown", "", "reported"):
            row["contract_type"] = item["contract_type"]
        term_url = item["source_url"]
        term_basis = item["basis"]
        row["term_published_at"] = item["published_at"]
        row["signing_club"] = row["signing_club"] or item.get("signing_club", "")
        if not item["end"]:
            flags.add("slide_unknown")
    if n in terms and terms[n]["end"]:
        fix = terms[n]
        row.update(start_season=season(int(fix["start"])), end_season=season(int(fix["end"])))
        flags.discard("span_inferred")
        term_url = fix["source_url"]
        term_basis = fix.get("basis", "official_term")
        flags.discard("term_unverified")
        if term_pair(row) != term_pair(before):
            record("span", "-".join(term_pair(before)), "-".join(term_pair(row)), "corrected_term" if before["end_season"] else "added_term", term_url)
    if row["contract_type"] == "reported":
        row["contract_type"] = "SPC"
    same_term = mirror and mirror["end_season"] and term_pair(mirror) == term_pair(row)
    if same_term and row["contract_type"] != "ELC" and n not in terms:
        term_basis = "matching_sources"
    if mirror and mirror["end_season"] and not same_term and row["end_season"] and n not in terms:
        record("span", "-".join(term_pair(mirror)), "-".join(term_pair(row)), "secondary_term_differs", mirror["source_url"])
    if not row["end_season"]:
        row["nominal_end_date"] = row["expiry_date"] = row["expiry_basis"] = ""
    else:
        row["nominal_end_date"] = str(year(row["end_season"]) + 1) + "-06-30"
        if ((row["contract_type"] != "ELC" or term_basis == "official_term") and (row["expiry_date"] or term_basis in ("matching_sources", "official_term", "term_with_payroll"))
                and not (flags & {"term_review", "slide_unknown"})):
            row["expiry_date"] = row["nominal_end_date"]
            row["expiry_basis"] = "derived_league_year"
    row.update(term_basis=term_basis, term_source_url=term_url,
               term_check_url=mirror.get("source_url", "") if same_term else "",
               report_date_secondary=mirror["signed_date"] if same_term else "",
               expiry_status_estimate=mirror["expiry_status"] if same_term and not row["expiry_status"] else "")
    src = pay.get(n) if n not in LATER_CONTRACT else None
    source = row["source_url"]
    review = set()
    if src:
        observed = money(src)
        assert int(observed["base_usd"]) >= 850000
        source = src["nhlpa_url"] or PA
        for key, value in observed.items():
            previous = row[key]
            if previous and value != previous:
                record(key, previous, value, "nhlpa_2026_27", source)
                if key == "aav_usd" and abs(int(previous) - int(value)) > 50000:
                    review.add("aav_difference")
                if key == "cash_usd" and abs(int(previous) - int(value)) > 10000:
                    review.add("cash_difference")
            row[key] = value
        flags.discard("minimum_review")
        if n in DEFERRED:
            review.add("deferred_compensation")
        salary_basis = "nhlpa_via_hockeyskytte"
    else:
        salary_basis = "preexisting" if row["cash_usd"] else ""
    if n == "8483548":
        flags.difference_update({"term_review", "disputed"})
        row.update(contract_type="extension", expiry_date="2029-06-30", expiry_basis="derived_league_year")
    if flags & {"disputed", "check_amount_or_term", "term_review", "minimum_review"}:
        review.add("existing_review")

    cap_basis = ""
    cap_url = cap_date = ""
    if row["cap_hit_usd"]:
        cap_basis = "inferred_v1" if "cap_inferred" in flags else "reported_v1"
        cap_url = row["source_url"]
    if n in capchecks and src and row["end_season"][:4] == capchecks[n]["year_through"]:
        cap = capchecks[n]
        reported = row["aav_usd"]
        if cap["precision_usd"] == "1000":
            # Use only the precision independently supported in editorial reports.
            reported = str(((int(reported) + 500) // 1000) * 1000)
        if not row["cap_hit_usd"] or abs(int(row["cap_hit_usd"]) - int(reported)) <= 1000:
            row["cap_hit_usd"] = reported
            cap_basis = "phr_checked" if cap["precision_usd"] == "1" else "phr_rounded"
            cap_url, cap_date = cap["source_url"], cap["published_at"]
            flags.discard("cap_inferred")
    if n == "8478967":
        row["cap_hit_usd"] = "875000"
        cap_basis, cap_url, cap_date = "individual_report", "https://puckpedia.com/signing/10512", "2026-07-01"
        record("span", "1 year (headline)", "2026-2027", "club_body_and_secondary_agree", term_url)
    if n == "8480035":
        row["cap_hit_usd"] = "3000000"
        cap_basis, cap_url, cap_date = "club_reported", term_url, "2025-06-30"
    if n in events.MANUAL:
        aav, hit, base, sb, minor, source, conditional = events.MANUAL[n]
        row.update(aav_usd=str(aav), base_usd=str(base), signing_bonus_usd=str(sb),
                   cash_usd=str(base + sb), minor_salary_usd=str(minor) if minor else row["minor_salary_usd"])
        if n in {"8483756", "8484417"}:
            review.add("registry_conflict")
            for key, observed_value in observed.items():
                if row[key] != observed_value:
                    record(key, observed_value, row[key], "prefer_dated_elc_schedule", source)
        if conditional:
            row["performance_bonus_usd"] = str(conditional)
        salary_basis = "individual_report"
        if n in {"8483083", "8484834", "8484906", "8485166", "8485509"}:
            # One-year ordinary SPC at the CBA minimum, no space for an extra signing bonus.
            salary_basis = "one_year_nhl_minimum"
        if hit and n not in {"8484834", "8480800"}:
            row["cap_hit_usd"] = str(hit)
            cap_basis, cap_url = "individual_report", source
        if n == "8481030":
            # Average recomputed from 775k, 775k and the mandatory 850k minimum.
            review.add("prior_minimum_adjustment")
            row["one_way"] = ""
            salary_basis = "minimum_adjustment"
        elif n == "8486104":
            row["one_way"] = "0"
    if n == "8475883":
        row.update(performance_bonus_usd="1800000", cap_hit_usd="1000000")
        cap_basis, cap_url = "individual_report", events.ANDERSEN
        review.discard("aav_difference")
        record("aav_usd", "2800000", "1000000", "exclude_conditional_1800000", events.ANDERSEN)
    if row["cap_hit_usd"] and row["aav_usd"] and abs(int(row["cap_hit_usd"]) - int(row["aav_usd"])) > 1000:
        review.add("cap_vs_registry")
        record("cap_hit_usd", row["cap_hit_usd"], row["cap_hit_usd"], "retain_cap_separate_from_aav", cap_url)
    if cap_basis == "inferred_v1":
        review.add("estimated_cap")
    if protection(n, 2026):
        row["clauses"] = protection(n, 2026)["clauses"]
    all_values = [bool(row[k]) for k in ("aav_usd", "cash_usd", "cap_hit_usd")]
    state = "reported" if all(all_values) else "partial" if any(all_values) else "unknown"
    row.update(financial_status="disputed" if review else state, finance_review="|".join(sorted(review)),
               flags="|".join(sorted(flags)), cap_basis=cap_basis, cap_source_url=cap_url, cap_published_at=cap_date,
               salary_basis=salary_basis, salary_source_url=source if salary_basis else "",
               compensation_registry_aav_usd=src["aav_usd"] if src else "",
               original_report_aav_usd=before["aav_usd"],
               clause_url=events.OILERS if protection(n, 2026) else "")
    if n == "8475883":
        row["flags"] += "|performance_conditional"
    return term_pair(before) != term_pair(row)


def season_rows(n, deal, years, old, changed, blank):
    out = []
    for yr in range(year(deal["start_season"]), year(deal["end_season"]) + 1):
        ss = season(yr)
        yrrow = years.get((n, ss), blank).copy()
        # A shifted term invalidates schedules that v1 aligned by row offset.
        if changed and ss != SEASON:
            for k in (*SEASONAL, "trade_list_size"):
                yrrow[k] = ""
        yrrow.update(nhl_id=n, season=ss, currency="USD", snapshot_club=deal["club"], signing_club=deal["signing_club"],
                     organization_status=deal["organization_status"], financial_status_at_snapshot=deal["financial_status"],
                     segment_start_season=deal["start_season"], segment_end_season=deal["end_season"],
                     contract_segment="current", source_url=deal["source_url"], published_at=deal["published_at"],
                     retrieved_at=RETRIEVAL, term_basis=deal["term_basis"], future_terms_review=0,
                     cap_basis="preexisting" if yrrow["cap_hit_usd"] else "",
                     salary_basis="preexisting" if yrrow["cash_usd"] else "")
        if yr >= 2026:
            yrrow.update(aav_usd=deal["aav_usd"], cap_hit_usd=deal["cap_hit_usd"],
                         cap_basis=deal["cap_basis"], cap_source_url=deal["cap_source_url"])
            if ss == SEASON:
                yrrow.update({k: deal[k] for k in SEASONAL})
                yrrow.update(salary_basis=deal["salary_basis"], salary_source_url=deal["salary_source_url"])
            elif yrrow["cash_usd"] and "cash_difference" in deal["finance_review"]:
                yrrow["future_terms_review"] = 1
        elif (n, yr) in old:
            # No effects on current-year payments, roster or the original cap hit.
            fact = old[n, yr]
            yrrow.update(money(fact), salary_basis="nhlpa_history", salary_source_url=PA)
        if yr == 2026 and n == "8475883":
            yrrow["bonus_exception"] = "35plus_one_year"
        if n == "8478967" and yr == 2027:
            yrrow.update(base_usd="900000", signing_bonus_usd="0", minor_salary_usd="900000", cash_usd="900000",
                         one_way="1", salary_basis="reported_schedule", salary_source_url="https://puckpedia.com/signing/10512")
        if n == "8485490" and yr == 2027:
            yrrow.update(base_usd="900000", signing_bonus_usd="0", minor_salary_usd="125000", cash_usd="900000",
                         salary_basis="reported_schedule", salary_source_url=deal["salary_source_url"])
        if n == "8484417" and yr >= 2026:
            rate = 1025000 + 50000 * (yr - 2026)
            yrrow.update(base_usd=str(rate * 9 // 10), signing_bonus_usd=str(rate // 10), cash_usd=str(rate),
                         performance_bonus_usd="450000" if yr == 2028 else "", bonus_exception="ELC",
                         minor_salary_usd="82500", one_way="0",
                         salary_basis="individual_report", salary_source_url=deal["salary_source_url"])
        if n == "8486104" and yr >= 2026:
            rate = 1025000 + 50000 * (yr - 2026)
            yrrow.update(base_usd=str(rate * 9 // 10), signing_bonus_usd=str(rate // 10), cash_usd=str(rate),
                         performance_bonus_usd=str((yr - 2025) * 250000), bonus_exception="ELC", minor_salary_usd="87500",
                         salary_basis="individual_report", salary_source_url=deal["salary_source_url"])
        if n == "8478402" and yr == 2027:
            yrrow.update(cash_usd="10750000", base_usd="900000", signing_bonus_usd="9850000",
                         salary_basis="reported_schedule", salary_source_url=events.MCDAVID, future_terms_review=0)
        if n == "8478443" and yr >= 2024:
            yrrow.update(retaining_club="BOS", retained_pct="15.0", retained_cap_usd="615000",
                         retention_basis="percentage_times_aav", retention_event_date="2025-03-07",
                         retention_published_at="2025-03-07", retention_source_url=events.CARLO)
        if n == "8478420" and yr == 2026:
            yrrow.update(clauses="NMC", clause_url=events.RANTANEN)
            deal.update(clauses="NMC", clause_url=events.RANTANEN)
        yrrow.update(protection(n, yr))
        out.append(yrrow)
    return out + extension_rows(n, deal, blank)


def estimates(contracts, years, players):
    # Estimated NHL rate is not a payment and does not allocate this player to the NHL.
    # Medians refer to the current snapshot, not to subsequent real-world seasons.
    donors = {}
    for n, d in contracts.items():
        if (d["organization_status"] != "reported" or d["finance_review"] or
                d["salary_basis"] != "nhlpa_via_hockeyskytte"):
            continue
        key = (d["contract_type"] == "ELC", d["one_way"], role(players[n]["position"]))
        donors.setdefault(key, []).append(int(d["cash_usd"]))
    result = []
    for y in years:
        n, ss = y["nhl_id"], y["season"]
        if ss < SEASON or y["organization_status"] != "reported":
            continue
        d = contracts[n]
        is_elc = d["contract_type"] == "ELC" and y["contract_segment"] == "current"
        salary = int(y["cash_usd"] or 0)
        aav = int(y["aav_usd"] or 0)
        cap = int(y["cap_hit_usd"] or 0)
        retained = int(y["retained_cap_usd"] or 0)
        method = "scheduled_nhl_cash" if y["salary_basis"] not in ("minimum_adjustment", "one_year_nhl_minimum") else y["salary_basis"]
        floor = {2026: 850000, 2027: 900000, 2028: 950000, 2029: 1000000}.get(year(ss), 1000000)
        sample = 0
        if not salary or y["future_terms_review"]:
            if aav or cap:
                salary = max(floor, aav or cap)
                method = "aav_proxy" if aav else "cap_proxy"
            else:
                key = (is_elc, y["one_way"] or ("0" if is_elc else ""), role(players[n]["position"]))
                group = donors.get(key, [])
                if not group:
                    group = [v for k, values in donors.items() if k[0] == is_elc and k[2] == key[2] for v in values]
                sample = len(group)
                salary = max(floor, int(median(group)) if group else floor)
                method = "group_median" if group else "minimum_proxy"
        cap_method = y["cap_basis"]
        if not cap or cap_method == "inferred_v1" or (d["finance_review"] and cap < 850000 and aav > cap):
            cap, cap_method = (aav, "aav_proxy") if aav else (cap or salary, "inferred_v1" if cap else "salary_proxy")
        if cap <= retained:
            raise ValueError(f"{n}: invalid net cap")
        serious = bool(d["finance_review"] or not d["end_season"] or y["future_terms_review"])
        proxy = method != "scheduled_nhl_cash" or cap_method.endswith("_proxy") or cap_method == "inferred_v1"
        confidence = "low" if serious or sample else "medium" if proxy or d["confidence"] != "high" else "high"
        review = serious or proxy or d["contract_type"] == "ELC" or d["confidence"] == "low"
        result.append(dict(nhl_id=n, season=ss, club=d["club"], game_salary_usd=salary,
                           game_cap_usd=cap, game_net_cap_usd=cap-retained,
                           retaining_club=y["retaining_club"], retained_cap_usd=retained or None,
                           salary_method=method, cap_method=cap_method, estimate_confidence=confidence,
                           review_required=int(bool(review)), currency="USD", group_count=sample or None,
                           contract_segment=y["contract_segment"], as_of=DATE))
    return result


def role(pos):
    return pos if pos in {"D", "G"} else "F"


def run(src, dest):
    if src.resolve() == dest.resolve() and src.resolve().parent.name == "exports":
        raise ValueError("Use a separate staging directory")
    dest.mkdir(parents=True, exist_ok=True)
    players = read(src, "Players", "nhl_id")
    contracts = read(src, "Contracts", "nhl_id")
    existing = read(src, "ContractYears")
    years = {(i["nhl_id"], i["season"]): i for i in existing}
    assert len(existing) == len(years)
    blank = dict.fromkeys(existing[0], "")
    capchecks = read(HERE, "cap_checks", "nhl_id")
    terms = read(HERE, "terms", "nhl_id")
    terms.update(read(HERE, "additional_terms", "nhl_id"))
    active = {i["player_id"]: i for i in sources.read("all_contracts")}
    pay = {i["player_id"]: i for i in sources.read(sources.SEASONS)}
    old = {(i["player_id"], year(i["season"])): i for i in sources.read("observed")}
    assert len(active) == 804 and len(pay) == 1423
    audit, by_year = [], []
    for n, d in sorted(contracts.items()):
        assert n in players and d["season"] == SEASON and d["currency"] == "USD"
        assert d["signed_date"] <= DATE and d["event_date"] <= DATE
        if n in pay and namekey(d["player_name"]) != namekey(pay[n]["player_name"]):
            if namekey(d["player_name"].split()[-1]) != namekey(pay[n]["player_name"].split()[-1]):
                assert n in {"8484223", "8484987", "8486166"}, (n, d["player_name"], pay[n]["player_name"])
        changed = deal_info(n, d, active, pay, terms, capchecks, audit)
        assert year(d["start_season"]) <= 2026 <= year(d["end_season"])
        by_year.extend(season_rows(n, d, years, old, changed, blank))
    adj = penalties()
    game = estimates(contracts, by_year, players)
    assert len({(i["nhl_id"], i["season"]) for i in by_year}) == len(by_year)
    assert len({(i["nhl_id"], i["season"]) for i in game}) == len(game)
    assert {i["nhl_id"] for i in game if i["season"] == SEASON} == {n for n, d in contracts.items() if d["organization_status"] == "reported"}
    for i in by_year:
        if i["segment_end_season"]:
            assert i["segment_start_season"] <= i["season"] <= i["segment_end_season"]
        else:
            assert i["season"] == SEASON
        if i["retained_cap_usd"]:
            assert i["retaining_club"] != i["snapshot_club"] and float(i["retained_pct"]) <= 50
        if i["season"] == SEASON:
            assert all(i[k] == contracts[i["nhl_id"]][k] for k in SEASONAL)
        if i["salary_basis"] in ("nhlpa_via_hockeyskytte", "nhlpa_history"):
            assert int(i["cash_usd"]) == int(i["base_usd"]) + int(i["signing_bonus_usd"])
    assert not any(i["event_date"] > DATE for i in adj)
    for name, rows in [("Contracts", list(contracts.values())), ("ContractYears", by_year),
                       ("ContractAudit", audit), ("SalaryEstimates", game), ("ClubCapAdjustments", adj)]:
        write(dest, name, rows)
    print(json.dumps({"contracts": len(contracts), "year_rows": len(by_year),
                      "game_2026": sum(i["season"] == SEASON for i in game),
                      "adjustments": len(adj), "audits": len(audit),
                      "signed_extensions": len({i["nhl_id"] for i in by_year if i["contract_segment"] == "extension_2027"}),
                      **{k: sum(bool(d[k]) for d in contracts.values()) for k in (*MONEY, "clauses", "expiry_date")}}))


if __name__ == "__main__":
    run(*map(Path, sys.argv[1:]))
