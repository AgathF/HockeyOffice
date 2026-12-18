"""Check only the six comparison outputs. Usage: python v2/scale/check.py <CSV directory>."""
from pathlib import Path
from math import isclose
import sys
from build import read


def check(root):
    def load(name):
        records = read(root / ("Scale"+name+".csv"))
        assert records and all(x['as_of']=="2026-08-01" for x in records)
        return records
    players = load("Profiles")
    assert len({(x["league"],x["person_id"]) for x in players})==len(players)==1510
    assert {x["season"] for x in players}=={"20252026"}
    for league,count in [("NHL",813),("KHL",444)]:
        selected = [x for x in players if x["status"]=="estimated" and x["league"]==league]
        assert len(selected)==count
        assert all(1<=float(x["low"])<=float(x["indicator"])<=float(x["high"])<=99 for x in selected)
    assert all(not x["indicator"] for x in players if x["status"]=="short_sample")
    assert sum(x["points_basis"]=="club_match_centre" for x in players)==45
    assert sum(bool(x["max_kmh"]) for x in players if x["league"]=="KHL")==15
    assert sum(bool(x["bursts32"]) for x in players)==20
    assert sum(bool(x["accelerations2"]) for x in players)==10
    assert all(not x["skill_speed"] for x in players if x["league"]=="KHL")
    assert all(0<float(x["save_fraction"])<=1 for x in players if x["save_fraction"])
    pairs = load("Transitions")
    assert len(pairs)==611 and len({x["nhl_id"] for x in pairs})==315
    direct = [x for x in pairs if x["direct_khl_nhl"]=="1"]
    skaters = [x for x in direct if x["position"]!="G"]
    assert len(direct)==62 and len(skaters)==56
    assert sum(x["original_both_toi"]=="1" for x in skaters)==14
    assert sum(x["both_toi"]=="1" for x in skaters)==25
    assert sum(bool(x["delta_context_ratio"]) for x in skaters)==14
    for metric in ("hits","blocks","shots"):
        assert sum(bool(x["delta_"+metric+"_per60"]) for x in skaters)==23
    for x in pairs:
        assert int(x["year_from"])+1==int(x["year_to"])<=2025
        if x["usage_ppg"]:
            assert isclose(float(x["usage_ppg"])+float(x["rate_ppg"]),float(x["delta_points_per_game"]),abs_tol=2e-6)
    result = {x["metric"]:x for x in load("Effects") if x["scope"]=="direct" and x["position"]=="S"}
    assert int(result["delta_toi"]["observations"])==23
    assert isclose(float(result["delta_toi"]["mean"]),-3.625019,abs_tol=1e-5)
    summaries = load("Distribution")
    assert all(float(x["p10"])<=float(x["p50"])<=float(x["p90"]) for x in summaries)
    examples = load("Examples")
    assert len({(x["league"],x["position"],x["cohort"],x["rank"]) for x in examples})==len(examples)
    assert all(int(x["age"])<=22 for x in examples if x["cohort"]=="young")
    assert all(int(x["apply_automatically"])==0 and abs(float(x["difference_pp"]))>=50 for x in load("Review"))
    print("Scale checks passed")


if __name__=="__main__":
    check(Path(sys.argv[1]))
