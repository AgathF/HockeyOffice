"""Materialize the G8.1 snapshot. Run build.py and equivalence/calibrate.py first."""
import itertools, subprocess, shutil, math
from build import *
import inputs
import additional, distribution

PKG=LOCAL/'NHL-Opening-v1'
STAGE=LOCAL/'stage'
REPORTS=PKG/'reports'
MIRROR=PKG/'exports/csv'
GAME=PKG/'exports/HockeyOffice'
SPEC=[]
DICT=[]
COUNTS={}
for path in (STAGE,REPORTS,MIRROR,GAME):path.mkdir(parents=True,exist_ok=True)
SCHEMA='1.0.0'
TITLES={
 'Players':'Биографии, ID и происхождение полей','PlayerIdentities':'Мост NHL → HockeyOffice','Roster':'Свидетельства о принадлежности и оценка группы',
 'Goalies':'Подмножество Players, ловушка','Injuries':'Открытые сообщения о травмах и восстановлении','Draft':'Выборы, без вывода о сохранении прав',
 'Prospects':'Молодые игроки последних четырёх драфтов с малым опытом НХЛ','ClubAssessment':'Расчёт по трём сезонам и подтверждённым связям',
 'SeasonStats':'Итог по всем клубам за один этап','PlayerHistory':'Выступления за отдельный клуб и этап','GoalieStats':'Итог по вратарю за этап',
 'AdvancedStats':'Расширенные метрики полевых за этап','TrackingStats':'Отдельные опубликованные показатели EDGE',
 'InternationalStats':'Выборочные международные выступления','Contracts':'Досье договора на сезон 2026/27','ContractYears':'Известные USD по сезону договора',
 'PlayerRights':'Отдельные свидетельства о статусе прав','Transactions':'Переходы по источникам договоров','PlayerPotential':'Скрытые модельные параметры',
 'PlayerSkills':'Характеристики полевых по SkillKeys31','GoalieSkills':'Характеристики вратарей по SkillKeys31','PlayerPositions':'Шесть оценок пригодности на человека',
 'PlayerStyle':'Роли, модель контекста и развития','MissingData':'Неполнота и требующие проверки поля','Portraits':'Медиа, права и ссылки',
 'Sources':'Доступ, ограничения и надёжность','InputFiles':'Версии источников, дата публикации и контрольные суммы',
 'Staff':'Назначения и вакансии','Coaches':'Главные действующие и кандидаты рынка','CoachSkills':'Оценки действующих тренеров и кандидатов', 'LegacyCoachAudit':'Сверка существующих CoachCard',
 'Clubs':'Франшизы на дату старта','Leagues':'Справочник лиг и турниров','Arenas':'География домашних арен',
}
TERMS={
 'nhl_id':'ID игрока НХЛ','person_id':'Постоянный ключ человека HockeyOffice','existing_id':'Уже известный ID игры','org_id':'Постоянный ID организации',
 'club':'Код клуба в контексте таблицы','season':'Сезон, два года YYYYyyyy','game_type':'2 регулярный сезон, 3 плей-офф',
 'gp':'Матчи','gsax':'xG против минус пропущенные шайбы','xg_against':'Ожидаемые пропущенные шайбы','ixg':'Индивидуальные xG',
 'gaa':'Пропущенные за 60 минут','toi_seconds':'Ледовое время, секунды','atoi_seconds':'Среднее время на игру, секунды',
 'save_pct':'Доля отражённых бросков [0,1]','high_danger_sv':'Доля отражённых опасных бросков [0,1]','pk_save_pct':'Доля отражённых в меньшинстве [0,1]',
 'stick_plays':'Действия вратаря клюшкой, нет подтверждённых наблюдений','rebound_attempts_per_100_sa':'Попытки после отскока на 100 бросков в створ, косвенная оценка',
 'source':'Файл либо основание','source_url':'Ссылка на источник','event_date':'Дата события или наблюдаемого состояния','as_of':'Дата среза',
 'published_at':'Дата публикации источника, если известна','retrieved_at':'Дата получения данных','confidence':'Доверие в пределах конкретной методики',
 'shoots_catches':'L или R для хвата полевого либо ловушки вратаря','height_cm':'Рост в см','weight_kg':'Вес в кг','birth_country':'Страна рождения',
 'nationality_reported':'Страна, указанная источником','citizenship':'Гражданство только при прямом подтверждении','jersey_last':'Последний известный номер до старта',
 'organization':'Установленная организация НХЛ','actual_team':'Подтверждённое размещение, когда известно','draft_club':'Выбравший клуб','rights_club':'Документированный правообладатель',
 'aav_usd':'Среднегодовая стоимость в USD','cash_usd':'Оклад и бонус за подписание по договору, USD','paid_usd':'Подтверждённая выплата, USD',
 'cap_hit_usd':'Нагрузка на потолок, USD','overall':'Номер выбора в Draft, общий рейтинг в профиле','potential':'Скрытая оценка потенциала',
 'prior_mask':'Бит i означает исходную групповую оценку для характеристики i','skill_index':'Индекс с нуля по SkillKeys31','fit':'Пригодность к позиции, -1 неизвестно, 0–3 степень пригодности','sa_balance':'Сейвы + пропущенные минус броски, контроль источника',
 'staff_id':'Ключ специалиста','auto_import':'Автозагрузка отключена','gar_proxy':'Оценка вклада сверх замены в голах','war_proxy':'Оценка вклада сверх замены в победах',
 'rebound_attempts_against':'Попытки соперника после отскока','powerPlay_sa':'Броски при численном преимуществе атакующей стороны',
 'draft_indicates_rights':'Всегда 0, драфт сам по себе прав не подтверждает','name_method':'Способ получения русского имени','hand_source':'Источник хвата или ловушки',
}
def term(key):
    if key in TERMS:return TERMS[key]
    if key.endswith('_usd'):return key[:-4].replace('_',' ')+', USD'
    if key.endswith('_60'):return key[:-3].replace('_',' ')+' за 60 минут'
    if key in ('shooting_pct','faceoff_pct'):return key+' [0,1]'
    if key in ('cf_pct','ff_pct','xgf_pct','hdcf_pct','scf_pct','offensive_start_pct'):return key+' [0,100]'
    return key.replace('_',' ')

def csvout(path,fields,rows,sep=';'):
    with open(path,'w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f,delimiter=sep,lineterminator='\r\n')
        w.writerow(fields)
        w.writerows(rows)

def stage(name,records,layer='normalized',origin='',pk=''):
    assert records and name not in COUNTS,name
    keys=list(dict.fromkeys(k for row in records for k in row))
    if pk:
        ids=[tuple(r.get(k) for k in pk.split(',')) for r in records]
        require(len(ids)==len(set(ids)) and all(None not in x and '' not in x for x in ids),(name,pk))
    fields=[]
    columns=[]
    for k in keys:
        col=[r.get(k) if r.get(k) not in ('',None) else None for r in records]
        vals=[x for x in col if x is not None]
        if (vals and all(isinstance(x,str) and re.fullmatch(r'\d{4}-\d\d-\d\d',x) for x in vals)) or (not vals and (k.endswith('_date') or k.endswith('_at'))):
            typ='DATE'
            for v in set(vals):date.fromisoformat(v)
            if k in ('event_date','last_game_date','as_of','signed_date','retention_event_date') and vals:
                require(max(vals)<=CUTOFF,(name,k,max(vals)))
        else:
            dbtype=typed(k,vals)
            typ={'INTEGER':'INT32','REAL':'DOUBLE','TEXT':'STRING'}[dbtype]
            if k=='prior_mask':typ='INT64'
            if k=='stick_plays':typ='INT32'
            if typ=='INT32' and any(abs(int(float(v)))>2147483647 for v in vals):typ='INT64'
            cast={'INT64':lambda v:int(float(v)),'INT32':lambda v:int(float(v)),'DOUBLE':float,'STRING':str}[typ]
            col=[cast(v) if v is not None else None for v in col]
        columns.append(col)
        fields.append([k,typ])
        DICT.append([layer,name,k,typ,1 if k in pk.split(',') else 0,len(col),len(vals),len(col)-len(vals),term(k),origin])
    rows=list(zip(*columns))
    csvout(MIRROR/(name+'.csv'),keys,rows)
    (STAGE/(name+'.json')).write_text(json.dumps(rows,ensure_ascii=False,allow_nan=False,separators=(',',':')),encoding='utf8')
    SPEC.append(dict(name=name,layer=layer,fields=fields,description=TITLES.get(name,name),origin=origin,primary_key=pk.split(',') if pk else []))
    COUNTS[name]=len(records)

def dbrows(con,q):
    return [dict(x) for x in con.execute(q if q.lower().startswith('select ') else 'SELECT * FROM '+ident(q))]
def main():
    inputs.check()
    con=sqlite3.connect(DB)
    con.row_factory=sqlite3.Row
    def q(query):return dbrows(con,query)
    keys='nhl_id,season,game_type'
    seen=set(x['name'] for x in q("select name from sqlite_master where type='table'"))
    players=q('players')
    ids={p['nhl_id'] for p in players}
    sources=byid(q('roster_evidence'))
    profiles=byid(q('profiles'))
    deals=byid(q('deals'))
    years=q('contracts_years')
    require(all(y['nhl_id'] in deals and y['snapshot_club']==deals[y['nhl_id']]['club'] and y['currency']=='USD' and
        deals[y['nhl_id']]['start_season']<=y['season']<=deals[y['nhl_id']]['end_season'] for y in years),'years')
    require(all(not r['organization'] or r['organization']==deals[i]['club'] for i,r in sources.items()),'contract-organization')
    require(all((y.get(k) or 0)>=0 for y in years for k in y if k.endswith('_usd')),'negative salary')
    for s in q('stats'):
        for k in ('save_pct','pk_save_pct','high_danger_sv','shooting_pct','faceoff_pct'):
            require(s[k] is None or 0<=s[k]<=1,('unit',s['nhl_id'],k))
    for p in players:
        require(p['age']>=16 and p['age']<=55 and p['position'] in ('F','C','L','R','D','G'),p['nhl_id'])
        require(1<=profiles[p['nhl_id']]['overall']<=profiles[p['nhl_id']]['potential']<=99,p['nhl_id'])
    leagues={'NHL':'National Hockey League','KHL':'Континентальная хоккейная лига','VHL':'Всероссийская хоккейная лига',
             'MHL':'Молодёжная хоккейная лига','AHL':'American Hockey League','ECHL':'ECHL','Liiga':'Liiga','SHL':'Swedish Hockey League','OG2026':'Olympic Games 2026'}
    stage('Leagues',[dict(league=k,name=v,kind='international' if k=='OG2026' else 'league',target=int(k=='NHL')) for k,v in leagues.items()],origin='scope',pk='league')
    for name,src,pk in [
        ('Clubs','clubs','org_id'),('Arenas','arenas','club'),('Affiliates','affiliations','club'),('Owners','owners','club'),
        ('ClubHistory','club_history',''),('Results','results','club,season'),('Attendance','attendance','club,season'),
        ('Players','players','nhl_id'),('PlayerIdentities','bridge','nhl_id'),('IdentityEvidence','crosswalk','nhl_id'),('Aliases','aliases','alias_id'),
        ('PlayerHistory','team_splits',keys+',club,club_entry'),('Contracts','deals','nhl_id'),('ContractYears','contracts_years','nhl_id,season'),
        ('Payments','contracts_payments',''),('PlayerRights','contracts_rights','nhl_id'),('Transactions','contracts_transfers',''),
        ('RightsTransactions','draft_prospect_trades',''),('ContractRules','contracts_rules',''),('UnmatchedContracts','contracts_unresolved',''),
        ('Draft','draft','year,overall'),('ForfeitedPicks','forfeited','year,overall'),('DraftSignings','draft_archive_signings','year,overall'),
        ('DraftSignings2026','elc_2026','nhl_id'),('Market','free_agents','nhl_id'),('Loans','loans','nhl_id'),('Injuries','availability','nhl_id'),
        ('Awards','awards',''),('AHLAwards','ahl_awards',''),('StaffHonours','staff_honours',''),
        ('Sources','sources','name'),('SkillDictionary','dictionary','skill'),('LegacyHands','legacy_hands','nhl_id'),
        ('GoalieEvidence','keeper_evidence','nhl_id'),('ReserveBios','reserve_bios','nhl_id'),('ReserveBiosAlt','reserve_bios_2','nhl_id'),
        ('DraftMeasurements','draft_measurements','nhl_id'),('LegacyMeasurements','legacy_measurements','nhl_id'),
        ('AttendanceReview','attendance_review',''),('LegacyCoachSources','staff_sources','')]:
        if src in seen:stage(name,q(src),origin=src,pk=pk)
    for name,src,layer,pk in [
        ('InputFiles','inputs','raw','file'),('Version','metadata','reports','version'),('Disagreements','discrepancies','reports',''),
        ('ModelValidation','rate_validation','reports',''),('PlayerPotential','profiles','game_ready','nhl_id'),('PlayerStyle','extended','game_ready','nhl_id'),
        ('PlayerPositions','positions','game_ready','nhl_id,position'),('LegacyCoachAudit','coach_audit','derived','staff_id'),
        ('ClubAssessment','club_assessment','derived','club'),('ClubOverview','club_book','derived','club')]:
        stage(name,q(src),layer,src,pk)
    staff=q('staff')
    known={r['staff_id'] for r in staff if r['staff_id']}
    for r in data('staff/specialists.csv'):
        if r['staff_id'] not in known and r['season']=='20262027' and r['event_kind']=='staff_confirmation':
            staff.append(dict(r,role=r['specialty'],status='reported'))
            known.add(r['staff_id'])
    assert len(known)==len(staff)-1
    stage('Staff',staff,origin='staff/staff.csv + staff/specialists.csv')
    stage('CoachSkills',data('staff/profiles.csv'),'derived','staff/coaches.py','staff_id')
    stage('Goalies',[dict(nhl_id=p['nhl_id'],person_id=p['person_id'],catches=p['shoots_catches'],source=p['hand_source']) for p in players if p['position']=='G'],origin='players',pk='nhl_id')
    for name,isg in [('PlayerSkills',False),('GoalieSkills',True)]:
        stage(name,q("select s.* from skills s join players p using(nhl_id) where p.position"+("=" if isg else "<>")+"'G'"),'game_ready','model/ratings.py','nhl_id,skill')
    stats=q('stats')
    alternate=additional.complete(stats,players)
    stage('ShotEstimates',alternate,'derived','NHL-Analytics independent family',keys)
    idcols='nhl_id season game_type league clubs gp toi_seconds source extra_sources event_period published_at retrieved_at'.split()
    goaltending='sa_balance gaa goals_against gsax high_danger_saves high_danger_shots_against rebound_attempts_against rush_attempts_against save_pct saves shots_against shutouts starts wins xg_against high_danger_sv rebound_attempts_per_100_sa stick_plays evenStrength_sa evenStrength_saves powerPlay_sa powerPlay_saves shorthanded_sa shorthanded_saves pk_save_pct'.split()
    advanced='attempts cf_pct ff_pct hdcf_pct high_danger_chances ixg ixg_60 offensive_start_pct pdo rebounds_created rush_attempts scf_pct unblocked_attempts xga60 xgf60 xgf_pct'.split()
    basic=[k for k in stats[0] if k not in idcols+goaltending+advanced]
    for name,cols,kind in [('SeasonStats',basic,None),('GoalieStats',goaltending,True),('AdvancedStats',advanced,False)]:
        stage(name,[{k:s.get(k) for k in idcols+cols+(['xg_family','xg_source'] if kind is not None else ['pp_points_source','pp_points_confidence'])} for s in stats if kind is None or kind==(profiles[s['nhl_id']]['role']=='G')],origin='stats',pk=keys)
    for name,source in [('InternationalStats','international'),('TrackingStats','tracking'),('GoalieDraft','goalie_draft'),('DistinctPersons','distinct'),('HandChecks','hands'),('Booth','booth')]:
        rows=data('facts/'+source+'.csv')
        assert all(int(x['nhl_id']) in ids for x in rows),name
        stage(name,rows,origin='facts/'+source+'.csv')
    for folder,prefix in [('equivalence','Eq'),('generations','DraftModel'),('staff','Staff')]:
        for f in sorted((ROOT/folder).glob('*.csv')):
            if f.stem in ('audit','honours','legacy_sources','reserve','staff','profiles'):continue
            stage(prefix+f.stem.title().replace('_',''),read(f),'derived' if folder!='staff' or f.stem in ('scores','skills','profile_evidence') else 'normalized',f.relative_to(ROOT).as_posix())
    stage('Coaches',q("select * from staff where role='head_coach'")+[dict(r,role='former_head_coach') for r in data('staff/market.csv')],origin='staff/staff.csv + staff/market.csv',pk='staff_id')
    photos=data('media/registry.csv')
    for r in photos:
        if r['file_path']:
            assert digest(ROOT/'media'/r['file_path'])==r['sha256']
            r['file_path']='media/'+r['file_path']
    sourcefiles={s['file']:s for s in SOURCES}
    for r in q('image_references'):
        src=sourcefiles[r['source']]
        photos.append(dict(r,asset_id='ref:nhl:'+str(r['nhl_id']),kind='player',asset_status='reference_only',retrieved_at=src['retrieved_at'],published_at=src['published_at']))
    require(all((not r.get('nhl_id') or int(r['nhl_id']) in ids) and (not r.get('staff_id') or r['staff_id'] in known) for r in photos),'media links')
    stage('Portraits',photos,origin='media/registry.csv + image_references',pk='asset_id')
    shutil.copytree(ROOT/'media/webp',PKG/'media/webp',dirs_exist_ok=True)
    shutil.copyfile(ROOT/'media/registry.csv',PKG/'media/registry.csv')
    if (ROOT/'media/README.md').exists():shutil.copyfile(ROOT/'media/README.md',PKG/'media/README.md')
    stage('RatingDistribution',distribution.summarize(con),'derived','distribution.py','league,position,age_group,metric')
    stage('RatingInputs',data('facts/rating_inputs.csv'),'raw','G31-v2 strict','file')
    cohort(con,players,profiles,deals,sources)
    game(con)
    con.close()
    csvout(REPORTS/'DataDictionary.csv','layer table field parquet_type key_part rows present nulls definition source'.split(),DICT)
    (STAGE/'index.json').write_text(json.dumps(SPEC,ensure_ascii=False,indent=2),encoding='utf8')
    (REPORTS/'Schema.json').write_text(json.dumps(dict(version=SCHEMA,tables=SPEC),indent=2,ensure_ascii=False),encoding='utf8')
    print(len(SPEC),'datasets,',sum(COUNTS.values()),'rows.')
    subprocess.run(['node',str(ROOT/'parquet.mjs')],check=True)

def cohort(con,players,profiles,deals,sources):
    q=lambda query:dbrows(con,query)
    games=byid(q("select nhl_id,gp from stats where game_type=2 and season=20252026"))
    gp=byid(q("select nhl_id,sum(gp) gp from stats where game_type=2 group by nhl_id"))
    priors=byid(q("select nhl_id,count(*) n,sum(method='stat_proxy') measured from skills group by nhl_id"))
    hand_conflicts={r['nhl_id'] for r in q("select distinct nhl_id from discrepancies where field in ('shoots_catches','hand')")}
    positions={r['nhl_id'] for r in q("select distinct nhl_id from discrepancies where field='position'")}
    docs=[]
    prospects=[]
    missing=[]
    for p in players:
        i=p['nhl_id']
        s=sources[i]
        m=profiles[i]
        d=deals.get(i,{})
        n=games.get(i,{}).get('gp')
        total=gp.get(i,{}).get('gp',0)
        threshold=20 if p['position']=='G' else 41
        prospect=p['age']<=23 and (p['draft_year'] or 0)>=2023 and total<25
        if prospect:
            prospects.append(dict(nhl_id=i,person_id=p['person_id'],age=p['age'],draft_year=p['draft_year'],draft_club=p['draft_club'],
                draft_pick=p['draft_pick'],nhl_regular_gp_observed=total,organization=s['organization'],contract_status=s['contract_status'],
                model='draft_2023_26_u24_lt25',confidence='low',as_of=CUTOFF))
        group=None
        if s['organization']:
            group='external' if s['assignment'] else 'regular' if n and n>=threshold else 'reserve'
        complete=all(p[k] for k in ('birth_date','position','height_cm','weight_kg','shoots_catches')) and bool(s['organization']) and bool(n)
        finance=complete and d.get('financial_status')=='reported' and all(d.get(k)!=None for k in ('cash_usd','cap_hit_usd','aav_usd'))
        docs.append(dict(s,nhl_gp_202526=n,estimated_group=group,group_basis='observed_gp_or_assignment' if group else None,
            estimated_prospect=int(prospect),core_complete=int(complete),core_and_finance=int(finance)))
        issues=[]
        for k in ('height_cm','weight_kg','birth_city','birth_country','nationality_reported','citizenship','jersey_last'):
            if not p.get(k):issues.append(k)
        if p['name_method']=='estimated':issues.append('name_ru_check')
        if not s['actual_team']:issues.append('actual_team')
        if not p['shoots_catches'] or i in hand_conflicts:issues.append('catches' if p['position']=='G' else 'shoots')
        if i in positions or p['position']=='F' or not p['position']:issues.append('position')
        if d.get('status')!='reported' and s['contract_status'] not in ('UFA','RFA'):issues.append('contract')
        for k in ('signed_date','expiry_date','cash_usd','cap_hit_usd','aav_usd'):
            if d and d.get(k)==None:issues.append(k)
        if not s['organization'] and not s['rights_club'] and s['contract_status']!='UFA':issues.append('rights')
        if m['method']=='prior':issues.append('no_nhl_sample')
        if priors[i]['measured']<priors[i]['n']:issues.append('unmeasured_skills')
        if not n:issues.append('no_202526_regular')
        if p['identity_status']=='review':issues.append('review_identity')
        missing.append(dict(nhl_id=i,person_id=p['person_id'],name_ru=p['name_ru'],position=p['position'],organization=s['organization'],
            hand_review=int('shoots' in issues or 'catches' in issues),position_review=int('position' in issues),contract_review=int('contract' in issues),
            measurements_missing=int(not p.get('height_cm') or not p.get('weight_kg')),skills_without_stat_proxy=priors[i]['n']-priors[i]['measured'],
            model=m['method'],issue_count=len(issues),issues='|'.join(issues),strict_complete=int(not issues)))
    stage('Roster',docs,'derived','roster_evidence + GP 2025/26','nhl_id')
    stage('Prospects',prospects,'derived','draft + GP','nhl_id')
    stage('MissingData',missing,'reports','package.py','nhl_id')
    checks=[]
    for i,role in [(8478402,'regular'),(8476453,'regular'),(8476945,'goalie'),(8486067,'draft'),(8483738,'expected_loan'),(8484410,'loan')]:
        p=next(x for x in players if x['nhl_id']==i)
        s=next(x for x in docs if x['nhl_id']==i)
        assert s['organization']=={8478402:'EDM',8476453:'TBL',8476945:'WPG',8486067:'TOR',8483738:'CBJ',8484410:'MTL'}[i]
        if i==8476945:assert p['position']=='G' and s['nhl_gp_202526']==57 and priors[i]['n']==24
        if i==8486067:assert p['draft_pick']==1 and s['estimated_prospect'] and profiles[i]['method']=='prior'
        if i==8484410:assert p['person_id']=='sim100128' and s['actual_team']
        if i==8483738:assert p['person_id']=='ivanov' and s['actual_team'] is None
        checks.append(dict(test=role,nhl_id=i,person_id=p['person_id'],name=p['name_ru'],organization=s['organization'],actual_team=s['actual_team'],gp=s['nhl_gp_202526'],slots=priors[i]['n'],result='OK'))
    stage('SampleChecks',checks,'reports','build.py + package.py','nhl_id')
    counts=dict(groups=dict(Counter(r['estimated_group'] or 'unresolved' for r in docs)),prospects=len(prospects),
        core=sum(r['core_complete'] for r in docs),core_and_finance=sum(r['core_and_finance'] for r in docs),
        complete=sum(r['strict_complete'] for r in missing),missing=dict(Counter(k for r in missing for k in r['issues'].split('|') if k)))
    (LOCAL/'coverage.json').write_text(json.dumps(counts,indent=2),encoding='utf8')
    print(counts)

def game(con):
    q=lambda query:dbrows(con,query)
    people=byid(q('players'))
    def uid(r):return people[r['nhl_id']]['person_id']
    inputs={s['file']:s['source_url'] for s in SOURCES}
    def src(r):return inputs.get(r['source'].split('|')[0],r['source'])
    def export(name,rows):
        path=ROOT.parent.parent/(name+'.csv')
        with path.open(encoding='utf-8-sig') as f:header=f.readline().strip().split(';')
        rows=list(rows)
        assert rows and all(len(r)==len(header) and all(';' not in str(v) and '\n' not in str(v) for v in r) for r in rows),name
        csvout(GAME/path.name,header,rows)
    # No numeric NHL competition is allocated yet. Keep the staging map separate.
    clubs=q('select * from clubs order by nhl_team_id')
    mapping={r['club']:n for n,r in enumerate(clubs)}
    csvout(GAME/'NHLClubIndex.csv',['club','org_id','external','name'],[(mapping[c['club']],c['org_id'],c['club'],c['name_ru']) for c in clubs])
    export('LeagueClubs',[(c['name_ru'],c['head_coach'],c['latitude'],c['longitude']) for c in q('select b.*,a.latitude,a.longitude from club_book b join arenas a using(club) join clubs c using(club) order by c.nhl_team_id')])
    export('LeaguePlayers',[(uid(r),mapping[r['organization']],r['name_ru'],{'G':'Вратарь','D':'Защитник'}.get(r['position'],'Нападающий'),people[r['nhl_id']]['jersey_last'],None)
                           for r in q('select * from player_book where organization is not null and assignment is null order by organization,nhl_id')])
    export('LeagueSkillInputs',[(uid(r),r['season']//10000,r['gp'],r['goals'],r['assists'],r['shots'],r['saves'],r['toi_seconds'],
           r['hits'],r['blocks'],r['faceoffs'],r['faceoff_wins'],r['nhl_id'],r['clubs']) for r in q('select * from stats where game_type=2')])
    export('PlayerHistory',[(uid(r),str(r['season'])[:4]+'/'+str(r['season'])[4:],r['club'],'НХЛ','РЧ' if r['game_type']==2 else 'ПО',
           r['gp'],r['goals'],r['assists'],r['pim'],r['goals_against'],src(r)) for r in q('team_splits')])
    export('PlayerMeasurements',[(uid(r),r['name_ru'],r['height_cm'],r['weight_kg'],r.get('measurement_url') or r.get('measurement_source') or r['bio_source_url'] or r['bio_source'])
          for r in people.values() if r['height_cm'] and r['weight_kg']])
    export('PlayerEvidence',[(uid(r),r['gp'],(round(100*r['save_pct'],3) if r['save_pct']!=None else None) if people[r['nhl_id']]['position']=='G' else r['goals'],
           r['gaa'] if people[r['nhl_id']]['position']=='G' else r['assists'],people[r['nhl_id']]['age'],
           {'G':'В'}.get(people[r['nhl_id']]['position'],'П'),src(r),'НХЛ 2025/26 РЧ') for r in q('select * from stats where season=20252026 and game_type=2')])
    export('Contracts41',[(uid(r),r['expiry_date'][:4],r['source_url']) for r in q("select * from deals where status='reported' and expiry_date is not null")])
    csvout(GAME/'SkillKeys31.csv','id skill value skill_index method confidence'.split(),[(uid(r),r['skill'],r['value'],r['skill_index'],r['method'],r['confidence']) for r in q('skills')])

if __name__=='__main__':main()
