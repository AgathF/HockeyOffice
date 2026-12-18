"""Package the existing Windows G8.1.2 research snapshot. No game, git or network calls.

Run python v2/delivery/package.py from research/nhl after the local build.
A publishable report and the private archives have different allowlists.
"""
from pathlib import Path
from collections import Counter
import csv
import hashlib
import json
import os
import shutil
import sys
import tempfile
import zipfile
from xml.etree import ElementTree as ET

HERE = Path(__file__).resolve().parent
NHL = HERE.parents[1]
TOOLS = HERE.parent
NAME = 'NHL-Opening-v2'
LOCAL = NHL/'local'
ROOT = LOCAL/NAME
PREVIOUS = '35c07dbffa9025de267ef373a40b00ef92c0f3c0'
DAY = '2026-08-01'
BRANCH = 'research/nhl-data-v2'
GAME = {'OpeningClubs','OpeningLines','OpeningPlayers','OpeningObligations','OpeningProspects',
        'Roster','Staff','Arenas','Clubs','Coaches','CoachSkills','SalaryEstimates'}
REF = {'Players','PlayerIdentities','PlayerPositions','PlayerStyle','PlayerPotential','PlayerSkills',
       'GoalieSkills','SkillDictionary','PlayerRights','Contracts','ContractYears','ContractRules','Payments',
       'ClubCapAdjustments','Injuries','Loans','StaffProfileEvidence','ImportProfiles','ImportBlockers',
       'BudgetOptions','OutsideCohort','OrganizationReview','ContractAudit','CoverageChange','SkillCoverage',
       'Portraits','Sources','V2Inputs','MissingData','Transactions','RightsTransactions','BioEvidence'}

def require(test, why):
    if not test:
        raise ValueError(why)

def digest(path):
    d = hashlib.sha256()
    with path.open('rb') as f:
        for chunk in iter(lambda: f.read(1024*1024), b''):
            d.update(chunk)
    return d.hexdigest()

def load(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def rows(table):
    with (ROOT/'exports/csv'/(table+'.csv')).open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=';'))

def byid(name, key='nhl_id'):
    data = rows(name)
    keyed = {x[key]: x for x in data}
    require(len(keyed)==len(data) and '' not in keyed, 'Non-unique key '+name)
    return keyed

def validate():
    version = rows('Version')[0]
    require(version['base_sha']==PREVIOUS and version['cutoff']==DAY and
            version['automatic_import']=='0' and version['start_season']=='20262027', 'Wrong build')
    scan = load(ROOT/'reports/Readback.json')
    specs = load(ROOT/'reports/Schema.json')
    require(specs['version']=='2.0.0', 'Unexpected schema')
    tables = {x['name']: x for x in scan['summary']}
    require(len(tables)==len(scan['summary'])==len(specs['tables'])==130, 'Incomplete build')
    require(set(tables)=={x['name'] for x in specs['tables']}, 'Different table sets')
    require(GAME=={n for n,x in tables.items() if x['layer']=='game_ready_v2'}, 'Unexpected import view')
    require(REF <= tables.keys(), 'Missing references')
    for name,x in tables.items():
        require(name.isidentifier() and x['layer'].isidentifier(), name)
        f = ROOT/x['layer']/(name+'.parquet')
        require(x['codec']=='ZSTD' and digest(f)==x['sha256'], f'Parquet changed after readback: {name}')
        require(digest(ROOT/'exports/csv'/(name+'.csv'))==x['csv_sha256'], f'CSV changed: {name}')
    players=byid('Players')
    require(len(players)==len(byid('Players','person_id'))==2328, 'Identity count')
    org=byid('Roster')
    book=byid('Contracts')
    accepted=byid('OpeningPlayers')
    lines=byid('OpeningLines')
    clubs=byid('OpeningClubs','club')
    require(players.keys()==org.keys()==byid('ImportProfiles').keys(), 'Broken roster')
    require(lines.keys() <= accepted.keys() <= players.keys(), 'Invalid import subset')
    require(accepted.keys()=={i for i,x in org.items() if x['profile_ready']=='1'}, 'Eligibility differs')
    require({i for i,x in org.items() if x['organization']}==
            {i for i,x in book.items() if x['organization_status']=='reported'}, 'Deal disagreement')
    for i,x in org.items():
        team=x['organization']
        require(x['auto_import']=='0' and team==x['contract_owner'], i)
        if team:
            require(team in clubs and team==book[i]['club']==x['rights_club'] and not x['free_agent_status'],i)
            require(book[i]['signed_date']<=DAY and book[i]['event_date']<=DAY and
                    book[i]['start_season']<='20262027' and
                    (not book[i]['end_season'] or book[i]['end_season']>='20262027'),i)
        if x['free_agent_status']=='RFA':
            require(x['rights_club'] in clubs and not team,i)
        if x['free_agent_status']=='UFA':
            require(not team and not x['rights_club'],i)
        if i in accepted:
            z=accepted[i]
            require(z['organization']==team and z['person_id']==players[i]['person_id'] and team and
                    z['state']=='contract' and z['confirmed_registration']=='0' and z['auto_import']=='0' and
                    not x['assignment'] and not x['inactive_flag'] and x['outside_contract']=='0', i)
        if i in lines:
            require(lines[i]['club']==team and lines[i]['fit']!='0',i)
    require(len(clubs)==32,'Club count')
    for team,z in clubs.items():
        sk=Counter(y['slot'] for y in lines.values() if y['club']==team)
        require(sk==Counter(LW=4,C=4,RW=4,LD=3,RD=3,G=2,BENCH=int(z['bench'])),team)
        require(int(z['planning_limit_usd'])-int(z['scenario_cap_usd'])==int(z['projected_space_usd']),team)
    pictures={}
    for x in byid('Portraits','asset_id').values():
        k=x['file_path']
        if not k:
            continue
        require(k=='media/webp/'+Path(k).name and k.endswith('.webp') and k not in pictures,k)
        require(x['event_date'] and x['event_date']<=DAY and all(x[t] for t in
                ('author','source_url','license','license_url','conditions','changes')),k)
        f=ROOT/k
        require(digest(f)==x['sha256'],k)
        pictures[k]=f
    require(len(pictures)==len({digest(f) for f in pictures.values()}),'Duplicate media')
    xlsx=ROOT/'exports'/(NAME+'.xlsx')
    ns='{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
    with zipfile.ZipFile(xlsx) as z:
        require(z.testzip() is None, 'XLSX CRC')
        require(len(list(ET.fromstring(z.read('xl/workbook.xml')).iter(ns+'sheet')))==11,'Sheet count')
        for n in range(1,12):
            xml=ET.fromstring(z.read(f'xl/worksheets/sheet{n}.xml'))
            require(not any(c.get('t')=='e' for c in xml.iter(ns+'c')), f'Excel error {n}')
    metrics={x['metric']:int(x['v2']) for x in rows('CoverageChange')}
    for k,v in dict(org=sum(bool(x['organization']) for x in org.values()),photos=len(pictures),
                    profiles=len(accepted),contracts=len(book),tables=len(tables)).items():
        require(metrics[k]==v,k)
    return tables,pictures,xlsx,metrics,scan['checks']

def inventory(tables,pictures,xlsx):
    full,game={},{}
    for name,x in tables.items():
        key=x['layer']+'/'+name+'.parquet'
        full[key]=ROOT/key
        if name in GAME|REF:
            game[key]=ROOT/key
        key='exports/csv/'+name+'.csv'
        full[key]=ROOT/key
        if name in ('CoverageChange','OpeningClubs','ImportBlockers','BudgetOptions','OutsideCohort','Portraits'):
            game[key]=ROOT/key
    for name in ('Schema.json','DataDictionary.csv','Readback.json'):
        key='reports/'+name
        full[key]=game[key]=ROOT/key
    for x in rows('V2Inputs'):
        if x['in_local_package']!='1':
            continue
        key='raw/'+x['file']
        p=ROOT/key
        require(p.resolve().is_relative_to((ROOT/'raw').resolve()) and p.is_file() and
                digest(p)==x['sha256'],key)
        full[key]=p
    full.update(pictures)
    full['exports/'+xlsx.name]=xlsx
    for path in TOOLS.rglob('*'):
        if (path.is_file() and path.suffix in {'.py','.mjs','.md','.csv','.json','.sha256'}
                and not any(s.startswith('.') or s=='__pycache__' for s in path.relative_to(TOOLS).parts)):
            require(path.resolve().is_relative_to(TOOLS.resolve()),'Source link outside v2')
            full['tools/v2/'+path.relative_to(TOOLS).as_posix()]=path
    for name in ('README.md','Coverage.md','SCHEMA.md','ReserveReview.csv','Priority.csv','Review.md','Comparison.csv','FocusClubs.csv'):
        full[name]=game[name]=HERE/name
    for name in ('ImportBlockers','CoverageChange','OpeningClubs','BudgetOptions'):
        full['reports/'+name+'.csv']=ROOT/'exports/csv'/(name+'.csv')
    return full,game

def pack(dest,files,tables,metrics,checks,game=False):
    for k,v in files.items():
        require(v.is_file() and not v.is_symlink() and '..' not in k.split('/') and not k.startswith('/'),k)
    usable=[t for n,t in tables.items() if not game or n in GAME|REF]
    manifest=dict(package=NAME,scope='review_subset' if game else 'private_research',stage='G8.1.2',
                  base_commit=PREVIOUS,branch=BRANCH,schema_version='2.0.0',cutoff=DAY,
                  start_season=20262027,research_date='2026-12-18',automatic_import=False,
                  status='research_review',table_count=len(usable),tables=usable,
                  full_database_metrics=metrics,full_readback_cells=checks,
                  notes='The review subset contains no photos. Schema and readback describe the full database.')
    payload=(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n').encode()
    sums={k:digest(f) for k,f in files.items()}
    sums['manifest.json']=hashlib.sha256(payload).hexdigest()
    listing=''.join(v+'  '+k+'\n' for k,v in sorted(sums.items())).encode()
    with zipfile.ZipFile(dest,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for k,f in sorted(files.items()):
            z.write(f,NAME+'/'+k)
        z.writestr(NAME+'/manifest.json',payload)
        z.writestr(NAME+'/SHA256.txt',listing)
    with zipfile.ZipFile(dest) as z:
        require(z.testzip() is None and len(z.namelist())==len(files)+2,'Archive integrity')
        for k,v in sums.items():
            require(hashlib.sha256(z.read(NAME+'/'+k)).hexdigest()==v,k)
    return payload,listing

def deliver():
    require(__debug__,'Use standard Python without -O')
    tables,photos,xlsx,metrics,checks=validate()
    if '--check' in sys.argv:
        print('Validated',metrics)
        return
    full,game=inventory(tables,photos,xlsx)
    with tempfile.TemporaryDirectory(dir=LOCAL) as temp:
        tmp=Path(temp)
        main=tmp/(NAME+'.zip')
        mini=tmp/(NAME+'-game_ready_v2.zip')
        manifest,listing=pack(main,full,tables,metrics,checks)
        pack(mini,game,tables,metrics,checks,True)
        hashes=tmp/('SHA256-'+NAME+'.txt')
        hashes.write_text(''.join(digest(p)+'  '+p.name+'\n' for p in (main,mini,xlsx)),encoding='utf-8')
        for p in (main,mini,hashes):
            target=LOCAL/p.name
            require(not target.exists() or digest(p)==digest(target),f'Preserve previous delivery: {target}')
        for p in (main,mini,hashes):
            target=LOCAL/p.name
            if not target.exists():
                os.replace(p,target)
            print(target, digest(target))
        for name in ('README.md','Coverage.md','SCHEMA.md','ReserveReview.csv','Priority.csv','Review.md','Comparison.csv','FocusClubs.csv'):
            dest=ROOT/name
            if not dest.exists() or digest(dest)==digest(HERE/name):
                shutil.copyfile(HERE/name,dest)
        (ROOT/'manifest.json').write_bytes(manifest)
        (ROOT/'SHA256.txt').write_text(''.join(digest(f)+'  '+f.relative_to(ROOT).as_posix()+'\n'
              for f in sorted(ROOT.rglob('*')) if f.is_file() and f!=ROOT/'SHA256.txt'), encoding='utf-8')
    print('Local only. Distribution requires a separate rights review.')

if __name__=='__main__':
    deliver()
