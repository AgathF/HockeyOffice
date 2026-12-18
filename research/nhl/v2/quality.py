"""Comparable snapshot counts plus reproducibility of the incremental sources."""
from common import *

def inputs():
    rows=[]
    def record(path,tag,ref,copy=True):
        f=LOCAL/path
        if copy:
            dest=OUTPUT/'raw'/path;dest.parent.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(f,dest)
        rows.append(dict(file=path,section=tag,sha256=sha(f),bytes=f.stat().st_size,in_local_package=int(copy),
                         source=ref,retrieved_at='2026-12-18',as_of=DAY))
    record('bios/evidence.csv','bios','BioEvidence / source_url')
    record('staff/history.csv','staff','StaffTeamContext / v2/staff/README.md')
    record('roster/aug.json','roster','https://github.com/Meta-CTO/ducks-offseason-tracker/tree/673c86dcee8e471b042e47636055de2540c6b522/src/data/league')
    record('roster/rights.json','roster','JulyMarket / source_url + qo_url')
    for f in ('manifest.json','commons.json'):record('pictures/'+f,'media','Portraits / source_url + mirror_url')
    for f in ('all_cap_penalties','all_contracts','historical_player_seasons_2010_2027','observed','previous','trade_assets_2015_2027'):
        record('contracts/'+f+'.csv','contracts','https://github.com/HockeySkytte/nhl_contracts/tree/fb795a5ec66def0b7703cfcaabd27f884bcdc48d/data')
    for f in ('context','deployment','K25','scoring','telemetry'):record('scale/input/'+f+'.csv','scale','v2/scale/README.md')
    for file in ('ReserveFixes','ReserveYears'):
        record('contracts/'+file+'.csv','reserves','v2/delivery/ReserveReview.csv and season-specific sources')
    for spec in readjson(HERE/'skills/sources.json'):
        record('skills/'+spec['file'],'skills',spec['source_url'],False)
        assert spec['sha256']==rows[-1]['sha256']
    rows.append(dict(file='NHL-Opening-v1/manifest.json',section='v1',sha256=sha(BASE/'manifest.json'),
        bytes=(BASE/'manifest.json').stat().st_size,in_local_package=0,source=PIN,retrieved_at='2026-12-18',as_of=DAY))
    write('V2Inputs',rows)

def metrics():
    v1=BASE/'exports/csv'
    records=[]
    def both(key,label,values,scope):
        a,b=values
        records.append(dict(metric=key,label=label,v1=a,v2=b,change=b-a,note=scope))
    def take(name,fn):return [sum(fn(x) for x in read(name,src)) for src in (v1,CSV)]
    def count(name,key):return take(name,lambda x:bool(x[key]))
    both('org','Принадлежность к клубу',count('Roster','organization'),'Отчётная связь с организацией, без регистрации')
    # A v1 upper bound under the same sport/finance screening, before rights approval.
    team_counts=[];pools=[];twenties=[]
    for src in (v1,CSV):
        p=index('Players',src=src);r=index('Roster',src=src);d=index('Contracts',src=src);inj=index('Injuries',src=src)
        active=[i for i,x in r.items() if x['organization'] and not x['assignment'] and not x.get('inactive_flag') and i not in inj]
        skill_ids={x['nhl_id'] for name in ('PlayerSkills','GoalieSkills') for x in read(name,src)
                  if x['method']=='stat_proxy' or x.get('evidence') in ('direct','proxy')}
        def teams(ids):
            t=defaultdict(Counter)
            for i in ids:t[r[i]['organization']][p[i]['position']]+=1
            return sum(c['G']>=2 and c['D']>=6 and c['C']>=4 and c.total()-c['G']-c['D']>=12 for c in t.values())
        team_counts.append(teams(active))
        candidates=[i for i in active if all(p[i][k]for k in ('height_cm','weight_kg','position','shoots_catches','birth_date')) and
                    p[i]['position']!='F' and i in skill_ids and any(d[i][k]for k in ('cash_usd','cap_hit_usd','aav_usd'))]
        pools.append(len(candidates));twenties.append(teams(candidates))
        if src==CSV:assert set(candidates)==set(index('OpeningPlayers'))
    both('profiles','Пригодны для подбора',pools,'Единый фильтр задним числом. Хотя бы один денежный ориентир')
    both('roster_depth','Клубы с нужными позициями',team_counts,'12 нападающих, включая 4 центра, 6 защитников, 2 вратаря')
    both('usable_twenty','Клубы по фильтру подбора',twenties,'Тот же минимум только среди пригодных профилей')
    both('contracts','Досье контрактов',count('Contracts','nhl_id'),'Включая спорные и неподтверждённые записи')
    for field,label,definition in [
        ('cash_usd','Сезонная сумма cash','Договорная сумма в USD либо восстановленный минимум'),
        ('aav_usd','Среднегодовая стоимость','AAV по всем досье, включая спорные'),
        ('cap_hit_usd','Нагрузка на потолок','Непустое поле cap hit. Включает округления и оговорки'),
        ('end_season','Последний сезон','Сезон и точная дата различаются'),
        ('expiry_date','Дата окончания','В том числе 30 июня по сезону окончания договора'),
        ('signed_date','Дата подписания','Дата публикации не подставляется')]:
        both(field,label,count('Contracts',field),definition)
    both('reported_cash','Сумма при известном клубе',take('Contracts',lambda x:x['organization_status']=='reported' and bool(x['cash_usd'])),'Среди принятых организаций. В v2 есть 6 расчётных минимумов')
    both('core','Базовые профили',take('Roster',lambda x:x['core_complete']=='1'),'Организация, антропометрия, дата рождения, позиция, хват и матчи')
    both('height_weight','Рост и масса',take('Players',lambda x:bool(x['height_cm'] and x['weight_kg'])),'У 83 добавленных пар требуется уточнить дату')
    for field,label in [('birth_city','Город рождения'),('birth_country','Страна рождения'),('citizenship','Гражданство'),('jersey_last','Игровой номер'),('draft_year','Год драфта')]:
        both(field,label,count('Players',field),'Заполненное поле. Гражданство учитывается отдельно от сборной')
    both('ru','Имена со сверкой',take('Players',lambda x:x['name_method']!='estimated'),'Включая внутренние профили и русскоязычные списки драфта')
    both('individual','Навыки с личным сигналом',[sum(int(x[k]) for x in read('SkillCoverage'))for k in ('v1_individual','v2_individual')],'Прямые и косвенные показатели из 76 392 оценок')
    both('tracking','Наблюдения трекинга',count('TrackingStats','nhl_id'),'Счёт наблюдений, у игрока несколько значений')
    both('coach','Параметры тренеров',[187,sum(int(x['estimated_keys']) for x in read('CoachSkills'))],'Включая 57 нейтральных значений в v2')
    both('coach_inputs','С данными о тренере',[187,sum(int(x['evidence_keys']) for x in read('CoachSkills'))],'Параметры с опорой на наблюдение или статистику')
    both('photos','Файлы WebP',count('Portraits','file_path'),'Только сохранённые фотографии. Несколько фото у одного человека')
    for role,label in [('RFA','Ограниченно свободные'),('UFA','Неограниченно свободные')]:
        both(role,label,take('Roster',lambda x:x['contract_status']==role),'Статус в НХЛ, зарубежные контракты отдельно')
    both('complete','Строго полные профили',take('MissingData',lambda x:x['strict_complete']=='1'),'Все сведения и индивидуальные показатели одновременно')
    both('tables','Таблицы Parquet',[104,104+len(__import__('tables').EXTRA)],'ZSTD, включая отчёты и исходные реестры')
    write('CoverageChange',records)
    return records
if __name__=='__main__':
    inputs()
    for x in metrics():print(x['metric'],x['v1'],x['v2'])
