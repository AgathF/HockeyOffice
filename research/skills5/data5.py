"""Private data stays in local. All versions use rating_id, never a row index."""
import base64,csv,hashlib,json,gzip,sys,math,statistics,os
from collections import defaultdict, Counter
from pathlib import Path
from datetime import date
import numpy as np
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
L=HERE/'local'
L.mkdir(exist_ok=True)
V=ROOT/'Research-PlayerSkills-v4/research/skills4/local'
B=ROOT/'Research-PlayerSkills-v3/research/skills3'
P=ROOT/'Work-G342-Skills/artifacts'
G=ROOT/'Work-G343-Skills'
sys.dont_write_bytecode=True
sys.path[:0]=[str(HERE.parent/'skills4'),str(B)]
import model4 as m
def read(p):
    with open(p,encoding='utf-8-sig',newline='') as f: yield from csv.DictReader(f)
def table(n):return read(V/(n+'.csv'))
def idx(rs,k='id'):return {x[k]:x for x in rs}
def jl(p):
    with open(p,encoding='utf8') as f:yield from map(json.loads,f)
def dump(n,rs):
    dest=L/(n+'.jsonl')
    with dest.with_suffix('.tmp').open('w',encoding='utf8',newline='\n') as f:
        for a in rs: f.write(json.dumps(a,ensure_ascii=False,allow_nan=False,separators=(',',':'),default=lambda x:x.item())+'\n')
    dest.with_suffix('.tmp').replace(dest)
def saved(n):return jl(L/(n+'.jsonl'))
def sha(b):return hashlib.sha256(b).hexdigest()
def pct(x):return round(x,4)
def age(i,start=2026):
    b=m.people[i]['birth']
    if not b or len(b)!=10:return None
    d=date.fromisoformat(b)
    return start-d.year-int((d.month,d.day)>(8,1))
def band(a):
    if a==None:return '?'
    return ['<20','20–22','23–25','26–29','30–33','34+'][sum(a>=k for k in (20,23,26,30,34))]
def group(p):
    return p['league'] if p['league']!='NHL' or p['status'] in ('regular','bench','reserve') else 'UFA' if p['status']=='dated_UFA' else 'archive'
def fields(p):return m.GK if p=='G' else m.SK
def active(g):return g in ('KHL','VHL','NHL')
def val(x):return float(x) if x not in (None,'') else None
TOTAL=3760
keys=sorted(set(map(m.rid,m.people)))
held=set(keys[::5])
prof=idx(table('Profiles'))
cohort=idx(table('Cohorts'))
def unpack(path):
    raw=gzip.decompress(path.read_bytes())
    rows=[line.split('|') for line in raw.decode().splitlines()]
    return raw,rows[:3],{a[0]:a for a in rows[3:]}
raw,h,pack=unpack(P/'Skills342.gz')
assert sha(raw)=='3756039b2a02b3a96427b7316ecf7d6df095981c5b6c7e3a035994bee6275a81'
assert h[1:]==[m.SK,m.GK] and len(pack)==len(prof)==TOTAL and len(keys)==3623
def freeze():
    man=json.loads((V/'parquet/manifest.json').read_text())
    assert len(man['files'])==83
    for t in man['files']:
        assert sha((V/'parquet'/(t['table']+'.parquet')).read_bytes())==t['sha256']
    dump('Inventory',({k:f[k] for k in ('table','rows','codec','sha256','source_sha256')} for f in man['files']))
    baseline=idx(m.old('BaselinePotential'))
    before=idx(m.old('OpeningProfiles'))
    rows=[];seen={}
    for i,r in pack.items():
        p=prof[i];j=r[2];kind=r[3];a=age(i)
        assert j==m.rid(i)==p['rating_id'] and r[1]==p['league'] and kind==p['position']
        assert bytes(int(p[k]) for k in fields(kind))==base64.b64decode(r[15])
        assert r[11]==p['overall100'] and int(r[11])==m.score({k:int(p[k]) for k in fields(kind)},kind)
        assert r[10]==p['grades'] and r[23:]==[p['contact'],p['decisiveness']]
        assert seen.setdefault(j,r[10:18])==r[10:18]
        old=baseline[i]['original'];assert round(old*1000)==int(r[12])
        v3=before[i]['overall']
        rows.append(dict(id=i,rating_id=j,name=p['name'],league=group(p),position=kind,age=a,age_group=band(a),test=j in held,
             old_level=v3,v4=int(r[11])/100,original=old,transfer=round(old-v3,3),peak=int(r[17]),legacy_G42=val(cohort[i]['old'])))
    assert Counter(row['league'] for row in rows)==dict(KHL=554,VHL=878,NHL=996,UFA=14,archive=1318)
    dump('Baseline',rows)
    dump('Splits',[dict(rating_id=i,held=i in held) for i in keys])
    print('v4:',len(rows),len(seen),'holdout',len(held))
if __name__=='__main__':freeze()
