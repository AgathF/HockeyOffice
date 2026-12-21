"""Package only allow-listed, derived research products. No game assets or raw snapshots."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from hashlib import sha256
from xml.etree import ElementTree as ET
import json,subprocess
from audit import csvrows, L, ROOT, digest, H
from report import generate, OUT
from overlay import check

def git(*args):
    return subprocess.check_output(['git',*args],cwd=ROOT,text=True,encoding='utf8').strip()
def validate():
    model=json.loads((L/'model/checks.json').read_text('utf8'))
    assert model['sha256']==digest(L/'corrections.csv')
    assert model['full']['changed']=={'shot_block':388,'positioning':56}
    assert model['direct']==564 and model['corrections']==1408
    for s in ('base','fixed','full'):check(L/'model'/s,model[s]['hashes'])
    delta=json.loads((L/'patch/manifest.json').read_text('utf8'))
    assert digest(L/'patch/changes.jsonl')==delta['changes']
    assert all(delta[s]==model[s]['hashes'] for s in ('base','full'))
    for line in (L/'impact/inputs.sha256').read_text('utf-8-sig').splitlines():
        h,p=line.split('  ',1)
        assert digest(H/p)==h,p
    manifest=json.loads((L/'parquet/manifest.json').read_text('utf8'))
    assert len(manifest)==47 and len({t['table'] for t in manifest})==47
    for t in manifest:
        f=L/'parquet'/(t['table']+'.parquet')
        state=json.loads(f.with_suffix('.verified.json').read_text('utf8'))
        assert t==state['file'] and t['codec']=='ZSTD'
        assert digest(f)==t['sha256'] and digest(L/'tables'/(t['table']+'.jsonl'))==state['input']
    assert {t['table']:t['rows'] for t in manifest}.items() >= {
      'Events':73990,'Games':94424,'Changes':396,'SkillDelta':444,'Corrections':1955,'Sources':44,
      'Growth38':38,'Tactics14':14,'Ratings31':31,'Impact80':269,'Skills6':56501,'Roles6':38263}.items()
    with ZipFile(OUT/'HockeyOffice-PlayerSkills-v61.xlsx') as z:
        assert z.testzip() is None
        tables=[ET.fromstring(z.read(x)) for x in z.namelist() if x.startswith('xl/tables/table') and x.endswith('.xml')]
        assert len(tables)==9 and all(t.find('{*}autoFilter') is not None for t in tables)
        assert any(t.get('ref')=='A4:G48' for t in tables)
        cells=[c for c in ET.fromstring(z.read('xl/worksheets/sheet1.xml')).findall('.//{*}c') if c.find('{*}f') is not None]
        assert len(cells)==165 and all(c.find('{*}v') is not None and c.get('t')!='e' for c in cells)
    return manifest

def main():
    manifest=validate()
    assert not git('status','--porcelain')
    assert git('branch','--show-current')=='research/player-skills-v61'
    sha=git('rev-parse','HEAD')
    generate(sha)
    resume=OUT/'CONTINUE-v61.md'
    resume.write_text(f"""# PlayerSkills v6.1 · 21.12.2026

Готов отдельный исследовательский кандидат, без импорта. Рабочая ветка research/player-skills-v61.
Каталог F:\\KHL\\Research-PlayerSkills-v61\\research\\skills61.
Основа PlayerSources v3 — 474bcfe91ec0f56d9441f95981c2aba78f5e43cf.
Снимок v6 — 08443ab389b0d097742ffa2543800e54598c2fbf.
Сверка RC7 — c7583572735a849aa5330ec2f5c53dbe44c3cfc5.
[Промежуточный этап](https://github.com/AgathF/HockeyOffice/commit/e12274117845fc561fe1472f76beee7e0e128181)
[Итоговый код](https://github.com/AgathF/HockeyOffice/commit/{sha}) — {sha}.

Записи для решения — local/corrections.csv, рабочие версии — local/model/base, fixed и full.
Разница и её SHA-256 — local/patch/manifest.json. Парные проверки — local/impact.
Кеш матчей в local/events, состояния источников в local/sources.csv. Готовые файлы в outputs.
Полный вариант — 396 игроков, 388 с изменением блока, 31 с изменением рейтинга.
До решения владельца оставить RC7 и RC8 на v6. Условия и откат описаны в INTEGRATION.md.
""",encoding='utf8')
    data={}
    def add(f,name):
        assert f.is_file() and name not in data and not name.startswith('/') and '..' not in name
        assert f.suffix not in ('.hcoop','.gz','.exe','.dll','.bundle')
        data[name]=f
    for f in (L/'model/full').glob('*.jsonl'):add(f,'candidate/'+f.name)
    for n in ('changes.jsonl','manifest.json'):add(L/'patch'/n,'patch/'+n)
    for n in ('checks.json','preflight.json'):add(L/'model'/n,'checks/'+n)
    add(L/'impact/inputs.sha256','checks/inputs.sha256')
    for n in 'corrections exceptions control23 orphan sources pathways changed ratings31 tactics14 growth38 skill_delta'.split():
        add(L/(n+'.csv'),'csv/'+n+'.csv')
    for d in ('model','impact','origin'):
        for f in (L/d).glob('*.csv'):
            if f.stem.startswith(('old','pre','control','pilot')):continue
            add(f,'csv/'+d+'/'+f.name)
    add(L/'events/html.csv','csv/events/html.csv')
    for t in manifest:
        name=t['table']+'.parquet'
        add(L/'parquet'/name,'parquet/'+name)
    add(L/'parquet/manifest.json','parquet/manifest.json')
    for name in git('ls-files','--','.').splitlines():
        if name.startswith('.'):continue
        assert name.split('/')[0] not in ('local','outputs')
        add(ROOT/name,'code/'+name)
    add(ROOT/'INTEGRATION.md','INTEGRATION.md')
    add(resume,resume.name)
    stem='HockeyOffice-PlayerSkills-v61'
    for ext in ('.html','.xlsx'):add(OUT/(stem+ext),stem+ext)
    archive=OUT/(stem+'.zip')
    hashes={k:digest(f) for k,f in sorted(data.items())}
    with ZipFile(archive,'w',ZIP_DEFLATED,compresslevel=6) as z:
        for k,f in sorted(data.items()):z.write(f,k)
        z.writestr('CONTENTS.sha256',''.join(f'{v}  {k}\n' for k,v in hashes.items()))
    with ZipFile(archive) as z:
        assert z.testzip() is None and len(z.namelist())==len(data)+1
        for k,v in hashes.items():assert sha256(z.read(k)).hexdigest()==v
    files=[archive,OUT/(stem+'.html'),OUT/(stem+'.xlsx'),resume]
    (OUT/'SHA256-PlayerSkills-v61.txt').write_text(''.join(f'{digest(f)}  {f.name}\n' for f in files),encoding='utf8')
    print(sha,len(data),'verified files plus manifest',archive.stat().st_size)

if __name__=='__main__':main()
