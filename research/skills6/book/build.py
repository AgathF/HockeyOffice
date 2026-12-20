"""Build the owner's static PlayerSkills v6 workbook and verify it against the JSONL views."""
import json, math, os, re, subprocess
from pathlib import Path
from xml.sax.saxutils import quoteattr
from zipfile import ZipFile, ZIP_DEFLATED, ZipInfo
from openpyxl import load_workbook
from views import WORK, OUTPUT, ROOT, prepare, col

RELS='http://schemas.openxmlformats.org/officeDocument/2006/relationships'

def finish(result):
    pages=result['pages']
    links=json.loads((WORK/'links.json').read_text(encoding='utf8'))
    with ZipFile(WORK/'rendered.xlsx') as raw:
        data={k:raw.read(k) for k in raw.namelist()}
    for n,targets in enumerate(links,1):
        path=f'xl/worksheets/sheet{n}.xml'
        refs=f'xl/worksheets/_rels/sheet{n}.xml.rels'
        sheet=data[path].decode('utf-8-sig')
        actions=[]; external=[]
        for i,(addr,to) in enumerate(targets.items()):
            if to.startswith('#'):
                target="'"+to[1:]+"'!A1"
                actions.append(f'<x:hyperlink ref="{addr}" location={quoteattr(target)}/>')
            else:
                assert to.startswith(('https://','http://')) and not re.search(r'[\r\n]',to)
                external.append(f'<Relationship Id="ps{i}" Type="{RELS}/hyperlink" Target={quoteattr(to)} TargetMode="External"/>')
                actions.append(f'<x:hyperlink ref="{addr}" r:id="ps{i}"/>')
        if external:
            rel=data[refs].decode('utf-8-sig')
            data[refs]=rel.replace('</Relationships>',''.join(external)+'</Relationships>').encode()
        assert '<x:pageMargins' in sheet and '<x:hyperlinks' not in sheet
        sheet=sheet.replace('<x:pageMargins',f'<x:hyperlinks xmlns:r="{RELS}">'+''.join(actions)+'</x:hyperlinks><x:pageMargins')
        if n>1:
            page=pages[n-2]
            split=2 if page['name'] in ('Пары','Цена') else 1
            def resize(hit):
                i=int(hit[1])-5
                if i<0:return hit[0]
                return re.sub(r'ht="[\d.]+"',f'ht="{page["heights"][i]}"',hit[0])
            sheet=re.sub(r'<x:row r="(\d+)"[^>]*>',resize,sheet)
            sheet=sheet.replace('ySplit="4" topLeftCell="A5" activePane="bottomLeft"',
                                f'xSplit="{split}" ySplit="4" topLeftCell="{col(split)}5" activePane="bottomRight"')
        data[path]=sheet.encode()
    # Keep relationship references stable across equivalent exports.
    ids={}
    def canonical(m):
        return m[1]+ids.setdefault(m[2],f'rId{len(ids)+1}'.encode())+b'"'
    for name in sorted(data):
        if name.endswith(('.rels','.xml')):
            data[name]=re.sub(rb'((?: Id| r:id)=")(R[0-9A-Fa-f]{16})"',canonical,data[name])
    tmp=WORK/'verified.xlsx'
    with ZipFile(tmp,'w') as archive:
        for path,content in data.items():
            archive.writestr(ZipInfo(path),content,compress_type=ZIP_DEFLATED)
    wb=load_workbook(tmp,data_only=True)
    assert wb.sheetnames==['Обзор']+[p['name'] for p in pages]
    def match(c,v):
        assert c.data_type!='e' and (v==c.value or (isinstance(v,(float,int)) and isinstance(c.value,(float,int)) and math.isclose(c.value,v,abs_tol=1e-10))), (c.parent.title,c.coordinate,c.value,v)
    for i,ws in enumerate(wb):
        for addr,to in links[i].items():
            link=ws[addr].hyperlink
            if to.startswith('#'):assert link.location=="'"+to[1:]+"'!A1"
            else:assert link.target==to
        if not i:
            for j,group in ((6,'controls'),(13,'dist')):
                for row_idx,record in enumerate(result['summary'][group],j):
                    for column_idx,value in enumerate(record,2):match(ws.cell(row_idx,column_idx),value)
            continue
        page=pages[i-1]
        assert ws.freeze_panes==('C5' if page['name'] in ('Пары','Цена') else 'B5')
        assert len(ws.tables)==1 and list(ws.tables.values())[0].autoFilter is not None
        assert ws.max_row==len(page['rows'])+4
        for j,c in enumerate(page['cols'],1):match(ws.cell(4,j),c['title'])
        for j,row in enumerate(page['rows'],5):
            for k,value in enumerate(row,1):
                cell=ws.cell(j,k)
                if cell.coordinate in links[i]:value='Ссылка'
                if value=='':value=None
                match(cell,value)
    wb.close()
    print('Verified',len(wb.sheetnames),'sheets,',sum(map(len,links)),'links. Totals',result['summary']['controls'][-1])
    OUTPUT.parent.mkdir(parents=True,exist_ok=True)
    tmp.replace(OUTPUT)

if __name__=='__main__':
    WORK.mkdir(exist_ok=True,parents=True)
    result=prepare()
    (WORK/'views.json').write_text(json.dumps(result,ensure_ascii=False,allow_nan=False),encoding='utf8')
    subprocess.run([os.environ.get('HO_NODE','node'),'--max-old-space-size=6144',str(ROOT/'book/render.mjs')],check=True)
    finish(result)
