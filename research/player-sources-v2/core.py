"""Shared paths and immutable input/output helpers. Only local/ and outputs/ are written."""
from pathlib import Path
from collections import Counter, defaultdict
import csv, json, hashlib, os, urllib.request, time
here=Path(__file__).resolve().parent
root=here.parents[2]
local=here/'local'
tables=local/'tables'
tables.mkdir(parents=True,exist_ok=True)
ev=root/'Research-KHL-Evidence-v1/research/khl-evidence/local'
v5=root/'Research-PlayerSkills-v5/research/skills5/local'
v4=root/'Research-PlayerSkills-v4/research/skills4/local/stage4'
v3=root/'Research-PlayerSkills-v3/research/skills3/local/stage'
community=root/'Research/CommunitySources-v1'
out=here/'outputs/player-sources-v2'
out.mkdir(parents=True,exist_ok=True)
def lines(p):
    with p.open(encoding='utf-8-sig') as f:
        for x in f:
            if x.strip(): yield json.loads(x)
def read(t,d=tables):return lines(d/(t+'.jsonl'))
def evidence(t):return read(t,local/'evidence')
def enc(x):return json.dumps(x,ensure_ascii=False,allow_nan=False,separators=(',',':'))
def save(t,seq):
    p=tables/(t+'.jsonl')
    n=0
    with p.with_suffix('.tmp').open('w',encoding='utf8',newline='\n') as f:
        for row in seq:
            f.write(enc(row)+'\n')
            n+=1
    assert n,t
    p.with_suffix('.tmp').replace(p)
    print(t,n)
def rows(p):
    with p.open(encoding='utf-8-sig',newline='') as f:yield from csv.DictReader(f)
def filehash(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def get(folder,f,repo,rev,path,blob):
    p=local/folder/f
    p.parent.mkdir(parents=True,exist_ok=True)
    if not p.exists():
        if os.getenv('HO_OFFLINE')=='1':raise FileNotFoundError(p)
        url=f'https://raw.githubusercontent.com/{repo}/{rev}/{path}'
        with urllib.request.urlopen(url,timeout=100) as response:
            data=response.read()
        time.sleep(1)
    else:data=p.read_bytes()
    assert hashlib.sha1(b'blob '+str(len(data)).encode()+b'\0'+data).hexdigest()==blob,(p,'Git blob mismatch')
    if not p.exists():
        p.with_suffix('.tmp').write_bytes(data)
        p.with_suffix('.tmp').replace(p)
    return p
def profiles():
    return {x['rating_id']:x for x in read('Profiles51',v5) if x['scope']=='1' and (x['league']!='NHL' or x['status'] in {'regular','bench','reserve'})}
