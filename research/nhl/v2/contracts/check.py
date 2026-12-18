"""Regression checks for the integrated G8.1.2 research tables. Run with Python 3."""
import csv
from pathlib import Path
import sys

SEASON = "20262027"


def check(directory):
    def read(name):
        with (directory / (name + ".csv")).open(encoding="utf-8-sig", newline="") as stream:
            return list(csv.DictReader(stream, delimiter=";"))

    def unique(rows, *cols):
        result = {tuple(r[k] for k in cols): r for r in rows}
        assert len(result) == len(rows)
        return result

    contracts = read("Contracts")
    years = unique(read("ContractYears"), "nhl_id", "season")
    game = unique(read("SalaryEstimates"), "nhl_id", "season")
    adjustments = read("ClubCapAdjustments")
    deals = {i["nhl_id"]: i for i in contracts}
    assert len(contracts) == len(deals)
    reported = {n for n, deal in deals.items() if deal["organization_status"] == "reported"}
    assert len({deals[n]["club"] for n in reported}) == 32
    assert {n for n, s in game if s == SEASON} == reported
    for n, contract in deals.items():
        current = years[n, SEASON]
        assert contract["currency"] == "USD"
        assert contract["signed_date"] <= "2026-08-01"
        assert current["contract_segment"] == "current"
        assert current["snapshot_club"] == contract["club"]
        for field in ("cash_usd", "base_usd", "signing_bonus_usd", "aav_usd", "cap_hit_usd", "clauses"):
            assert current[field] == contract[field], (n, field)
        if not contract["end_season"]:
            assert not contract["expiry_date"]
            assert contract["contract_type"] == "ELC"
            assert not any(i == n and s != SEASON for i, s in years)
        if n in reported:
            assert int(contract["cash_usd"]) >= 850000
            assert game[n, SEASON]["game_salary_usd"] == contract["cash_usd"]
    for key, row in years.items():
        n, season = key
        assert row["currency"] == "USD"
        if row["base_usd"] and row["signing_bonus_usd"] and row["cash_usd"]:
            assert int(row["base_usd"]) + int(row["signing_bonus_usd"]) == int(row["cash_usd"]), key
        if row["contract_segment"] == "extension_2027":
            assert season > SEASON and row["published_at"] <= "2026-08-01"
            assert deals[n]["end_season"] == SEASON
        if n in reported and season >= SEASON:
            estimate = game[key]
            assert int(estimate["game_salary_usd"]) > 0
            net = int(estimate["game_net_cap_usd"])
            assert net > 0 and net + int(row["retained_cap_usd"] or 0) == int(estimate["game_cap_usd"])
        else:
            assert key not in game

    for n, start, end in [("8477967", 2026, 2028), ("8478856", 2026, 2031),
                          ("8478420", 2025, 2032), ("8483548", 2026, 2028)]:
        assert (int(deals[n]["start_season"][:4]), int(deals[n]["end_season"][:4])) == (start, end)
    assert deals["8483756"]["cash_usd"] == "942500" and deals["8483756"]["aav_usd"] == "905000"
    assert deals["8484417"]["cash_usd"] == "1025000" and deals["8484417"]["aav_usd"] == "1075000"
    assert years["8484417", "20282029"]["performance_bonus_usd"] == "450000"
    assert deals["8477960"]["end_season"] == "20332034" and deals["8480448"]["end_season"] == "20292030"
    assert all(int(deals[n]["cash_usd"]) <= 1025000 for n in reported if deals[n]["contract_type"] == "ELC")
    assert deals["8475184"]["cash_usd"] == "5000000"
    assert deals["8475883"]["cash_usd"] == "1000000"
    assert deals["8475883"]["performance_bonus_usd"] == "1800000"
    assert deals["8478402"]["cash_usd"] == "14250000"
    assert years["8478402", "20272028"]["cash_usd"] == "10750000"
    assert years["8478443", SEASON]["retained_cap_usd"] == "615000"
    assert years["8484984", "20272028"]["aav_usd"] == "9150000"
    assert years["8482487", "20272028"]["aav_usd"] == "5357575"
    assert all(a["event_date"] <= "2026-08-01" and a["kind"] != "retained_salary" for a in adjustments)
    assert sum(int(a["amount_usd"]) for a in adjustments) == 32768557
    print("OK", len(deals), "contracts,", len(years), "years,", len(game), "salary rows,", len(reported), "reported")


if __name__ == "__main__":
    check(Path(sys.argv[1]))
