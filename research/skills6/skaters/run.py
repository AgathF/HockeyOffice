"""PlayerSkills v6: Russian skater observations. No training or profile writes."""
from collections import Counter, defaultdict
from pathlib import Path
from statistics import median
import csv
import hashlib
import json
import math
import re

BASE = Path(__file__).resolve().parents[1]
ROOT = BASE.parents[2]
S21 = ROOT / 'Research-PlayerSources-v21/research/player-sources-v21/local'
V21 = S21 / 'tables'
V2 = ROOT / 'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
V3 = ROOT / 'Research-PlayerSkills-v3/research/skills3/local/stage'
V4 = ROOT / 'Research-PlayerSkills-v4/research/skills4/local'
OUT = BASE / 'local/skaters'
OUT.mkdir(exist_ok=True, parents=True)
files = set()
summary = {}
years = (2024, 2025)


def read(name, folder=V21):
    path = folder / (name + '.jsonl')
    files.add(path)
    with path.open(encoding='utf-8-sig') as f:
        yield from map(json.loads, f)


def csvrows(path):
    files.add(path)
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def save(name, table):
    with (OUT / (name + '.jsonl')).open('w', encoding='utf-8', newline='\n') as f:
        for x in table:
            print(json.dumps(x, ensure_ascii=False, allow_nan=False, separators=(',', ':')), file=f)


def percentile(values, p=.9):
    a = sorted(values)
    i = p * (len(a)-1)
    return a[int(i)] + (i-int(i)) * (a[math.ceil(i)]-a[int(i)])


def clean(name):
    return name.replace('ё', 'е').lower().split()[:2]


def sign(x):
    return (x > 0) - (x < 0)


all51 = {x['rating_id']: x for x in read('Profiles51')}
profiles = {r: x for r, x in all51.items() if x['league'] in ('KHL','VHL') and x['position'] != 'G'}
assert len(profiles) == 1278 and sum(r != x['id'] for r, x in profiles.items()) == 13
aliases = {a: r for r, x in profiles.items() for a in (x['id'],r)}
identity = {x['rating_id']: x for x in read('PlayerIdentity', V3) if x['rating_id'] in profiles}
sources = {x['source_id']: x['url'] for x in read('Registry21')}
game = {x['game_id']: x for x in read('GamesKHL', V2)}
stats = list(read('StatsKHL', V2))
raw = {i:x for i,x in enumerate(csvrows(V2.parent / 'g01/player_game_stats.csv'), 2)
       if x['season'] in ('2024/2025','2025/2026') and x['stage_type'] == 'regular'}
assert len(raw) == len(stats) == len({x['row'] for x in stats}) == 65895
for x in stats:
    t = raw[x['row']]
    assert t['game_id'] == x['game_id'] and t['khl_id'] == x['khl_id']
    assert x['date'] == game[x['game_id']]['date'] < '2026-08-01'
    assert x['season'] in years and x['stage'] == 'REG'
    x['away'] = int(t['side'] == 'away')
    x['assists'] = int(t['a'])
extra = {x['khl_id']: x['rating_id'] for x in read('IdentityReview', V2) if x['decision']=='confirmed'}
roster = {x['rating_id']: x for x in read('People21')}
speed = {(x['rating_id'], x['season']): x for x in read('SpeedPanel')}
role = {(x['rating_id'], x['skill'], x['season']): x for x in read('RolePanel')
        if x['rating_id'] in profiles and profiles[x['rating_id']]['league']==x['league']}
props = {(x['rating_id'], x['skill']):x for x in read('Proposals') if x['rating_id'] in profiles}
rows = {r:dict(rating_id=r, name=x['name'], league=x['league'], position=x['position'])
        for r,x in profiles.items()}


def recover():
    dob = defaultdict(set)
    for path in sorted((V4 / 'ru4input').glob('VHL*.jsonl')):
        for x in read(path.stem, path.parent):
            if x.get('dob') and x.get('who') and x.get('id'):
                dob['vhl'+str(x['id'])].add(('-'.join(x['dob'].split('.')[::-1]),tuple(clean(x['who']))))
    history = defaultdict(list)
    for x in csvrows(V4 / 'History.csv'):
        if x['league']=='КХЛ' and x['stage']=='Регулярка' and x['partial']=='0':
            history[x['rating_id'],int(x['season']),x['team']].append(x)
    stints = defaultdict(list)
    known = {(x['rating_id'],x['game']) for x in read('SpeedGames')}
    for x in stats:
        r = 'vhl'+x['khl_id']
        if not x['identity_ok'] and r in profiles and x['khl_id'] not in extra:
            stints[r,x['season'],x['club']].append(x)
    links, selected = [], []
    for key, games in sorted(stints.items()):
        r, y, club = key
        p = profiles[r]
        first = games[0]
        confirmed = len(history[key])==1
        h = history[key][0] if confirmed else {}
        full = tuple(clean(first['name']))
        # Compare scoring only where present. Missing totals cannot stand in for zero.
        check = [dob[r] == {(identity[r]['birth'],full)}, all(tuple(clean(x['name']))==full for x in games),
                 all(x['role']=={'D':'defensemen','F':'forward'}[p['position']] for x in games),
                 confirmed, str(len(games)) == h.get('gp'),
                 not h.get('goals') or str(sum(x['g'] for x in games)) == h.get('goals'),
                 not h.get('assists') or str(sum(x['assists'] for x in games)) == h.get('assists'),
                 not any((r,x['game']) in known for x in games)]
        reasons = ['birth/card','name','position','history','games','goals','assists','repeated']
        why = ', '.join(v for v,ok in zip(reasons,check) if not ok)
        links.append(dict(rating_id=r,season=y,club=club,games=len(games),verified=all(check),
                          card='https://www.vhlru.ru/players/'+r[3:]+'/',history=h.get('source'),
                          has_points=bool(h.get('goals') and h.get('assists')),
                          source_id='PS-G01',url=sources['PS-G01']+'#L'+str(first['row']),hold=why or None))
        if not all(check):
            continue
        for x in games:
            if x['seconds'] <= 0:
                continue
            ok = x['speed_ok'] and x['row']!=71948
            if ok:
                assert 10<=x['topSpeed']<=45 and x['seconds']>=60
            selected.append(dict(rating_id=r,season=y,stage='REG',game=x['game'],date=x['date'],
                                 club=club,observed_league='KHL',league='VHL',position=p['position'],
                                 away=x['away'],seconds=x['seconds'],shifts=x['shifts'],
                                 kmh=x['topSpeed'] if ok else None,blocks=x['blocks'],
                                 attempts=x['attempts'],complete=x['completed'],draws=x['draws'],wins=x['wins'],
                                 source_id='PS-G01',source_row=x['row'],url=sources['PS-G01']+'#L'+str(x['row'])))
    assert len({(x['rating_id'],x['game']) for x in selected})==len(selected)
    save('links',links)
    save('recovered',selected)
    for r in sorted({x['rating_id'] for x in selected}):
        rr = [x for x in selected if x['rating_id']==r]
        rows[r]['prior_khl_games'] = len(rr)
        rows[r]['prior_khl_tracking'] = sum(x['kmh'] is not None for x in rr)
        rows[r]['prior_khl_url'] = rr[0]['url']
        rows[r]['prior_khl_source'] = 'PS-G01'
        for y in years:
            v = [x['kmh'] for x in rr if x['season']==y and x['kmh'] is not None]
            rows[r]['prior_khl_n'+str(y)] = len(v)
            rows[r]['prior_khl_p90_'+str(y)] = percentile(v) if len(v)>=10 else None
    ids = {x['rating_id'] for x in selected if x['kmh'] is not None}
    old = {r for r,y in speed}
    summary['cross_link'] = dict(reviewed=len(links),verified=sum(x['verified'] for x in links),
                                 rows=len(selected),players=len({x['rating_id'] for x in selected}),
                                 peaks=sum(x['kmh'] is not None for x in selected),
                                 peak_players=len(ids),first_speed_panel=len(ids-old),
                                 previously_without_new_signal=sum(not (roster[r]['old_signal'] or roster[r]['added']) for r in ids),
                                 long_seasons=sum(sum(x['rating_id']==r and x['season']==y and x['kmh'] is not None
                                                      for x in selected)>=30 for r in ids for y in years))
    return selected


def speed_splits():
    by = defaultdict(list)
    for x in read('SpeedGames'):
        assert x['date']<'2026-08-01' and x['season'] in years and x['source_row']!=71948
        by[x['rating_id'],x['season'],x['away']].append(x)
    window = {}
    dist = defaultdict(list)
    for (r,y), t in sorted(speed.items()):
        if r not in profiles:
            continue
        subsets = [by[r,y,a] for a in range(2)]
        assert t['games']==len(subsets[0])+len(subsets[1])
        for a,v in enumerate(subsets):
            if not v:
                continue
            d = dict(rating_id=r, position=profiles[r]['position'], season=y, away=a, games=len(v),
                     arenas=len({x['arena'] for x in v}), seconds=sum(x['seconds'] for x in v),
                     p90=percentile(x['kmh'] for x in v), adjusted=percentile(x['adjusted'] for x in v),
                     games_over32=sum(x['kmh']>32 for x in v), source_id='PS-G01',url=v[0]['url'])
            d['eligible'] = bool(d['games']>=12 and t['games']>=30 and t['arenas']>=6
                                 and d['seconds']>=480*d['games'])
            if d['eligible']:
                dist[y,d['position'],a].append(d['adjusted'])
            window[r,y,a]=d
    for (r,y,a), d in window.items():
        ref = dist[y,d['position'],a]
        d['center']=median(ref)
        d['n_ref']=len(ref)
        d['diff']=d['adjusted']-d['center']
    save('splits',window.values())
    audit = []
    for r, p in profiles.items():
        prop = props.get((r,'speed'))
        a = speed.get((r,2025))
        b = speed.get((r,2024))
        n = a['games'] if a else 0
        k = b['games'] if b and b['games']>=30 and b['arenas']>=6 else 0
        v = (n*a['adjusted_p90']+(.5*k*b['adjusted_p90'] if k else 0))/(n+.5*k) if n else None
        w = (n+.5*k)/(n+.5*k+30)
        ds=[window[r,y,z] for y in years for z in range(2) if (r,y,z) in window]
        why = 'Нет замеров КХЛ в текущем сезоне'
        s=0
        if n:
            why = 'Не подстановка E КХЛ или нет основания'
        if prop:
            assert p['league']=='KHL'
            assert abs(v-prop['value']) < .000006 and n+k==prop['denominator']
            uncapped = (75+12.8*(v-34)/1.5-int(p['speed']))*w
            eligible = (n>=30 and a['arenas']>=6 and a['seconds']>=480*n
                        and (not k or abs(a['adjusted_p90']-b['adjusted_p90'])<=2.5))
            limited = max(-12,min(12,uncapped)) if eligible else 0
            assert abs(limited-prop['proposal']) < .000001
            audit.append(dict(rating_id=r,kmh=v,weight=w,eligible=eligible,uncapped21=uncapped,
                              proposal21=limited,clipped21=eligible and abs(uncapped)>12))
            if not eligible or len(ds)<4 or not all(t['eligible'] for t in ds):
                why = 'Не хватает двух полных сезонов с разделением на домашние и гостевые игры или конфликт сезонов'
            else:
                # The old scale only vetoes incompatible direction, never sets the update size.
                s = sign(limited) if abs(limited)>=1 else 0
                diffs = [t['diff'] for t in ds]
                if not s or min(s*d for d in diffs)<0.5:
                    s=0
                    why = 'Нет согласованного отрыва от медиан амплуа во всех четырёх срезах или нет согласия со знаком v2.1'
                else:
                    why = ('P90 КХЛ дома и в гостях за два сезона. Разности с медианами амплуа '
                           + ', '.join(f'{d:+.2f}' for d in diffs)+' км/ч. Проверен знак v2.1, абсолютная шкала условна.')
        rows[r].update(speed_sign=s,speed_reason=why,speed_source='PS-G01' if n else None,
                       speed_url=a['url'] if a else None,speed_n=n+k if n else None,speed_value=v,
                       speed_current_games=n or None,speed_prior_games=k or None,
                       speed_qualified_splits=sum(d['eligible'] for d in ds))
    save('scale21',audit)
    old = [x['delta'] for x in read('Edits') if x['skill']=='speed']
    summary['speed'] = dict(proposals=len(audit), lower=sum(x['uncapped21'] < -12 and x['eligible'] for x in audit),
                            upper=sum(x['uncapped21'] > 12 and x['eligible'] for x in audit),
                            integer_lower=old.count(-12),integer_upper=old.count(12),
                            splits=len(window),eligible=sum(x['eligible'] for x in window.values()),
                            supported=dict(Counter(x['speed_sign'] for x in rows.values())))
    assert (summary['speed']['lower'],summary['speed']['upper'])==(26,7)


def context():
    # Text summaries run in reverse order. Keep the final scoreline only.
    pbp=S21 / 'khl/g11.csv'
    files.add(pbp)
    totals={}
    with pbp.open(encoding='utf-8-sig',newline='') as f:
        for i,x in enumerate(csv.reader(f),16957):
            if not x[-1].startswith('Статистика матча:') or x[0] in totals:
                continue
            m=re.search(r'Броски: (\d+)-(\d+).*Блокированные броски: (\d+)-(\d+)',x[-1])
            assert m and x[4]=='regular' and x[0] in game and game[x[0]]['season']==int(x[1][:4])
            totals[x[0]]=(*map(int,m.groups()),i)
    assert totals.keys()==game.keys()
    check = Counter()
    for x in stats:
        if x['role']!='goaltender':
            check[x['game_id'],x['away']]+=x['blocks']
    valid={k for k,t in totals.items() if all(check[k,i]==t[2+i] for i in range(2))}
    summary['game_context'] = dict(games=len(totals),block_check_both=len(valid))
    return {k:t for k,t in totals.items() if k in valid}


def action_splits():
    totals=context()
    # use exact match time when available, never add season totals to box scores
    records=defaultdict(list)
    for x in stats:
        r=extra.get(x['khl_id'],x['rating_id'] if x['identity_ok'] else None)
        if r not in profiles or not x['seconds'] or x['role']=='goaltender':
            continue
        if profiles[r]['position']!={'defensemen':'D','forward':'F'}[x['role']]:
            continue
        t=totals.get(x['game_id'])
        records[r,'KHL',x['season']].append(dict(date=x['date'], game=x['game'], seconds=x['seconds'],
           club=x['club'],blocks=x['blocks'],attempts=x['attempts'],complete=x['completed'],
           draws=x['draws'],wins=x['wins'],away=x['away'],opp=t[1-x['away']] if t else None,
           source_id='PS-G01',url=sources['PS-G01']+'#L'+str(x['row']),
           context_url=sources['PS-G11']+'#L'+str(t[-1]) if t else None))
    vclub={(x['rating_id'],str(x['game'])):x['club'] for x in read('VHLRechecks',V2) if x['id_ok'] and not x['diff']}
    def canonical(v):
        return {'Нефтяник Ал':'Нефтяник','Сокол Кр':'Сокол','ХК Кристалл С':'Кристалл',
                'Металлург Нк':'Металлург'}.get(v,v)
    for x in read('PlayerGameStats',V3):
        if x['observedLeague']!='VHL' or x.get('role')=='G' or not x.get('seconds'):
            continue
        r=aliases.get(x['id'])
        if r is None or x.get('role',profiles[r]['position'])!=profiles[r]['position']:
            continue
        assert x['stage']=='RS' and x['season']==2025 and x['date']<'2026-08-01'
        c=canonical(x.get('team') or vclub.get((r,x['game'])))
        records[r,'VHL',2025].append(dict(date=x['date'],game=x['game'],club=c,seconds=x['seconds'],
           blocks=x['blocks'],attempts=None,complete=None,draws=x['draws'],wins=x['drawsWon'],
           away=None,opp=None,source_id='PS-V2' if 'online.vhlru.ru' in x['source'] else 'PS-V6',
           url=x['source'],context_url=None))
    # A season table may combine multiple clubs under the final one.
    cards=defaultdict(set)
    cardurl={}
    for x in csvrows(V4 / 'RuSeasons.csv'):
        if (x['observedLeague']=='VHL' and x['stage']=='REG' and x['season'] in ('2024','2025')
            and x['id'] in aliases and int(x['gp'] or 0)>0):
            k=(aliases[x['id']],int(x['season']))
            cards[k].add(canonical(x['team']))
            cardurl[k]=x['source']
    parts={}
    for (r,lg,y),v in sorted(records.items()):
        assert len({x['game'] for x in v})==len(v)
        v.sort(key=lambda t:(t['date'],t['game']))
        for j in range(2):
            sub = ([x for x in v if x['away']==j] if lg=='KHL' else v[:len(v)//2] if not j else v[len(v)//2:])
            if not sub:
                continue
            team=sorted({x['club'] for x in sub if x['club']})
            sec=sum(x['seconds'] for x in sub)
            blocks=sum(x['blocks'] for x in sub)
            passing=[x for x in sub if x['attempts'] is not None and x['complete'] is not None]
            attempts=sum(x['attempts'] for x in passing)
            complete=sum(x['complete'] for x in passing)
            draws=sum(x['draws'] or 0 for x in sub)
            wins=sum(x['wins'] or 0 for x in sub)
            usable=[x for x in sub if x['opp'] is not None]
            # Opposing attempts during the full game are contextual, not individual exposure.
            ctx_seconds=sum(x['seconds'] for x in usable)
            exposure=sum(x['opp']*x['seconds'] for x in usable)
            weighted=exposure/ctx_seconds if ctx_seconds else None
            b_context=sum(x['blocks'] for x in usable)
            assert 0<=wins<=draws and 0<=complete<=attempts
            parts[r,lg,y,j]=dict(rating_id=r,league=lg,position=profiles[r]['position'],season=y,
              part=(('home','away') if lg=='KHL' else ('early','late'))[j],games=len(sub),
              start=sub[0]['date'],end=sub[-1]['date'],clubs='|'.join(team),club_missing=sum(not x['club'] for x in sub),
              shots_against_game=weighted,context_games=len(usable),context_seconds=ctx_seconds or None,
              context_blocks=b_context if usable else None,context_scaled=3600*60*b_context/exposure if exposure else None,
              seconds=sec,blocks=blocks,blocks60=3600*blocks/sec,pass_games=len(passing) if lg=='KHL' else None,
              attempts=attempts if passing else None,complete=complete if passing else None,
              pass_pct=100*complete/attempts if attempts else None,draws=draws,wins=wins,
              source_id=' '.join(sorted({x['source_id'] for x in sub})),url=sub[0]['url'],
              context_url=usable[0]['context_url'] if usable else None,
              verified_clubs='|'.join(sorted(cards[r,y])) if lg=='VHL' else None,
              card_url=cardurl.get((r,y)) if lg=='VHL' else None)
    med=defaultdict(list)
    for (r,lg,y,j),z in parts.items():
        for metric,den,n in [('blocks60','seconds',5400),('context_scaled','context_seconds',5400),('pass_pct','attempts',200)]:
            if (z[den] or 0)>=n and z[metric] is not None:
                med[lg,y,z['position'],j,metric].append(z[metric])
    for (r,lg,y,j),z in parts.items():
        for metric in ('blocks60','context_scaled','pass_pct'):
            a=med[lg,y,z['position'],j,metric]
            z[metric+'_median']=median(a) if a else None
    save('actions',parts.values())
    summary['parts'] = dict(Counter(x['league'] for x in parts.values()))
    summary['games'] = dict(Counter({lg:sum(len(v) for (_,l,_),v in records.items() if l==lg) for lg in ('KHL','VHL')}))
    summary['vhl_multi'] = 0
    for r,p in profiles.items():
        lg=p['league']
        for skill in ('shot_block','passing'):
            prop=props.get((r,skill))
            is_pass=skill=='passing'
            s=0
            why='Нет двух сопоставимых окон v2.1'
            t=[parts.get((r,lg,y,j)) for y in (years if lg=='KHL' else [2025]) for j in range(2)]
            if prop:
                a,b=(role[r,skill,y] for y in years)
                s=sign(prop['proposal'])
                why='Нет устойчивого отличия от клуба и амплуа в v2.1'
                def test(z,metric,den,n):
                    return (z[den] or 0)>=n and z[metric] is not None and s*(z[metric]-z[metric+'_median'])>0
                if s and not all(t):
                    s=0
                    why='Нет всех интервалов'
                if s and lg=='VHL':
                    assert not is_pass
                    clubs={x['club'] for x in records[r,lg,2025] if x['club']} | cards[r,2025]
                    if clubs!={b['club']} or cards[r,2024]!={a['club']}:
                        s=0
                        why='Разные клубы в сезонной строке ВХЛ или нет подтверждения клуба'
                        summary['vhl_multi']+=1
                    elif (sum(x['club_missing'] for x in t)>0 or
                          sum(x['blocks'] for x in t)!=round(b['value']*b['exposure']/3600) or
                          abs(sum(x['seconds'] for x in t)-b['exposure'])>sum(x['games'] for x in t)):
                        s=0
                        why='Неполная сверка матчей, клубов и итогов сезона ВХЛ'
                if s:
                    metric,den,n=('pass_pct','attempts',200) if is_pass else ('blocks60','seconds',5400)
                    if not all(test(z,metric,den,n) for z in t):
                        s=0
                        why='Объём или направление не подтверждены во всех частях'
                    elif lg=='KHL' and not is_pass and not all(test(z,'context_scaled','context_seconds',5400) for z in t):
                        s=0
                        why='Не подтверждено с учётом объёма бросков соперника'
                    else:
                        label='дома и на выезде в двух сезонах' if lg=='KHL' else 'в обеих половинах личных игр 2025/26'
                        why=f'Два сезона относительно клуба и амплуа. Подтверждено {label}. '
                        why+=('Нет сложности передач.' if is_pass else
                              'Учтено давление по командным броскам за матч, индивидуальные возможности неизвестны.' if lg=='KHL'
                              else 'Проверены клубы и суммы блоков, все угрозы неизвестны.')
            src=('PS-G01' if is_pass else 'PS-G01 PS-G11') if lg=='KHL' else 'PS-V6 PS-V2'
            rows[r].update({skill+'_sign':s,skill+'_reason':why,skill+'_source':src if prop else None,
                            skill+'_url':prop['url'] if prop else None,skill+'_n':prop['denominator'] if prop else None,
                            skill+'_value':prop['value'] if prop else None})
    for lg in ('KHL','VHL'):
        for skill in ('shot_block','passing'):
            summary[lg+'_'+skill]=dict(Counter(x[skill+'_sign'] for x in rows.values() if x['league']==lg))



def external():
    src=Path(__file__).with_name('sources.csv')
    files.add(src)
    new={}
    with src.open(encoding='utf-8-sig') as f:
        for x in csv.DictReader(f,delimiter=';'):
            assert None not in x and x['url'] not in sources.values() and x['source_id'] not in sources
            new[x['source_id']]=x['url']
    urls={**sources,**new}
    path=OUT / 'observations.csv'
    files.add(path)
    with path.open(encoding='utf-8-sig') as f:
        obs=list(csv.DictReader(f,delimiter=';'))
    result=[]
    vhl=defaultdict(list)
    for i,x in enumerate(obs,2):
        r=x['rating_id']
        y=int(x['season'])
        assert y in range(2022,2026) and r in profiles and x['note']
        sid=x['source_id']
        lg='KHL' if x['stage']=='SHOW' else 'NCAA' if x['stage']=='ALL' else 'VHL'
        g=int(x['games']) if x['games'] else None
        def add(skill,kind,metric,value,den=None):
            result.append(dict(rating_id=r,name=profiles[r]['name'],league=profiles[r]['league'],
               observed_league=lg,season=y,stage=x['stage'],club=x['team'],games=g,skill=skill,
               kind=kind,metric=metric,value=value,denominator=den,
               source_id=sid,url=urls[sid],row=i,reason=x['note'],applied=False))
        if lg=='KHL':
            assert x['team'] in speed[r,y]['clubs']
            tag=x['special']
            sk={'lap_s':'speed','shot_kmh':'long_shot','six_stations_s':'passing'}[tag]
            add(sk,'context' if tag=='six_stations_s' else 'proxy',tag,float(x['value']),1)
            continue
        if lg=='VHL':
            vhl[r,y,x['stage']].append(x)
        hold=lg=='NCAA' and y==2024
        if x['blocks']:
            add('shot_block','context' if hold else 'direct','blocks',int(x['blocks']),None if hold else g)
        if x['draws']:
            assert 0<=int(x['wins'])<=int(x['draws'])
            add('faceoff','context' if hold else 'direct','faceoffs_won',int(x['wins']),int(x['draws']))
        if x['attempts']:
            add('finishing','context' if hold else 'proxy','goals_per_attempt',int(x['goals']),int(x['attempts']))
        elif x['shots'] and int(x['shots']) and x['goals']:
            add('finishing','proxy','goals_per_sog',int(x['goals']),int(x['shots']))
    seasons=list(read('VHLSeasons',V2))
    names={'sim100143':'Савельев Алексей','sim100247':'Храпов Фёдор','sim100239':'Костенко Дмитрий',
           'vhl22293':'Мальцев Артём С.','vhl31118':'Шаборшин Глеб'}
    for (r,y,s),v in vhl.items():
        if y==2023 and s=='PO':
            continue
        q,=[x for x in seasons if x['player']==names[r] and x['year']==y and x['stage']==s]
        assert q['role']==profiles[r]['position']
        for k in ('games','shots','blocks','draws','wins'):
            if any(z[k] for z in v):
                assert sum(int(z[k] or 0) for z in v)==q[k],(r,y,s,k)
    save('external',result)
    summary['external'] = dict(records=len(result),players=len({x['rating_id'] for x in result}),
                               new_cards=len(new),sense=dict(Counter(x['kind'] for x in result)))


def main():
    recover()
    speed_splits()
    action_splits()
    external()
    keys = sorted(set().union(*(z.keys() for z in rows.values())))
    save('players', ({k:z.get(k) for k in keys} for z in rows.values()))
    inputs={p.relative_to(ROOT).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(files)}
    (OUT/'inputs.json').write_text(json.dumps(inputs,ensure_ascii=False,indent=2),encoding='utf-8')
    (OUT/'summary.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
    print(summary)


if __name__=='__main__':
    main()
