"""Choose on validation only. Test labels are never read by this module."""
import os,sys,time
os.environ['OPENBLAS_NUM_THREADS']='1'
os.environ['MKL_NUM_THREADS']='1'
from prepare import *
sys.path.insert(0,str(WORK/'deps'))
from models import fit,HAS_CAT,CAT_ERROR
BINARY={'pass','draw','freeze','repeat'}
PRIOR={'pass':400,'draw':200,'blocks':10800,'speed':30,'peak':30,'freeze':300,'repeat':300}
def loss(y,p,w,prob):
    return float(np.average(y*(1-p)**2+(1-y)*p**2,weights=w)) if prob else float(np.mean(np.abs(y-p)))
def train():
    before=pinned();lock=json.loads((WORK/'lock.json').read_text('utf8'))
    for f,hash0 in lock.items():
        if 'Labels_test' not in f:assert sha(H/f)==hash0
    design={canonical(z):z for z in read('Design',DATA) if z['eligible']}
    gr=defaultdict(list)
    for z in read('Inputs',WORK):gr[canonical(z)].append(z)
    labels=idx((z for part in ('train','val') for z in read('Labels_'+part,WORK)),'row')
    assert all(x['part']!='test' for x in labels.values())
    result=[];log=[]
    for k,ls in sorted(gr.items()):
        meta=pick(design[k],'task league pos metric mask');met=k[3];prob=met in BINARY;fields=design[k]['fields'].split()
        def part(f):return [z for z in ls if z['part']==f]
        a,b,c=map(part,['train','val','test'])
        if k[0]=='A':
            assert not ({x['r'] for x in c}&{x['r'] for x in a+b})
        assert all(z['row'] not in labels for z in c)
        def arr(seq):return np.array([z['x'] for z in seq],float)
        def targets(seq):
            return np.array([labels[z['row']]['y'] for z in seq],float),np.array([labels[z['row']]['n'] if prob else 1 for z in seq],float)
        X=arr(a);V=arr(b);A=arr(c);y,w=targets(a);v,vw=targets(b)
        avg=np.average(y,weights=w)
        def controls(rows):
            e=arr(rows);q={'mean':np.full(len(rows),avg)}
            if k[0]!='A':
                past=e[:,fields.index('past_rate')];n=e[:,fields.index('past_n')]
                q['past']=past
                q['shrunk']=(n*past+PRIOR[met]*avg)/(n+PRIOR[met])
                if met=='speed':
                    i=fields.index('minutes')
                    center=np.array([np.median([z['past_y'] for z in sorted([z for z in a if z['r']!=u['r']],key=lambda z:abs(z['x'][i]-u['x'][i]))[:40]]) for u in rows])
                    q['near40']=center+(past-center)*n/(n+30)
                if met=='draw':
                    q['prior50']=(n*past+100)/(n+200)
                    if 'opposition' in fields:q['matchup']=np.clip(q['prior50']+n*e[:,fields.index('opposition')]/(n+200),0,1)
                if met=='blocks':q['half']=.5*(past+avg)
            return q
        vc=controls(b);tc=controls(c)
        ctrl=min(vc,key=lambda name:loss(v,vc[name],vw,prob))
        center=X.mean(axis=0);sd=X.std(axis=0)
        def transform(u):return np.where(sd<1e-10,0.,(u-center)/np.where(sd<1e-10,1,sd))
        X,V,A=map(transform,[X,V,A])
        allpred={};vl={}
        for m in ['linear','mlp']+(['catboost'] if HAS_CAT else []):
            valid=[];trials=[]
            for seed in ([13] if m=='linear' else [13,37,73]):
                t=time.perf_counter();model=fit(m,X,y,w,V,v,vw,prob,seed);seconds=time.perf_counter()-t
                def pred(x):
                    p=model(x)
                    return np.clip(p,0,1) if prob else np.clip(p,0,None)
                q=pred(V);valid.append(q);trials.append(pred(A))
                log.append({**meta,'method':m,'seed':seed,'best_steps':model.steps,'trained':model.trained,'seconds':round(seconds,6),'setting':model.setting,'val_loss':loss(v,q,vw,prob),'control':ctrl})
            allpred[m]=np.mean(trials,axis=0);vl[m]=loss(v,np.mean(valid,axis=0),vw,prob)
            if len(trials)>1:
                for j,q in enumerate(trials):allpred[m+'_'+str(j)]=q
        chosen=min(vl,key=vl.get)
        if vl[chosen]>=loss(v,vc[ctrl],vw,prob):chosen=ctrl
        for i,z in enumerate(c):
            result.append({**meta,'row':z['row'],'r':z['r'],'control':ctrl,'chosen':chosen,'pred':{name:float(q[i]) for name,q in {**tc,**allpred}.items()}})
    save('Runs',log,DATA);save('LockedPredictions',result,WORK)
    seal=dict(package=before,models=sha(H/'models.py'),fit=sha(H/'fit.py'),predictions=sha(WORK/'LockedPredictions.jsonl'),catboost=HAS_CAT,cat_error=CAT_ERROR)
    (WORK/'trained.json').write_text(enc(seal),encoding='utf8')
    print(len(result),'withheld rows',len(log),'fits',enc(seal))
if __name__=='__main__':train()
