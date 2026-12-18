"""Curated pre-opening KHL observations. No requests to the league's website."""
import csv
from datetime import date
from math import isfinite
from pathlib import Path

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[2]
SCALE = PROJECT.parent / 'Research-NHL-v2/research/nhl/local/scale/input/telemetry.csv'
UNITS = {
    'captain': 'flag', 'alternate': 'flag',
    'shootoutAttempts': 'count', 'shootoutWon': 'count',
    'speed_kmh': 'km/h', 'shot_kmh': 'km/h',
    'bursts32': 'count', 'accelerations': 'count',
    'distance_m': 'm', 'carrying_m': 'm', 'work_m': 'm', 'sprint_m': 'm',
    'passes': 'count', 'pass_pct': '%', 'screens': 'count', 'battles_won': 'count',
    'xg': 'goals', 'gsax': 'goals',
}
LEGACY_KEYS = {
    'max_kmh': ('dec', 'speed_kmh'),
    'accelerations2': ('mar', 'accelerations'),
    'bursts32': ('reg', 'bursts32'),
}
REG_ONLY = {'xg', 'gsax', 'bursts32', 'screens', 'battles_won', 'distance_m',
            'carrying_m', 'passes'}


def rows(path, delimiter=','):
    with path.open(encoding='utf-8-sig', newline='') as stream:
        yield from csv.DictReader(stream, delimiter=delimiter)


def extra():
    """Return one dated record per game key/metric. Do not rank missing players."""
    rates = {row['id']: row for row in rows(PROJECT / 'PlayerRates.csv', ';')
             if row['season'] == '2025'}
    names = {row['id']: row['name'] for row in rows(PROJECT / 'LeaguePlayers.csv', ';')}
    sources = {row['source_key']: row for row in rows(HERE / 'sources.csv')}
    result = {}

    def add(pid, key, metric, value, n=1):
        src = sources[key]
        pub = src['published']
        if not (date(2025, 8, 1) <= date.fromisoformat(pub) < date(2026, 8, 1)):
            raise ValueError(f'Outside observation window: {key}')
        if metric in REG_ONLY and key != 'reg':
            raise ValueError(f'Partial total passed as regular season: {metric}')
        if pid not in names or (pid, metric) in result:
            raise ValueError(f'Unknown ID or duplicate metric: {pid} {metric}')
        if (key == 'so') != (metric in ('shootoutWon', 'shootoutAttempts')):
            raise ValueError(f'Wrong observation period: {pid} {metric}')
        if key != 'so' and bool(rates[pid]['saves']) != (metric == 'gsax'):
            raise ValueError(f'Wrong position: {pid} {metric}')
        value = float(value)
        if not isfinite(value) or int(n) < 1 or (value < 0 and metric != 'gsax'):
            raise ValueError(f'Invalid measurement: {pid} {metric}')
        if metric == 'pass_pct' and value > 100:
            raise ValueError(f'Invalid percentage: {pid}')
        if metric in {'captain', 'alternate'} and (
                (pid, 'captain') in result or (pid, 'alternate') in result):
            raise ValueError(f'Repeated leadership evidence: {pid}')
        result[pid, metric] = dict(id=pid, metric=metric, value=value,
                                   unit=UNITS[metric], source=src['source'],
                                   observed=src['observed'], published=pub,
                                   n=int(n), season=2025)

    for row in rows(HERE / 'appointments.csv'):
        for k in ('captain', 'alternate'):
            for pid in row[k+'s'].split():
                add(pid, row['source_key'], k, 1)
    for row in rows(SCALE, ';'):
        pid = row['existing_id']
        if not pid:
            continue
        key, metric = LEGACY_KEYS[row['metric']]
        surname = names[pid].casefold().replace('ё', 'е')
        club = rates[pid]['sourceClub']
        if (row['date'] != sources[key]['published']
                or not surname.endswith(' '+row['name'].casefold().replace('ё', 'е'))
                or club != row['club']):
            raise ValueError(f'Unconfirmed link to NHL v2 input: {pid}')
        add(pid, key, metric, row['value'])
    for row in rows(HERE / 'local/reading.csv'):
        add(row['id'], row['source_key'], row['metric'], row['value'], row['n'])
    for (pid, metric), row in result.items():
        if metric in ('shootoutAttempts', 'shootoutWon'):
            a = result[pid, 'shootoutAttempts']
            w = result[pid, 'shootoutWon']
            if w['value'] > a['value'] or a['value'] != row['n'] or row['source'] != sources['so']['source']:
                raise ValueError(f'Inconsistent career shootouts: {pid}')
    return [result[key] for key in sorted(result)]


if __name__ == '__main__':
    from collections import Counter
    from hashlib import sha256
    observations = extra()
    print(len(observations), 'observations for', len({r['id'] for r in observations}), 'skaters and goalies')
    print(Counter(r['metric'] for r in observations))
    print(Counter(r['unit'] for r in observations))
    for path in (SCALE, HERE / 'local/reading.csv'):
        print(path.name, sha256(path.read_bytes()).hexdigest())
    # Input guard and independent cross-check for the five traded goalies.
    rate = {r['id']: r for r in rows(PROJECT / 'PlayerRates.csv', ';')
            if r['season'] == '2025' and r['saves'] and r['sourceClub'] == 'Все команды'}
    checks = list(rows(HERE / 'goalie_toi.csv'))
    assert set(rate) == {r['id'] for r in checks}
    for r in checks:
        p = rate[r['id']]
        assert (r['season'],r['gp'],r['shots'],r['saves']) == (
            p['season'],p['games'],p['shots'],p['saves'])
        assert abs(2*float(p['seconds'])/int(r['seconds'])-1) < .004
        assert 20 < int(r['shots'])*3600/int(r['seconds']) < 40

    # Independent club totals. Spot checks only, do not add another observation.
    sk = {r['id']:r for r in rows(PROJECT / 'PlayerRates.csv', ';') if r['season']=='2025'}
    club = {
        'sim100073': {'games':68, 'goals':16, 'assists':24},
        'sim100063': {'blocks':111, 'plusMinus':10},
        'sim100071': {'shots':133}, 'sim100424': {'hits':108},
        'sim100060': {'shutouts':8}, 'sim100306': {'games':68, 'goals':14, 'assists':29, 'blocks':106},
    }
    for pid, fields in club.items():
        assert all(int(sk[pid][field]) == expected for field, expected in fields.items()), pid
    assert len(observations) == 368 and len({r['id'] for r in observations}) == 192
    assert len({r['source'] for r in observations}) == 29
    print('5 goalie workloads and 6 player cross-checks passed.')
