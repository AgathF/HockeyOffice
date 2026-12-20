"""PlayerSkills v6. All files with observations stay in local/."""
from pathlib import Path
import csv, json, math, sys, os, re, hashlib, subprocess
from collections import defaultdict, Counter
import numpy as np
HERE=Path(__file__).resolve().parent
HOME=HERE.parents[2]
S=HOME/'Research-PlayerSources-v21/research/player-sources-v21'
V=S/'local/tables'
P=HOME/'Research-PlayerSkills-v5/research/skills5/local'
N=HOME/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/raw/v2/skills'
RC=HOME/'Work-042-RC5-Country'
REV='2f768e4a1dd9447fb4ca03104e5ccb1ad1597568'
L=HERE/'local'
T=L/'tables'
O=HERE/'outputs/skills6'
for d in (T,O):d.mkdir(parents=True,exist_ok=True)
def lines(path):
    with path.open(encoding='utf-8-sig') as f:
        for x in f:
            if x.strip():yield json.loads(x)
def read(name,folder=V):return lines(folder/(name+'.jsonl'))
def enc(x):return json.dumps(x,ensure_ascii=False,allow_nan=False,separators=(',',':'))
def save(name,rows,folder=T):
    path=folder/(name+'.jsonl')
    with path.with_suffix('.tmp').open('w',encoding='utf8',newline='\n') as f:
        for row in rows:f.write(enc(row)+'\n')
    path.with_suffix('.tmp').replace(path)
def csvout(path,rows):
    rows=list(rows)
    with path.open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(dict.fromkeys(k for x in rows for k in x)),delimiter=';',lineterminator='\n')
        w.writeheader();w.writerows(rows)
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def idx(rows,field='rating_id'):
    out={}
    for x in rows:
        k=x[field];assert k not in out,k
        out[k]=x
    return out
def rc(file):return subprocess.check_output(['git','-C',str(RC),'show',REV+':'+file]).decode('utf-8-sig')
def checkpoint(step):
    (L/'resume.json').write_text(enc(dict(completed=step,base='822638b6ef0703ac9afd840e9174474f2a92b183')),encoding='utf8')
def key(x):return x['rating_id'],x['skill']
def rnd(v):return int(math.floor(v+.5000000001))
MERGE={'g_hands':['g_glove','g_blocker'],'concentration':['concentration','composure'],'g_concentration':['g_concentration','g_composure'],'agility':['agility','coordination'],'reception':['reception','coordination']}
DROP={'coordination','leadership','recovery','composure','g_recovery','g_composure','g_blocker'}
def kept(skills):return [('g_hands' if s=='g_glove' else s) for s in skills if s not in DROP]
def origins(s):return MERGE.get(s,[s])
def display(s,g):return {'g_hands':'Игра руками','g_balance':'Баланс'}.get(s,g[origins(s)[0]]['label'])
def pick(d,keys):return {k:d.get(k) for k in keys.split()}
def bookid(d):return pick(d,'rating_id name league position')
