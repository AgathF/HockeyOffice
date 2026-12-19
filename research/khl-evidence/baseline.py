"""Only read existing local snapshots. A player's registration ID need not be their rating ID."""
import csv, json, hashlib, sys, re
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
L=HERE/'local'
V3=ROOT/'Research-PlayerSkills-v3/research/skills3/local/stage'
V4=ROOT/'Research-PlayerSkills-v4/research/skills4/local'
V5=ROOT/'Research-PlayerSkills-v5/research/skills5/local'
G31=ROOT/'Data-G31-v2/private/baseline/snapshot'
BASE='de7601da82b420c93eae58d286f0cca9782f7704'
CUT='2026-08-01'
inputs={}
tables={}
def pin(f):
    if f not in inputs:
        inputs[f]=hashlib.sha256(f.read_bytes()).hexdigest()
    return f
def lines(f):
    with pin(f).open(encoding='utf-8-sig') as h:
        yield from map(json.loads,h)
def read(f,sep=','):
    if f.parent==V4:
        src=pin(V4/'stage4'/(f.stem+'.jsonl'))
        assert inputs[src]==inventory[f.stem]['source_sha256'],f
        for row in lines(src):
            yield {k:'' if v is None else str(v) for k,v in row.items()}
        return
    with pin(f).open(encoding='utf-8-sig',newline='') as h:
        yield from csv.DictReader(h,delimiter=sep)
def saved(name):
    if name=='ReviewSources':
        # The review notes are an auxiliary JSONL, not part of the 39 published Parquet tables.
        return list(lines(V5/'ReviewSources.jsonl'))
    src=pin(V5/'parquet'/(name+'.parquet'))
    cache=pin(L/'cache'/(name+'.jsonl'))
    index=json.loads((L/'cache/cache.json').read_text(encoding='utf8'))
    assert index[name]==[inputs[src],inputs[cache]],name
    return list(lines(cache))
def save(name,rows):
    rows=list(rows)
    assert rows,name
    keys=list(dict.fromkeys(k for row in rows for k in row))
    (L/'tables').mkdir(exist_ok=True)
    (L/'csv').mkdir(exist_ok=True)
    with (L/'tables'/(name+'.jsonl')).open('w',encoding='utf8',newline='\n') as h, (L/'csv'/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as out:
        w=csv.DictWriter(out,keys)
        w.writeheader()
        for row in rows:
            w.writerow(row)
            h.write(json.dumps({k:row.get(k) for k in keys},ensure_ascii=False,allow_nan=False)+'\n')
    tables[name]=len(rows)
def by(rs,k='id'):
    idx={x[k]:x for x in rs}
    assert len(rs)==len(idx)
    return idx
def split(x):return x.split('|') if x else []
def number(x):
    if x in (None,''):return None
    return int(float(x)) if float(x).is_integer() else float(x)
def take(x,s):return {k:x[k] for k in s.split()}
def group(x):
    return x['league'] if x['league']!='NHL' or x['status'] in ('regular','bench','reserve') else None
def checkdate(d):
    if d:assert date.fromisoformat(d).isoformat()<CUT,d
pin(V5/'parquet/manifest.json')
inventory=by(saved('Inventory'),'table')
for t in ('History','HistoryReview','RuExtra','RuSeasons','Cohorts','HistoryAliases','RuQueries'):
    f=pin(V4/'parquet'/(t+'.parquet'))
    assert inputs[f]==inventory[t]['sha256'],t
profiles=by(saved('Profiles51'))
people=by(saved('People51'),'rating_id')
missing=by(saved('MissingSkills'))
aliases={x['id']:x['rating_id'] for x in read(V4/'HistoryAliases.csv')}
holds=set(profiles)-set(aliases)
assert holds=={'sim100041','sim100254','sim100386','vhl44424','nhl8485673'}
aliases.update({i:profiles[i]['rating_id'] for i in holds})
assert all(aliases[i]==x['rating_id'] for i,x in profiles.items())
cohort=by(list(read(V4/'Cohorts.csv')))
ev=defaultdict(dict)
for x in saved('Evidence'):
    r,k=x['rating_id'],x['skill']
    assert aliases[x['id']]==r
    if k in ev[r]:
        assert x['grade51']==ev[r][k]['grade51'],(r,k)
    if k not in ev[r] or x['id']==r:ev[r][k]=x
clubs={i:x for i,x in profiles.items() if group(x)}
per_league={lg:{x['rating_id']:x for i,x in clubs.items() if group(x)==lg} for lg in ('KHL','VHL','NHL')}
khl=per_league['KHL']
assert len(khl)==554 and Counter(x['position'] for x in khl.values())=={'F':321,'D':177,'G':56}
assert [len(x) for x in per_league.values()]==[554,878,996]
def grade(r,k):return ev[r].get(k,{}).get('grade51')
def baseline(x):
    r,i=x['rating_id'],x['id']
    gaps=[k for k,y in ev[r].items() if y['grade51']=='E']
    assert set(gaps)==set(split(missing[i]['unknown']))==set(split(x['missing'])),i
    return dict(**take(x,'id rating_id name league club position status'),age=people[r]['age'],
                bottom_v4=int(cohort[i]['bottom']),gp25=number(x['gp25']),toi25=number(x['toi25']),
                speed=grade(r,'speed'),g_stick=grade(r,'g_stick'),g_behind_net=grade(r,'g_behind_net'),
                missing_n=len(gaps),missing='|'.join(gaps))
base=[baseline(x) for x in khl.values()]
for k,counts in [('speed',{'E':425,'A':73}),('g_stick',{'B':17,'E':39}),('g_behind_net',{'E':56})]:
    actual=Counter(x[k] for x in base if x[k])
    assert actual==counts,(k,actual)
save('Baseline554',base)
if __name__=='__main__':
    print('KHL',len(base),'IDs differing from canonical',sum(x['id']!=x['rating_id'] for x in base))
    for k in ('speed','g_stick','g_behind_net'):print(k,Counter(x[k] for x in base if x[k]))
