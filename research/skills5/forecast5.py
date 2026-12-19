"""Signed trajectory, positive gain and conditional upper scenario, all in Overall points."""
from data5 import *
from history5 import seasons,top
pk=dict(F=25,D=26,G=27)
anchor=dict(NHL=82.4,KHL=77.6,VHL=69.3)
def clip(x,a,b):return max(a,min(b,x))
def basis(x,rich):
    a=x['age'];p=x['position'];gap=pk[p]-a;lg=x.get('league')
    v=[1,max(0,gap)/5,max(0,-gap)/5,max(0,22-a)/4,int(p=='G'),int(p=='D')]
    if not rich:return v
    goalie=p=='G'
    return v+[(x['level']-anchor[lg])/6, int(lg=='VHL'),int(lg=='NHL'),min(1,x['games']/45),
        x['opportunity'],x['action'],math.log1p(x['sample'])/5,min(1,x['junior']/50),
        clip(x['trend'] or 0,-6,6)/4,clip(x['load_change'] or 0,-2,2),int(x['trend']==None),
        min(1,(x['starts'] or 0)/30),min(1,(x['shots'] or 0)/900) if goalie else 0,
        x['difficulty'] or 0,(x['action'] if goalie else 0),int(x['move']!=None and x['move'].split('>')[0]!=lg)]
def rank(a):
    u,idx,n=np.unique(a,return_inverse=True,return_counts=True)
    return (np.cumsum(n)-.5*n)[idx]
def rho(a,b):
    if len(set(a))<2 or len(set(b))<2:return None
    return pct(np.corrcoef(rank(a),rank(b))[0,1])
def pairs(d,h):
    for (i,y),x in d.items():
        t=d.get((i,y+h))
        if not t:continue
        outcome=round(t['level']-x['level'],2)
        def delta(k):
            return pct(t[k]-x[k]) if t[k]!=None and x[k]!=None and t['league']==x['league'] else None
        yield x,dict(origin=y+1,horizon=h,end_season=y+h,change=outcome,gain=max(0,outcome),role=delta('minutes'),
            event=delta('event'),event_unit=x['event_unit'],next_league=t['league'],future_games=t['games'])
def fit(data,rich):
    # Partial pooling via penalized slopes. Center not penalized.
    X=np.array([basis(x,rich) for x,t in data])
    y=np.array([[t['change'],t['gain']] for x,t in data])
    penalty=20*np.eye(X.shape[1]);penalty[0,0]=0
    beta=np.linalg.solve(X.T@X+penalty,X.T@y)
    errors=defaultdict(list)
    for (x,t),e in zip(data,(y-X@beta)[:,0]):
        errors[x['age_group']].append(e)
        errors[x['age_group'],x['position']].append(e)
    q={}
    for k in errors:
        if not isinstance(k,tuple):continue
        n=len(errors[k])
        u=np.percentile(errors[k],[20,80]);v=np.percentile(errors[k[0]],[20,80])
        q[k]=(u*n+v*60)/(n+60)
    return beta,q
def predict(model,x,rich):
    beta,dist=model
    mean,gain=np.array(basis(x,rich))@beta
    lo,hi=dist.get((x['age_group'],x['position']),(-2.,2.))
    return float(mean),max(0.,float(gain)),float(mean+lo),float(mean+hi)
def scenario(x,forecast,h=3):
    mu,eg,lo,hi=forecast
    # The upper tail includes fluctuations in ice time. Allow less of that tail past peak.
    gap=pk[x['position']]-x['age']
    q=min(1.,math.sqrt(x['sample']/80))
    support=.55+.45*q
    tail=clip(.70+.065*gap,.08,.92)
    allowed=max(0,mu+tail*(hi-mu))
    # Fewer seasons of runway after peak; a single season's rebound is not a new career high.
    if gap<0:
        allowed=min(allowed,(eg+.35)*math.exp(gap/3.3))
        if mu<.25 and gap<=-5 or allowed<.20:allowed=0
    if gap>=0 and h==3:
        # Multi-year opportunity beyond forecast horizon, tapering returns and finite runway.
        allowed+=min(4,max(0,gap-3)*min(.95,eg/6))
    return round(min(99-x['level'],support*allowed,2.4+1.8*max(0,gap)+max(0,min(2,mu))),3)
def metrics(rows):
    out=[]
    for h in (1,3):
        for test in ('ids','time','both'):
            sample=[t for t in rows if t['horizon']==h and t['test']==test]
            for label,sub in [('all',sample)]+[(s,[t for t in sample if t['position']==s or t['league']==s]) for s in ('F','D','G',*top)]:
                if not sub:continue
                for field in ('A','B','age','path','signed_age','signed_path','cap_A','cap_B','cap_C','zero'):
                    target='change' if field.startswith('signed') else 'gain'
                    a=np.array([t[field] for t in sub]);b=np.array([t[target] for t in sub])
                    def assoc(k):
                        pairs=[(t[field],t[k]) for t in sub if t[k]!=None and (k!='event' or label in 'FDG')]
                        return (len(pairs),rho(*zip(*pairs))) if pairs else (0,None)
                    n,r=assoc('role');ne,re=assoc('event')
                    out.append(dict(horizon=h,test=test,slice=label,model=field,target=target,n=len(sub),mae=pct(np.mean(abs(a-b))),
                                bias=pct(np.mean(a-b)),rank=rho(a,b),role_n=n,role_rank=r,event_n=ne,event_rank=re,
                                above=pct(np.mean(b>a+.01)) if field.startswith('cap_') else None))
    return out
def train():
    d={(x['rating_id'],x['year']):x for x in saved('Snapshots')}
    forecasts=[];models={};params=[]
    for h in (1,3):
        samples=list(pairs(d,h))
        train=[(x,t) for x,t in samples if not x['held'] and t['end_season']<2025]
        assert not (set(x['rating_id'] for x,t in train)&held)
        # One empirical realization factor for each reference; no 26/27 or validation rows.
        def allowance(x,b):return max(0,x['cap']-(x['v3'] if b else x['level']))
        def scale(b):
            a=np.array([allowance(x,b) for x,t in train]);g=np.array([t['gain'] for x,t in train])
            return float(min(1,(a@g)/(a@a)))
        fa,fb=scale(False),scale(True)
        plain=fit(train,False);full=fit(train,True)
        models[h]=(plain,full)
        params.append(dict(horizon=h,n=len(train),persons=len({x['rating_id'] for x,t in train}),A=fa,B=fb,
                           beta_age=plain[0].tolist(),beta_path=full[0].tolist(),quantiles={str(k):a.tolist() for k,a in full[1].items()}))
        for x,t in samples:
            latest=t['end_season']==2025
            if not (x['held'] or latest):continue
            u=predict(plain,x,False);v=predict(full,x,True)
            a,b=[allowance(x,k) for k in (False,True)]
            forecasts.append(dict(**t,rating_id=x['rating_id'],league=x['league'],position=x['position'],age_group=x['age_group'],
                   test='both' if latest and x['held'] else 'time' if latest else 'ids',zero=0.,
                   A=pct(fa*a),B=pct(fb*b),age=pct(u[1]),path=pct(v[1]),signed_age=pct(u[0]),signed_path=pct(v[0]),
                   cap_A=pct(a),cap_B=pct(b),cap_C=scenario(x,v,h),lower=pct(v[2]),upper=pct(v[3])))
    dump('HistoricalTests',forecasts)
    mm=metrics(forecasts);dump('Validation',mm)
    (L/'fit.json').write_text(json.dumps(params,indent=2),encoding='utf8')
    for t in mm:
        if t['slice']=='all' and t['model'] in ('A','B','age','path','signed_age','signed_path'):
            print(*(t[k] for k in ('horizon','test','n','model','mae','bias','rank')))
    return models,d

def forecast(models,d,levels,rich=True):
    hist=seasons()
    by=defaultdict(list)
    for (i,y,lg),x in hist.items():by[i].append(x)
    out={}
    for i in keys:
        a=age(i);p=m.people[i]['position'];lev=levels[i]
        recent=[s for s in by[i] if 2021<=s['season']<=2025]
        y=max((t for t in range(2021,2026) if (i,t) in d),default=None)
        x=d[i,y].copy() if y else {}
        past=sum(s['gp'] for s in recent)
        g=p=='G'
        confidence='A' if y==2025 and x['seasons']>=3 and (not g and x['main_gp']>=95 or g and (x['shots'] or 0)>=700) else 'B' if y and y>=2024 and past>=35 else 'C' if recent else 'E'
        if not a:
            mean=eg=low=hi=room=nextyear=0.;why='DOB_UNKNOWN'
        elif not y or y<2024:
            # Age-only reference when there are no recent comparable senior observations.
            x.update(age=a,age_group=band(a),position=p,sample=past,level=lev)
            f=predict(models[3][0],x,False);mean,eg,low,hi=f
            room=round(scenario(x,f)*(.70 if recent else .42),3)
            nextyear=predict(models[1][0],x,False)[0]
            why='JUNIOR_OR_GAP' if recent else 'NO_VERIFIED_SEASON'
        else:
            x.update(age=a,age_group=band(a),level=lev)
            f=predict(models[3][int(rich)],x,rich)
            mean,eg,low,hi=f;nextyear=predict(models[1][int(rich)],x,rich)[0]
            room=scenario(x,f)
            why='PLATEAU' if not room else 'DEVELOPING' if a<pk[p] else 'LATE_WINDOW'
            if y!=2025:why+='|STALE';room=round(room*.75,3)
            if x['trend']!=None and abs(x['trend'])>=2:why+='|ROLE_UP' if x['trend']>0 else '|ROLE_DOWN'
            if g:why+='|SHOT_CONTEXT' if x.get('difficulty')!=None else '|NO_XG'
        out[i]=dict(rating_id=i,level=lev,base=round(lev+room,3),room_pre=room,expected1=pct(nextyear),expected3=pct(mean),
                    positive3=pct(eg),p20=pct(clip(lev+low,1,99)),p80=pct(clip(lev+hi,1,99)),confidence=confidence,reason=why,
                    latest=y,history_gp=past,years=len({s['season'] for s in recent}),prior_gp=sum(s['gp'] for s in by[i] if s['season']<2021),
                    games=x.get('games'),toi=x.get('minutes'),trend=x.get('trend'),starts=x.get('starts'),shots=x.get('shots'),difficulty=x.get('difficulty'),
                    reference=x.get('source') or (recent[-1]['source'] if recent else None))
    return out
if __name__=='__main__':train()
