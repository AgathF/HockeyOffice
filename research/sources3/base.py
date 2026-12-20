"""PlayerSources v3. Private inputs are read in place. No game, training or network calls."""
import csv, hashlib, json, math, statistics as st
from collections import Counter, defaultdict
from pathlib import Path
import numpy as np
B=Path(__file__).resolve().parent
H=B.parents[2]
L=B/'local'
T=L/'tables'
O=B/'outputs'
for d in (T,O): d.mkdir(parents=True,exist_ok=True)
V=H/'Research-PlayerSkills-v6/research/skills6/local/tables'
U=H/'Research-PlayerSources-v21/research/player-sources-v21/local/tables'
W=H/'Research-PlayerSkills-v4/research/skills4/local'
Y=H/'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
P=H/'Research-PlayerSkills-v5/research/skills5/local'
RC=H/'Work-042-RC6-Staff'
CUTOFF='2026-08-01T00:00:00+03:00'
def enc(row):
    return json.dumps(row,ensure_ascii=False,allow_nan=False,separators=(',',':'),default=lambda x:x.item())
def sha(f):
    with open(f,'rb') as h:return hashlib.file_digest(h,'sha256').hexdigest()
def rows(t,p=V):
    with (p/(t+'.jsonl')).open(encoding='utf-8-sig') as f:
        for line in f:
            if line.strip():yield json.loads(line)
def load(t):return list(rows(t,T))
def csvin(path,sep=','):
    with open(path,encoding='utf-8-sig',newline='') as f:yield from csv.DictReader(f,delimiter=sep)
def outcsv(path,items,sep=';'):
    items=list(items)
    assert items
    with open(path,'w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(dict.fromkeys(k for x in items for k in x)),delimiter=sep,lineterminator='\n')
        w.writeheader();w.writerows(items)
def save(t,items):
    with (T/(t+'.jsonl')).open('w',encoding='utf-8',newline='\n') as f:
        for x in items:f.write(enc(x)+'\n')
def idx(items,k='rating_id'):
    d={}
    for x in items:
        z=x[k] if isinstance(k,str) else k(x)
        assert z not in d,z
        d[z]=x
    return d
def key(x):return x['rating_id'],x['skill']
def intmark(x):return math.floor(x+.5000000001)
def take(x,s):return {k:x.get(k) for k in s.split()}
def dist(x):
    x=np.array(x)
    n=x.shape[-1]
    return np.sqrt(np.maximum(0,(x*x).sum(axis=-1)*n-x.sum(axis=-1)**2))/n
def compact(t,p=V):return idx(rows(t,p))
