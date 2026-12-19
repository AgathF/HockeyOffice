"""Amend supported cells only. No redraws, recentering or cascading random changes."""
from data5 import *
from copy import deepcopy
from math import sqrt
def revise():
    samples=defaultdict(list)
    for r in jl(V/'FeatureSamples.jsonl'):
        if r['metric'] in ('speed','edge_repeated_speed','goalie_pass_pct'):samples[r['rating_id'],r['metric']].append(r)
    evidence=defaultdict(list)
    sources=list(saved('NewSources'))
    for x in sources:
        assert x['date']<'2026-08-01' and m.rid(x['id'])==x['rating_id']
        if x['quality']!='STYLE_ONLY':evidence[x['rating_id'],x['skill']].append(x)
    before=idx(table('ProfilesObserved'))
    after=deepcopy(prof)
    changes=[];diffs={};used=set()
    for i,p in prof.items():
        j=p['rating_id'];kind=p['position'];new=after[i];ks=fields(kind)
        for k in ks:
            rows=evidence.get((j,k))
            if not rows:continue
            used.add((j,k))
            old=int(p[k]);idxk=ks.index(k);was=p['grades'][idxk];first=rows[0];code=first['quality']
            assert (was=='E')==(before[i][k]=='')
            if code=='MAX':
                past=samples[j,'speed']
                assert not any(a['lg']=='KHL' and a['year']==2024 for a in past)
                # Same maximum and exposure cap as v4 RuExtra, not twelve timed sprints.
                events=[(j,2024,'KHL','speed',first['value'],12,'telemetry',True,1.)]
                for tag in ('speed','edge_repeated_speed'):
                    events.extend((j,a['year'],a['lg'],tag,a['value'],a['n'],a['ref'],False,1.) for a in samples[j,tag])
                mm=m.aggregate(events)[j]
                z,rel,_=m.mix(mm,m.RULES[k]);raw=75+12.8*z;grade='A'
            elif code=='COUNT':
                # Only a one-sided indication of repeated acceleration, not time over 5 m.
                rel=.29;raw=75+11.6*rel;grade='B'
                if was!='E':raw=old+.18*max(0,raw-old);grade='D'
            elif code=='EXPERT':
                assert was=='E';rel=.40;grade='C'
                raw=(70 if kind=='G' else 75)+(9 if kind=='G' else 11.6)*rel*first['value']
            else:
                assert k=='g_stick'
                # Latest per season, discount older seasons and keep partial leaderboards weak.
                t=z=0.;grade='B'
                for a in rows:
                    y=int(a['date'][:4])-int(int(a['date'][5:7])<8)
                    n=a['episodes']
                    if n:assert abs(a['value']-100*a['successful']/n)<.001
                    eff=(min(285,n) if n else 18)*.63**(2025-y)
                    t+=eff;z+=eff*m.clamp((a['value']-80)/6)
                rel=t/(95+t);raw=70+9*z/(95+t)
            score=m.integer(raw)
            new[k]=str(score);new['grades']=new['grades'][:idxk]+grade+new['grades'][idxk+1:]
            changes.append(dict(id=i,rating_id=j,name=p['name'],league=group(p),position=kind,skill=k,label=m.labels[k],
                  previous=old,current=score,difference=score-old,weight=m.ROLES[kind].get(k,0),old_grade=was,grade=grade,
                  contribution=round((score-old)*m.ROLES[kind].get(k,0)/100,2),reason=code,signal_weight=round(rel,4),
                  cases=len(rows),refs=' | '.join(a['source'] for a in rows)))
        v=m.score({k:int(new[k]) for k in ks},kind)
        new['overall100']=str(v);new['overall']=str((v+50)//100)
        new['personal']=str(len(ks)-new['grades'].count('E'));new['synthetic']=str(int(int(new['personal'])==0))
        new['missing']='|'.join(k for k,g in zip(ks,new['grades']) if g=='E')
        obs=sorted((k for k,g in zip(ks,new['grades']) if g!='E'),key=lambda k:int(new[k]))
        new['strengths']='|'.join(sorted((k for k in ks if k in obs),key=lambda k:-int(new[k]))[:3])
        new['relative_lows']='|'.join(obs[:3]) if len(obs)>=6 else ''
        diffs[i]=v-int(p['overall100'])
    assert len(used)==len(evidence)
    delta=Counter()
    for x in changes:delta[x['id']]+=x['difference']*x['weight']
    assert all(delta[i]==v for i,v in diffs.items())
    dump('Changes',changes)
    dump('Profiles51',after.values())
    dump('MissingSkills',(dict(id=i,rating_id=p['rating_id'],league=group(p),position=p['position'],count=p['grades'].count('E'),unknown=p['missing']) for i,p in after.items()))
    print('source rows',len(sources),'cells',len(used),'changed',sum(x['difference']!=0 and x['id']==x['rating_id'] for x in changes),
        'exact/rounded ID',sum(v!=0 for v in diffs.values()),sum(prof[i]['overall']!=after[i]['overall'] for i in prof),'extremes',min(diffs.values()),max(diffs.values()))
    return after
if __name__=='__main__':revise()
