"""One record per metric and window. Do not equate an observation with a skill or a grade."""
from archive import *
from urllib.parse import urlparse
from math import isclose

direct={'speed_max','shot_kmh','distance_m','carrying_m','bursts32','sprint_m','work_m','accel_gt_2','advancing_pass_m'}
def canonical(r,m):
    if m=='pass_pct' and identity(r)['position']=='G':return 'g_stick_pass_pct'
    return {'speed_kmh':'speed_max','accelerations':'accel_gt_2'}.get(m,m)
for x in lines(V3/'PlayerTracking.jsonl'):
    lg=x['observedLeague']
    r=aliases.get(x['id'])
    if lg!='KHL' and not (lg=='NHL' and r in khl and x['metric']=='speed_kmh'):continue
    y=x['season']
    m=canonical(r,x['metric'])
    n=x['n'] if x['n']>1 else None
    d=n if m in ('shootoutWon','shootoutAttempts') else None
    role=m in ('captain','alternate')
    add(r,m,x['value'],x['unit'],y,'UNKNOWN' if role else 'REG',x['observed'],
        team(r,y,'REG',lg) if not d else '',x['published'],x['source'],
        'direct' if m in direct else 'indirect','v3',n=n,nunit='attempts' if d else 'success_lower_bound' if m=='pass_pct' else 'source_n',
        den=d,denunit='attempts',lg=lg,note=x.get('excluded',''),overlap='career' if d else None)
for x in read(V4/'RuExtra.csv'):
    r=aliases[x['id']]
    m=canonical(r,x['metric'])
    n=number(x['n']) if number(x['n'])>1 else None
    d=n if m=='g_stick_pass_pct' else None
    add(r,m,number(x['value']),x['unit'],int(x['season']),x['stage'],'К '+x['published'],x['team'],x['published'],x['url'],
        'direct' if m in direct else 'indirect','v4',den=d,denunit='passes',n=None if d else n,nunit='source_n',
        note='Время замера неизвестно. В окне REG+PO стадии неразделимы.')
for x in saved('NewSources'):
    r=x['rating_id']
    if not x['period'].startswith('KHL'):continue
    y=2000+int(x['period'][4:6])
    m={'speed':'speed_max','acceleration':'accel_gt_2','g_stick':'g_stick_pass_pct'}[x['skill']]
    add(r,m,x['value'],{'speed':'km/h','acceleration':'count','g_stick':'%'}[x['skill']],y,'REG',x['period'],
        team(r,y,'REG'),x['date'],x['source'],'direct' if m in direct else 'indirect','v5.1',
        n=x['successful'],nunit='completed',den=x['episodes'] if m=='g_stick_pass_pct' else None,
        denunit='passes',note=x['note'])
# Historical clubs from the keyed publications, including multiple teams in cumulative reports.
historic={
 '556437':{'sim100150':'Динамо М / Трактор','sim100456':'ЦСКА / Лада','wilson':'Сибирь'},
 '544159':{'nhl8481721':'СКА'},'539123':{'nhl8485594':'Динамо Мн','nhl8483525':'Металлург Мг'},
 '526755':{'sim100177':'Металлург Мг / Нефтехимик','vhl23157':'Амур','nhl8478905':'ЦСКА','sim100301':'Торпедо','nhl8482515':'Ак Барс'},
 '535995':{'sim100163':'Лада'},'537812':{'vhl23157':'Амур','sim100177':'Нефтехимик','sim100414':'Авангард'},
 '494703':{'nhl8481611':'Торпедо'},'557206':{'sim100002':'Спартак / Ак Барс'},
 '559842':{'sim100209':'Нефтехимик'},'551140':{'sim100344':'Адмирал','sim100356':'Сибирь'},
 '563043':{'sim100417':'Адмирал'}}
for row in records:
    ref=row['url'].split('/')[-1].split('.')[0]
    if not row['club']:row['club']=historic.get(ref,{}).get(row['rating_id'])
    if row['rating_id']=='khl41952' and row['metric']=='alternate':row['club']='Салават Юлаев'
    if row['metric']=='g_stick_pass_pct' and row['feed']=='v4':
        row['n']={108:93,103:89,116:102,87:74,115:98}[row['denominator']]
        row['n_unit']='completed'
        assert abs(row['n']/row['denominator']*100-row['value'])<.055
# A previous source can itself have been imported twice under different window labels.
legacy={}
for z in records:
    if z['status']!='prior':continue
    k=tuple(z[f] for f in ('rating_id','observed_league','season','stage','metric','url'))
    if k in legacy:
        prev=legacy[k]
        assert z['value']==prev['value'] and z['published']==prev['published'] and z['unit']==prev['unit'],k
        z.update(duplicate=1,status='repeat',overlap=prev['fact_id'])
    else:legacy[k]=z
prior=[x for x in records if x['status']=='prior']
prior_speed={x['rating_id'] for x in prior if x['metric']=='speed_max'}
assert {r for r in khl if grade(r,'speed')=='A'}==set(khl)&prior_speed
bykey=defaultdict(list)
for x in prior:bykey[x['rating_id'],x['observed_league'],x['season'],x['stage'],x['metric']].append(x)
# The raw archive includes rejected identities. Do not treat unresolved names as confirmations.
unresolved=[x for x in read(V4/'RuQueries.csv') if x['status']=='missing_or_ambiguous_club_identity']
save('UnresolvedV4',unresolved)
oldurls={x['source'] for x in read(HERE.parent/'skills3/khl/sources.csv')}
oldurls.update(x['url'] for x in prior)
newfiles=['speed','goalies','other','protocol','cases','pk']
seen=set()
for feed in newfiles:
    for x in read(L/(feed+'.csv')):
        r=x['rating_id']
        assert r in people and r not in holds and r in set().union(*per_league.values()),r
        y=int(x['season'])
        st,m,v,u=x['stage'],x['metric'],number(x['value']),x['unit']
        period=x['period']
        url=x['url']
        n,d=number(x['n']),number(x['denominator'])
        dt=period if re.fullmatch(r'\d{4}-\d\d-\d\d',period) and x['kind']!='expert' else None
        if period.startswith(('17.09.2019','24.09.2019')):dt='2019-09-'+period[:2]
        if dt:
            assert y==int(dt[:4])-int(int(dt[5:7])<8)
            if y==2025:assert st==('PO' if dt>'2026-03-20' else 'REG')
        if dt is None and not x['published']:assert m=='pk_seconds_per_game'
        if x['published']:assert y<=int(x['published'][:4])<=y+1
        lg='KHL'
        if m=='skating_review' and r!='artamonov':lg='MIXED'
        nunit='games' if m in ('game_distance_m','pk_seconds_per_game','speed_max') else 'episodes' if u=='episode' else 'shots' if m=='scored_shot_probability' else 'successes'
        du={'game_distance_m':'s','pk_seconds_per_game':'games','battles_won':'duels'}.get(m,'passes')
        if m=='game_distance_m':
            assert n==1 and d>0 and u=='m'
            no=re.search(r'№(\d+)',x['note']).group(1)
            gid='H'+url.rstrip('/').split('/')[-1]
            matches=[z for (e,t,num),z in links.items() if e==gid and num==no and aliases[z['player_id']]==r]
            assert len(matches)==1 and matches[0]['observed_on']==dt and int(matches[0]['seconds'])==d and matches[0]['reference']==url
        conf='medium' if x['kind']=='expert' or u=='episode' or feed=='pk' or y<2022 else 'high'
        if y<2022 and 'khl.ru' not in url:conf='low'
        same=bykey[r,lg,y,st,m]
        status='web'
        z=add(r,m,v,u,y,st,period,x['club'],x['published'],url,x['kind'],feed,
              n=n,den=d,nunit=nunit,denunit=du,note=x['note'],when=dt,lg=lg,confidence=conf,status=status)
        # Repeated URL or same peak in the same regular season: preserve the provenance, do not add coverage.
        for a in same:
            if a['url']==url or (m in ('speed_max','shot_kmh') and v==a['value'] and st=='REG'):
                z.update(status='repeat',duplicate=1,overlap=a['fact_id'])
                if a['url']==url and not isclose(v,a['value'],abs_tol=.06):
                    issue(r,y,st,m,f"{a['value']} / {v}",url,'Не учитывать до сверки')
                break
        if not z['duplicate'] and same:
            z['overlap']='nested_or_partial'
        if z['duplicate']==0:
            k=(r,lg,y,st,period,m)
            assert k not in seen,k
            seen.add(k)
            bykey[r,lg,y,st,m].append(z)
for rows in bykey.values():
    if len(rows)>1:
        for x in rows:
            if x['overlap'] is None:x['overlap']='same_stage_do_not_sum'

observed=[x for x in records if x['status'] in ('web','recovered')]
# Denominators must describe the very same window. Derivatives never add coverage.
for x in observed:
    r,m,y,st=x['rating_id'],x['metric'],x['season'],x['stage']
    v=x['value']
    ref=x['url']
    n=d=None
    if m=='game_shifts':
        key,u,n,d,nu,du='avg_shift_seconds','s/shift',x['denominator'],v,'s','shifts'
        val=round(n/d,3)
    elif m=='game_distance_m':
        key,u,n,d,nu,du='distance_per_minute','m/min',v,x['denominator'],'m','s'
        val=round(n*60/d,3)
    elif m in ('distance_m','xg') and x['period'].startswith('Итог '):
        hs=HIST[r,y,st,'KHL']
        if len(hs)!=1 or hs[0]['partial']!='0':continue
        h=hs[0]
        if not h['team'] or '/' in h['team']:continue
        def norm(t):
            return {'Динамо Москва':'Динамо М','Металлург':'Металлург Мг','ХК Сочи':'Сочи','Динамо Минск':'Динамо Мн'}.get(t,t)
        if norm(x['club'])!=norm(h['team']):continue
        ref+=' | '+h['source']
        if m=='distance_m' and h['seconds'] and int(h['seconds'])>0:
            key,u,n,d,nu,du='distance_per_minute','m/min',v,int(h['seconds']),'m','s'
            val=round(n*60/d,3)
        elif m=='xg' and h['goals'] and h['shots'] and int(h['shots'])>0:
            key,u,n,d,nu,du='goals_minus_xg','goals',int(h['goals']),int(h['shots']),'goals','shots_on_goal'
            val=round(n-v,3)
        else:continue
    else:continue
    add(r,key,val,u,y,st,x['period'],x['club'],x['published'],ref,'derived','derived',
        n=n,nunit=nu,den=d,denunit=du,status='derived',when=x['event_date'],overlap=x['fact_id'],confidence='medium',
        note={'distance_per_minute':'Метры × 60 / секунды. Не скорость рывка. Сезонное время может быть округлено.',
              'avg_shift_seconds':'Время за матч / число смен. Продолжительность каждой смены неизвестна.',
              'goals_minus_xg':'Голы минус xG. Броски в створ указаны для контекста. Набор бросков модели не раскрыт.'}[key])
assert len(records)==len({x['fact_id'] for x in records})
save('Facts',records)
print('Rows',Counter(x['status'] for x in records))
print('Repeated',[(x['name'],x['metric'],x['value']) for x in records if x['duplicate']])
print('Derived',Counter(x['metric'] for x in records if x['kind']=='derived'))
print('Units',Counter((x['metric'],x['unit']) for x in observed))
