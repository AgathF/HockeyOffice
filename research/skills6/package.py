from core import *
import zipfile
def package():
    files={}
    for path in [*O.glob('*.xlsx'),*O.glob('*.html'),L/'Ratings6.csv',T/'Ratings6.jsonl',T/'Roles6.jsonl',L/'source-lock.json',L/'replay.json']:
        files[path.name]=path
    for f in ('Profiles6','Mapping6','Weights6','Skills6','Guide6','Registry6','Goalies6','Risk6','Pairs178','Price6','Review6','Audit6'):
        path=L/(f+'.csv');csvout(path,read(f,T));files['csv/'+path.name]=path
    for f in [*(L/'parquet').glob('*.parquet'),L/'parquet/manifest.json']:files['parquet/'+f.name]=f
    for m in json.loads((L/'parquet/manifest.json').read_text('utf8')):
        name=m['table'];assert sha(files['parquet/'+name+'.parquet'])==m['sha256']
        assert sha(T/(name+'.jsonl'))==json.loads((L/'parquet'/(name+'.verified.json')).read_text('utf8'))['input'],name
    for sub in ['skaters','nhlrisk','goalies']:
        for ext in ['*.ndjson','*.tsv','*.csv','*.json']:
            for f in (L/sub).glob(ext):files['local/'+sub+'/'+f.name]=f
    for f in [HERE/'README.md',HERE/'mapping.csv',HERE/'coverage.csv',HERE/'checks.csv',HERE/'distribution.csv',HERE/'migration/consumers.csv',*HERE.glob('*/README.md'),HERE/'migration/MIGRATION.md']:
        if 'experiment' not in f.parts:files[f.relative_to(HERE).as_posix()]=f
    assert len(list(O.glob('*.xlsx')))==1 and 'goalies/README.md' in files
    checks=''.join(sha(f)+'  '+k+'\n' for k,f in sorted(files.items()))
    pack=O/'HockeyOffice-PlayerSkills-v6.zip'
    with zipfile.ZipFile(pack,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for k,f in sorted(files.items()):z.write(f,k)
        z.writestr('SHA256SUMS.txt',checks)
    with zipfile.ZipFile(pack) as z:
        assert len(z.namelist())==len(files)+1
        for k,f in files.items():assert hashlib.sha256(z.read(k)).hexdigest()==sha(f)
    digest=sha(pack)
    (O/'SHA256-PlayerSkills-v6.txt').write_text(digest+'  '+pack.name+'\n',encoding='utf8')
    (HERE/'release.sha256').write_text(digest+'  '+pack.name+'\n',encoding='utf8')
    print(pack,len(files),digest);checkpoint('packaged')
if __name__=='__main__':package()
