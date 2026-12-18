"""Verify the licensed derivative, retain independent credits and convert losslessly to WebP."""
import base64,csv,hashlib,io,json,re,sys,unicodedata
from pathlib import Path
from collections import defaultdict, Counter
from urllib.parse import unquote
from PIL import Image
src,out=map(Path,sys.argv[1:3])
local=Path(__file__).resolve().parents[2]/'local'
cache=local/'pictures'
dest=local/'media/webp';dest.mkdir(parents=True,exist_ok=True)
def read(n):
    with (src/(n+'.csv')).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f,delimiter=';'))
def key(n):return re.sub('[^a-z]','',unicodedata.normalize('NFKD',n.lower().replace('ø','o')))
def digest(data):return hashlib.sha256(data).hexdigest()
original=read('Portraits')
names=defaultdict(set)
for x in read('Players'):names[key(x['first_name']+' '+x['last_name'])].add(x['nhl_id'])
for x in read('Staff')+read('Coaches'):
    if x['staff_id']:names[key(x['name_en'])].add(x['staff_id'])
# Full English spelling in the Wikimedia file or linked athlete biography.
manual={'Colangelo':'8482118','Alex Kerfoot':'8477021','Cameron York':'8481546','Matthew Savoie':'8483512',
        'Phoenix Copley':'8477831','Maxim Tsyplakov':'8484958'}
registry=json.loads((cache/'manifest.json').read_text(encoding='utf8'))
checked={k:(date,ok) for k,date,ok in json.loads((cache/'commons.json').read_text(encoding='utf8'))}
seen={x['sha256'] for x in original if x['sha256']}
for x in registry:
    title=unquote(x['sourceUrl']).split('File:')[-1].replace('_',' ')
    ids=names[key(x['name'])]
    i=manual.get(x['name'],next(iter(ids)) if len(ids)==1 else '')
    if not i:continue
    assert x['file']==Path(x['file']).name
    data=base64.b64decode((cache/(x['file']+'.b64')).read_text().strip(),validate=True)
    assert hashlib.sha1(b'blob '+str(len(data)).encode()+b'\0'+data).hexdigest()==x['sha']
    date,license_ok=checked.get(x['file'],('',0))
    link=x['licenseUrl'] or x['sourceUrl']
    ok=bool(x['sourceUrl'].startswith('https://commons.wikimedia.org/wiki/File') and x['author'].strip() and
       re.fullmatch(r'CC BY(?:-SA)? [234]\.[05](?: at| de)?|CC0|Public domain',x['license']))
    assert ok
    note='Preserve creator, title, source, licence and conversion note.'
    if 'BY-SA' in x['license']:note+=' Derivative retains the same licence.'
    isstaff=i.startswith('staff:')
    match='alias' if x['name'] in manual else 'unique_name'
    name_in_title=key(x['name'].split()[-1]) in key(title) or x['name'] in manual or x['name']=='Joel Quenneville'
    status='verified' if license_ok and date and date<='2026-08-01' else 'reference_only'
    if status=='verified' and not name_in_title:status='caption_review'
    row={k:'' for k in original[0]}
    row.update(asset_id='media:nhl2:'+digest(x['sourceUrl'].encode())[:20],kind='staff' if isstaff else 'player',
       staff_id=i if isstaff else '',nhl_id='' if isstaff else i,name=x['name'],title=title,source='Wikimedia Commons',
       source_url=x['sourceUrl'],author=x['author'],credit=x['author'],license=x['license'],license_url=link,conditions=note,
       event_date=date if date<='2026-08-01' else '',retrieved_at='2026-12-18',asset_status='reference_only',review=status,
       mirror_url='https://github.com/Meta-CTO/ducks-offseason-tracker/blob/'+x['ref']+'/public/headshots/'+x['file'],
       mirror_blob_sha1=x['sha'],source_sha256=digest(data),rights='reference_only',redistribute=0,downloaded=0,
       match_basis=match,biography_url=x['wikipedia'],license_check='commons' if license_ok else 'credit_only',mirror_published_at='2026-08-21')
    if status=='verified':
        with Image.open(io.BytesIO(data)) as img:
            size='%dx%d'%img.size
            buf=io.BytesIO()
            img.convert('RGBA' if 'A' in img.getbands() else 'RGB').save(buf,format='WEBP',lossless=True,method=4)
            content=buf.getvalue()
        if digest(content) in seen:continue
        seen.add(digest(content))
        file='v2-'+x['key']+'.webp'
        assert Path(file).name==file
        (dest/file).write_bytes(content)
        row.update(source_size=size,output_size=size,asset_status='licensed_webp',file_path='media/webp/'+file,sha256=digest(content),
              changes='Square thumbnail from Meta-CTO, lossless WebP conversion. No alteration to the crop.',rights=x['license'],
              redistribute=1,downloaded=1,review='archive_photo')
    original.append(row)
out.mkdir(parents=True,exist_ok=True)
with (out/'Portraits.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,dict.fromkeys(k for x in original for k in x),delimiter=';',lineterminator='\n')
    w.writeheader();w.writerows(original)
assert len({x['asset_id'] for x in original})==len(original)
print('Portraits',len(original),'files',len(seen),Counter(x['kind'] for x in original if x['file_path']))
