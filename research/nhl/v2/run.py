"""Incremental NHL research refresh. All writes stay in the v2 worktree."""
from common import *
import subprocess
def run():
    assert BASE.resolve()!=OUTPUT.resolve() and BASE.name=='NHL-Opening-v1'
    assert readjson(BASE/'manifest.json')['cutoff']==DAY
    allnames=sorted((BASE/'exports/csv').glob('*.csv'))
    assert len(allnames)==104
    CSV.mkdir(parents=True,exist_ok=True);WORK.mkdir(parents=True,exist_ok=True)
    for f in allnames:shutil.copyfile(f,CSV/f.name)
    (OUTPUT/'media/webp').mkdir(parents=True,exist_ok=True)
    parts=['bios','roster','contracts','skills','scale','staff','media']
    owners={}
    for part in parts:
        builder=HERE/part/'build.py'
        if '--draft' in sys.argv and not builder.exists():continue
        out=WORK/part
        out.mkdir(exist_ok=True)
        for f in out.glob('*.csv'):f.unlink()
        print('Build',part,flush=True)
        subprocess.run([sys.executable,str(builder),str(CSV),str(out)],cwd=NHL,check=True)
        for f in out.glob('*.csv'):
            owners[f.stem]=part
            shutil.copyfile(f,CSV/f.name)
    for x in read('Portraits'):
        f=x['file_path']
        if f:
            assert f=='media/webp/'+Path(f).name
            shutil.copyfile((LOCAL if x.get('match_basis') else BASE)/f,OUTPUT/f)
    savejson(WORK/'owners.json',owners)
    import export, reserves
    reserves.apply()
    export.build()
    reserves.verify()
    if '--draft' in sys.argv:return
    import publish
    publish.package()
if __name__=='__main__':run()
