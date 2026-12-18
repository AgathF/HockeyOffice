"""Restore pinned inputs beside a *new*, unpacked full delivery. No prior checkout required."""
from pathlib import Path
import base64,hashlib,json,shutil

def restore(root,dest):
    root=root.resolve()
    dest=dest.resolve()
    assert __debug__ and not dest.exists() and not dest.is_relative_to(root)
    assert (root/'manifest.json').is_file()
    def read(f):return f.read_text(encoding='utf-8-sig')
    def digest(f):
        with f.open('rb') as src:return hashlib.file_digest(src,'sha256').hexdigest()
    def safe(base,key):
        p=(base/key).resolve()
        assert p.is_relative_to(base) and p!=base
        return p
    entries=[s.split('  ',1) for s in read(root/'SHA256.txt').splitlines()]
    for h,k in entries:
        assert digest(safe(root,k))==h,k
    m=json.loads(read(root/'manifest.json'))
    assert m['scope']=='full_local' and m['cutoff']=='2026-08-01'
    dest.mkdir(parents=True)
    nhl=dest/'Research-NHL-v3/research/nhl'
    v2=dest/'Research-NHL-v2/research/nhl/local'
    v1=dest/'Research-NHL-v1/research/nhl/local'
    base=v2/'NHL-Opening-v2'
    def copy(k,target):
        source=safe(root,k)
        assert not target.exists() and target.resolve().is_relative_to(dest)
        target.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(source,target)
    for h,k in entries:
        if k.startswith('tools/'):copy(k,safe(nhl,k[6:]))
        if k.startswith('raw/') and k.count('/')>=2:
            group,rel=k[4:].split('/',1)
            where={'v1':v1,'v2':v2}.get(group,safe(nhl/'local',group))
            copy(k,safe(where,rel))
        if k.startswith('media/webp/'):copy(k,safe(base,k))
        if k.startswith('media/commons_v3/'):
            f=safe(v2/'pictures',Path(k).name+'.b64')
            f.parent.mkdir(parents=True,exist_ok=True)
            f.write_bytes(base64.b64encode(safe(root,k).read_bytes()))
    aliases=json.loads(read(root/'reports/Schema.json'))['base_aliases']
    for spec in json.loads(read(base/'manifest.json'))['tables']:
        name=spec['name'];current=aliases.get(name,name)
        for folder,ext,key in [('exports/csv','csv','csv_sha256'),(spec['layer'],'parquet','sha256')]:
            target=safe(base,f'{folder}/{name}.{ext}')
            copy(f'{folder}/{current}.{ext}',target)
            assert digest(target)==spec[key]
    print('Restored and verified v2 and supplemental inputs. Project:',nhl)
    return nhl

if __name__=='__main__':
    import sys
    if len(sys.argv)!=3:raise SystemExit('python restore.py UNPACKED_FULL_FOLDER NEW_WORKSPACE')
    restore(Path(sys.argv[1]),Path(sys.argv[2]))
