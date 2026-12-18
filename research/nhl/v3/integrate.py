"""Cross-table snapshot decisions. Never promote projections to registration."""
from shared import *
from storage import ALIASES
from delivery import record_inputs

def decisions():
    roster=index('OpeningRosterAugust')
    people=index('PlayerAvailability')
    pool=index('ProjectedSeasonRoster')
    money=index('ContractObligations')
    history=index('StatisticsCoverage')
    terms=index('AugustTermReviews')
    skills=index('PlayerProfileV3')
    prev=index('ImportProfiles',folder=INPUT)
    ids=index('PlayerIdentities',folder=INPUT)
    prev_docs=index('Contracts',folder=INPUT)
    flags={x['nhl_id']:x['reason'] for x in rows('ImportBlockers',INPUT) if x['severity']=='lineup_review'}
    assert len(flags)==455 and flags.keys()<=pool.keys()
    assert roster.keys()==money.keys() and people.keys()==skills.keys()==prev.keys()==ids.keys()==history.keys()
    assert pool.keys()<=roster.keys()<=people.keys()
    weak=Counter(r['nhl_id'] for r in rows('SkillEvidence') if r['tentative']=='1')
    blockers=[]; profiles=[];lines=[];reviews=[];allteams=[]
    def issue(i,c,level,key,source):
        txt='|'.join([DAY,c,i,level,key])
        blockers.append(dict(blocker_id=hashlib.sha256(txt.encode()).hexdigest()[:20],club=c,nhl_id=i,
            person_id=people[i]['person_id'] if i else '',name_ru=people[i]['name_ru'] if i else '',
            severity=level,reason=key,source_table=source,as_of=DAY,auto_resolve=0))
    for k,a in people.items():
        club=a['club'];z=pool.get(k,{});m=money.get(k,{});d=roster.get(k,{})
        old=prev[k];sk=skills[k];ev=terms.get(k,{})
        assert sk['person_id']==a['person_id']==old['person_id']==history[k]['person_id']
        assert old['profile_ready']==str(int(bool(z)))
        selected=z.get('selected')=='1'
        why=[]
        if club:
            assert club==d['club']==m['club']==a['rights_owner']==a['contract_owner']
            assert a['free_agent_status']=='' and d['signed_date']<=DAY
            assert m['start_season']<=YEAR and (not m['end_season'] or m['end_season']>=YEAR)
            if ev and ev['usable']!='1':why.append('schedule_conflict')
            if ev.get('review_flags') and ev['usable']=='1':why.append('schedule_note')
            if m['signature_review']=='1' and 'schedule_note' not in why:why.append('signature_review')
            if not d['end_season']:why.append('term_unknown')
            elif d['term_basis']=='slide_review':why.append('slide_review')
            elif d['term_basis'] not in ('secondary_schedule','official_term','matched_reserve_term','matching_sources') and old['document_ready']!='1':
                if not prev_docs.get(k,{}).get('expiry_date'):why.append('verify_term')
            if not m['nhl_cash_usd'] or not m['aav_usd']:why.append('missing_contract_value')
            if not m['cap_hit_usd'] or m['cap_method'] in ('phr_rounded','inferred_v1'):why.append('cap_estimate')
            if m['cash_components_review']=='1':why.append('cash_components')
            if m['cap_conflict']:why.append('cap_conflict')
            if m['initial_review'] and ev.get('usable')!='1':why.append('finance_review')
            if m['salary_basis'] in ('minimum_adjustment','one_year_nhl_minimum'):why.append('cash_estimate')
            if old['measurement_ok']!='1':why.append('measurement_date')
            if why:issue(k,club,'lineup_review' if selected else 'contract_review','|'.join(why),'ContractObligations|OpeningRosterAugust|AugustTermReviews|ImportProfiles')
            if not z:issue(k,club,'hold',a['camp_status'],'PlayerAvailability')
            if m['registration_review'] or (m['duty']=='loan_scenario' and int(m['registration_usd'] or '0')>0):
                issue(k,club,'registration',m['registration_review'] or 'reserve_charge','ContractObligations')
        elif a['free_agent_status']=='RFA' or a['outside_contract']=='1':
            issue(k,a['rights_owner'],'hold','outside_contract' if a['outside_contract']=='1' else 'RFA_no_contract','AugustRights|PlayerAvailability')
        if sk['rating_confidence']=='insufficient' and selected:issue(k,club,'rating','limited_individual_sample','PlayerProfileV3')
        if a['rights_basis'] in ('nhl_group_3','spc_ended_by_july'):issue(k,club,'hold','verify_availability_before_signing','AugustRights')
        if history[k]['sa_balance_flags']!='0':issue(k,club,'statistics','goalie_shots_balance','HistoricalStatistics')
        if history[k]['other_review_rows']!='0':issue(k,club,'statistics','cross_source_values','OtherLeagueComparisons')
        if not int(history[k]['observed_rows']):issue(k,club,'statistics','no_observation','StatisticsCoverage')
        ready=int(bool(z) and not why)
        if k in flags:
            reviews.append(dict(nhl_id=k,club=club,former_reason=flags[k],current_reason='|'.join(why),
                evidence=ev.get('source_url') or m['cap_source_url'],resolved=ready,as_of=DAY))
        if z:
            assert z['club']==club and a['state']=='contract' and a['camp_status']=='projected_candidate'
            assert a['availability']=='projected_only' and not a['loan_status'] and int(sk['direct'])+int(sk['proxy'])>0
        identity=dict(nhl_id=k,person_id=a['person_id'],club=club,name_ru=a['name_ru'],position=a['position'],age=a['age'])
        common=dict(group=z.get('projected_group') or a['camp_status'],line=z.get('line',''),slot=z.get('slot',''),
            rating_confidence=sk['rating_confidence'],tentative=weak[k],
            individual_excluding_tentative=int(sk['direct'])+int(sk['proxy'])-weak[k],
            overall=sk['overall'],direct=sk['direct'],proxy=sk['proxy'],prior=sk['prior'],
            net_cap_usd=m.get('net_cap_usd',''),cap_method=m.get('cap_method',''),document_screen=ready,
            as_of=DAY,confirmed_registration=0,auto_import=0)
        if selected:lines.append(dict(**identity,**common,projection=1))
        profiles.append(dict(**identity,**common,identity_match=ids[k]['status'],existing_id=ids[k]['existing_id'],
            state=a['state'],rights_owner=a['rights_owner'],camp_status=a['camp_status'],selected=int(selected),
            stats_status=history[k]['status'],prototype_candidate=int(bool(z)),prior_document_screen=old['document_ready'],
            review='|'.join(why),host_only=1,release_clearance=0))
    summary=index('AugustClubSummary','club')
    coverage=index('SkillCoverageClub','club')
    costs=index('RegularSeasonCap','club')
    summer=index('OffseasonCap','club')
    clubs=index('OpeningClubs','club',INPUT)
    assert summary.keys()==costs.keys()==summer.keys()==clubs.keys()==coverage.keys()
    for c,team in sorted(summary.items()):
        group=[x for x in lines if x['club']==c]
        counts=Counter(x['slot'] for x in group)
        assert counts==Counter(LW=4,C=4,RW=4,LD=3,RD=3,G=2,BENCH=int(team['bench'])),(c,counts)
        assert len({(x['line'],x['slot'])for x in group})==len(group)
        main=[x for x in group if x['slot']!='BENCH']
        assert len(main)==20 and len(group)<=23
        observed=sum(int(r['direct'])+int(r['proxy']) for r in main)
        assert observed==int(coverage[c]['individual'])
        group_ready=sum(x['document_screen'] for x in group)
        documented=sum(x['document_screen'] for x in main)
        issue('',c,'club','registry_and_waiver_clearance_pending','RegularSeasonCap|AugustClubSummary')
        cautious=sum(r['individual_excluding_tentative'] for r in main)
        if int(costs[c]['projected_space_usd'])<0:issue('',c,'club','over_without_exception','RegularSeasonCap')
        if summer[c]['cap_status']!='listed_within':issue('',c,'club',summer[c]['cap_status'],'OffseasonCap')
        allteams.append(dict(club=c,name_ru=clubs[c]['name_ru'],organization=team['spcs'],camp_candidates=team['camp_candidates'],
            core=len(main),bench=team['bench'],other_candidates=team['additional'],selected=len(group),
            core_documented=documented,selected_documented=group_ready,lineup_review=len(group)-group_ready,
            individual=observed,ratings=coverage[c]['total'],individual_pct=coverage[c]['individual_pct'],
            individual_excluding_tentative=cautious,excluding_tentative_pct=round(100*cautious/int(coverage[c]['total']),3),
            insufficient_core=sum(r['rating_confidence']=='insufficient' for r in main),
            summer_status=summer[c]['cap_status'],registration_status=costs[c]['cap_status'],
            mean_ovr=round(sum(int(r['overall']) for r in main)/20,2),prototype_lineup=1,official_registration=0,
            ready_for_career=0,auto_import=0,blocker='insufficient_registry_data',as_of=DAY))
    assert len(reviews)==455
    write('CareerReadiness',allteams);write('ProjectedLinesV3',sorted(lines,key=lambda x:(x['club'],x['slot']=='BENCH',x['line'],x['slot'])))
    write('ImportProfilesV3',profiles);write('LineupReviewV3',reviews)
    write('ImportBlockers',sorted(blockers,key=lambda r:(r['club'],r['severity'],r['nhl_id'],r['reason'])))
    write('Version',[dict(version='G8.1.3',name=NAME,schema='3.0.0',as_of=DAY,base_sha=PIN,season=YEAR,
        automatic_import=0,game_connected=0,scope='research',branch=BRANCH)])
    record_inputs()

def metrics():
    clubs=read('CareerReadiness')
    prev=index('CoverageChange','metric',INPUT)
    stats=read('StatisticsCoverage')
    skills=read('SkillAudit')
    teams=read('SkillCoverageClub')
    pro=read('ImportProfilesV3')
    cash=read('ContractObligations')
    num=lambda tab,field:sum(int(r[field]) for r in tab)
    output=[]
    def row(key,label,value,note,v1=None,v2=None):
        if key in prev:v1=prev[key]['v1'];v2=prev[key]['v2']
        output.append(dict(metric=key,label=label,v1=v1,v2=v2,v3=value,note=note))
    row('people','Хоккеисты',len(pro),'Уникальные пары NHL ID и person_id',2328,2328)
    row('org','В организациях НХЛ',len(cash),'Действующие связи без подтверждения заявки')
    row('profiles','Кандидаты для расстановки',num(pro,'prototype_candidate'),'Отобраны по сопоставимому фильтру')
    row('usable_twenty','Клубы с основой',num(clubs,'prototype_lineup'),'12 нападающих, 6 защитников, 2 вратаря')
    row('core_players','Места в основе',num(clubs,'core'),'Скамейка учитывается отдельно',None,640)
    row('bench','Места на скамейке',num(clubs,'bench'),'До трёх запасных на клуб',None,87)
    row('document_screen','Дополнительная сверка',num(pro,'document_screen'),'Срок, суммы, габариты, проверка конфликтов',None,295)
    row('review','Замечания по заявке',num(clubs,'lineup_review'),'Игроки с вопросами по документам',None,455)
    row('proxy','AAV вместо cap hit',sum(x['cap_method']=='aav_proxy' for x in cash),'Число приближений в августовских договорах',None,755)
    row('individual','Оценки на личных данных',num(skills,'individual'),'Прямые и косвенные показатели')
    row('direct','Прямые оценки',num(skills,'direct'),'Наблюдаемый показатель или исход',None,5723)
    row('indirect','Косвенные личные оценки',num(skills,'proxy'),'Модель по данным конкретного игрока',None,18977)
    row('types','Навыки с личным сигналом',sum(int(r['individual'])>0 for r in skills),'Хотя бы один игрок из 2 328',None,33)
    row('players_with_signal','С индивидуальной оценкой',sum(int(x['direct'])+int(x['proxy'])>0 for x in pro),'Есть хотя бы один личный индикатор',None,sum(int(x['direct'])+int(x['proxy'])>0 for x in rows('ImportProfiles',INPUT)))
    row('lineup_individual','Личные оценки в основе',num(teams,'individual'),'Из 21 120 оценок основы 32 клубов',None,num(teams,'v2_individual'))
    row('strict_individual','Без слабых новых признаков',num(pro,'individual_excluding_tentative'),'Отброшены только новые признаки с tentative = 1',None,24700)
    row('core_strict','В основе без слабых признаков',num(clubs,'individual_excluding_tentative'),'Тот же фильтр для прогнозных двадцаток',None,num(teams,'v2_individual'))
    row('observed','Со статистикой',sum(int(x['observed_rows'])>0 for x in stats),'За пять сезонов, учитываются другие лиги')
    row('nhl5','База НХЛ за пять сезонов',num(stats,'nhl_core_five_clean'),'Без расхождения баланса вратарских бросков')
    row('rich','Расширенные данные 2025/26',num(stats,'rich_last'),'Фильтр StatisticsCoverage по амплуа')
    row('max5','Полный набор за пять лет',num(stats,'all_requested_five'),'Включая трекинг и специальные метрики')
    row('coach_inputs','Параметры тренеров с данными',sum(int(x['evidence_keys']) for x in rows('CoachSkillsV3')),'Всего 390 оценок в v3')
    row('photos','Файлы портретов',len(read('PortraitsV3')),'Лицензии и контрольные суммы проверены')
    row('RFA','Ограниченно свободные',sum(x['free_agent_status']=='RFA' for x in rows('PlayerAvailability')),'Права в НХЛ, в том числе при внешнем договоре')
    row('UFA','Неограниченно свободные',sum(x['free_agent_status']=='UFA' for x in rows('PlayerAvailability')),'Статус НХЛ сам по себе не доказывает доступность')
    row('transitions','Смены ведущей лиги',len(read('ScalePanelV3')),'Включая переходы через промежуточную лигу',None,611)
    row('registration','Автоматический импорт',num(pro,'auto_import'),'Только исследовательское использование',0,0)
    names={ALIASES.get(t['name'],t['name']) for t in previous()}|{p.stem for p in CSV.glob('*.csv')}|{'DataQuality'}
    row('tables','Таблицы Parquet',len(names),'Сохранены все 130 таблиц v2')
    write('DataQuality',output)
    return {r['metric']:r['v3'] for r in output}
if __name__=='__main__':decisions();print(metrics())
