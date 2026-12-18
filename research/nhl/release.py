"""Create the delivery manifest and archive, or verify an existing package offline."""
import csv, json, os, sys, shutil, hashlib, subprocess
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

ROOT=Path(__file__).resolve().parent
LOCAL=ROOT/'local'
PKG=LOCAL/'NHL-Opening-v1'
ZIP=PKG.with_suffix('.zip')
PUBLIC=ROOT/'published'
BASE='3ab7ae8fe343ebad6ad515854a901b3bb8772d81'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def put(p,t):
    p.parent.mkdir(parents=True,exist_ok=True)
    p.write_bytes(t.encode('utf8'))
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def paths(p):return [f for f in sorted(p.rglob('*')) if f.is_file()]
def check():
    entries=(PKG/'SHA256.txt').read_text(encoding='utf8').splitlines()
    listed={s[66:]:s[:64] for s in entries}
    for path in paths(PKG):
        rel=path.relative_to(PKG).as_posix()
        if rel=='SHA256.txt':continue
        assert listed.pop(rel)==sha(path),rel
    assert not listed
    with ZipFile(ZIP) as z:
        assert set(z.namelist())=={f.relative_to(LOCAL).as_posix() for f in paths(PKG)}
        assert not z.testzip()
        for f in paths(PKG):assert hashlib.sha256(z.read(f.relative_to(LOCAL).as_posix())).hexdigest()==sha(f)
    assert sha(ZIP)==ZIP.with_suffix('.zip.sha256').read_text().split()[0]
    print('SHA256 OK:',len(entries),'files, zip',ZIP.stat().st_size,sha(ZIP))

def release():
    assert not sys.flags.optimize
    info=read(LOCAL/'parquet-check.json')
    spec={s['name']:s for s in read(PKG/'reports/Schema.json')['tables']}
    scope={'PlayerSkills','GoalieSkills','PlayerPositions','PlayerPotential','PlayerStyle','CoachSkills'}
    actual={f.relative_to(PKG).as_posix() for f in PKG.rglob('*.parquet')}
    expected={s['layer']+'/'+s['name']+'.parquet' for s in info['summary']}
    assert expected==actual,('unexpected/missing Parquet',expected^actual)
    assert set(spec)=={s['name'] for s in info['summary']}
    csvdir=PKG/'exports/csv'
    assert set(spec)=={p.stem for p in csvdir.glob('*.csv')}
    assert len(spec)==104 and len(list((PKG/'media/webp').glob('*.webp')))==9
    for s in info['summary']:
        p=PKG/s['layer']/(s['name']+'.parquet')
        assert s['sha256']==sha(p) and s['bytes']==p.stat().st_size,p
        f=csvdir/(s['name']+'.csv')
        with f.open(encoding='utf-8-sig',newline='') as stream:
            c=csv.reader(stream,delimiter=';')
            assert next(c)==[x[0] for x in spec[s['name']]['fields']],f
            n=0
            for r in c:
                assert len(r)==s['columns'],f
                n+=1
            assert n==s['rows'],f
        s.update(csv_bytes=f.stat().st_size,csv_sha256=sha(f),public_parquet=s['name'] in scope)
        if s['name'] in scope:
            PUBLIC.mkdir(exist_ok=True)
            shutil.copyfile(p,PUBLIC/p.name)
    xlsx=PKG/'exports/NHL-Opening-v1.xlsx'
    with ZipFile(xlsx) as z:
        assert z.testzip() is None
        assert sum(name.startswith('xl/worksheets/sheet') and name.endswith('.xml') for name in z.namelist())==10
    game=PKG/'exports/HockeyOffice'
    for f in game.glob('*.csv'):
        baseline=ROOT.parents[1]/f.name
        if baseline.exists():
            with f.open(encoding='utf-8-sig') as result, baseline.open(encoding='utf-8-sig') as ref:assert result.readline().strip()==ref.readline().strip()
    sizes=dict(parquet=sum(s['bytes'] for s in info['summary']),mirror_csv=sum(s['csv_bytes'] for s in info['summary']),
               hockeyoffice_csv=sum(f.stat().st_size for f in game.glob('*.csv')),workbook=xlsx.stat().st_size,
               webp=sum(f.stat().st_size for f in (PKG/'media/webp').glob('*.webp')))
    index=dict(package='NHL-Opening-v1',schema_version='1.0.0',stage='G8.1',base_commit=BASE,branch='research/nhl-data-v1',
               cutoff='2026-08-01',start_season=20262027,research_date='2026-12-18',status='incomplete_research',automatic_import=False,
               formats=dict(primary='Apache Parquet',codec='ZSTD',mirror='UTF-8 BOM, semicolon',engine='staging only'),
               bytes=sizes,counts=read(LOCAL/'coverage.json'),table_count=len(spec),readback_cells=info['checks'],tables=info['summary'])
    manifest=json.dumps(index,indent=2,ensure_ascii=False)+'\n'
    for root in (PKG,PUBLIC):put(root/'manifest.json',manifest)
    for name in ('Coverage.md','SCHEMA.md'):shutil.copyfile(ROOT/name,PKG/'reports'/name)
    shutil.copyfile(LOCAL/'parquet-check.json',PKG/'reports/Readback.json')
    for f in ('DataDictionary.csv','Schema.json'):
        shutil.copyfile(PKG/'reports'/f,PUBLIC/f)
    files=subprocess.check_output(['git','ls-files','-z','--','.'],cwd=ROOT).decode('utf8').split('\0')
    for name in files:
        if not name or name.startswith(('published/','local/')) or name.endswith(('.webp','.parquet')):continue
        src=ROOT/name
        dst=PKG/'tools'/name
        dst.parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(src,dst)
    assert (PKG/'tools/release.py').exists(),'stage research sources before building the local delivery'
    put(PKG/'README.md',"""# NHL-Opening-v1 · 1 августа 2026 года

Для просмотра откройте [книгу Excel](exports/NHL-Opening-v1.xlsx), [отчёт о покрытии](reports/Coverage.md) и [список пропусков](exports/csv/MissingData.csv).

Основой служат 104 таблицы Apache Parquet со сжатием ZSTD. Файлы в raw содержат реестр версий и хешей. В normalized собраны нормализованные сведения и статистика, в derived лежат расчётные показатели, в game_ready — исследовательские профили хоста. Автоматический импорт в игру отключён.

- [Схема, единицы и интеграция](reports/SCHEMA.md)
- [Словарь полей](reports/DataDictionary.csv)
- [Модели, источники и пересборка](tools/README.md)
- [Лицензии и атрибуция](media/README.md)
- [Манифест](manifest.json) и [контрольные суммы](SHA256.txt)

Пакет предназначен для локального исследования. У ряда исходных данных нет подтверждённого права тиражирования. Не публикуйте полный архив. Условия использования изображений приведены в media/registry.csv. Замеры на драфт-комбайне предоставлены Mark Scheig, The Hockey Writers. Ссылки на ежегодные публикации сохранены в [DraftMeasurements](exports/csv/DraftMeasurements.csv).
""")
    put(PKG/'SHA256.txt',''.join(sha(f)+'  '+f.relative_to(PKG).as_posix()+'\n' for f in paths(PKG) if f!=PKG/'SHA256.txt'))
    tmp=ZIP.with_suffix('.zip.tmp')
    with ZipFile(tmp,'w',compression=ZIP_DEFLATED,compresslevel=6) as z:
        for f in paths(PKG):z.write(f,f.relative_to(LOCAL).as_posix())
    os.replace(tmp,ZIP)
    put(ZIP.with_suffix('.zip.sha256'),sha(ZIP)+'  '+ZIP.name+'\n')
    print(sizes)
if __name__=='__main__':
    if not __debug__:raise SystemExit('Run without -O')
    if '--check' not in sys.argv:release()
    check()
