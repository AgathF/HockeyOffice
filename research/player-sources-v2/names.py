"""Verify twenty name + club candidates against manually reviewed pointers. Offline."""
from datetime import datetime, timezone, timedelta
import csv
import hashlib
import re
from collections import defaultdict
from openpyxl import load_workbook
from core import here, community, v3, local, rows, read, profiles, save, evidence

MSK = timezone(timedelta(hours=3))
CUT = datetime(2026, 8, 1, tzinfo=MSK)
G01 = "https://github.com/MasterDEH/khl-predictor/blob/af5dd47c1d8d698e2f1ac057f796922443495829/data/processed/player_game_stats.csv#L"


def norm(name):
    return ' '.join(sorted(name.lower().replace("ё", "е").replace(".", "").split()))


def candidates():
    book = load_workbook(community / 'HockeyOffice-CommunitySources-v1.xlsx',
                         read_only=True, data_only=True)
    sheet = book["Игроки"]
    q = {r[11]: (i, r) for i, r in enumerate(sheet.iter_rows(min_row=5, values_only=True), 5)
         if r[2] == "Нужна скорость" and r[7] == "Имя + клуб"}
    book.close()
    assert len(q) == len({x[10] for i, x in q.values()}) == 20
    return q


def verify():
    with (here / 'names.tsv').open(encoding='utf-8-sig', newline='') as f:
        manual = list(csv.DictReader(f, delimiter='\t'))
    q = candidates()
    assert len(manual) == len(q) and set(q) == {x['rating_id'] for x in manual}
    p = profiles()
    idents = {r['id']: r for r in read('PlayerIdentity', v3)}
    by_person = defaultdict(set)
    for r in idents.values():
        by_person[norm(r['name']), r['birth'], r['position']].add(r['rating_id'])
    hist = defaultdict(dict)
    for h in evidence('History'):
        if h["league"] == "KHL" and h["stage"] == "REG" and 2024 <= h["season"] <= 2025:
            hist[h['rating_id']][h['team'], h['season']] = h['gp']
    games = {r['game_id']: r for r in rows(local / 'g01/games.csv')}
    khl_ids = {x['khl_id'] for x in manual}
    raw = defaultdict(dict)
    for n, s in enumerate(rows(local / 'g01/player_game_stats.csv'), 2):
        k = s['khl_id']
        if k not in khl_ids or s['stage_type'] != 'regular':
            continue
        m = games[s['game_id']]
        event = datetime.fromisoformat(m['start_at_utc']).astimezone(MSK)
        if event >= CUT or int(s['season'][:4]) < 2024:
            continue
        assert all(s[a] == m[a] for a in ('season', 'stage_type', 'stage_id'))
        assert m['state'] == 'finished' and s['team_name'] == m[s['side'] + '_team']
        raw[k][n] = (s, m, event.date().isoformat())
    for x in manual:
        rid, k = x['rating_id'], x['khl_id']
        i, old = q[rid]
        who = idents[p[rid]['id']]
        assert old[10] == k and p[rid]['league'] == who['league'] == 'KHL'
        assert p[rid]['name'] == old[0] == who['name'] and who['position'] == old[1]
        assert by_person[norm(old[0]), who['birth'], who['position']] == {rid}
        assert any(re.search('/player[s]?/' + k + '/', x[j]) for j in ('dob_url', 'club_url'))
        line = int(x['source_line'])
        s, m, day = raw[k][line]
        club = s['team_name']
        sec = round(float(s['toi']) * 60)
        number = int(float(s['shirt_number']))
        checked_number = int(x['number_override'] or number)
        # Manual witness, not a second feed of sensor data. Refuse changes to the anchors.
        check = '|'.join([who['birth'], day, club, str(sec), str(checked_number)])
        assert hashlib.sha256(check.encode()).hexdigest() == x['witness_sha256'], rid
        assert sec > 0 and len({g['game_id'] for g, _, _ in raw[k].values()}) == len(raw[k])
        assert all(norm(g['name']) == norm(old[0]) and
                   g['role'] == {'F': 'forward', 'D': 'defensemen'}[old[1]] and
                   (g['team_name'], int(g['season'][:4])) in hist[rid]
                   for g, _, _ in raw[k].values())
        used = [g for g, _, _ in raw[k].values() if float(g['toi']) > 0]
        positive = [g for g in used if float(g['topSpeed'] or 0) > 0]
        assert len(positive) == old[6] and len(used) == old[12]
        assert len({g['player_id'] for g in used}) == 1
        # Additional independent roster checks from signed team sheets (KHL, archive mirror).
        if k in ('25022', '42479', '42361', '44370'):
            ga, sh, active = {'25022': ('889936', 7, True), '42479': ('889936', 12, True),
                              '42361': ('889936', 13, False), '44370': ('890490', 7, True)}[k]
            roster, = [g for g, v, _ in raw[k].values() if v['khl_id'] == ga]
            assert int(float(roster['shirt_number'])) == sh and (float(roster['toi']) > 0) == active
        yield dict(rating_id=rid, khl_id=k, name=old[0], decision='confirmed',
                   position=old[1], birth=who['birth'], player_id=s['player_id'],
                   profile_source=who['source'], prior_method=old[7], community_row=i,
                   source='G01', source_line=line, source_url=G01 + str(line),
                   game_id=s['game_id'], khl_game_id=m['khl_id'], event_date=day,
                   league='KHL', season=s['season'], stage='REG', club=club,
                   number=number, checked_number=checked_number, seconds=sec,
                   match_conflict=int(number != checked_number),
                   club_history=' | '.join(f'{year} {team}' for team, year in sorted(hist[rid])),
                   listed=len(raw[k]), with_time=len(used), positive=len(positive),
                   dob_url=x['dob_url'], club_url=x['club_url'], match_url=x['match_url'],
                   extra_url=x['extra_url'] or None, note=x['note'])


if __name__ == '__main__':
    result = list(verify())
    assert len(result) == 20 and sum(r['match_conflict'] for r in result) == 1
    save('Names', result)
