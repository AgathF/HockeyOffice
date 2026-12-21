"""Add external document links, dual-axis frozen panes and measured row heights. Check the result."""
import datetime, json, zipfile, re
from pathlib import Path
from xml.etree import ElementTree as E
from openpyxl import load_workbook
from openpyxl.utils import get_column_letter
from patch import require
w=Path(__file__).resolve().parents[2]/"artifacts/vhl2"
layout=json.loads((w/"layout.json").read_bytes())
tables=json.loads((w/"tables.json").read_bytes())
X="{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
P="{http://schemas.openxmlformats.org/package/2006/relationships}"
R="{http://schemas.openxmlformats.org/officeDocument/2006/relationships}"
for prefix,namespace in [("x",X),("",P),("r",R)]:E.register_namespace(prefix,namespace[1:-1])
with zipfile.ZipFile(w/"draft.xlsx") as f:files={k:f.read(k) for k in f.namelist()}
target=w/"package/HockeyOffice-VHL-Opening-v2.xlsx"
links=0
for i,plan in enumerate(layout,2):
    fname=f"xl/worksheets/sheet{i}.xml"
    rname=f"xl/worksheets/_rels/sheet{i}.xml.rels"
    s=E.fromstring(files[fname])
    rel=E.fromstring(files[rname])
    p=s.find(".//"+X+"pane")
    p.set("xSplit",str(plan["freeze"]))
    p.set("topLeftCell",get_column_letter(plan["freeze"]+1)+"4")
    p.set("activePane","bottomRight")
    s.find(".//"+X+"sheetView").set("zoomScale","85")
    h=E.Element(X+"hyperlinks")
    for row in s.find(X+"sheetData"):
        r=int(row.get("r"))
        if r<4:continue
        row.set("ht",str(plan["heights"][r-4]));row.set("customHeight","1")
        for j,k in enumerate(plan["keys"],1):
            url=tables[plan["id"]][r-4][k]
            if not isinstance(url,str) or not re.fullmatch(r"https://[^\s<>]+",url):continue
            ref=get_column_letter(j)+str(r)
            ident="link"+ref
            E.SubElement(h,X+"hyperlink",{"ref":ref,R+"id":ident})
            E.SubElement(rel,P+"Relationship",Id=ident,TargetMode="External",Target=url,Type=R[1:-1]+"/hyperlink")
            links+=1
    if len(h):
        s.insert(list(s).index(s.find(X+"mergeCells"))+1,h)
    files[fname]=E.tostring(s,encoding="utf-8",xml_declaration=True)
    files[rname]=E.tostring(rel,encoding="utf-8",xml_declaration=True)
with zipfile.ZipFile(target,"w",compression=zipfile.ZIP_DEFLATED) as z:
    for k,b in files.items():z.writestr(k,b)
b=load_workbook(target,data_only=True)
require(len(b.worksheets)==10,"expected ten tabs")
require([b["Обзор"][k].value for k in ["B9","C9","D9","E9","F9","B12","B13","B14","B15"]]==[62,19,20,301,402,81,321,8,13],"formulas")
for plan in layout:
    s=b[plan["title"]];t=tables[plan["id"]]
    require(s.max_row==len(t)+3 and s.max_column==len(plan["keys"]) and
            s.freeze_panes==get_column_letter(plan["freeze"]+1)+"4","view "+s.title)
    tab=s.tables["HO_"+plan["id"]]
    require(tab.autoFilter and tab.autoFilter.ref==tab.ref,"filter")
    for i,rec in enumerate(t,4):
        for j,key in enumerate(plan["keys"],1):
            cell=s.cell(i,j)
            val=cell.value
            if isinstance(val,datetime.datetime):val=val.date().isoformat()
            if val is None:val=""
            require(cell.data_type!="e" and val==rec[key],f"cell {s.title} {i} {key}")
            if cell.hyperlink:require(cell.hyperlink.target==val,"link")
print(len(layout),"tables with filters, checked all cells,",links,"active source links")
