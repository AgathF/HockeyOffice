"""Bundle the private owner deliverables. Public outputs contain metadata only."""
from base import *
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
import shutil
prefix='HockeyOffice-PlayerSources-v2.1'
def owner_inputs():
    files=[L/'guide.json',L/'khl/observations.tsv',L/'nhl/manual.tsv',L/'nhl/skaters.tsv',L/'methods/extract.json']
    files += [L/'intl'/(s+'.jsonl') for s in ('cards','europe','extra','games','net')]
    for suffix in ('txt','tsv'):
        files+=sorted((L/'vhl').glob('*.'+suffix))
    return files
def sums(d):
    return ''.join(f'{v}  {k}\n' for k,v in sorted(d.items()))
def package():
    pq=L/'parquet'
    manifest=json.loads((pq/'manifest.json').read_text(encoding='utf8'))
    assert {q['table'] for q in manifest}=={p.stem for p in T.glob('*.jsonl')}
    signatures={}
    for q in manifest:
        f=q['table']
        stamp=json.loads((pq/(f+'.verified.json')).read_text(encoding='utf8'))
        signatures[f+'.jsonl']=sha(T/(f+'.jsonl'))
        assert stamp['file']==q and signatures[f+'.jsonl']==stamp['input'] and q['codec']=='ZSTD'
        assert sha(pq/(f+'.parquet'))==q['sha256']
    signatures['views.json']=sha(L/'views.json')
    replay=L/'replay.json'
    if replay.exists():
        a=json.loads(replay.read_text(encoding='utf8'))
        assert not a['differences'] and a['hashes']==signatures,'Recalculate with run.py --replay before packaging'
    schema={x['table']:dict(rows=x['rows'],fields=x['fields']) for x in manifest}
    (HERE/'schema.json').write_text(json.dumps(schema,ensure_ascii=False,indent=2)+'\n',encoding='utf8',newline='\n')
    fields='source_id name provider url version checked origin league seasons status rows21 usable_links signals new_people new_pairs new_E new_family'.split()
    meta=[{k:x.get(k) for k in fields} for x in read('Registry21')]
    assert all(x['url'].startswith(('https://','http://')) for x in meta)
    csvout(HERE/'sources.csv',meta)
    book=OUT/(prefix+'.xlsx')
    report=OUT/(prefix+'.md')
    comp=OUT/'HockeyOffice-Profiles-v2.1.md'
    shutil.copyfile(HERE/'RESULTS.md',report)
    comparison=(HERE/'compare/README.md').read_text(encoding='utf-8-sig')
    plan=(HERE/'compare/PLAN.md').read_text(encoding='utf-8-sig')
    comp.write_text(comparison.replace('[плану сравнения](PLAN.md)','плану сравнения в приложении')+'\n\n---\n\n'+plan,encoding='utf8')
    tables=[pq/(q['table']+'.parquet') for q in manifest]+[pq/'manifest.json']
    compact=[OUT/(t+'.csv') for t in 'Changes First178 Gaps21 Leagues21 NewPairs People21 Profiles21 Registry21 SkillGuide'.split()]
    bundle={'parquet/'+p.name:p for p in tables}
    bundle.update({'csv/'+p.name:p for p in compact})
    for p in owner_inputs():bundle[p.relative_to(HERE).as_posix()]=p
    raw=[L/'khl/g11.csv']+[L/'nhl'/('mp'+y+'.csv') for y in ['2021','2022','2023','2024final']]
    (L/'fetch.sha256').write_text(sums({p.relative_to(HERE).as_posix():sha(p) for p in raw}),encoding='utf8',newline='\n')
    bundle['local/fetch.sha256']=L/'fetch.sha256'
    bundle['local/vhl/inputs.json']=L/'vhl/inputs.json'
    if replay.exists():bundle['audit/replay.json']=replay
    for name in ['README.md','RESULTS.md','PLAN.md','compare/PLAN.md','compare/README.md','khl/README.md','nhl/README.md',
                 'intl/README.md','methods/README.md','vhl/README.md','schema.json','sources.csv','coverage.csv','validation.csv','gaps20.csv','methods/registry.json']:
        bundle[name]=HERE/name
    for mod in ['.','compare','khl','nhl','vhl','methods','intl']:
        for ext in ['*.py','*.mjs']:
            for p in (HERE/mod).glob(ext):
                if p.name in {'run.py','holdout.py','book.mjs','finish.py','package.py','parquet.mjs','base.py','combine.py','model.py','actions.py','review.py','panel.py','report.py','raw51.py'}:
                    bundle[p.relative_to(HERE).as_posix()]=p
    dest=OUT/(prefix+'-Parquet.zip')
    tmp=dest.with_suffix('.tmp')
    hashes={}
    with ZipFile(tmp,'w') as archive:
        def add(name,b):
            z=ZipInfo(name,(2026,12,20,0,0,0))
            archive.writestr(z,b,compress_type=ZIP_DEFLATED,compresslevel=6)
        for k,p in sorted(bundle.items()):
            data=p.read_bytes()
            hashes[k]=hashlib.sha256(data).hexdigest()
            add(k,data)
        add('SHA256SUMS.txt',sums(hashes).encode())
    with ZipFile(tmp) as z:
        assert len(z.namelist())==len(hashes)+1 and z.read('SHA256SUMS.txt').decode()==sums(hashes)
        for k,v in hashes.items():assert hashlib.sha256(z.read(k)).hexdigest()==v,k
    tmp.replace(dest)
    external=[book,comp,report,dest]+compact
    (OUT/'SHA256-PlayerSources-v2.1.txt').write_text(sums({p.name:sha(p) for p in external}),encoding='utf8',newline='\n')
    print(len(manifest),'Parquet tables,',sum(x['rows'] for x in manifest),'rows,',len(hashes),'members checked,',sha(dest))
    checkpoint('packaged')
if __name__=='__main__':package()
