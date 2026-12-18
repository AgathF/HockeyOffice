"""Add native hyperlinks unsupported by the spreadsheet runtime, then verify the XLSX."""
from pathlib import Path
import json
import math
from xml.etree import ElementTree as ET
from xml.sax.saxutils import quoteattr
from zipfile import ZipFile, ZIP_DEFLATED

WORK = Path(__file__).resolve().parent / 'local' / 'bookwork'
OUT = WORK.parent / 'NHL-Opening-v1' / 'exports' / 'NHL-Opening-v1.xlsx'
SHEET = '{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
OFFICE = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships'
PACKAGE = 'http://schemas.openxmlformats.org/package/2006/relationships'


def add_links(src, manifest):
    replacements = {}
    sheets = {s['name'] for s in manifest}
    for i, tab in enumerate(manifest, 1):
        path = f'xl/worksheets/sheet{i}.xml'
        relpath = f'xl/worksheets/_rels/sheet{i}.xml.rels'
        xml = src.read(path).decode('utf-8')
        if not tab['links']:
            continue
        tags = []
        rels = ET.fromstring(src.read(relpath)) if relpath in src.namelist() else ET.Element('{'+PACKAGE+'}Relationships')
        for ref, dest in tab['links'].items():
            if 'sheet' in dest:
                assert dest['sheet'] in sheets
                where = "'" + dest['sheet'].replace("'", "''") + "'!A1"
                tags.append(f'<x:hyperlink ref="{ref}" location={quoteattr(where)}/>')
            else:
                url = dest['url']
                assert url.startswith(('https://', 'http://'))
                rid = 'NHLLink'+ref
                ET.SubElement(rels, '{'+PACKAGE+'}Relationship', Id=rid,
                              Type=OFFICE+'/hyperlink', Target=url, TargetMode='External')
                tags.append(f'<x:hyperlink ref="{ref}" r:id="{rid}"/>')
        if any('url' in x for x in tab['links'].values()):
            replacements[relpath] = ET.tostring(rels, encoding='utf-8', xml_declaration=True)
        assert '<x:hyperlinks' not in xml
        before = next(t for t in ('<x:printOptions','<x:pageMargins','<x:pageSetup','<x:tableParts','</x:worksheet>') if t in xml)
        links = f'<x:hyperlinks xmlns:r="{OFFICE}">' + ''.join(tags) + '</x:hyperlinks>'
        replacements[path] = xml.replace(before, links+before, 1).encode('utf-8')
    return replacements


def verify(path, manifest):
    with ZipFile(path) as z:
        assert z.testzip() is None
        doc = ET.fromstring(z.read('xl/workbook.xml'))
        assert [x.get('name') for x in doc.iter(SHEET+'sheet')] == [m['name'] for m in manifest]
        for i, tab in enumerate(manifest, 1):
            root = ET.fromstring(z.read(f'xl/worksheets/sheet{i}.xml'))
            assert not any(c.get('t')=='e' for c in root.iter(SHEET+'c')), tab['name']
            assert len(list(root.iter(SHEET+'hyperlink'))) == len(tab['links'])
            if i==1:
                cells = {c.get('r'):c for c in root.iter(SHEET+'c')}
                for addr,value in tab['checks'].items():
                    c = cells[addr]
                    assert c.find(SHEET+'f') is not None, addr
                    assert math.isclose(float(c.findtext(SHEET+'v')),value,abs_tol=1e-8), addr
                continue
            assert len(list(root.iter(SHEET+'row'))) == tab['rows']+3
            pane = root.find('.//'+SHEET+'pane')
            assert pane.get('state')=='frozen' and int(pane.get('xSplit'))==tab['freeze'] and int(pane.get('ySplit'))==3
            table = ET.fromstring(z.read(f'xl/tables/table{i-1}.xml'))
            assert table.get('ref') == table.find(SHEET+'autoFilter').get('ref') == tab['ref'], tab['name']
            if any('url' in dest for dest in tab['links'].values()):
                rels = ET.fromstring(z.read(f'xl/worksheets/_rels/sheet{i}.xml.rels'))
                targets = {a.get('Id'):a.get('Target') for a in rels}
                for e in root.iter(SHEET+'hyperlink'):
                    key = e.get('{'+OFFICE+'}id')
                    if key is not None:
                        assert targets[key] == tab['links'][e.get('ref')]['url']
            del root


def main():
    manifest = json.loads((WORK/'links.json').read_text(encoding='utf-8'))
    stage = WORK/'verified.xlsx'
    with ZipFile(WORK/'tables.xlsx') as src, ZipFile(stage,'w',compression=ZIP_DEFLATED,compresslevel=5) as out:
        changes = add_links(src,manifest)
        for key in src.namelist():
            if key not in changes:
                out.writestr(key,src.read(key))
        for key,body in changes.items():
            out.writestr(key,body)
    verify(stage,manifest)
    OUT.parent.mkdir(exist_ok=True,parents=True)
    stage.replace(OUT)
    print(f'{len(manifest)} sheets, {len(manifest[0]["checks"])} metrics, {OUT.stat().st_size} bytes')
    print(OUT)


if __name__ == '__main__':
    main()
