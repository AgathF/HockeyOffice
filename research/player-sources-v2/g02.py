"""PlayerSources v2 — G02. Import only season context, never a rating or game event."""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import re
import urllib.request
from collections import Counter, defaultdict
from difflib import SequenceMatcher
from pathlib import Path
from statistics import median

HERE = Path(__file__).resolve().parent
KHL = HERE.parents[2]
CACHE = HERE / 'local/g02'
OUT = HERE / 'local/tables'
EVIDENCE = KHL / 'Research-KHL-Evidence-v1/research/khl-evidence/local/tables'
V4 = KHL / 'Research-PlayerSkills-v4/research/skills4/local/stage4'
V5 = KHL / 'Research-PlayerSkills-v5/research/skills5/local'
SHA = '60699481eae9cddece3320e525e5dc1f847d8045'
SHA256 = 'bda5ee19f553bb785c5be9e59f22164e5dc4650171956ac1d82b3441ff2fd8a9'
REPO = 'valentin-shepelev/khl-player-segmentation'
URL = f'https://raw.githubusercontent.com/{REPO}/{SHA}/KHL%20Player%20Stats.csv'
BLOB = f'https://github.com/{REPO}/blob/{SHA}/KHL%20Player%20Stats.csv'
TEAMS = dict(line.split(':') for line in (
    'Автомобилист:AVT', 'Авангард:AVG', 'Северсталь:SEV', 'Динамо М:DYN', 'Динамо Москва:DYN',
    'Динамо Мн:DMN', 'Динамо Минск:DMN', 'Динамо Р:DRG', 'Ак Барс:AKB', 'Амур:AMR',
    'Адмирал:ADM', 'Барыс:BAR', 'Лада:LAD', 'Локомотив:LOK', 'Спартак:SPR', 'СКА:SKA',
    'ЦСКА:CSK', 'ХК Сочи:SCH', 'Сочи:SCH', 'Трактор:TRK', 'Нефтехимик:NKH',
    'Металлург Мг:MMG', 'Металлург:MMG', 'Металлург Магнитогорск:MMG', 'Витязь:VIT',
    'Торпедо:TOR', 'Сибирь:SIB', 'Салават Юлаев:SAL', 'Куньлунь Ред Стар:SHD',
    'Шанхайские Драконы:SHD', 'Шанхай Дрэгонс:SHD', 'Йокерит:JOK'))
NAMES = {code:name for name,code in reversed(list(TEAMS.items()))}
CLOCKS = {'toi':'TOI/G', 'ev':'TIE/G', 'pp':'TIPP/G', 'pk':'TISH/G'}
SHIFT = {'toi':'SFT/G', 'ev':'SFTE/G', 'pp':'SFTPP/G', 'pk':'SFTSH/G'}
METRICS = {'blocks':'BLS','draws':'FO','drawsWon':'FOW','takeaways':'TkA','intercepts':'P.Intc',
           'shots':'SOG','goals':'G','assists':'Assists','hits':'HITS','gp':'GP'}
SKILLS = {'blocks':'shot_block','takeaways':'stick_check','draws':'faceoff','drawsWon':'faceoff',
          'intercepts':'hockey_sense','hits':'strength','shots':'finishing'}
INPUTS = {}


def verify(path, expected=None):
    value = hashlib.sha256(path.read_bytes()).hexdigest()
    if expected and expected != value:
        raise ValueError(f'Unpinned input {path.name} {value}')
    INPUTS[path.relative_to(KHL).as_posix()] = value


def input_csv(offline):
    CACHE.mkdir(parents=True, exist_ok=True)
    path = CACHE / 'KHL Player Stats.csv'
    if not path.exists():
        if offline:
            raise FileNotFoundError(path)
        # One public, immutable file. No KHL crawling, no credentials.
        with urllib.request.urlopen(URL, timeout=60) as stream:
            raw = stream.read()
        if hashlib.sha256(raw).hexdigest() != SHA256:
            raise ValueError('G02 remote artifact changed')
        tmp = path.with_suffix('.partial')
        tmp.write_bytes(raw)
        tmp.replace(path)
    verify(path, SHA256)
    with path.open(encoding='utf-8-sig', newline='') as stream:
        return list(csv.DictReader(stream))


def load(root, name):
    path = root / (name+'.jsonl')
    verify(path)
    with path.open(encoding='utf-8-sig') as source:
        for index, row in enumerate(source, 1):
            yield index, json.loads(row)


def save(name, rows):
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / ('G02'+name+'.jsonl')
    tmp = path.with_suffix('.partial')
    assert rows and all(list(row) == list(rows[0]) for row in rows)
    with tmp.open('w', encoding='utf-8', newline='\n') as stream:
        for row in rows:
            stream.write(json.dumps(row, ensure_ascii=False, allow_nan=False, separators=(',',':'))+'\n')
    tmp.replace(path)
    print(path.stem, len(rows))


def clock(raw, numeric):
    m,s,*tail = map(int, raw.split(':'))
    # The 12 TOI cells such as 25:31:00 have a numeric companion of 25.51666667.
    assert 0 <= s < 60 and (not tail or tail == [0])
    assert abs(60*m + s - 60*float(numeric)) < 0.0001
    return 60*m + s


def normalize(row, line):
    assert line == int(row['']) + 2
    assert row['Season'] in ('20/21','21/22','22/23','23/24','24/25','25/26')
    season = 2000 + int(row['Season'][:2])
    team = row['Team']
    numbers = {field:int(row[key]) if row[key] else None for field,key in METRICS.items()}
    for field in ('L','SP'):
        numbers[{'L':'pass_attempts','SP':'pass_complete'}[field]] = int(row[field]) if row[field] else None
    assert all(v is None or v >= 0 for v in numbers.values())
    assert numbers['goals'] + numbers['assists'] == int(row['PTS'])
    for a,b,raw,eps in [('drawsWon','draws','%FO',0.051),('pass_complete','pass_attempts','%SP',0.0051)]:
        assert (numbers[a] is None) == (numbers[b] is None)
        if numbers[b] is not None:
            assert numbers[a] <= numbers[b]
        if numbers[b]:
            assert abs(100*numbers[a]/numbers[b]-float(row[raw])) < eps
    times = {key+'_s_g':clock(row[field],row[field+'_min' if key!='toi' else 'TOI/GP min'])
             for key,field in CLOCKS.items()}
    shifts = {key+'_shifts_g':float(row[field]) if row[field] != '' else None for key,field in SHIFT.items()}
    delta = times['toi_s_g'] - sum(times[k+'_s_g'] for k in ('ev','pp','pk'))
    return dict(source='G02', source_row=line, source_index=int(row['']), url=BLOB+f'#L{line}',
                player_raw=row['Player'], jersey=int(row['Number']), position=row['Position'],
                observed_league='KHL', season=season, partial=int(season==2025), stage='REG_inferred',
                club_code=team, club='Шанхайские Драконы' if team=='SHD' and season==2025 else NAMES[team],
                **numbers, **times, **shifts, toi_delta_s=delta, extra_clock=int(row['TOI/G'].count(':')==2))


def seasons():
    """Comparable REG records from distinct tables are parallel checks, never additive."""
    profiles = defaultdict(list)
    aliases = {}
    for _,p in load(V5,'Profiles51'):
        aliases[p['id']] = p['rating_id']
        if p['position'] != 'G' and (p['league'] != 'NHL' or p['status'] in {'regular','bench','reserve'}):
            profiles[p['rating_id']].append(p)
    by_feed = defaultdict(list)
    for root, table in [(EVIDENCE,'History'),(EVIDENCE,'SeasonDetails'),(V4,'RuSeasons')]:
        for i,r in load(root, table):
            if r.get('observedLeague',r.get('league','KHL')) != 'KHL' or r['stage'] != 'REG':
                continue
            if r['partial'] or r['season'] not in range(2020,2026):
                continue
            if table=='RuSeasons' and r['season'] >= 2022:
                continue
            rid = r.get('rating_id') or aliases[r['id']]
            if rid not in profiles:
                continue
            feed = table + ('.'+r['feed'] if table=='SeasonDetails' else '')
            group = r.get('source_id') or r.get('id') or rid
            by_feed[rid,r['season'],feed,group].append((i,r))
    index = defaultdict(list)
    for (rid,year,feed,_),rows in sorted(by_feed.items()):
        teams = {TEAMS[club] for _,r in rows for club in (r.get('team') or r.get('club') or '').split(' / ') if club}
        if not teams:
            continue
        def total(k):
            values = [r.get(k) for _,r in rows]
            if None not in values:
                return sum(values)
            stage = {r.get('stage_'+k) for _,r in rows if r.get('stage_'+k) is not None}
            return next(iter(stage)) if len(stage)==1 else None
        values = {k:total(k) for k in [*METRICS,'seconds']}
        if not values['gp']:
            continue
        ref = dict(rid=rid, ref_table=feed, ref_lines='|'.join(str(i) for i,_ in rows),
                   ref_url=' | '.join(dict.fromkeys(r.get('source') or r['url'] for _,r in rows)),
                   teams='|'.join(sorted(teams)), **values)
        for team in teams:
            for pos in {p['position'] for p in profiles[rid]}:
                index[year,team,pos].append(ref)
    return profiles,index


def matches(r, refs):
    # Only complete windows create numerical anchors. More than one rating_id means ambiguity.
    candidates = defaultdict(list)
    for ref in refs:
        if not all(r[k]==ref[k] for k in ('gp','goals','assists')):
            continue
        if ref['shots'] is not None and ref['shots'] != r['shots']:
            continue
        if ref['seconds'] is not None and abs(ref['seconds']/r['gp'] - r['toi_s_g'])>1.01:
            continue
        if ref['seconds'] is not None or (ref['shots'] is not None and r['shots']>=5 and r['gp']>=8):
            candidates[ref['rid']].append(ref)
    return candidates


from functools import lru_cache

RUS = dict(zip("абвгдеёжзийклмнопрстуфхцчшщъыьэюя",
               "a b v g d e yo zh z i y k l m n o p r s t u f kh ts ch sh shch ' y ' e yu ya".split()))

@lru_cache(None)
def spelling(word):
    s = ''.join(RUS.get(c,c) for c in word.casefold())
    s = s.replace('x','ks').replace('ye','e').replace('iy','y').replace('ei','ey').replace('ai','ay')
    s = re.sub('[^a-z]', '', s)
    return s


@lru_cache(None)
def similarity(ru,latin):
    first,*_,last = ru.split()
    last_en,first_en,*_ = latin.split()
    def sim(a,b):
        return SequenceMatcher(None, spelling(a), spelling(b)).ratio()
    return sim(first,first_en),sim(last,last_en)


# Rare written forms observed and manually checked against complete statistical signatures.
SPELLINGS = {
    'Брэйди Лайл':'Lyle Brady', 'Девин Броссо':'Brosseau Devin', 'Джек Родуолд':'Rodewald Jack',
    'Джесси Блэкер':'Blacker Jesse', 'Джошуа Брук':'Brook Joshua', 'Джошуа Ливо':'Leivo Joshua',
    'Дин Стюарт':'Stewart Dean', 'Кристофер Тирни':'Tierney Christopher', 'Логан Дэй':'Day Logan',
    'Майкл Маклауд':'McLeod Michael', 'Тревор Мерфи':'Murphy Trevor',
    'Александр Черный':'Chyornyi Alexander',
}


def same_name(ru,latin,strong=True):
    if SPELLINGS.get(ru)==latin:
        return True
    f,l = similarity(ru,latin)
    return (f>=0.84 and l>=0.84) if strong else (f>=0.7 and l>=0.75)


def g01():
    """Re-aggregate for overlap control. G01 and G02 may report revisions of one event."""
    import openpyxl
    from datetime import datetime, timezone, timedelta
    cc = KHL / 'Research/CommunitySources-v1/HockeyOffice-CommunitySources-v1.xlsx'
    verify(cc, '3cc1c731896687a8105d8357d0c966de9bd5c5542da555a6a184b6df0dca9475')
    wb = openpyxl.load_workbook(cc, read_only=True, data_only=True)
    links = {}
    confirmed = {}
    for _,ident in load(OUT,'IdentityKHL'):
        if ident['confirmed']:
            confirmed[ident['khl_id']] = ident['rating_id']
    for i, cells in enumerate(wb['Игроки'].values,1):
        if i>=5 and cells[10] and str(cells[10]) in confirmed:
            assert str(cells[10]) not in links
            assert cells[11] == confirmed[str(cells[10])]
            links[str(cells[10])] = (cells[11],i)
    wb.close()
    for kid, rid in confirmed.items():
        links.setdefault(kid,(rid,None))
    g = HERE / 'local/g01/games.csv'
    p = HERE / 'local/g01/player_game_stats.csv'
    verify(g, '1e76b9d8b361e2e89be8ef4b9a51ffe6b2598d2522ea17e69b5cc5df5a3382de')
    verify(p, 'f2c910eea0f65598d09f9efc4a903dde45af56d7ebd85cc90a9cb0f8af5f2e87')
    with g.open(encoding='utf-8-sig',newline='') as f:
        games = {r['game_id']:r for r in csv.DictReader(f) if r['season'] in ('2024/2025','2025/2026')
                 and r['stage_type']=='regular' and r['state']=='finished'}
    days = {k:datetime.fromisoformat(r['start_at_utc']).astimezone(timezone(timedelta(hours=3))).date().isoformat()
            for k,r in games.items()}
    assert max(days.values())<'2026-08-01'
    cols = {'goals':'goals','g':'g_other','a':'assists','shots':'shots','fo':'draws','fow':'drawsWon',
            'bls':'blocks','hits':'hits','allPasses':'pass_attempts','successfulPasses':'pass_complete'}
    groups = defaultdict(list)
    by_day = defaultdict(Counter)
    TEAMS.update({'Драконы':'SHD'})
    with p.open(encoding='utf-8-sig',newline='') as f:
        for i,r in enumerate(csv.DictReader(f),2):
            game = games.get(r['game_id'])
            if not game or r['role']=='goaltender':
                continue
            assert game['stage_id']==r['stage_id'] and game['season']==r['season']
            assert r['team_name']==game[r['side']+'_team']
            assert r['khl_id'] and r['role'] in ('forward','defensemen')
            day = days[r['game_id']]
            year = int(r['season'][:4])
            row = {key:int(float(r[k])) if r[k] else None for k,key in cols.items()}
            row['seconds'] = round(float(r['toi'])*60)
            row['gp'] = int(row['seconds']>0)
            row['pass_without_toi'] = int(not row['gp'] and bool(row['pass_attempts']))
            by_day[year,day].update({k:v for k,v in row.items() if v is not None})
            groups[year,r['khl_id']].append((day,i,row,r))
    return groups, links, by_day


def window(rows,by_day):
    """Use nearest complete calendar day by shots; this is a proxy for the unknown CSV extraction time."""
    partial = [r for r in rows if r['partial']]
    target = sum(r['shots'] for r in partial)
    cumulative = Counter()
    diffs = {}
    for (year,day),values in sorted(by_day.items()):
        if year!=2025:
            continue
        cumulative.update(values)
        diffs[day] = abs(cumulative['shots'] - target)
    return min(diffs,key=diffs.get)


def compare_index(groups,links,end):
    cross = defaultdict(list)
    for (year,kid),events in groups.items():
        events = sorted(e for e in events if e[0]<=end)
        if not events:
            continue
        assert len({e[3]['game_id'] for e in events})==len(events)
        *_x, last = events[-1]
        ref_name = last['name'].split()
        ref_name = ref_name[1]+' '+ref_name[0]
        rid,line = links.get(kid,(None,None))
        totals = Counter()
        for _,_,values,event in events:
            totals.update({k:v for k,v in values.items() if v is not None})
        for team in {TEAMS[r['team_name']] for _,_,_,r in events}:
            for role in {r['role'] for _,_,_,r in events if TEAMS[r['team_name']]==team}:
                jerseys = {int(float(r['shirt_number'])) for _,_,_,r in events if TEAMS[r['team_name']]==team}
                cross[year,team,'D' if role=='defensemen' else 'F'].append(
                    dict(khl_id=kid, name=ref_name, jerseys=jerseys, rid=rid, cc_line=line, totals=totals,
                         lines='|'.join(str(e[1]) for e in events), last_day=events[-1][0]))
    return cross


def match_g01(r, candidates):
    aligned = []
    for c in candidates:
        v = c['totals']
        if r['jersey'] not in c['jerseys'] or not same_name(c['name'],r['player_raw'],False):
            continue
        if abs(r['gp']-v['gp'])>2 or abs(r['shots']-v['shots'])>2:
            continue
        if r['gp']<=2 and (r['shots']!=v['shots'] or v['gp']!=r['gp']):
            continue
        aligned.append(c)
    return aligned[0] if len(aligned)==1 else None


def role(r):
    # Descriptive exposure only; the season totals never imply an assigned tactical role or skill.
    if r['gp']<10 or abs(r['toi_delta_s'])>2 or not r['toi_s_g']:
        return None
    tags = []
    if r['pp_s_g']>=60:
        tags.append('Большинство')
    if r['pk_s_g']>=60:
        tags.append('Меньшинство')
    if not tags:
        tags.append('Спецбригады менее минуты каждая')
    if r['draws']/r['gp']>=5:
        tags.append('Вбрасывания')
    return ' + '.join(tags)


def process(rows,profiles,index,cross):
    anchors = defaultdict(set)
    direct = {}
    refs = {}
    audits = []
    for r in rows:
        key = r['source_row']
        refset = index[r['season'],r['club_code'],r['position']]
        refs[key] = refset
        if r['partial'] or not r['gp']:
            continue
        candidates = matches(r,refset)
        if len(candidates)==1:
            rid = next(iter(candidates))
            if any(same_name(p['name'],r['player_raw'],False) for p in profiles[rid]):
                direct[key] = rid
                anchors[r['player_raw'],r['position']].add(rid)
    for r in rows:
        key = r['source_row']
        refset = refs[key]
        anchor = anchors[r['player_raw'],r['position']]
        near = defaultdict(list)
        for ref in refset:
            rid = ref['rid']
            if (anchor=={rid} or any(same_name(p['name'],r['player_raw']) for p in profiles[rid])):
                near[rid].append(ref)
        g1 = match_g01(r,cross[r['season'],r['club_code'],r['position']]) if r['gp'] else None
        g1rid = g1['rid'] if g1 and g1['rid'] in profiles else None
        rid = direct.get(key)
        reason = 'season_box' if rid else 'no_link'
        if not r['gp']:
            reason = 'zero_gp'
        elif not rid:
            if len(near)==1:
                cand = next(iter(near))
                same = [z for z in near[cand] if all(z[k]==r[k] for k in ('gp','goals','assists'))]
                if not r['partial'] and same and r['gp']>=5:
                    rid,reason = cand,'season_name_gp_g_a'
                elif r['partial'] and anchor=={cand} and any(z['gp']>=r['gp'] for z in near[cand]):
                    rid,reason = cand,'partial_historical_name'
                else:
                    reason = 'review_season'
            elif near:
                reason = 'ambiguous'
            if g1rid and (not near or g1rid in near) and (not rid or g1rid==rid):
                rid = g1rid
                reason = 'g01_id_club_jersey' if not r['partial'] else 'partial_g01_id_club_jersey'
        if rid and g1rid and rid!=g1rid:
            rid,reason = None,'g01_identity_conflict'
        if rid and not any(same_name(p['name'],r['player_raw'],False) for p in profiles[rid]):
            rid,reason = None,'g01_name_conflict'
        if not rid and r['gp'] and len(near)==1:
            candidate_id = next(iter(near))
        else:
            candidate_id = None
        accepted = profiles[rid] if rid else []
        confirm = [ref for ref in refset if rid and ref['rid']==rid]
        if not r['partial'] and (g1 or confirm):
            r['stage']='REG'
        ok_toi = abs(r['toi_delta_s'])<=2 and r['toi_s_g']>0
        usable = int(bool(rid and not r['partial'] and ok_toi and r['gp'] and r['toi_shifts_g']))
        skills = ['shot_block','endurance']
        if r['takeaways'] is not None:
            skills.append('stick_check')
        if r['draws']:
            skills.append('faceoff')
        if r['pass_attempts']:
            skills.append('passing')
        if r['intercepts'] is not None:
            skills.append('hockey_sense')
        r.update(rating_id=rid, name=accepted[0]['name'] if accepted else None,
                 current_leagues='|'.join(sorted({p['league'] for p in accepted})) or None,
                 profile_ids='|'.join(sorted(p['id'] for p in accepted)) or None,
                 identity=reason, candidate_id=candidate_id, khl_id=g1['khl_id'] if g1 else None,
                 community_row=g1['cc_line'] if g1 and g1['rid']==rid else None,
                 usable=usable, exposure_role=role(r), skill_keys='|'.join(skills) if usable else None,
                 faceoff_pct=round(100*r['drawsWon']/r['draws'],3) if r['draws'] else None,
                 pass_pct=round(100*r['pass_complete']/r['pass_attempts'],3) if r['pass_attempts'] else None,
                 fo_g=round(r['draws']/r['gp'],3) if r['gp'] else None,
                 pp_time_pct=round(100*r['pp_s_g']/r['toi_s_g'],3) if ok_toi else None,
                 pk_time_pct=round(100*r['pk_s_g']/r['toi_s_g'],3) if ok_toi else None)
        if not r['gp']:
            continue
        def audit(source,lines,url,vals,kid,window):
            keys = [k for k in (*METRICS,'pass_attempts','pass_complete') if vals.get(k)!=None and r[k]!=None]
            differences = [k for k in keys if vals[k]!=r[k]]
            extra = {}
            for k in (*METRICS,'pass_attempts','pass_complete'):
                extra[k+'_diff'] = r[k]-vals[k] if k in keys else None
            extra['toi_s_g_diff'] = round(r['toi_s_g']-vals['seconds']/vals['gp'],3) if vals.get('seconds') and vals['gp'] else None
            audits.append(dict(source='G02',source_row=key,rating_id=rid,season=r['season'],khl_id=kid,
                               reference=source,ref_lines=lines,ref_url=url,window=window,compared='|'.join(keys),
                               differences='|'.join(differences) or None,**extra))
        for ref in confirm or near.get(candidate_id,[]):
            audit(ref['ref_table'],ref['ref_lines'],ref['ref_url'],ref,None,
                  'partial_vs_full' if r['partial'] else 'same_season')
        if g1:
            audit('G01',g1['lines'],'https://github.com/MasterDEH/khl-predictor/blob/af5dd47c1d8d698e2f1ac057f796922443495829/data/processed/player_game_stats.csv',
                  g1['totals'],g1['khl_id'],'partial_vs_proxy' if r['partial'] else 'same_season')
    return audits


def trend(rows):
    full = defaultdict(list)
    for r in rows:
        if r['usable'] and r['season']>=2022 and r['gp']>=10:
            full[r['rating_id']].append(r)
    result = []
    for r in rows:
        if r['season']!=2025 or not r['rating_id'] or not r['gp']:
            continue
        old = full[r['rating_id']]
        diff = {}
        for k in ('toi_s_g','ev_s_g','pp_s_g','pk_s_g','fo_g'):
            base = round(median(x[k] for x in old),3) if old else None
            diff[k+'_base'] = base
            diff[k+'_partial'] = r[k]
            diff[k+'_difference'] = round(r[k]-base,3) if base is not None and abs(r['toi_delta_s'])<=2 else None
        result.append(dict(rating_id=r['rating_id'], name=r['name'], current_leagues=r['current_leagues'],
                           source_row=r['source_row'], season=r['season'], partial_gp=r['gp'], club=r['club'],
                           full_rows='|'.join(str(x['source_row']) for x in old) or None,
                           full_seasons='|'.join(str(x['season']) for x in old) or None,
                           full_gp=sum(x['gp'] for x in old), full_windows=len(old),
                           interpretation='short_window_only' if not old else 'compare_only', **diff))
    return result


def summarize(rows,checks,by_day,end):
    summary = []
    for year in range(2020,2026):
        group = [r for r in rows if r['season']==year]
        linked = [r for r in group if r['rating_id']]
        usable = [r for r in group if r['usable']]
        agg = Counter()
        for (y,day),values in by_day.items():
            if year==y and day<=end:
                agg.update(values)
        comparisons = [c for c in checks if c['season']==year and c['reference']=='G01']
        desc = dict(season=year,partial=int(year==2025),source_rows=len(group),max_gp=max(r['gp'] for r in group),
                    zero_gp=sum(not r['gp'] for r in group),no_shifts=sum(r['toi_shifts_g']==None for r in group),
                    time_conflict=sum(abs(r['toi_delta_s'])>2 for r in group),linked=len(linked),usable=len(usable),
                    n_takeaways=sum(r['takeaways'] is not None for r in group),
                    n_intercepts=sum(r['intercepts'] is not None for r in group),
                    g01_comparison_end=end if year==2025 else ('2025-03-23' if year==2024 else None),
                    g01_links=len(comparisons),g01_g=agg.get('g_other'),g01_pass_without_toi=agg.get('pass_without_toi'))
        for league in ('KHL','VHL','NHL'):
            desc[league+'_usable'] = len({r['rating_id'] for r in usable if league in r['current_leagues'].split('|')})
        for k in ('gp','goals','shots','draws','drawsWon','blocks','pass_attempts','pass_complete'):
            desc[k+'_g02'] = sum(r[k] or 0 for r in group)
            desc[k+'_g01'] = agg.get(k)
            desc[k+'_same'] = sum(c[k+'_diff']==0 for c in comparisons) if comparisons else None
        summary.append(desc)
    return summary


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--offline',action='store_true',help='No download even on a cache miss.')
    args = parser.parse_args()
    rows = [normalize(row,i) for i,row in enumerate(input_csv(args.offline),2)]
    assert len(rows)==4498 and len({(r['player_raw'],r['season']) for r in rows})==len(rows)
    profiles,index = seasons()
    groups,links,by_day = g01()
    end = window(rows,by_day)
    cross = compare_index(groups,links,end)
    checks = process(rows,profiles,index,cross)
    linked = [r for r in rows if r['rating_id']]
    assert len(linked)==len({(r['season'],r['rating_id']) for r in linked})
    assert all(not x['partial'] and x['rating_id'] and x['season']<2025 and x['stage']=='REG'
               for x in rows if x['usable'])
    assert all(0<=x['drawsWon']<=x['draws'] and ((x['faceoff_pct'] is None)==(x['draws']==0)) for x in rows)
    # Club season row and the single, separately inspected league protocol are different windows.
    sample = rows[1006]
    assert (sample['rating_id'],sample['season'],sample['gp'],sample['draws'],sample['drawsWon'],
            sample['blocks'],sample['takeaways'],sample['toi_s_g'])==('abrosimov',2024,64,963,469,41,11,979)
    test = [e for day,_,_,e in groups[2024,'30629'] if day=='2025-02-22']
    assert len(test)==1 and tuple(round(float(test[0][k])) for k in ('shirt_number','fo','fow','si'))==(17,12,5,24)
    assert round(float(test[0]['toi'])*60)==1086
    role_trend = trend(rows)
    summary = summarize(rows,checks,by_day,end)
    assert summary[-1]['source_rows']==585 and summary[-1]['max_gp']==16 and summary[-1]['usable']==0
    assert summary[-2]['goals_g01']==summary[-2]['goals_g02']==4205
    save('Seasons',rows)
    save('Checks',checks)
    save('RoleTrend',role_trend)
    save('Coverage',summary)
    print('Linked:', len(linked), 'usable:',sum(r['usable'] for r in rows))
    print(Counter(r['identity'] for r in rows))
    print('Window control only:',end)
    (CACHE/'inputs.json').write_text(json.dumps(INPUTS,indent=2,sort_keys=True),encoding='utf-8')


if __name__=='__main__':
    main()
