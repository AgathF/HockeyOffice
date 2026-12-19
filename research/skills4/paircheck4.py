"""Compare saved ratings under fixed pair and evidence masks, without estimating players."""
import base64
import gzip
import json
import statistics
from collections import defaultdict
from itertools import combinations
from math import sqrt

from inputs4 import L, PREV, Q, csvout, index, load, old, rid
from model4 import GK, SK, RULES, classify, mix
from signals4 import aggregate, collect

VERSIONS = ('v3', 'control', 'final')
# Same semantic exclusions as in review4. No physical-only, scout-only or
# simulated substitutions. A metric must exist under the same key on both sides.
CHANGED = {'hockey_sense', 'coordination', 'g_pads', 'g_positioning', 'g_balance'}
EXCLUDE = {'mass', 'build', 'reach'}
CONTROLS = ['sim100030', 'sim100093', 'khl496', 'goldobin', 'khl25400']


def signals(names):
    return frozenset(k for k in names if k and k not in EXCLUDE and not k.startswith('expert_'))


def cohorts(c):
    nhl = index(load(L/'NhlScope.csv'))
    for league in ('KHL', 'VHL', 'NHL', 'NHL-active'):
        ids = [i for i in c if c[i]['league'] == league[:3] and
               (league != 'NHL-active' or nhl[i]['status'] in ('regular', 'bench', 'reserve'))]
        if league == 'NHL-active':
            assert len(ids) == 996
        for pos in 'FDG':
            group = [i for i in ids if c[i]['position'] == pos]
            lower = sorted(group, key=lambda i: (float(c[i]['v3']), i))[:len(group)//3]
            if league != 'NHL-active':
                assert set(lower) == {i for i in group if c[i]['bottom'] == '1'}
            assert len(lower) == len(set(map(rid, lower)))
            yield league, pos, len(group), lower


def read_profiles(c, ids):
    control = index(load(L/'Control.csv'))
    final = index(load(L/'Profiles.csv'))
    previous = index(load(PREV/'expected341.csv', ';'))
    names = [s.split('|') for s in gzip.decompress((PREV/'Skills341.gz').read_bytes()).decode().splitlines()[1:3]]
    evidence = defaultdict(dict)
    for r in old('SkillEvidence'):
        if r['id'] in ids and r['category'] != 'E':
            evidence[r['id']][r['skill']] = signals(json.loads(r['inputs']))
    trace = defaultdict(dict)
    with (L/'SkillTrace.jsonl').open(encoding='utf8') as src:
        for line in src:
            row = json.loads(line)
            if row['observed_only'] is not None:
                trace[row['rating_id']][row['skill']] = row
    # Control.csv stores grades and marks, but not the selected features.
    # Replay only the deterministic feature selection to verify each grade.
    raw, _, _ = collect(False)
    original = aggregate(raw)
    profiles = {}
    for i in sorted(ids):
        j = rid(i)
        assert j not in Q and j == control[i]['rating_id'] == final[i]['rating_id']
        goalie = c[i]['position'] == 'G'
        keys = GK if goalie else SK
        points = dict(zip(names[int(goalie)], base64.b64decode(previous[i]['points']), strict=True))
        value = (int(previous[i]['overall100']), int(control[i]['overall100']), int(final[i]['overall100']))
        assert value[0] == round(float(c[i]['v3'])*100)
        scores = (points, {k: int(control[i][k]) for k in keys}, {k: int(final[i][k]) for k in keys})
        used = {}
        for k, b, d in zip(keys, control[i]['grades'], final[i]['grades'], strict=True):
            if k in CHANGED:
                continue
            selected = mix(original[j], RULES[k])[2]
            assert classify(k, selected) == b, (i, k, b)
            row = trace[j].get(k)
            assert (d == 'E') == (row is None)
            if row:
                assert row['grade'] == d and row['observed_only'] == scores[2][k]
            f = (evidence[i].get(k, frozenset()), signals(selected),
                 signals(row['features'].split(',')) if row else frozenset())
            used[k] = (f[0] & f[1] & f[2], *f)
        profiles[i] = value, scores, used
    return profiles


def anchored(left, right, mode):
    """Maximum matching of skill to common input, independent of the marks."""
    graph = {}
    for k in left:
        both = left[k][mode] & right[k][mode]
        if both:
            graph[k] = sorted(both)
    # A primary assist rate used in several skills should count only once.
    assigned = {}

    def augment(k, visited):
        for metric in graph[k]:
            if metric in visited:
                continue
            visited.add(metric)
            if metric not in assigned or augment(assigned[metric], visited):
                assigned[metric] = k
                return True
        return False

    for k in graph:
        augment(k, set())
    return tuple(assigned.values())


class Summary:
    def __init__(self):
        self.n = self.empty = self.short = self.equal = self.same_shape = self.near = self.both = 0
        self.distances = []
        self.shapes = []
        self.axes = []
        self.closest = {}

    def add(self, i, j, a, b, shared):
        self.n += 1
        n = len(shared)
        if n < 3:
            if n:
                self.short += 1
            else:
                self.empty += 1
            return
        delta = [a[k] - b[k] for k in shared]
        # RMS after subtracting each player's mean on this very same support.
        sq = n*sum(x*x for x in delta) - sum(delta)**2
        dist = sqrt(sq)/n
        self.equal += not any(delta)
        self.same_shape += sq == 0
        self.near += sq < 4*n*n
        self.both += min(delta) <= -5 and max(delta) >= 5
        self.distances.append(dist)
        self.axes.append(n)
        # A wider rating scale alone cannot change a pair's shape correlation.
        aa = n*sum(a[k]**2 for k in shared) - sum(a[k] for k in shared)**2
        bb = n*sum(b[k]**2 for k in shared) - sum(b[k] for k in shared)**2
        if aa and bb:
            self.shapes.append((aa + bb - sq) / (2*sqrt(aa*bb)))
        for person in (i, j):
            self.closest[person] = min(self.closest.get(person, dist), dist)

    def result(self):
        def med(xs):
            return round(statistics.median(xs), 4) if xs else None
        n = len(self.distances)
        assert self.empty + self.short + n == self.n
        return dict(close=self.n, zero=self.empty, one_two=self.short, comparable=n,
                    players=len(self.closest), median_axes=med(self.axes), median_rms=med(self.distances),
                    median_nearest=med(self.closest.values()), equal=self.equal,
                    same_shape=self.same_shape, near=self.near,
                    near_share=round(self.near/n, 5) if n else None,
                    crossing5=self.both, crossing5_share=round(self.both/n, 5) if n else None,
                    nonconstant=len(self.shapes), median_shape_r=med(self.shapes),
                    shape95=sum(r >= .95 for r in self.shapes))


def compare(group, profiles):
    league, pos, population, bottom = group
    ids = [i for i in bottom if rid(i) not in Q]
    stats = {(s, v): Summary() for s in ('final_peers', 'all_close', 'own_support') for v in range(3)}
    for i, j in combinations(ids, 2):
        oa, a, la = profiles[i]
        ob, b, lb = profiles[j]
        if abs(oa[2] - ob[2]) > 200:
            continue
        common = anchored(la, lb, 0)
        all_close = all(abs(x-y) <= 200 for x, y in zip(oa, ob))
        for v in range(3):
            stats['final_peers', v].add(i, j, a[v], b[v], common)
            if all_close:
                stats['all_close', v].add(i, j, a[v], b[v], common)
            own = anchored(la, lb, v+1)
            stats['own_support', v].add(i, j, a[v], b[v], own)
    for (s, v), summary in stats.items():
        yield dict(league=league, position=pos, population=population, bottom=len(bottom),
                   excluded=len(bottom)-len(ids), cohort=s, version=VERSIONS[v], **summary.result())


def run():
    c = index(load(L/'Cohorts.csv'))
    groups = list(cohorts(c))
    ids = {i for _, _, _, group in groups for i in group if rid(i) not in Q}
    profiles = read_profiles(c, ids | set(CONTROLS))
    records = [row for group in groups for row in compare(group, profiles)]
    csvout('BottomEvidence', records)
    print(len(records), 'aggregate rows')
    for i in CONTROLS:
        print(i, profiles[i][0])


if __name__ == '__main__':
    run()
