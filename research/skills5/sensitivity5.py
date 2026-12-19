"""Stress tests, not edits to assigned marks."""
from data5 import *
from history5 import seasons
import random,signals4 as s
s.L=V
def test():
    game=idx(saved('Profiles51'));stock=idx(table('Roster'));calc=idx(saved('Potential51'))
    hist=seasons()
    raw,_,_=s.collect(True)
    # Remove all speed readings and direct derivatives, keep independent puck and rush events.
    excluded={'speed','edge_repeated_speed','expert_speed','combine_acceleration','bursts','accel','repeat22'}
    features=m.aggregate([a for a in raw if a[3] in ('rush','control') and a[3] not in excluded])
    rng=random.Random(34228)
    masks=[];check=[];prior={};probe=[]
    for j in keys:
        role=prof[j]['position']
        draw=m.reconstruction(m.latent(features[j],role),role,rng)
        prior[j]=draw
    candidates=defaultdict(list)
    for i,x in calc.items():
        lg=x['league'];p=game[i];role=x['position'];j=x['rating_id']
        if not active(lg):continue
        values={k:int(p[k]) for k in fields(role)}
        kset=('g_stick','g_behind_net') if role=='G' else ('speed','acceleration','agility')
        ref=70 if role=='G' else {'KHL':75,'VHL':71,'NHL':77}[m.people[j]['league']]
        club=stock[i]['game_club']
        r=dict(id=i,rating_id=j,name=p['name'],league=lg,position=role,club=club,level=x['level'],games=x['games'],shots=x['shots'],starts=x['starts'],toi=x['toi'])
        for k in kset:
            pos=fields(role).index(k);grade=p['grades'][pos]
            r[k]=values[k];r[k+'_grade']=grade;r[k+'_v4']=int(prof[i][k])
            if grade=='E':values[k]=ref
            if (k=='speed' and grade=='A') or (k=='g_stick' and grade=='B'):
                h=hist.get((j,2025,lg),{})
                low=None
                if k=='speed' and h.get('gp') and h.get('goals')!=None and h.get('assists')!=None:
                    low=(h['goals']+h['assists'])/h['gp']<.25
                model=m.integer(ref+prior[j][k])
                if prof[i]['grades'][pos]=='E':
                    model=int(prof[i][k]) # actual unseen case from before new evidence
                masks.append(dict(id=i,rating_id=j,league=lg,skill=k,observed=int(p[k]),neutral=ref,v4=model,v51_masked=model,
                      real_gap=prof[i]['grades'][pos]=='E',hold=j in held,low=low))
        r['neutral']=m.score(values,role)/100
        r['delta']=round(r['neutral']-x['level'],2)
        r['e_weight']=sum(m.ROLES[role].get(k,0) for k,g in zip(fields(role),p['grades']) if g=='E')
        candidates[lg,club,role].append(r)
    for (lg,club,role),rs in candidates.items():
        for col in ('level','neutral'):
            for rank,r in enumerate(sorted(rs,key=lambda z:(-z[col],z['id']))):
                r[col+'_rank']=rank+1 if club else None
                r[col+'_line']=1+rank//dict(G=1,F=3,D=2)[role] if club else None
        check.extend(rs)
    dump('Sensitivity',check);dump('Masks',masks)
    for k in ('speed','g_stick'):
        for label in ('hold','low','real_gap','all'):
            z=[a for a in masks if a['skill']==k and (label=='all' or a[label])];z=list(idx(z,'rating_id').values())
            if not z:continue
            record=dict(test=k,sample=label,n=len(z),unit='MAE, marks')
            for n in ('neutral','v4','v51_masked'):
                record[n]=pct(np.mean([abs(a['observed']-a[n]) for a in z]))
            probe.append(record);print(record)
    for lg in ('KHL','VHL','NHL'):
        for mode in ('skater','goalie'):
            z=[x for x in check if x['league']==lg and (x['position']=='G')==(mode=='goalie')]
            d=[abs(a['delta']) for a in z]
            r=dict(test='neutral_'+mode,sample=lg,unit='Overall',n=len(z),mean=pct(np.mean(d)),maximum=max(d),
                rank_n=sum(bool(a['club']) for a in z),rank_change=sum(a['level_rank']!=a['neutral_rank'] for a in z),
                slot_change=sum(a['level_line']!=a['neutral_line'] for a in z))
            print(r);probe.append(r)
    heads=list(table('NhlSimultaneousTest'))
    assert len(heads)==40
    probe.append(dict(test='simultaneous',sample='hold',n=len(heads),unit='Brier',**{k:round(np.mean([float(r[k]) for r in heads]),6) for k in ('simple','bradley_terry')}))
    print(probe[-1]);dump('MaskSummary',probe)
    coverage=[]
    for lg in ('KHL','VHL','NHL'):
        for k in ('speed','acceleration','agility','g_stick','g_behind_net','g_reaction','g_lateral','g_rebound_control','g_positioning','g_shot_read'):
            z=[x for x in check if x['league']==lg and k in fields(x['position'])]
            for version,src in (('v4',prof),('v51',game)):
                n=Counter(src[x['id']]['grades'][fields(x['position']).index(k)] for x in z)
                coverage.append(dict(league=lg,skill=k,version=version,n=len(z),**{g:n[g] for g in 'ABCDE'}))
    dump('Coverage',coverage)
if __name__=='__main__':test()
