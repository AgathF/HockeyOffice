from pathlib import Path
import csv, json, os, hashlib, sys, shutil, datetime as dt
from collections import Counter, defaultdict
HERE=Path(__file__).resolve().parent
NHL=HERE.parent
LOCAL=NHL/'local'
BASE=Path(os.environ.get('NHL_V1',NHL.parents[2]/'Research-NHL-v1/research/nhl/local/NHL-Opening-v1'))
OUTPUT=LOCAL/'NHL-Opening-v2'
CSV=OUTPUT/'exports/csv'
WORK=LOCAL/'stage2'
DAY='2026-08-01'
YEAR='20262027'
PIN='35c07dbffa9025de267ef373a40b00ef92c0f3c0'
BRANCH='research/nhl-data-v2'
VERSION='NHL-Opening-v2'
def sha(f):
    with open(f,'rb') as g:return hashlib.file_digest(g,'sha256').hexdigest()
def savejson(path,obj):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(json.dumps(obj,ensure_ascii=False,indent=2,allow_nan=False)+'\n',encoding='utf-8')
def readjson(f):return json.loads(f.read_text(encoding='utf-8-sig'))
def read(name,src=CSV):
    with (src/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f,delimiter=';'))
def write(name,rows,folder=CSV):
    folder.mkdir(exist_ok=True,parents=True)
    rows=list(rows)
    assert rows,name
    with (folder/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        out=csv.DictWriter(f,dict.fromkeys(k for row in rows for k in row),delimiter=';',lineterminator='\n')
        out.writeheader();out.writerows(rows)
def index(name,key='nhl_id',src=CSV):
    rows=read(name,src)
    z={r[key]:r for r in rows}
    assert len(z)==len(rows),name
    return z
def cash(x):return int(round(float(x or '0')))
def yn(x):return int(bool(x))
def multi(s):return '|'.join(x for x in s if x)
