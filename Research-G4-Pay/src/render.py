from pathlib import Path
import re,html,csv
esc=html.escape
def inline(s):
 x=esc(s)
 x=re.sub(r'\[([^\]]+)\]\((https?://[^\s)]+)\)',r'<a href="\2" target="_blank" rel="noopener noreferrer">\1</a>',x)
 return re.sub(r'\*\*(.+?)\*\*',r'<strong>\1</strong>',x)
s=Path('G4-Pay.md').read_text(encoding="utf-8-sig")
chapters=re.findall(r'^## (\d+)\. (.*)$',s,flags=re.M)
assert len(chapters)==11
def build(s):
 body=[];table=False;ol=False;ul=False;code=False;section=0
 for line in s.strip().splitlines()+['']:
  line=line.strip()
  if not line.startswith('|') and table:
   body.append('</tbody></table></div>');table=False
  if ol and not re.match(r'\d+\. ',line):body.append('</ol>');ol=False
  if ul and not line.startswith('- '):body.append('</ul>');ul=False
  if line.startswith(chr(96)*3):
   body.append('</code></pre>' if code else '<pre><code>');code=not code;continue
  if code:body.append(esc(line));continue
  if not line:continue
  if line.startswith('|'):
   cols=[a.strip() for a in line.strip('|').split('|')]
   if re.fullmatch(r'[-:]+',cols[0]):continue
   if not table:
    table=True;n=len(cols);body.append('<div class="scroll"><table><thead><tr>'+''.join('<th>'+inline(c)+'</th>' for c in cols)+'</tr></thead><tbody>')
   else:
    assert len(cols)==n,line
    body.append('<tr>'+''.join('<td>'+inline(c)+'</td>' for c in cols)+'</tr>')
  elif line.startswith('# '):continue
  elif line.startswith('## '):
   section+=1
   body.append('<h2 id="s%d">'%section+inline(line[3:])+'</h2>')
  elif line.startswith('### '):body.append('<h3>'+inline(line[4:])+'</h3>')
  elif re.match(r'\d+\. ',line):
   if not ol:body.append('<ol>');ol=True
   body.append('<li>'+inline(line.split('. ',1)[1])+'</li>')
  elif line.startswith('- '):
   if not ul:body.append('<ul>');ul=True
   body.append('<li>'+inline(line[2:])+'</li>')
  elif not section and line.startswith('**G4.1'):continue
  else:body.append('<p>'+inline(line)+'</p>')
 return '\n'.join(body)
css="""
:root{--ink:#172944;--accent:#116b61;--line:#d6e0e5;--sheet:#f4f7f8}
*{box-sizing:border-box}body{margin:0;color:var(--ink);font:17px/1.6 'Segoe UI',Arial,sans-serif;background:white;font-variant-numeric:tabular-nums}
header{background:#112948;color:#fff;border-top:7px solid #53c9b9}
.wrap{max-width:1260px;margin:auto;padding:0 40px}
header .wrap{padding-top:40px;padding-bottom:38px}
.hd{display:flex;justify-content:space-between;font-size:13px;font-weight:650;letter-spacing:1.6px;color:#a6e2d9}
h1{font-size:clamp(34px,4vw,60px);letter-spacing:-.035em;margin:19px 0 15px;line-height:1.07;font-weight:670}header p{max-width:870px;color:#dce7f1;margin:7px 0 20px;font-size:18px}
.nums{display:flex;gap:40px;flex-wrap:wrap;border-top:1px solid #45617a;padding-top:21px}.nums b{display:block;color:white;font-size:29px;font-weight:620;line-height:1.3}.nums span{font-size:14px;color:#cee1ef}
a{color:var(--accent);text-decoration:underline;text-underline-offset:3px;text-decoration-color:#9bbfba}a:hover{color:#bf481e}
.grid{display:grid;grid-template-columns:230px minmax(0,1fr);gap:44px}
nav{position:sticky;top:10px;align-self:start;padding:25px 0 10px;max-height:97vh;overflow:auto}nav a{font-size:14px;color:#294363;display:flex;gap:12px;line-height:1.33;padding:10px 0;text-decoration:none;border-bottom:1px solid var(--line)}
nav b{font-weight:600;color:#158474;font-size:13px}nav small{display:block;color:#4f657c;font-weight:600;letter-spacing:1.4px;margin-bottom:8px}
article{min-width:0;padding:24px 0 68px}
h2,h3{line-height:1.2;letter-spacing:-.02em}h2{font-size:30px;margin:48px 0 19px;border-top:2px solid #1c786e;padding-top:19px;scroll-margin-top:12px}h3{font-size:22px;margin:32px 0 13px;color:#1b3d60}
p,li{margin:0 0 14px}article>p:first-child{color:#3f586c;font-size:15px;margin-top:8px}article h2:first-of-type{margin-top:24px}
.scroll{overflow:auto;border:1px solid var(--line);margin:24px 0}table{border-collapse:collapse;width:100%;font-size:14.5px;line-height:1.42;overflow-wrap:normal}
td,th{text-align:left;padding:11px 12px;vertical-align:top}th{font-weight:600;color:white;background:#193957}
td{border-bottom:1px solid var(--line)}tr:last-child td{border-bottom:none}tr:nth-child(even) td{background:var(--sheet)}tr:hover td{background:#e8f7f4}td:first-child{font-weight:600;min-width:100px}td{min-width:66px}
pre{white-space:pre-wrap;background:var(--sheet);padding:20px}footer{margin-top:42px;padding-top:16px;border-top:1px solid var(--line);color:#516075;font-size:14px}
@media(max-width:980px){.grid{display:block}.wrap{padding:0 20px}nav{position:static;display:grid;grid-template-columns:1fr 1fr;gap:0 18px;max-height:none}nav small{grid-column:1/-1}.nums{gap:16px 36px}h2{font-size:26px}body{font-size:16px}article{padding-top:12px}table{min-width:630px}}
@media(max-width:520px){.hd{display:block}.hd span{display:block}.nums span{max-width:42%}nav a{font-size:13px}nav{display:block}.nums b{font-size:24px}}
@media print{@page{size:A4;margin:16mm 13mm}body{font:10.4pt/1.4 Arial,sans-serif}nav{display:none}.wrap,header .wrap,article{padding:0}.grid{display:block}.scroll{overflow:visible}header,th,td,header p,.hd,.nums b,.nums span{color:#172944;background:#fff}h1{font-size:26pt}h2{font-size:17pt;margin:18pt 0 10pt}h3{font-size:13pt}h1,h2,h3{break-after:avoid}tr{break-inside:avoid}table{font-size:8.5pt;min-width:0}td,th{overflow-wrap:anywhere;min-width:0!important;padding:5px}th{border-bottom:2px solid var(--ink)}.nums{gap:20px;padding-bottom:12px}.nums b{font-size:16pt}.nums span{font-size:9pt}p{orphans:3;widows:3}}
"""
nav=''.join('<a href="#s'+i+'"><b>'+i.zfill(2)+'</b>'+esc(x)+'</a>' for i,x in chapters)
nav+='<a href="#files"><b>А</b>Словарь данных и файлы</a>'
manual=build(Path("README.md").read_text(encoding="utf-8-sig")).replace('id="s','id="appendix')
page="""<!doctype html><html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>HockeyOffice · Зарплаты и цена обмена</title><style>"""+css+"""</style></head>
<body><header><div class="wrap"><div class="hd"><span>HOCKEYOFFICE &nbsp; / &nbsp; G4.1 + G4.2</span><span>13 ДЕКАБРЯ 2026</span></div>
<h1>Зарплаты и цена обмена</h1>
<p>Как сохранить гарантию игроку, рассчитать нагрузку на клуб и понять, на каких условиях продавцу выгодно отдать ключевого хоккеиста.</p>
<div class="nums"><span><b>2 504</b>игровых ID на старте</span><span><b>344 из 554</b>суммы КХЛ из публикаций</span><span><b>28</b>сделок ЦСКА по архиву</span><span><b>40 681</b>допустимая пара для проверки</span></div></div></header>
<main class="wrap grid"><nav><small>СОДЕРЖАНИЕ</small>"""+nav+"""</nav><article>"""+build(s)+'<h2 id="files">А. Словарь данных и файлы</h2>'+manual+'<footer>HockeyOffice · 0.41.3 G1.2 · Исследование G4 · Денежные сведения требуют проверки перед переносом в игру.</footer></article></main></body></html>'
Path('G4-Pay.html').write_text(page,encoding='utf-8')
print('html',len(page),'bytes',len(page.encode()),page.count('<table>'),'tables')
