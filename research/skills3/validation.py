"""Pre-specified rolling-origin evaluation. Nothing imported from potential.py."""
from collections import defaultdict
import numpy as np
from model import age, features, standards, rate, signals, div, js, clamp

def inputs(r,y):
    # Season and features are frozen before labels are attached. No age-at-snapshot attributes.
    if r['season']>y:raise ValueError('Forecast leak')
    return r
def observed(r,metric):
    if metric=='ppg':
        if r.get('goals') is None or r.get('assists') is None:return
        return div(r['goals']+r['assists'],r.get('gp'))
    if metric=='sv':return div(r.get('saves'),r.get('shots'))
    if metric=='minutes':return div(r.get('seconds'),r.get('gp'),1/60)
    if metric=='points':
        if r.get('goals') is None or r.get('assists') is None:return
        return div(r['goals']+r['assists'],r.get('seconds'),3600)
    return div(r.get(metric),r.get('seconds'),3600)
def ref(k,pos):
    d=pos=='D'
    return {'ppg':(.25 if d else .45,.30,24),'goals':(.21 if d else .73,.48,360),
        'assists':(.68 if d else 1.04,.55,360),'shots':(5 if d else 7.3,2.7,360),
        'points':(.89 if d else 1.77,.82,360),'blocks':(4.05 if d else 1.75,2,360),
        'hits':(3.5 if d else 3.1,3.8,360),'sv':(.918,.021,450),
        'minutes':(50 if pos=='G' else 17 if d else 14,9 if pos=='G' else 4,12)}[k]
def design(r,p,metric,sk):
    y=r['season']
    pos=p['position'];lg=r['observedLeague']
    mu,sd,k=ref(metric,pos)
    x=observed(r,metric)
    if x is None:return
    n=r['shots'] if metric=='sv' else r['gp'] if metric in ('minutes','ppg') else r['seconds']/60
    # PlayerModel.Rate func and num7. League-independent transfer of its statistical component.
    legacy=(x*n*.75+mu*k)/(n*.75+k)
    if metric=='ppg':legacy=(x*n+mu*k)/(n+k)
    if metric=='minutes':legacy=mu+clamp(legacy-mu,-8,8)
    ay=age(p,y+1)
    if not ay:return
    a=clamp((ay-26)/7,-2,2)
    base=[1.,a,a*a,float(pos=='D'),float(lg=='NHL'),float(lg=='VHL')]
    cols=['g_positioning','g_shot_read','g_reaction','g_rebound_control','g_endurance'] if pos=='G' else [
        'passing','finishing','net_front','long_shot','off_puck','hockey_sense','stick_check','shot_block','aggression','endurance']
    fx=features(r,p,{})
    order=['sv','gsax60','g_danger','pressure','goaltime'] if pos=='G' else ['ice','g','a','sog','hits60','blocks60','pim60','fo','ixg']
    extra=[]
    from model import REF
    for f in order:
        c,s,h=REF[f][:3];v,m=fx.get(f,(c,0))
        extra.append(clamp((v-c)/s,-3,3)*m/(m+h))
    return dict(id=p['id'],season=y,position=pos,league=lg,young=ay<=22,
        metric=metric,base=base,coef=[(sk[f]-72)/7 for f in cols]+extra,
        prior=mu,sd=sd,legacy=legacy,raw=x,exposure=n,age=ay)
def validate(person,regular,track):
    history={(r['id'],r['season'],r['observedLeague']):r for r in regular if not r.get('junior') and r.get('gp',0)>0}
    assert max(k[1] for k in history)==2025
    rows=defaultdict(list); stabs=defaultdict(list); prior_skills={}
    for y in sorted(set(k[1] for k in history)):
        if y<2022:continue
        samples=[]
        for (i,yr,lg),rr in history.items():
            if yr!=y or lg not in ('NHL','KHL','VHL'):continue
            r=inputs(rr,y)
            if r.get('gp',0)<5:continue
            p=person[i]
            tr=track.get((i,y,lg),{})
            assert all(t['season']==y for t in tr.values())
            samples.append((r,p,features(r,p,tr)))
        norm=standards([((r['observedLeague'],p['position'],y),f) for r,p,f in samples])
        for r,p,f in samples:
            lg=r['observedLeague'];i=p['id'];pos=p['position'];g=pos=='G'
            ay=age(p,y+1)
            if not ay:continue
            # Re-date age for the historical origin, exclude current measurements and roster context.
            pp=dict(id=i,birth=2026-ay,position=pos,league=lg)
            sg=signals(pp,[(lg,2025,f,i)],{(l,po,2025,k):v for (l,po,_,k),v in norm.items()})
            rated=list(rate(pp,sg))
            sk={k:v for k,v,*_ in rated}
            past=prior_skills.get((i,lg,y-1),{})
            active={k:v for k,v,cat,*_ in rated if cat!='E'}
            if y==2025:
                for k,v in active.items():
                    if k in past:stabs[lg,pos,k].append((past[k],v))
            prior_skills[i,lg,y]=active
            for m in (['sv','minutes'] if g else ['ppg','points','goals','assists','shots','hits','blocks','minutes']):
                d=design(r,p,m,sk)
                if d is None:continue
                if y<2025:
                    target=history.get((i,y+1,lg))
                    if not target or target['gp']<10 or (m!='ppg' and (target.get('seconds') or 0)<(18000 if g else 7200)):continue
                    actual=observed(target,m)
                    if actual is None:continue
                    d['actual']=actual
                rows[m,g].append(d)
    scores=[];predictions=[];fits=[]
    for (m,g),data in rows.items():
        def vector(d,mode):
            lag=clamp((d['legacy']-d['prior'])/d['sd'],-3,3)
            return d['base']+([] if mode=='age' else [lag] if mode=='persistence' else [lag]+d['coef'])
        def predict(mode,stop):
            train=[d for d in data if d['season']<stop]
            test=[d for d in data if d['season']==stop]
            if len(train)<25 or not test:return
            X=np.asarray([vector(d,mode) for d in train])
            Y=np.asarray([(d['actual']-d['prior'])/d['sd'] for d in train])
            penalty=1 if mode=='age' else 14 if mode=='persistence' else 25
            reg=penalty*np.eye(X.shape[1]);reg[0,0]=0
            beta=np.linalg.solve(X.T@X+reg,X.T@Y)
            fits.append(dict(model=mode,metric=m,class_code='G' if g else 'S',through=stop,train_pairs=len(train),penalty=penalty,beta=js(beta.tolist())))
            for d in test:d[mode]=float(d['prior']+d['sd']*(vector(d,mode)@beta))
        for mode in ('age','persistence','individual'):
            predict(mode,2024);predict(mode,2025)
        for d in data:
            if d['season']==2025 and 'individual' in d:
                predictions.append({k:d[k] for k in ('id','league','metric','age','legacy','individual','persistence','exposure')})
        cases=[d for d in data if d['season']==2024 and 'individual' in d]
        groups=defaultdict(list)
        for d in cases:
            for grp in ('all',d['league'],d['position'],d['league']+'-'+d['position'],'U23' if d['young'] else '23+'):
                groups[grp].append(d)
        for grp,v in groups.items():
            if len(v)<3:continue
            actual=np.array([d['actual'] for d in v])
            for mode in ('legacy','age','persistence','individual'):
                pred=np.array([d[mode] for d in v]);err=pred-actual
                stability=None if np.std(pred)<1e-8 or np.std(actual)<1e-8 else round(float(np.corrcoef(pred,actual)[0,1]),5)
                scores.append(dict(metric=m,group=grp,class_code='G' if g else 'S',model=mode,
                    train_end=2024,test=2025,n=len(v),small_sample=len(v)<30,
                    mae=round(float(np.mean(abs(err))),6),rmse=round(float(np.mean(err**2)**.5),6),
                    bias=round(float(np.mean(err)),6),correlation=stability,
                    se_mae=round(float(np.std(abs(err),ddof=1)/len(v)**.5),6)))
    stability=[]
    for (lg,pos,k),pairs in sorted(stabs.items()):
        x,y=np.asarray(pairs).T
        rho=float(np.corrcoef(x,y)[0,1]) if len(x)>=15 and np.std(x)*np.std(y)>0 else None
        stability.append(dict(league=lg,position=pos,skill=k,n=len(pairs),year0=2024,year1=2025,
            correlation=round(rho,4) if rho is not None else None,mean_abs_change=round(float(np.mean(abs(x-y))),3)))
    return scores,predictions,fits,stability
