"""Diagnostic only. Rolling-origin comparison of rate estimates against 2025/26."""
from collections import defaultdict
from .ratings import POSITIONS, RATES, _rows


def compare(players, stats):
    """Exposure-weighted MAE. Excludes playoffs, uncertain denominators and missing pairs."""
    roster, data = _rows(players,stats)
    out = []
    for metric in ('goals','assists','shots','hits','blocks','ixg','primary_assists',
                   'takeaways','minor_penalties','faceoff_wins','saves'):
        if metric in RATES:
            denom, unit, k = 'toi_seconds', 60, RATES[metric][-1]
        elif metric == 'saves':
            denom, unit, k = 'shots_against',100,1500
        else:
            denom, unit, k = 'faceoffs',100,80
        train = defaultdict(lambda: [0.,0.])
        test = defaultdict(lambda: [0.,0.])
        baseline = defaultdict(lambda: [0.,0.])
        for pid,rows in data.items():
            pos = POSITIONS.get(str(roster[pid].get('position') or '').upper())
            if not pos or (pos=='G') != (metric=='saves'):
                continue
            group = pos if metric in RATES else 'all'
            for r in rows:
                if r['game_type'] != 2 or not r[denom] or r[metric] is None:
                    continue
                y = r[metric]
                n = r[denom] / (60 if denom=='toi_seconds' else 1)
                if r['season'] == 20252026:
                    test[group,pid][0] += y
                    test[group,pid][1] += n
                else:
                    # At the training origin, the latest observed year gets weight one.
                    w = 1 if r['season'] == 20242025 else .70
                    for obj,key in [(train,(group,pid)),(baseline,group)]:
                        obj[key][0] += w*y
                        obj[key][1] += w*n
        total, pairs = 0., 0
        errors = [0.,0.,0.]
        for key in sorted(set(train) & set(test)):
            y,n = train[key]
            y2,n2 = test[key]
            gy,gn = baseline[key[0]]
            prior = gy/gn
            estimates = [prior, y/n, (y+k*prior)/(n+k)]
            for i,rate in enumerate(estimates):
                errors[i] += abs(y2-n2*rate)
            total += n2
            pairs += 1
        if pairs:
            mae = [round(x*unit/total,4) for x in errors]
            out.append(dict(metric=metric, target_season=20252026, pairs=pairs, k=k,
                            unit='per_60' if metric in RATES else 'percentage_points',
                            exposure=round(total,1),mae_group=mae[0],mae_individual=mae[1],
                            mae_shrunk=mae[2]))
    return out
