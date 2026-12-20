"""Read the pinned v2 and v5.1 inputs. No writes outside this directory."""
from pathlib import Path
import json, csv, hashlib, math, sys, os, statistics as st
from collections import Counter, defaultdict
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
PRE=ROOT/'Research-PlayerSources-v2/research/player-sources-v2/local'
V5=ROOT/'Research-PlayerSkills-v5/research/skills5/local'
V4=ROOT/'Research-PlayerSkills-v4/research/skills4/local/stage4'
NHL=ROOT/'Research-NHL-v3/research/nhl/local'
L=HERE/'local'
T=L/'tables'
OUT=HERE/'outputs/player-sources-v21'
for d in (T,OUT):d.mkdir(parents=True,exist_ok=True)
def enc(x):return json.dumps(x,ensure_ascii=False,allow_nan=False,separators=(',',':'))
def lines(p):
    with p.open(encoding='utf-8-sig') as f:
        for x in f:
            if x.strip():yield json.loads(x)
def read(t,d=T):return lines(d/(t+'.jsonl'))
def old(t):return read(t,PRE/'tables')
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def save(t,seq,d=T):
    p=d/(t+'.jsonl')
    n=0
    with p.with_suffix('.tmp').open('w',encoding='utf8',newline='\n') as f:
        for row in seq:f.write(enc(row)+'\n');n+=1
    assert n,t
    p.with_suffix('.tmp').replace(p)
    print(t,n,flush=True)
def csvout(p,rows):
    rows=list(rows)
    with p.open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),delimiter=';')
        w.writeheader();w.writerows(rows)
def checkpoint(s):
    p=L/'progress.json'
    done=json.loads(p.read_text(encoding='utf8')) if p.exists() else {}
    done[s]={q.stem:sha(q) for q in sorted(T.glob('*.jsonl'))}
    p.write_text(json.dumps(done,indent=2),encoding='utf8')
def key(x):return x['rating_id'],x['skill']
def index(seq,k='rating_id'):return {x[k]:x for x in seq}
def start():
    manifest=json.loads((PRE/'parquet/manifest.json').read_text(encoding='utf8'))
    assert len(manifest)==87 and all(x['codec']=='ZSTD' for x in manifest)
    inputs=[]
    for x in manifest:
        p=PRE/'parquet'/(x['table']+'.parquet')
        assert sha(p)==x['sha256']
        stamp=json.loads(p.with_suffix('.verified.json').read_text(encoding='utf8'))
        q=PRE/'tables'/(x['table']+'.jsonl')
        assert stamp['file']==x and sha(q)==stamp['input']
        inputs.append(dict(path=q.relative_to(ROOT).as_posix(),sha256=stamp['input'],parquet=x['sha256'],rows=x['rows']))
    for x in old('CatalogInputs'):
        q=ROOT/x['source_path']
        assert q.exists() and sha(q)==x['sha256'],q
    for q in (V5/'Profiles51.jsonl',V5/'Evidence.jsonl',V4/'RuSeasons.jsonl',NHL/'stats/nhl_onice.csv'):
        inputs.append(dict(path=q.relative_to(ROOT).as_posix(),sha256=sha(q)))
    save('Inputs21',inputs)
    pl=index(old('Players'))
    ids={p['id'] for p in pl.values()}
    pf=index(r for r in read('Profiles51',V5) if r['id'] in ids)
    assert len(ids)==len(pl)==len(pf)==2428 and Counter(r['league'] for r in pf.values())==dict(KHL=554,VHL=878,NHL=996)
    reg=index(old('Registry'),'source_id');ap=index(old('AppliedSources'),'source_id')
    assert len(reg)==134 and len(ap)==19
    ev={key(x):x for x in read('Evidence',V5) if x['id'] in ids}
    base={key(x):x for x in old('Baseline')}
    assert len(base)==65960 and base.keys()==ev.keys()
    raw=defaultdict(Counter); feeds=defaultdict(set); keys=set(); by=Counter()
    for x in old('FactIndex'):
        k=key(x); assert x['grade51']==base[k]['grade'] and x['source_id'] in reg
        keys.add(x['fact_key']);raw[k][x['kind']]+=1;by[x['source_id']]+=1
        feeds[k].add(x['source_id'])
    assert len(keys)==sum(by.values())==257434 and by=={i:x['n'] for i,x in ap.items()}
    stats=defaultdict(Counter); cells=[]; people=defaultdict(Counter); gaps=[]
    for (rid,sk),x in base.items():
        p=pf[rid];k=rid,sk;y=ev[k];g=x['grade'];c=raw[k]
        assert int(p[sk])==y['v51'] and y['grade51']==g and x['id']==p['id']
        n=sum(c.values())-c['context'];e=int(g=='E')
        f=dict(total=1,E=e,remaining=int(e and not n),E_direct=int(e and c['direct']>0),E_signal=int(e and n>0),
            all_signal=int(n>0),only_context=int(not n and c['context']>0),no_link=int(not c),weak_D=int(g=='D' and not n))
        people[rid].update(f);stats[p['league'],p['position'],sk,x['label']].update(f)
        row=dict(rating_id=rid,league=p['league'],position=p['position'],skill=sk,label=x['label'],grade=g,before=int(p[sk]),weight=y['weight'],features51=x['features'],extra51=x['extra'],ref51=x['ref'],sources20=' '.join(sorted(feeds[k])),signal20=n,**{a+'20':c[a] for a in ('direct','tracking','proxy','context')})
        cells.append(row)
    for (lg,pos,sk,label),c in sorted(stats.items()):gaps.append(dict(league=lg,position=pos,skill=sk,label=label,**c))
    pop=[]
    for rid,c in people.items():
        p=pf[rid];n=c['all_signal'];category='signal' if n else ('context' if c['only_context'] else 'none')
        assert n==pl[rid]['usable'] and c['total']==(20 if p['position']=='G' else 28)
        pop.append(dict(rating_id=rid,name=p['name'],league=p['league'],position=p['position'],club=p['club'],status=p['status'],group20=category,**c))
    assert Counter(x['group20'] for x in pop)==dict(signal=2250,context=48,none=130)
    assert {x['rating_id'] for x in pop if x['group20']!='signal'}==set(index(old('NoSignal')))
    assert [sum(x[t] for x in gaps) for t in ('E','E_signal','E_direct','remaining','all_signal')]==[22123,1211,7,20912,7054]
    save('People20',pop);save('Gaps20',gaps);save('Cells20',cells);save('Profiles51',pf.values())
    csvout(HERE/'gaps20.csv',gaps)
    for lg in 'KHL VHL NHL'.split():
        for pos in 'FDG':
            print(lg,pos,sum(x['remaining'] for x in gaps if (x['league'],x['position'])==(lg,pos)))
    checkpoint('base')
if __name__=='__main__':start()
