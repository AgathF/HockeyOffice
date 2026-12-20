"""PS 2.1: reviewed publications and manually transcribed Sportlogiq observations."""
import csv
import hashlib
import json
import re
from collections import Counter
from datetime import date
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
SRC = ROOT / 'Research-PlayerSources-v2/research/player-sources-v2/local'
NHL = ROOT / 'Research-NHL-v3/research/nhl/local/NHL-Opening-v3'
LOCAL = HERE.parent / 'local/methods'
FEED = 'PS-V21-M14'
INPUT = 'df8f2fa6b2156b457962f637cb33d9fece3432e98615140c481ad244f6d7f0e3'
CUTOFF = '2026-08-01'


def table(path, sep=';'):
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f, delimiter=sep)


def prior(name):
    with (SRC / 'tables' / (name + '.jsonl')).open(encoding='utf-8-sig') as f:
        yield from map(json.loads, f)


def write(name, rows):
    p = LOCAL / (name + '.jsonl')
    p.with_suffix('.tmp').write_text(''.join(json.dumps(x, ensure_ascii=False, allow_nan=False) + '\n' for x in rows),
                                     encoding='utf8', newline='\n')
    p.with_suffix('.tmp').replace(p)


def main():
    sources = json.loads((HERE / 'registry.json').read_bytes())
    old = {r['source_id'] for r in prior('Registry')}
    skills = {r['skill'] for r in prior('Skills48')}
    ids = {x['source_id'] for x in sources}
    assert ids & old == {'PS-W12', 'PS-M3', 'PS-W16'}
    assert len(ids) == len(sources) == 17
    assert all(set(s['skills'].split()) <= skills for s in sources)
    assert all(re.fullmatch('[a-f0-9]{40}', s['version']) for s in sources if s['url'].startswith('https://github.com/'))
    LOCAL.mkdir(parents=True, exist_ok=True)
    raw = (LOCAL / 'extract.json').read_bytes()
    assert hashlib.sha256(raw.replace(b'\r\n', b'\n')).hexdigest() == INPUT
    data = json.loads(raw)
    players = {r['rating_id']: r for r in prior('Players')}
    roster = {int(r['nhl_id']): r for r in table(NHL / 'exports/csv/OpeningRosterAugust.csv')}
    stints = {(int(r['nhl_id']), int(r['season'][:4]), r['club']): r
              for r in table(NHL / 'exports/csv/NHLClubStints.csv')
              if r['game_type'] == '2' and int(r['gp'] or 0) > 0}
    box = {(r['gameid'], int(r['playerId'])): r
           for r in table(NHL / 'raw/v2/skills/box25.csv', ',')
           if r['gameid'].startswith('202502') and r['playerId'] and r['abbrev'] == 'SEA'}
    old_events = json.loads((SRC / 'nhl_extra/goals.json').read_bytes())['events']
    calendar = {str(r['game']): r['date'] for r in old_events.values()
                if 55 in (r['home'], r['away']) and r['type'] == 2 and r['date'] < CUTOFF}
    facts = []
    for row in data['season']:
        facts.append(build(row, roster, players, stints))
    for game in data['games']:
        gid = game['game']
        day = game['date']
        assert gid[4:6] == '02' and day < CUTOFF
        assert 0 <= (date.fromisoformat(game['published']) - date.fromisoformat(day)).days <= 1
        if gid in calendar:
            assert calendar[gid] == day
        for token in game['tokens'].split():
            pid, sign, n = re.fullmatch(r'(\d{7})([+-])(\d+)', token).groups()
            pid = int(pid)
            club = 'COL' if pid == 8478420 else 'SEA'
            if gid.startswith('2025'):
                assert box[gid, pid]['gameDate'] == day
            label = 'входы' if sign == '+' else 'выходы'
            note = f'Контролируемые {label} за матч. Состав бригады и число попыток не указаны. Отбор заметных игроков.'
            if gid == '2025020340':
                note += ' Бенирс, Эберле, Марчмент играли преимущественно против звена Малкина.'
            fact = build(dict(game, id=pid, club=club, year=int(gid[:4]), skill='hockey_sense',
                              metric='controlled_entries' if sign == '+' else 'controlled_exits',
                              value=int(n), unit='count', kind='proxy', note=note), roster, players, stints)
            fact['opponent'] = game['opp'] if club == 'SEA' else 'SEA'
            if gid.startswith('2025'):
                fact['toi_game'] = box[gid, pid]['toi']
            facts.append(fact)
    assert len(facts) == len({x['event_id'] for x in facts}) == 78
    assert all(r['skill'] in skills for r in facts)
    assert {x['url'] for x in facts}.isdisjoint(r['url'] for r in prior('Registry'))
    people = {x['rating_id'] for x in facts}
    pairs = {(x['rating_id'], x['skill']) for x in facts}
    print('methods', len(sources), 'facts', len(facts), 'people', len(people),
          'pairs', len(pairs), 'links', len({x['url'] for x in facts}),
          'games', len({x['game'] for x in facts if x['game']}),
          'previously blank', [p for p in sorted(people) if not players[p]['usable']],
          'by kind', Counter(x['kind'] for x in facts))
    write('sources', sources)
    write('facts', facts)


def build(r, roster, players, stints):
    pid, club, year = r['id'], r['club'], r['year']
    rid = 'nhl' + str(pid)
    ref = roster[pid]
    pos = 'F' if ref['position'] in {'C', 'L', 'R'} else ref['position']
    assert pos == players[rid]['position'] and ref['name_ru'] == players[rid]['name']
    assert 2023 <= year <= 2025 and str(year) <= r['published'] < CUTOFF
    assert r['url'].startswith(('https://www.nhl.com/kings/news/', 'https://www.nhl.com/kraken/news/'))
    assert r['value'] > 0 and (not r['unit'].startswith('pct') or r['value'] <= 100)
    game = r.get('game')
    league = 'AHL' if club == 'ONT' else 'NHL'
    identity = f"{ref['name_en']} · NHL {pid} · {ref['birth_date']} · {ref['position']}"
    if league == 'NHL':
        gp = sum(int(stints[pid, year, c]['gp']) for c in club.split('|'))
        identity += ' · NHLClubStints'
    else:
        assert ref['name_en'] == 'Angus Booth' and ref['club'] == 'LAK' and year == 2025
        gp = 61
        identity += ' · https://ontarioreign.com/roster/angus-booth'
    return dict(rating_id=rid, skill=r['skill'], source_id=FEED, observed_league=league,
                club=club, season=year, stage='REG', date=r.get('date'), game=game,
                metric=r['metric'], value=r['value'], unit=r['unit'], denominator=None,
                kind=r['kind'], url=r['url'], source_row=f"{r['published']} L{r['line']} · {ref['name_en']}",
                identity=identity, confidence='low', novelty='new', note=r['note'],
                event_id=f"{FEED}:{league}:{game or year}:{pid}:{r['metric']}",
                published=r['published'], club_gp=gp, opponent=None, toi_game=None)


if __name__ == '__main__':
    main()
