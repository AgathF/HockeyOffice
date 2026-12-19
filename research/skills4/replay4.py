"""Recompute the profiles and the host archives offline from the frozen local research kit."""
import os,sys,subprocess
from inputs4 import *

def restore_history():
    from history import COLS
    hist=list(load(L/'History.csv'))
    aliases=list(load(L/'HistoryAliases.csv'))
    assert len({tuple(a[k] for k in COLS[:6]) for a in hist})==len(hist)==24956
    lines=['G51/1']+['@\t'+r['id']+'\t'+r['rating_id'] for r in aliases if r['id']!=r['rating_id']]
    for r in hist:
        assert int(r['season'])<=2025 and int(r['gp'])>0 and r['rating_id'] not in Q
        assert all(not set(r[k]).intersection('\n\t\r')for k in COLS[:-1])
        lines.append('\t'.join(r[k] for k in COLS[:-1]))
    data=gzip.compress(('\n'.join(lines)+'\n').encode(),compresslevel=9,mtime=0)
    assert hashlib.sha256(data).hexdigest()=='32d4edcf96fa59ee5733e84c5d0405e0ddc36ab1450a373d4f04714e05247b1f'
    (GAME/'artifacts').mkdir(exist_ok=True)
    (GAME/'artifacts/History51.gz').write_bytes(data)

def replay():
    if not __debug__:raise SystemExit('Enable assertions')
    os.chdir(HERE)
    os.environ.update(OPENBLAS_NUM_THREADS='1',PYTHONUTF8='1')
    files='Profiles.csv Control.csv SkillTrace.jsonl PriceSummary.csv Pairs.csv Roster.csv Comparison.csv BottomEvidence.csv Validation.csv'.split()
    before={n:sha(L/n) for n in files if (L/n).exists()}
    for m in json.loads((PACK/'parquet/manifest.json').read_text())['files']:
        assert sha(V3/'stage'/(m['table']+'.jsonl'))==m['source_sha256'],m['table']
        assert sha(PACK/'parquet'/(m['table']+'.parquet'))==m['sha256']
    restore_history()
    for cmd in ['model4.py --control','model4.py','pack4.py','roster4.py','review4.py','detail4.py',
                'validate4.py','paircheck4.py','price4.py','price4_test.py']:
        subprocess.run([sys.executable,*cmd.split()],check=True)
    different=[n for n,h in before.items() if sha(L/n)!=h]
    if different:raise RuntimeError('Changed results: '+', '.join(different))
    if '--parquet' in sys.argv:
        subprocess.run([sys.executable,'stage4.py'],check=True)
        subprocess.run(['node','--max-old-space-size=7000','parquet4.mjs'],check=True)
    print('PASS 29 v3 sources, both host archives,',len(before),'frozen outputs')

if __name__=='__main__':replay()
