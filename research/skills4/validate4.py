"""Reproduce the two checks in CHECKPOINT.md. Never writes game inputs or ratings."""
from collections import defaultdict
from itertools import permutations
import os

os.environ.setdefault('OPENBLAS_NUM_THREADS', '1')
import numpy as np

from signals4 import (L, Q, REF, aggregate, csvout, features, history, load,
                      old, people, rid, v3)
from model4 import RULES, mix

LEAGUES = ('KHL', 'VHL', 'NHL')
HOLD = set(sorted(set(map(rid, people)))[::5])
assert len(HOLD) == 725 and all(rid(rid(i)) == rid(i) for i in people)
BOTTOM = {(r['rating_id'], r['league']) for r in load(L/'Cohorts.csv') if r['bottom'] == '1'}

# Club cohort is fixed separately from all NHL identities, including prospects.
nhl_clubs = {r['id'] for r in load(L/'NhlScope.csv') if r['status'] in {'regular','bench','reserve'}}
assert len(nhl_clubs)==996
club_low=set()
for role in 'FDG':
    ids=sorted((float(r['v3']),r['id']) for r in load(L/'Cohorts.csv')
               if r['id'] in nhl_clubs and r['position']==role)
    club_low.update(rid(i) for _,i in ids[:len(ids)//3])
assert len(club_low)==332

# Metric, comparable skill in both versions, minimum opportunity, reporting unit.
TARGETS = {
    'speed': ('speed', 1, 'km/h'),
    'fo': ('faceoff', 40, 'pp'),
    'g': ('finishing', 60, '/60'),
    'a': ('passing', 60, '/60'),
    'blocks60': ('shot_block', 60, '/60'),
    'sv': ('g_positioning', 100, 'pp'),
    'gsax60': ('g_positioning', 100, '/60'),
    'rebound': ('g_rebound_control', 100, 'pp'),
    'freeze': ('g_puck_freeze', 100, 'pp'),
}
# The same masks apply to both estimators. Exclude all algebraic derivatives,
# teammates' aggregate scoring, goalie save subgroups, and top-speed duplicates.
MOVES = 'rush take intercept loss hits60 hits_taken blocks60 pim60 pdrawn'
PLAY = MOVES + ' sog danger tip inner duels control bursts ice'
GOAL = 'pressure goaltime starts stick streak'
ALLOWED = {
    'speed': MOVES + ' bursts repeat22 accel control',
    'fo': PLAY + ' g a',
    'g': PLAY + ' a',
    'a': PLAY + ' g',
    'blocks60': PLAY.replace('blocks60', '') + ' g a',
    'sv': GOAL,
    'gsax60': GOAL,
    'rebound': GOAL,
    'freeze': GOAL,
}


def pos(i):
    return people[i]['position']


def eligible(k, f):
    return k in f and f[k][1] >= TARGETS[k][1]


def unit(k, v):
    return v * (100 if TARGETS[k][2] == 'pp' else 1)


def observations():
    tr = defaultdict(dict)
    for r in old('PlayerTracking'):
        if (r.get('excluded') or r['stage'] != 'RS' or r['observedLeague'] not in LEAGUES
                or not 2021 <= r['season'] <= 2025):
            continue
        key = rid(r['id']), r['season'], r['observedLeague']
        tr[key][r['metric']] = r

    def regular(extended):
        return {key: s for key, s in history(extended).items()
                if key[2] in LEAGUES and 2021 <= key[1] <= 2025 and key[0] not in Q
                and s['stage'] == 'RS' and not s.get('partial') and not s.get('junior')}

    ss = regular(True)
    before = {key: v3.features(r, people[key[0]], tr[key]) for key, r in regular(False).items()}
    after = {key: features(r, people[key[0]], tr[key]) for key, r in ss.items()}
    for r in load(L/'RuExtra.csv'):
        if r['id'] not in people or r['metric'] != 'speed_kmh' or r['stage'] != 'REG':
            continue
        key = rid(r['id']), int(r['season'][:4]), 'KHL'
        if key in after:
            x = float(r['value'])
            if 20 <= x <= 48 and x > after[key].get('speed', (0,))[0]:
                after[key]['speed'] = x, max(12., float(r['n'] or 1))

    action = {}
    for key, f in after.items():
        s = ss[key]
        # Compare actual assists, never a linemate-adjusted value. The goalie
        # exposure must be documented. Drop v3's GP-based proxy for it.
        vals = dict(f)
        if pos(key[0]) != 'G':
            if s.get('seconds') and s.get('assists') is not None:
                vals['a'] = (3600 * s['assists'] / s['seconds'], s['seconds'] / 60)
            else:
                vals.pop('a', None)
        elif not s.get('shots') or s.get('saves') is None:
            vals.pop('sv', None)
        action[key] = vals
    return ss, before, after, action


def masked(train, test, target, predictors):
    """Conditional regression in one covariance model for observed style and outcomes."""
    variables = [target] + predictors.split()
    assert len(variables) == len(set(variables))
    data = np.array([[f.get(k, (np.nan,))[0] for k in variables] for f in train + test])
    n = len(train)
    data[n:, 0] = np.nan
    ok = np.isfinite(data)
    count = ok[:n].sum(axis=0)
    mu = np.nansum(data[:n], axis=0) / np.maximum(count, 1)
    center = data - mu
    sd = np.sqrt(np.nansum(center[:n] ** 2, axis=0) / np.maximum(1, count))
    ok[:, (count < 12) | (sd < 1e-10)] = False
    z = np.where(ok, center / np.maximum(sd, 1e-10), 0)
    z[:, 1:] = z[:, 1:].clip(-3, 3)
    cov = .85 * (z[:n].T @ z[:n]) / n + .15 * np.eye(len(variables))
    for j in range(n, len(data)):
        seen = np.flatnonzero(ok[j])
        shared = ok[:n] & ok[j]
        denom = shared.sum(axis=1)
        dist = (((z[:n] - z[j]) ** 2 * shared).sum(axis=1) + 1) / np.maximum(denom, 1)
        pool = np.flatnonzero(denom >= 2)
        neigh = pool[dist[pool].argsort(kind='stable')[:15]]
        out = dict(simple=mu[0], neighbors=mu[0], joint=mu[0])
        if n >= 12 and len(neigh) >= 5:
            out['neighbors'] = data[neigh, 0].mean()
        if n >= 12 and len(seen) >= 2:
            weights = np.linalg.solve(cov[np.ix_(seen, seen)], cov[seen, 0])
            out['joint'] += sd[0] * (z[j, seen] @ weights)
        yield out, len(seen)


def restore(action):
    predictions = []
    for lg in LEAGUES:
        for p in 'FDG':
            sample = sorted((i, f) for (i, y, l), f in action.items()
                            if y == 2025 and l == lg and pos(i) == p)
            for k, allowed in ALLOWED.items():
                train = [f for i, f in sample if i not in HOLD and eligible(k, f)]
                test = [(i, f) for i, f in sample if i in HOLD and eligible(k, f)]
                if not test or not train:
                    continue
                for task, cols in [('mask', allowed)] + ([('no_tracking', MOVES)] if k == 'speed' else []):
                    output = masked(train, [f for _, f in test], k, cols)
                    for (i, f), (methods, seen) in zip(test, output, strict=True):
                        predictions.append((task, i, lg, k, f[k][0], methods, len(train), seen))
    return predictions


def forward_scores(before, after, action, origin):
    # Rebase historical years so that v3's hardcoded discount starts at the
    # correct forecast origin. Never use a 2026 roster, age, or physical data.
    by = defaultdict(list)
    for (i, y, l), f in before.items():
        if y <= origin:
            by[i, l].append((l, 2025 + y - origin, f, str(y)))
    oldnorm = v3.standards([((lg, pos(i), y), f) for (i, lg), rows in by.items()
                            if i not in HOLD for _, y, f, _ in rows])
    raw = defaultdict(list)
    prev = defaultdict(dict)
    for (i, y, l), f in sorted(after.items()):
        if y > origin:
            continue
        for k, (x, n) in f.items():
            if k in REF:
                raw[l].append((i, y, l, k, x, n, str(y), False, 1.))
            if k in TARGETS and eligible(k, action[i, y, l]):
                prev[i, l][k] = action[i, y, l][k][0]
    m = {l: aggregate(rows, year=origin, holdout=HOLD) for l, rows in raw.items()}
    for (i, lg), rows in by.items():
        age = v3.age(people[i], origin + 1)
        who = dict(id=i, position=pos(i), league=lg, birth=(2026 - age) if age else None)
        v = {k: val for k, val, *_ in v3.rate(who, v3.signals(who, rows, oldnorm))}
        for k, (skill, _, _) in TARGETS.items():
            if skill not in v:
                continue
            score, confidence, _ = mix(m[lg][i], RULES[skill])
            yield (i, lg, k), (v[skill], score, prev[i, lg].get(k), confidence)


def temporal(before, after, action):
    calibration = defaultdict(list)
    results = []
    for origin in range(2021, 2025):
        for (i, lg, k), (v, s, last, confidence) in forward_scores(before, after, action, origin):
            if (i in HOLD) != (origin == 2024):
                continue
            f = action.get((i, origin + 1, lg), {})
            if not eligible(k, f):
                continue
            group = calibration[lg, pos(i), k]
            true = f[k][0]
            if origin < 2024:
                group.append((v, s, true))
                continue
            if len(group) < 12:
                continue
            # Two independent univariate calibrations, same history and units.
            a = np.asarray(group)
            mean = a.mean(axis=0)
            x = a - mean
            methods = dict(simple=mean[-1], last=(last if last is not None else mean[-1]))
            for j, (name, value) in enumerate([('v3', v), ('v4_signal', s)]):
                den = x[:, j] @ x[:, j]
                b = (x[:, j] @ x[:, -1]) / den if den > 1e-9 else 0
                methods[name] = mean[-1] + b * (value - mean[j])
            results.append(('future', i, lg, k, true, methods, len(group), confidence > 0))
    return results


def rounded(x):
    return round(float(x), 6) if x is not None and np.isfinite(x) else ''


def corr(a, b):
    if len(a) >= 10 and np.std(a) > 1e-8 and np.std(b) > 1e-8:
        return rounded(np.corrcoef(a, b)[0, 1])
    return ''


def summarize(ss, rows):
    buckets = defaultdict(list)
    for task, i, lg, k, true, methods, n, seen in rows:
        s = ss[i, 2025, lg]
        assert i in HOLD and i not in Q
        groups = ['all', pos(i)]
        if s['gp'] < 10:
            groups.append('gp_lt10')
        if pos(i) != 'G' and s.get('seconds') and s['seconds'] < 720 * s['gp']:
            groups.append('toi_lt12')
        if (i, lg) in BOTTOM:
            groups.append('bottom_v3')
        if lg=='NHL' and i in club_low:
            groups.append('bottom_v3_clubs')
        for g in groups:
            buckets[task, lg, k, g].append((true, methods, n, seen))
    for (task, lg, k, g), samples in sorted(buckets.items()):
        actual = np.array([unit(k, x) for x, _, _, _ in samples])
        base = np.array([unit(k, d['simple']) for _, d, _, _ in samples])
        for m in samples[0][1]:
            pred = np.array([unit(k, d[m]) for _, d, _, _ in samples])
            err = pred - actual
            gain = np.abs(base - actual) - np.abs(err)
            n = len(samples)
            vs3 = None
            if task == 'future':
                ref = np.array([unit(k, d['v3']) for _, d, _, _ in samples])
                vs3 = np.abs(ref - actual) - np.abs(err)
            yield dict(test=task, league=lg, metric=k, skill=TARGETS[k][0], unit=TARGETS[k][2],
                       cohort=g, method=m, n=n, min_train=min(t[2] for t in samples),
                       supported=sum(int(t[3] >= (1 if task == 'future' else 2)) for t in samples),
                       mae=rounded(np.abs(err).mean()), bias=rounded(err.mean()),
                       rmse=rounded(np.sqrt(np.mean(err ** 2))), correlation=corr(pred, actual),
                       mae_gain=rounded(gain.mean()),
                       paired_se=rounded(gain.std(ddof=1) / np.sqrt(n) if n >= 2 else None),
                       gain_vs_v3=rounded(vs3.mean() if vs3 is not None else None),
                       se_vs_v3=rounded(vs3.std(ddof=1) / np.sqrt(n) if vs3 is not None and n >= 2 else None))


def transfers(action):
    # One row per person per metric/direction/window. Within-year comparisons
    # carry no assertion about which team or league was first.
    # Midranks in observed league/season/position cohorts, without imputing a
    # missing entry in any provider's leaderboard. No percentiles for top speed.
    cohorts = defaultdict(list)
    for (i, y, lg), f in action.items():
        for k in TARGETS:
            if k != 'speed' and eligible(k, f):
                cohorts[y, lg, pos(i), k].append(f[k][0])
    ref = {key: np.sort(values) for key, values in cohorts.items() if len(values) >= 20}

    def percentile(i, y, lg, k, v):
        group = ref.get((y, lg, pos(i), k))
        if group is not None:
            return 50. * (group.searchsorted(v) + group.searchsorted(v, side='right')) / len(group)

    for window in ('same', 'next', 'switch'):
        lag = int(window != 'same')
        for a, b in permutations(LEAGUES, 2):
            if not lag and a > b:
                continue
            pairs = [(i, y, f, action[i, y + lag, b]) for (i, y, lg), f in action.items()
                     if lg == a and (i, y + lag, b) in action]
            if window == 'switch':
                pairs = [(i, y, f, g) for i, y, f, g in pairs
                         if (i, y, b) not in action and (i, y + 1, a) not in action]
            for k in TARGETS:
                best = {}
                for i, y, f, g in pairs:
                    if eligible(k, f) and eligible(k, g):
                        key = min(f[k][1], g[k][1]), y
                        if i not in best or key > best[i][0]:
                            best[i] = (key, unit(k, f[k][0]), unit(k, g[k][0]),
                                       percentile(i, y, a, k, f[k][0]), percentile(i, y + lag, b, k, g[k][0]))
                x = np.array([t[1] for t in best.values()])
                y = np.array([t[2] for t in best.values()])
                ranks = [(t[3], t[4]) for t in best.values() if None not in t[3:]]
                u = np.array([t[0] for t in ranks])
                v = np.array([t[1] for t in ranks])
                n = len(best)
                yield dict(window=window, league_a=a, league_b=b,
                           common=len(set(t[0] for t in pairs)), metric=k, unit=TARGETS[k][2], n=n,
                           mean_a=rounded(x.mean() if n else None), mean_b=rounded(y.mean() if n else None),
                           median_change=rounded(np.median(y - x) if n else None),
                           sd_change=rounded(np.std(y - x, ddof=1) if n >= 2 else None),
                           correlation=corr(x, y), percentile_n=len(ranks),
                           percentile_change=rounded(np.median(v - u) if ranks else None),
                           percentile_correlation=corr(u, v))


def run():
    ss, before, after, action = observations()
    assert all(i == rid(i) and i not in Q and 2021 <= y <= 2025
               for i, y, _ in before.keys() | after.keys())
    # Treat a hidden value as unavailable, even when supplied to the evaluator.
    sample = [dict(speed=(i, 1), hits60=(i, 1), take=(i / 3, 1)) for i in range(25)]
    probe = dict(speed=(999, 1), hits60=(5, 1), take=(3, 1))
    check = list(masked(sample, [probe], 'speed', 'hits60 take'))
    probe.pop('speed')
    assert check == list(masked(sample, [probe], 'speed', 'hits60 take'))
    rows = restore(action) + temporal(before, after, action)
    results = list(summarize(ss, rows))
    links = list(transfers(action))
    assert len({(t, i, lg, k) for t, i, lg, k, *_ in rows}) == len(rows)
    assert all(r['mae'] <= r['rmse'] and r['supported'] <= r['n'] for r in results)
    assert all(0 <= r['percentile_n'] <= r['n'] <= r['common'] for r in links)
    csvout('Validation', results)
    csvout('Transfers', links)
    print(len(results), len(links))


if __name__ == '__main__':
    run()
