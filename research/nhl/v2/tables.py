"""Preserve v1 physical types unless a column actually changed; only rebuild changed tables."""
from common import *
import re, subprocess, math
EXTRA={
'OutsideCohort':('reports','nhl_id','ID из позднего реестра NHLPA вне v1. На дату среза принадлежность не назначалась'),
'BudgetOptions':('reports','club out_id in_id','Варианты для проверки освобождения места под потолком без перевода прав'),
'OpeningClubs':('game_ready_v2','club','План комплектования, сила и сценарий бюджета 32 клубов'),
'OpeningLines':('game_ready_v2','nhl_id','Проекция звеньев, пар, вратарей и скамейки на старт сезона'),
'OpeningPlayers':('game_ready_v2','nhl_id','Отобранные профили для просмотра интегратором'),
'OpeningObligations':('game_ready_v2','club season','По годам, все известные соглашения при ставке НХЛ'),
'OpeningProspects':('game_ready_v2','nhl_id','Контракты и ориентиры для проверки прав на молодёжь'),
'ImportProfiles':('reports','nhl_id','Раздельные статусы и причины исключения из игрового набора'),
'ImportBlockers':('reports','','Препятствия и вопросы на уровне клуба и игрока'),
'BioEvidence':('normalized','','Уточнения биографий и локализации по полям'),
'JulyMarket':('normalized','nhl_id','Квалификационные предложения и категории рынка на 1 июля'),
'OrganizationReview':('reports','nhl_id','Цепочка от последнего матча к решению о клубе'),
'SalaryEstimates':('game_ready_v2','nhl_id season','Расчёт зарплаты и нагрузки, не выплата'),
'ClubCapAdjustments':('normalized','','Отдельные суммы выкупов и иных поправок к потолку'),
'ContractAudit':('reports','','Обоснования и расхождения по суммам и срокам'),
'StaffTeamContext':('derived','club season','Контекст оценки тренеров за три сезона'),
'SkillEvents':('derived','nhl_id season game_type','Индикаторы по событиям, по амплуа'),
'SkillCoverage':('reports','skill','Источник сигнала и доли четырёх видов оценки'),
'ScaleProfiles':('derived','league player_key','Сопоставимые профили регулярки и резерв'),
'ScaleDistribution':('derived','','Распределения по лиге, амплуа, возрастной группе и показателю'),
'ScaleEffects':('derived','','Сдвиги при переходе между лигами и ограничения'),
'ScaleExamples':('derived','league position cohort rank','Сравнение групп по амплуа'),
'ScaleReview':('reports','','Оценки для индивидуальной перепроверки'),
'ScaleTransitions':('derived','','Прямые и косвенные переходы игроков'),
'V2Inputs':('raw','file','Проверяемые входные файлы дополнения v2'),
'CoverageChange':('reports','metric','Сравнение покрытий v1 и v2'),
}
def detect(name,col,values,old):
    if old:return old
    if col.endswith(('_date','_at')) or col in ('as_of','prior_game','latest_move'):
        return 'DATE' if all(re.fullmatch(r'\d{4}-\d\d-\d\d',x) for x in values) else 'STRING'
    if col in ('person_id','staff_id','jersey_last','reported','source_key','player_key','selected','v1_or_input','file','sha256','name_ru','model'):return 'STRING'
    if col.endswith('_usd') and all(re.fullmatch('-?[0-9]+',v) for v in values):return 'INT64'
    if not values:return 'STRING'
    if all(re.fullmatch(r'-?(0|[1-9]\d*)',v) for v in values):
        return 'INT32' if all(-2**31<=int(v)<2**31 for v in values) else 'INT64'
    if all(re.fullmatch(r'-?\d+(\.\d+)?([Ee][+-]?\d+)?',x) for x in values):return 'DOUBLE'
    return 'STRING'
def value(v,t):
    if not v:return None
    if t=='STRING':return v
    if t=='DATE':return dt.date.fromisoformat(v).isoformat()
    if t=='DOUBLE':
        x=float(v);assert math.isfinite(x)
        return x
    assert t in ('INT32','INT64')
    n=int(v) if re.fullmatch(r'-?\d+',v) else int(float(v))
    assert n==float(v) and abs(n)<(2**31 if t=='INT32' else 2**53),(t,v)
    return n
def make():
    old={x['name']:x for x in readjson(BASE/'reports/Schema.json')['tables']}
    oldhash={x['name']:x for x in readjson(BASE/'manifest.json')['tables']}
    cols=defaultdict(list)
    for x in read('DataDictionary',BASE/'reports'):cols[x['table']].append(x)
    owners=readjson(WORK/'owners.json')
    specs=[];dictionary=[];queue=[]
    assert len(old)==104 and set(old)<={x.stem for x in CSV.glob('*.csv')}
    previous=OUTPUT/'reports/Readback.json'
    cached={x['name']:x for x in readjson(previous)['summary']} if previous.exists() else {}
    saved=WORK/'index.json'
    known={x['name']:x for x in readjson(saved)} if saved.exists() else {}
    existing=defaultdict(list)
    if (OUTPUT/'reports/DataDictionary.csv').exists():
        for x in read('DataDictionary',OUTPUT/'reports'):existing[x['table']].append(x)
    for f in sorted(CSV.glob('*.csv')):
        name=f.stem
        if name in cached and name in known and existing[name]:
            c=cached[name]; path=OUTPUT/c['layer']/(name+'.parquet')
            if sha(f)==c['csv_sha256'] and path.exists() and sha(path)==c['sha256'] and (known[name]['version']=='1.0.0' or (WORK/(name+'.json')).exists()):
                spec={k:v for k,v in known[name].items() if k not in ('rows','full','unchanged')}
                queue.append(dict(known[name],unchanged=True));specs.append(spec)
                dictionary.extend(existing[name])
                continue
        if name in old:
            spec=old[name].copy()
            unchanged=sha(f)==oldhash[name]['csv_sha256']
        else:
            layer,keys,label=EXTRA[name]
            spec=dict(name=name,layer=layer,fields=[],description=label,primary_key=keys.split(),origin='v2')
            unchanged=False
        if name in ('PlayerSkills','GoalieSkills','PlayerStyle','PlayerPositions','PlayerPotential'):spec['layer']='derived'
        if name in ('Arenas','Roster','Coaches','Staff','CoachSkills','Clubs'):spec['layer']='game_ready_v2'
        if name=='StaffProfileEvidence':spec['primary_key']=['staff_id','metric']
        if name=='Staff':spec['primary_key']=[]
        target=OUTPUT/spec['layer']/(name+'.parquet');target.parent.mkdir(exist_ok=True,parents=True)
        if unchanged:
            source=BASE/oldhash[name]['layer']/target.name
            assert sha(source)==oldhash[name]['sha256'],name
            shutil.copyfile(source,target)
            dictionary.extend(dict(x,layer=spec['layer']) for x in cols[name])
            n=oldhash[name]['rows']
        else:
            spec['origin']='v2/'+owners.get(name,'export')
            rows=read(name)
            n=len(rows);keys=spec['primary_key']
            if keys:assert len({tuple(x[k] for k in keys)for x in rows})==n,(name,keys)
            former=dict(spec['fields']);columns=list(rows[0]);types=[];values=[]
            for col in columns:
                items=[r[col] for r in rows];actual=[x for x in items if x!='']
                dtype=detect(name,col,actual,former.get(col))
                try:line=[value(x,dtype) for x in items]
                except Exception as e:raise ValueError((name,col,dtype,actual[:3])) from e
                types.append([col,dtype]);values.append(line)
                dictionary.append(dict(layer=spec['layer'],table=name,field=col,parquet_type=dtype,key_part=yn(col in keys),rows=n,
                   present=len(actual),nulls=n-len(actual),definition=col,source=spec['origin']))
            spec['fields']=types
            (WORK/(name+'.json')).write_text(json.dumps(list(zip(*values)),ensure_ascii=False,separators=(',',':'),allow_nan=False),encoding='utf-8')
        full=n<=5000
        spec['version']='1.0.0' if unchanged else '2.0.0'
        queue.append(dict(spec,rows=n,unchanged=unchanged,full=full));specs.append(spec)
    savejson(WORK/'index.json',queue)
    savejson(OUTPUT/'reports/Schema.json',dict(version='2.0.0',tables=specs))
    write('DataDictionary',dictionary,OUTPUT/'reports')
    subprocess.run(['node',str(HERE/'parquet.mjs')],check=True,cwd=NHL)
    result=readjson(LOCAL/'v2-parquet-check.json')
    for item in result['summary']:
        f=CSV/(item['name']+'.csv')
        item.update(csv_sha256=sha(f),csv_bytes=f.stat().st_size)
    savejson(OUTPUT/'reports/Readback.json',result)
    return result
if __name__=='__main__':make()
