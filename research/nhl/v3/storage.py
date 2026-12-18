"""Preserve original Parquet bytes. Type, compress and read back v3 tables."""
from shared import *
sys.path.insert(0,str(NHL/'v2'))
from tables import detect,value
sys.path.pop(0)

# Logical aliases keep the two superseded tables available with no byte changes.
ALIASES={'ImportBlockers':'ImportBlockersV2','Version':'VersionV2'}
GAME=set("""OpeningRosterAugust ProjectedSeasonRoster PlayerAvailability OffseasonCap RegularSeasonCap
ContractObligations ImportProfilesV3 PlayerProfileV3 SkillEvidence CoachSkillsV3 CareerReadiness
ProjectedLinesV3 AugustTermReviews""".split())
KEYS={
    **dict.fromkeys('OpeningRosterAugust ProjectedSeasonRoster PlayerAvailability PlayerProfileV3 ImportProfilesV3 ProjectedLinesV3'.split(),'nhl_id'),
    **dict.fromkeys('OffseasonCap RegularSeasonCap CareerReadiness SkillCoverageClub MediaCoverageV3'.split(),'club'),
    'SkillEvidence':'nhl_id skill','SkillAudit':'skill','Version':'version','CoachSkillsV3':'staff_id',
    'StaffProfileEvidenceV3':'staff_id metric','PortraitsV3':'asset_id','DataQuality':'metric',
    'ImportBlockers':'blocker_id','InputManifestV3':'file','OtherLeagueStats':'stat_id',
    'EffectiveCapAdjustments':'adjustment_id','OtherLeagueComparisons':'nhl_id season game_type league source',
    'SkaterFiveOnFive':'nhl_id season game_type','HistoricalStatistics':'stat_id'
}
DESCRIPTIONS={
 'OpeningRosterAugust':'Связи с организациями на дату среза, независимо от возможности сыграть',
 'ProjectedSeasonRoster':'Прогноз звеньев, скамейки и дополнительного резерва',
 'PlayerAvailability':'Правообладатель, размещение, доступность и ограничения каждого профиля',
 'OffseasonCap':'Оценка летней нагрузки и границ неопределённости без регистрации заявки',
 'RegularSeasonCap':'Прогноз регистрации, суммы в USD, разрешение на LTIR не предполагается',
 'ContractObligations':'Разложение обязательств по игроку и сезону, денежные величины в USD',
 'SkillEvidence':'Индивидуальные измерения, косвенные показатели и исходные групповые оценки',
 'HistoricalStatistics':'История по лигам и стадиям. Итоги и отдельные отрезки не складывать',
 'PlayerProfileV3':'Расчётный рейтинг, стиль и развитие. Скрытые параметры только для хоста',
 'SkillAudit':'Основания и ограничения по каждому из 58 навыков',
 'ImportProfilesV3':'Допуск к просмотру и основания запрета автоматического импорта',
 'ImportBlockers':'Текущая очередь проверок без отработанных замечаний v2',
 'CareerReadiness':'Готовность клубов для прототипа и ограничения финального запуска',
 'DataQuality':'Сравнение одинаково определённых показателей v1, итоговой v2 и v3',
 'InputManifestV3':'Контрольные суммы локальных дополнительных входов и зависимостей',
 'ProjectedLinesV3':'Прогнозные слоты с обновлёнными оценками при сохранении выбора v2',
 'Version':'Дата, схема, предшествующий коммит и запрет автоматического импорта'
}
LABELS={'nhl_id':'Идентификатор игрока НХЛ','person_id':'Устойчивый ключ человека в HockeyOffice',
 'club':'Код клуба НХЛ','season':'Сезон, годы начала и окончания YYYYZZZZ','game_type':'Стадия соревнований, НХЛ 2 регулярка, 3 плей-офф',
 'as_of':'Дата среза','published_at':'Дата публикации источника','retrieved_at':'Дата получения данных','event_date':'Дата события',
 'signed_date':'Дата подписания договора','effective_date':'Дата вступления условия в силу','evidence':'Класс основания оценки',
 'overall':'Модельный общий рейтинг','potential':'Скрытый модельный потенциал','source_url':'Ссылка на основание',
 'confidence':'Уверенность в источнике или оценке','auto_import':'Разрешение автоматического импорта, 1 означает да',
 'projected_group':'Категория в прогнозе, без фактической регистрации','skill':'Код характеристики G3.1',
 'position':'Амплуа','role':'Роль или группа амплуа','name_ru':'Русское имя или название',
 'cap_hit_usd':'Зачёт договора под потолком, USD','aav_usd':'Годовая средняя стоимость, USD',
 'cash_usd':'Ставка сезона на уровне НХЛ, USD','rights_owner':'Владелец прав на дату среза',
 'sample':'Число наблюдений в указанной единице','stat_id':'Устойчивый ключ статистического наблюдения'}
LABELS.update({
    'signed_date':'Предпочтённая дата подписания, пусто при отсутствии наблюдения',
    'alternate_signed_date':'Несовпадающая дата из дополнительного графика',
    'signature_review':'1 при расхождении дат между источниками',
    'effective_from':'Начало применимости. В ContractObligations нижняя граница по сезону и дате подписания',
    'accounting_from':'Ранняя граница расчёта в финансовом году, без подтверждения даты регистрации',
    'scenario_min_usd':'Нижняя оценка учтённых летних статей до исключений, USD',
    'scenario_max_usd':'Верхняя оценка учтённых летних статей до исключений, USD',
    'projected_space_usd':'Остаток до потолка в прогнозе, отрицательное значение означает превышение, USD',
    'planned_cap_usd':'Сценарная оценка для планирования, USD',
    'planning_cap_usd':'Полная нагрузка до зачёта удержания, включая подстановки AAV, USD',
    'net_cap_usd':'Нагрузка за вычетом доли предыдущего клуба, USD',
    'nhl_cash_usd':'Ставка сезона на уровне НХЛ, без допущения полной выплаты игроку, USD',
    'prior_days':'Дни в составе за предыдущую регулярку. Для одностороннего договора расчётная полная длительность',
    'prior_roster_days_required':'Двусторонние договоры с неизвестными днями нахождения в заявке',
    'document_screen':'1 при прохождении дополнительного фильтра документов. Допуск в игру проверяется отдельно',
    'prototype_candidate':'1 для кандидатов в исследовательский состав',
    'selected':'1 для прогнозной основы и скамейки',
    'confirmed_registration':'Подтверждена ли регистрация, 0 при отсутствии подтверждения',
    'host_only':'Скрытые данные, не передавать публичному клиенту',
    'tentative':'В SkillEvidence единица отмечает слабый индикатор, в профиле указано их количество',
    'individual_pct':'Доля личных индикаторов, проценты от 0 до 100',
    'excluding_tentative_pct':'Доля личных индикаторов без новых слабых признаков, проценты от 0 до 100',
    'rating_confidence':'Уверенность рейтинга по ролевым весам и объёму практики',
    'nhl_core_five_clean':'Пять базовых сезонов НХЛ и отсутствие замечаний к вратарскому балансу',
    'rich_last':'Покрытие расширенного минимума за 2025/26 по амплуа',
    'all_requested_five':'Полный набор требуемых полей за пять сезонов',
    'sample_n':'Объём наблюдений в единице sample_unit',
    'xg_family':'Семейство модели ожидаемых голов, не смешивать при агрегации',
    'attribution':'Подпись с авторством и условиями использования изображения'
})
def describe(c):
    if c in LABELS:return LABELS[c]
    for suffix,u in (('_usd','USD'),('_pct','доля по шкале источника'),('_per60','за 60 минут'),('_seconds','секунды'),('_minutes','минуты'),('_url','URL'),('_id','идентификатор'),('_date','дата'),('_at','дата')):
        if c.endswith(suffix):return c[:-len(suffix)].replace('_',' ')+' ('+u+')'
    return c.replace('_',' ')
def build():
    old={x['name']:x for x in data(BASE/'reports/Schema.json')['tables']}
    dictionary=[];queue=[];base=set()
    for x in rows('DataDictionary',BASE/'reports'):
        x['table']=ALIASES.get(x['table'],x['table'])
        dictionary.append(x)
    for t in previous():
        src=t['name'];n=ALIASES.get(src,src);base.add(n)
        spec=dict(old[src],name=n,physical_table=src,source_version='v2',rows=t['rows'],unchanged=True,full=False)
        copy(INPUT/(src+'.csv'),CSV/(n+'.csv'),t['csv_sha256'])
        copy(BASE/t['layer']/(src+'.parquet'),OUT/t['layer']/(n+'.parquet'),t['sha256'])
        queue.append(spec)
    seeds=data(HERE/'catalog.json') if (HERE/'catalog.json').exists() else {}
    cached={};types={};details=defaultdict(list)
    if (REPORT/'Readback.json').exists() and (WORK/'index.json').exists():
        cached={x['name']:x for x in data(REPORT/'Readback.json')['summary']}
        types={x['name']:x for x in data(REPORT/'Schema.json')['tables']}
        for x in rows('DataDictionary',REPORT):details[x['table']].append(x)
    for f in sorted(CSV.glob('*.csv')):
        n=f.stem
        if n in base:continue
        assert n.isidentifier()
        if (n in cached and n in types and details[n] and (WORK/(n+'.json')).exists()
            and types[n]['primary_key']==KEYS.get(n,seeds.get(n,{}).get('key','')).split()):
            f0=OUT/cached[n]['layer']/(n+'.parquet')
            if cached[n]['csv_sha256']==sha(f) and f0.exists() and sha(f0)==cached[n]['sha256']:
                signature=hashlib.sha256((WORK/(n+'.json')).read_bytes()+json.dumps(types[n]['fields'],separators=(',',':'),ensure_ascii=False).encode()).hexdigest()
                if signature.encode() in f0.read_bytes():
                    queue.append(dict(types[n],unchanged=True,full=True))
                    dictionary.extend(dict(row,definition=describe(row['field'])) for row in details[n])
                    continue
        tab=read(n)
        assert tab and None not in tab[0],n
        origin=seeds.get(n,{}).get('origin','integration')
        layer='game_ready_v3' if n in GAME else seeds.get(n,{}).get('layer','reports')
        keys=KEYS.get(n,seeds.get(n,{}).get('key','')).split()
        if keys:
            ids=[tuple(r[k] for k in keys) for r in tab]
            assert len(ids)==len(set(ids)) and all(all(x) for x in ids),(n,keys,Counter(ids).most_common(1))
        fields=[];cols=[]
        for c in tab[0]:
            vs=[r[c] for r in tab]
            assert None not in vs,(n,c)
            nz=[v for v in vs if v!='']
            kind=detect(n,c,nz,None)
            if c in ('nhl_id','season','game_type') and all(re.fullmatch(r'\d{1,9}',v) for v in nz):kind='INT32'
            if c in ('date','cutoff','effective_from','effective_to','valid_from','valid_through','valid_to','as_of','regular_from','regular_through','roster_deadline','accounting_from','default_expiry','effective_season_from','known_by','last_game','first_game') and all(re.fullmatch(r'\d{4}-\d\d-\d\d',v) for v in nz):kind='DATE'
            if c in ('jersey','staff_id','person_id','stat_id','asset_id','row_id','key','sha256','id','player_key','reason','version','position_map','prior_mask','selected_value','prior_value'):kind='STRING'
            fields.append([c,kind]);cols.append([value(v,kind) for v in vs])
            dictionary.append(dict(layer=layer,table=n,field=c,parquet_type=kind,key_part=int(c in keys),
                rows=len(vs),present=len(nz),nulls=len(vs)-len(nz),definition=describe(c),source='v3/'+origin))
        queue.append(dict(name=n,layer=layer,primary_key=keys,origin='v3/'+origin,description=DESCRIPTIONS.get(n,seeds.get(n,{}).get('description',n)),
                          fields=fields,version='3.0.0',rows=len(tab),unchanged=False,full=True))
        (WORK/(n+'.json')).write_text(json.dumps(list(zip(*cols)),ensure_ascii=False,separators=(',',':'),allow_nan=False),encoding='utf-8')
    assert set(DESCRIPTIONS)<={t['name'] for t in queue}
    save(WORK/'index.json',queue)
    save(REPORT/'Schema.json',dict(version='3.0.0',as_of=DAY,tables=queue,base_aliases=ALIASES))
    write('DataDictionary',dictionary,REPORT)
    subprocess.run(['node','--max-old-space-size=6144',str(HERE/'parquet.mjs')],cwd=NHL,check=True)
    results=data(LOCAL/'v3-parquet-check.json')
    assert len(queue)==len(results['summary'])
    for item in results['summary']:
        f=CSV/(item['name']+'.csv')
        item.update(csv_sha256=sha(f),csv_bytes=f.stat().st_size)
        if item['name'] not in base:
            if item['mode']=='inherited_hash_and_sample':
                prior=cached[item['name']]
                assert prior['mode']=='full_changed' or prior.get('previously_compared_all') is True
                item['previously_compared_all']=True
    results['total_validated_v3_cells']=sum(r['rows']*r['columns'] for r in results['summary'] if r['name'] not in base)
    save(REPORT/'Readback.json',results)
    return results
if __name__=='__main__':build()
