"""Resume individual modules using local snapshots. No game operations."""
from core import *
import subprocess,sys,argparse
stages={
    'inputs':['parquet.mjs inputs','baseline.py','catalog.py'],
    'khl':['g01.py --fetch','names.py','gaps.py','g01.py','g02.py','events.py','validation.py','g03.py'],
    'vhl':['vhl.py'],
    'nhl':['nhl_extra.py','nhl.py','reserve.py'],
    'index':['reconcile.py','integrate.py','registry_v2.py','speed_prior.py','views.py'],
    'parquet':['parquet.mjs outputs'],
    'excel':['book.mjs','finish.py'],
    'check':['verify.py'],
    'reports':['reports.py'],
    'deliver':['package.py']
}
cli=argparse.ArgumentParser(description=__doc__)
cli.add_argument('--start',choices=stages,default='inputs')
cli.add_argument('--stop',choices=stages,default='deliver')
cli.add_argument('--node',default=os.getenv('HO_NODE','node'))
cli.add_argument('--offline',action='store_true',help='Fail on a cache miss, without making HTTP requests.')
args=cli.parse_args()
order=list(stages)
assert order.index(args.start)<=order.index(args.stop)
if args.offline:os.environ['HO_OFFLINE']='1'
os.environ['PYTHONUTF8']='1'
for stage in order[order.index(args.start):order.index(args.stop)+1]:
    if stage=='vhl' and (local/'vhl/inputs.json').exists():stages[stage].insert(0,'vhl.py --verify')
    for command in stages[stage]:
        a=command.split()
        if args.offline and a[0] in ('reserve.py','g02.py'):a.append('--offline')
        runtime=[args.node,'--max-old-space-size=6200'] if a[0].endswith('.mjs') else [sys.executable,'-B']
        print('>>>',stage,command,flush=True)
        subprocess.run(runtime+a,cwd=here,check=True)
        (local/'checkpoint.json').write_text(enc(dict(stage=stage,completed=command)),encoding='utf8')
