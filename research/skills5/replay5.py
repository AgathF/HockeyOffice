"""Offline replay of the two frozen packets and the independent review."""
import os
os.environ['OPENBLAS_NUM_THREADS']='1'
from data5 import *
from subprocess import run
inputs={'NewSources':'fe1b75fa1d1f9a5b401c1ede8f7da03e56d88eaeb299a7f98ffb38b63b80e8bf',
'MoneySources':'fb59d5589a2d2b03a0a2b41401a30c2daa9f0817fcd99179528864d3cbb90c19',
'ReviewKeys':'04d677a4f94fbd27c5f71803cba4b4909d87c1cc014c4e41331d151e9ef53cdb',
'ReviewSources':'6a742f8252f367d3907e66884073046a8b636b0a68819125495098fdb881824b'}
def stages():
    for k,d in inputs.items():assert sha((L/(k+'.jsonl')).read_bytes())==d,k
    if '--tables-only' not in sys.argv:
        for step in ('data5','history5','ablate5','pack5 50','pack5 51','market5','bottom5','sensitivity5','review5'):
            name,*args=step.split()
            print(step,flush=True)
            run([sys.executable,'-B',name+'.py',*args],cwd=HERE,check=True)
    for k,d in [('50','8128535d4daf70d2dc80261a61dccf802347e593a34349d2ae64016359fa7c5c'),
                ('51','c3f597637565a7322376c23528b019ecc2905d51c2b6f3a38e7e7298e1c0ef0e')]:
        assert sha(unpack(L/('Skills'+k+'.gz'))[0])==d
def cells():
    updated={(x['id'],x['skill']):x for x in saved('Changes')}
    trace={(x['rating_id'],x['skill']):x for x in jl(V/'SkillTrace.jsonl')}
    seen={};n=0;edits=0
    for p in saved('Profiles51'):
        i=p['id'];j=p['rating_id'];kind=p['position']
        for pos,k in enumerate(fields(kind)):
            x=updated.get((i,k),{});v=trace[j,k]
            a=int(prof[i][k]);b=int(p[k]);g=prof[i]['grades'][pos];q=p['grades'][pos]
            assert a==v['game'] and (x or (a==b and g==q))
            assert seen.setdefault((j,k),(b,q))==(b,q)
            n+=1;edits+=int(a!=b and i==j)
            yield dict(id=i,rating_id=j,skill=k,label=m.labels[k],v4=a,v50=a,v51=b,grade4=g,grade51=q,weight=m.ROLES[kind].get(k,0),
                features=v['features'],extra=x.get('reason'),ref=x.get('refs'),observed=None if q=='E' else b,change=b-a)
    assert n==101840 and edits==36
def export():
    dump('Evidence',cells())
    names='Ablation AgeReview Baseline BlockedHistory Bottom CaseHistory Cases Changes Coverage Evidence ExternalReview Frozen50 Frozen51 GoalieIntensity GoaliePairs Groups50 Groups51 HistoricalTests Inventory Late25 Masks MaskSummary MissingSeasons MissingSkills MoneySources NewSources People50 People51 Potential50 Potential51 PriceCheck PriceFacts PriceSummary Profiles51 Roles Sensitivity Snapshots Splits Validation'.split()
    (L/'tables5.json').write_text(json.dumps({n:n+'.jsonl' for n in names}),encoding='utf8')
    os.environ.setdefault('HO_PARQUET_DEPS',str(ROOT/'Research-NHL-v3/research/nhl/local/deps'))
    run(['node','parquet5.mjs'],cwd=HERE,check=True)
    print('PASS 50 and 51. Local output only. No installation.')
if __name__=='__main__':stages();export()
