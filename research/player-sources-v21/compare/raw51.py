"""Recreate continuous scores immediately before integer rounding in PlayerSkills 5.1."""
import json
from collections import defaultdict
from pathlib import Path
from math import floor

HOME = Path(__file__).resolve().parents[1]
ROOT = HOME.parents[2]
V4 = ROOT / 'Research-PlayerSkills-v4/research/skills4/local'
V5 = ROOT / 'Research-PlayerSkills-v5/research/skills5/local'


def read(path):
    with path.open(encoding='utf-8-sig') as file:
        yield from map(json.loads, file)


def baseline():
    for row in read(V5 / 'Profiles51.jsonl'):
        if row['scope'] == '1' and (row['league'] != 'NHL' or row['status'] in {'regular', 'bench', 'reserve'}):
            yield row


def speed51(peak, earlier):
    # evidence5.revise replays signals4.aggregate on a single individual.
    # This invokes the fixed reference also for edge_repeated_speed.
    rows = [dict(value=peak, metric='speed', lg='KHL', year=2024, n=12)] + earlier
    num = den = 0.
    for key, mu, sigma, h, decay, weight in [('speed', 35.6, 1.6, 5, .78, 6), ('edge_repeated_speed', 34, 1.5, 4, .63, 2)]:
        observations = [x for x in rows if x['metric'] == key]
        if not observations:
            continue
        assert len({(x['lg'], x['year']) for x in observations}) == len(observations)
        zsum = exposure = 0.
        for x in observations:
            assert x['lg'] in ('KHL', 'NHL', 'VHL') and x['year'] <= 2025
            z = max(-2.7, min(2.7, (x['value'] - mu) / sigma))
            if key == 'speed' and x['lg'] == 'NHL' and x['n'] < 12:
                z = max(-1, z)
            e = round(min(x['n'], 3*h) * decay**(2025-x['year']), 5)
            zsum += e * round(z, 5)
            exposure += e
        rel = exposure / (exposure+h)
        if key == 'speed':
            rel = max(.72, rel)
        num += weight * zsum / exposure * rel
        den += weight
    return 75 + 12.8*num/den


def raw51():
    active = {r['rating_id']: r for r in baseline()}
    assert len(active) == 2428
    raw = {}
    for row in read(V4 / 'SkillTrace.jsonl'):
        key = row['rating_id'], row['skill']
        if key[0] in active:
            assert key not in raw
            raw[key] = row['raw']
    assert len(raw) == 65960
    new = defaultdict(list)
    for r in read(V5 / 'NewSources.jsonl'):
        assert r['date'] < '2026-08-01'
        if r['quality'] != 'STYLE_ONLY':
            new[r['rating_id'], r['skill']].append(r)
    peaks = {i for (i,k) in new if k == 'speed'}
    earlier = defaultdict(list)
    for r in read(V4 / 'FeatureSamples.jsonl'):
        if r['rating_id'] in peaks and r['metric'] in ('speed', 'edge_repeated_speed'):
            earlier[r['rating_id']].append(r)
    changes = {(r['rating_id'], r['skill']):r for r in read(V5 / 'Changes.jsonl')}
    assert set(changes) == set(new)
    for key, entries in new.items():
        i, skill = key
        if i not in active:
            continue
        old, first = changes[key], entries[0]
        if first['quality'] == 'MAX':
            val = speed51(first['value'], earlier[i])
        elif first['quality'] == 'COUNT':
            val = 75 + 11.6 * .29
            if old['old_grade'] != 'E':
                val = old['previous'] + .18 * max(0, val - old['previous'])
        elif first['quality'] == 'EXPERT':
            goalie = skill.startswith('g_')
            val = (70 if goalie else 75) + (9 if goalie else 11.6) * .40 * first['value']
        else:
            assert skill == 'g_stick'
            num = den = 0.
            for x in entries:
                y = int(x['date'][:4]) - int(int(x['date'][5:7]) < 8)
                n = x['episodes']
                weight = (min(285, n) if n else 18) * .63**(2025-y)
                num += weight * max(-2.7, min(2.7, (x['value']-80)/6))
                den += weight
            val = 70 + 9*num/(95+den)
        raw[key] = val
    # Compare on the bounded scale. A value beyond the 99 cap must not simulate
    # extra variation in one of the continuous profiles.
    for (i,k), value in raw.items():
        value = raw[i,k] = min(99., max(1., value))
        assert floor(value+.5) == int(active[i][k]), (i,k,value,active[i][k])
    return raw


if __name__ == '__main__':
    print('v5.1, matched after rounding', len(raw51()))
