"""Frozen support of BOTTOM.md and a separate, expanded common evidence graph."""
from data5 import *
from itertools import combinations
import signals4 as s, paircheck4 as pc
pc.L=s.L=V
def check():
    groups=[g for g in pc.cohorts(cohort) if g[0]!='NHL']
    ids={i for _,_,_,bottom in groups for i in bottom if m.rid(i) not in pc.Q}
    profiles=pc.read_profiles(cohort,ids)
    final=idx(saved('Profiles51'));more={}
    for x in saved('Changes'):
        if x['reason'] not in ('EXPERT','STYLE_ONLY'):
            more[x['id'],x['skill']]={'MAX':'speed','COUNT':'accel_count'}.get(x['reason'],'goalie_pass_pct')
    out=[]
    for league,pos,pop,bottom in groups:
        fixed=[i for i in bottom if i in ids]
        new={i:{k:int(final[i][k]) for k in fields(pos)} for i in fixed}
        extra={i:{k:(z[3] | ({more[i,k]} if (i,k) in more else set()),) for k,z in profiles[i][2].items()} for i in fixed}
        stats={k:pc.Summary() for k in ['v4','v51','v4_full','v51_full']}
        for i,j in combinations(fixed,2):
            oa,a,la=profiles[i];ob,b,lb=profiles[j]
            if abs(oa[2]-ob[2])>200:continue
            support=pc.anchored(la,lb,0)
            stats['v4'].add(i,j,a[2],b[2],support)
            stats['v51'].add(i,j,new[i],new[j],support)
            stats['v4_full'].add(i,j,a[2],b[2],pc.anchored(la,lb,3))
            stats['v51_full'].add(i,j,new[i],new[j],pc.anchored(extra[i],extra[j],0))
        out.extend(dict(league=league[:3],position=pos,version=k,population=pop,n=len(fixed),**x.result()) for k,x in stats.items())
    dump('Bottom',out)
    for lg in ['KHL','VHL','NHL']:
        for k in stats:
            rows=[x for x in out if x['league']==lg and x['position']!='G' and x['version']==k]
            print(lg,k,*(sum(x[col] for x in rows) for col in ('near','comparable','crossing5','equal')))
    dump('Roles', [dict(id=i,role=role,name=final[i]['name'],score=m.score({k:int(final[i][k]) for k in m.SK},role)/100,
            coverage=sum(w for k,w in m.ROLES[role].items() if final[i]['grades'][m.SK.index(k)]!='E'))
        for i in ('kvochko','veryaev') for role in m.ROLES if not role.startswith('G')])
if __name__=='__main__':check()
