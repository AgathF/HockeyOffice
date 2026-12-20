"""VHL shootout actions from selected public report sections. Offline, UTF-8."""
import csv
from collections import defaultdict, Counter
from datetime import date
import hashlib
import json
from pathlib import Path
import re
import statistics

HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
CACHE = HERE / 'local/vhl'
PREV = ROOT / 'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
V3 = ROOT / 'Research-PlayerSkills-v3/research/skills3'
V4 = ROOT / 'Research-PlayerSkills-v4/research/skills4/local'
YEARS = {2022: 1166, 2023: 1230, 2024: 1306, 2025: 1374}
INVALID = {888344, 899505}
CODES = {2022: 882057, 2023: 886558, 2024: 893987, 2025: 898239}
files = set()


def read(path):
    files.add(path)
    with path.open(encoding='utf-8-sig') as f:
        for line in f:
            if line.strip():
                yield json.loads(line)


def raw(path):
    files.add(path)
    return path.read_text(encoding="utf-8-sig")


def save(name, rows):
    with (CACHE / f'{name}.jsonl').open('w', encoding='utf-8', newline='\n') as f:
        for r in rows:
            f.write(json.dumps(r, ensure_ascii=False, allow_nan=False, separators=(',', ':')) + '\n')


def team(s):
    return {'Металлург Нк': 'Металлург', 'Нефтяник Ал': 'Нефтяник', 'Сокол Кр': 'Сокол',
            'Химик Вс': 'Химик', 'Буран Вр': 'Буран', 'Динамо-Алтай Б': 'Динамо-Алтай',
            'ХК Кристалл С': 'Кристалл', 'Юнисон-Москва': 'ХК Юнисон-Москва'}.get(s, s)


def norm(s):
    return ' '.join(s.lower().replace('ё', 'е').split())


def signature(s):
    m = re.fullmatch(r'(\d+) *\. *(.+)', s)
    assert m, s
    return (m[1], norm(m[2]))


def chunks(path):
    parts = re.split(r'(?m)^(\d{6})\n', raw(path))
    assert not parts[0]
    assert len(set(parts[1::2])) == len(parts[1::2])
    return {int(g): tab.strip().splitlines() for g, tab in zip(parts[1::2], parts[2::2], strict=True)}


def players():
    panel = {r['rating_id']: r for r in read(PREV / 'Players.jsonl')}
    aliases = {k: i for i, p in panel.items() for k in p['aliases'].split('|')}
    identities = {r['id']: r for r in read(V3 / 'local/stage/PlayerIdentity.jsonl')}
    lookup = defaultdict(set)
    origins = defaultdict(set)
    # First match the original, versioned VHL competition aggregate to the source ID.
    annual = defaultdict(set)
    for x in read(V3 / 'local/stage/PlayerSeasons.jsonl'):
        if x.get('feed') == 'VHL_annual':
            annual[x['season'], x['gp'], x['shots'], x['pim'], x.get('saves'), x.get('goals')].add(x['id'])
    for season, tournament in YEARS.items():
        data = raw(V3 / f'vhl/local/{tournament}.tsv')
        for row in csv.reader(data.splitlines(), delimiter='\t'):
            role, name, no, club = row[:4]
            goalie = role == 'G'
            key = season, team(club), no, norm(name), goalie
            sample = (season, int(row[4]), int(row[8 if goalie else 18]), int(row[16 if goalie else 11]),
                      int(row[10]) if goalie else None, None if goalie else int(row[5]))
            for pid in annual[sample]:
                if pid not in identities or pid not in aliases or pid == 'vhl44424':
                    continue
                player = identities[pid]
                parts = re.sub(r'\(\d+\)', '', player['name']).split()
                if norm(' '.join(name.split()[:2])) != norm(parts[-1] + ' ' + parts[0]):
                    continue
                if role != player['position'] or not player['birth'] or season - int(player['birth'][:4]) < 15:
                    continue
                if 'name_collision' in player['identityStatus']:
                    continue
                lookup[key].add(aliases[pid])
                origins[key].add('V3')
    # ID + DOB + historical club + jersey for transfers and ambiguous labels.
    cards = defaultdict(set)
    for x in read(V4 / 'stage4/RuSeasons.jsonl'):
        if x['observedLeague'] == 'VHL' and x['stage'] == 'REG' and x['season'] in YEARS:
            if x['id'] in aliases and x['id'] != 'vhl44424' and x['id'] in identities:
                cards[x['source'].strip('/').split('/')[-1], x['season'], team(x['team'])].add(x['id'])
    for path in sorted((V4 / 'ru4input').glob('VHL*.jsonl')):
        for p in read(path):
            for yr, stage, club, row in p['s']:
                if stage != 'REG' or yr not in YEARS or not row:
                    continue
                for pid in cards[p['id'], yr, team(club)]:
                    player = identities[pid]
                    if not player['birth'] or player['birth'] != '-'.join(reversed(p['dob'].split('.'))):
                        continue
                    key = yr, team(club), row.split()[0], norm(p['who']), player['position'] == 'G'
                    lookup[key].add(aliases[pid])
                    origins[key].add('V4')
    return panel, lookup, origins, identities


def attempts(g, tab):
    clubs = list(map(team, filter(None, tab[0].split('|'))))
    assert len(clubs) == 2 and clubs[0] != clubs[1] and tab[1].startswith('Счет|Игрок|Вратарь')
    assert len(tab) % 2 == 1
    prev = [0, 0]
    for i, line in enumerate(tab[3:]):
        side = i % 2
        fields = list(filter(None, line.replace('^', '').split('|')))
        if side == 0:
            score = list(map(int, fields.pop(0).split(':')))
            change = [score[k] - prev[k] for k in range(2)]
            prev = score
        assert change[side] in [0, 1]
        if len(fields) != 2:
            assert not change[side]
            assert (not fields and i >= len(tab) - 5) or (g == 887198 and i == 8)
            continue
        yield i // 2 + 1, side, change[side], clubs[side], clubs[1-side], fields[side], fields[1-side]
    assert prev[0] != prev[1]


def verify_online(rows, transcript):
    if not transcript or len(rows) != len(transcript):
        return {}
    # Use matching shooter/keeper order per club, accommodating the team shooting first.
    result = {}
    for side in [0, 1]:
        selection = [r for r in rows if r[1] == side]
        for r in selection:
            if any(not t.count('|') == 2 for t in transcript):
                return {}
            matching = [t for t in reversed(transcript)
                        if signature(t.split('|')[0]) == signature(r[5])
                        and signature(t.split('|')[1]) == signature(r[6])]
            repeats = [a for a in selection if a[5:] == r[5:]]
            if len(matching) != len(repeats):
                return {}
            label = matching[repeats.index(r)].split('|')[2]
            if label not in ('Гол.', 'Мимо.', 'Вратарь.') or int(label == 'Гол.') != r[2]:
                return {}
            result[r[:2]] = label
    return result


def build():
    panel, lookup, origins, identities = players()
    review, facts = [], []
    dates = {}
    for path in sorted((V3 / 'vhl/local').glob("proto*.jsonl")):
        for g, day, rows in read(path):
            if any(r[0] == 'G' and r[7] == '1' for r in rows):
                dates[g] = day
    known = {int(r['game']) for r in read(V3 / 'local/stage/PlayerGameStats.jsonl')
             if r['observedLeague'] == 'VHL' and r.get('shootoutAttempts')}
    old = {r['game'] for r in read(PREV / 'VHLGames.jsonl') if r['stage'] == 'REG'}
    assert len(dates) == 114 and not dates.keys() & old and known <= old
    dates25 = dates
    counts, matches = Counter(), Counter()
    for year, tour in YEARS.items():
        if year < 2025:
            dates = {int(line.split()[0]): line.split()[1] for line in raw(CACHE / f'dates{tour}.tsv').splitlines()}
        else:
            dates = dates25
        reports = chunks(CACHE / f'{tour}.txt')
        assert reports.keys() == dates.keys() and not known & reports.keys()
        online = chunks(CACHE / f'online{year}.txt')
        for game, tab in sorted(reports.items()):
            day = date.fromisoformat(dates[game])
            assert date(year, 8, 1) <= day < date(year+1, 5, 1)
            assert 0 < game - CODES[year] <= {2022: 650, 2023: 812, 2024: 1056, 2025: 992}[year]
            rows = list(attempts(game, tab))
            labels = verify_online(rows, online.get(game))
            counts[year, 'attempts'] += len(rows)
            counts[year, 'checked'] += len(labels)
            url = f'https://www.vhlru.ru/report/{tour}/?idgame={game}'
            if game == 887198:
                review.append(dict(game=str(game), source_id='PS-V1', url=url, reason='5-й раунд, автор не указан', player=''))
            for rnd, side, goal, club, other, shooter, keeper in rows:
                event = f'VHL-{game}-SO-{rnd}-{side}'
                label = labels.get((rnd, side), '')
                for goalie in [False, True]:
                    actor, rival, own, opp = ((keeper, shooter, other, club) if goalie else
                                               (shooter, keeper, club, other))
                    no, name = signature(actor)
                    key = (year, own, no, name, goalie)
                    if len(lookup[key]) != 1:
                        review.append(dict(game=str(game), source_id='PS-V1', url=url, reason='Нет однозначной привязки',
                                           player=f'{own} {actor}'))
                        continue
                    i = next(iter(lookup[key]))
                    if (panel[i]['position'] == 'G') != goalie:
                        raise ValueError(key)
                    matches[year, goalie] += 1
                    primary = 'V4' in origins[key]
                    skill = 'g_shootout' if goalie else 'shootout'
                    desc = ('Без гола, причина не указана' if not goal else 'Гол') if not label else label.rstrip('.')
                    facts.append(dict(rating_id=i, skill=skill, source_id='PS-V1', observed_league='VHL',
                                      club=own, season=year, stage='REG', date=day.isoformat(), game=str(game),
                                      metric='so_no_goal' if goalie else 'so_goal', value=1-goal if goalie else goal,
                                      unit='binary', denominator=1,
                                      kind='context' if goalie and label == 'Мимо.' else 'direct', url=url,
                                      source_row=f'Буллиты, раунд {rnd}, {club} · {actor}',
                                      identity='Сезон, клуб, фамилия и имя, номер, роль + ' +
                                      ('карточка ID и дата рождения' if primary else 'привязка V3, сезонная строка'),
                                      confidence='medium' if primary else 'low', novelty='new',
                                      note=f'{desc}. Соперник {opp} · {rival}. ' +
                                           ('Сверено с PS-V2.' if label else 'Протокол не различает сейв и промах.'),
                                      event_id=event, opponent=opp, detail=label.rstrip('.') or 'unresolved',
                                      check_url=f'https://online.vhlru.ru/online/{game}.html' if label else None))
    assert sum(counts[yr, "attempts"] for yr in YEARS) == 4417
    print(counts, matches)
    return panel, facts, review, identities


def juniors(panel, facts, review, identities):
    ids = {k: i for i, p in panel.items() for k in p['aliases'].split('|')}
    labels = defaultdict(set)
    lookup = defaultdict(set)
    prev = {(x['rating_id'], x['skill']) for x in read(PREV / 'Baseline.jsonl') if 'mhl_so' in x['features']}
    months = 'января февраля марта апреля мая июня июля августа сентября октября ноября декабря'.split()
    for x in read(V4 / 'stage4/RuSeasons.jsonl'):
        if x['observedLeague'] == 'MHL' and x['stage'] == 'REG' and x['season'] in YEARS:
            if x['id'] in ids and x['id'] in identities and x['id'] != 'vhl44424':
                labels[x['source'].strip('/').split('/')[-1], x['season'], x['team']].add(x['id'])
    for path in sorted((V4 / 'ru4input').glob('MHL*.jsonl')):
        for p in read(path):
            for yr, stage, club, row in p['s']:
                if stage != 'REG' or yr not in YEARS or not row:
                    continue
                for pid in labels[p['id'], yr, club]:
                    player = identities[pid]
                    d, m, y = p['dob'].split()
                    dob = date(int(y), months.index(m) + 1, int(d)).isoformat()
                    if player['birth'] != dob:
                        continue
                    key = yr, club, row.split()[0], norm(p['who']), player['position'] == 'G'
                    lookup[key].add(ids[pid])
    for yr, tour in [(2023, 1219), (2024, 1290), (2025, 1371)]:
        reports = chunks(CACHE / f'M{tour}.txt')
        dates = {int(l.split()[0]): l.split()[1] for l in raw(CACHE / f'datesM{tour}.tsv').splitlines()}
        assert reports.keys() <= dates.keys()
        total, linked, valid = 0, 0, 0
        for g, day in sorted(dates.items()):
            assert date(yr, 8, 1) <= date.fromisoformat(day) < date(yr+1, 5, 1)
            url = f'https://mhl.khl.ru/game/{tour}/{g}/summary/'
            if g not in reports:
                review.append(dict(game=str(g), source_id='PS-V21-V01', url=url,
                                   reason='Нет полной таблицы буллитов', player=''))
                continue
            if g in INVALID:
                review.append(dict(game=str(g), source_id='PS-V21-V01', url=url,
                                   reason='Протокол с неполной серией', player=''))
                continue
            valid += 1
            for rnd, side, goal, club, other, shooter, keeper in attempts(g, reports[g]):
                total += 1
                for goalie in [False, True]:
                    actor, rival, own, opp = ((keeper, shooter, other, club) if goalie else
                                               (shooter, keeper, club, other))
                    no, name = signature(actor)
                    key = yr, own, no, name, goalie
                    skill = 'g_shootout' if goalie else 'shootout'
                    if len(lookup[key]) != 1:
                        review.append(dict(game=str(g), source_id='PS-V21-V01', url=url,
                                           reason='Нет однозначной привязки', player=f'{own} {actor}'))
                        continue
                    i = next(iter(lookup[key]))
                    if (i, skill) in prev:
                        review.append(dict(game=str(g), source_id='PS-V21-V01', url=url,
                                           reason='В v5.1 есть mhl_so, возможен повтор', player=f'{own} {actor}'))
                        continue
                    assert (panel[i]['position'] == 'G') == goalie
                    linked += 1
                    facts.append(dict(rating_id=i, skill=skill, source_id='PS-V21-V01', observed_league='MHL',
                                      club=own, season=yr, stage='REG', date=day, game=str(g),
                                      metric='so_no_goal' if goalie else 'so_goal', value=1-goal if goalie else goal,
                                      unit='binary', denominator=1, kind='direct', url=url,
                                      source_row=f'Буллиты, раунд {rnd}, {club} · {actor}',
                                      identity='Карта МХЛ, ID, дата рождения, подпись, номер, роль, клуб, сезон',
                                      confidence='medium', novelty='new',
                                      note=f'Соперник {opp} · {rival}. МХЛ. Промах и сейв не разделяются.',
                                      event_id=f'MHL-{g}-SO-{rnd}-{side}', opponent=opp,
                                      detail='Гол' if goal else 'unresolved', check_url=None))
        print('MHL', yr, len(dates), len(reports), valid, total, linked)


def overseas(facts, identities):
    # Manually checked observations, provider and publication dates in private TSV.
    for a in csv.DictReader(raw(CACHE/'overseas.tsv').splitlines(), delimiter='\t'):
        player = identities[a['id']]
        assert player['birth'] == a['birth'] and player['position'] == 'G' and player['name'] == a['name']
        assert a['date'] <= a['published'] < '2026-08-01'
        facts.append(dict(rating_id=a['id'], skill=a['skill'], source_id=a['src'], observed_league='AHL',
                          club=a['club'], season=2024, stage='REG', date=a['date'], game=a['game'],
                          metric=a['metric'], value=int(a['value']), unit='count',
                          denominator=int(a['n']) if a['n'] else None, kind=a['kind'], url=a['url'],
                          source_row=a['row'], identity='Имя, дата рождения, клуб и дата игры',
                          confidence='low', novelty='new', note=a['note'], event_id=a['game']+'-'+a['row'],
                          opponent=a['opponent'], detail=a['note'], check_url=a['check']))
    # Validate workload across all 32 ECHL games, no skill attribution from save percentage.
    echl = list(csv.reader(raw(CACHE/'echl10081.tsv').splitlines(), delimiter='\t'))
    assert len(echl) == 32 and len({r[0] for r in echl}) == 32
    assert sum(int(x[3]) for x in echl) == 850 and sum(int(x[4]) for x in echl) == 82
    for day, match, sv, sa, ga, pct, clock, shsv, shga in echl:
        assert int(sv) + int(ga) == int(sa) and '2024-10' <= day <= '2025-04-30'
        mins, secs = map(int, clock.split(':'))
        assert 0 < mins <= 67 and 0 <= secs < 60
        facts.append(dict(rating_id='vhl35416', skill='g_endurance', source_id='PS-V8',
                          observed_league='ECHL', club='Cincinnati Cyclones', season=2024, stage='REG',
                          date=day, game='ECHL-CIN-'+day, metric='goalie_toi_seconds', value=60*mins+secs,
                          unit='s', denominator=1, kind='proxy', url='https://echl.com/players/10081/vyacheslav-peksa',
                          source_row=day+' · '+match, identity='ECHL 10081, дата рождения, имя, клуб',
                          confidence='low', novelty='new', note=f'Нагрузка. {sv} из {sa} в створ. Не оценка техники.',
                          event_id='ECHL-CIN-'+day+'-TOI', opponent=match.replace('CIN','').replace('@','').strip(),
                          detail=clock, check_url=None))

def score(facts):
    # Prospective error test by observation in separate competition strata.
    # No evaluation on MHL, on overlapping older samples, or on arbitrary skills.
    for skill in ['shootout', 'g_shootout']:
        history = defaultdict(list)
        test = []
        for f in facts:
            if f['skill'] != skill or f['observed_league'] != 'VHL':
                continue
            if f['season'] < 2025:
                history[f['rating_id']].append(f['value'])
            else:
                test.append((f['rating_id'], f['value']))
        prior = statistics.mean(v for seq in history.values() for v in seq)
        eligible = [(i, y) for i, y in test if i in history]
        errors = []
        for i, y in eligible:
            estimates = history[i]
            p = (sum(estimates) + 20*prior) / (20 + len(estimates))
            errors.append(((prior-y)**2, (p-y)**2))
        baseline, fitted = map(statistics.mean, zip(*errors))
        by_player = defaultdict(list)
        for (i, _), (b, f) in zip(eligible, errors, strict=True):
            by_player[i].append(f-b)
        n, groups, delta = len(eligible), len(by_player), fitted-baseline
        variance = sum((sum(v) - delta*len(v))**2 for v in by_player.values())
        se = (groups / (groups-1) * variance)**0.5 / n
        print(skill, n, groups, prior, baseline, fitted, (delta-1.96*se, delta+1.96*se))


def sources():
    for key, name, url, provider, league, seasons, fields, skills, note in [
        ('PS-V1', 'ВХЛ · серии буллитов', 'https://www.vhlru.ru/report/1374/?idgame=898240',
         'ВХЛ', 'VHL', '2022/23–2025/26', 'Счёт раунда, клуб, номер, бросавший и вратарь',
         'shootout g_shootout', 'Новые попытки из раздела буллитов, известные серии G31 исключены.'),
        ('PS-V2', 'ВХЛ · проверка исхода', 'https://online.vhlru.ru/online/898240.html',
         'ВХЛ', 'VHL', '2022/23–2025/26', 'Гол, вратарь, мимо', 'shootout g_shootout',
         'Сверка с PS-V1. Второй раз не считать.'),
        ('PS-V21-V01', 'МХЛ · официальные протоколы', 'https://mhl.khl.ru/game/1371/900026/summary/',
         'МХЛ', 'MHL', '2023/24–2025/26', 'Счёт после раунда, игроки, клуб, номер', 'shootout g_shootout',
         'Связано с PS-V3. Игроки с признаком mhl_so в v5.1 исключены.'),
        ('PS-V8', 'Резерв в Северной Америке', 'https://echl.com/players/10081/vyacheslav-peksa',
         'ECHL и Springfield Thunderbirds', 'ECHL AHL', '2024/25', 'Время, броски, серия буллитов',
         'g_endurance g_shootout', 'Лист по играм и клубный отчёт. См. также PS-ECHL.'),
        ('PS-V21-V02', 'Utica Comets · ход матча',
         'https://www.uticacomets.com/news/detail/utica-defeats-the-empire-on-star-wars-night',
         'Utica Comets', 'AHL', '2024/25', 'Отскок при голе', 'g_rebound_control',
         'Два эпизода с голами. Не дают частоту.'),
        ('PS-V21-V03', 'Maple Leafs Hot Stove · разбор матча',
         'https://mapleleafshotstove.com/2025/01/13/toronto-marlies-slump-to-defeat-against-struggling-utica/',
         'Maple Leafs Hot Stove', 'AHL', '2024/25', 'Способ отражения', 'g_glove',
         'Один выборочный эпизод. Та же встреча, что у Utica, другой бросок.')]:
        yield dict(source_id=key, name=name, url=url, provider=provider, version=seasons+' · снимок 2026-12-20',
                   license='Открытой лицензии на массив не установлено', rights='Локальный анализ. Публично ссылки и собственные агрегаты.',
                   league=league, seasons=seasons, units='секунды, попытки' if key == 'PS-V8' else 'эпизоды, попытки',
                   fields=fields, identity='Имя, номер, клуб и сезон или ID и дата рождения. Уточнения в фактах.',
                   skills=skills, status=('добавлен' if key.startswith('PS-V21-') else 'уже применён'), note=note)


def main():
    panel, facts, review, ids = build()
    juniors(panel, facts, review, ids)
    overseas(facts, ids)
    score(facts)
    assert len({(x['event_id'], x['skill']) for x in facts}) == len(facts)
    assert all(x['rating_id'] in panel and x['date'] < '2026-08-01' for x in facts)
    print('facts', len(facts), 'review', len(review))
    save('facts', facts)
    save('sources', sources())
    save('review', review)
    checksums = {p.relative_to(ROOT).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(files)}
    (CACHE/'inputs.json').write_text(json.dumps(checksums, indent=2), encoding='utf8')


if __name__ == '__main__':
    main()
