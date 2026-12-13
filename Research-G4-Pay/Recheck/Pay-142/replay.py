"""Запуск из Research-G4-Pay. Пишет только в work/replay-142 и Recheck."""
from pathlib import Path
import csv,os,zipfile,hashlib,io,contextlib
os.chdir(Path(__file__).resolve().parents[2])
def sha(b):return hashlib.sha256(b).hexdigest()
dest=Path("work/replay-142")
dest.mkdir(exist_ok=True,parents=True)
proof=[]
def check(what,name,a,b):
 proof.append(dict(test=what,file=name,current=sha(a),reference=sha(b),ok=a==b))
def deps(label):
 for r in csv.DictReader(open('input-hashes.csv',encoding='utf-8-sig')):
  b=Path(r['path']).read_bytes()
  proof.append(dict(test=label,file=r['path'],current=sha(b),reference=r['sha256'],ok=sha(b)==r['sha256'] and len(b)==int(r['bytes'])))
deps("before")
with zipfile.ZipFile("Recheck/G4-original.zip") as z:
 for name in z.namelist():
  if name.endswith('/'):continue
  b=Path(name).read_bytes()
  if name=='input-hashes.csv':b=b''.join(line for line in b.splitlines(True) if b'LeagueClubs.csv' not in line)
  if name=='src/audit.py':b=b.replace(b"assets=['LeagueClubs','LeaguePlayers'",b"assets=['LeaguePlayers'")
  check("preserved_except_dependency",name,b,z.read(name))
with open(dest/"run.txt","w",encoding='utf-8') as log,contextlib.redirect_stdout(log):
 for s,old,new in [('audit',"f.to_csv(name+'.csv',","f.to_csv('work/replay-142/'+name+'.csv',"),('finance',"f.to_csv(name+'.csv',","f.to_csv('work/replay-142/'+name+'.csv',"),('tests',"open('tests.csv',","open('work/replay-142/tests.csv',"),('render',"Path('G4-Pay.html').write_text","Path('work/replay-142/G4-Pay.html').write_text")]:
  f=Path('src')/(s+'.py')
  src=f.read_text('utf-8-sig')
  assert src.count(old)==1
  exec(compile(src.replace(old,new),str(f),'exec'),dict(__name__='__main__',__file__=str(f)))
for f in list(Path('.').glob('*.csv'))+[Path('G4-Pay.html')]:
 check("recalculated",f.name,(dest/f).read_bytes(),f.read_bytes())
deps("after")
with open("Recheck/Pay-142/replay-checks.csv","w",encoding='utf-8-sig',newline='') as h:
 w=csv.DictWriter(h,fieldnames=proof[0]);w.writeheader();w.writerows(proof)
print(len(proof),[r['file'] for r in proof if not r['ok']])
assert all(r["ok"] for r in proof)
