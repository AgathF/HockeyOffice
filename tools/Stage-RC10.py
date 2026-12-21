"""Build a private, reversible comparison projection. Does not read/write saves or install into the game."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()

def run(script, *args):
    subprocess.run([sys.executable,'-B',script,*args],check=True)

def main(root,dest):
    old=root/'Research-PlayerSkills-v6/research/skills6/local/tables'
    skills=root/'Research-PlayerSkills-v61/research/skills61'
    opening=root/'Research-VHL-Opening-v2'
    package=opening/'artifacts/vhl2/package'
    manifest=json.loads((skills/'local/patch/manifest.json').read_bytes())
    if manifest['import_authorized'] or not manifest['cutoff'].startswith('2026-08-01'):
        raise ValueError('Unexpected scope')
    dest.mkdir(parents=True,exist_ok=False)
    s,v=dest/'PlayerSkills',dest/'VHL'
    s.mkdir()
    v.mkdir()
    for f in ('manifest.json','changes.jsonl'):
        shutil.copyfile(skills/'local/patch'/f,s/f)
    for f in ('manifest.json','forward.csv','reverse.csv'):
        shutil.copyfile(package/f,v/f)
    shutil.copyfile(skills/'local/impact/Aliases.csv',s/'Aliases.csv')
    shutil.copyfile(skills/'overlay.py',s/'overlay.py')
    shutil.copyfile(opening/'research/vhl-opening-v2/patch.py',v/'patch.py')
    run(s/'overlay.py','stage','--patch',s,'--input',old,'--out',s/'v61')
    run(v/'patch.py','forward',package/'RC8.json',v/'proposal.json','--package',v)
    with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
        tmp=Path(tmp)
        run(s/'overlay.py','rollback','--patch',s,'--input',s/'v61','--out',tmp/'v6')
        run(v/'patch.py','reverse',v/'proposal.json',tmp/'RC8.json','--package',v)
        pairs=[(tmp/'v6'/(n+'.jsonl'),old/(n+'.jsonl')) for n in manifest['base']]
        pairs.append((tmp/'RC8.json',package/'RC8.json'))
        for a,b in pairs:
            if a.read_bytes()!=b.read_bytes():raise ValueError('Rollback failed '+a.name)
        print('Byte-identical rollback:',len(pairs))
    (dest/'STATUS.txt').write_text('RC10 / 01.08.2026 / только для владельца. Сравнение вне игры.\n'
        'Установка и импорт не разрешены. Игра остаётся на PlayerSkills v6 и Opening RC8.\n'
        'Проверка отката в новые каталоги из корня пакета с Python 3.12\n'
        'python -B PlayerSkills/overlay.py rollback --patch PlayerSkills --input PlayerSkills/v61 --out restored-v6\n'
        'python -B VHL/patch.py reverse VHL/proposal.json restored-RC8.json --package VHL\n',
        encoding='utf-8-sig')
    entries=[f'{sha(p)}  {p.relative_to(dest).as_posix()}' for p in sorted(dest.rglob('*')) if p.is_file()]
    (dest/'SHA256.txt').write_text('\n'.join(entries)+'\n',encoding='utf-8')
if __name__=='__main__':
    main(Path(sys.argv[1]),Path(sys.argv[2]))
