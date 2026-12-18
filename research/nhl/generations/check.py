"""Verify the shipped aggregate tables without any private inputs."""
from collections import defaultdict
import csv
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def read(name):
    with (ROOT / f"{name}.csv").open(encoding="utf-8-sig", newline="") as src:
        result = list(csv.DictReader(src))
    assert all(None not in row and None not in row.values() for row in result), name
    return result


def group_by(table, *keys):
    groups = defaultdict(list)
    for row in table:
        groups[tuple(row[k] for k in keys)].append(row)
    return groups


def same(x, y):
    assert abs(float(x) - float(y)) <= .000011, (x, y)


def validate():
    entry = read("entry")
    total = entry[0]
    assert (total["picks"], total["reached_by_cutoff"], total["reached_7"]) == ("2546", "1302", "1266")
    assert len(group_by(entry, "dimension", "bucket")) == len(entry)
    for group in group_by(entry, "dimension").values():
        for col in ("picks", "reached_by_cutoff", "reached_7"):
            assert sum(int(r[col]) for r in group) == int(total[col])
    for r in entry:
        assert int(r["reached_7"]) <= int(r["reached_by_cutoff"]) <= int(r["picks"])
        same(r["p_reach_7"], int(r["reached_7"]) / int(r["picks"]))
        assert 0 <= float(r["p200gp_7"]) <= float(r["p100gp_7"]) <= float(r["p50gp_7"]) <= float(r["p_reach_7"])
        assert 0 <= float(r["wilson_low"]) <= float(r["p_reach_7"]) <= float(r["wilson_high"]) <= 1

    roles = {r["bucket"]: r for r in entry if r["dimension"] == "role"}
    for (role,), group in group_by(read("debut"), "role").items():
        n = left = int(roles[role]["picks"])
        for t, r in enumerate(group):
            assert int(r["seasons_elapsed"]) == t and int(r["still_waiting"]) == left
            same(r["hazard"], int(r["first_game"]) / left)
            left -= int(r["first_game"])
            same(r["cumulative"], (n - left) / n)
        assert len(group) == 7 and n - left == int(roles[role]["reached_7"])

    for keys, group in group_by(read("workload"), "role", "pick_band").items():
        assert [int(r["level"]) for r in group] == list(range(4))
        assert sum(int(r["observations"]) for r in group) == int(group[0]["picks"])
        for r in group:
            same(r["p"], int(r["observations"]) / int(r["picks"]))
    for keys, group in group_by(read("survival"), "role", "absence_years").items():
        risk, prob = int(group[0]["at_risk"]), 1.
        for duration, r in enumerate(group, start=1):
            assert int(r["duration"]) == duration and risk == int(r["at_risk"]) > 0
            hazard = int(r["exits"]) / risk
            prob *= 1 - hazard
            same(r["hazard"], hazard)
            same(r["survival"], prob)
            same(r["p_left"], 1 - prob)
            risk -= int(r["exits"]) + int(r["censored"])
        assert risk == 0
    for r in read("exit_age"):
        same(r["hazard"], int(r["exits"]) / int(r["player_seasons"]))
    for r in read("undrafted"):
        n = int(r["drafted"]) + int(r["no_draft_record"])
        assert n + int(r["unknown"]) == int(r["player_seasons"])
        same(r["p_no_record"], int(r["no_draft_record"]) / n)
    summaries = {(r["role"], r["metric"]): r for r in read("peak_summary")}
    for keys, group in group_by(read("peaks"), "role", "metric").items():
        assert sum(int(r["peaks"]) for r in group) == int(summaries[keys]["eligible"])
        assert [int(r["age"]) for r in group] == list(range(20, 30))
    traits = read("traits")
    assert sum(int(r["n"]) for r in traits if r["sample"].startswith("all_")) == 896
    assert sum(int(r["n"]) for r in traits if r["sample"].startswith("debut")) == 1302
    for r in traits:
        assert int(r["n"]) == int(r["hand_l"]) + int(r["hand_r"])
        assert int(r["n"]) == sum(int(r[f"birth_q{i}"]) for i in range(1, 5))
    for keys, group in group_by(read("distributions"), "sample", "role", "field").items():
        assert sum(int(r["observations"]) for r in group) == int(group[0]["denominator"])
    assert len({r["event_window"] for r in read("sources") if r["dataset"] == "selected"}) == 12
    for group in group_by(read("combine"), "dimension").values():
        assert sum(int(r["measured"]) for r in group) == 346
        assert sum(int(r["selected"]) for r in group) == 896
        for r in group:
            same(r["coverage"], int(r["measured"]) / int(r["selected"]))
            assert r["attribution"] == "The Hockey Writers, Mark Scheig"
            assert r["source_links"].startswith("https://thehockeywriters.com/")
            for f in ("height_cm", "weight_kg"):
                assert 0 < float(r[f+"_p10"]) <= float(r[f+"_p50"]) <= float(r[f+"_p90"])
    return {"drafts": 12, "picks": 2546, "reached_by_cutoff": 1302, "reached_7": 1266,
            "modern_combine": 346}


if __name__ == "__main__":
    print(validate())
