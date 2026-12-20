"""Private v3 goalies audit. From sources3 run python -B goalies/build.py."""
from pathlib import Path
from collections import defaultdict, Counter
import csv, json, math, hashlib
BASE=Path(__file__).resolve().parents[1]
OUT=BASE/'local/goalies'
R=BASE.parents[2]
G=R/'Research-PlayerSkills-v6/research/skills6/local'
S=R/'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
N=R/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/raw/v2/skills'
paths=set()
def read(p,sep=','):
    paths.add(p)
    with p.open(encoding='utf-8-sig',newline='') as f: yield from csv.DictReader(f,delimiter=sep)
def rows(name):return read(OUT/(name+'.csv'))
def js(name,folder=G/'goalies'):
    p=folder/(name+'.jsonl')
    paths.add(p)
    with p.open(encoding='utf-8-sig') as f: yield from map(json.loads,f)
def save(name,data):
    with (OUT/(name+'.csv')).open('w',encoding='utf-8',newline='') as f:
        file=csv.DictWriter(f,fieldnames=list(data[0]))
        file.writeheader()
        file.writerows(data)
def secs(t):
    m,s=map(int,t.split(':'))
    assert m>=0 and 0<=s<60
    return 60*m+s
def group(seq,fields):
    d=defaultdict(list)
    for x in seq:d[tuple(x[k] for k in fields.split())].append(x)
    return d
def div(a,b):return round(a/b,5) if b else None
def sums(seq,f):return sum(int(x[f] or 0) for x in seq)
def iid(x):return str(int(float(x))) if x else ''
people={x['rating_id']:x for x in read(G/'Goalies6.csv',';')}
skills={(x['rating_id'],x['skill']):x for x in read(G/'Skills6.csv',';') if x['position']=='G'}
assert len(people)==253 and len(skills)==253*17
reg={x['source']:x for x in rows('registry')}
hist=list(js('history'))
date_end='2026-08-01'
assert all(x['season']<=2025 for x in hist)
news=[]
def link(pid,sk,value,unit,n,source,kind,reason):
    assert (pid,sk) in skills and source in reg and (kind=='context' or n>0)
    news.append(dict(rating_id=pid,skill=sk,value=value,unit=unit,n=n,source=source,kind=kind,reason=reason))
# No exposure or denominator inferred from mentions in press.
for x in rows('manual'):
    p=x['rating_id']
    assert x['date']<date_end and any(y['rating_id']==p and y['club']==x['club'] and y['season']==int(x['date'][:4])-int(x['date'][5:7]<'08') for y in hist)
    link(p,x['skill'],None,'эпизод',None,x['source'],'context',x['observation'])
birth={x['id']:x['birth'] for x in read(R/'Work-042-RC6-Staff/VhlAudit.csv',';')}
jun=list(rows('junior'))
assert len(set((x['rating_id'],x['date']) for x in jun))==len(jun)==39
for x in jun+list(rows('season')):
    assert birth[x['rating_id']]==x['birth'] and int(x['shots'])==int(x['saves'])+int(x['ga'])
    if 'date' in x:
        assert '2025-09-01'<=x['date']<date_end
        if x['so_n']:
            assert abs(float(x['so_pct'])-100*(1-int(x['so_ga'])/int(x['so_n'])))<.001
    else:
        assert int(x['season'])<=2025
        if int(x['gp'])>=3:link(x['rating_id'],'g_endurance',secs(x['time']),'с',int(x['gp']),x['source'],'fact',
             'НМХЛ '+x['season']+' REG. Суммарная практика в секундах по матчам, косвенный признак нагрузки.')
dy=[x for x in jun if x['source']=='G3-U17']
assert len(dy)==35 and [sums(dy,k) for k in ('shots','saves','ga','so_ga','so_n')]==[1349,1273,76,10,23]
assert sum(secs(x['time']) for x in dy)==secs('1911:46')
for (p,stage,source),z in group(jun,'rating_id stage source').items():
    v=[x for x in z if x['time']]
    assert len(v)>=3
    link(p,'g_endurance',sum(secs(x['time']) for x in v),'с',len(v),source,'fact' if source=='G3-U17' else 'derived',
         'U17 2025/26 '+stage+'. Только игры с положительным временем. Нагрузка, не оценка выносливости.'+(' Исключено 08.11, 0 с при 12 бросках.' if len(v)<len(z) else ''))
    if sums(z,'so_n'):
        link(p,'g_shootout',sums(z,'so_ga'),'голы',sums(z,'so_n'),source,'fact','U17 2025/26. Голы на отмеченные ШБ. Промахи отдельно не описаны, сейвы не восстановлены.')
for (p,game,club),z in group(rows('shoot'),'rating_id game club').items():
    assert all(x['date']<date_end and x['result'] in ('save','goal') for x in z) and len({x['attempt'] for x in z})==len(z)==5
    assert any(h['rating_id']==p and h['club']==club and h['season']==2025 for h in hist)
    link(p,'g_shootout',sum(x['result']=='save' for x in z),'сейвы',len(z),'G3-MH','fact','МХЛ '+game+'. Вся серия против этого вратаря с исходом. Одна игра.')
# NHL penalty shots: match every official penalty prefix, skip only timeouts at the same clock.
ids={a:x['rating_id'] for x in js('Players20',R/'Research-PlayerSources-v21/research/player-sources-v21/local/tables') if x['position']=='G' for a in x['aliases'].split('|') if a.startswith('nhl')}
box={(x['gameid'],x['playerId']):x for x in read(N/'box25.csv') if x['seasonIdx'] in ('2','3') and x['playerId']}
reports={k[0]:v for k,v in group(rows('summary_in'),'game').items()}
p_events=Counter()
pen=[]; prev=None
for i,x in enumerate(read(N/'pbp25.csv'),2):
    if x['seasonIdx'] not in ('2','3'):continue
    typ=x['typeDescKey']
    if x['gameid'] in reports and x['periodDescriptor.periodType']!='SO' and typ in ('goal','shot-on-goal'):
        p_events[x['gameid'],iid(x['details.goalieInNetId']),typ]+=1
    if prev:
        game=x['gameid']
        assert all(prev[k]==x[k] for k in ('gameid','gameDate','timeInPeriod','periodDescriptor.number')) and x['gameDate']<date_end
        if typ=='stoppage' and x['details.reason'].endswith('timeout'): continue
        assert typ in ('goal','shot-on-goal','missed-shot','failed-shot-attempt')
        gid=iid(x['details.goalieInNetId'])
        sid=iid(x['details.shootingPlayerId'] or x['details.scoringPlayerId'])
        g=box[game,gid]; sk=box[game,sid]
        assert g['position']=='G' and secs(g['toi'])>0 and g['abbrev']==prev['details.eventOwnerTeam'] and sk['abbrev']==x['details.eventOwnerTeam']!=g['abbrev']
        assert g['gameDate']==sk['gameDate']==x['gameDate']
        pen.append(dict(rating_id=ids.get('nhl'+gid),game=game,event=x['eventId'],penalty_event=prev['eventId'],row=i,date=x['gameDate'],stage='REG' if x['seasonIdx']=='2' else 'PO',
            club=g['abbrev'],opponent=sk['abbrev'],goalie=gid,shooter=sid,reason=prev['details.descKey'],outcome=typ))
        prev=None
    if typ=='penalty' and x['details.descKey'].startswith('ps-'):
        assert x['periodDescriptor.periodType']!='SO'
        prev=x
assert not prev and len(pen)==len(set((x['game'],x['event']) for x in pen))==40
save('penalty',pen)
print('penalty',Counter(x['outcome'] for x in pen),sum(not x['rating_id'] for x in pen))
for (p,stage),v in group(pen,'rating_id stage').items():
    if not p:continue
    z=[x for x in v if x['outcome'] in ('goal','shot-on-goal')]
    if z:link(p,'g_shootout',sum(x['outcome']=='shot-on-goal' for x in z),'сейвы',len(z),'G3-N7','derived','НХЛ '+stage+' 2025/26. Штрафные броски в створ в матче, отдельно от серий. Вне створа или не завершено '+str(len(v)-len(z))+'.')

# Secondary ID confirmations are separate from v2's initial identity_ok.
approved={(x['rating_id'],x['khl_id']):x['url'] for file in ('IdentityReview','KeeperNames') for x in js(file,S) if x['decision']=='confirmed' and x['rating_id'] in people}
games={x['game']:x for x in js('GamesKHL',S)}
keepers=defaultdict(list); skshots=Counter(); passing=[]; passrows=[]
for x in js('StatsKHL',S):
    key=x['game'],x['club']
    if x['role']!='goaltender':
        skshots[key]+=x['shots'] or 0
        continue
    if not x['seconds']:continue
    keepers[key].append(x)
    rid=x['rating_id']
    extra=approved.get((rid,x['khl_id']))
    if rid not in people or not (x['identity_ok'] or extra):continue
    g=games[x['game']]
    assert g['date']==x['date']<date_end and g['game_id']==x['game_id'] and x['club'] in (g['home'],g['away'])
    if x['attempts'] and x['completed']!=None and 0<=x['completed']<=x['attempts']:
        passrows.append(dict(rating_id=rid,game=x['game'],row=x['row'],date=x['date'],club=x['club'],season=x['season'],stage=x['stage'],
                    home=int(g['home']==x['club']),attempts=x['attempts'],completed=x['completed'],secondary_id=extra if not x['identity_ok'] else None))
assert len(passrows)==len({(x['rating_id'],x['game']) for x in passrows})
for (p,y,stage,c),z in group(passrows,'rating_id season stage club').items():
    home=[x for x in z if x['home']]
    team=[x for x in passrows if x['club']==c and x['season']==y and x['stage']==stage and x['rating_id']!=p]
    n=sums(z,'attempts'); made=sums(z,'completed')
    passing.append(dict(rating_id=p,club=c,season=y,stage=stage,games_with_passes=len(z),completed=made,failed=n-made,attempts=n,
                        home_made=sums(home,'completed'),home_n=sums(home,'attempts'),away_made=made-sums(home,'completed'),away_n=n-sums(home,'attempts'),
                        other_g_made=sums(team,'completed'),other_g_n=sums(team,'attempts'),recovered_games=sum(bool(x['secondary_id']) for x in z)))
    link(p,'g_stick',made,'точные пасы',n,'G3-K1','derived',f'КХЛ {y} {stage} {c}. Неточные {n-made}. Все пасы, без признака первого паса, давления или позиции за воротами.')
save('passes',passing)
checks=[]
for x in rows('check'):
    p=x['rating_id']
    z=[y for y in passrows if y['rating_id']==p and y['season']==2024 and y['club']==x['club'] and y['date']<'2024-10-11']
    equal=sums(z,'attempts')==int(x['attempts']) and sums(z,'completed')==int(x['completed'])
    checks.append(dict(**x,source='G3-KX',before_11_oct_made=sums(z,'completed'),before_11_oct_n=sums(z,'attempts'),equal=int(equal)))
    if equal:link(p,'g_stick',int(x['completed']),'точные пасы',int(x['attempts']),'G3-KX','mirror','КХЛ. Срез СТМ за 2024 до 11.10 совпал с G01. Не добавлять.')
save('mirror',checks)
print('passes',len(passrows),len(passing),len(set(x['rating_id'] for x in passrows)),sum(bool(x['secondary_id']) for x in passrows),'mirror',sums(checks,'equal'))
# Recover only games missed by original ID filter. Same 60 minute restrictions as v6.
gg=group((x for x in js('EventRows',S) if x['source']=='G04' and x['situation'] and x['situation']!='SO'),'game club')
zz=group((x for x in js('G03Shots',S) if x['keep'] and x['season']>=2024),'game club')
allshots=list(js('shots')); extra=[]
for (game,opp),z in zz.items():
    c=z[0]['home'] if z[0]['away']==opp else z[0]['away']
    keep=keepers[game,c]
    if len(keep)!=1:continue
    k=keep[0]
    p=k['rating_id']
    if k['identity_ok'] or k['seconds']!=3600 or (p,k['khl_id']) not in approved:continue
    a,b=gg[game,opp],gg[game,c]
    if len(a)==len(b) or any(t['seconds']>3600 for t in a+b) or any(t['empty_net']!=0 for t in a):continue
    if len(z)!=skshots[game,opp] or any(t['goal_check'] not in ('no_goal','matched') for t in z):continue
    if {t['row'] for t in a}!={t['goal_row'] for t in z if t['goal']} or len(a)!=sums(z,'goal'):continue
    for t in z:
        assert k['date']==t['period']<date_end and t['seconds']<=3600
        dx,dy=t['map_depth'],t['map_lateral']
        extra.append(dict(rating_id=p,game=game,event=t['event_id'],date=t['period'],season=t['season'],stage=t['stage'],club=c,opponent=opp,goal=t['goal'],depth_m=dx,lateral_m=dy,
                    inner=int(math.hypot(dx,dy)<=7.62 and abs(dy)<=dx),id_url=approved[p,k['khl_id']]))
assert not {(x['game'],x['event']) for x in extra} & {(x['game'],x['event']) for x in allshots}
if extra:save('relink',extra)
print('KHL recover',len(extra),len(set(x['game'] for x in extra)),len(set(x['rating_id'] for x in extra)))
for (p,y),z in group((x for x in extra if x['inner']),'rating_id season').items():
    link(p,'g_positioning',len(z)-sums(z,'goal'),'сейвы',len(z),'G3-KM','derived',f'КХЛ {y}. Дополнительные полные матчи по проверенному ID. Бросок до 7,62 м и 45°. Позиция вратаря неизвестна.')
# NHL and KHL follow-ups, no imputation of actual travel, pass, rebound or screen.
included={(x['game'],x['rating_id']) for x in allshots if x['league']=='NHL'}
disputed=[]
for (game,g),x in box.items():
    p=ids.get('nhl'+g)
    if not p or x['position']!='G' or not secs(x['toi']) or (game,p) in included or not int(float(x['shotsAgainst'])):continue
    report,=[a for a in reports[game] if a['jersey']==x['sweaterNumber'] and secs(a['toi'])==secs(x['toi'])]
    ga,sa=int(report['ga']),int(report['sa'])
    assert ga==int(float(x['goalsAgainst']))==p_events[game,g,'goal'] and sa==int(float(x['shotsAgainst']))
    sv=p_events[game,g,'shot-on-goal']
    assert sv==int(float(x['saves']))==sa-ga+1 and x['gameDate']<date_end
    disputed.append(dict(rating_id=p,club=x['abbrev'],date=x['gameDate'],**report,raw_saves=sv,raw_shots=ga+sv,official_sa_minus_ga=sa-ga,
                         source='G3-GS',decision='Отдельно. Лишнее событие в ленте не локализовано.'))
assert len(disputed)==len(reports)==25
save('disputed',disputed)
print('GS audit',len(disputed),sums(disputed,'sa'),sums(disputed,'ga'),sums(disputed,'raw_saves'))
by=[]
for (_,_,_),z in group(allshots,'league game rating_id').items():
    z.sort(key=lambda t:(t['period'],t['seconds'],t['row']))
    for i,x in enumerate(z):
        assert x['date']<date_end
        y=z[i+1] if i+1<len(z) else None
        if not (x['repeat']==1 and y and y['repeat_in'] and y['period']==x['period'] and 1<=y['seconds']-x['seconds']<=3):continue
        if x['league']=='NHL' and y['row']!=x['row']+1:continue
        if None in (x['depth_m'],x['lateral_m'],y['depth_m'],y['lateral_m']) or min(x['depth_m'],y['depth_m'])<0:continue
        by.append(dict(rating_id=x['rating_id'],league=x['league'],season=x['season'],stage=x['stage'],game=x['game'],date=x['date'],club=x['club'],event1=x['event'],event2=y['event'],
            delay_s=y['seconds']-x['seconds'],lateral1=x['lateral_m'],lateral2=y['lateral_m'],zone1=x['zone'],zone2=y['zone'],goal2=y['goal'],
            crossed=int(x['lateral_m']*y['lateral_m']<0 and min(abs(x['lateral_m']),abs(y['lateral_m']))>=1)))
save('follow',by)
print('follow',Counter((x['league'],x['crossed']) for x in by))
for (p,l,y,s),z in group((x for x in by if x['crossed']),'rating_id league season stage').items():
    link(p,'g_lateral',len(z)-sums(z,'goal2'),'сейвы',len(z),'G3-N7' if l=='NHL' else 'G3-KM','derived' if l=='NHL' else 'context',
         f'{l} {y} {s}. Повторный бросок через 1–3 с с другой стороны оси, от 1 м каждый. Перемещение вратаря и направление отскока неизвестны.'+(' Нет полной ленты свистков.' if l=='KHL' else ''))

# Condition on venue side, pre-shot recurrence, zone and type. Same-club control available for a subset.
def tipped(x):return x['type'] in ('tip-in','deflected')
def strat(x):return (x['club'],x['stage'],x['zone'],x['repeat_in'],x['type'],x['club']==x['home_club'])
def wilson(s,n):
    if not n:return None,None
    z=1.96;p=s/n;d=1+z*z/n
    w=z*math.sqrt(p*(1-p)/n+z*z/(4*n*n))/d
    return round((p+z*z/(2*n))/d-w,4),round((p+z*z/(2*n))/d+w,4)
control=defaultdict(Counter)
eligible=[x for x in allshots if x['league']=='NHL' and x['eligible']]
assert len(eligible)==60607
for x in eligible:
    control[strat(x)].update(n=1,f=x['freeze'],r=x['repeat'])
    control[strat(x),x['rating_id']].update(n=1,f=x['freeze'],r=x['repeat'])
out=[]
for (p,c,st),z in group((x for x in allshots if x['league']=='NHL'),'rating_id club stage').items():
    u=[x for x in z if x['eligible']]
    v=[x for x in z if tipped(x)]
    if v:link(p,'g_reaction',len(v)-sums(v,'goal'),'сейвы',len(v),'G3-N7','derived',
              f'НХЛ 2025/26 {st} {c}. Все подправления и рикошеты в створ с меткой tip-in/deflected в согласованных протоколах. Не измерены время реакции и обзор.')
    m=Counter()
    for x in u:
        other=control[strat(x)]-control[strat(x),p]
        if other['n']<5:continue
        m.update(n=1,f=x['freeze'],r=x['repeat'],ef=other['f']/other['n'],er=other['r']/other['n'])
    f=sums(u,'freeze');r=sums(u,'repeat')
    lo,hi=wilson(f,len(u))
    out.append(dict(rating_id=p,club=c,stage=st,shots=len(z),tipped=len(v),tipped_goals=sums(v,'goal'),saves_sample=len(u),
        stopped=f,stop_lo=lo,stop_hi=hi,repeat=r,other_records=len(u)-f-r,matched_n=m['n'],stop_obs=m['f'],stop_club_expected=round(m['ef'],3) if m['n'] else None,
        repeat_obs=m['r'],repeat_club_expected=round(m['er'],3) if m['n'] else None))
    if m['n']:
        for key,sk,label in [('f','g_puck_freeze','остановки вратарём'),('r','g_rebound_control','повтор в створ')]:
            link(p,sk,m[key],'события',m['n'],'G3-N7','derived',
                 f"НХЛ 2025/26 {c} {st}. Только {label} до 3 с. По другим вратарям клуба в сопоставимых условиях ожидается {m['e'+key]:.1f}. Нет оценки решения.")
save('controls',out)
assert sum(x['stopped'] for x in out)==16551 and sum(x['repeat'] for x in out)==4370
print('NHL',sums(out,'matched_n'),sums(out,'tipped'),sums(out,'tipped_goals'))
vg=[]
games=list(js('vhl'))
assert all(x['date']<date_end and x['seconds']>0 and x['shots']>=x['goals'] for x in games)
for (p,c),z in group((x for x in games if x['stage']=='REG' and x['season']==2025),'rating_id club').items():
    # Keep one club, stage and season per row. Split by workload in actual time, no attribution of team blocks to him.
    q=[x for x in z if x['seconds']>=3300]
    h=[x for x in q if x['shots']*3600>=30*x['seconds']]
    rest=[x for x in q if x not in h]
    vg.append(dict(rating_id=p,club=c,reg_gp=len(z),gp55=len(q),busy_gp=len(h),busy_sec=sums(h,'seconds'),busy_shots=sums(h,'shots'),busy_ga=sums(h,'goals'),
        busy_team_blocks=sums(h,'team_blocks_game'),other_gp=len(rest),other_shots=sums(rest,'shots'),other_ga=sums(rest,'goals'),other_team_blocks=sums(rest,'team_blocks_game')))
    if len(q)>=3:
        link(p,'g_endurance',len(h),'матчи',len(q),'G3-VA','derived',f'ВХЛ 2025/26 {c}. Из игр от 55 мин доля матчей с ≥30 бросками в створ на 60 мин. Экспозиция зависит от защиты.')
save('load',vg)
print('VHL',sums(vg,'gp55'),sums(vg,'busy_gp'))
q=[x for x in read(R/'Notes/HockeyOffice-v6-276-pairs.csv',';') if x['Амплуа']=='G' and float(x['Сходство (меньше = ближе)'].replace(',','.'))<2]
priority={x['rating_id '+y] for y in 'АБ' for x in q}
assert len(q)==11 and len(priority)==19
def disp(v,n):return f'{v}/{n}' if n else '—'
summary=[]
for p,x in sorted(people.items(),key=lambda z:(z[0] not in priority,z[0])):
    old=set(x['signals6_keys'].split())
    assert old=={s for (k,s),j in skills.items() if k==p and j['no_external6']=='0'}
    g=[t for t in news if t['rating_id']==p and t['kind'] in ('derived','fact')]
    add={t['skill'] for t in g}-old
    pers=[t for t in by if t['rating_id']==p and t['crossed'] and t['stage']=='REG']
    st=[t for t in out if t['rating_id']==p and t['stage']=='REG']
    kp=[t for t in passing if t['rating_id']==p and t['season']==2025 and t['stage']=='REG']
    hp=[t for t in hist if t['rating_id']==p and t['stage']=='Регулярка' and t['season']==2024 and t['league']=='МХЛ']
    note=' / '.join(t['observation'] for t in rows('manual') if t['rating_id']==p)
    sa=[t for t in news if t['rating_id']==p and t['source'] in ('G3-U17','G3-MH','G3-NM','G3-U17A')]
    summary.append(dict(rating_id=p,name=x['name'],league=x['league'],club=x['club'],strict=int(p in priority),before=len(old),after=len(old|add),
        added=' '.join(sorted(add)),remaining=' '.join(sorted(s for k,s in skills if k==p and s not in old|add)),extra_rows=len(g),
        khl_pass25=disp(sums(kp,'completed'),sums(kp,'attempts')),nhl_stops25=disp(sums(st,'stopped'),sums(st,'saves_sample')),
        nhl_repeat25=disp(sums(st,'repeat'),sums(st,'saves_sample')),nhl_tip_saves=disp(sums(st,'tipped')-sums(st,'tipped_goals'),sums(st,'tipped')),
        cross_ga=disp(sums(pers,'goal2'),len(pers)),mhl24_saves=disp(sums(hp,'saves'),sums(hp,'shots')),
        junior_detail=' / '.join(str(t['value'])+' '+t['unit']+' на '+str(t['n'])+' ('+t['source']+')' for t in sa),
        context=note))
annotations={(x['a'],x['b']):x for x in rows('pairnotes')}
assert len(annotations)==len(q) and set(annotations)=={(x['rating_id А'],x['rating_id Б']) for x in q}
pairs=[]
for (a,b),x in annotations.items():
    assert set(x['anchors'].split()) <= set(reg)|{'NetHistory'}
    pairs.append(dict(a=a,b=b,comment=x['comment'],decision=x['decision'],name_a=people[a]['name'],club_a=people[a]['club'],name_b=people[b]['name'],club_b=people[b]['club'],anchors=x['anchors']))
save('pairs',pairs)
save('overview',summary)
save('new',news)
print('new',len(news),Counter(t['kind'] for t in news),len({t['rating_id'] for t in news if t['kind'] in ('fact','derived')}))
for l in ['NHL','KHL','VHL','strict','all']:
    y=[x for x in summary if x['league']==l or l=='all' or l=='strict' and x['strict']]
    print(l,len(y),sums(y,'before'),sums(y,'after'),sum(not j['after'] for j in y))
print('new E',Counter(sk for p,sk in {(x['rating_id'],x['skill']) for x in news if x['kind'] in ('fact','derived')} if skills[p,sk]['no_external6']==skills[p,sk]['gap']=='1'))
def hash_file(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
save('inputs',[dict(path=p.relative_to(R).as_posix(),sha256=hash_file(p)) for p in sorted(paths)])
