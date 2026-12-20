"""Private delivery only. The package excludes the HTTP cache and other worktrees."""
from core import *
from zipfile import ZipFile,ZipInfo,ZIP_DEFLATED
directory=local/'parquet'
manifest=json.loads((directory/'manifest.json').read_text(encoding='utf8'))
stem='HockeyOffice-PlayerSources-v2'
package=out/(stem+'-Parquet.zip')
public_docs=sorted(here.glob('*.md'))+sorted(here.glob('*.tsv'))
paths=[directory/(x['table']+'.parquet') for x in manifest]+[directory/'manifest.json']
for p,m in zip(paths,manifest):assert filehash(p)==m['sha256']
cache={}
for d in ('vhl','nhl_extra','g01','g02','g03cache','events','nhl','reserve'):
    for p in (local/d).rglob('*'):
        if not p.is_file() or p.suffix in {'.b64','.tmp','.log'}:continue
        if d=='nhl' and p.name not in {'g25.csv','shift.json','TH.txt','TV.txt'}:continue
        cache[p.relative_to(local).as_posix()]=filehash(p)
for p in (local/'gaps-measurements.tsv',ev/'parquet/manifest.json',v4/'NhlPeaks.jsonl',v5/'Profiles51.jsonl',v5/'Evidence.jsonl'):
    cache[p.relative_to(root).as_posix()]=filehash(p)
receipts=local/'cache-sha256.json'
receipts.write_text(json.dumps(cache,sort_keys=True,ensure_ascii=False,indent=2),encoding='utf8',newline='\n')
temp=local/'delivery.zip'
with ZipFile(temp,'w') as archive:
    for p in paths+public_docs+[receipts]:
        folder='parquet' if p in paths else 'docs' if p in public_docs else 'audit'
        info=ZipInfo(folder+'/'+p.name,(2026,12,20,0,0,0))
        archive.writestr(info,p.read_bytes(),compress_type=ZIP_DEFLATED,compresslevel=5)
with ZipFile(temp) as archive:
    assert archive.testzip() is None
    for m in manifest:
        assert hashlib.sha256(archive.read('parquet/'+m['table']+'.parquet')).hexdigest()==m['sha256']
temp.replace(package)
list1=[out/(stem+s) for s in ('.xlsx','.csv','-Parquet.zip')]
for p in list1:assert p.stat().st_size>0
(out/'SHA256-PlayerSources-v2.txt').write_text(''.join(f'{filehash(p)}  {p.name}\n' for p in list1),encoding='utf8',newline='\n')
print('Parquet tables',len(manifest),'cache hashes',len(cache))
for p in list1:print(p.name,p.stat().st_size,filehash(p))
