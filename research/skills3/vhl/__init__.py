"""VHL 2022–26. All inputs are read only. Do not mix samples and season totals."""
from collections import defaultdict
from datetime import date
import csv
import json
from pathlib import Path
import re

HERE = Path(__file__).resolve().parent
LOCAL = HERE / 'local'
ROOT = HERE.parents[2]
SNAPSHOT = ROOT.parent / 'Data-G31-v2/private/baseline/snapshot'
SEASONS = {2025: 1374, 2024: 1306, 2023: 1230, 2022: 1166}
BASE = 'https://www.vhlru.ru'


def _read(path, sep=','):
    with path.open(encoding='utf-8-sig', newline='') as stream:
        return list(csv.DictReader(stream, delimiter=sep))


def _records(path):
    if path.exists():
        with path.open(encoding='utf-8-sig') as stream:
            for line in stream:
                if line.strip():
                    yield json.loads(line)


def _norm(name):
    return ' '.join(name.lower().replace('ё', 'е').split())


def _seconds(mmss):
    m, s = map(int, mmss.split(':'))
    if m < 0 or not 0 <= s < 60:
        raise ValueError(mmss)
    return 60 * m + s


def _check(row):
    assert 2022 <= row['season'] <= 2025 and row['gp'] > 0
    assert 0 < row['seconds'] <= 3900 * row['gp'], row
    if row['role'] == 'G':
        assert row['shots'] >= row['saves'] >= 0
        assert 0 <= row['shutouts'] <= row['gp']
    else:
        assert row['draws'] >= row['drawsWon'] >= 0
        assert row['goals'] >= row['ppGoals'] >= 0 and row['shifts'] >= 0
    return row


def _season(row, year):
    role, _, _, team = row[:4]
    gp = int(row[4])
    host = 'https://vhlru.ru' if year == 2022 else BASE
    result = dict(team=team, season=year, role=role, gp=gp,
                  source=f'{host}/stats/players/{SEASONS[year]}/')
    if role == 'G':
        assert len(row) == 18 and int(row[8]) == int(row[9]) + int(row[10])
        result.update(shots=int(row[8]), saves=int(row[10]), shutouts=int(row[15]),
                      pim=int(row[16]), seconds=_seconds(row[17]))
    else:
        assert len(row) == 28 and int(row[5]) + int(row[6]) == int(row[7])
        result.update(goals=int(row[5]), assists=int(row[6]), plusMinus=int(row[8]),
                      pim=int(row[11]), ppGoals=int(row[13]), shGoals=int(row[14]),
                      shots=int(row[18]), draws=int(row[21]), drawsWon=int(row[22]),
                      seconds=gp * _seconds(row[24]), shifts=round(gp * float(row[25])))
        if year >= 2023:  # no recording in 2022/23
            result.update(hits=int(row[26]), blocks=int(row[27]))
    return _check(result)


def _tables():
    for season, tournament in SEASONS.items():
        path = LOCAL / f'{tournament}.tsv'
        if not path.exists():
            continue
        with path.open(encoding='utf-8-sig', newline='') as stream:
            for row in csv.reader(stream, delimiter='\t'):
                if row and row[0] in ('G', 'F', 'D') and int(row[4]) > 0:
                    yield season, row


def _anchors():
    # Identity keys only. Never transfer competition outcomes from a later year.
    snap = _read(SNAPSHOT / 'observations.csv')
    g31 = defaultdict(set)
    for o in snap:
        if o['feed'] == 'S25' and o['source_season'] == '2025/26' and o['player_id']:
            g31[o['team'], o['role'], o['jersey']].add(o['player_id'])
    players = {p['player_id']: p for p in _read(ROOT.parent / 'Research-G3/players.csv')}
    indexed = defaultdict(set)
    for season, r in _tables():
        if season != 2025:
            continue
        role, name, no, team = r[:4]
        for pid in g31[team, role, no]:
            parts = re.sub(r'\(\d+\)', '', players[pid]['name']).split()
            if _norm(parts[-1] + ' ' + parts[0]) == _norm(' '.join(name.split()[:2])):
                indexed[role, _norm(name)].add(pid)
    # Official cards resolve namesakes without borrowing another player's rates.
    audit = {r['id']: r for r in _read(ROOT / 'VhlAudit.csv', ';')}
    cards = {}
    for number, name, dob, gp in _records(LOCAL / 'cards.jsonl'):
        vid = 'vhl' + number
        if vid not in audit or audit[vid]['birth'] != dob:
            continue
        pid = audit[vid]['khlId'] or vid
        if pid not in players:
            continue
        role = players[pid]['game_position']
        indexed[role, _norm(name)].add(pid)
        cards[pid] = gp
    return {k: next(iter(v)) for k, v in indexed.items() if len(v) == 1}, players, cards


def _partners(rows):
    """Leave-one-out, pooled P/60. Unmatched skaters contribute to the denominator."""
    totals = defaultdict(lambda: [0, 0, 0])
    for r in rows:
        if r['role'] == 'G':
            continue
        group = totals[r['team']]
        group[0] += 1
        group[1] += r['goals'] + r['assists']
        group[2] += r['seconds']
    for r in rows:
        n, points, seconds = totals[r['team']]
        if r['role'] != 'G':
            n -= 1
            points -= r['goals'] + r['assists']
            seconds -= r['seconds']
        if n and seconds > 0:
            r.update(partnerCount=n, partnerP60=round(3600 * points / seconds, 6))


def extra():
    """One regular season per project player. No retrospective roster inference."""
    mapping, players, cards = _anchors()
    result = {}
    context = []
    for year, row in _tables():
        role, name = row[:2]
        record = _season(row, year)
        if year == 2025:
            context.append(record)
        pid = mapping.get((role, _norm(name)))
        if not pid:
            continue
        birth = int(players[pid]['birth_year_game'])
        if year - birth < 15:
            continue
        key = (pid, year)
        if key in result:
            raise ValueError(f'not a unique VHL aggregate: {key}')
        if pid in cards and cards[pid].get(str(year)) != int(row[4]):
            continue
        record['id'] = pid
        record['identity_rule'] = ('official_id_dob_gp' if pid in cards else
                                   'G31_historical_roster' if year == 2025 else
                                   'unique_full_label_role')
        result[key] = record
    _partners(context)
    return list(result.values())


def _lineup(game, day, raw, pid):
    role, team, _no, name, gp = raw[:5]
    host = 'https://vhlru.ru' if game in {898242, 898243, 898244, 898246, 898248, 898249} else BASE
    result = dict(id=pid, role=role, team=team, gp=int(gp), game=game,
                  date=day, season=2025, source=f'{host}/report/1374/?idgame={game}')
    if role == 'G':
        assert len(raw) == 17 and int(raw[8]) == int(raw[9]) + int(raw[10])
        result.update(shots=int(raw[8]), saves=int(raw[10]), shutouts=int(raw[14]),
                      pim=int(raw[15]), seconds=_seconds(raw[16]))
    else:
        assert len(raw) == 25 and int(raw[5]) + int(raw[6]) == int(raw[7])
        result.update(goals=int(raw[5]), assists=int(raw[6]), plusMinus=int(raw[8]),
                      pim=int(raw[9]), ppGoals=int(raw[11]), shGoals=int(raw[12]),
                      shots=int(raw[16]), draws=int(raw[18]), drawsWon=int(raw[19]),
                      seconds=_seconds(raw[21]), shifts=int(raw[22]),
                      hits=int(raw[23]), blocks=int(raw[24]))
        if '(К)' in name:
            result['captain'] = True
    return _check(result)


def games():
    """Additional games only. Never add these counts to the season totals."""
    if not (LOCAL / '1374.tsv').exists():
        return []
    mapping = _anchors()[0]
    past = {int(r['event'][1:]) for r in _read(SNAPSHOT / 'observations.csv')
            if r['league'] == 'VHL' and r['feed'] == 'protocol' and r['event'].startswith('P')}
    allowed = {r['id'] for r in extra() if r['season'] == 2025}
    output = {}
    for file in sorted(LOCAL.glob('proto*.jsonl')):
        for game, day, lines in _records(file):
            if game in past:
                continue
            assert 898240 <= game <= 899231
            assert date(2025, 9, 1) <= date.fromisoformat(day) <= date(2026, 3, 18)
            for raw in lines:
                role, _, _, name = raw[:4]
                name = re.sub(r'\s*\([КАAK]\)\s*$', '', name)
                pid = mapping.get((role, _norm(name)))
                if pid not in allowed:
                    continue
                row = _lineup(game, day, raw, pid)
                if (game, pid) in output and output[game, pid] != row:
                    raise ValueError(f'conflicting box scores {game} {pid}')
                output[game, pid] = row
    return [output[k] for k in sorted(output)]


def announcements():
    """Public announcements on or before July 31. Not proof of registration."""
    data = _read(HERE / 'announcements.csv')
    names = {r['name'] for r in _read(ROOT / 'VhlClubs.csv', ';')}
    ids = {r['id'] for r in _read(ROOT / 'VhlReserve.csv', ';')}
    assert len({r['id'] for r in data}) == len(data)
    for r in data:
        assert r['id'] in ids and r['club'] in names
        assert date(2026, 5, 1) <= date.fromisoformat(r['published']) < date(2026, 8, 1)
        assert re.fullmatch(r'https://(?:www\.)?vhlru\.ru/lenta/\d+/', r['source'])
        r['contractThrough'] = int(r['contractThrough']) if r['contractThrough'] else None
    return data
