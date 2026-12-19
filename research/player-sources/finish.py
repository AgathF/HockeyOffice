"""Add external URL relationships omitted by export and validate the saved file offline."""
from pathlib import Path
from datetime import date
from hashlib import sha256
from urllib.parse import urlsplit
from xml.etree import ElementTree as ET
from xml.sax.saxutils import quoteattr
from zipfile import ZipFile, ZIP_DEFLATED
import json, csv, re

here=Path(__file__).resolve().parent
local=here/'local'
book=here/'outputs/player-sources-v1/HockeyOffice-PlayerSources-v1.xlsx'
d=json.loads((local/'register.json').read_text(encoding='utf8'))
assert len(json.loads((here/'inputs.json').read_text(encoding='utf8')))==36
assert len(d['catalog'])==53 and len(d['skills'])==48
assert len({r[1] for r in d['sample']})==12 and len(d['per'])==554
with (here/'usage.csv').open(encoding='utf-8-sig',newline='') as f:
    rows=list(csv.reader(f))[1:]
assert rows==[[str(v) for v in x[:12]] for x in d['usage']]
assert len(rows)==len(set(tuple(r[:3]) for r in rows))==318
assert sum(int(x[3]) for x in rows if x[:2]==['KHL v1','web'])==959
assert len({x[10] for x in d['refs']})==872
assert all(x[2]+sum(x[9:13])==x[3] for x in d['skills'])
assert sum(x[2] for x in d['skills'])==6657
missing=[x for x in d['per'] if x[5]=='Нет замера']
expected=[len(d[k]) for k in ('catalog','skills','per','refs')]+[
    len(missing),sum(bool(x[18]) for x in missing),
    sum(not x[18] for x in missing),sum(bool(x[10]) for x in missing)]
assert expected==[53,48,554,872,373,306,67,20]
for s,col,n,ten,total in [('КХЛ',8,34,226,303),('Клуб',9,28,220,282)]:
    group=[x for x in d['trials'] if x[0]==s]
    assert len(group)==n and group[9][7]==ten and group[-1][7]==total
    for i,x in enumerate(group,1):
        assert x[1]==i and x[2]<'2026-08-01'
        assert sum(row[col]==i for row in missing)==x[6]
        assert sum(0<(row[col] or 0)<=i for row in missing)==x[7]
rels='http://schemas.openxmlformats.org/officeDocument/2006/relationships'
parts=lambda i:(f'xl/worksheets/sheet{i}.xml',f'xl/worksheets/_rels/sheet{i}.xml.rels')
def string(node):
    return ''.join(t.text or '' for t in node.iterfind('.//{*}t'))
def extract(files):
    strings=[string(x) for x in ET.fromstring(files['xl/sharedStrings.xml'])]
    result={}
    for i in range(1,10):
        result[i]={}
        xml=ET.fromstring(files[parts(i)[0]])
        for cell in xml.iterfind('.//{*}c'):
            typ=cell.get('t')
            assert typ!='e',(i,cell.get('r'))
            value=cell.findtext('{*}v')
            if typ=='s':value=strings[int(value)]
            if typ=='inlineStr':value=string(cell)
            result[i][cell.get('r')]=value
    return result
def urls(values):
    return {k:v for k,v in values.items() if v and v.startswith('https://')}
def add_links(files):
    cells=extract(files)
    for i,values in cells.items():
        dest=urls(values)
        if not dest:continue
        sheet,rel=parts(i)
        if b'<x:hyperlinks>' in files[sheet]:continue
        markup,targets=[],[]
        for ref,url in dest.items():
            parsed=urlsplit(url)
            assert parsed.hostname and not parsed.username and not parsed.password
            ident='Web'+ref
            markup.append(f'<x:hyperlink ref="{ref}" xmlns:r="{rels}" r:id="{ident}"/>')
            targets.append(f'<Relationship Id="{ident}" Type="{rels}/hyperlink" TargetMode="External" Target={quoteattr(url)}/>')
        tag=b'<x:pageMargins'
        assert tag in files[sheet] and b'</Relationships>' in files[rel]
        files[sheet]=files[sheet].replace(tag,('<x:hyperlinks>'+''.join(markup)+'</x:hyperlinks>').encode()+tag,1)
        files[rel]=files[rel].replace(b'</Relationships>',''.join(targets).encode()+b'</Relationships>')
    return cells
def verify(path):
    with ZipFile(path) as z:
        assert z.testzip() is None
        files={k:z.read(k) for k in z.namelist()}
    for k,v in files.items():
        if k.endswith(('.xml','.rels')):ET.fromstring(v)
    cells=extract(files)
    assert len(ET.fromstring(files['xl/workbook.xml']).find('{*}sheets'))==9
    found=0
    for i,values in cells.items():
        sheet,rel=parts(i)
        doc=ET.fromstring(files[sheet])
        formulas={x.get('r'):float(x.findtext('{*}v')) for x in doc.iterfind('.//{*}c') if x.find('{*}f') is not None}
        if i==1:
            assert formulas==dict(zip('A6 C6 E6 G6 C9 C10 C11 C12'.split(),expected))
            continue
        if i==4:
            assert formulas=={f'J{j}':x[11] for j,x in enumerate(d['sample'],5)}
        else:assert not formulas
        tab=ET.fromstring(files[f'xl/tables/table{i-1}.xml'])
        assert tab.find('{*}autoFilter').get('ref')==tab.get('ref')
        assert int(re.search(r'\d+$',tab.get('ref'))[0])==[57,52,17,558,66,322,876,34][i-2]
        assert doc.find('.//{*}pane').get('state')=='frozen'
        targets={x.get('Id'):x.get('Target') for x in ET.fromstring(files[rel]) if x.get('TargetMode')=='External'}
        actual={x.get('ref'):targets[x.get('{'+rels+'}id')] for x in doc.iterfind('.//{*}hyperlink')}
        assert actual==urls(values) and len(targets)==len(actual)
        found+=len(actual)
    assert {cells[2]['A'+str(i)]:cells[2]['I'+str(i)] for i in range(5,58)}=={r[0]:r[-1] for r in d['catalog']}
    for i,x in enumerate(d['trials'],5):
        assert int(cells[6][f'C{i}'])==(date.fromisoformat(x[2])-date(1899,12,30)).days
        assert cells[6][f'I{i}']==x[-1]
    assert found>1300
    print('9 sheets, 8 filters, 21 formulas, 62 match dates,',found,'external link targets matched')
    return cells
with ZipFile(book) as z:files={k:z.read(k) for k in z.namelist()}
original=add_links(files)
temp=local/'checked.xlsx'
with ZipFile(temp,'w',compression=ZIP_DEFLATED) as z:
    for k,v in files.items():z.writestr(k,v)
assert original==verify(temp)
temp.replace(book)
digest=sha256(book.read_bytes()).hexdigest()
(local/'xlsx.sha256').write_text(digest+'  '+book.name+'\n',encoding='utf8')
print(digest,book.name)
