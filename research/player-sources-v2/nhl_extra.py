"""G09. Geometry of *selected* pre-release frames in public NHL replay clips."""
from collections import Counter, defaultdict
from datetime import date
import csv
import json
from itertools import groupby
import math
from core import root, get, local, rows, read, save, filehash

REPO = 'RentoSaijo/NHL_ScreenAssists'
REV = '0dc56c93c8dd978200ca2ae830fde5e48832aac5'
BLOBS = {
    'goals.json': '24a7a201e4284a87a68d416e47b94f40c1156ff7',
    '20232024-001.json': 'ee6eb7cf67bc0f603779c1ee08be8deb302360c6',
    '20232024-002.json': '20aae6d034c5c5ff11d66c6f1a77afaeeec23347',
    '20232024-003.json': 'd593cd88e5c583b83e857c6551ab6b2f8b7aa115',
    '20232024-004.json': '82e4d15c1722a331a2a2a6848d79c5820c4ec70f',
    '20232024-005.json': '87aa8175df202e750224f75832b673deee7d122f',
    '20232024-006.json': 'f19cefbc51f7cfe6b1f8779f1c8294a583c54f7a',
    '20232024-007.json': '00b2e5d6f130b34e1925dbc8101777ad83f5110f',
    '20232024-008.json': '8ee409a4aff45616d0b5c8a3089cf3ec6775ab29',
    '20232024-009.json': '76618052b189586abfe477b88022c07922da9047',
    '20232024-010.json': '14a157d1a2c185595c07b06e4d1003ca00878137',
    '20232024-011.json': 'ad2a673c9c9b56ff92698527e8ef339119d71b44',
    '20232024-012.json': '0e6a6ff5199538bd63c862f0cf1c636e592e010d',
    '20232024-013.json': 'dfec25555e3ad4f5c8a7023fddee92b1c3ed6f9c',
    '20242025-001.json': 'ed490d86e0fe45b18c1de8cafbf64e459e2365e6',
    '20242025-002.json': 'e6abd3b1dc509b5c8e11496c366da332391dac33',
    '20242025-003.json': '761b473f3a3033dc45e5ffbf1cfd852db2c82a95',
    '20242025-004.json': 'a573c30d35e7782e02ccc8af570b80bd0d50e6c6',
    '20242025-005.json': '952ec7dd3b3cb08ea291e05a2638eb00bbf3a940',
    '20242025-006.json': '53092bb569901be92d88b4f82b332500e7162b50',
    '20242025-007.json': 'f8ae18992eb1e24350ba508aefa13a441fbdbba3',
    '20242025-008.json': '99cf42632eb1083d561510d3c469fde61cae853c',
    '20242025-009.json': '65c3a452a07c9740d7332b0faf283d406093538e',
    '20242025-010.json': '0470b9dc9f7eff8f1315a6e06e5812f1f3c54bf4',
    '20242025-011.json': '566f8701e0892e04d308bdda170b9f698da6045d',
    '20242025-012.json': '3ce6f6299a06e58c5393fe9f28f8c1a1e2395b26',
    '20242025-013.json': '06ed17873a735acdeac36fe70e75558e97e8a5e9',
    '20252026-001.json': '9ad94cc66142de1d6d994770969262ebf3003a35',
    '20252026-002.json': '5a88a35c244476bf3b8504981f4df5427cf4aa12',
    '20252026-003.json': '291f2b1c112df0705eff33055eb556be4308f433',
    '20252026-004.json': 'e5a091aed3edd481c3099c24517b13f9a6790c5c',
    '20252026-005.json': '351c12d491e954efa2cb99cb9d239f012ebb43f1',
    '20252026-006.json': '5796fcc93773f8aa9e96da2cd66f1be6eafb66c0',
    '20252026-007.json': 'b1152f85d1f120b06a17273206805f780a18e948',
    '20252026-008.json': '9940190dfde8916f26d031829450ca0fcdfa071c',
    '20252026-009.json': 'e7abd6b114b61ce18f2702327e6440de52a69007',
    '20252026-010.json': '3c5356021903acd67634b0bf58d8403a4bad71d0',
    '20252026-011.json': 'e2f8ebf86f38011b2315b4679b856ddc04d1bc8d',
    '20252026-012.json': '39e17c20399ce29b70727d08601808fc62637f33',
    '20252026-013.json': 'c38eceb30476394761ae8a328b4fe3ac34ce2eda',
}
NHL = root / 'Research-NHL-v3/research/nhl/local/NHL-Opening-v3'
LOCAL_HASHES = {
    'exports/csv/Clubs.csv': 'b45567c8f2ebed244864418ed24350a6c9d2f15ca2c1029705f0d85235148bd0',
    'exports/csv/NHLClubStints.csv': 'f9ce9fe6dcc1cb42e22a3fc1ac763b1c15608c00372c9b243d40caca07ea12d4',
    'raw/v2/skills/pbp25.csv': 'ebdfa0ea9f2f01bfca93ed113fb6ab480610ca2fbbcb672deb4c07242655c206',
    'raw/v2/skills/box25.csv': 'af23fcd0a5557443fc12b2a4b564e01d0785f83be2c4dac4cda5704db4d52564',
}
# The event and player keys are independent of each file's physical line breaks.
def fetch(name):
    rel = 'docs/data/' + ('' if name == 'goals.json' else 'replays/') + name
    return json.loads(get('nhl_extra', name, REPO, REV, rel, BLOBS[name]).read_bytes())


def table(name):
    with (NHL / 'exports/csv' / (name + '.csv')).open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f, delimiter=';')


def inputs():
    for path, digest in LOCAL_HASHES.items():
        assert filehash(NHL / path) == digest, path
    teams = {int(r['nhl_team_id']): r['club'] for r in table('Clubs')}
    # Historical team IDs. The 2024/25 Utah club keeps its own numeric ID.
    teams.update({53: 'ARI', 59: 'UTA'})
    stints = {(int(r['nhl_id']), int(r['season']), int(r['game_type']), r['club'])
              for r in table('NHLClubStints') if int(r['gp'] or 0) > 0}
    p = {x['rating_id']: x for x in read('Start')}
    by_nhl = {int(i[3:]): x for x in p.values() for i in x['aliases'].split('|')
              if i.startswith('nhl') and i[3:].isdigit()}
    assert len(by_nhl) == 1133
    seasons = {20232024, 20242025, 20252026}
    events = {k: e for k, e in fetch('goals.json')['events'].items() if e['season'] in seasons
              and e['type'] in (2, 3) and date.fromisoformat(e['date']) < date(2026, 8, 1)}
    assert len(events) == 3038
    for k, e in events.items():
        assert e['game'] // 10000 == e['season'] // 10000 * 100 + e['type']
        assert e['key'] == k == f"{e['game']}_{e['event']}"
        assert e['team'] in (e['home'], e['away']) and e['home'] != e['away']
    pbp = {}
    for j, r in enumerate(rows(NHL / 'raw/v2/skills/pbp25.csv'), 2):
        if r['typeDescKey'] != 'goal':
            continue
        key = r['gameid'] + '_' + r['eventId']
        if key in events:
            assert key not in pbp
            pbp[key] = (j, r)
    assert set(pbp) == {k for k, e in events.items() if e['season'] == 20252026}
    box = {(int(r['gameid']), int(r['playerId'])): (j, int(float(r['teamid'])))
           for j, r in enumerate(rows(NHL / 'raw/v2/skills/box25.csv'), 2)
           if r['playerId'] and r['gameid'].startswith('2025')}
    return teams, stints, by_nhl, events, pbp, box


def valid(p):
    return p and None not in p and abs(p[0]) <= 100 and abs(p[1]) <= 42.5


def smooth_enough(seq):
    return all(valid(p) for p in seq) and all(math.dist(a, b) <= 5 for a, b in zip(seq, seq[1:]))


def angle(seq):
    a, b, c = seq[1], seq[5], seq[9]
    if min(math.dist(a, b), math.dist(b, c)) < 2.4:
        return None
    h1 = math.atan2(b[1] - a[1], b[0] - a[0])
    h2 = math.atan2(c[1] - b[1], c[0] - b[0])
    return abs(math.degrees(math.remainder(h2 - h1, math.tau)))


def nearby(c):
    # Reject ambiguous nearest-neighbour assignments. Gaps do not count as possession.
    seq = []
    for i, puck in enumerate(c['puck'][:10]):
        if not valid(puck):
            seq.append(None)
            continue
        ds = sorted((math.dist(p['xy'][i], puck), p['id']) for p in c['players'] if valid(p['xy'][i]))
        if len(ds) < 2 or ds[0][0] > 5 or ds[1][0] - ds[0][0] < 1:
            seq.append(None)
            continue
        seq.append(ds[0][1])
    tracks = {p['id']: p['xy'] for p in c['players']}
    runs = []
    start = 0
    for pid, frames in groupby(seq):
        end = start + len(list(frames)) - 1
        if pid is not None and end - start >= 2:
            xy = tracks[pid]
            offsets = [(c['puck'][i][0] - xy[i][0], c['puck'][i][1] - xy[i][1])
                       for i in range(start, end + 1)]
            if all(math.dist(a, b) <= 3.5 for a, b in zip(offsets, offsets[1:])):
                runs.append((pid, start, end))
        start = end + 1
    return runs


def observations():
    teams, stints, by_nhl, events, pbp, box = inputs()
    counts = Counter()
    seen = set()
    for name in sorted(set(BLOBS) - {'goals.json'}):
        for row, (key, c) in enumerate(fetch(name).items(), 1):
            e = events[key]
            assert key not in seen and c['key'] == key and e['file'] == 'replays/' + name
            seen.add(key)
            assert c['time'][:11] == [i / 10 for i in range(-10, 1)]
            assert c['team'] == e['team'] and c['scorer'] == e['scorer']
            players = {p['id']: p for p in c['players']}
            assert len(players) == len(c['players']) and c['goalie'] in players
            assert players[e['scorer']]['team'] == e['team'] != players[c['goalie']]['team']
            assert {p['team'] for p in players.values()} == {e['home'], e['away']}
            j, game = pbp.get(key, (None, None))
            if game:
                assert int(float(game['details.scoringPlayerId'])) == e['scorer']
                assert int(float(game['details.goalieInNetId'])) == c['goalie']
                assert game['gameDate'] == e['date'] and int(game['seasonIdx']) == e['type']
                assert int(game['periodDescriptor.number']) == e['period']
                assert game['details.eventOwnerTeam'] == teams[e['team']]
                counts['pbp_match'] += 1
            near = nearby(c)
            spans = defaultdict(list)
            for pid, a, b in near:
                spans[pid].append((a, b))
            # Only consider a possible pass when the last two stable segments are on the
            # same attacking team and ownership changes to the eventual scorer.
            pass_from = None
            if len(near) >= 2 and game:
                (sender, _, end), (recipient, begin, stop) = near[-2:]
                if (recipient == e['scorer'] and stop == 9 and sender != recipient
                    and players[sender]['team'] == e['team'] and begin - end <= 5
                    and all(valid(v) for v in c['puck'][end:begin + 1])
                    and math.dist(c['puck'][end], c['puck'][begin]) >= 6):
                    counts['pass_candidates'] += 1
                    if int(float(game['details.assist1PlayerId'] or 0)) == sender:
                        pass_from = sender
                        counts['same_assist1'] += 1
            for index, (pid, player) in enumerate(players.items()):
                team = player['team']
                club = teams[team]
                boxline = None
                if game:
                    if (e['game'], pid) not in box:
                        counts['box_missing'] += 1
                        continue
                    boxline, team_id = box[e['game'], pid]
                    assert team_id == team
                    counts['box_match'] += 1
                if pid not in by_nhl:
                    counts['outside'] += 1
                    continue
                x = by_nhl[pid]
                if not game and (pid, e['season'], e['type'], club) not in stints:
                    counts['unconfirmed_stint'] += 1
                    continue
                seq = player['xy'][:10]
                if not smooth_enough(seq):
                    counts['bad_frames'] += 1
                    continue
                anchor = dict(rating_id=x['rating_id'], nhl_id=str(pid), current_league=x['league'],
                              current_status=x['status'], current_club=x['club'], league='NHL',
                              club=club, team_id=team, period=e['date'], game_period=e['period'],
                              season=int(str(e['season'])[:4]), stage='REG' if e['type']==2 else 'PO',
                              game_id=str(e['game']), event_id=e['event'], event_key=key,
                              source='G09', row=row, pointer=f'/{key}/players/{index}/xy',
                              url=f"https://github.com/{REPO}/blob/{REV}/docs/data/replays/{name}",
                              replay_url=e['replay_url'], pbp_row=j, box_row=boxline,
                              check='pbp+box' if game else 'club_stint', kind='proxy')
                if x['position'] == 'G':
                    if pid == c['goalie']:
                        yield dict(anchor, skill='g_lateral', metric='goalie_abs_dy_0p8',
                                   value=round(abs(seq[9][1] - seq[1][1]) * 0.3048, 4), unit='m')
                    continue
                turn = angle(seq)
                if turn is not None:
                    yield dict(anchor, skill='agility', metric='heading_change_0p8',
                               value=round(turn, 3), unit='deg')
                if team != e['team']:
                    continue
                if pid in spans:
                    length = max(b-a for a, b in spans[pid])
                    yield dict(anchor, skill='dribbling', metric='longest_puck_proximity',
                               value=length / 10, unit='s')
                if pid == pass_from:
                    yield dict(anchor, skill='passing', metric='tracked_transfer_assist1',
                               value=1, unit='event')
                # Coordinates are already rotated by Saijo towards the positive-x goal.
                if pid != e['scorer'] and sum(77 <= px <= 89 and abs(py) <= 6 for px, py in seq) >= 5:
                    yield dict(anchor, skill='net_front', metric='net_front_presence_5_frames',
                               value=1, unit='event')
    assert set(events) == seen and counts['pbp_match'] == 1013 and counts['box_missing'] == 1
    print('G09', len(seen), counts)


def main():
    assert angle([(i, 0) for i in range(10)]) == 0
    assert angle([(0, 0)] * 10) is None
    assert angle([(min(i, 5), max(0, i-5)) for i in range(10)]) == 90
    assert not smooth_enough([(0, 0), (None, None)])
    assert not smooth_enough([(0, 0), (7, 0)])
    data = list(observations())
    assert len({(r['rating_id'], r['skill'], r['event_key']) for r in data}) == len(data)
    for k in ['all', 'agility', 'dribbling', 'g_lateral', 'passing', 'net_front']:
        sub = [r for r in data if k == 'all' or r['skill'] == k]
        assert sub
        covered = {r['rating_id']:r for r in sub}
        print(k, len(sub), 'persons', len(covered), Counter(r['current_league'] for r in covered.values()),
              Counter(r['current_status'] for r in covered.values() if r['current_league'] == 'NHL'))
    save('ExtraNHL', data)


if __name__ == '__main__':
    main()
