"""Audit one protected three-way comparison with no writes to the game."""
from argparse import ArgumentParser
from collections import Counter, defaultdict
import hashlib
import json

from fixture import L, V6, SRC, INPUTS, evaluate, index, load_fixture, read, rows, seal, write
from pairs import compare_pairs, spread

STAGES = ("base", "fixed", "full")
FIELDS = ("block positioning stick score tactic sport exact overall market room minstep "
          "eligible_step canpay special tail").split()


def risk_set(people):
    sample = {(x["rating_id"], int(x["season"])): (int(x["blocks_ice"]), int(x["blocks_mp"]))
              for x in read(SRC / "validation/comparison.csv")
              if int(x["season"]) in (2021, 2022) and int(x["gp_match"]) and not int(x["count_ok"])}
    risk = {k for k, _ in sample}
    assert len(sample) == 909 and len(risk) == 536 and sum(b - a for a, b in sample.values()) == 9176
    assert Counter(people[k]["league"] for k in risk) == {"NHL": 528, "KHL": 8}
    assert sum(people[k]["overall"] >= 80 for k in risk) == 418
    if (L / "risk.csv").exists():
        assert sample == {(x["rating_id"], int(x["season"])): (int(x["old_blocks"]), int(x["new_blocks"]))
                          for x in read(L / "risk.csv")}
    return risk


def classify(a, b, pos, adjusted, cap):
    changed = [s for s, x, y in zip(a["keys"], a["points"], b["points"], strict=True) if x != y]
    assert set(changed) <= {"shot_block", "positioning", "stick_check"}
    roles = [key for key, x in a["scores"].items() if x != b["scores"][key] and key not in (pos, "load", "G_load")]
    result = {k: int(a[k] != b[k]) for k in ("block", "positioning", "stick", "score", "tactic", "sport", "exact",
                                              "overall", "market", "room", "canpay", "special")}
    level, old = 10 * b["level"], 10 * a["level"]
    result.update(changed=int(bool(changed)), any_role=int(bool(roles)), roles=len(roles),
                  opened=int(b["room"] > 0 == a["room"]), closed=int(a["room"] > 0 == b["room"]),
                  canpay_opened=int(b["canpay"] > a["canpay"]), canpay_closed=int(b["canpay"] < a["canpay"]),
                  new_conflict=int(level > adjusted >= old), resolved_conflict=int(old > adjusted >= level),
                  above=int(level > adjusted), equal=int(level == adjusted), above_base=int(level > cap),
                  new_base_conflict=int(level > cap >= old), resolved_base_conflict=int(old > cap >= level),
                  has_room=int(b["room"] > 0), affordable=int(b["canpay"] > 0),
                  exact_up=int(level > old), exact_down=int(level < old),
                  overall_up=int(b["overall"] > a["overall"]), overall_down=int(b["overall"] < a["overall"]),
                  block_up=int(b["block"] is not None and b["block"] > a["block"]),
                  block_down=int(b["block"] is not None and b["block"] < a["block"]),
                  market_up=int(b["market"] > a["market"]), market_down=int(b["market"] < a["market"]))
    assert not result["market"] or result["overall"]
    return result, changed, roles


def verify_trace(trace, people):
    """Return only the current model after verifying the exact input and NHL-to-RC7 crosswalk."""
    audit = L / "model/checks.json"
    INPUTS.add(audit)
    stats = json.loads(audit.read_text(encoding="utf-8-sig"))
    corrections = L / "corrections.csv"
    with corrections.open("rb") as src:
        assert hashlib.file_digest(src, "sha256").hexdigest() == stats["sha256"], "Stale correction run"
    club = [x for x in read(corrections) if x["model_id"] in people]
    assert len(club) == 1208 and {x["model_id"] for x in club} == trace.keys()
    direct = set()
    for r in club:
        k = r["model_id"]
        info = trace[k]
        assert info["source_id"] == r["rating_id"] and info["id"] == people[k]["id"]
        diff = int(r["new_blocks"]) - int(r["old_blocks"]) if r["confirmed"] == "1" else 0
        assert diff == int(info["changes" + r["season"][-2:]])
        if diff:
            direct.add(k)
    assert direct == {k for k, x in trace.items() if int(x["direct"])}
    assert len(direct) == stats["direct"]
    for stage in STAGES:
        for name, expected in stats[stage]["hashes"].items():
            path = L / "model" / stage / (name + ".jsonl")
            with path.open("rb") as src:
                assert hashlib.file_digest(src, "sha256").hexdigest() == expected, path
            INPUTS.add(path)


def projection(people, club, states):
    """Rebuild the only affected legacy channel, independently of the precise role scores."""
    for stage, d in states.items():
        differences = Counter()
        for k, person in d.items():
            if people[k]["position"] == "G":
                continue
            v = dict(zip(person["keys"], person["points"], strict=True))
            channel = (v["positioning"] + v["stick_check"] + v["shot_block"] + v["concentration"] + 2) // 4
            differences[channel - club[k]["channels"][4]] += 1
        assert sum(differences.values()) == 2175
        if stage == "base":
            assert differences[0] == 2175
        print("SkillProjection341", stage, dict(sorted(differences.items())))


def report(people, profiles, club, states, trace, risk, out):
    weights = index(rows(V6, "Weights6"), "role")
    impacts, roles, summaries = [], [], []
    counters = {}
    last = next(reversed(states))
    for k in sorted(people):
        p, f, info = profiles[k], club[k], trace.get(k, {})
        pos, league = p["position"], p["league"]
        a, b = states["base"][k], states[last][k]
        direct = int(info.get("direct", 0))
        cap, adj = f["base"], f["adjusted"]
        row = dict(rating_id=k, id=p["id"], game_id=f["id"], name=p["name"], league=league, position=pos,
                   club=f["club"], risk=int(k in risk), direct=direct, source_id=info.get("source_id"),
                   role=p["role"], age=f["age"], peak=f["peak"], age_market=f["age_market"],
                   cap=cap / 1000, adjusted=adj / 1000, expected3=f["expected3"])
        for stage, d in states.items():
            current = d[k]
            if info:
                assert current["block"] == int(info[stage + "_block"])
            for name in FIELDS:
                row[name + "_" + stage] = current.get(name)
            event, skills, moved = classify(a, current, pos, adj, cap)
            if stage != "base" and (k not in trace or (stage == "fixed" and not direct)):
                assert not skills, (k, stage)
            counters[stage, k] = dict(direct=direct, **event)
        row.update(changed=event["changed"], skills=" ".join(skills), changed_roles=len(moved),
                   role_keys=" ".join(moved), specialist_changed=event["special"],
                   high_base=int(a["overall"] >= 80), high_full=int(b["overall"] >= 80))
        for key in ("tactic", "sport", "overall", "room", "canpay"):
            row[key + "_changed"] = event[key]
        for key in ("opened", "closed", "new_conflict", "resolved_conflict", "canpay_opened", "canpay_closed",
                    "new_base_conflict", "resolved_base_conflict"):
            row[key] = event[key]
        impacts.append(row)
        for key, initial in a["scores"].items():
            if any(d[k]["scores"][key] != initial for d in states.values()):
                roles.append(dict(rating_id=k, name=p["name"], league=league, position=pos, role=key,
                                  label=weights[key]["label"], kind=weights[key]["kind"],
                                  **{s: d[k]["scores"][key] / 100 for s, d in states.items()},
                                  delta=(b["scores"][key] - initial) / 100))
    groups = dict(ALL=lambda x: True, RISK=lambda x: x["risk"], KHL8=lambda x: x["league"] == "KHL" and x["risk"],
                  HIGH=lambda x: x["high_base"], RISK80=lambda x: x["high_base"] and x["risk"],
                  EXTRA=lambda x: x["direct"] and not x["risk"],
                  KHL_LOCAL=lambda x: x["league"] == "KHL" and x["direct"] and x["rating_id"] != x["source_id"],
                  DIRECT=lambda x: x["direct"], INDIRECT=lambda x: x["rating_id"] in trace and not x["direct"],
                  KHL=lambda x: x["league"] == "KHL", VHL=lambda x: x["league"] == "VHL", NHL=lambda x: x["league"] == "NHL",
                  F=lambda x: x["position"] == "F", D=lambda x: x["position"] == "D", G=lambda x: x["position"] == "G")
    for stage in states:
        for label, predicate in groups.items():
            ids = [row["rating_id"] for row in impacts if predicate(row)]
            total = Counter(dict.fromkeys(next(iter(counters.values())), 0))
            for k in ids:
                total.update(counters[stage, k])
            summaries.append(dict(stage=stage, group=label, n=len(ids), **total))
            if label == "ALL":
                if stage == "base":
                    assert [total[h] for h in ("above_base", "above", "equal", "has_room")] == [458, 455, 14, 1959]
                assert total["has_room"] == 1959 + total["opened"] - total["closed"]
                assert total["above"] == 455 + total["new_conflict"] - total["resolved_conflict"]
                print(stage, dict(total))
    write(out, "Summary", summaries)
    write(out, "Impact", impacts)
    write(out, "ImpactKHL", [x for x in impacts if groups["KHL8"](x)])
    # Keep both the original and new 80+ boundary, including players who cross it.
    high = [x for x in impacts if x["changed"] and (x["high_base"] or x["high_full"])]
    write(out, "Impact80", high, list(impacts[0]))
    write(out, "Aliases", [x for x in impacts if x["id"] != x["rating_id"]])
    fields = ["rating_id", "name", "league", "position", "role", "label", "kind", *states, "delta"]
    write(out, "RoleChanges", roles, fields)
    # The 134 historical salary comparisons keep their original definitions and contracts.
    price = []
    for p in rows(V6, "Price6"):
        i, j = p["first"], p["second"]
        row = dict(first=i, second=j, league=p["league"], position=p["position"])
        for stage, d in states.items():
            delta = d[i]["overall"] - d[j]["overall"]
            row["gap_" + stage] = delta
            row["exact_" + stage] = (d[i]["level"] - d[j]["level"]) / 100
            row["review_" + stage] = int(delta <= -3)
        assert [row[h + "_base"] for h in ("gap", "exact", "review")] == [p[h + "6"] for h in ("gap", "exact", "review")]
        price.append(row)
    assert len(price) == 134
    write(out, "PricePairs", price)


def main():
    parser = ArgumentParser()
    parser.add_argument("--control", action="store_true", help="Only check the frozen v6 against RC7")
    parser.add_argument("--pilot", action="store_true", help="Isolate provisional two-example output")
    args = parser.parse_args()
    if not __debug__:
        raise RuntimeError("Run without -O. Validation requires assertions.")
    club, people, profiles = load_fixture()
    risk = risk_set(people)
    model = L / "model"
    out = L / "impact"
    if args.control:
        trace = {}
        states = dict(base=evaluate(V6, club, people, profiles, True))
        out = out / "control"
    else:
        trace = index(read(model / "trace.csv"))
        assert len(trace) == 654 and risk <= set(trace) <= set(people)
        assert all(trace[k]["source_id"] == k for k in risk)
        if not args.pilot:
            verify_trace(trace, people)
        states = {s: evaluate(model / s, club, people, profiles, s == "base") for s in STAGES}
        if args.pilot:
            out = out / "pilot"
    groups = defaultdict(list)
    for k in sorted(people):
        groups[people[k]["league"], people[k]["position"]].append(k)
    projection(people, club, states)
    spread(groups, states, club, out)
    compare_pairs(groups, states, profiles, out)
    report(people, profiles, club, states, trace, risk, out)
    seal(out)
    print("PASS", out)


if __name__ == "__main__":
    main()
