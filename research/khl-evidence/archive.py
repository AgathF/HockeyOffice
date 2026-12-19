"""Link registered history, archived match boxes and previously discarded shift counts."""
from baseline import *
HIST=defaultdict(list)
records=[]
issues=[]
def issue(r,y,stage,field,detail,url,decision):
    issues.append(dict(rating_id=r,name=people.get(r,{}).get('name'),season=y,stage=stage,
                       metric=field,detail=detail,url=url,decision=decision))
def stage(s):return {'Регулярка':'REG','Плей-офф':'PO'}.get(s,s)
def team(r,y,st,lg='KHL'):
    ts={x['team'] for x in HIST[r,y,st,lg] if x['team']}
    return next(iter(ts)) if len(ts)==1 and '/' not in next(iter(ts)) else ''
def stable_id(*fields):
    return hashlib.sha256(json.dumps(fields,ensure_ascii=False).encode()).hexdigest()[:20]
def identity(r):
    p=profiles[r]
    return khl.get(r) or per_league['VHL'].get(r) or per_league['NHL'].get(r) or p
def add(r,m,v,u,y,st,period,t,pub,url,kind,feed,*,n=None,den=None,denunit=None,nunit=None,note='',lg='KHL',when=None,confidence='high',status='prior',overlap=None):
    assert r in ev and st in ('REG','PO','REG+PO','UNKNOWN') and 2007<=y<=2025
    checkdate(pub)
    checkdate(when)
    assert period and url.startswith('http') and u and kind in ('direct','indirect','expert','derived')
    assert not (when and pub and when>pub),(when,pub)
    if pub and '/news/' in url and 'www.khl.ru' in url:
        assert pub.replace('-','/') in url,(pub,url)
    if m.startswith('g_'):assert identity(r)['position']=='G',(r,m)
    if m=='speed_max':assert u=='km/h' and 0<v<60 and identity(r)['position']!='G',(r,v)
    if m=='shot_kmh':assert u=='km/h' and 0<v<210
    if u=='%':assert 0<=v<=100
    if den is not None:assert den>0 and denunit
    if m=='g_stick_pass_pct' and n and den:assert abs(n/den*100-v)<0.06,(r,n,den,v)
    if m in ('passes','battles_won') and den:assert v==n<=den
    person=identity(r)
    event=stable_id(r,lg,y,st,period)
    ident=stable_id(event,m,feed,url)
    records.append(dict(fact_id=ident,event_group=event,rating_id=r,name=person['name'],
        observed_league=lg,season=y,stage=st,period=period,event_date=when or None,
        club=t or None,metric=m,value=v,unit=u,n=n,n_unit=nunit if n is not None else None,
        denominator=den,den_unit=denunit if den is not None else None,
        published=pub or None,url=url,kind=kind,method='model' if m in ('xg','gsax','scored_shot_probability') else
        'episode' if u=='episode' else 'opinion' if u=='qualitative' else 'calculated' if kind=='derived' else 'record',
        confidence=confidence,feed=feed,status=status,duplicate=0,overlap=overlap,note=note))
    return records[-1]

history=[]
for x in read(V4/'History.csv'):
    y=int(x['season'])
    if x['league'] not in ('КХЛ','НХЛ'):continue
    r=x['rating_id']
    lg='KHL' if x['league']=='КХЛ' else 'NHL'
    st=stage(x['stage'])
    assert y<=2025
    HIST[r,y,st,lg].append(x)
    if lg=='KHL' and y>=2022:
        out=dict(x,season=y,league=lg,stage=st)
        for k in 'gp goals assists pim shots plusMinus seconds starts saves against shutouts pct gaa stage_shots stage_seconds stage_plusMinus stage_pim stage_starts stage_shutouts partial stint'.split():
            out[k]=number(out[k])
        history.append(out)
assert len(history)==len({(x['rating_id'],x['season'],x['stage'],x['team'],x['stint']) for x in history})
save('History',history)
reviews=[dict(x,stage=stage(x['stage']),season=int(x['season'])) for x in read(V4/'HistoryReview.csv') if x['league']=='КХЛ' and int(x['season'])>=2022]
save('PriorReview',reviews)
save('ReviewSources',saved('ReviewSources'))
# Keep secondary breakdowns as separate views, never append to annual totals.
def source_seasons():
    for src,rows in [('v3',lines(V3/'PlayerSeasons.jsonl')),('v4',read(V4/'RuSeasons.csv'))]:
        for x in rows:
            if x['observedLeague']!='KHL' or int(x['season'])<2022:continue
            y=int(x['season'])
            assert y<=2025
            r=aliases[x['id']]
            st='REG' if src=='v3' else x['stage']
            d=dict(rating_id=r,source_id=x['id'],season=y,stage=st,club=x.get('team') or team(r,y,st),
                   feed=src,partial=number(x.get('partial')),url=x['source'],overlap='parallel_to_history')
            for k in ('gp seconds goals assists shots saves blocks hits draws drawsWon takeaways intercepts '
                      'shifts ppGoals partnerCount partnerP60 takeawaysGames takeawaysSeconds interceptsGames interceptsSeconds').split():
                d[k]=number(x.get(k))
            for k in ('takeaways','intercepts'):
                d[k+'Source']=x.get(k+'Source')
            yield d
save('SeasonDetails',source_seasons())

events={x['event']:x for x in read(G31/'events.csv') if x['league']=='KHL'}
links={}
game_teams=defaultdict(set)
for x in read(G31/'observations.csv'):
    if x['league']!='KHL' or x['feed'] not in ('protocol','club') or not x['player_id']:continue
    if x['player_id'] in holds or x['player_id'] not in aliases:continue
    r=aliases[x['player_id']]
    game=events[x['event']]['canonical'].removeprefix('P')
    game_teams[r,game].add(x['team'])
    k=(x['event'],x['team'],x['jersey'])
    assert k not in links
    links[k]=x
games={}
for x in lines(V3/'PlayerGameStats.jsonl'):
    if x['observedLeague']!='KHL':continue
    r=aliases[x['id']]
    g=x['game']
    checkdate(x['date'])
    assert x['date']<='2026-03-20' or x['date']>='2026-03-23'
    st='REG' if x['date']<='2026-03-20' else 'PO'
    ts=game_teams[r,g]
    assert (r,g) not in games
    games[r,g]=dict(rating_id=r,club=next(iter(ts)) if len(ts)==1 else None,stage_v3=x['stage'],
                    **dict(x,stage=st),stage_corrected=int(st=='PO'),overlap='part_of_stage')
save('Games',games.values())
assert len(games)==6119 and sum(z['stage_corrected'] for z in games.values())==1980
assert len({z['game'] for z in games.values() if z['stage_corrected']})==57
digests={x['file']:x['sha256'] for x in read(G31/'capture-hashes.csv')}
for fn,sha in sorted(digests.items()):
    if not fn.startswith('KO_'):continue
    f=pin(ROOT/'Data-G31/scratch'/fn)
    assert inputs[f]==sha,fn
    for gid,dt,sides,so in lines(f):
        for title,totals,players in sides:
            for no,who,pos,tm,*stats in players:
                x=links.get(('P'+str(gid),title,str(no)))
                if not x:continue
                match=re.fullmatch(r'(\d+):(\d\d)\((\d+)\)',tm)
                if not match:continue
                mm,ss,sh=map(int,match.groups())
                r=aliases[x['player_id']]
                secs=60*mm+ss
                g=games.get((r,str(gid)))
                if not g or g.get('segment')=='shootout_only':continue
                assert ss<60 and dt==g['date']==x['observed_on'] and int(x['seconds'])==secs==g['seconds']
                assert g['source']==x['reference'] and pos==x['role'] and sh>0
                assert 'shifts' not in g
                add(r,'game_shifts',sh,'count',2025,'REG',dt,title,None,g['source'],'indirect','G31-KO',
                    n=1,nunit='games',den=secs,denunit='s',when=dt,status='recovered',
                    note='Число смен в скобках после времени на льду. Косвенный признак использования. Номер '+str(no)+'.',
                    overlap='season_total_possible')
print('G31 recovered',len(records),'players',len({x['rating_id'] for x in records}))
