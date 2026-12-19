"""Validate export keys and package only private research products for the owner."""
import hashlib, json, csv, zipfile
from pathlib import Path
from xml.etree import ElementTree as ET

here=Path(__file__).resolve().parent
local=here/'local'
name='HockeyOffice-KHL-Evidence-v1'
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def js(f):
    return json.loads(f.read_text(encoding='utf-8-sig'))
def rows(t):
    with (local/'csv'/(t+'.csv')).open(encoding='utf-8-sig',newline='') as h:
        yield from csv.DictReader(h)
manifest=local/'parquet/manifest.json'
counts=js(local/'tables.json')
assert {x['table']:x['rows'] for x in js(manifest)}==counts
assert js(local/'inputs.json')==js(here/'inputs.json')
files=[manifest,local/(name+'.xlsx'),here/'README.md',here/'inputs.json',here/'sources.csv']
for z in js(manifest):
    key=z['table']
    par=local/'parquet'/(key+'.parquet')
    assert sha(par)==z['sha256'] and z['codec']=='ZSTD'
    assert sum(1 for _ in rows(key))==z['rows']
    files.extend([par,local/'csv'/(key+'.csv')])
for key in ('cases','goalies','other','pk','protocol','speed'):
    f=local/(key+'.csv')
    assert sha(f)==js(here/'inputs.json')['research/khl-evidence/local/'+f.name]
    files.append(f)
facts={z['fact_id']:z for z in rows('Facts')}
assert len(facts)==counts['Facts']
urls={z['url'] for z in rows('Sources')}
for x in facts.values():
    assert all(url in urls for url in x['url'].split(' | '))
    if x['status'] in {'repeat','derived'}:
        parent=facts[x['overlap']]
        assert parent['rating_id']==x['rating_id'] and parent['status'] in {'prior','web','recovered'}
    if x['status']=='web':assert x['club'] and (x['event_date'] or x['published'] or x['feed']=='pk')
for z in rows('Gaps'):
    for ref in z['evidence_ids'].split(' | ') if z['evidence_ids'] else ():
        assert facts[ref]['rating_id']==z['rating_id'] and facts[ref]['status'] in {'web','recovered'}
register=list(rows('Registry554'))
for k in ('id','rating_id'):
    assert len({x[k] for x in register})==len(register)==554
    assert {x[k] for x in rows('Feedback')}=={x[k] for x in register}
assert all(not any(list(x.values())[6:]) for x in rows('Feedback'))
with zipfile.ZipFile(local/(name+'.xlsx')) as book:
    sheets=ET.fromstring(book.read('xl/workbook.xml')).find('{*}sheets')
    assert len(sheets)==15
    tables=[ET.fromstring(book.read(f)) for f in book.namelist() if f.startswith('xl/tables/') and f.endswith('.xml')]
    assert len(tables)==14 and all(t.find('{*}autoFilter') is not None for t in tables)
    assert sheets[2].get('name')=='Отзывы'
    fb=ET.fromstring(book.read('xl/worksheets/sheet3.xml'))
    assert {v.get('sqref') for v in fb.findall('.//{*}dataValidation')}=={'G5:G558','H5:H558'}
    assert all(c.find('{*}v') is None and c.find('{*}f') is None for r in fb.findall('.//{*}row')
               if int(r.get('r'))>=5 for c in r if c.get('r')[0]>='G')
output=local/(name+'.zip')
with zipfile.ZipFile(output,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=7) as pack:
    for f in files:
        pack.write(f,f.relative_to(here).as_posix())
    pack.writestr('SHA256.txt',''.join(f'{sha(f)}  {f.relative_to(here).as_posix()}\n' for f in files))
with zipfile.ZipFile(output) as pack:
    assert pack.testzip() is None
    assert all(hashlib.sha256(pack.read(f.relative_to(here).as_posix())).hexdigest()==sha(f) for f in files)
(local/'SHA256.txt').write_text(''.join(f'{sha(f)}  {f.name}\n' for f in (output,local/(name+'.xlsx'))),encoding='utf8')
print('OK',len(counts),'tables',len(facts),'facts',len(sheets),'sheets',len(files),'files plus internal hashes')
print((local/'SHA256.txt').read_text(encoding='utf8'))
