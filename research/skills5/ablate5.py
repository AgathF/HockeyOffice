"""Prespecified units. Test a fallback on thin workloads, and removal of action block."""
from forecast5 import *
def run():
    d={(x['rating_id'],x['year']):x for x in saved('Snapshots')}
    out=[]
    for h in (1,3):
        data=list(pairs(d,h))
        train=[(x,t) for x,t in data if not x['held'] and t['end_season']<2025]
        noaction=lambda x:dict(x,action=0,difficulty=None)
        u,v=[fit(train,z) for z in (False,True)]
        reduced=fit([(noaction(x),t) for x,t in train],True)
        for label in ('all','G','thin','thin G'):
            sm=[]
            for x,t in data:
                if not x['held'] and t['end_season']<2025:continue
                q=min(1.,(x['shots'] or 0)/450) if x['position']=='G' else min(1.,x['games']/20.)
                if 'G' in label and x['position']!='G' or 'thin' in label and q==1:continue
                a=predict(u,x,False)[0];b=predict(v,x,True)[0];c=predict(reduced,noaction(x),True)[0]
                sm.append([t['change'],a,b,c,q*b+(1-q)*a])
            truth,*metrics=np.array(sm).T
            for key,arr in zip(('age','path','no_action','age_blend'),metrics):
                out.append(dict(horizon=h,group=label,model=key,n=len(sm),mae=pct(np.mean(abs(arr-truth))),bias=pct(np.mean(arr-truth)),rank=rho(arr,truth)))
    dump('Ablation',out)
if __name__=='__main__':run()
