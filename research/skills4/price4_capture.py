"""Convert saved, permitted text exports into the two private playoff inputs."""
from argparse import ArgumentParser
import csv
from pathlib import Path
import re
from price4_playoffs import ROLES

def cells(line):
    line=re.sub(r'^L[0-9]+:\s*','',line.strip())
    line=re.sub(r'【\d+†([^】]+)】',r'\1',line)
    return [s.strip() for s in line.split('|')]

def vhl(lines):
    role=None
    for line in lines:
        c=cells(line)
        if c[0] in ('## Вратари','## Защитники','## Нападающие'):
            role={'## Вратари':'G','## Защитники':'D','## Нападающие':'F'}[c[0]]
        if not role or len(c)<17 or not c[3].isdigit() or int(c[3])<=0:continue
        assert len(c)==(17 if role=='G' else 27)
        yield [role,*c]

def khl(lines,role):
    for line in lines:
        c=cells(line)
        if len(c)!=13 or not c[0].isdigit() or not c[5].isdigit() or int(c[5])<=0:continue
        yield [role,*c[3:]]

def build(src,dest):
    def read(name):return (src/name).read_text(encoding='utf-8-sig').splitlines()
    def save(name,rows,expected):
        assert len(rows)==expected,(name,len(rows))
        with (dest/name).open('x',encoding='utf-8',newline='')as f:
            csv.writer(f,delimiter='\t',lineterminator='\n').writerows(rows)
    dest.mkdir(parents=True,exist_ok=True)
    save('1375.tsv',list(vhl(read('1375.txt'))),427)
    saved=[r for role,key in ROLES.items() for r in khl(read(key+'.txt'),role)]
    save('khl.tsv',saved,60)

if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('source',type=Path)
    args.add_argument('destination',type=Path)
    opts=args.parse_args()
    build(opts.source,opts.destination)
