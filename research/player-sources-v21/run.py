"""Restart the owner-only pipeline at a named step. No game files are used."""
from base import *
import subprocess, argparse
steps={'base':'base.py','khl':'khl/run.py','series':'khl/holdout.py','vhl':'vhl/run.py','nhl':'nhl/run.py',
       'intl':'intl/run.py','methods':'methods/run.py','panel':'panel.py','actions':'actions.py',
       'model':'model.py','compare':'compare/run.py','combine':'combine.py','review':'review.py',
       'parquet':'parquet.mjs','excel':'book.mjs','links':'finish.py','package':'package.py'}
def signature():
    return {f.name:sha(f) for f in sorted(T.glob('*.jsonl'))+[L/'views.json']}
def run():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--start',choices=steps,default='base')
    p.add_argument('--until',choices=steps,default='package')
    p.add_argument('--node',default=os.getenv('HO_NODE','node'))
    p.add_argument('--replay',action='store_true',help='compare existing tables and workbook inputs with a complete offline recalculation')
    a=p.parse_args()
    if a.replay:
        a.start='base'
        a.until='review'
        initial=signature()
        (L/'before_replay.json').write_text(enc(initial),encoding='utf8')
    s=list(steps)
    assert s.index(a.start)<=s.index(a.until)
    for k in s[s.index(a.start):s.index(a.until)+1]:
        fn=steps[k]
        command=[sys.executable,'-B',fn] if fn.endswith('.py') else [a.node,'--max-old-space-size=6144',fn]
        if k=='parquet':command.append('outputs')
        print('>>',k,flush=True)
        subprocess.run(command,check=True,cwd=HERE,env={**os.environ,'PYTHONUTF8':'1'})
        (L/'resume.json').write_text(enc(dict(completed=k,next=s[s.index(k)+1] if k!=s[-1] else None)),encoding='utf8')
    if a.replay:
        after=signature()
        diff=sorted(k for k in set(initial)|set(after) if initial.get(k)!=after.get(k))
        print('Replay',len(after)-1,'tables and views, differences:',diff)
        (L/'replay.json').write_text(enc(dict(hashes=after,differences=diff)),encoding='utf8')
        assert not diff
if __name__=='__main__':run()
