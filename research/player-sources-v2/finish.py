"""Complete OOXML navigation, then verify the saved workbook cell by cell."""
from core import *
import re,textwrap,math
from xml.sax.saxutils import quoteattr
from zipfile import ZipFile,ZIP_DEFLATED
from openpyxl import load_workbook
def js(s):return json.loads((local/s).read_text(encoding="utf8"))
layout=js('layout.json')
views=js('views.json')
book=out/'HockeyOffice-PlayerSources-v2.xlsx'
rels='http://schemas.openxmlformats.org/officeDocument/2006/relationships'
def resize(found):
    n=int(found[1])
    if n<5:return found[0]
    row=views[i-2][n-5];h=0
    for key,label,width,*kind in layout['pages'][i-2]['cols']:
        s=str(row.get(key) or '')
        if kind==['link'] or not s:continue
        w=max(7,int(float(width)*.91))
        h=max(h,len(textwrap.wrap(s,width=w))*15+5)
    return re.sub(r'ht="([\d.]+)"',lambda m:'ht="'+str(min(402,max(h,float(m[1]))))+'"',found[0])
with ZipFile(local/'rendered.xlsx') as z:files={k:z.read(k) for k in z.namelist()}
for i,ln in enumerate(layout['links'],1):
    path=f'xl/worksheets/sheet{i}.xml'
    rp=f'xl/worksheets/_rels/sheet{i}.xml.rels'
    data=files[path].decode('utf-8-sig')
    edges=[];links=[]
    for j,(cell,target) in enumerate(ln.items(),1):
        if target.startswith('#'):
            loc="'"+target[1:]+"'!A1"
            links.append(f'<x:hyperlink ref="{cell}" location={quoteattr(loc)}/>')
        else:
            assert target.startswith(('https://','http://')) and not re.search(r'[\r\n]',target)
            edges.append(f'<Relationship Id="ps{j}" Type="{rels}/hyperlink" Target={quoteattr(target)} TargetMode="External"/>')
            links.append(f'<x:hyperlink ref="{cell}" r:id="ps{j}"/>')
    if edges:
        orig=files[rp].decode('utf-8-sig')
        files[rp]=orig.replace('</Relationships>',''.join(edges)+'</Relationships>').encode()
    assert '<x:pageMargins' in data and '<x:hyperlinks' not in data
    data=data.replace('<x:pageMargins',f'<x:hyperlinks xmlns:r="{rels}">'+''.join(links)+'</x:hyperlinks><x:pageMargins')
    if i>1:
        data=data.replace('ySplit="4" topLeftCell="A5" activePane="bottomLeft"','xSplit="1" ySplit="4" topLeftCell="B5" activePane="bottomRight"')
        data=re.sub(r'<x:row r="(\d+)"[^>]*>',resize,data)
    files[path]=data.encode()
tmp=local/'verified.xlsx'
with ZipFile(tmp,'w',ZIP_DEFLATED) as z:
    for k,b in files.items():z.writestr(k,b)
wb=load_workbook(tmp,data_only=True)
assert wb.sheetnames==['Обзор']+[s['name'] for s in layout['pages']]
for i,ws in enumerate(wb):
    for addr,target in layout['links'][i].items():
        link=ws[addr].hyperlink
        if target.startswith('#'):assert link.location=="'"+target[1:]+"'!A1"
        else:assert link.target==target
    if not i:continue
    page=layout['pages'][i-1]
    assert ws.freeze_panes=='B5' and len(ws.tables)==1 and list(ws.tables.values())[0].autoFilter is not None
    assert ws.max_row==page['end'],(ws.title,ws.max_row,page['end'])
    for j,(key,label,width,*kind) in enumerate(page['cols'],1):
        assert ws.cell(4,j).value==label,(ws.title,j,label,ws.cell(4,j).value)
        for k,r in enumerate(views[i-1],5):
            v=r.get(key)
            if v=='':v=None
            if kind==['link']:v='Открыть ↗' if str(v).startswith(('http://','https://')) else None
            c=ws.cell(k,j)
            assert c.data_type!='e' and (c.value==v or (isinstance(v,(float,int)) and isinstance(c.value,(float,int)) and math.isclose(c.value,v))),(ws.title,c.coordinate,c.value,v)
fields='profiles usable local only_context none new_E remaining_E'.split()
expect=[[r[k] for k in fields] for r in read('LeagueCoverage')]
expect.append([sum(x) for x in zip(*expect)])
for j,row in enumerate(expect,6):
    assert [wb.worksheets[0].cell(j,i).value for i in range(2,9)]==row,(j,row)
assert not any(c.value for c in wb.worksheets[-1][5])
wb.close()
tmp.replace(book)
print('Verified',len(wb.sheetnames),'sheets,',sum(map(len,layout['links'])),'links, totals',expect[-1])
