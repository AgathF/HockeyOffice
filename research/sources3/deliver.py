"""Verify the frozen baseline and private delivery. Never open the sealed holdout."""
from base import *
import subprocess, sys
from pathlib import PurePosixPath
from xml.etree import ElementTree as ET
from zipfile import ZipFile, ZIP_DEFLATED

D=L/'parquet'
WORKBOOK=O/'HockeyOffice-PlayerSources-v3.xlsx'
FILES=[O/f'HockeyOffice-{x}-v3.csv' for x in ('Pairs276','Strict44','Options','GapMap','Registry','Coverage')]
CHECKPOINT='6ba830dfb38798a0f66871d16cc8078429aeeabd'
BRANCH='research/player-sources-v3'

def verify():
    hashes={
        V.parents[1]/'outputs/skills6/HockeyOffice-PlayerSkills-v6.zip':'831558dbaf23f4700da4329c5caf06a882f6e87196130ff2bc0cf86ef8158fe0',
        V/'Ratings6.jsonl':'43d7d4df4c755244a41502edb4c089d0326ac7fd38c0491adb2f48eca77bc845',
        V/'Profiles6.jsonl':'6877c1c3cceb8a715d2a720adbd91c15232c8102e3ff75bcc95d83668ef30061',
        V/'Skills6.jsonl':'8d9e91956e288221e1d93fd263a665ad69e0be60a687b0cf5ada380b87640669',
        P/'Potential51.jsonl':'e93c527ff6d98b716e841ed406ac06271bd23f38793e0259782794710dd223f3',
        L/'validation/results.csv':'be54bdc7709ae43c5135b12b864823304bb9f7c7fcf33d2454ce55e179f09c07'}
    for f,h in hashes.items():assert sha(f)==h,f.name
    for f in ('sealed','evaluated'):
        assert (L/f'validation/raw/{f}.txt').read_text().strip()=='7934f8ffb15dad2fbe6fe14aee2989bc15ee8671d2ad82781c564b4976bfabd0'
    p=compact('Profiles6')
    assert len(p)==2428 and sum(i!=z['id'] for i,z in p.items())==15
    assert sum(x['conflict6'] for x in rows('MigrationFlags'))==458
    r=idx(load('Registry'),'source')
    assert len(r)==791
    observations=load('Evidence')
    assert Counter(z['kind'] for z in observations)==dict(fact=971,derived=980,mirror=1636,context=145)
    for z in observations:
        assert z['rating_id'] in p and z['unit'] and z['url']==r[z['source']]['url']
        assert '2026/27' not in z['reason']
        if z['kind'] in ('fact','derived'):assert z['n']>0 and math.isfinite(z['value'])
    gaps=idx(load('GapMap'),key)
    assert len(gaps)==12447 and sum(x['remaining'] for x in gaps.values())==12318
    gain={key(z) for z in observations if z['was_gap'] and z['kind'] in ('derived','fact')}
    assert gain=={k for k,x in gaps.items() if not x['remaining']}
    assert len({i for i,k in gain})==90
    goalies=compact('GoaliesOverview',T)
    assert len(goalies)==253 and sum(z['strict'] for z in goalies.values())==19
    assert all(x['after']>0 for x in goalies.values())
    cohort=compact('NhlCohort',T)
    assert sum(x['strict'] for x in cohort.values())==28
    assert not any(x['edits'] for x in cohort.values() if x['strict'])
    for sel,n,limits in [('v5.1',115945,(43,275)),('v6',113963,(44,276))]:
        for threshold,expected in zip((2,2.5),limits):
            a=[x for x in load('Steps') if x['selection']==sel and x['threshold']==threshold]
            assert sum(x['pairs'] for x in a)==n and sum(x['v6'] for x in a)==expected
    pairs=load('Pairs276')
    pair=lambda x:frozenset((x['rating_id_A'],x['rating_id_B']))
    strict=load('Strict44')
    assert len(idx(pairs,pair))==276 and all(z['different'] and z['v6']<2.5 for z in pairs)
    assert {pair(z) for z in pairs if z['v6']<2}==set(idx(strict,pair))
    assert len(strict)==44 and all(z['team_A'] and z['team_B'] and z['contrast'] and z['limit'] for z in strict)
    assert all(set(pair(x))<=set(p) for x in pairs)
    opts=load('Options')
    assert len(idx(opts,key))==56 and all(z['rating_id'] in p and z['fact'] and z['confidence'] and z['reason'] for z in opts)
    assert set(compact('GrowthGrowth',T))==set(p)
    assert [x['both_n'] for x in load('GrowthPeers') if x['pairs']==904]==[505,783]
    manifest=idx(json.loads((D/'manifest.json').read_text('utf-8')),'table')
    assert set(manifest)=={x.stem for x in T.glob('*.jsonl') if x.stat().st_size}
    for t,x in manifest.items():
        stamp=json.loads((D/(t+'.verified.json')).read_text('utf-8'))
        assert stamp['file']==x and stamp['input']==sha(T/(t+'.jsonl')),t
        assert x['codec']=='ZSTD' and sha(D/(t+'.parquet'))==x['sha256']
        assert x['rows']==sum(1 for _ in rows(t,T))
    for f in FILES:
        t=f.stem.split('-')[1]
        assert sum(1 for _ in csvin(f,';'))==manifest[t]['rows'],t
    with ZipFile(WORKBOOK) as w:
        assert w.testzip() is None
        tables=[t for t in w.namelist() if t.startswith('xl/tables/') and t.endswith('.xml')]
        assert len(tables)==17 and all(ET.fromstring(w.read(t)).find('{*}autoFilter') is not None for t in tables)
        for i in range(1,18):
            xml=w.read(f'xl/worksheets/sheet{i}.xml')
            assert b'ySplit="4"' in xml and b' t="e"' not in xml
    print('OK',len(manifest),'ZSTD tables',sum(x['rows'] for x in manifest.values()),'rows, 17 Excel filters and 6 CSV files')
    return [D/'manifest.json']+[D/(t+'.parquet') for t in manifest]

def git(*args):
    return subprocess.check_output(['git',*args],cwd=B).decode('utf-8').strip()

def archive(f,files):
    items={x.relative_to(B).as_posix():x for x in files}
    assert len(items)==len(files)
    assert all('..' not in PurePosixPath(n).parts and x.is_file() for n,x in items.items())
    with ZipFile(f,'w',compression=ZIP_DEFLATED,compresslevel=7) as z:
        for name,x in sorted(items.items()):z.write(x,name)
        z.writestr('CONTENTS.sha256',''.join(f'{sha(x)}  {n}\n' for n,x in sorted(items.items())))
    with ZipFile(f) as z:
        assert z.testzip() is None
        for n,x in items.items():assert hashlib.sha256(z.read(n)).hexdigest()==sha(x),n
    print(f.name,len(items),sha(f))

def package(parquet):
    commit=git('rev-parse','HEAD')
    assert git('branch','--show-current')==BRANCH and commit!=CHECKPOINT
    assert not git('status','--porcelain','--','.')
    code=[B/path for path in git('ls-files','--','.').splitlines()]
    assert all(x.suffix in ('.md','.py','.mjs') or x.name in ('.gitignore','.gitattributes') for x in code)
    inputs=[L/'extra.csv',L/'youth.tsv',*sorted(L.glob('*/*.csv'))]
    inputs.extend(L/'validation/raw'/n for n in ('checks.csv','sealed.txt','evaluated.txt'))
    resume=O/'CONTINUE-v3.md'
    resume.write_text(f"""# PlayerSources v3 · 20.12.2026

Локальная копия {B.parents[1]}
Ветка {BRANCH}
Исходная точка 78c2264ce6e77f87a0bd7cffb135c9598007886b
Сверка пар {CHECKPOINT}
Итог {commit}
Снимок v6 08443ab389b0d097742ffa2543800e54598c2fbf
Входы {V} и {P}
Результаты {O}
Закрытые таблицы {D}
Порядок воспроизведения {B/'README.md'}

Проверены 44 и 276 пар, срез до 01.08.2026 МСК. Игра и исходные данные сохранены. Контроль 2018/19 уже раскрыт. Открыта сверка клубных расхождений блоков 2021/22 и 2022/23. Поправки владельцем не утверждены.
""",encoding='utf-8')
    pq=O/'HockeyOffice-Parquet-v3.zip'
    full=O/'HockeyOffice-PlayerSources-v3.zip'
    archive(pq,parquet)
    files=[*FILES,WORKBOOK,resume,O/'HockeyOffice-PlayerSources-v3.md']
    archive(full,parquet+code+inputs+files)
    (O/'SHA256-PlayerSources-v3.txt').write_text(''.join(f'{sha(x)}  {x.name}\n' for x in [full,pq,*files]),encoding='utf-8')

if __name__=='__main__':
    parquet=verify()
    if '--package' in sys.argv:package(parquet)
