"""PlayerSources v2. Additional pre-cutoff AHL and NCAA evidence for NHL reserves."""
from __future__ import annotations

import argparse
from collections import Counter, defaultdict
import csv
from datetime import datetime
import hashlib
import json
from pathlib import Path
import time
import unicodedata
import urllib.request

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CACHE = HERE / 'local/reserve'
TABLES = HERE / 'local/tables'
V4 = ROOT / 'Research-PlayerSkills-v4/research/skills4/local/stage4'
AVAIL = ROOT / 'Research-NHL-v3/research/nhl/local/stage3/PlayerAvailability.json'
FIXTURE = 'https://syracusecrunch.com/sports/mens-ice-hockey/schedule/2025-26'
TEAM = 'Syracuse Crunch'
EXT = {
    'R01': ('timcampbelljr/Hockey_Scout_Streamlit', 'a72d4ac2f239a9983a3b8ec94c561f60390a5cf5',
            'Crunch_Box_and_Shot/'),
    'R02': ('JSmith1826/college_hockey_2526', '73c7e44a7de4ad380299ca85e5f48550023bc733',
            'data/player_info/24_25_season/2024_25_Player_Stats_with_Origins_NEW.csv')
}
GAME_IDS = [1020000 + int(i) for i in (
    '7785 7796 7824 7827 7835 7850 7883 7892 7906 7922 7927 7943 7960 7977 7993 8005 '
    '8032 8052 8059 8071 8075 8083 8137 8145 8158 8172 8182 8198 8215 8228 8252 8270 '
    '8288 8302 8315 8333 8344 8354 8371 8407 8414 8433 8450 8465 8478 8482 8514 8519 '
    '8531 8551 8563 8605 8615 8622 8639 8660 8672 8682 8695 8726 8742 8753 8772 8785 '
    '8796 8819 8834 8846 8874 8883 8894 8915 8995 8996 8997').split()]
LOCK = {
    AVAIL: 'ff02aa7bd3519a5605f3604e769823cc58536eed6a7ea03fbcc17c693601a52c',
    V4 / 'NhlAhlPartial.jsonl': '20d0b8a4e68ee3813eaf24291adb68774e2ee616221071ca83e8c97eb2c047eb',
    V4 / 'NhlAhlLinks.jsonl': '2306ce1a3712cd5287b50eda400a49389036e6df4aa6e02cfba40c5dfc0a0561',
    V4 / 'NhlDevelopment.jsonl': '17b904c0370cdf183005d2b786b32679c3e02628db700d04989e1565ff5637fd',
    V4 / 'History.jsonl': 'f550677c1786cec123e15184271ccadea74c2cb5a7740782897334da77bda6a1',
    CACHE / 'schedule.csv': '38825babf7041d996e8ee98cac6f54d92311f1a1dbecc89c6cd98316c68d4fe7',
    CACHE / 'ncaa24.csv': '192a095464fdc1eca879b8dc16e3a3dd2494d1bb4147257051ee2fbd3f768798',
}
AHL_SET = '3166c11363af597b28549accf832611bfc7489ced45963e4f1a695b2fc3187c4'
AHL_CHECK = 'https://syracusecrunch.com/story.aspx?file_date=3%2F3%2F2026&filename=syracuse-crunch-brandon-halverson-named-ahl-goaltender-of-the-month'
SAVES = {'2026-02-04': 27, '2026-02-07': 21, '2026-02-14': 16,
         '2026-02-18': 21, '2026-02-20': 25, '2026-02-28': 31}
NCAA_CHECK = {
    # GP, goals, assists, shots, PIM, faceoffs won/lost when independently reported.
    'nhl8485467': (22, 12, 6, 60, 14, 243, 142, 'https://dartmouthsports.com/sports/mens-ice-hockey/roster/luke-haymes/39183'),
    'nhl8485395': (37, 11, 26, 99, 24, 185, None, 'https://bceagles.com/documents/download/2024/12/12/BC_MIH_Stats_2425.pdf#page=1'),
    'nhl8485469': (37, 16, 25, 105, 25, None, None, 'https://nuhuskies.com/sports/mens-ice-hockey/stats/2024-25'),
    'nhl8483481': (37, 18, 22, 174, 14, None, None, 'https://nuhuskies.com/sports/mens-ice-hockey/stats/2024-25'),
}
# Dated/season-specific corroborations where v4 had only a lead or a different organization.
CLUB_CHECK = {
    'nhl8482221': ('Rochester Americans', 'https://theahl.com/stats/player/10002/86/devon-levi'),
    'nhl8477990': (TEAM, AHL_CHECK),
    'nhl8481743': ('Laval Rocket', 'https://theahl.com/stats/roster/415/90?league=4'),
    'nhl8478039': ('Laval Rocket', 'https://theahl.com/stats/roster/415/90?league=4'),
    'nhl8479968': ('Toronto Marlies', 'https://theahl.com/stats/player-stats/335/90'),
    'nhl8480157': ('Hershey Bears|Springfield Thunderbirds', 'https://theahl.com/stats/player/6917'),
    'nhl8481461': ('Hershey Bears', 'https://theahl.com/stats/player/7545'),
    'nhl8480890': ('Belleville Senators', 'https://bellevillesens.com/team/players/7713/'),
    'nhl8481550': ('Bridgeport Islanders', 'https://www.eliteprospects.com/team/81/bridgeport-islanders/stats/2025-2026'),
    'nhl8476884': ('Hartford Wolf Pack', 'https://theahl.com/news/blackhawks-get-pouliot-send-thompson-to-rangers'),
    'nhl8480441': ('Hartford Wolf Pack', 'https://theahl.com/stats/player/7669/90/trey-fix-wolansky'),
    'nhl8482784': ('Springfield Thunderbirds', 'https://theahl.com/news/dean-lifts-thunderbirds-to-ot-win-in-game-3'),
    'nhl8480851': ('Springfield Thunderbirds', 'https://theahl.com/stats/player/7682/90/akil-thomas'),
    'nhl8479346': ('Springfield Thunderbirds', 'https://theahl.com/stats/player/6786'),
}
ALIAS_DOB = {'nhl8481743', 'nhl8478039'}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def source(code, file='', raw=False):
    repo, commit, prefix = EXT[code]
    if raw:
        return f'https://raw.githubusercontent.com/{repo}/{commit}/{prefix}{file}'
    tree = 'tree' if code == 'R01' and not file else 'blob'
    return f'https://github.com/{repo}/{tree}/{commit}/{prefix}{file}'


def cache(offline):
    CACHE.mkdir(parents=True, exist_ok=True)
    names = [f'ahl_{kind}_{g}.csv' for g in GAME_IDS for kind in ('boxscore', 'shots')]
    for file in ['ncaa24.csv'] + names:
        dest = CACHE / file
        if not dest.is_file():
            if offline:
                raise FileNotFoundError(dest)
            url = source('R02', raw=True) if file == 'ncaa24.csv' else source('R01', file, raw=True)
            with urllib.request.urlopen(url, timeout=60) as response:
                data = response.read()
            if b',' not in data[:100] or data.startswith(b'<'):
                raise ValueError(url)
            tmp = dest.with_suffix('.partial')
            tmp.write_bytes(data)
            tmp.replace(dest)
            time.sleep(1)
    for path, digest in LOCK.items():
        data = path.read_bytes()
        if path.name == 'schedule.csv':
            data = data.replace(b'\r\n', b'\n')
        if sha(data) != digest:
            raise ValueError(f'Snapshot mismatch: {path.name}')
    block = ''.join(f'{name}:{sha((CACHE/name).read_bytes())}\n' for name in sorted(names))
    assert sha(block.encode()) == AHL_SET
    return names


def get(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f)) if path.suffix == '.csv' else list(map(json.loads, f))


def put(table, rows):
    path = TABLES / ('Reserve' + table + '.jsonl')
    tmp = path.with_suffix('.partial')
    with tmp.open('w', encoding='utf8', newline='\n') as out:
        for row in rows:
            assert list(row) == list(rows[0])
            print(json.dumps(row, ensure_ascii=False, allow_nan=False, separators=(',', ':')), file=out)
    tmp.replace(path)
    print(path.stem, len(rows))


def norm(text):
    return ''.join(x.lower() for x in unicodedata.normalize('NFKD', text) if x.isascii() and x.isalpha())


def seconds(clock):
    total = 0
    for part in clock.split(':'):
        total = 60 * total + int(part)
    return total


def main(offline):
    if not __debug__:
        raise RuntimeError('Assertions required')
    files = cache(offline)
    start = {r['rating_id']: r for r in get(TABLES / 'Start.jsonl') if r['league'] == 'NHL' and r['status'] == 'reserve'}
    nhl = {'nhl' + str(r[0]): r for r in json.loads(AVAIL.read_text(encoding='utf-8-sig'))}
    assert len(start) == 269 and start.keys() <= nhl.keys()
    names = defaultdict(set)
    for k, person in nhl.items():
        names[norm(person[6])].add(k)
    # Pin the complete identity snapshot used for the two manual checks.
    assert hashlib.sha256(AVAIL.read_bytes()).hexdigest()=='ff02aa7bd3519a5605f3604e769823cc58536eed6a7ea03fbcc17c693601a52c'
    assert all(nhl[key][9] for key in ALIAS_DOB)
    old = defaultdict(set)
    parent = defaultdict(set)
    prior = {}
    teams = defaultdict(set)
    for r in get(V4 / 'NhlAhlLinks.jsonl'):
        if r['parent']:
            parent[r['team']].add(r['parent'])
        if r['result'] in ('confirmed_name_parent_prior', 'existing_season'):
            prior[r['id'], r['team']] = r['ep_link']
    for r in get(V4 / 'History.jsonl'):
        if r['season'] == 2025 and r['league'] == 'НХЛ':
            teams[r['rating_id']].add(r['team'])
    for r in get(V4 / 'NhlDevelopment.jsonl'):
        old[r['id'], r['league'], r['season']].add(r['feature'])
    for r in get(V4 / 'NhlAhlPartial.jsonl'):
        old[r['id'], 'AHL', int(str(r['season'])[:4])].update(('goals', 'assists', 'points', 'gp'))
    facts, checks, games, events, review = [], [], [], [], []
    def add(k, skill, league, club, period, stage, metric, value, unit, url, code, row,
            kind, evidence, *, game=None, date=None, denominator=None, games=None, proof=None, ids=None):
        seen = old[k, league, int(period[:4])]
        assert metric not in seen and metric not in {'goals', 'assists', 'save_pct', 'points', 'gp'}
        assert (start[k]['position'] == 'G') == skill.startswith('g_')
        assert date is None or '2025-10-01' < date < '2026-08-01'
        facts.append(dict(rating_id=k, skill=skill, league=league, club=club, period=period, stage=stage,
                          metric=metric, value=value, unit=unit, url=url, source=code, row=row, kind=kind,
                          game_id=game, date=date, denominator=denominator, games=games, identity=evidence,
                          corroboration=proof, old_features='|'.join(sorted(seen)), current_league='NHL',
                          current_club=start[k]['club'], shot_lines=ids))

    def reject(k, code, reason, row, url, game=None):
        review.append(dict(rating_id=k, source=code, game_id=game, row=row, url=url, reason=reason))

    college = get(CACHE / 'ncaa24.csv')
    ncaa = set()
    for line, r in enumerate(college, 2):
        matches = names[norm(r['Clean_Player'])]
        if not matches & set(start):
            continue
        code = 'R02'
        url = source(code) + f'#L{line}'
        if len(matches) != 1:
            reject(None, code, 'ambiguous_name', line, url)
            continue
        k = next(iter(matches))
        if not r['DOB'] or datetime.strptime(r['DOB'], '%m/%d/%Y').date().isoformat() != nhl[k][9]:
            reject(k, code, 'birth_date_conflict', line, url)
            continue
        assert {'Forwards': 'F', 'Defensemen': 'D'}[r['Position']] == start[k]['position']
        assert k not in ncaa
        ncaa.add(k)
        gp, goals, assists, shots, pim, won, lost, toi = (int(r[field]) for field in
            ('Games_Played', 'G', 'A', 'Sh', 'PIM', 'FOW', 'FOL', 'TOI_sec'))
        assert 0 < gp <= 60 and 0 <= goals <= shots and int(r['Pts']) == goals + assists
        assert 0 < toi == seconds(r['TOI']) and toi < gp * 4200
        if won + lost:
            assert abs(float(r['FO%']) - 100 * won / (won + lost)) < 0.001
        proof = None
        if k in NCAA_CHECK:
            check = NCAA_CHECK[k]
            proof = check[-1]
            for i, qty in enumerate((gp, goals, assists, shots, pim, won, lost)):
                if check[i] is not None:
                    assert check[i] == qty
            checks.append(dict(rating_id=k, source=code, game_id=None, row=line, url=url,
                               compared='GP,G,A,Sh,PIM' + (',FOW' if check[5] else '') + (',FOL' if check[6] else ''),
                               verification_url=proof))
        # Season totals include NCAA tournament games. No REG/PO inference.
        def total(skill, metric, val, unit, den=None):
            add(k, skill, 'NCAA', r['Team'], '2024/25', 'UNSPLIT', metric, val, unit, url, code, line,
                'context', 'name+dob+position', games=gp, denominator=den, proof=proof)
        total('endurance', 'ice_time', toi, 's')
        total('finishing', 'shots_on_goal', shots, 'count')
        total('discipline', 'penalty_minutes', pim, 'min')
        if won + lost:
            total('faceoff', 'faceoffs_won', won, 'wins/attempts', won + lost)
    assert len(ncaa) == 19


    calendar = get(CACHE / 'schedule.csv')
    assert len(calendar) == 76 and [r['date'] for r in calendar] == sorted(set(r['date'] for r in calendar))
    schedule = iter([(i, c) for i, c in enumerate(calendar, 2)
                     if c['date'] not in {'2025-12-04', '2025-12-06', '2026-05-03'}])
    ahl_ids = defaultdict(set)
    box_rows = shot_rows = goal_markers = 0
    for game in GAME_IDS:
        boxfile = f'ahl_boxscore_{game}.csv'
        shotfile = f'ahl_shots_{game}.csv'
        box = get(CACHE / boxfile)
        shots = get(CACHE / shotfile)
        assert all(r['game_id'] == str(game) for r in box + shots)
        assert {r['event'] for r in shots} <= {'shot', 'goal'}
        def shot_key(r):
            return r['period'], r['time'], r['shooter_id'], r['x'], r['y']
        assert Counter(shot_key(r) for r in shots if r['event'] == 'shot' and r['is_goal'] == 'True') == Counter(
            shot_key(r) for r in shots if r['event'] == 'goal')
        box_rows += len(box)
        shot_rows += sum(r['event'] == 'shot' for r in shots)
        goal_markers += sum(r['event'] == 'goal' for r in shots)
        if TEAM not in {r['team_name'] for r in box}:
            reject(None, 'R01', 'outside_syracuse_schedule', 2, source('R01', boxfile), game)
            continue
        fixture_line, fixture = next(schedule)
        day, stage = fixture['date'], fixture['stage']
        assert {r['team_name'] for r in box} == {TEAM, fixture['opponent']}
        assert all((r['team_side'] == fixture['side']) == (r['team_name'] == TEAM) for r in box)
        score = [sum(int(r['g']) for r in box if r['team_name'] == club) for club in (TEAM, fixture['opponent'])]
        result = [int(fixture[k]) for k in ('goals', 'against')]
        assert score == result or (score[0] == score[1] and sorted(result) == [score[0], score[0] + 1])
        shooter, goalie = defaultdict(list), defaultdict(list)
        for j, r in enumerate(shots, 2):
            if r['event'] != 'shot':
                continue
            assert r['period'] in ('1', '2', '3', 'OT')
            assert r['shot_quality'] in {'Quality goal', 'Quality on net', 'Non quality goal', 'Non quality on net'}
            shooter[norm(r['shooter_first'] + r['shooter_last'])].append((j, r))
            goalie[norm(r['goalie_first'] + r['goalie_last'])].append((j, r))
        assert len({norm(r['skater']) for r in box}) == len(box)
        mismatch = 0
        for line, r in enumerate(box, 2):
            key = norm(r['skater'])
            if r['is_goalie'] == '1':
                if not r['mins'] or seconds(r['mins']) == 0:
                    continue
                pos = 'G'
                listed = goalie[key]
                count = int(r['svs']) + int(r['ga'])
                goals = int(r['ga'])
            else:
                pos = 'D' if r['pos'] == 'D' else 'F'
                listed = shooter[key]
                count = int(r['shots'])
                goals = int(r['g'])
            aligned = len(listed) == count and sum(z['is_goal'] == 'True' for _, z in listed) == goals
            mismatch += int(not aligned)
            hits = names[key]
            if not hits & set(start):
                continue
            url = source('R01', boxfile) + f'#L{line}'
            if len(hits) != 1:
                reject(None, 'R01', 'ambiguous_name', line, url, game)
                continue
            k = next(iter(hits))
            club = r['team_name']
            if pos != start[k]['position']:
                reject(k, 'R01', 'position_conflict', line, url, game)
                continue
            proof = None
            if k in CLUB_CHECK and club in CLUB_CHECK[k][0].split('|'):
                proof = CLUB_CHECK[k][1]
                identity = 'name+position+club' + ('+dob' if k in ALIAS_DOB else '')
            elif (k, club) in prior:
                identity = 'name+position+prior_club'
                proof = prior[k, club]
            elif len(parent[club]) == 1 and parent[club] & teams[k]:
                identity = 'name+position+season_affiliation'
            else:
                reject(k, 'R01', 'no_season_club', line, url, game)
                continue
            if k == 'nhl8477990' and day in SAVES:
                assert int(r['svs']) == SAVES[day]
                checks.append(dict(rating_id=k, source='R01', game_id=game, row=line, url=url,
                                   compared='date,club,score,saves', verification_url=AHL_CHECK))
            def observe(skill, metric, val, unit, kind, den=None, row_ids=None):
                add(k, skill, 'AHL', club, '2025/26', stage, metric, val, unit, url, 'R01', line,
                    kind, identity, game=game, date=day, games=1, denominator=den, proof=proof, ids=row_ids)
            if pos == 'G':
                observe('g_endurance', 'goalie_seconds', seconds(r['mins']), 's', 'context')
                observe('g_endurance', 'shots_against', count, 'count', 'context')
            else:
                observe('finishing', 'shots_on_goal', count, 'count', 'context')
                observe('discipline', 'penalty_minutes', int(r['pim']), 'min', 'proxy')
            if not aligned:
                reject(k, 'R01', 'shot_log_disagrees_with_box', line, url, game)
                continue
            if not count:
                continue
            shot_role = 'goalie' if pos == 'G' else 'shooter'
            high = 0
            for j, z in listed:
                ext_id = z[shot_role + '_id']
                if ext_id:
                    ahl_ids[k].add(ext_id)
                assert (z['shooter_team_id'] == r['team_id']) == (pos != 'G')
                high += int(z['shot_quality'].startswith('Quality'))
                events.append(dict(game_id=game, date=day, stage=stage, rating_id=k, ahl_id=ext_id,
                                   club=club, role=shot_role, row=j, box_row=line, period=z['period'],
                                   clock=z['time'], quality=z['shot_quality'], is_goal=int(z['is_goal'] == 'True'),
                                   url=source('R01', shotfile) + f'#L{j}'))
            observe('g_shot_read' if pos == 'G' else 'off_puck',
                    'quality_faced' if pos == 'G' else 'quality_created', high, 'flagged/shots',
                    'context', count, '|'.join(str(j) for j, _ in listed))
        games.append(dict(game_id=game, date=day, stage=stage, league='AHL', club=TEAM, side=fixture['side'],
                          opponent=fixture['opponent'], score='-'.join(map(str, result)),
                          outcome='extra_point' if score != result else 'exact', schedule_row=fixture_line,
                          schedule=FIXTURE, report=source('R01', boxfile), shots=source('R01', shotfile),
                          player_log_mismatches=mismatch))
    assert next(schedule, None) is None and Counter(r['stage'] for r in games) == {'REG': 70, 'PO': 3}
    assert (box_rows, shot_rows, goal_markers) == (3000, 4011, 438)
    assert all(len(s) == 1 for s in ahl_ids.values())
    assert len({next(iter(v)) for v in ahl_ids.values()}) == len(ahl_ids)
    assert len(checks) == 10
    assert len(facts) == len({(r['source'], r['game_id'], r['rating_id'], r['metric']) for r in facts})
    assert all(r['rating_id'] in start and r['value'] >= 0 for r in facts)
    for code in EXT:
        rows = [r for r in facts if r['source'] == code]
        print(code, len({r['rating_id'] for r in rows}), Counter(r['stage'] for r in rows),
              Counter(r['metric'] for r in rows), Counter(r['identity'] for r in rows))
    print('Review', Counter(r['reason'] for r in review))
    print('Total NHL reserves', len({r['rating_id'] for r in facts}), 'AHL IDs', len(ahl_ids))
    put('Facts', facts)
    put('Games', games)
    put('Shots', events)
    put('Review', review)
    put('Checks', checks)
    put('Sources', [dict(source=code, source_id='PS-' + code, dataset_id='DS-' + code,
                         name=repo, author=repo.split('/')[0], version=commit, url=source(code),
                         league='AHL' if code == 'R01' else 'NCAA', period='2025/26' if code == 'R01' else '2024/25',
                         provider='Syracuse Crunch / AHL' if code == 'R01' else 'College hockey / JSmith1826',
                         stage='REG, PO' if code == 'R01' else 'UNSPLIT', units='count, min, s',
                         quality='Календарь и выборочная сверка' if code == 'R01' else 'Совпадение имени, даты и позиции',
                         access='GitHub, фиксированный SHA', license='Права на исходную базу не установлены',
                         publication='Только ссылки и метод', independent_check=FIXTURE if code == 'R01' else NCAA_CHECK['nhl8485467'][-1],
                         hash=AHL_SET if code == 'R01' else LOCK[CACHE/'ncaa24.csv'])
                    for code, (repo, commit, _) in EXT.items()])
    put('Inputs', [dict(file=f, sha256=sha((CACHE/f).read_bytes()), url=source('R01', f)) for f in files]
        + [dict(file='schedule.csv', sha256=LOCK[CACHE/'schedule.csv'], url=FIXTURE),
           dict(file='ncaa24.csv', sha256=LOCK[CACHE/'ncaa24.csv'], url=source('R02'))])


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--offline', action='store_true')
    main(parser.parse_args().offline)
