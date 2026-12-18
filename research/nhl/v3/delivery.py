"""Only assemble files from explicit publication lists, and check every archived byte."""
from shared import *
import zipfile, tempfile
from PIL import Image
sys.path.insert(0,str(NHL))
import workbook_data
from storage import GAME

BOOK=OUT/'exports'/(NAME+'.xlsx')
def workbook():
    save(WORK/'coaches.json',index('Coaches','staff_id',INPUT))
    workbook_data.WORK=WORK/'workbook'
    workbook_data.OUT=BOOK
    subprocess.run(['node','--max-old-space-size=6144',str(HERE/'workbook.mjs')],cwd=NHL,check=True)
    workbook_data.main()

def record_inputs():
    manifest=[]
    for group in ('stats','scale','finance','roster3','media3'):
        for f in sorted((LOCAL/group).glob('*.csv')):
            target=OUT/'raw'/group/f.name
            digest=copy(f,target)
            manifest.append(dict(file=group+'/'+f.name,sha256=digest,bytes=f.stat().st_size,
              origin='local/'+group,scope='local_only',included=1,as_of=DAY))
    prior=Path(os.environ.get('NHL3_STATS_V1',INPUT.parents[6]/'Research-NHL-v1/research/nhl/local'))
    files=[f'{y}-{y+1}_{kind}_data.csv' for y in range(2021,2026) for kind in ('skater','goalie')]+['skater26.csv']
    source_hashes=index('InputFiles','file',INPUT)
    for name in files:
        f=prior/name
        digest=copy(f,OUT/'raw/v1'/name,source_hashes[name]['sha256'])
        manifest.append(dict(file='v1/'+name,sha256=digest,bytes=f.stat().st_size,origin='v1',scope='local_only',included=1,as_of=DAY))
    for f in [BASE/'manifest.json',BASE/'reports/Schema.json',BASE/'reports/DataDictionary.csv',
              BASE.parent/'skills/pbp25.csv',BASE.parent/'skills/box25.csv']:
        rel=f.relative_to(BASE.parent).as_posix()
        digest=copy(f,OUT/'raw/v2'/rel)
        manifest.append(dict(file='v2/'+rel,sha256=digest,bytes=f.stat().st_size,origin='v2',scope='local_only',included=1,as_of=DAY))
    write('InputManifestV3',manifest)

def inspect_media():
    files={}
    for x in rows('PortraitsV3'):
        n=x['file_path'];p=OUT/n
        assert p.resolve().is_relative_to((OUT/'media').resolve()) and n not in files
        assert p.suffix.lower() in ('.jpg','.jpeg','.png','.webp') and sha(p)==x['sha256']
        assert all(x[k] for k in ('author','license','license_url','source_url','conditions','changes'))
        assert x['event_date'] and x['event_date']<=DAY
        with Image.open(p) as im:im.load();assert min(im.size)>0 and im.format in ('WEBP','JPEG','PNG')
        files[n]=p
    assert len(files)==len({sha(f) for f in files.values()})
    return files

def write_archive(dest,scope,inventory,tables,metrics):
    prefix=NAME+'/'
    meta=dict(package=NAME,scope=scope,stage='G8.1.3',schema_version='3.0.0',branch=BRANCH,base_commit=PIN,
        cutoff=DAY,start_season=20262027,research_date='2026-12-18',automatic_import=False,
        table_count=len(tables),tables=tables,full_database_metrics=metrics,distribution='local research only')
    payload=(json.dumps(meta,indent=2,ensure_ascii=False)+'\n').encode()
    sums={k:sha(f) for k,f in inventory.items()}
    sums['manifest.json']=hashlib.sha256(payload).hexdigest()
    listing=''.join(v+'  '+k+'\n' for k,v in sorted(sums.items())).encode()
    with zipfile.ZipFile(dest,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for k,f in sorted(inventory.items()):
            assert not f.is_symlink() and f.is_file() and not k.startswith('/') and '..' not in k.split('/') and '\\' not in k
            z.write(f,prefix+k)
        z.writestr(prefix+'manifest.json',payload)
        z.writestr(prefix+'SHA256.txt',listing)
    verify_zip(dest)
    return payload,listing

def verify_zip(dest):
    with zipfile.ZipFile(dest) as z:
        prefix=NAME+'/'
        names=z.namelist()
        assert len(names)==len(set(names)) and all(n.startswith(prefix) for n in names)
        entries=[l.split('  ',1) for l in z.read(prefix+'SHA256.txt').decode().splitlines()]
        assert {prefix+k for _,k in entries}|{prefix+'SHA256.txt'}==set(names)
        for expected,k in entries:
            with z.open(prefix+k) as stream:
                assert hashlib.file_digest(stream,'sha256').hexdigest()==expected,k
        declared=json.loads(z.read(prefix+'manifest.json'))
        assert declared['cutoff']==DAY and declared['base_commit']==PIN and declared['automatic_import'] is False
        for item in declared['tables']:
            path=prefix+item['layer']+'/'+item['name']+'.parquet'
            with z.open(path) as s:assert s.read(4)==b'PAR1'
        print('Archive readback:',dest.name,len(names),'files',declared['table_count'],'tables',flush=True)

def deliver():
    check=data(REPORT/'Readback.json');tables=check['summary']
    assert len(tables)==len(data(REPORT/'Schema.json')['tables'])==len(list(CSV.glob('*.csv')))
    assert len(tables)==int(index('DataQuality','metric')['tables']['v3'])
    assert len(set(t['name'] for t in tables))==len(tables)
    workbook_data.verify(BOOK,data(WORK/'workbook/links.json'))
    photos=inspect_media()
    metrics={r['metric']:int(r['v3']) for r in rows('DataQuality')}
    full={};mini={};csvfiles={};media=photos.copy();subset=[]
    lite=GAME|set("""Players PlayerIdentities PlayerPositions SkillDictionary Clubs Arenas Staff Coaches
    AugustRights AugustClubSummary AugustOrganizationAudit StaffProfileEvidenceV3 DatedCapRules
    RetainedObligations EffectiveCapAdjustments FutureExtensions ImportBlockers Version DataQuality
    SkillAudit SkillCoverageClub PortraitsV3 QualifyingOfferReview CapWindows ManagementScenarios LineupReviewV3 StatisticsCoverage""".split())
    for x in tables:
        n=x['name'];key=x['layer']+'/'+n+'.parquet'
        f=OUT/key
        assert sha(f)==x['sha256'] and x['codec']=='ZSTD'
        full[key]=f
        if n in lite:
            mini[key]=f;subset.append(x)
        k='exports/csv/'+n+'.csv'
        assert sha(OUT/k)==x['csv_sha256']
        full[k]=csvfiles[k]=OUT/k
        if n in ('DataQuality','CareerReadiness','ImportBlockers','OffseasonCap','RegularSeasonCap','SkillCoverageClub'):mini[k]=OUT/k
    for name in ('Schema.json','Readback.json','DataDictionary.csv','Verification.json'):
        k='reports/'+name;full[k]=mini[k]=csvfiles[k]=OUT/k
    for name in ('README.md','SCHEMA.md','Coverage.md'):
        copy(HERE/name,OUT/name)
        full[name]=mini[name]=csvfiles[name]=OUT/name
    for k in ('exports/csv/PortraitsV3.csv','exports/csv/MediaCoverageV3.csv','README.md'):
        media[k]=full[k]
    full.update(photos);full['exports/'+BOOK.name]=BOOK
    for r in rows('InputManifestV3'):
        if r['included']=='1':
            k='raw/'+r['file'];assert sha(OUT/k)==r['sha256']
            full[k]=OUT/k
    sources=[NHL/'workbook_data.py',NHL/'v2/tables.py',NHL/'v2/common.py']
    sources+=[f for f in HERE.rglob('*') if f.is_file() and f.suffix in {'.py','.mjs','.md','.csv','.json','.sha256'}
                and not any(k in ('__pycache__','local','private','tmp','out') for k in f.relative_to(HERE).parts)]
    for f in sources:full['tools/'+f.relative_to(NHL).as_posix()]=f
    assert {t['name'] for t in subset}>=set('OpeningRosterAugust ProjectedSeasonRoster PlayerAvailability ContractObligations SkillEvidence PlayerProfileV3 CareerReadiness'.split())
    groups=[('','full_local',full,tables),('-game_ready_v3','integrator',mini,subset),
            ('-CSV','csv',csvfiles,[]),('-Media','media',media,[])]
    with tempfile.TemporaryDirectory(dir=LOCAL) as tmp:
        result=[]
        for suffix,scope,contents,selected in groups:
            dest=Path(tmp)/(NAME+suffix+'.zip')
            payload,listing=write_archive(dest,scope,contents,selected,metrics)
            result.append(dest)
            if not suffix:
                (OUT/'manifest.json').write_bytes(payload)
                (REPORT/'FullArchiveSHA256.txt').write_bytes(listing)
        for f in result:os.replace(f,LOCAL/f.name)
        files=[LOCAL/f.name for f in result]+[BOOK]
        checks=LOCAL/('SHA256-'+NAME+'.txt')
        checks.write_text(''.join(sha(f)+'  '+f.relative_to(LOCAL).as_posix()+'\n' for f in files),encoding='utf-8',newline='\n')
        (OUT/'SHA256.txt').write_text(''.join(sha(f)+'  '+f.relative_to(OUT).as_posix()+'\n' for f in sorted(OUT.rglob('*'))
            if f.is_file() and f!=OUT/'SHA256.txt'),encoding='utf-8',newline='\n')
        print(load(checks))

def verify_release():
    expected={NAME+suffix+'.zip' for suffix in ('','-game_ready_v3','-Media','-CSV')}
    expected.add(BOOK.relative_to(LOCAL).as_posix())
    for line in load(LOCAL/('SHA256-'+NAME+'.txt')).splitlines():
        digest,key=line.split('  ',1)
        expected.remove(key)
        assert sha(LOCAL/key)==digest
        if key.endswith('.zip'):verify_zip(LOCAL/key)
        else:
            with zipfile.ZipFile(LOCAL/key) as z:assert z.testzip() is None
    assert not expected

if __name__=='__main__':
    if '--verify' in sys.argv:verify_release()
    else:deliver()
