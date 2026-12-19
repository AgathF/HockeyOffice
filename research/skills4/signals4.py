"""Convert only dated observations to role/league/season relative action rates."""
from inputs4 import *
import importlib.util, math
import numpy as np
spec=importlib.util.spec_from_file_location('legacy',V3.parent/'model.py')
v3=importlib.util.module_from_spec(spec);spec.loader.exec_module(v3)
# v3 unit conversion only. No old prior, targets, age curve, weight or Overall.
def clamp(z,lim=2.7):return max(-lim,min(lim,z))
def number(x):return None if x in (None,'','NA') else float(x)
def history(extended):
    seasons={}
    for s in old('PlayerSeasons'):
        if s.get('excluded') or not s['gp'] or s['season']<2021 or rid(s['id']) in Q:continue
        key=rid(s['id']),s['season'],s['observedLeague']
        if key in seasons and (s.get('junior') or seasons[key]['gp']>=s['gp']):continue
        seasons[key]=s
    if not extended:return seasons
    for name in ['InitialSeasons','RuSeasons','SecondAhl','HistoryExtra']:
        f=L/(name+'.csv')
        if not f.exists():continue
        groups=defaultdict(list)
        for a in load(f):
            if a['id'] not in people or rid(a['id']) in Q or a['stage'] not in ('REG','RS','regular','ALL') or not a['gp']:continue
            y=int(a['season'][:4]);lg=a['observedLeague']
            if a['stage']=='ALL' and lg!='NCAA':continue
            if a['role']=='G' and 'championat.com' in a['source']:continue
            if 2021<=y<=2025 and int(a['gp'])>0:groups[rid(a['id']),y,lg].append(a)
        for (i,y,lg),rows in groups.items():
            present=seasons.get((i,y,lg))
            intact=present and not present.get('junior') and not present.get('partial')
            if len(rows)>1 and len({a['team'] for a in rows})!=len(rows):continue
            vals={k:sum(float(r[k]) for r in rows) for k in 'gp goals assists pim shots saves hits takeaways intercepts blocks draws drawsWon seconds ppGoals shutouts plusMinus'.split() if all(r.get(k) not in ('',None) for r in rows)}
            if intact and not (lg=='MHL' and name=='RuSeasons'):
                if any(present.get(k)!=vals[k] for k in ('gp','goals','assists') if k in vals and present.get(k)!=None):continue
                missing={k:v for k,v in vals.items() if present.get(k)==None}
                if missing:
                    present.update(missing)
                    present['restored']='|'.join(missing)
                    present['source']+=' | '+' | '.join(sorted(set(a['source'] for a in rows)))
                continue
            if present and vals['gp']<present['gp']:continue
            seasons[i,y,lg]=dict(id=i,season=y,observedLeague=lg,stage='RS',record_id=f'new:{i}/{y}/{lg}',
                source=' | '.join(sorted(set(a['source'] for a in rows))),partial=any(a.get('partial')=='1' for a in rows),**vals)
    return seasons
def features(s,p,tr):
    s=dict(s);lg=s['observedLeague'];gp=s['gp'];minutes=(s.get('seconds')or 0)/60
    # Totals through December cannot be divided by the eventual full season.
    tr={k:v for k,v in tr.items() if 'through' not in v['observed'] or k in ('speed_kmh','shot_kmh','pass_pct','captain','alternate')}
    if lg in ('NMHL','NCAA'):
        # No conversion to senior performance from minor competitions.
        # Only a weak signal from recorded scoring events or saved shots.
        if p['position']=='G':
            return {'junior_sv':(s['saves']/s['shots'],gp*.55)} if s.get('shots') and s.get('saves') is not None else {}
        return {k:(s[f]/gp,gp*.45) for k,f in [('junior_a','assists'),('junior_g','goals')] if s.get(f) is not None}
    out=v3.features(s,p,tr)
    if not minutes:
        for k in ['ice','goaltime','shift_sec','shifts']:out.pop(k,None)
    if p['position']!='G' and not s.get('junior'):
        if minutes and s.get('plusMinus') is not None:out['differential']=(s['plusMinus']*60/minutes,minutes)
        if minutes and s.get('rebounds_created') is not None:out['rebound_created']=(s['rebounds_created']*60/minutes,minutes)
        if minutes and s.get('hits_taken') is not None:out['hits_taken']=(s['hits_taken']*60/minutes,minutes)
        if 'point_sog' in tr and s.get('shots'):out['point_share']=(tr['point_sog']['value']/s['shots'],s['shots'])
        if 'bursts_22plus' in tr and minutes:out['repeat22']=(tr['bursts_22plus']['value']*60/minutes,minutes)
        if 'high_sog' in tr and s.get('shots'):out['high_share']=(tr['high_sog']['value']/s['shots'],s['shots'])
        if 'distance_pk_km60' in tr and 8<tr['distance_pk_km60']['value']<25:out['pk_dist']=(tr['distance_pk_km60']['value'],minutes)
    if lg=='KHL':
        for k in ['speed','power']:
            if k in out:out[k]=(out[k][0],max(out[k][1],18))
    return out
# Reference windows and scales for personal actions where the league supplies few samples.
REF={k:(c,sd,h)for k,(c,sd,h,q,u,fixed)in v3.REF.items()}
REF.update(goalie_pass_pct=(80,6,95),pass_leader=(82,6,2),combine_g_endurance=(0,1,2),combine_g_lateral=(0,1,2),
    differential=(0,.85,450),rebound_created=(.6,.4,260),hits_taken=(4,2,220),
    point_share=(.2,.15,36),high_share=(.3,.14,40),repeat22=(.45,.42,200),pk_dist=(14,1.8,400),
    ice=(15,3.3,9),goaltime=(53,6,9),gsax60=(0,.39,430),sv=(.912,.013,460),speed=(35.6,1.6,5),
    power=(145,12,10),fo=(.50,.057,92),so=(.32,.19,9),g_so=(.68,.2,11),
    blocks60=(2.7,1.5,145),take=(.85,.56,190),intercept=(1.8,1,190),sog=(6.6,2.1,140),
    hits60=(4,3.2,115),g=(.68,.36,325),a=(.95,.52,290),a1=(.53,.39,260),
    map_aim=(0,5.5,75),map_crease60=(2,1.3,215),map_point60=(1.3,1.1,200),
    map_rebound60=(.5,.4,280),map_pass60=(.6,.4,300),map_sva=(0,1.3,440),
    edge_repeated_speed=(34,1.5,4),combine_acceleration=(0,1,2),combine_agility=(0,1,2),
    combine_endurance=(0,1,2),combine_strength=(0,1,2),expert_speed=(0,1,2),
    expert_acceleration=(0,1,2),expert_agility=(0,1,2),dev_goals_gp=(0,1,28),
    dev_assists_gp=(0,1,28),dev_save_pct=(0,1,26),speed_test=(0,1,2),
    mhl_fo=(.5,.08,70),mhl_take=(.5,.5,9),mhl_hits=(1,1,9),mhl_blocks=(.5,.5,9),
    mhl_shots=(2,1.3,9),mhl_so=(.33,.2,12),g_mhl_so=(.67,.2,12),
    shift_use=(.9,.2,15),heavy_save=(0,.025,320),bursts=(5,4,125))
ABS={'speed','power','fo','so','g_so','accuracy','captain','gsax60','mass','build','reach','map_sva','map_aim',
    'repeat','near','sharp','lateral','snap','heavy','idle','deflect','rest_skater'}
def per_game():
    groups=defaultdict(list)
    for r in old('PlayerGameStats'):
        if not r.get('seconds') or r['stage']!='RS' or r['season']!=2025:continue
        if r['observedLeague']=='KHL' and r['date']>'2026-03-20':continue
        groups[rid(r['id']),r['season'],r['observedLeague']].append(r)
    for (i,y,lg),g in groups.items():
        if len(g)<6 or i in Q:continue
        if people[i]['position']=='G':
            d=[r for r in g if r.get('shots') and r.get('saves') is not None and r['seconds']>=2400]
            hi=[r for r in d if r['shots']>=32];lo=[r for r in d if r['shots']<32]
            if min(len(lo),len(hi))<3:continue
            def sv(rs):return sum(r['saves'] for r in rs)/sum(r['shots']for r in rs)
            yield i,y,lg,'heavy_save',sv(hi)-sv(lo),min(sum(r['shots']for r in h)for h in [lo,hi]),g
        else:
            # Consistency of deployment, no claim of measured skating speed.
            v=sorted(r['seconds']for r in g)
            yield i,y,lg,'shift_use',v[len(v)//4]/max(1,v[3*len(v)//4]),len(g),g
RESTORE={'shots':['sog','conversion','sv'],'takeaways':['take'],'intercepts':['intercept'],'blocks':['blocks60'],'hits':['hits60'],'draws':['fo'],'pim':['pim60'],'plusMinus':['differential'],'shutouts':['shut'],'ppGoals':['pp']}
def collect(extended):
    ss=history(extended);tr=defaultdict(dict);raw=[];urls={};extra_unmapped=Counter()
    for r in old('PlayerTracking'):
        if r.get('excluded') or r['stage']!='RS':continue
        tr[rid(r['id']),r['season'],r['observedLeague']][r['metric']]=r
    def add(i,y,lg,k,x,n,ref,source,new=False,quality=1.):
        if i in Q or n<=0 or not math.isfinite(x) or not (2014 if k.startswith('expert_') else 2020 if k=='mhl_shots' else 2021)<=y<=2025:return
        if k not in REF:extra_unmapped[k]+=1;return
        raw.append((i,y,lg,k,x,n,ref,new,quality));urls[ref]=source
    subset=defaultdict(set)
    for game in old('PlayerGameStats'):
        if game.get('takeaways') is not None and game.get('seconds') and game['observedLeague']=='KHL':
            subset[rid(game['id']),game['season'],'KHL'].add(game['source'])
    for key,s in ss.items():
        i,y,lg=key;track=tr[key]
        for k,(x,n) in features(s,people[i],track).items():
            m=TRACK.get(k,'').split()
            sensor=next((track[t] for t in m if t in track),None)
            ref=s['record_id']+('/'+sensor['metric'] if sensor else '')
            source=sensor['source'] if sensor else s['source']
            if k=='take' and s.get('takeawaysSource') and s.get('takeawaysSeconds'):
                if s['takeawaysSource'].startswith('PlayerGameStats') and subset[key]:
                    ref+='/take-subset'
                    source=' | '.join(sorted(subset[key]))
                elif 'http' in s['takeawaysSource']:
                    ref+='/take-source'
                    source=s['takeawaysSource']
            restored=s.get('restored','').split('|')
            restored_feature=('seconds' in restored and k not in ('fo','so','sv','conversion','speed','power')) or any(k in RESTORE.get(field,())for field in restored)
            add(i,y,lg,k,x,n,ref,source,ref.startswith('new:') or restored_feature or (extended and k in NEW),.70 if s.get('partial') else 1.)
    for i,p in people.items():
        if rid(i)!=i or i in Q:continue
        for k,(x,n) in v3.body(p).items():
            if k!='reach':add(i,2025,p['league'],k,x,n,'physical:'+i,p.get('physicalSource') or p['source'])
    if extended:
        # Last-pass youth observations. No transfer of adult performance levels.
        for filename in ['HistoryReviewExtra','RuSchool','RuSeasons']:
            if not (L/(filename+'.csv')).exists():continue
            groups=defaultdict(list)
            for a in load(L/(filename+'.csv')):
                year=int(a['season'][:4]);lg=a['observedLeague']
                if a['id'] not in people or a['stage'] not in ('REG','ALL') or not a['gp']:continue
                i=rid(a['id'])
                if i in Q or not 2020<=year<=2025 or int(a['gp'])<1:continue
                if filename=='RuSeasons' and (year!=2020 or lg!='MHL' or any(t[0]==i for t in ss)):continue
                if filename=='HistoryReviewExtra' and lg not in ('Russia U18','OJHL','NMHL'):continue
                groups[i,year,lg].append(a)
            for (i,y,lg),a in groups.items():
                if len({r['team'] for r in a})!=len(a):continue
                ref=f'youth:{i}/{y}/{lg}'
                src=' | '.join(sorted(set(r['source']for r in a)))
                n=sum(int(r['gp']) for r in a)
                if filename=='RuSchool':
                    # No conversion of youth GAA or goals allowed to goalie quality.
                    if all(r.get('shots') and r.get('saves') for r in a):
                        shots=sum(int(r['shots'])for r in a)
                        if shots:add(i,y,lg,'junior_sv',sum(int(r['saves'])for r in a)/shots,n,ref,src,True,.25)
                    continue
                for field,k in ([('shots','mhl_shots')] if filename=='RuSeasons' else [('goals','junior_g'),('assists','junior_a')]):
                    if all(r.get(field) for r in a):add(i,y,lg,k,sum(int(r[field])for r in a)/n,n*.45,ref,src,True,.55)
        add('vhl42347',2025,'BLR','junior_sv',.947,17,'BLR:2025:vhl42347','https://belarushockey.com/rb/news/2026/07/01/samyj-nadjozhnyj-vratar-betera-ekstraligi-popolnil-sostav-tambova/',True,.55)
        add('sim100290',2025,'NCAA','captain',1,1,'captain:Yale-2025','https://yalebulldogs.com/news/2025/4/28/mens-ice-hockey-chen-elected-captain-for-2025-26-season.aspx',True)
        for i,y,lg,k,x,n,g in per_game():
            primary=' | '.join(sorted(set(r['source']for r in g)))
            add(i,y,lg,k,x,n,f'game:{i}/{y}/{lg}/{k}',primary,True)
        grouped=defaultdict(list)
        for a in load(L/'JuniorRecords.csv'):
            if a['feed'] in ('protocol','series'):grouped[rid(a['player_id']),a['feed']].append(a)
        for (i,feed),g in grouped.items():
            def total(k):return sum(int(a[k]) for a in g if a[k])
            more={}
            if feed=='series':
                n=total('attempts')
                if n:more['g_mhl_so' if people[i]['position']=='G' else 'mhl_so']=(total('successful')/n,n)
            elif (i,2025,'MHL') not in ss or not ss[i,2025,'MHL'].get('seconds'):
                if total('draws'):more['mhl_fo']=(total('wins')/total('draws'),total('draws'))
                for k,v in [('mhl_take','takeaways'),('mhl_hits','hits'),('mhl_blocks','blocks'),('mhl_shots','shots')]:
                    n=sum(a[v]!='' for a in g)
                    if n>=2:more[k]=(total(v)/n,n)
            for k,(x,n) in more.items():add(i,2025,'MHL',k,x,n,f'junior:{i}/{feed}',' | '.join(sorted(set(a['reference'] for a in g))),True)
        for file in ('RuExtra','NhlExtra','ReviewExtra'):
            f=L/(file+'.csv')
            if not f.exists():continue
            parts=defaultdict(list)
            for j,a in enumerate(load(f)):
                if a['id'] not in people:continue
                i=rid(a['id']);k=a['metric'];y=int(a['season'][:4])
                if a.get('stage') in ('PO','playoffs') and k.startswith('map'):continue
                if k.startswith('map_'):
                    parts[i,y,k].append((j,a));continue
                assert y<=2025 and all(dt<'2026-08-01' for dt in re.findall(r'\d{4}-\d\d-\d\d',a.get('event_date') or '')),a
                lg='NHL' if file=='NhlExtra' else people[a['id']]['league']
                x=number(a['value']);n=number(a['n']) or 1
                if x is None:continue
                if file=='RuExtra':lg='KHL'
                if k=='pass_pct':
                    k='goalie_pass_pct' if people[i]['position']=='G' else ('accuracy' if n>1 else 'pass_leader')
                if k in ('speed_kmh','shot_kmh'):
                    k='speed' if k=='speed_kmh' else 'power';n=max(n,12) if file=='RuExtra' else n
                if k.startswith('expert') or k.startswith('combine'):n=min(n,2)
                add(i,y,lg,k,x,n,f'{file}:{j+2}',a['url'],True)
            for (i,y,k),rows in parts.items():
                assert len(rows)==len(set(a['team'] for _,a in rows)),(i,k)
                n=sum(float(a['n']) for _,a in rows)
                if n>0:
                    x=sum(float(a['n'])*float(a['value']) for _,a in rows)/n
                    add(i,y,'NHL',k,x,n,file+':'+','.join(str(j+2)for j,_ in rows),rows[0][1]['url'],True)
    if not extended:raw=[r for r in raw if r[3] not in NEW]
    if extended:print('Not used in model',dict(extra_unmapped))
    return raw,urls,ss
TRACK={'speed':'speed_kmh','power':'shot_kmh','accel':'accelerations','accuracy':'pass_pct','duels':'battles_won',
    'traffic':'screens','gsax60':'gsax','ixg':'xg','finish_xg':'xg','dist':'distance_m distance_km60','bursts':'bursts32 bursts_20plus',
    'control':'carrying_m','pass_rate':'passes','captain':'captain alternate','oz':'oz_time_ev','inner':'crease_sog',
    'point_share':'point_sog','high_share':'high_sog','repeat22':'bursts_22plus','pk_dist':'distance_pk_km60',
    'side':'g_sharp_sa','close':'g_near_sa','mid':'g_mid_sa','deep':'g_point_sa','so':'shootoutAttempts','g_so':'shootoutAttempts'}
NEW={'differential','hits_taken','point_share','high_share','repeat22','pk_dist','rebound_created'}
def aggregate(raw,year=2025,holdout=()):
    bins=defaultdict(list);index=defaultdict(dict)
    for i,y,lg,k,x,n,ref,new,q in raw:
        if y>year:continue
        key=lg,people[i]['position'],y,k
        # Maxima and repeated references never get multiple votes for a season.
        oldrow=index[i,k].get((lg,y))
        if oldrow and (x if k in ('speed','power')else n)<=(oldrow[0] if k in ('speed','power')else oldrow[1]):continue
        index[i,k][lg,y]=(x,n,ref,new,q)
    for (i,k),g in index.items():
        if i in holdout:continue
        for (lg,y),(x,n,ref,new,q) in g.items():
            if n>=.48*REF[k][2]:bins[lg,people[i]['position'],y,k].append(x)
    norms={}
    for key,a in bins.items():
        lg,pos,y,k=key;c,s,h=REF[k]
        if k in ABS or k=='pass_leader' or len(a)<18 or k.startswith(('combine','expert','dev_')):continue
        if lg=='KHL' and k in ('duels','traffic','control','accel','bursts','dist','pass_rate','finish_xg','ixg'):continue
        # Position-specific rates. Floor protects near-constant samples.
        med=float(np.median(a)); spread=float(np.std(np.clip(a,*np.percentile(a,[3,97]))))
        norms[key]=med,max(s*.32,spread)
    out=defaultdict(dict)
    for (i,k),samples in index.items():
        c,s,h=REF[k];rows=[];pos=people[i]['position']
        decay=.78 if k in ('fo','speed','power','mass','build','accuracy','blocks60','hits60') else .48 if k in ('ice','shifts','starts','goaltime','shift_use') else .63
        for (lg,y),(x,n,ref,new,q) in samples.items():
            mu,sd=norms.get((lg,pos,y,k),(c,s))
            z=clamp((x-mu)/sd)
            if k=='speed' and lg=='NHL' and n<12:z=max(-1,z)
            if lg=='KHL' and k in ('duels','traffic','control','accel','bursts','pass_rate') and ref.count('/')>2:z=max(.35,z)
            if lg not in ('KHL','NHL','VHL'):q*=.55
            if lg in ('AHL','DEL','Liiga') and k=='sv':
                z=clamp((x-.904)/.018,1.3)  # sparse international samples, weak context only
            if k.startswith('expert'):decay=.83
            exposure=min(n,max(3*h,1))*decay**(year-y)*q
            rows.append(dict(ref=ref,lg=lg,year=y,value=round(x,6),n=n,mu=round(mu,5),sd=round(sd,5),z=round(z,5),eff=round(exposure,5),new=new))
        den=sum(a['eff']for a in rows)
        if den<=0:continue
        avg=sum(a['eff']*a['z']for a in rows)/den
        rel=den/(den+h)
        if k=='captain':rel=.74
        if k=='speed' and any(a['lg']=='KHL' for a in rows):rel=max(rel,.72)
        if k.startswith('expert'):rel=min(.44,rel)
        if k in ('dev_assists_gp','dev_goals_gp','dev_save_pct'):rel=min(.48,rel)
        out[i][k]=(avg,rel,rows)
    return out
