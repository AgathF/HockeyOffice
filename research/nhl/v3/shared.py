"""Paths, immutable v2 inputs and UTF-8 research tables. Run with Python 3.12."""
import csv, json, os, sys, re, hashlib, subprocess, shutil, datetime as dt
from collections import Counter, defaultdict
from pathlib import Path
HERE=Path(__file__).resolve().parent
NHL=HERE.parent
LOCAL=NHL/'local'
BASE=Path(os.environ.get('NHL_V2',NHL.parents[2]/'Research-NHL-v2/research/nhl/local/NHL-Opening-v2')).resolve()
INPUT=BASE/'exports/csv'
NAME='NHL-Opening-v3'
OUT=LOCAL/NAME
CSV=OUT/'exports/csv'
WORK=LOCAL/'stage3'
REPORT=OUT/'reports'
PIN='06c871b786b65c8ac5dadfc105bc81d32d4f920e'
DAY='2026-08-01'
YEAR='20262027'
BRANCH='research/nhl-data-v3'
PARTS=('roster','finance','stats','skills','scale','staff_media')
for path in (CSV,WORK,REPORT):path.mkdir(parents=True,exist_ok=True)
assert __debug__ and BASE!=OUT.resolve() and sys.flags.optimize==0

def sha(path):
    with open(path,'rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def load(path):return path.read_text(encoding='utf-8-sig')
def data(path):return json.loads(load(path))
def save(path,obj):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(json.dumps(obj,ensure_ascii=False,indent=2,allow_nan=False)+'\n',encoding='utf-8',newline='\n')
def rows(name,folder=CSV):
    with (folder/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:
        yield from csv.DictReader(f,delimiter=';')
def read(name,folder=CSV):return list(rows(name,folder))
def index(name,key='nhl_id',folder=CSV):
    items=read(name,folder); result={x[key]:x for x in items}
    assert '' not in result and len(result)==len(items),(name,key)
    return result
def write(name,items,folder=CSV):
    seq=list(items);assert seq,name
    folder.mkdir(exist_ok=True,parents=True)
    with (folder/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=dict.fromkeys(k for r in seq for k in r),delimiter=';',lineterminator='\n')
        w.writeheader();w.writerows(seq)
def copy(src,dst,key=None):
    assert src.is_file() and not src.is_symlink(),src
    value=sha(src);assert not key or value==key,src
    dst.parent.mkdir(exist_ok=True,parents=True)
    if not dst.is_file() or sha(dst)!=value:shutil.copyfile(src,dst)
    assert sha(dst)==value,dst
    return value
def previous():
    m=data(BASE/'manifest.json')
    assert m['cutoff']==DAY and m['table_count']==130 and m['full_database_metrics']['org']==1304
    return m['tables']
def base_files():
    for t in previous():
        src=t['name']
        yield INPUT/(src+'.csv'), t['csv_sha256']
        yield BASE/t['layer']/(src+'.parquet'),t['sha256']
def initialize():
    for f,h in base_files():assert sha(f)==h,f
    for r in rows('Portraits',INPUT):
        if r['file_path']:
            assert r['file_path']=='media/webp/'+Path(r['file_path']).name
            copy(BASE/r['file_path'],OUT/r['file_path'],r['sha256'])
    for f in (LOCAL/'scale').glob('*.csv'):copy(f,OUT/'raw/scale'/f.name)
    print('v2 reference SHA-256 verified for 130 CSV and 130 Parquet files.',flush=True)
def parts(selected):
    for part in PARTS:
        if part in selected:
            print('Building',part,flush=True)
            subprocess.run([sys.executable,str(HERE/part/(part+'.py')),str(INPUT),str(CSV)],cwd=NHL,check=True)
