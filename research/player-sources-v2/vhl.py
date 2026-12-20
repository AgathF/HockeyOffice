"""VHL events before 2026-08-01 (MSK). No web requests or game writes.
Run python -B vhl.py with private snapshots. See vhl.md for capture format.
"""
import csv
import hashlib
import json
import re
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path

HERE = Path(__file__).resolve().parent
HOME = HERE.parents[2]
CACHE = HERE / 'local/vhl'
OUTPUT = HERE / 'local/tables'
V3 = HOME / 'Research-PlayerSkills-v3/research/skills3/vhl/local'
V4 = HOME / 'Research-PlayerSkills-v4/research/skills4/local'
V5 = HOME / 'Research-PlayerSkills-v5/research/skills5/local'
SNAP = HOME / 'Data-G31-v2/private/baseline/snapshot/observations.csv'
ROOT = 'https://www.vhlru.ru'
ROLES = {'Вратари': 'G', 'Защитники': 'D', 'Нападающие': 'F'}
MONTHS = 'Январь Февраль Март Апрель Май Июнь Июль Август Сентябрь Октябрь Ноябрь Декабрь'.split()
PO = {1375: 2025, 1307: 2024, 1231: 2023, 1167: 2022}
REG = {1374: 2025, 1306: 2024, 1230: 2023, 1166: 2022}
EXCLUDE = {'sim100041', 'sim100254', 'sim100386', 'vhl44424'}
CACHE.mkdir(exist_ok=True, parents=True)
OUTPUT.mkdir(exist_ok=True, parents=True)


def entries(path):
    with path.open(encoding='utf-8-sig') as file:
        for line in file:
            if line.strip():
                yield json.loads(line)


def records(path, sep=','):
    with path.open(encoding='utf-8-sig', newline='') as file:
        yield from csv.DictReader(file, delimiter=sep)


def save(name, data):
    keys = list(dict.fromkeys(k for r in data for k in r))
    path = OUTPUT / f'VHL{name}.jsonl'
    with path.with_suffix('.tmp').open('w', encoding='utf-8', newline='\n') as out:
        for r in data:
            out.write(json.dumps({k: r.get(k) for k in keys}, ensure_ascii=False, allow_nan=False) + '\n')
    path.with_suffix('.tmp').replace(path)
    print(path.stem, len(data))


def norm(s):
    return ' '.join(s.lower().replace('ё', 'е').split())


def team(s):
    return norm(s).replace('металлург нк', 'металлург').replace('химик вс', 'химик').replace('нефтяник ал', 'нефтяник').replace('хк кристалл с', 'кристалл')


def birth(s):
    if m:=re.fullmatch(r'(\d+) (\w+) (\d{4})',s or ''):
        months='января февраля марта апреля мая июня июля августа сентября октября ноября декабря'.split()
        if m[2] in months:
            return f'{int(m[1]):02d}.{months.index(m[2])+1:02d}.{m[3]}'
    return s


def name(s):
    return re.sub(r'\s*\([АКAK]\)$', '', s).strip()


def secs(s):
    m, t = map(int, s.split(':'))
    assert m >= 0 and 0 <= t < 60
    return 60 * m + t


def clean(s):
    return re.sub(r'【\d+†([^】]+)】', r'\1', re.sub(r'^L\d+:\s*', '', s)).strip()


def totals(t):
    role = ''
    for i, line in enumerate((CACHE / f'{t}.txt').read_text(encoding='utf-8-sig').splitlines(), 1):
        s = clean(line)
        if s.startswith('## '):
            role = ROLES.get(s[3:])
        if not role or '|' not in s:
            continue
        row = re.split(r'\s*\|\s*', s)
        if len(row) == (17 if role == 'G' else 27) and row[3].isdigit():
            if int(row[3]) > 0 and row[16 if role == 'G' else 23] != '-':
                yield i, [role, *row]


def parse_games(t):
    year = PO[t] if t in PO else REG[t]
    stage = 'PO' if t in PO else 'REG'
    pages = [CACHE / f'games{t}.txt'] if stage=='PO' else sorted(CACHE.glob('reg*.txt'))
    lines = '\n'.join(path.read_text(encoding='utf-8-sig') for path in pages)
    for section in re.split(r'(?=^https?://)', lines, flags=re.M):
        if not section.strip():
            continue
        full = section.splitlines()
        url = full[0].strip()
        match = re.fullmatch(rf'https://(?:www\.)?vhlru.ru/report/{t}/\?idgame=(\d+)', url)
        assert match, url
        game = int(match[1])
        body = [clean(s) for s in full[1:] if clean(s)]
        assert f'Сезон {year}/{year + 1}' in body and ('Плей-офф' in body)==(stage=='PO')
        idx = next(int(s[1:]) for s in body if re.fullmatch('№[0-9]+', s))
        when = next(re.match(r'(\d+) (\w+) (202\d),', s) for s in body if re.match(r'\d+ \w+ 202\d,', s))
        day = date(int(when[3]), MONTHS.index(when[2]) + 1, int(when[1]))
        if stage=='PO':
            assert date(year+1, 2, 1) <= day <= date(year+1, 6, 30) < date(2026, 8, 1)
        else:
            assert date(2025,9,1)<=day<=date(2026,3,18) and idx==game-898239
        score = next((re.match(r'^(\d+):(\d+)( ОТ)?$', s) for s in body if re.fullmatch(r'\d+:\d+( ОТ)?', s)),None)
        teams, role, skaters, events = [], '', [], []
        for i, s in enumerate(body):
            if s.startswith('##### '):
                role = ROLES.get(s[6:])
                if role == 'G':
                    teams.append(body[i-1])
            if not teams and re.match(r'^\d+[\s|]', s):
                g = re.sub(r'\s*[|]\s*', ' ', s)
                m = re.match(r'^(\d+) +(\S+) +(\d+:\d+) +(\d+):(\d+) +(\S+) +(.+)$', g)
                if m:
                    participants = re.findall(r'(\d+)\.\s*([^\d()]+?)\(\d+\)', m[7])
                    events.append((int(m[1]), m[2], m[3], int(m[4]), int(m[5]), m[6], participants))
            if not role or not re.match(r'^\d+[\s|]', s):
                continue
            if '|' in s:
                r = re.split(r'\s*\|\s*', s)
            elif m := re.match(r'^(\d+)\s+(.+?)\s+([01]\s+.*)$', s):
                r = [m[1], m[2], *m[3].split()]
            else:
                raise ValueError((url, s))
            assert len(r) == (15 if role == 'G' else 23), (url, r)
            if r[2] == '0' or r[14 if role == 'G' else 19] == '-':
                continue
            assert r[2] == '1'
            leader = re.search(r'\(([АКAK])\)$', r[1])
            base = dict(game=game, game_no=idx, day=day.isoformat(), year=year, stage=stage,
                        role=role, club=teams[-1], number=r[0], player=name(r[1]), url=url,
                        row=f"{teams[-1]} #{r[0]}", captain=leader[1] if leader else None)
            if role == 'G':
                assert int(r[6]) == int(r[7]) + int(r[8])
                base.update(shots=int(r[6]), saves=int(r[8]), assists=int(r[11]), goals_against=int(r[7]),
                            pim=int(r[13]), seconds=secs(r[14]))
            else:
                assert int(r[3])+int(r[4]) == int(r[5]) and int(r[16]) >= int(r[17])
                base.update(goals=int(r[3]), assists=int(r[4]), pim=int(r[7]), evg=int(r[8]), ppg=int(r[9]),
                            shg=int(r[10]), shots=int(r[14]), draws=int(r[16]), wins=int(r[17]),
                            seconds=secs(r[19]), shifts=int(r[20]), hits=int(r[21]), blocks=int(r[22]))
            if base['seconds'] > 0:
                skaters.append(base)
        assert len(set(teams)) == 2 and len(skaters) >= 30, (url, teams)
        assert len(skaters) == len({(i['club'], i['number']) for i in skaters})
        if score:
            assert list(map(int, score.group(1,2))) == [sum(i.get('goals',0) for i in skaters if i['club']==club) for club in teams], url
        else:
            assert stage=='REG' and any(re.match(r'^\d+[ |]+РБ[ |]+65:00',s) for s in body),url
        yield url, teams, skaters, events


def source_index(facts):
    """Retain the provider of each URL separately, including comparison-only links."""
    sources = []
    grouped = defaultdict(list)
    for r in facts:
        grouped[r['source'], r['url']].append(r)
    for (code,url),items in sorted(grouped.items()):
        def values(key):
            return ' | '.join(sorted({str(i[key]) for i in items}))
        provider='Springfield Thunderbirds' if 'springfieldthunderbirds' in url else values('league')
        sources.append(dict(code=code,url=url,provider=provider,version='2026-12-20',
                            stage=values('stage'),league=values('league'),
                            from_period=min(i['period'] for i in items),to_period=max(i['period'] for i in items),
                            units=values('unit'),metrics=values('metric'),rows=len(items),people=len({r['rating_id'] for r in items}),
                            status='reused_snapshot' if code in ('V6','V7') else 'extracted',
                            rights='Локально, свободная лицензия данных не установлена'))
    for code,provider,url,sha,what in [
        ('V2','ВХЛ','https://online.vhlru.ru/online/901939.html','','Контроль событий, тот же матч, что в V1'),
        ('V3','МХЛ','https://mhl.khl.ru/stat/players/1371/all/229/','','Описание, извлечение из ссылки недоступно'),
        ('V4','sportsdataverse','https://github.com/sportsdataverse/fastRhockey/blob/c512ead9bc0861af6359e8cb11345997791a0d4e/R/vhl.R','c512ead9bc0861af6359e8cb11345997791a0d4e','Клиент, проверены поля, MIT только на код'),
        ('V5','ВХЛ','https://www.vhlru.ru/stats/players/1231/','','Сводная таблица недоступна, есть карточки и 4 протокола'),
        ('V8','AHL','https://theahl.com/stats/roster/411/86','','Идентичность вратаря'),
        ('V8','Springfield Thunderbirds','https://springfieldthunderbirds.com/news/gutty-effort-brings-victory-on-new-years-eve-for-t-birds','','Дублирует игру 1028249'),
        ('V9','notnotjeff','https://github.com/notnotjeff/prospect-scraper/blob/19a1409d734b2006e0a6f7032bfb75f997eeac31/README.md','19a1409d734b2006e0a6f7032bfb75f997eeac31','Проверена схема идентификации ВХЛ и МХЛ, самостоятельная база не подтверждена'),
        ('V10','PubMed','https://pubmed.ncbi.nlm.nih.gov/37398950/','','Методика тестов разгона и катания'),
        ('V10','PubMed','https://pubmed.ncbi.nlm.nih.gov/40153565/','','Обзор факторов скорости'),
        ('V11','Полухин про Вышку','https://www.sports.ru/hockey/blogs/3560433.html','','Командная статистика, без персональных значений'),
        ('V12','ВХЛ','https://www.vhlru.ru/lenta/603560/','','Контроль пятого матча финала'),
        ('V12','Болельщики Югры','https://www.hc-ugra.ru/news/jugra_chempion_rossii/2026-05-26-828','','Перепечатка официального отчёта'),
        ('V12','СКА-ВМФ','https://vmf.ska.ru/championship/games/44186/','','Сверка 899149, авторы голов и время'),
        ('V12','ВХЛ','https://www.vhlru.ru/lenta/604207/','','Никита Ануфриенко, без матчей в плей-офф ВХЛ'),
    ]:
        sources.append(dict(code=code,provider=provider,url=url,version=sha or '2026-12-20',status=what,
                            rights='Ссылка и методика',rows=0,people=0))
    return sources


def verify(cache):
    expected=json.loads((cache/'inputs.json').read_text(encoding='utf-8'))
    for rel,checksum in expected.items():
        p=(HOME/rel).resolve()
        assert p.is_relative_to(HOME.resolve()) and hashlib.sha256(p.read_bytes()).hexdigest()==checksum, rel
    print('VHL inputs verified',len(expected))


def run():
    profiles = {r['id']:r for r in entries(V5/'Profiles51.jsonl') if r['league']=='VHL' and r['scope']=='1'}
    assert len(profiles) == len(set(r['rating_id'] for r in profiles.values())) == 878
    assert Counter(r['position'] for r in profiles.values()) == {'G':98,'F':484,'D':296}
    skill = {(r['rating_id'],r['skill']):r['grade51'] for r in entries(V5/'Evidence.jsonl')}
    assert sum(skill.get((p['rating_id'],'speed'))=='A' for p in profiles.values()) == 11
    speed=[r for r in records(V4/'RuExtra.csv') if r['id'] in profiles and r['metric']=='speed_kmh']
    assert len(speed)==11 and all(r['source']=='KHL Telemetry' and r['unit']=='km/h' and r['published']<'2026-08-01' for r in speed)
    assert {r['id'] for r in speed}=={p['id'] for p in profiles.values() if skill.get((p['rating_id'],'speed'))=='A'}
    p3 = {r['player_id']:r for r in records(HOME/'Research-G3/players.csv')}
    anchor = defaultdict(set)
    for r in records(SNAP):
        if r['feed'] == 'S25' and r['source_season']=='2025/26' and r['player_id'] and r['player_id'] not in EXCLUDE:
            anchor[team(r['team']),r['role'],r['jersey']].add(r['player_id'])
    def regular(t):
        with (V3/f'{t}.tsv').open(encoding='utf-8-sig', newline='') as f:
            yield from enumerate(csv.reader(f, delimiter='\t'),1)
    names, rosters = defaultdict(set), defaultdict(set)
    for _, r in regular(1374):
        pos, label, no, club = r[:4]
        for pid in anchor[team(club),pos,no]:
            parts = re.sub(r'\s*\(\d+\)', '',p3[pid]['name']).split()
            if norm(' '.join(label.split()[:2])) == norm(parts[-1]+' '+parts[0]):
                names[pos,norm(label)].add(pid)
                rosters[team(club),pos,no,norm(label)].add(pid)
    official = defaultdict(set)
    hist = defaultdict(list)
    for table in ('RuSeasons','RuSchool','RuBelarus'):
        for r in records(V4/f'{table}.csv'):
            if r['id'] not in EXCLUDE and 2022 <= int(r['season']) <= 2025:
                hist[r['id']].append(r)
                if r['observedLeague']=='VHL' and '/players/' in r['source'] and not int(r['partial']):
                    official[int(r['season']),r['stage'],team(r['team']),r['role'],int(r['gp']),int(r['shots'] or -1)].add(r['id'])
    def identify(y, stage, club, role, who, no, gp=None, shots=None):
        a = set(rosters[team(club),role,no,norm(who)]) if y == 2025 else set()
        b = set()
        if gp:
            for pid in official[y,stage,team(club),role,gp,shots]:
                parts=re.sub(r'\s*\(\d+\)', '',p3[pid]['name']).split()
                if norm(' '.join(who.split()[:2])) == norm(parts[-1]+' '+parts[0]):
                    b.add(pid)
        combined = a | b
        if len(combined)!=1:
            return None,'contradiction' if combined else 'no_anchor'
        pid=next(iter(combined))
        if pid not in profiles:
            return None,'other_roster'
        if profiles[pid]['position'] != role:
            return None,'position'
        return pid,'card_gp_shots+G31' if a and b else 'card_gp_shots' if b else 'G31_team_role_number_name'
    season_rows, po_lookup = [], {}
    facts, checks = [], []
    def add(pid, s, key, value, units, row, kind='proxy', denominator=None, games=1, league='VHL'):
        assert pid in profiles and pid not in EXCLUDE
        rating=profiles[pid]['rating_id']
        assert skill[(rating,s)] and value >= 0 and (denominator is None or denominator>0)
        facts.append(dict(rating_id=rating, skill=s, league=league, club=row['club'], period=row.get('day') or f"{row['year']}/{str(row['year']+1)[-2:]}",
                          stage=row['stage'], metric=key, value=value, unit=units, url=row['url'], source=row['source'], row=row['row'],
                          kind=kind, games=games, denominator=denominator, seconds=row.get('seconds'), game=row.get('game'),
                          identity=row['identity'], vintage='recent', name=profiles[pid]['name'], base_grade=skill[(rating,s)]))
    for t,y in [*PO.items(), *REG.items()]:
        if t==1231:
            continue
        stage='REG' if t in REG else 'PO'
        for i,r in (regular(t) if stage=='REG' else totals(t)):
            pos, who, no, club = r[:4]
            gp = int(r[4])
            shots = int(r[8 if pos=='G' else 18])
            pid,identity = identify(y,stage,club,pos,who,no,gp,shots)
            row = dict(source='V5' if stage=='PO' else 'V6', url=f'{ROOT}/stats/players/{t}/', row=f'{pos} · {who} · {club} #{no}', cache_row=i,
                       year=y,stage=stage,club=club,player=who,number=no,role=pos,games=gp,shots=shots,
                       rating_id=profiles[pid]['rating_id'] if pid else None,identity=identity)
            if pos=='G':
                assert shots==int(r[9])+int(r[10])
                row.update(seconds=secs(r[17]),saves=int(r[10]),goalie_assists=int(r[14]))
            else:
                assert int(r[5])+int(r[6])==int(r[7])
                assert int(r[9])-int(r[10])==int(r[8]),row
                row.update(plus_events=int(r[9]),minus_events=int(r[10]),shift_average=float(r[25]),goals=int(r[5]),assists=int(r[6]),
                           avg_seconds=secs(r[24]),hits=int(r[26]) if y>=2023 else None,blocks=int(r[27]) if y>=2023 else None,
                           draws=int(r[21]),wins=int(r[22]))
            season_rows.append(row)
            if stage=='PO':
                key=(y,team(club),pos,no,norm(who))
                assert key not in po_lookup
                po_lookup[key]=row
            if not pid:
                continue
            if pos=='G' and row['goalie_assists']>0:
                add(pid,'g_stick','goalie_scoring_assists',row['goalie_assists'],'assists',row,'context',games=gp)
            if pos!='G':
                # The +/- components were not retained in the regular or PO annual panels.
                if row['plus_events']+row['minus_events']>0:
                    add(pid,'off_puck','plus_events',row['plus_events'],'events',row,'context',games=gp)
                    add(pid,'positioning','minus_events',row['minus_events'],'events',row,'context',games=gp)
                if stage=='PO' and y!=2025 and row['shift_average']>0:
                    add(pid,'endurance','avg_shifts',row['shift_average'],'shifts/game',row,'proxy',games=gp)
    games, allrows, events_out = [], [], []
    g31={}
    known_dates={}
    for i in records(SNAP):
        if i['league']=='VHL' and i['feed']=='protocol' and i['event'].startswith('P'):
            assert i['role']!='G'
            game=int(i['event'][1:])
            known_dates[game]=i['observed_on']
            if i['player_id'] in profiles:
                g31[game,team(i['team']),i['jersey'],i['role']]=i
    assert len(known_dates)==199
    rechecks=[]
    for t in (1375,1231,1374):
        for url, teams, rows, events in parse_games(t):
            head=rows[0]
            if t==1374:
                assert known_dates[head['game']]==head['day'],url
            key_counts=Counter()
            for r in rows:
                pid,identity=identify(r['year'],r['stage'],r['club'],r['role'],r['player'],r['number'])
                a=po_lookup.get((r['year'],team(r['club']),r['role'],r['number'],norm(r['player'])))
                if t==1374: a=None
                if not a and t==1375:
                    loose=[k for k in po_lookup if k[:4]==(r['year'],team(r['club']),r['role'],r['number']) and
                           k[-1].split()[:2]==norm(r['player']).split() and len(k[-1].split())>2]
                    if len(loose)==1:
                        a=po_lookup[loose[0]]
                        r['alias']=a['player']
                if a and a['rating_id']:
                    assert pid is None or profiles[pid]['rating_id']==a['rating_id']
                    pid=a['rating_id']
                    identity=a['identity']+('_short_label' if 'alias' in r else '')
                if t==1231:
                    candidates=[k for k in names[r['role'],norm(r['player'])] if any(
                            j['season']=='2023' and j['stage']=='PO' and team(j['team'])==team(r['club']) and
                            j['observedLeague']=='VHL' and '/players/' in j['source'] for j in hist[k])]
                    if len(candidates)==1 and candidates[0] in profiles:
                        pid=candidates[0];identity='G31_label+official_PO_card'
                if t==1374 and r['role']!='G':
                    prior=g31.get((r['game'],team(r['club']),r['number'],r['role']))
                    if prior:
                        pp=prior['player_id']
                        parts=re.sub(r'\s*\(\d+\)', '',p3[pp]['name']).split()
                        ok=(not pid or pid==pp) and pp not in EXCLUDE and norm(parts[-1]+' '+parts[0])==norm(' '.join(r['player'].split()[:2]))
                        diffs=[k for k in ('seconds','shots','goals','assists','blocks','hits','draws','wins') if prior[k] and int(prior[k])!=r[k]]
                        rechecks.append(dict(url=url,game=r['game'],day=r['day'],club=r['club'],number=r['number'],player=r['player'],
                                             rating_id=profiles[pp]['rating_id'],id_ok=int(ok),diff=' | '.join(diffs),previous=prior['reference']))
                        pid,identity=(pp,'G31_online+official_box') if ok else (None,'identity_hold')
                r.update(rating_id=profiles[pid]['rating_id'] if pid else None,identity=identity,source='V1')
                allrows.append(r)
                if not pid:
                    continue
                key_counts[pid]+=1
                if r['role']=='G':
                    if t==1374 and r['assists']:
                        add(pid,'g_stick','goalie_assists_game',r['assists'],'assists',r,'context')
                    add(pid,'g_endurance','goalie_seconds',r['seconds'],'s',r)
                    if r['shots']:
                        add(pid,'g_concentration','saves',r['saves'],'saves',r,'context',r['shots'])
                else:
                    if t==1374:
                        if r['shifts']: add(pid,'endurance','shifts',r['shifts'],'shifts',r)
                        if r['captain']:
                            add(pid,'leadership','captain' if r['captain'] in 'КK' else 'alternate',1,'assignment',r,'context')
                        continue
                    add(pid,'endurance','ice_time',r['seconds'],'s',r)
                    if r['shifts']:
                        add(pid,'endurance','shifts',r['shifts'],'shifts',r)
                    if r['draws']:
                        add(pid,'faceoff','faceoff_wins',r['wins'],'wins',r,'direct',r['draws'])
                    if r['blocks']:
                        add(pid,'shot_block','blocks',r['blocks'],'blocks',r,'direct')
                    if r['hits']:
                        add(pid,'strength','hits',r['hits'],'hits',r)
                    if r['shots']>=r['goals'] and r['shots']:
                        add(pid,'finishing','goals',r['goals'],'goals',r,'proxy',r['shots'])
                    if r['assists']:
                        add(pid,'passing','assists',r['assists'],'assists',r)
                    if r['pim']:
                        add(pid,'discipline','penalty_minutes',r['pim'],'min',r)
                    if r['captain']:
                        add(pid,'leadership','captain' if r['captain'] in 'КK' else 'alternate',1,'assignment',r,'context')
            assert max(key_counts.values(),default=0)<=1
            prev=(0,0)
            for n,period,clock,h,a,composition,participants in events:
                if (h-prev[0],a-prev[1]) not in [(1,0),(0,1)]:
                    continue
                club=teams[int(a>prev[1])]
                prev=h,a
                for idx,(no,who) in enumerate(participants):
                    r=next((x for x in rows if x['club']==club and x['number']==no and norm(x['player'])==norm(who)),None)
                    if r:
                        events_out.append(dict(url=url,game=r['game'],day=r['day'],stage=r['stage'],club=club,role=r['role'],number=no,player=r['player'],
                                               rating_id=r['rating_id'],goal_number=n,period=period,clock=clock,situation=composition,
                                               action='goal' if idx==0 else 'assist',source='V1'))
            games.append(dict(source='V1',url=url,game=head['game'],year=head['year'],stage=head['stage'],day=head['day'],number=head['game_no'],
                              home=teams[0],away=teams[1],appeared=len(rows),identified=len(key_counts),
                              goals=sum(i.get('goals',0) for i in rows),goal_rows=len(events)))
    assert {g['number'] for g in games if g['year']==2025 and g['stage']=='PO'}==set(range(1,85))
    assert len(games)==len({g['game'] for g in games})==88+len(known_dates)
    assert len({(r['game'],r['club'],r['number']) for r in allrows})==len(allrows)
    for key, s in po_lookup.items():
        if s['year']!=2025:
            continue
        subset=[r for r in allrows if r['stage']=='PO' and (r['year'],team(r['club']),r['role'],r['number'],norm(r.get('alias',r['player'])))==key]
        fields=['shots','seconds','saves'] if s['role']=='G' else ['shots','goals','assists','draws','wins','hits','blocks']
        diff={k:sum(r[k] for r in subset)-s[k] for k in fields}
        if s['role']!='G' and subset:
            if abs(sum(r['shifts'] for r in subset)/len(subset)-s['shift_average'])>0.050001:
                diff['avg_shifts']=round(sum(r['shifts'] for r in subset)/len(subset)-s['shift_average'],3)
            if abs(sum(r['seconds'] for r in subset)/len(subset)-s['avg_seconds'])>=1.0001:
                diff['avg_secs']=round(sum(r['seconds'] for r in subset)/len(subset)-s['avg_seconds'],3)
        diff['games']=len(subset)-s['games']
        checks.append(dict(player=s['player'],rating_id=s['rating_id'],club=s['club'],role=s['role'],season_games=s['games'],matches=len(subset),url=s['url'],
                           delta=' | '.join(k+'='+str(v) for k,v in diff.items() if v),status='review' if any(diff.values()) else 'equal'))
    # Revisions are not silently attributed. Preserve disputed lines in Box, not in Facts.
    disputed={r['rating_id']:r['delta'] for r in checks if r['delta'] and r['rating_id']}
    for r in allrows:
        r['season_review']=disputed.get(r['rating_id']) if r['year']==2025 and r['stage']=='PO' else None
    facts=[i for i in facts if not (i['stage']=='PO' and i['period'].startswith('2026-') and i['rating_id'] in disputed
                                  and (i['metric']=='assists' and 'assists=' in disputed[i['rating_id']] or
                                       i['metric']=='goals' and 'goals=' in disputed[i['rating_id']]))]
    # Protocol-level marks excluded by v3: alternate captain, positive goalie scoring assists.
    for path in sorted(V3.glob('proto*.jsonl')):
        for game,day,lines in entries(path):
            assert date(2025,9,1)<=date.fromisoformat(day)<=date(2026,3,18)
            for line in lines:
                role,club,no,who=line[:4]
                flag=role!='G' and re.search(r'\([АA]\)$',who)
                ast=role=='G' and int(line[13])>0
                if not (flag or ast):
                    continue
                pid,identity=identify(2025,'REG',club,role,name(who),no)
                if not pid: continue
                r=dict(club=club,day=day,stage='REG',row=f'{club} #{no}',game=game,source='V6',url=f'{ROOT}/report/1374/?idgame={game}',
                       seconds=secs(line[16 if ast else 21]),identity=identity)
                add(pid,'g_stick' if ast else 'leadership','goalie_assists_game' if ast else 'alternate',int(line[13]) if ast else 1,
                    'assists' if ast else 'assignment',r,'context')
    # Re-open the player cards for previously dropped fields, retaining the validated v4 rows only.
    old = set()
    for lg in ('MHL','NMHL','VHL'):
        for f in sorted((V4/'ru4input').glob(lg+'*.jsonl')):
            for page in entries(f):
                if not page.get('s') or page.get('lg')!=lg: continue
                pid='vhl'+page['id']
                if pid not in profiles or pid in EXCLUDE or birth(page.get('dob'))!=p3[pid]['birth_source_raw']: continue
                for year,stage,club,numbers in page['s']:
                    if not (2022<=year<=2025) or stage not in ('PO','REG'): continue
                    if lg=='VHL' and not (year==2023 and stage=='PO'): continue
                    row=numbers.split()
                    gp=int(row[1])
                    if not gp: continue
                    match=[q for q in hist[pid] if q['observedLeague']==lg and q['season']==str(year) and q['stage']==stage
                           and q['team']==club and q['gp']==str(gp) and q['source'].endswith('/'+page['id']+'/') and q['partial']=='0']
                    if len(match)!=1: continue
                    q=match[0]
                    item=dict(year=year,club=club,stage=stage,url=q['source'],row=f'{year} {stage} {club} #{row[0]}',
                              source='V7',identity='v4_card_dob_club_gp')
                    key=(pid,lg,year,stage,club)
                    if key in old: continue
                    old.add(key)
                    if q['role']=='G' and len(row)==15 and int(row[5])==int(q['shots']) and int(row[7])==int(q['saves']):
                        if int(row[11]):
                            add(pid,'g_stick','goalie_scoring_assists',int(row[11]),'assists',item,'context',games=gp,league=lg)
                    if q['role']!='G' and len(row) in (23,27,28) and row[2]==q['goals'] and row[3]==q['assists']:
                        if lg!='VHL' and len(row)>=27 and int(row[6])-int(row[7])==int(q['plusMinus'] or -999) and int(row[6])+int(row[7])>0:
                            add(pid,'off_puck','plus_events',int(row[6]),'events',item,'context',games=gp,league=lg)
                            add(pid,'positioning','minus_events',int(row[7]),'events',item,'context',games=gp,league=lg)
                        if lg=='VHL' and len(row)==23 and row[20]!='-' and float(row[20])>0:
                            add(pid,'endurance','avg_shifts',float(row[20]),'shifts/game',item,'proxy',games=gp,league=lg)
                        if lg=='MHL' and len(row)==28 and row[22]!='-' and float(row[22])>0:
                            add(pid,'endurance','avg_shifts',float(row[22]),'shifts/game',item,'proxy',games=gp,league=lg)
    for r in records(CACHE/'overseas.tsv','\t'):
        pid=r['id']
        assert pid in profiles and p3[pid]['birth_source_raw']==r['dob'] and profiles[pid]['position']==r['role']
        assert 2022<=int(r['year'])<=2025 and r['stage'] in {'REG','PO'} and r['league'] in {'AHL','ECHL'}
        if r['day']:
            assert date.fromisoformat(r['day'])<date(2026,8,1)
        r.update(year=int(r['year']),source='V8',identity='official_name_dob_position',row=r['who']+' · '+(r['day'] or r['year'])+' '+r['stage']+' · '+r['club'])
        gp=int(r['gp'])
        if r['role']=='G':
            assert int(r['shots'])==int(r['saves'])+int(r['ga'])
            add(pid,'g_concentration','saves',int(r['saves']),'saves',r,'context',int(r['shots']),gp,r['league'])
        else:
            assert int(r['g'])+int(r['a'])==int(r['pts']) and int(r['shots'])>=int(r['g'])
            if int(r['shots']): add(pid,'finishing','goals',int(r['g']),'goals',r,'proxy',int(r['shots']),gp,r['league'])
            if int(r['a']): add(pid,'passing','assists',int(r['a']),'assists',r,'proxy',games=gp,league=r['league'])
            if r['soa'] and int(r['soa'])>0:
                assert 0<=int(r['sog'])<=int(r['soa'])
                add(pid,'shootout','shootout_goals',int(r['sog']),'goals',r,'direct',int(r['soa']),gp,r['league'])
    grouped=defaultdict(list)
    for item in facts:
        grouped[item['rating_id']].append(item)
    assert not any(i['skill'] in {'speed','acceleration','agility','g_behind_net'} for i in facts)
    keys=Counter((i['rating_id'],i['url'],i['row'],i['metric']) for i in facts)
    assert len(keys)==len(facts), keys.most_common(5)
    players=[]
    for p in profiles.values():
        pid=p['id']
        rid=p['rating_id']
        extra=grouped.get(rid,[])
        added={i['skill'] for i in extra}
        miss=set(filter(None,p['missing'].split('|')))
        players.append(dict(id=pid,rating_id=rid,name=p['name'],role=p['position'],club=p['club'],status=p['status'],
                            previous=' | '.join(sorted({i['observedLeague'] for i in hist[pid]})),previous_gp25=int(p['gp25'] or 0),
                            prior_speed='KHL' if skill.get((rid,'speed'))=='A' else None,
                            added=' | '.join(sorted(added)),direct=' | '.join(sorted({i['skill'] for i in extra if i['kind']=='direct'})),
                            added_leagues=' | '.join(sorted({i['league'] for i in extra})),rows=len(extra),
                            vhl_rows=sum(i['league']=='VHL' for i in extra),
                            matches=len({i['game'] for i in extra if i['game'] and i['stage']=='PO'}),
                            check='Сверить личность' if pid in EXCLUDE else 'Найти первичный источник' if not extra else
                                'Проверить окно и роли' if any(i['kind']!='context' for i in extra) else 'Только контекст',
                            absent=' | '.join(sorted(miss-added)),missing_vhl='g_stick_attempts | g_behind_net' if p['position']=='G' else 'speed | acceleration | agility'))
    metrics=[]
    for sk in sorted({s for rid,s in skill if rid in profiles}):
        f=[r for r in facts if r['skill']==sk]
        metrics.append(dict(skill=sk,rows=len(f),people=len({r['rating_id'] for r in f}),
                            vhl_people=len({r['rating_id'] for r in f if r['league']=='VHL'}),
                            direct=len({r['rating_id'] for r in f if r['kind']=='direct'}),
                            proxy=len({r['rating_id'] for r in f if r['kind']=='proxy'}),
                            context=len({r['rating_id'] for r in f if r['kind']=='context'}),
                            previous_E=len({r['rating_id'] for r in f if r['base_grade']=='E'})))
    assert len(metrics)==48
    assert len(rechecks)==5529 and all(i['id_ok'] for i in rechecks)
    assert sum(i['action']=='goal' for i in events_out)==sum(g['goals'] for g in games)
    assert all(0<=i['value']<=i['denominator'] for i in facts if i['denominator'])
    assert all(i['role']=='G' or i['wins']<=i['draws'] for i in allrows)
    assert {i['game'] for i in games if i['stage']=='REG'}==set(known_dates)
    for name_,data in [('SpeedPrior',speed),('Sources',source_index(facts)),('Rechecks',rechecks),('Games',games),('Box',allrows),('Events',events_out),('Seasons',season_rows),('Checks',checks),
                       ('Players',players),('Skills',metrics),('Facts',facts)]:
        save(name_,data)
    paths=sorted(CACHE.glob('*.txt'))+[CACHE/'overseas.tsv',SNAP,HOME/'Research-G3/players.csv',V5/'Profiles51.jsonl',V5/'Evidence.jsonl']
    paths.extend([V4/f'{i}.csv' for i in ('RuSeasons','RuSchool','RuBelarus','RuExtra')])
    paths.extend(sorted(V3.glob('*.tsv')))
    paths.extend(sorted(V3.glob('proto*.jsonl')))
    for lg in ('MHL','NMHL','VHL'):
        paths.extend(sorted((V4/'ru4input').glob(lg+'*.jsonl')))
    hashes={str(p.relative_to(HOME)):hashlib.sha256(p.read_bytes()).hexdigest() for p in paths}
    (CACHE/'inputs.json').write_text(json.dumps(hashes,ensure_ascii=False,indent=2),encoding='utf-8')
    print(Counter(r['status'] for r in checks))
    print('People',len(grouped),'VHL only',sum(bool(r['vhl_rows']) for r in players),'VHL PO games',sum(bool(r['matches']) for r in players))
    print('By source',Counter(r['source'] for r in facts))
    print('Distinct people by origin',[(q,len({i['rating_id'] for i in facts if i['source']==q})) for q in sorted({r['source'] for r in facts})])


if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true',help='check previous input hashes without writing')
    args=parser.parse_args()
    if args.verify:
        verify(CACHE)
    else:
        run()
