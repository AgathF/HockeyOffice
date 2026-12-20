"""PlayerSources v2 — narrow manual audit of the G01 gaps. No network calls."""
import csv
import hashlib
import json
import re
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from urllib.parse import urlparse

from openpyxl import load_workbook

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OUT = HERE / 'local/tables'
V3 = ROOT / 'Research-PlayerSkills-v3/research/skills3/local/stage'
V4 = ROOT / 'Research-PlayerSkills-v4/research/skills4/local'
EV = ROOT / 'Research-KHL-Evidence-v1/research/khl-evidence/local/tables'
V1 = ROOT / 'Research-PlayerSources-v1/research/player-sources/local'
BOOK = ROOT / 'Research/CommunitySources-v1/HockeyOffice-CommunitySources-v1.xlsx'
MEASURES = HERE / 'local/gaps-measurements.tsv'
LINKS = HERE / 'gaps.tsv'
PIN = {
    V3 / 'PlayerGameStats.jsonl': '29dc26f244189b5acb3ffa8bd26f7c27aac0d4187e9530a04ee4d191cf437d3d',
    V3 / 'PlayerIdentity.jsonl': '1b6eca85e614a84ef8a6c49fb5e0a86dfb13267f502fe46dea35a1c6e3e8507e',
    V4 / 'JuniorRecords.csv': '3c675ee718f0be1f885b51b4a7d3a25baa5cac45c9b282fbcf43c8f37a97714f',
    EV / 'Registry554.jsonl': 'b09d465a9b5094005e5be3e9c529fbbd6ab158e3f2324d43432d925a4bcad801',
    V1 / 'pilot.tsv': 'cabd1fa0a75d1e045dec4e98f1c72dc04ae972529c06bd652cf2e82945a0a0bf',
    BOOK: '3cc1c731896687a8105d8357d0c966de9bd5c5542da555a6a184b6df0dca9475',
    LINKS: '9aa108f86e02e7a8a1f961ff01884809860b24534ea7d27b48cf012588b3458c',
    MEASURES: 'c1bb07d633fef7f144d122d4332a7100f0c06bdef20af6b73d1b441007b91374',
}
SKILLS = dict(top_speed_kmh='speed', top_speed_mph='speed', goalie_pass_pct='g_stick',
              coach_report='g_stick', goalie_shot='g_stick', shots='finishing',
              goals='finishing', goal_event='finishing', assists='passing', blocks='shot_block',
              takeaways='stick_check', intercepts='hockey_sense', faceoff_pct='faceoff',
              shootout_save_pct='g_shootout', appearance=None, save_pct=None)


def csvrows(f, sep='\t'):
    with f.open(encoding='utf-8-sig', newline='') as h:
        yield from csv.DictReader(h, delimiter=sep)


def jsonrows(f):
    with f.open(encoding='utf-8') as h:
        for i, line in enumerate(h, 1):
            yield i, json.loads(line)


def write(name, rows):
    assert rows and len({tuple(x) for x in rows}) == 1
    OUT.mkdir(exist_ok=True, parents=True)
    file = OUT / (name + '.jsonl')
    tmp = file.with_suffix('.tmp')
    with tmp.open('w', encoding='utf-8', newline='\n') as h:
        for x in rows:
            h.write(json.dumps(x, ensure_ascii=False, allow_nan=False) + '\n')
    tmp.replace(file)
    print(name, len(rows), hashlib.sha256(file.read_bytes()).hexdigest())


def run():
    if not __debug__:
        raise RuntimeError("Inputs must be checked. Run without -O.")
    for p, sha in PIN.items():
        data = p.read_bytes()
        if p in (LINKS, MEASURES):
            data = data.replace(b'\r\n', b'\n')
        assert hashlib.sha256(data).hexdigest() == sha, p
    wb = load_workbook(BOOK, read_only=True, data_only=True)
    people = {r[11]: (idx, r) for idx, r in enumerate(wb['Игроки'].values, 1)
              if idx > 4 and len(r) > 11 and r[11]}
    wb.close()
    assert len(people) == 554
    target = {k for k, (_, r) in people.items() if r[2] in ('Нужна скорость', 'Нужны передачи') and not r[6]}
    assert len(target) == 57 and sum(people[k][1][1] == 'G' for k in target) == 11
    need_id = {k for k, (_, r) in people.items() if r[2] == 'Нужны передачи' and r[7] == 'Имя + клуб'}
    assert len(need_id) == 6
    reg = {r['rating_id']: r for _, r in jsonrows(EV / 'Registry554.jsonl')}
    ids = {r['rating_id']: r for _, r in jsonrows(V3 / 'PlayerIdentity.jsonl') if r['league'] == 'KHL'}
    pilot = {(r['id'], int(r['season']), r['stage']): r for r in csvrows(V1 / 'pilot.tsv')}
    by_id = {reg[k]['id']: k for k in target}
    vhl = {}
    for i, r in jsonrows(V3 / 'PlayerGameStats.jsonl'):
        if r.get('observedLeague') == 'VHL' and r['id'] in by_id and r.get('seconds', 0) > 0:
            key = by_id[r['id']], r['game']
            assert key not in vhl
            vhl[key] = (i, r)
    mhl = defaultdict(list)
    for r in csvrows(V4 / 'JuniorRecords.csv', ','):
        if r['league'] == 'MHL' and r['observed_on'] and r['player_id'] in target:
            mhl[r['player_id'], r['event'][1:]].append(r)

    vals = {r['row']: r for r in csvrows(MEASURES)}
    keepers, facts = [], []
    for line, row in enumerate(csvrows(LINKS), 2):
        a = {k: v if v != '-' else None for k, v in row.items()}
        rid, src, metric, status = a['id'], a['code'], a['metric'], a['status']
        obs = vals.pop(a['row'])
        source_row, cr = people[rid]
        who = reg[rid]
        assert who['name'] == cr[0] and who['position'] == cr[1]
        assert a['url'].startswith('https://')
        if metric == 'keeper_id':
            khl_id = urlparse(a['url']).path.split('/')[2]
            assert rid in need_id and khl_id == str(cr[10])
            assert a['loc'].split(' · ')[0] == ' '.join(reversed(who['name'].split()))
            ok = obs['x'] == ids[rid]['birth'] and ids[rid]['position'] == 'G'
            keepers.append(dict(rating_id=rid, khl_id=khl_id, decision='confirmed' if ok else 'hold',
                                url=a['url'], note=a['note'] if ok else 'Проверить дату и амплуа.',
                                corroboration=a['link'], evidence_row=a['row'], community_row=source_row))
            continue
        assert rid in target
        season, gp = int(a['year']), int(obs['gp'])
        assert 2022 <= season <= 2025 and gp > 0 and a['stage'] in {'REG', 'PO'}
        if a['date']:
            d = date.fromisoformat(a['date'])
            assert date(season, 8, 1) <= d < date(season + 1, 8, 1) and gp == 1
        g = who['position'] == 'G'
        x, y = float(obs['x']) if obs['x'] else None, int(obs['y']) if obs['y'] else None
        if y is not None:
            assert 0 <= x <= y and y > 0 and x.is_integer() and metric.endswith('_pct')
        if status in ('official_peak', 'indexed_peak', 'secondary_peak'):
            assert not g and 0 < x < 50
        if status == 'official_pass':
            assert g and y
        game, ref = None, None
        if src == 'V1':
            game = a['url'].split('idgame=')[1]
            i, r = vhl[rid, game]
            assert r['team'] == a['club'] and r['date'] == a['date'] and r['stage'] == 'RS'
            assert r['seconds'] == x and 'idgame=' + game in r['source']
            ref = 'PlayerGameStats.jsonl#L' + str(i)
        elif src == 'V3':
            game = re.search(r'/(\d+)\.html', a['url'])[1]
            rr = [r for r in mhl[rid, game] if r['feed'] == ('series' if g else 'protocol')]
            assert rr and all(r['team'] == a['club'] and r['observed_on'] == a['date']
                              and r['reference'] == a['url'] and a['loc'].startswith('№' + r['jersey'] + ' ')
                              for r in rr)
            if g:
                assert sum(int(r['successful']) for r in rr) == x and len(rr) == y
            else:
                assert len(rr) == 1
                if metric == 'faceoff_pct':
                    assert int(rr[0]['wins']) == x and int(rr[0]['draws']) == y
                else:
                    assert int(rr[0][metric]) == x
            ref = 'JuniorRecords.csv#' + '|'.join(r['rec_id'] for r in rr)
        prior = pilot.get((rid, season, a['stage']))
        if prior:
            assert prior['group'] == src and float(prior['x']) == x
            assert int(prior['gp']) == gp and (int(prior['y']) if prior['y'] else None) == y
            ref = 'pilot.tsv#' + src + '/' + rid
        raw_unit = {'top_speed_mph':'mph', 'top_speed_kmh':'km/h', 'toi_s':'s', 'coach_report':None}.get(metric, 'count')
        value = round(100*x/y, 3) if y else x
        skill = ('g_endurance' if g else 'endurance') if metric == 'toi_s' else SKILLS[metric]
        facts.append(dict(fact_id='gaps.'+a['row'], rating_id=rid, name=who['name'], skill=skill,
            current_league='KHL', observed_league=a['league'], season=season, stage=a['stage'],
            event_date=a['date'], game_id=game, club=a['club'], metric=metric, value=value,
            unit='%' if y else raw_unit, numerator=int(x) if y else None, denominator=y, gp=gp,
            speed_kmh=round(x*(1.609344 if raw_unit=='mph' else 1),4) if skill=='speed' else None,
            source_code=src, url=a['url'], locator=a['loc'], check_url=a['link'], status=status,
            note=a['note'] or 'Контекст роли. Не измеряет скорость или точность передач вратаря.',
            prior_row=ref, prior_pilot=int(bool(prior)), community_row=source_row, links_line=line))
    assert not vals and {x['rating_id'] for x in keepers} == need_id
    by = defaultdict(list)
    for f in facts:
        by[f['rating_id']].append(f)
    assert set(by) == target and len(facts) == 68
    assert len({(f['rating_id'],f['observed_league'],f['season'],f['stage'],f['club'],f['metric'],f['game_id'])
                for f in facts}) == len(facts)
    labels = {'official_peak':'Пик DEL по стадии', 'official_pass':'Передачи DEL с попытками',
              'indexed_peak':'Пик Liiga на перепроверку', 'secondary_peak':'Вторичный пик NHL EDGE',
              'isolated':'Единичный бросок клюшкой', 'qualitative':'Оценка тренера за матч',
              'protocol':'В протоколе нет нужного поля', 'context':'Есть только контекст'}
    summary = []
    for rid in sorted(target, key=lambda k: people[k][0]):
        rows = by[rid]
        best = min(rows, key=lambda r: (list(labels).index(r['status']), -r['season'], r['stage'] != 'REG'))
        line, cr = people[rid]
        summary.append(dict(rating_id=rid, name=cr[0], position=cr[1], current_league='KHL',
            club_at_start=reg[rid]['club'] or None, community_row=line, original_gap=cr[3],
            skill='g_stick' if cr[1]=='G' else 'speed', status=best['status'], result=labels[best['status']],
            observed_league=best['observed_league'], club=best['club'], season=best['season'],
            stage=best['stage'], event_date=best['event_date'], game_id=best['game_id'],
            metric=best['metric'], value=best['value'], unit=best['unit'], numerator=best['numerator'],
            denominator=best['denominator'], gp=best['gp'], source_code=best['source_code'],
            url=best['url'], note=best['note'], primary_fact=best['fact_id'],
            fact_ids='|'.join(f['fact_id'] for f in rows),
            foreign_stage_metric=int(best['status'] in {'official_peak','official_pass'})))
    print(Counter(r['status'] for r in summary))
    write('KeeperNames', keepers)
    write('GapsCheck', summary)
    write('GapsFacts', facts)


if __name__ == '__main__':
    run()
