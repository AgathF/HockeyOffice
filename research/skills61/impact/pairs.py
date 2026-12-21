"""Evaluate the frozen RC7 and current cohorts separately, using exact integer cut-offs."""
from collections import Counter
import math
import numpy as np
from fixture import SRC, rows, write


def compare_pairs(groups, states, profiles, out):
    counts, detail, totals = [], [], {}
    prior = {(x["rating_id_A"], x["rating_id_B"]): x for x in rows(SRC / "tables", "Pairs276")}
    assert len(prior) == 276
    confirmed = set()
    for (lg, pos), ids in groups.items():
        a, b = np.triu_indices(len(ids), 1)
        level, selected, distance, equal = {}, {}, {}, {}
        n = len(states["base"][ids[0]]["points"])
        for stage, d in states.items():
            x = np.asarray([d[k]["level"] for k in ids], dtype=np.int64)
            level[stage] = abs(x[a] - x[b])
            selected[stage] = level[stage] <= 200
            m = np.asarray([d[k]["points"] for k in ids], dtype=np.int64)
            diff = m[a] - m[b]
            distance[stage] = n * (diff * diff).sum(axis=1) - diff.sum(axis=1) ** 2
            equal[stage] = (diff == 0).all(axis=1)
        frozen = selected["base"]
        near = np.zeros(len(a), dtype=bool)
        for stage in states:
            for selection, mask in (("RC7", frozen), ("current", selected[stage])):
                q = distance[stage]
                small = mask & (q < 4 * n * n)
                wide = mask & (4 * q < 25 * n * n)
                near = near | wide
                small0 = frozen & (distance["base"] < 4 * n * n)
                wide0 = frozen & (4 * distance["base"] < 25 * n * n)
                fields = dict(pairs=mask, lt2=small, lt25=wide, duplicates=mask & equal[stage],
                              added=mask & ~frozen, removed=frozen & ~mask,
                              in2=small & ~small0, out2=small0 & ~small,
                              in25=wide & ~wide0, out25=wide0 & ~wide)
                record = {k: int(v.sum()) for k, v in fields.items()}
                counts.append(dict(stage=stage, selection=selection, league=lg, position=pos, **record))
                totals.setdefault((stage, selection), Counter()).update(record)
        for t in np.flatnonzero(near):
            left, right = ids[a[t]], ids[b[t]]
            row = dict(league=lg, position=pos, rating_id_A=left, rating_id_B=right,
                       name_A=profiles[left]["name"], name_B=profiles[right]["name"])
            for stage in states:
                q = int(distance[stage][t])
                row["gap_" + stage] = int(level[stage][t]) / 100
                row["selected_" + stage] = int(selected[stage][t])
                row["d_" + stage] = round(math.sqrt(q) / n, 8)
                row["lt2_" + stage] = int(q < 4 * n * n)
                row["lt25_" + stage] = int(4 * q < 25 * n * n)
                row["duplicate_" + stage] = int(equal[stage][t])
            if row["selected_base"] and row["lt25_base"]:
                previous = prior[left, right]
                assert abs(previous["v6"] - row["d_base"]) < 1e-7 and previous["strict"] == row["lt2_base"]
                confirmed.add((left, right))
            detail.append(row)
    assert confirmed == set(prior)
    control = totals["base", "RC7"]
    assert [control[k] for k in ("pairs", "lt2", "lt25", "duplicates")] == [113963, 44, 276, 0]
    for (stage, selection), record in totals.items():
        assert record["pairs"] == 113963 + record["added"] - record["removed"]
        assert record["lt2"] == 44 + record["in2"] - record["out2"]
        assert record["lt25"] == 276 + record["in25"] - record["out25"]
        counts.append(dict(stage=stage, selection=selection, league="ALL", position="ALL", **record))
        print("pairs", stage, selection, dict(record))
    write(out, "PairCounts", counts)
    write(out, "PairDetail", sorted(detail, key=lambda x: x["d_base"]))


def spread(groups, states, club, out):
    """Flag high specialists and both tails, including all ties in the group."""
    output = []
    for (lg, pos), ids in groups.items():
        thresholds = None
        for stage, d in states.items():
            keys = d[ids[0]]["keys"]
            m = np.array([d[k]["points"] for k in ids])
            p95 = np.percentile(m, 95, axis=0)
            for i, k in enumerate(ids):
                d[k]["special"] = " ".join(skill for j, skill in enumerate(keys)
                                           if m[i, j] >= p95[j] and 100 * m[i, j] >= d[k]["level"] + 1000
                                           and club[k]["grades"][j] != "E")
            if pos == "G":
                continue
            x = m[:, keys.index("shot_block")]
            low, med, high = map(float, np.percentile(x, [5, 50, 95]))
            if thresholds is None:
                thresholds = (low, high)
            low0, high0 = thresholds
            for i, k in enumerate(ids):
                d[k]["tail"] = "high" if x[i] >= high else "low" if x[i] <= low else "middle"
            output.append(dict(stage=stage, league=lg, position=pos, n=len(x), mean=round(float(x.mean()), 5),
                               sd=round(float(x.std()), 5), min=int(x.min()), p05=round(low, 4), p50=med,
                               p95=round(high, 4), max=int(x.max()), low=int((x <= low).sum()), high=int((x >= high).sum()),
                               specialists=sum(bool(d[k]["special"]) for k in ids),
                               block_specialists=sum("shot_block" in d[k]["special"].split() for k in ids),
                               low_at_base=int((x <= low0).sum()), high_at_base=int((x >= high0).sum()),
                               cap99=int((x == 99).sum()), distinct=len(set(x)),
                               tail_moved=sum(d[k]["tail"] != states["base"][k]["tail"] for k in ids),
                               block_enter=sum("shot_block" in d[k]["special"].split()
                                               and "shot_block" not in states["base"][k]["special"].split() for k in ids),
                               block_exit=sum("shot_block" not in d[k]["special"].split()
                                              and "shot_block" in states["base"][k]["special"].split() for k in ids)))
    write(out, "Spread", output)
