"""Verify the frozen observations and regenerate the statistics-only tables once."""
from core import *
def verify():
    keep=['Profiles6','Ratings6','Physiology6','Skills6','Weights6','Roles6','Price6','Goalies6','Risk6','MigrationFlags','Distribution6','Coverage6','Guide6','Registry6','NHLEdge','NHLContext','NHLSeasons']
    ref={name:sha(T/(name+'.jsonl')) for name in keep}
    for x in [*read('Inputs',T),*read('ExtraInputHashes',T)]:
        path=HOME/(x.get('path') or x['name'])
        assert sha(path)==x['sha256'],path
    for cmd in ['freeze.py','ratings.py']:
        subprocess.run([sys.executable,'-B',str(HERE/cmd)],check=True,cwd=HERE)
    for name,digest in ref.items():assert sha(T/(name+'.jsonl'))==digest,name
    (L/'replay.json').write_text(enc(ref),encoding='utf8')
    checkpoint('replayed')
    print(len(keep),'tables reproduced')
if __name__=='__main__':verify()
