"""Persist a verified private fallback. Only explicit inputs in the reviewed manifest are copied."""
import json
import shutil
import sys
from . import ROOT, O1, CACHE, HERE, digest
from .opening3 import TABLES, DEFAULT


def freeze(v3=True):
    expected=json.loads((HERE/'hashes.json').read_text(encoding='utf-8'))
    sources={ROOT/k:v for k,v in expected.items()}
    sources[O1/'ShotEstimates.csv']='9cae95a1e611aaf717d36e41e0b0accf9cd53810bcf87d45db2377023d4dbf6e'
    if v3:
        sources.update({DEFAULT/(n+'.csv'):v for n,v in TABLES.items()})
    for src,checksum in sources.items():
        dest=CACHE/src.relative_to(ROOT)
        if not dest.is_file():
            if src.is_symlink() or digest(src)!=checksum:
                raise ValueError(f'Source drift: {src.name}')
            dest.parent.mkdir(parents=True,exist_ok=True)
            with src.open('rb') as f,dest.open('xb') as g:
                shutil.copyfileobj(f,g)
        if digest(dest)!=checksum:
            raise ValueError(f'Snapshot mismatch: {dest.name}')
    return len(sources)


if __name__=='__main__':
    print(freeze('--v2-only' not in sys.argv),'verified research inputs')
