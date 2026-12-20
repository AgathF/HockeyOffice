"""G3.4.4. Goaltender evidence only. No weights, fitting, imputation or updates."""
from pathlib import Path
import math, json, csv, hashlib, itertools, statistics
from collections import Counter, defaultdict

BASE=Path(__file__).resolve().parents[1]
ROOT=BASE.parents[2]
T=ROOT/'Research-PlayerSources-v21/research/player-sources-v21/local/tables'
S=ROOT/'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
N=ROOT/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/raw/v2/skills'
V=ROOT/'Research-PlayerSkills-v3/research/skills3/vhl/local'
OUT=BASE/'local/goalies'
OUT.mkdir(exist_ok=True,parents=True)
inputs=set()
def js(name,folder=T):
    p=folder/(name+'.jsonl')
    inputs.add(p)
    with p.open(encoding='utf-8-sig') as file:
        yield from map(json.loads,file)

def readcsv(p,sep=','):
    inputs.add(p)
    with p.open(encoding='utf-8-sig',newline='') as file:
        yield from csv.DictReader(file,delimiter=sep)

def write(name,data):
    p=OUT/(name+'.jsonl')
    with p.open('w',encoding='utf-8',newline='\n') as f:
        for i,r in enumerate(data):
            if not i: fields=list(r)
            assert fields==list(r),name
            f.write(json.dumps(r,ensure_ascii=False,separators=(',',':'),allow_nan=False)+'\n')
    print(name,len(data),hashlib.sha256(p.read_bytes()).hexdigest())

def clock(s):
    m,s=map(int,s.split(':'))
    return m*60+s

def num(x):
    return int(float(x)) if x else 0

def geometry(dx,dy):
    if dx is None or dy is None:
        return None,None,None,None,None
    d=math.hypot(dx,dy)
    a=math.degrees(math.atan2(abs(dy),dx)) if d else 0.
    z='inner' if d<=7.62 and a<=45 else 'middle' if d<=13.72 and a<=45 else 'outer'
    return *(round(q,4) for q in (dx,dy,d,a)),z

def shot(rid,league,year,stage,date,game,event,club,opp,home,period,sec,shooter,typ,dx,dy,prior,goal,freeze,repeat,eligible,source,row,situation,reason):
    assert rid in people and year<=2025 and date<'2026-08-01' and club!=opp
    depth,lat,d,a,z=geometry(dx,dy)
    return dict(rating_id=rid,league=league,season=year,stage=stage,date=date,game=game,event=event,club=club,
                opponent=opp,home_club=home,period=period,seconds=sec,shooter=shooter,type=typ,depth_m=depth,lateral_m=lat,
                distance_m=d,angle_deg=a,zone=z,repeat_in=prior,goal=goal,freeze=freeze,repeat=repeat,eligible=eligible,
                source_id=source,row=row,situation=situation,selection=reason)

players={x['rating_id']:x for x in js('Players20')}
people={k:v for k,v in players.items() if v['position']=='G'}
assert len(people)==253
nid={a[3:]:k for k,x in players.items() for a in x['aliases'].split('|') if a.startswith('nhl')}
assert len(nid)==sum(a.startswith('nhl') for x in players.values() for a in x['aliases'].split('|'))
audit=Counter()
boxstats=[]
allshots=[]
shootout=[]
def nhl():
    box={(x['gameid'],x['playerId']):x for x in readcsv(N/'box25.csv') if x['seasonIdx'] in ('2','3') and x['playerId']}
    goalies={k:x for k,x in box.items() if x['position']=='G' and clock(x['toi'])>0}
    home={x['gameid']:x['abbrev'] for x in box.values() if x['teamloc']=='home'}
    seen=set()
    by=defaultdict(list)
    for game,gen in itertools.groupby(enumerate(readcsv(N/'pbp25.csv'),2),key=lambda p:p[1]['gameid']):
        if game[4:6] not in ('02','03'):continue
        assert game not in seen
        seen.add(game)
        events=list(gen)
        for i,(row,x) in enumerate(events):
            kind=x['typeDescKey']
            so=x['periodDescriptor.periodType']=='SO'
            if kind not in ('goal','shot-on-goal') and not (so and kind in ('missed-shot','failed-shot-attempt')):continue
            assert x['idx_season']=='20252026' and '2025-09-01'<=x['gameDate']<'2026-07-01'
            pid=str(num(x['details.goalieInNetId']))
            sid=str(num(x['details.scoringPlayerId'] or x['details.shootingPlayerId']))
            b=box.get((game,pid))
            a=box.get((game,sid))
            if not b or not a or b['position']!='G' or b['abbrev']==a['abbrev'] or x['details.eventOwnerTeam']!=a['abbrev']:
                audit['NHL missing or conflicting goalie/shooter']+=1
                continue
            assert b['gameDate']==a['gameDate']==x['gameDate']
            rid=nid.get(pid)
            typ=x['details.shotType'] or None
            if so:
                shootout.append(dict(rating_id=rid,skater=nid.get(sid),game=game,date=x['gameDate'],club=b['abbrev'],
                            opponent=a['abbrev'],event=x['eventId'],shooter=sid,goalie=pid,outcome=kind,type=typ,
                            row=row,source_id='PS-N7'))
                continue
            if rid not in people or (game,pid) not in goalies:continue
            goal=int(kind=='goal')
            period=int(x['periodDescriptor.number'])
            sec=clock(x['timeInPeriod'])
            dx=dy=None
            if x['details.xCoord'] and x['details.yCoord'] and x['homeTeamDefendingSide'] in ('right','left'):
                X,Y=float(x['details.xCoord']),float(x['details.yCoord'])
                if abs(X)<=100 and abs(Y)<=42.5:
                    sign=1 if (x['homeTeamDefendingSide']=='right')==(b['teamloc']=='home') else -1
                    dx,dy=(89-sign*X)*.3048,sign*Y*.3048
            def neighbour(offset):
                if not 0<=i+offset<len(events):return None,None
                e=events[i+offset][1]
                if int(e['periodDescriptor.number'])!=period:return None,None
                return e,(clock(e['timeInPeriod'])-sec)*offset
            def repeat_pair(e,dt,before=False):
                return int(e is not None and 1<=dt<=3 and e['typeDescKey'] in (('shot-on-goal',) if before else ('shot-on-goal','goal'))
                    and str(num(e['details.goalieInNetId']))==pid and e['details.eventOwnerTeam']==a['abbrev'])
            prv,dt=neighbour(-1)
            prior=repeat_pair(prv,dt,True)
            nxt,dt=neighbour(1)
            valid=nxt is not None and dt>=0 and nxt['typeDescKey']!='period-end' and (dt!=0 or nxt['typeDescKey'] not in ('shot-on-goal','goal'))
            fr=rep=None
            if not goal and valid:
                fr=int(nxt['typeDescKey']=='stoppage' and nxt['details.reason']=='goalie-stopped-after-sog' and dt<=3)
                rep=repeat_pair(nxt,dt)
                assert not (fr and rep)
            keep=int(not goal and valid and dx is not None and dx>=0 and dx<=20 and typ is not None)
            reason='sample' if keep else 'goal' if goal else 'censored' if not valid else 'location/type'
            by[game,pid].append(shot(rid,'NHL',2025,'REG' if x['seasonIdx']=='2' else 'PO',x['gameDate'],game,
                x['eventId'],b['abbrev'],a['abbrev'],home[game],period,sec,sid,typ,dx,dy,prior,goal,fr,rep,keep,'PS-N7',row,None,reason))
    assert len(shootout)==810 and len({(x['game'],x['event']) for x in shootout})==810
    for (game,pid),b in goalies.items():
        rid=nid.get(pid)
        if rid not in people:continue
        v=by[game,pid]
        if len(v)!=num(b['shotsAgainst']) or sum(x['goal'] for x in v)!=num(b['goalsAgainst']):
            audit['NHL excluded box mismatch games x goalie']+=1
            continue
        allshots.extend(v)
        for s in ('evenStrength','powerPlay','shorthanded'):
            sv,n=map(int,b[s+'ShotsAgainst'].split('/'))
            boxstats.append(dict(rating_id=rid,league='NHL',season=2025,stage='REG' if b['seasonIdx']=='2' else 'PO',
                game=game,date=b['gameDate'],club=b['abbrev'],situation=s,shots=n,goals=n-sv,source_id='PS-N7'))
    write('shootout',shootout)
    write('strength',boxstats)
    print('NHL',len(allshots),len({x['rating_id'] for x in allshots}),audit)


def khl():
    gks=defaultdict(list)
    teamshots=Counter()
    for x in js('StatsKHL',S):
        k=x['game'],x['club']
        if x['role']=='goaltender':
            if x['seconds']>0:gks[k].append(x)
        else:teamshots[k]+=x['shots'] or 0
    goals=defaultdict(list)
    for x in js('EventRows',S):
        if x['source']=='G04' and x['situation'] and x['situation']!='SO':goals[x['game'],x['club']].append(x)
    shots=defaultdict(list)
    for x in js('G03Shots',S):
        if x['keep'] and x['season']>=2024:
            shots[x['game'],x['club']].append(x)
    for (game,opp),rows in sorted(shots.items()):
        h=rows[0]['home']
        club=rows[0]['away'] if opp==h else h
        keeper=gks[game,club]
        # Only complete 60 minute regulation games with no goalie changes or empty-net time.
        if len(keeper)!=1 or not keeper[0]['identity_ok'] or keeper[0]['rating_id'] not in people or keeper[0]['seconds']!=3600:
            audit['KHL no verified 60:00']+=1
            continue
        gg=goals[game,opp]
        if len(gg)==len(goals[game,club]) or any(t['seconds']>3600 for t in gg+goals[game,club]):
            audit['KHL tie or overtime']+=1
            continue
        if any(t['empty_net']!=0 for t in gg) or len(rows)!=teamshots[game,opp] or any(t['goal_check'] not in ('no_goal','matched') for t in rows) or set(t['row'] for t in gg)!={t['goal_row'] for t in rows if t['goal']} or len(gg)!=sum(t['goal'] for t in rows):
            audit['KHL rejected aggregate, shot or goal']+=1
            continue
        rid=keeper[0]['rating_id']
        rows.sort(key=lambda t:(t['seconds'],t['row']))
        for i,x in enumerate(rows):
            assert x['period']==keeper[0]['date'] and x['seconds']<=3600
            def foll(j):
                return int(j+1<len(rows) and j>=0 and not rows[j]['goal'] and rows[j]['segment']==rows[j+1]['segment']
                           and 1<=rows[j+1]['seconds']-rows[j]['seconds']<=3)
            sec=x['seconds']-(x['segment']-1)*1200
            if not 0<=sec<=1200: raise ValueError('inconsistent clock')
            rep=None if x['goal'] or x['simultaneous'] or sec>1197 else foll(i)
            allshots.append(shot(rid,'KHL',x['season'],'REG',x['period'],game,x['event_id'],club,opp,h,x['segment'],
                sec,x['khl_id'] if x['identity']=='verified' else None,None,x['map_depth'],x['map_lateral'],foll(i-1),x['goal'],
                None,rep,0,'PS-G03',x['row'],x['situation'] if x['goal'] else None,'G01 60:00 + SOG + G04'))
    print('KHL',len([x for x in allshots if x['league']=='KHL']),audit)

def vhl():
    # Compare each appearance against the complete G protocol row. Never add season totals to games.
    clubs={'Металлург Нк':'Металлург','Нефтяник Ал':'Нефтяник','Сокол Кр':'Сокол','Химик Вс':'Химик',
           'Буран Вр':'Буран','Динамо-Алтай Б':'Динамо-Алтай','ХК Кристалл С':'Кристалл','Юнисон-Москва':'ХК Юнисон-Москва'}
    def key(c,n,v):return clubs.get(c,c),str(n),' '.join(v.replace('ё','е').replace('Ё','Е').lower().split())
    match=defaultdict(set)
    limits=defaultdict(list)
    for x in js('VHLSeasons',S):
        if x['role']!='G' or x['rating_id'] not in people or x['stage']!='REG' or x['year']!=2025:continue
        k=key(x['club'],x['number'],x['player'])
        match[k].add(x['rating_id'])
        limits[k].append(x)
    rows=[]
    for p in sorted(V.glob('proto*.jsonl')):
        for game,day,box in js(p.stem,V):
            assert '2025-09-01'<=day<'2026-03-22'
            for r in box:
                if r[0]!='G':continue
                k=key(*r[1:4])
                if len(match[k])!=1 or len(limits[k])!=1:continue
                rid=next(iter(match[k]))
                if not r[16] or r[16]=='-' or not clock(r[16]):continue
                n,goals,sv=map(int,r[8:11])
                assert n==goals+sv
                blocks=sum(num(t[24]) for t in box if t[0]!='G' and t[1]==r[1] and t[24].isnumeric())
                rows.append(dict(rating_id=rid,league='VHL',season=2025,stage='REG',game=str(game),date=day,club=r[1],
                    shots=n,goals=goals,seconds=clock(r[16]),team_blocks_game=blocks,source_id='PS-V1',
                    url='https://www.vhlru.ru/report/1374/?idgame='+str(game),anchor=limits[k][0]['cache_row']))
    valid=[]
    for anchor,gg in itertools.groupby(sorted(rows,key=lambda x:x['anchor']),key=lambda x:x['anchor']):
        r=list(gg)
        x=next(z[0] for z in limits.values() if len(z)==1 and z[0]['cache_row']==anchor)
        if len(r)>x['games'] or sum(q['shots'] for q in r)>x['shots'] or sum(q['shots']-q['goals'] for q in r)>x['saves']:
            audit['VHL excluded exceeding totals']+=len(r)
            continue
        valid.extend(r)
    for x in js('VHLBox',S):
        if x['role']!='G' or x['rating_id'] not in people or x['stage']!='PO' or not x['seconds']:continue
        assert x['day']<'2026-08-01' and x['shots']==x['saves']+x['goals_against']
        valid.append(dict(rating_id=x['rating_id'],league='VHL',season=x['year'],stage=x['stage'],game=str(x['game']),
            date=x['day'],club=x['club'],shots=x['shots'],goals=x['goals_against'],seconds=x['seconds'],
            team_blocks_game=None,source_id='PS-V1',url=x['url'],anchor=None))
    assert len({(x['rating_id'],x['game']) for x in valid})==len(valid)
    write('vhl',valid)
    print(Counter(x['stage'] for x in valid),len({x['rating_id'] for x in valid}),sum(x['shots'] for x in valid),audit)
    return valid



EDGEFILES={'goalie_5v5_details':'e2f48a03bcd5b009a9b9a7bf9a10ffa23de9323a',
 'goalie_detail_data':'78c12608f4868eceddba0b63eec9b9891f7e1dbf',
 'goalie_shot_location_data':'bf3e9ac7d74876577aa02c30a69d345ce6e2b45e'}

def edge():
    for file,h in EDGEFILES.items():
        raw=(OUT/(file+'.csv')).read_bytes()
        assert hashlib.sha1(b'blob '+str(len(raw)).encode()+b'\0'+raw).hexdigest()==h
    a=defaultdict(Counter)
    for x in readcsv(N/'box25.csv'):
        if x['position']=='G' and x['seasonIdx']=='2' and clock(x['toi'])>0:
            a[x['playerId']].update(dict(gp=1,n=num(x['shotsAgainst']),goals=num(x['goalsAgainst']),sv=num(x['saves'])))
    detail={x['goalie_id']:x for x in readcsv(OUT/'goalie_detail_data.csv')}
    five={x['goalie_id']:x for x in readcsv(OUT/'goalie_5v5_details.csv')}
    out=[]
    for row,x in enumerate(readcsv(OUT/'goalie_shot_location_data.csv'),2):
        k=x['goalie_id']
        if k not in nid:continue
        assert nid[k] in people
        n,g,sv=map(int,(x['total_shots_against'],x['total_goals_against'],x['total_saves']))
        assert n==g+sv and a[k]['n']==n and a[k]['sv']==sv and a[k]['gp']==num(detail[k]['games_played'])
        if a[k]['goals']!=g:audit['EDGE disagreement in raw GA, agree on SA and SV']+=1
        zones=[t.removesuffix('_shots_against') for t in x if t.endswith('_shots_against') and not t.startswith('total')]
        assert len(zones)==17 and sum(int(x[t+'_shots_against']) for t in zones)==n and sum(int(x[t+'_goals_against']) for t in zones)==g
        # The 5v5 percentage cannot always be reconciled with an integer count. Do not recover outcomes from it.
        q=five[k]
        if not math.isfinite(float(q['shots'])) or not math.isfinite(float(q['save_pctg'])):
            audit['EDGE 5v5 missing']+=1
        elif abs(round(float(q['save_pctg'])*num(q['shots']))-float(q['save_pctg'])*num(q['shots']))>.000051*num(q['shots']):
            audit['EDGE 5v5 fraction inconsistent with integer saves']+=1
        for z in zones:
            nn,gg=int(x[z+'_shots_against']),int(x[z+'_goals_against'])
            assert nn==gg+int(x[z+'_saves'])
            out.append(dict(rating_id=nid[k],league='NHL',season=2025,stage='REG',zone=z,shots=nn,goals=gg,
                    save_rate=round(1-gg/nn,6) if nn else None,source_id='G6-EDGE',row=row,
                    box_ga_discrepancy=a[k]['goals']-g))
    write('edge',out)
    return out

def metrics(rows):
    saves=[x for x in rows if x['eligible']]
    return dict(shots=len(rows),goals=sum(x['goal'] for x in rows),eligible=len(saves),
                freeze=sum(x['freeze'] for x in saves) if saves else None,
                repeat=sum(x['repeat'] for x in saves) if saves else None)

def summarise():
    assert len({(x['league'],x['game'],x['event']) for x in allshots})==len(allshots)
    assert all(not x['eligible'] or (not x['goal'] and x['freeze']!=None and x['repeat']!=None) for x in allshots)
    write('shots',allshots)
    season=defaultdict(list)
    venues=defaultdict(list)
    for x in allshots:
        season[x['rating_id'],x['league'],x['season'],x['stage'],x['club'],x['zone'],x['repeat_in']].append(x)
        venues[x['league'],x['season'],x['stage'],x['home_club'],int(x['club']==x['home_club'])].append(x)
    out=[dict(rating_id=i,league=l,season=y,stage=s,club=c,zone=z,repeat_in=q,**metrics(v)) for (i,l,y,s,c,z,q),v in season.items()]
    write('season',out)
    write('venue',[dict(league=l,season=y,stage=s,home_club=h,is_home=home,depth_med=round(statistics.median([x['depth_m'] for x in v if x['depth_m'] is not None]),3),
            no_usable_location=sum(x['distance_m'] is None for x in v),**metrics(v)) for (l,y,s,h,home),v in venues.items()])
    print('shots',Counter(x['league'] for x in allshots),audit)

def load_junior():
    # A season total remains separate from individual matches. MHL and NMHL cannot be translated into senior skill.
    rows=[]
    for x in js('RuSeasons',ROOT/'Research-PlayerSkills-v4/research/skills4/local/stage4'):
        if x['role']!='G' or x['id'] not in people or x['observedLeague'] not in ('MHL','NMHL') or x['season']>2025 or x['partial'] or not x['seconds'] or not x['shots'] or x['saves'] is None:continue
        assert 0<=x['saves']<=x['shots']
        rows.append(dict(rating_id=x['id'],league=x['observedLeague'],season=x['season'],stage=x['stage'],club=x['team'],
            games=x['gp'],seconds=x['seconds'],shots=x['shots'],goals=x['shots']-x['saves'],source_id='PS-V7',url=x['source']))
    for x in readcsv(OUT/'youth.tsv','\t'):
        assert x['rating_id'] in people and int(x['season'])<=2025
        rows.append(dict(rating_id=x['rating_id'],league=x['league'],season=int(x['season']),stage=x['stage'],club=x['club'],
            games=int(x['games']),seconds=clock(x['time']) if x['time'] else None,shots=int(x['shots']) if x['shots'] else None,
            goals=int(x['goals']) if x['goals'] else None,source_id=x['source_id'],url=sources[x['source_id']]['url']))
    assert len({(x['rating_id'],x['league'],x['season'],x['stage'],x['club']) for x in rows})==len(rows)
    write('development',rows)
    return rows



sources={x['source_id']:x for x in readcsv(BASE/'goalies/sources.csv',';')}
legacy={x['source_id']:x for x in js('Registry21')}
assert not {x['url'] for x in sources.values()} & {x['url'] for x in legacy.values()}


def coverage(vhlrows,edgezones,junior):
    def group(rows):
        out=defaultdict(list)
        for x in rows:out[x['rating_id']].append(x)
        return out
    def merge(s):
        return {'g_glove':'g_hands','g_blocker':'g_hands','g_composure':'g_concentration','g_recovery':None}.get(s,s)
    labels={merge(x['skill']):x['label'] for x in js('Cells20') if x['position']=='G' and merge(x['skill'])}
    labels.update(g_hands='Игра руками',g_concentration='Концентрация')
    assert len(labels)==17
    old=defaultdict(set)
    for k in ('Cells20','NewPairs'):
        for x in js(k):
            if x['position']=='G' and merge(x['skill']) and (k=='NewPairs' or x['signal20']):old[x['rating_id']].add(merge(x['skill']))
    cats=group(allshots)
    v=group(vhlrows)
    e=group(edgezones)
    so=group(shootout)
    j=group(junior)
    manual=group(readcsv(OUT/'manual.tsv','\t'))
    prior={x['rating_id']:x for x in js('People21') if x['position']=='G'}
    risk={x['rating_id_'+k] for x in readcsv(ROOT/'Notes/HockeyOffice-v6-Pairs.csv',';')
          if x['position']=='G' and x['new_lt_2_5']=='1' for k in ('A','B')}
    assert len(risk)==70 and risk<=people.keys()
    rows=[]
    links=[]
    for pid,p in sorted(people.items(),key=lambda z:(z[0] not in risk,z[1]['league'],z[0])):
        key=prior[pid]
        obs=cats[pid]
        nh=[x for x in obs if x['league']=='NHL']
        kh=[x for x in obs if x['league']=='KHL']
        assert len(nh)+len(kh)==len(obs)
        since=set()
        inputs_new=set()
        kinds=[]
        def link(sk,src,kind,metric,value,n,conf,note):
            assert sk in labels and src in sources|legacy and (n is None or n>0)
            since.add(sk)
            links.append(dict(rating_id=pid,skill=sk,source_id=src,kind=kind,metric=metric,value=value,denominator=n,
                              confidence=conf,note=note))
        if obs:
            for league,r,src in (('НХЛ',nh,'PS-N7'),('КХЛ',kh,'PS-G03')):
                if not r:continue
                z=[x for x in r if x['zone']=='inner']
                if z:link('g_positioning',src,'proxy','inner_saves',len(z)-sum(x['goal'] for x in z),len(z),'low',
                          'Короткая дистанция и узкий угол к оси броска. Без позиции вратаря, частота зависит от защиты')
                q=[x for x in r if x['repeat'] is not None]
                if q:link('g_rebound_control',src,'proxy','repeat_sog',sum(x['repeat'] for x in q),len(q),'low',
                          'Повтор в створ через 1–3 с. Направление фактического отскока неизвестно')
                z=[x for x in r if x['eligible']]
                if z:link('g_puck_freeze',src,'proxy','goalie_stop',sum(x['freeze'] for x in z),len(z),'medium',
                          'Следующая запись об остановке вратарём. Возможность и качество решения неизвестны')
                kinds.append(league+' · карта, добивания'+(', остановки' if z else ''))
        if e[pid]:
            inputs_new.add('G6-EDGE')
            kinds.append('EDGE · 17 зон')
            z=[x for x in e[pid] if x['zone'] in ('l_net_side','r_net_side')]
            n=sum(x['shots'] for x in z)
            if n:link('g_post','G6-EDGE','proxy','net_side_saves',n-sum(x['goals'] for x in z),n,'low',
                      'Точка броска сбоку от ворот, положение вратаря и контакт со штангой неизвестны')
        if so[pid]:
            kinds.append('НХЛ · буллиты')
            z=[x for x in so[pid] if x['outcome'] in ('shot-on-goal','goal')]
            if z:link('g_shootout','PS-N7','direct','shootout_saves',sum(x['outcome']=='shot-on-goal' for x in z),
                      len(z),'medium','Только броски в створ. Промахи и незавершённые попытки отдельно')
        if v[pid]:
            kinds.append('ВХЛ · нагрузка и блоки команды')
            if len(v[pid])>=3:
                link('g_endurance','PS-V1','proxy','seconds_played',sum(x['seconds'] for x in v[pid]),len(v[pid]),'low',
                     'Нагрузка за доступные матчи, не физиологическая выносливость')
        for x in manual[pid]:
            inputs_new.add(x['source_id'])
            link(x['skill'],x['source_id'],'expert','report',None,None,'low',x['note'])
        if manual[pid]:kinds.append('Отдельные эпизоды')
        if j[pid]:
            kinds.append('Практика · '+', '.join(sorted({x['league'] for x in j[pid]})))
            for src in sorted({x['source_id'] for x in j[pid]}):
                if src in sources:inputs_new.add(src)
                q=[x for x in j[pid] if x['source_id']==src and x['seconds'] and x['season']>=2022]
                if sum(x['games'] for x in q)>=3:
                    link('g_endurance',src,'proxy','development_seconds',sum(x['seconds'] for x in q),sum(x['games'] for x in q),
                         'low','Только практика в исходном турнире. Нет переноса на взрослую лигу')
        merged=old[pid]|since
        missing=sorted(set(labels)-merged)
        shots=len(obs)+sum(x['shots'] for x in v[pid])
        goals=sum(x['goal'] for x in obs)+sum(x['goals'] for x in v[pid])
        valid=[x for x in nh if x['eligible']]
        follow=[x for x in obs if x['repeat'] is not None]
        reasons=['Нет полного ряда выходов за ворота, пасов под давлением, действий экипировкой']
        if nh or kh:reasons.append('координаты шайбы без позы вратаря')
        if v[pid]:reasons.append('выборка ВХЛ неполна')
        if j[pid]:reasons.append('нет переноса между лигами')
        if not kinds:reasons.append('нет новых подтверждений')
        rows.append(dict(rating_id=pid,name=p['name'],league=p['league'],risk=int(pid in risk),
            signals21=len(old[pid]),signals6=len(merged),new_sources=' '.join(sorted(inputs_new)) or None,
            derived=' / '.join(kinds) or None,shots=shots if obs or v[pid] else None,goals=goals if obs or v[pid] else None,
            freeze=sum(x['freeze'] for x in valid) if valid else None,repeat=sum(x['repeat'] for x in follow) if follow else None,
            trust='среднее для событий, низкое для навыка' if valid else 'низкое для навыка' if since else 'нет новой оценки',
            gaps=', '.join(labels[x] for x in missing),reasons=', '.join(reasons),signals21_keys=' '.join(sorted(old[pid])),
            added_keys=' '.join(sorted(since-old[pid])) or None,signals6_keys=' '.join(sorted(merged)),gaps_keys=' '.join(missing),
            gaps_count=len(missing),freeze_n=len(valid) or None,repeat_n=len(follow) or None,
            so_attempts=len(so[pid]) or None,development_gp=sum(x['games'] for x in j[pid]) if j[pid] else None,
            edge_n=sum(x['shots'] for x in e[pid]) if e[pid] else None,source_ids21=key['sources21'] or None))
    write('players',rows)
    write('links',links)
    for league in ('KHL','VHL','NHL','risk','total'):
        p=[x for x in rows if league=='total' or x['league']==league or (league=='risk' and x['risk'])]
        print(league,len(p),sum(x['signals21'] for x in p),sum(x['signals6'] for x in p),
              sum(x['signals6']>x['signals21'] for x in p),sum(not x['signals6'] for x in p),
              sum(x['derived'] is not None for x in p),sum(x['new_sources'] is not None for x in p))

if __name__=='__main__':
    nhl()
    khl()
    summarise()
    coverage(vhl(),edge(),load_junior())
    from context import describe
    describe(readcsv,js,write,ROOT,OUT,people,allshots)
    print(audit)
    hashes={p.relative_to(ROOT).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(inputs)}
    (OUT/'inputs.json').write_text(json.dumps(hashes,indent=2,ensure_ascii=False),encoding='utf-8')
