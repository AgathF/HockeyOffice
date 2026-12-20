"""Rebuild role-specific comparison panels; measurements from the same feed stay dependent."""
from base import *
from math import log, sqrt, floor
import numpy as np
from statistics import median,mean
def rows(p):
    with p.open(encoding='utf-8-sig',newline='') as f:yield from csv.DictReader(f)
def percentile(a,q):
    b=sorted(a);k=(len(b)-1)*q
    return b[int(k)]+(k-int(k))*(b[math.ceil(k)]-b[int(k)])
def clip(x,a,b):return max(a,min(b,x))
def report(tag,lg,pos,old,new,ref,unit,period='2024→2025'):
    x=np.array(old,dtype=float);y=np.array(new,dtype=float);z=np.array(ref,dtype=float)
    assert len(x)==len(y)==len(z) and len(x)>1
    diff=np.abs(y-z)-np.abs(y-x)
    # One row per identity. Paired, descriptive normal CI on the MAE improvement.
    se=diff.std(ddof=1)/sqrt(len(x))
    return dict(test=tag,league=lg,position=pos,period=period,n=len(x),unit=unit,mae_base=round(float(abs(y-z).mean()),5),mae=round(float(abs(y-x).mean()),5),gain=round(float(diff.mean()),5),low=round(float(diff.mean()-1.96*se),5),high=round(float(diff.mean()+1.96*se),5),correlation=round(float(np.corrcoef(x,y)[0,1]),4) if x.std()>1e-8 and y.std()>1e-8 else None)
def run():
    ppl=index(read('Profiles51'));games=index(old('GamesKHL'),'game_id')
    extra={x['khl_id']:x['rating_id'] for x in old('IdentityReview') if x['decision']=='confirmed'}
    arenas={x['game_id']:x['arena'].strip() for x in rows(PRE/'g01/games.csv') if x['game_id'] in games}
    assert arenas.keys()==games.keys() and all(arenas.values())
    sk=defaultdict(list); obs=[]; season=defaultdict(Counter); refs=defaultdict(list)
    def add(lg,y,r,club,pos,seconds,blocks,n,w,gp,source,row,url,attempts=0,ok=0):
        if not seconds or r not in ppl or pos!=ppl[r]['position']:return
        assert seconds>0 and y<=2025
        k=lg,y,r;u=season[k]
        u.update(games=gp,seconds=seconds,attempts=attempts,complete=ok)
        if blocks is not None:
            assert blocks>=0
            u.update(blocks=blocks,block_seconds=seconds)
        if n:
            assert 0<=w<=n
            u.update(draws=n,wins=w)
        refs[k].append((club,source,str(row),url))
    games_seen=set()
    for x in old('StatsKHL'):
        r=extra.get(x['khl_id'],x['rating_id'] if x['identity_ok'] else None)
        if not r or not x['seconds']:continue
        g=games[x['game_id']];a=arenas[x['game_id']];y=x['season'];club=x['club']
        if y==2024:g={**g,**{k:'Куньлунь Ред Стар' for k in ('home','away') if g[k]=='Драконы'}}
        assert g['date']==x['date']<'2026-08-01' and club in (g['home'],g['away']) and y==g['season']
        if r not in ppl:continue
        assert (r,x['game']) not in games_seen
        games_seen.add((r,x['game']))
        role=dict(goaltender='G',defensemen='D',forward='F')[x['role']]
        url='https://github.com/MasterDEH/khl-predictor/blob/af5dd47c1d8d698e2f1ac057f796922443495829/data/processed/player_game_stats.csv#L'+str(x['row'])
        add('KHL',y,r,club,role,x['seconds'],x['blocks'],x['draws'],x['wins'],1,'PS-G01',x['row'],url,x['attempts'] or 0,x['completed'] or 0)
        if x['speed_ok'] and x['row']!=71948:
            assert 10<=x['topSpeed']<=45 and x['seconds']>=60
            record=dict(rating_id=r,season=y,game=x['game'],date=x['date'],club=club,opponent=g['away'] if g['home']==club else g['home'],away=int(g['away']==club),arena=a,kmh=x['topSpeed'],seconds=x['seconds'],shifts=x['shifts'],source_row=x['row'],url=url)
            sk[r,y].append(record);obs.append(record)
    assert len(obs)==42996,len(obs)
    # Leave all observations of a visiting team out when estimating its own adjustment.
    vis=defaultdict(list)
    for (r,y),v in sk.items():
        if len(v)<15:continue
        center=median(x['kmh'] for x in v)
        for x in v:
            if x['away']:vis[y,x['arena']].append((x['club'],x['kmh']-center))
    effect={}; arena=[]
    for (y,a),group in sorted(vis.items()):
        clubs={c for c,d in group}
        for c in sorted(clubs|{''}):
            v=[d for cl,d in group if cl!=c]
            effect[y,a,c]=median(v)*len(v)/(len(v)+150) if len(v)>=100 else 0
        arena.append(dict(season=y,arena=a,n_visitors=len(group),clubs=len(clubs),raw_kmh=median(d for c,d in group),offset=effect[y,a,'']))
    save('Arenas',arena)
    speeds={};tests=[]
    for (r,y),v in sorted(sk.items()):
        for x in v:
            x['offset']=effect.get((y,x['arena'],x['club']),effect.get((y,x['arena'],''),0))
            x['adjusted']=x['kmh']-x['offset']
        w=sorted(v,key=lambda x:(-x['kmh'],x['date']))
        a=[x['kmh'] for x in w];b=[x['adjusted'] for x in w]
        speeds[r,y]=dict(rating_id=r,league=ppl[r]['league'],name=ppl[r]['name'],season=y,stage='REG',clubs=' | '.join(sorted({x['club'] for x in w})),arenas=len({x['arena'] for x in w}),games=len(w),seconds=sum(x['seconds'] for x in w),peak=a[0],p90=percentile(a,.9),p95=percentile(a,.95),rep=median(a[1:6]) if len(a)>=6 else None,adjusted_p90=percentile(b,.9),url=w[0]['url'],peak_day=w[0]['date'],peak_arena=w[0]['arena'])
    save('SpeedPanel',speeds.values()); save('SpeedGames',obs)
    both=[r for r in ppl if all(speeds.get((r,y),{}).get('games',0)>=30 for y in [2024,2025])]
    for field in ('peak','p90','p95','rep','adjusted_p90'):
        a=[speeds[r,2024][field] for r in both];b=[speeds[r,2025][field] for r in both]
        benchmark=median(x[field] for x in speeds.values() if x['season']==2024 and x['games']>=30)
        tests.append(report('speed_'+field,'KHL','F+D',a,b,[benchmark]*len(a),'km/h'))
    # No overlaps between the KHL game panel and earlier years from G02.
    for x in old('G02Seasons'):
        if not x['usable'] or x['season']>=2024:continue
        add('KHL',x['season'],x['rating_id'],x['club'],x['position'],x['toi_s_g']*x['gp'],x['blocks'],x['draws'],x['drawsWon'],x['gp'],'PS-G02',x['source_row'],x['url'],x['pass_attempts'] or 0,x['pass_complete'] or 0)
    for x in old('VHLSeasons'):
        if not x['rating_id'] or x['stage']!='REG' or x['role']=='G' or not x['avg_seconds']:continue
        add('VHL',x['year'],x['rating_id'],x['club'],x['role'],x['avg_seconds']*x['games'],x['blocks'],x['draws'],x['wins'],x['games'],'PS-V6',x['row'],x['url'])
    panel={}
    for (lg,y,r),u in sorted(season.items()):
        assert u['complete']<=u['attempts'],(r,y,u)
        q=refs[lg,y,r];pos=ppl[r]['position']
        panel[lg,y,r]=dict(rating_id=r,league=lg,position=pos,season=y,stage='REG',clubs='|'.join(sorted({t[0] for t in q})),source_id=q[0][1],source_rows='|'.join(t[2] for t in q),url=q[0][3],**{f:u[f] for f in 'games seconds blocks block_seconds draws wins attempts complete'.split()},blocks60=3600*u['blocks']/u['block_seconds'] if u['block_seconds'] else None,win_pct=100*u['wins']/u['draws'] if u['draws'] else None,pass_pct=100*u['complete']/u['attempts'] if u['attempts'] else None)
    save('SeasonPanel',panel.values())
    for lg in ('KHL','VHL'):
        for stat,den,n,pos,bias in [('blocks60','block_seconds',10800,'D',18000),('blocks60','block_seconds',10800,'F',18000),('win_pct','draws',100,'F',200),('pass_pct','attempts',80,'G',100),('pass_pct','attempts',300,'F',400),('pass_pct','attempts',300,'D',400)]:
            if lg=='VHL' and stat=='pass_pct':continue
            def group(y,l):return {r:u for (z,t,r),u in panel.items() if z==l and y==t and u['position']==pos and u[den]>=n}
            a=group(2024,lg);b=group(2025,lg);people=sorted(a.keys()&b.keys())
            if len(people)<3:continue
            ref=median(x[stat] for x in a.values())
            tests.append(report(stat,lg,pos,[(a[r][stat]*a[r][den]+bias*ref)/(a[r][den]+bias) for r in people],[b[r][stat] for r in people],[ref]*len(people),'blocks/60' if stat=='blocks60' else 'pp'))
    # Last pre-cutoff inter-league transition per person. Exclude split-year observations.
    transfers=[]
    for lg,other in [('KHL','VHL'),('VHL','KHL')]:
        for pos in ('F','D'):
            for feat,den,minn in [('blocks60','block_seconds',3600),('win_pct','draws',30)]:
                if feat=='win_pct' and pos=='D':continue
                paired={}
                for y in (2022,2023,2024):
                    for r,p in ppl.items():
                        if p['position']!=pos:continue
                        if (other,y,r) in panel or (lg,y+1,r) in panel:continue
                        x=panel.get((lg,y,r));z=panel.get((other,y+1,r))
                        if x and z and min(x[den],z[den])>=minn:
                            paired[r]=dict(rating_id=r,position=pos,first=lg,second=other,season=y,metric=feat,before=x[feat],after=z[feat],n1=x[den],n2=z[den],url1=x['url'],url2=z['url'])
                transfers.extend(paired.values())
    if transfers:save('Transfers',transfers)
    save('Validation21',tests)
    for row in tests:print(row)
    print(Counter((x['first'],x['position'],x['metric']) for x in transfers))
    checkpoint('panel')
if __name__=='__main__':run()
