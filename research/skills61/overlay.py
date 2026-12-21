"""Keyed two-way table delta. Offline, no installer, never writes into an existing directory."""
import argparse, hashlib, json, tempfile
from collections import Counter
from pathlib import Path

HERE=Path(__file__).resolve().parent
NAMES=('Profiles6','Ratings6','Skills6','Weights6','Roles6','Physiology6','MigrationFlags')
KEYS={'Skills6':('rating_id','skill'),'Weights6':('role',),'Roles6':('rating_id','role')}
def validate(ok,why):
    if not ok: raise ValueError(why)
def digest(f):
    with f.open('rb') as h:return hashlib.file_digest(h,'sha256').hexdigest()
def enc(x):
    return json.dumps(x,separators=(',',':'),ensure_ascii=False,allow_nan=False)
def lines(path):
    with path.open(encoding='utf-8') as f:yield from map(json.loads,f)
def key(name,x):
    return tuple(x[k] for k in KEYS.get(name,('rating_id',)))
def paths(folder):
    return {n:folder/(n+'.jsonl') for n in NAMES}
def check(folder,manifest):
    validate(set(manifest)==set(NAMES),'Unknown schema')
    for n,f in paths(folder).items():
        validate(digest(f)==manifest[n],'Wrong source or result: '+n)

def transform(folder,patch,destination,reverse=False):
    validate(not destination.exists(),'Destination must be new')
    manifest=json.loads((patch/'manifest.json').read_text('utf8'))
    validate(manifest['format']=='PlayerSkills-v6.1/24-17/1','Wrong overlay version')
    delta=patch/'changes.jsonl'
    validate(digest(delta)==manifest['changes'],'Invalid delta')
    src,dst=('full','base') if reverse else ('base','full')
    check(folder,manifest[src])
    lookup={name:{} for name in NAMES}
    for r in lines(delta):
        tab=r['table'];k=tuple(r['key'])
        validate(k not in lookup[tab],f'Duplicate: {k}')
        validate(r['base'].keys()==r['full'].keys(),'Unexpected keys')
        lookup[tab][k]=r
    validate(destination.parent.is_dir(),'Choose an existing parent directory')
    with tempfile.TemporaryDirectory(dir=destination.parent) as tmp:
        result=Path(tmp)/'new'
        result.mkdir()
        for name,f in paths(folder).items():
            dest=paths(result)[name]
            seen=set()
            with dest.open('xb') as h, f.open('rb') as raw:
                for line in raw:
                    row=json.loads(line)
                    k=key(name,row)
                    validate(k not in seen,f'Duplicate {name}/{k}')
                    seen.add(k)
                    change=lookup[name].pop(k,None)
                    if change:
                        validate(all(enc(row[a])==enc(b) for a,b in change[src].items()),f'Unmatched {name}/{k}')
                        row.update(change[dst])
                        validate(key(name,row)==k,'Key changed')
                        line=(enc(row)+'\n').encode()
                    h.write(line)
            validate(not lookup[name],f'Unapplied records: {name}')
        check(result,manifest[dst])
        validate(not destination.exists(),'Destination already exists')
        result.rename(destination)
    return dst

def create():
    local=HERE/'local'
    model=local/'model'
    patch=local/'patch'
    patch.mkdir(exist_ok=True)
    stats=json.loads((model/'checks.json').read_text('utf8'))
    meta=dict(format='PlayerSkills-v6.1/24-17/1',source='08443ab389b0d097742ffa2543800e54598c2fbf',
              rc7='c7583572735a849aa5330ec2f5c53dbe44c3cfc5',cutoff='2026-08-01T00:00:00+03:00',
              conditional=True,import_authorized=False,base=stats['base']['hashes'],full=stats['full']['hashes'])
    for s in ('base','full'):check(model/s,meta[s])
    delta=patch/'changes.jsonl'
    counts=Counter()
    with delta.open('w',encoding='utf-8',newline='\n') as out:
        for name in NAMES:
            for a,b in zip(*(lines(paths(model/s)[name]) for s in ('base','full')),strict=True):
                k=key(name,a)
                validate(k==key(name,b) and a.keys()==b.keys(),'Incompatible records')
                diff=[u for u in a if enc(a[u])!=enc(b[u])]
                if not diff: continue
                validate(name not in ('Weights6','Physiology6'),'Unexpected input change')
                if name=='Skills6':
                    validate(a['skill'] in ('shot_block','positioning') and a['grade']==b['grade'],'Unexpected skill/grade')
                if name=='Ratings6':
                    validate(set(diff)<={'overall','overall100','shot_block','positioning'},'Unexpected rating')
                row=dict(table=name,key=k,base={u:a[u] for u in diff},full={u:b[u] for u in diff})
                out.write(enc(row)+'\n')
                counts[name]+=1
    meta.update(rows=counts,changes=digest(delta))
    (patch/'manifest.json').write_text(json.dumps(meta,indent=2)+'\n',encoding='utf8')
    with tempfile.TemporaryDirectory(dir=local) as d:
        target=Path(d)/'candidate'
        transform(model/'base',patch,target)
        transform(target,patch,Path(d)/'restored',reverse=True)
        for src,rev,dest in [(target,False,'wrong'),(model/'base',True,'wrong'),(model/'base',False,'candidate')]:
            try:transform(src,patch,Path(d)/dest,reverse=rev)
            except ValueError:pass
            else:raise AssertionError('not fail-closed')
    print('Restored all seven original hashes. Rejected reapplication, wrong base and existing destination.',dict(counts))

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action',choices=['make','stage','rollback'])
    parser.add_argument('--patch',type=Path)
    parser.add_argument('--input',type=Path)
    parser.add_argument('--out',type=Path)
    args=parser.parse_args()
    if args.action=='make':
        create()
    else:
        if not (args.patch and args.input and args.out):parser.error('stage/rollback require --patch --input --out')
        print('Verified',transform(args.input,args.patch,args.out,args.action=='rollback'))
