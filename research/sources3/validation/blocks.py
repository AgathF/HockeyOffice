"""PlayerSources v3. Private inputs are MoneyPuck.com season summaries only.
Usage: python -B blocks.py extract PATH_TO_SKATERS or prepare, evaluate.
No scores, labels or predictions from the previous experiment are opened.
"""
import csv, hashlib, json, math, sys
from pathlib import Path
from collections import Counter
import numpy as np

HERE = Path(__file__).resolve().parent
OUT = HERE.parent / 'local' / 'validation'
RAW = OUT / 'raw'
SIX = HERE.parents[3] / 'Research-PlayerSkills-v6/research/skills6/local/tables'
REF = 'deb3d09f38631a9890eb2bfc7929186d57333924'
BASE = 'https://github.com/blairjdaniel/NHL_points_projection/blob/' + REF + '/files/skaters/'
SHAS = {
 2012:'537d19c41680fb008f40352522512a4c56008c61',
 2013:'d43d461c31e5f18c6c736dc82b3602bacf496e2a',
 2014:'e0251683a121e2503406ddac675b60eb1bfb532f',
 2016:'8d50ced0f3111307735dec678c3a7e004e8c435b',
 2017:'e0ddf4e0c7a594383c8e98195129abf70f2b2593',
 2018:'8a770f75f570afc22aa3753da5ccec4b2cbf360f',
 2021:'50e6fc1ef9ba25bcfcdd30da4dfafeeb91dcb39a',
 2022:'c5672d9c83f7ae4e3b60a82fb6f70475fcbe07dd',
 2023:'e5e49f2210b477488955fb2a409d3dc5a5f9f4eb'}
KEYS='playerId season team position situation games_played icetime shotsBlockedByPlayer OnIce_A_shotAttempts OnIce_A_blockedShotAttempts OnIce_A_unblockedShotAttempts'.split()
def write(path,rows):
    rows=list(rows)
    with path.open('w',encoding='utf8',newline='') as f:
        w=csv.DictWriter(f, fieldnames=list(rows[0]), lineterminator='\n')
        w.writeheader()
        w.writerows(rows)

def extract(directory):
    RAW.mkdir(exist_ok=True,parents=True)
    for yr,sha in SHAS.items():
        p=directory / f'skaters_{yr}.csv'
        b=p.read_bytes()
        assert hashlib.sha1(f'blob {len(b)}\0'.encode()+b).hexdigest()==sha
        with p.open(encoding='utf-8-sig',newline='') as f:
            write(RAW / f'mp{yr}.csv', (dict({k:x[k] for k in KEYS},line=n,sha=sha)
                for n,x in enumerate(csv.DictReader(f),2) if x['situation']=='all'))

def train(i):
    return hashlib.sha256(('ps3-block-01|'+i).encode()).digest()[0]<128

def data(yr):
    assert yr in SHAS and yr+1<2026
    src = RAW / f'mp{yr}.csv'
    with src.open(encoding='utf-8-sig') as f:
        rows=list(csv.DictReader(f))
    freq=Counter(r['playerId'] for r in rows)
    stats=dict(season=yr,all_rows=len(rows),duplicate=0,bad_units=0,invalid=0,no_exposure=0,forwards=0,defenders=0)
    out={}
    for x in rows:
        i=x['playerId']
        assert i.isdigit() and int(x['season'])==yr and x['sha']==SHAS[yr] and x['situation']=='all'
        if freq[i]!=1:
            stats['duplicate']+=1
            continue
        if any(not x[k] or not float(x[k]).is_integer() for k in KEYS[5:]):
            stats['bad_units']+=1
            continue
        gp,sec,b,a,ba,ua=[int(float(x[k])) for k in KEYS[5:]]
        if not (0<gp<=90 and sec>0 and 0<=b<=ba<=a and ba+ua==a):
            stats['invalid']+=1
            continue
        if not a:
            stats['no_exposure']+=1
            continue
        assert x['position'] in ('C','F','LW','RW','L','R','D')
        pos='D' if x['position']=='D' else 'F'
        stats['forwards' if pos=='F' else 'defenders']+=1
        out[i]=dict(gp=gp,sec=sec,minutes=sec/60,blocks=b,attempts=a,team_blocks=ba,per60=3600*b/sec,
                    exposure60=3600*a/sec,per100=100*b/a,pos=pos,line=int(x['line']),team=x['team'])
    assert sum(list(stats.values())[2:])==len(rows)
    return out,stats

def pre(yr,training):
    raw,old=data(yr),data(yr-1)
    d,prior=raw[0],old[0]
    def normalize(source):
        v=np.array([r['per60'] for i,r in source.items() if train(i) and r['pos']=='F' and r['minutes']>=.48*145])
        assert len(v)>=18
        return float(np.median(v)), max(.48,float(np.std(np.clip(v,*np.percentile(v,[3,97])))))
    nm,pm=normalize(d),normalize(prior)
    def signal(r,norm,lag):
        z=max(-2.7,min(2.7,(r['per60']-norm[0])/norm[1]))
        exposure=min(r['minutes'],435)*(.78**lag)
        return round(z,5)*round(exposure,5),round(exposure,5),min(r['gp'],65)*(.38**lag)
    eligible={i:r for i,r in d.items() if train(i)==training and r['pos']=='F'}
    feats={}
    for i,r in eligible.items():
        if r['minutes']<180:continue
        z,w,practice=signal(r,nm,0)
        has=i in prior and prior[i]['pos']=='F'
        if has:
            a,b,c=signal(prior[i],pm,1)
            z+=a;w+=b;practice+=c
        neutral=82.4-min(8.5,max(0,27-practice)*.32)-2
        core=max(1,min(99,math.floor(neutral+12.8*z/(145+w)+.5)))
        feats[i]=(r['per60'],r['minutes'],core,r['per100'],r['exposure60'],int(not has))
    return feats,[old[1],raw[1]],dict(split='train' if training else 'test',last_year=yr,ids=len(eligible),
        short_past=len(eligible)-len(feats),past_ok=len(feats),no_earlier=sum(x[-1] for x in feats.values()))
def target(feats,yr,flow):
    d,audit=data(yr)
    y={i:d[i]['per60'] for i in feats if i in d and d[i]['pos']=='F' and d[i]['minutes']>=180}
    flow.update(absent_or_invalid=sum(i not in d for i in feats),not_F=sum(i in d and d[i]['pos']!='F' for i in feats),
        short_future=sum(i in d and d[i]['pos']=='F' and d[i]['minutes']<180 for i in feats),
        tested=len(y),single_past=sum(feats[i][-1] for i in y),future_minutes=round(sum(d[i]['minutes'] for i in y),2),
        future_blocks=sum(d[i]['blocks'] for i in y))
    assert len(y)>=30 and len(y)+flow['absent_or_invalid']+flow['not_F']+flow['short_future']==len(feats)
    return y,audit
def predict():
    fit,inputs,flow=pre(2013,True)
    y,audit=target(fit,2014,flow)
    future,history,testflow=pre(2017,False)
    assert not(set(fit)&set(future)) and 2014<2016<2017<2018<2021
    x=np.array([fit[i] for i in y],float)
    labels=np.array(list(y.values()))
    q=np.array(list(future.values()),float)
    base=np.mean(x[:,0])
    def calibrated(cols):
        def design(x):return np.column_stack([np.ones(len(x)),x[:,cols]])
        coefficients=np.linalg.lstsq(design(x),labels,rcond=None)[0]
        return np.maximum(0,design(q)@coefficients)
    p=dict(past=q[:,0],smoothed=(q[:,0]*q[:,1]+180*base)/(q[:,1]+180),
           formula=calibrated([2]),exposure=calibrated([2,3,4]))
    assert all(np.isfinite(v).all() for v in p.values())
    # Original PowerShell write used LF between lines and one CRLF terminator.
    plan=(HERE/'PLAN.md').read_text(encoding='utf8').removesuffix('\n').encode('utf8')+b'\r\n'
    assert hashlib.sha256(plan).hexdigest()=='0f34b540eb747d9806eb06c31acae537c70465ffcdc76c077e8a0fa40777b40d'
    lock=hashlib.sha256(plan+','.join(future).encode()+np.column_stack(list(p.values())).tobytes()).hexdigest()
    return future,p,inputs+[audit]+history,flow,testflow,lock
def evaluate():
    lockfile=RAW/'sealed.txt'
    assert not (RAW/'evaluated.txt').exists(), 'Control already opened. See results.csv.'
    future,p,audits,trainflow,testflow,lock=predict()
    assert lockfile.read_text().strip()==lock
    with (RAW/'evaluated.txt').open('x') as f:f.write(lock+'\n')
    y,audit=target(future,2018,testflow)
    audits.append(audit)
    marker=np.array([i in y for i in future])
    y=np.array(list(y.values()))
    p={k:v[marker] for k,v in p.items()}
    idx=np.argsort(y,kind='stable')
    n=len(y);t=math.ceil(n/10)
    sample=np.random.default_rng(31220).integers(0,n,(2000,n))
    result=[]
    for model,z in p.items():
        err=z-y
        gain=np.abs(err)-np.abs(p['exposure']-y)
        lo,hi=np.percentile(np.mean(gain[sample],axis=1),[2.5,97.5])
        result.append(dict(model=model,n=n,unit='блоки / 60 мин',mae=np.abs(err).mean(),bias=err.mean(),sd_actual=y.std(),
            sd_fit=z.std(),tail_n=t,low_bias=err[idx[:t]].mean(),high_bias=err[idx[-t:]].mean(),
            gain_exposure=gain.mean(),low95=lo,high95=hi,gain_pct=100*gain.mean()/np.abs(err).mean()))
    write(OUT/'results.csv',result)
    write(OUT/'flow.csv',[trainflow,testflow])
    write(OUT/'inputAudit.csv',audits)
    print(result,trainflow,testflow)
if __name__=='__main__':
    mode=sys.argv[1]
    if mode=='extract':extract(Path(sys.argv[2]))
    elif mode=='prepare':
        obj=predict()
        print(obj[2:])
        (RAW/'sealed.txt').write_text(obj[-1]+'\n')
    elif mode=='evaluate':evaluate()
    else:raise SystemExit('extract <dir> / prepare / evaluate')
