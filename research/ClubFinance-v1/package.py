"""Validate and deliver a self-contained snapshot from a strict allowlist."""
import os, json, hashlib, zipfile, csv
from pathlib import Path
from xml.etree import ElementTree as ET
root=Path(__file__).resolve().parent
os.chdir(root)
out=Path('outputs/clubfinance-v1')
def digest(b):return hashlib.sha256(b).hexdigest()
def get(name):return json.loads(Path('local',name+'.json').read_text(encoding='utf8'))
manifest=out/'parquet/manifest.json'
files=[manifest]
tables=json.loads(manifest.read_text(encoding='utf8'))
assert len(tables)==25 and sum(t['rows'] for t in tables)==28022
for spec in tables:
    f=out/'parquet'/(spec['table']+'.parquet')
    assert digest(f.read_bytes())==spec['sha256']
    files.append(f)
for k in 'comparison coverage financial_parameters history_windows scenarios sources thresholds'.split():
    f=out/(k+'.csv')
    with f.open(encoding='utf-8-sig',newline='') as h:assert len(list(csv.DictReader(h)))==len(get(k))
    files.append(f)
xls=out/'ClubFinance-v1.xlsx'
html=out/'ClubFinance-v1.html'
assert '/*DATA*/' not in html.read_text(encoding='utf8') and html.stat().st_size>100000
with zipfile.ZipFile(xls) as z:
    assert z.testzip() is None
    for i,(rows,formulae) in enumerate([(84,84),(1008,0),(96,96),(84,0),(3040,0),(639,0)],1):
        tree=ET.fromstring(z.read('xl/worksheets/sheet%d.xml'%i))
        t=ET.fromstring(z.read('xl/tables/table%d.xml'%i))
        assert t.find('{*}autoFilter') is not None and t.get('ref').endswith(str(rows+4))
        cells={c.get('r'):c for c in tree.findall('.//{*}c')}
        assert len(tree.findall('.//{*}f'))==formulae
        assert all(c.get('t')!='e' for c in cells.values())
        if formulae:
            def val(c):return float(cells[c+str(j)].findtext('{*}v'))
            for j in range(5,5+rows):
                assert abs(val('H')-(val('F')-val('G') if i==1 else val('G')/val('F')))<1e-6
                if i==3:assert abs(val('P')-get('rc9_clubs')[j-5]['league_payment'])<1e-6
files.extend([xls,html])
files.extend(Path(k) for k in ('README.md MODEL.md Integration.md Attendance.md KHL.md VHL.md NHL.md RC9.md Payout.md '
    'model.py build.py extract.py audit_rc9.py report.py package.py parquet.mjs book.mjs report.html').split())
files.extend(Path('inputs',d+'.csv') for d in ('context context_sources extra extra_sources khl khl_sources vhl vhl_sources nhl nhl_sources '
    'gates gates_sources payout payout_sources assumptions inventory prior_links game prior_pay rc9_clubs rc9_ska rc9_desk rc9_months').split())
files=sorted(files)
assert all(f.is_file() for f in files) and len(files)==len(set(files))
contents={f.as_posix():f.read_bytes() for f in files}
checks={f:digest(b) for f,b in contents.items()}
target=out/'ClubFinance-v1.zip'
with zipfile.ZipFile(target,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=8) as z:
    for name,b in contents.items():z.writestr('ClubFinance-v1/'+name,b)
    z.writestr('ClubFinance-v1/SHA256SUMS.txt',''.join(h+'  '+name+'\n' for name,h in checks.items()))
with zipfile.ZipFile(target) as z:
    assert z.testzip() is None
    for name,h in checks.items():assert digest(z.read('ClubFinance-v1/'+name))==h
print('Verified',len(files),'payload files, 6 sheets, 180 cached formulas, 25 Parquet checksums')
print(target,target.stat().st_size,digest(target.read_bytes()))
