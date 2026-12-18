"""Build the LOCAL research ZIP only. Git publishes code and aggregate evidence separately."""
import hashlib,shutil,zipfile,subprocess
from build import HERE,L,OUT,PROJECT,digest,read,js
import json

def package():
    meta=json.loads((OUT/'parquet/manifest.json').read_text(encoding='utf8'))
    assert len(meta['files'])==29
    for f in meta['files']:
        assert digest(OUT/'parquet'/(f['table']+'.parquet'))==f['sha256']
        assert digest(L/'stage'/(f['table']+'.jsonl'))==f['source_sha256']
    assert (OUT/'REPORT.md').is_file()
    book=OUT/(OUT.name+'.xlsx')
    with zipfile.ZipFile(book) as z:
        assert not z.testzip() and len([n for n in z.namelist() if n.startswith('xl/worksheets/sheet') and n.endswith('.xml')])==6
    receipts=HERE/'published'
    receipts.mkdir(exist_ok=True)
    (receipts/'tables.json').write_text(js(dict(checked=meta['checked'],tables=[
        {key:r[key] for key in ('table','rows','sha256','codec')} for r in meta['files']]))+'\n',encoding='utf8')
    for name in ('ModelValidation','Stability','LeagueTranslations','Coverage','ShotValidation'):
        rows=read(name)
        import csv
        with (receipts/(name+'.csv')).open('w',encoding='utf8',newline='') as stream:
            out=csv.DictWriter(stream,fieldnames=rows[0].keys(),lineterminator='\n')
            out.writeheader();out.writerows(rows)
    def copy(p,path):
        assert p.is_file() and not p.is_symlink()
        path.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(p,path)
    for name in ['README.md','METHOD.md','SCHEMA.md','RESULTS.md']:
        copy(HERE/name,OUT/name)
    for name in ('audit','ru','nhl','vhl','khl','scale'):
        copy(HERE/name/'README.md',OUT/name/'README.md')
    # Maintain relative paths for restoration with the original project checkout.
    code=OUT/'research/skills3'
    subdirs=('audit','ru','nhl','vhl','khl','scale','published')
    files=[f for d in (HERE,*(HERE/x for x in subdirs)) for f in d.iterdir() if f.is_file() and (
        f.suffix in ('.md','.py','.cs','.ps1','.mjs','.csv','.json') or f.name=='.gitignore')]
    files+=list((HERE/'vhl/local').glob('proto*.jsonl'))+list((HERE/'vhl/local').glob('*.tsv'))
    files.extend(HERE/p for p in ('scale/local/prospects.csv','ru/local/khl24.jsonl','ru/local/hawk.jsonl',
        'khl/local/reading.csv','vhl/local/cards.jsonl','vhl/local/potential/2026.tsv',
        'nhl/local/draws26.csv','nhl/local/games26.csv','nhl/local/keepers26.csv'))
    for f in files:copy(f,code/f.relative_to(HERE))
    copy(L/'historical.json',OUT/'historical.json')
    for name in ('impact','impact_by_skill','vhl_neutral'):
        f=HERE/'audit/local'/(name+'.csv')
        if f.is_file():copy(f,OUT/'audit'/f.name)
    manifest=OUT/'SHA256.txt'
    included=sorted(p for p in OUT.rglob('*') if p.is_file() and p!=manifest)
    assert not [p for p in included if p.suffix in ('.dll','.exe','.pyc','.pkl','.log','.tmp','.ndjson')]
    hashes={p.relative_to(OUT).as_posix():digest(p) for p in included}
    manifest.write_text(''.join(f'{v}  {k}\n' for k,v in hashes.items()),encoding='utf8')
    target=PROJECT/'artifacts'/(OUT.name+'.zip')
    target.parent.mkdir(exist_ok=True)
    temp=target.with_suffix('.tmp')
    with zipfile.ZipFile(temp,'w',zipfile.ZIP_DEFLATED,compresslevel=7) as z:
        for p in included+[manifest]:z.write(p,OUT.name+'/'+p.relative_to(OUT).as_posix())
    with zipfile.ZipFile(temp) as z:
        assert z.testzip() is None
        for path,h in hashes.items():
            assert hashlib.sha256(z.read(OUT.name+'/'+path)).hexdigest()==h
    temp.replace(target)
    target.with_suffix('.sha256').write_text(digest(target)+'  '+target.name+'\n',encoding='utf8')
    print(target,len(included)+1,target.stat().st_size,digest(target))
if __name__=='__main__':package()
