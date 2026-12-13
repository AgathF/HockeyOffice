"""Офлайн-сборка дополнения из проверенных наблюдений. Базовые данные только читаются."""
from pathlib import Path
from datetime import date
from collections import Counter
import csv, json, hashlib, re
from urllib.parse import urlparse
from capture import D, R, table, rub

def emit(name,rows):
    assert rows,name
    with (D/name).open('w',encoding='utf-8-sig',newline='') as h:
        w=csv.DictWriter(h,fieldnames=rows[0])
        w.writeheader()
        w.writerows(rows)

def index(rows,key='player_id'):
    answer={row[key]:row for row in rows}
    assert len(rows)==len(answer),key
    return answer

def yn(v):return 'yes' if v else 'no'
def val(x):return int(x) if x!='' else ''
def timing(dt):
    if not dt:return 'undated'
    assert date.fromisoformat(dt)<=date.fromisoformat(checked),dt
    return 'before_cutoff' if dt<start else 'after_cutoff'

def host(link):return (urlparse(link).hostname or '').removeprefix('www.')
def contract_source(c):
    if not c.get('url'):return ''
    name=host(c['url'])
    if name=='khl.ru':return 'league'
    if name in {'hc-dragons.com','spartak.ru','hctorpedo.ru','hcnh.ru','dynamo.ru','hcadmiral.pro','hctraktor.org','hclada.ru'}:return 'club'
    return 'media'

facts=json.loads((D/'evidence.json').read_text(encoding='utf-8-sig'))
start,season,checked,U=facts['snapshot'],facts['season'],facts['checked'],facts['urls']
assert (start,season,checked)==('2026-08-01','2026/27','2026-12-13')
rows=facts['rows']
audits=[]
def check(what,result,expected):
    ok=result==expected
    audits.append(dict(check=what,actual=result,expected=expected,result='pass' if ok else 'FAIL'))
    if not ok:raise AssertionError((what,result,expected))

old=index(table(R/'salaries.csv'))
scope={i:v for i,v in old.items() if v['origin']=='SE_via_LeaguePay' and v['confidence']=='low'}
ids=set(scope)
local=index(table(D/'inputs-142.csv'))
day=index([r for r in table(R/'inputs/day0.tsv','\t') if r['id'] in ids],'id')
prior=index(table(R/'dated-candidates.csv'))
divergences=index([r for r in table(R/'base-conflicts.csv') if r['player_id'] in ids])
check('salaries_unique',len(old),2504)
check('scope_unique',len(ids),142)
check('same_ids',set(index(rows))==ids==set(local)==set(day),True)
check('old_candidates',len(prior),13)
check('old_candidates_no_overlap',len(set(prior)&ids),0)
check('all_at_cutoff',all((a['season'],a['as_of'],a['league'],a['status'],a['confidence'],a['currency'])==(season,start,'KHL','published','low','RUB') for a in scope.values()),True)
check('no_old_strict_amounts',sum(bool(a['pre_start_candidate_rub']) for a in scope.values()),0)
check('13_local_rate_conflicts',len(divergences),13)
check('dep_league_clubs_is_listed',sum(q['path'].replace('\\','/').endswith('HockeyOffice-Rolling/LeagueClubs.csv') and q['sha256']=='048f4ed9730d316532a5c7d80711a109c43c01e3a26f0fe5eecfd358c0a10fa0' for q in table(R/'input-hashes.csv')),1)
checks=table(D/'replay-checks.csv')
tests=table(R/'tests.csv')
check('replay',sum(r['ok']=='True' for r in checks),173)
check('G4_checks',sum(r['result']=='pass' for r in tests),66)
check('G4_checks_failed',sum(r['result']!='pass' for r in tests),0)
check('baseline_comparison_failed',sum(r['ok']!='True' for r in checks),0)
for label,n in [('before',45),('after',45),('preserved_except_dependency',48),('recalculated',35)]:
    check('replay_'+label,sum(r['test']==label for r in checks),n)

# Суммы в этой таблице никогда не суммируются построчно. Одна цифра может фигурировать в нескольких источниках.
money_types={'base':'season_rate','archive':'archived_season_rate','total':'season_total_unsplit',
             'partial':'partial_rate','previous':'previous_season','previous_club':'former_club',
             'multi':'multiyear_total','average':'average_season','rights':'transfer_fee',
             'late':'later_salary','weak':'unconfirmed_rate','replaced':'superseded_rate',
             'conflict':'disputed_rate','approx':'approximate_rate'}
decision_ru={'start':'Доступно для старта','review_event':'Проверить договор по первоисточнику',
             'review_archive':'Проверить архивное сообщение','component_only':'Только отдельная ставка',
             'hold':'Оставить пустым'}
unresolved={'no_rate':'Нет суммы за сезон','share':'Год или доля клуба','conflict':'Расхождение суммы',
            'replaced':'Изменился договор','previous':'Другой сезон','multi':'Сумма за несколько лет',
            'average':'Среднее за несколько лет','rights':'Компенсация между клубами',
            'approx':'Приблизительная оценка','weak':'Недостаточно данных','late':'Позднее оформление',
            'previous_club':'Условия прежнего клуба'}
out=[]; ev=[]; searches=[]; roster=[]; end_diffs=[]; type_diffs=[]; ads=[]; bonuses=[]; bridges=[]
for rank,p in enumerate(rows,1):
    i=p['player_id']; a=scope[i]; game=local[i]; snap=day[i]; case=p['status']; original=val(a['known_package_rub'])
    key={x:a[x] for x in ('player_id','season','as_of','name','league','club_id','club')}
    c=p.get('contract',{}); ref=p['money']; b=p.get('bonus',{}); typ=contract_source(c)
    old_base,old_ad=val(a['base_rub']),val(a['ad_rub'])
    assert (old_base,old_ad)==(p['old_base'],p['old_ad'])==(val(game['leaguepay_rub']),val(game['leaguepay_ad_rub'])),i
    assert a['base_source']==game['leaguepay_source'] and original==old_base+(old_ad or 0)
    assert game['years_through']=='2027' and game['years_ad_rub']==game['leaguepay_ad_rub']
    assert p['name']==game['name']==a['name']==snap['name'] and a['club']==p['club']==game['club']
    assert game['club_id']==a['club_id']==snap['team'] and snap['pool']=='Players'
    assert p['birth']==snap['birth']==a['birth_year'] and p['position']==snap['pos']==game['position']==a['position']
    assert rub(snap['wage'])==original and rub(snap['ad'])==(old_ad or 0)
    assert (snap['exempt']=='True')==(game['game_exempt_flag']=='1')
    assert all(not d or (d['team']==p['club'] and d['role']==p['position'][0].lower()) for d in (p['roster'],p['roster_july']))
    if c: assert timing(c['date'])=='before_cutoff' and c['kind'] in {'contract','trade','one_way','two_way','tryout'}
    if c.get('end'):assert int(c['end'])>=2027
    changed_end=bool(c.get('end') and c['end']!=game['contracts41_end'])
    reported=p.get('reported_payer',{})
    if reported:
        assert reported['label']==p['club'] and timing(reported['date'])=='before_cutoff'
        assert (reported['url'],reported['date']) in [(v['url'],v['date']) for v in [ref]+p['other']]
    explicit_type=c.get('kind') in ('one_way','two_way')
    type_diff=explicit_type and ((c['kind']=='two_way')!=(snap['twoWay']=='True'))
    changed_rate=(old_base!=val(game['years_rub']))
    assert changed_rate==(i in divergences)
    if changed_rate:
        e=divergences[i]
        assert [e[v] for v in ['league_pay_rub','years_rub']]==[a['base_rub'],game['years_rub']]
        assert val(e['rechecked_team_rub'])==p.get('se_now','')
    ro=p['roster'] or {}; jr=p['roster_july'] or {}
    roster.append(dict(**key,birth_year_game=p['birth'],position=p['position'],internal_id_match='yes',
        roster_2026_07_29=jr.get('label',''),july_source=U['july'] if jr else '',
        roster_updated=ro.get('label',''),roster_name=ro.get('person',''),roster_url=U['roster'] if ro else '',
        link_status='late_for_club' if i in ('sim100424','sim100455') else 'tryout' if i=='sim100373' else 'dated_club_event',
        game_exempt=snap['exempt'],game_wage_rub=rub(snap['wage']),game_ad_rub=rub(snap['ad']),
        game_bonus_rub=rub(snap['bonus']),game_cap_rub=rub(snap['cap']),game_end=snap['end'],
        game_two_way=snap['twoWay'],contract_check=c.get('url','')))
    for q,state in p['search']:
        searches.append(dict(player_id=i,name=p['name'],club=p['club'],query=q,response=state,checked_on=checked))
    def add(role,url,dt='',amt='',detail=''):
        assert url.startswith(('https://','http://')) and 'sessid' not in url and 'logout=' not in url and ' ' not in url,url
        assert type(amt)==int or amt==''
        ev.append(dict(**key,role=role,observed_rub=amt,published_on=dt,timing=timing(dt),domain=host(url),
                       url=url,note=detail,checked_on=checked))
    if c: add('event_'+c['kind'],c['url'],c['date'],detail=('Срок до '+c['end'] if c['end'] else 'Событие, без подтверждения года окончания.'))
    if ref['url']:add(money_types[case],ref['url'],ref['date'],ref['rub'],p['reason'])
    for e in p['other']:add(e['role'],e['url'],e['date'],e['rub'],e['note'])
    if 'se_now' in p:add('se_undated_club',a['base_source'],amt=p['se_now'],detail='Недатированная строка клуба, к стартовой ставке не прибавлять.')
    if b:
        add('conditional_bonus',b['url'],b['date'],b['rub'],b['note'])
        bonuses.append(dict(**key,conditional_rub=b['rub'],conditions=b['note'],date=b['date'],source=b['url'],
                        paid_rub='',cap_official_rub='',auto_add='no'))
    if old_ad:
        add('later_ad_table',a['ad_source'],a['ad_published_on'],old_ad,'Таблица от 7 октября, не использовать для выделения рекламы в августе.')
        add('later_ad_article',U['ad'],a['ad_published_on'],detail='Публикация с таблицей о рекламе.')
    event=dict(contract_event=c.get('kind',''),contract_end=c.get('end',''),contracts41_end=game['contracts41_end'],
               end_mismatch=yn(changed_end) if c.get('end') else '',event_published_on=c.get('date',''),event_source=c.get('url',''),event_source_kind=typ)
    if type_diff:type_diffs.append(dict(**key,**event,game_two_way=snap['twoWay']))
    if changed_end:end_diffs.append(dict(**key,**event,source_old=game['contracts41_source']))
    # Ставка, итог без разбивки и изолированный компонент взаимоисключающие.
    action='hold'
    if case in {'base','total'}:
        action='start' if typ in {'league','club'} else 'review_event'
    elif case=='partial':action='component_only'
    elif case=='archive':action='review_archive'
    if action!='hold':
        assert ref['rub'] and timing(ref['date'])=='before_cutoff' and c and c['kind']!='tryout'
        assert ro and (c['end'] or c['kind']=='trade')
        if case=='base':assert ref['rub']==original==old_base and not old_ad
        if case=='total':assert ref['rub']==original
        if case=='partial':assert ref['rub']==old_base
    use=action=='start'
    take=ref['rub'] if use else ''
    note=p['reason']
    if changed_end:note+=' Год окончания отличается от Contracts41, см. отдельную сверку.'
    if type_diff:note+=' Тип договора отличается от игрового снимка.'
    evidence=money_types.get(case,'')
    role='salary' if case=='base' else 'total_unsplit' if case=='total' else 'rate_only' if case=='partial' else 'archive' if case=='archive' else ''
    rec=dict(**key,action=action,decision_ru=decision_ru[action],start_known_rub=take,
             start_salary_rub=take if role=='salary' else '',start_total_unsplit_rub=take if role=='total_unsplit' else '',
             confidence='medium' if use else 'low',result=case,reason_ru=note,
             amount_published_on=ref['date'],amount_source=ref['url'],observation_kind=evidence,observed_rub=ref['rub'],
             observation_timing=timing(ref['date']) if ref['url'] else '',review_only_rub=ref['rub'] if not use and action!='hold' else '',
             old_base_rub=old_base,old_ad_rub=old_ad,old_known_rub=original,years_rub=val(game['years_rub']),
             local_conflict=yn(changed_rate),se_club_undated_rub=p.get('se_now',''),old_base_source=a['base_source'],
             old_ad_published_on=a['ad_published_on'],old_ad_source=a['ad_source'],
             **event,birth_year_game=p['birth'],position=p['position'],roster_2026_07_29=jr.get('label',''),
             july_source=U['july'] if jr else '',current_roster_source=U['roster'] if ro else '',
             game_two_way=snap['twoWay'],type_mismatch=yn(type_diff) if explicit_type else '',
             payer_in_press=reported.get('label',''),payer_in_press_on=reported.get('date',''),payer_source=reported.get('url',''),
             guarantee_rub='',ad_rub='',payer_confirmed='',ad_payer='',contribution_of_club_rub='',cap_official_rub='',
             bonus_conditional_rub=b.get('rub',''),bonus_terms=b.get('note',''),bonus_source=b.get('url',''),bonus_paid_rub='',
             game_cap_rub=rub(snap['cap']),game_wage_rub=rub(snap['wage']),auto_add_ad='no',auto_add_bonus='no',
             other_sources=' | '.join((z['date'] or 'без даты')+' '+z['url'] for z in p['other']),
             old_origin=a['origin'],old_confidence=a['confidence'],checked_on=checked,priority=rank)
    out.append(rec)
    if old_ad:ads.append(dict(**key,old_base_rub=old_base,old_ad_rub=old_ad,old_known_rub=original,
        old_ad_date=a['ad_published_on'],old_ad_source=a['ad_source'],article=U['ad'],observation_rub=ref['rub'],
        kind=evidence,published_on=ref['date'],source=ref['url'],start_known_rub=take,
        component_only_rub=ref['rub'] if case=='partial' else '',ad_at_start_rub='',ad_payer='',auto_add='no',note=note))
    if changed_rate:bridges.append(dict(**key,old_base_rub=old_base,years_rub=game['years_rub'],se_undated_rub=p.get('se_now',''),
        dated_observation_rub=ref['rub'],observation_kind=evidence,start_known_rub=take,action=action,
        date=ref['date'],source=ref['url'],event=c.get('url',''),other_sources=rec['other_sources'],note=note))

selected=[p for p in out if p['action']=='start']
reserve=[p for p in out if p['action'].startswith('review_') or p['action']=='component_only']
held=[p for p in out if p['action']=='hold']
def sub(records,keys):
    return [{k:p[k] for k in keys.split()} for p in records]
first='player_id season as_of name league club_id club'
last='amount_published_on amount_source contract_event contract_end event_published_on event_source event_source_kind reason_ru'
safe=sub(selected,first+' start_known_rub start_salary_rub start_total_unsplit_rub confidence guarantee_rub ad_rub bonus_conditional_rub bonus_terms bonus_source payer_in_press payer_in_press_on payer_source payer_confirmed ad_payer contribution_of_club_rub cap_official_rub auto_add_ad auto_add_bonus '+last)
review=sub(reserve,first+' action decision_ru review_only_rub observation_kind '+last)
check('id_club_position_game_matches',len(roster),142)
check('distinct_clubs',len({p['club'] for p in out}),16)
check('dated_roster_checks',sum(bool(q['roster_2026_07_29']) for q in roster),131)
check('rolling_roster_checks',sum(bool(q['roster_updated']) for q in roster),141)
check('dated_pre_start_events',sum(bool(q['event_published_on']) and q['event_published_on']<start for q in out),140)
check('rows_with_a_dated_reference',len({q['player_id'] for q in ev if q['published_on']}),142)
check('terms_differ',len(end_diffs),6)
check('contract_types_to_review',len(type_diffs),4)
check('flag_annual_or_ad_costs',sum(bool(k['payer_in_press']) for k in out),19)
check('recompute_snapshot_cap',all(r['game_cap_rub']==(0 if r['game_exempt']=='True' else r['game_wage_rub']-r['game_ad_rub']) for r in roster),True)
check('142_base_vs_game',all(r['game_wage_rub']==r['old_known_rub'] for r in out),True)
check('no_fee_in_start_column',sum(r['observation_kind']=='transfer_fee' and bool(r['start_known_rub']) for r in out),0)
check('no_unsafe_urls',all(urlparse(r['url']).netloc and urlparse(r['url']).scheme in ('https','http') for r in ev),True)
check('club_table_observations',sum('se_now' in q for q in rows),7)
check('old_ads',len(ads),5)
check('old_ads_total',sum(q['old_ad_rub'] for q in ads),50000000)
check('advertising_is_late',all(q['old_ad_date']=='2026-10-07' for q in ads),True)
check('no_unknown_costs_imputed',all(all(q[k]=='' for k in ('guarantee_rub','ad_rub','payer_confirmed','ad_payer','contribution_of_club_rub','cap_official_rub','bonus_paid_rub')) for q in out),True)
check('bonuses_reported',len(bonuses),11)
check('no_bonus_ad_added',all(p['auto_add_ad']==p['auto_add_bonus']=='no' for p in out),True)
check('priority', [p['old_known_rub'] for p in out]==sorted([p['old_known_rub'] for p in out],reverse=True),True)
check('new_unique',len(index(safe)),51)
check('pre_start_nonempty',all(p['start_known_rub']>0 and p['confidence']=='medium' and p['event_source_kind'] in ('club','league') and p['amount_published_on']<start and p['event_published_on']<start for p in selected),True)
check('one_amount_per_record',all(sum(bool(p[k]) for k in ['start_salary_rub','start_total_unsplit_rub'])==1 and p['start_known_rub']==p['observed_rub']==p['old_known_rub'] for p in selected),True)
check('no_early_amount_in_review',sum(bool(p['start_known_rub']) for p in reserve+held),0)
check('no_dispute_or_late',sum(p['result'] not in ('base','total') for p in selected),0)
check('eligible_13_plus_new',len(set(prior)|set(index(safe))),64)
check('one_to_one_partition',len(selected)+len(reserve)+len(held),142)
check('review_exact',len(reserve),8)
check('blocked',len(held),83)
check('base_matches_13',sum(p['local_conflict']=='yes' for p in out),13)
check('excluded_different_club_or_trial',all(index(out)[i]['start_known_rub']=='' for i in ['sim100424','sim100455','sim100373']),True)
check('each_player_searched',len(set(r['player_id'] for r in searches)),142)
check('no_credential_query',all('?' not in r['url'] and 'sessid' not in r['url'] for r in ev),True)
for suffix,n in [('347',30000000),('403',''),('400',''),('178',''),('160',''),('070',''),('381',''),('153',''),('451',45000000),('139',40000000),('374',40000000),('176',45000000),('052','')]:
    check('start_sim100'+suffix,index(out)['sim100'+suffix]['start_known_rub'],n)
check('archive_maltsev_40_not_54',index(out)['sim100381']['review_only_rub'],40000000)
check('ishakov_only_rate',index(out)['sim100403']['review_only_rub'],30000000)
check('martynov_single_total',index(out)['sim100347']['start_salary_rub'],'')
check('martynov_rights_ignored',sum(e['observed_rub'] for e in ev if e['player_id']=='sim100347' and e['role']=='rights_fee'),5000000)
# Нормы служат сравнением. В таблице нет идентификаторов и назначений игрокам.
references=[]
def norm(league,scope,period,unit,low,high,kind,ref,url,pub='',note=''):
    references.append(dict(league=league,scope=scope,season=period,unit=unit,low=low,high=high,kind=kind,
             provision=ref,published_on=pub,source=url,detail=note,assigned_to_players='no',source_timing=('published_before_cutoff' if pub else 'amended_2026-08-04' if ref.startswith('Правовой регламент') else 'season_document_date_unverified'),checked_on=checked))
norm('VHL','Основная команда по регламенту ВХЛ',season,'RUB/season',500000,'','minimum','ст. 128 п. 2, стр. 144',U['v']+'#page=144',note='Для молодёжной команды действует регламент её соревнования. Учитывается более высокий обязательный минимум, если он применим.')
norm('VHL','Команда клуба ВХЛ или иного клуба вне системы КХЛ/ВХЛ в договоре КХЛ, 22 года и старше',season,'RUB/season',450000,'','minimum','Правовой регламент КХЛ, ст. 19 п. 2.2, стр. 33',U['k']+'#page=33',note='Другая категория договора. Нельзя автоматически заменять минимум основной команды по регламенту ВХЛ.')
norm('VHL','Вторая команда по соответствующему двустороннему контракту КХЛ',season,'% of main rate',10,60,'relative_band','Правовой регламент КХЛ, ст. 24 п. 8, стр. 40',U['k']+'#page=40',note='Проверять применимость договора и нижний предел. Это ограничение, точная ставка из него не следует.')
norm('VHL','Ориентир в публикации о ведомости «Зауралья», без персональных ставок','2025/26','RUB/month',60000,400000,'media_range','URA.RU',U['range'],'2026-07-12','Грубая оценка массовых зарплат ВХЛ. Лидеры могут получать больше. Не пересчитывал в год.')
norm('MHL','Молодёжная команда, 17–21 год',season,'RUB/season',300000,'','minimum','Правовой регламент МХЛ, ст. 22 п. 2.2, стр. 28',U['m']+'#page=28',note='Только нормативный нижний предел для указанной категории.')
norm('MHL','При выступлении за команду КХЛ, 17–21 год',season,'RUB/season',750000,'','minimum','Правовой регламент МХЛ, ст. 22 п. 2.1, стр. 28',U['m']+'#page=28',note='Условие касается выступлений в КХЛ. Для ставки в МХЛ не применять.')
norm('VHL/MHL','Вторая или молодёжная команда по соответствующему трёхстороннему контракту КХЛ',season,'% of main rate',10,60,'relative_band','Правовой регламент КХЛ, ст. 25 п. 8, стр. 42',U['k']+'#page=42',note='С учётом минимума. По п. 2 договор этого вида не заключается с игроками от 21 года. Реальные выплаты по лиге не установлены.')
check('norms_not_assigned',all('player_id' not in row and row['assigned_to_players']=='no' for row in references),True)
for league,n in [('KHL',554),('MHL',1044),('VHL',878)]:
    check(league+'_unchanged_count',sum(r['league']==league for r in old.values()),n)
check('no_vhl_mhl_candidates',sum(row['league']!='KHL' for row in safe),0)
check('no_temp_wages',sum(bool(r['start_known_rub']) for r in out if r['result'] in ('rights','late','previous','approx','share','conflict','replaced','multi','average','weak','previous_club','no_rate')),0)
check('game_cap_distinct_label',sum(r['game_exempt']=='True' for r in roster),1)
# Служебные ссылки не допускаются в публичных таблицах.
for r in ev:
    if 'khl.ru/news/' in r['url']:
        dt=re.search(r'/news/(\d{4})/(\d{2})/(\d{2})/',r['url'])
        if dt:assert r['published_on']=='-'.join(dt.groups()),r

byclub=[]
for club in sorted({p['club'] for p in out}):
    part=[p for p in out if p['club']==club]
    byclub.append(dict(club=club,reviewed=len(part),previous_strict=sum(b['club']==club for b in prior.values()),
        new_strict=sum(k['action']=='start' for k in part),review=sum(k in reserve for k in part),
        held=sum(k in held for k in part),preexisting_conflicts=sum(k['local_conflict']=='yes' for k in part),
        old_ads=sum(bool(k['old_ad_rub']) for k in part),late_or_trial=sum(k['result']=='late' for k in part),
        checked_se_undated=sum(bool(k['se_club_undated_rub']) for k in part),club_page=part[0]['old_base_source']))
check('by_club_sum',sum(row['reviewed'] for row in byclub),142)
check('each_new_candidate_counted',sum(row['new_strict'] for row in byclub),len(selected))
check('verify_13_diff_buckets',dict(Counter(p['action'] for p in bridges)),{'start':3,'review_archive':1,'review_event':1,'hold':8})
check('old_input_set',len(table(R/'input-hashes.csv')),45)
for name,items in {'G4-Pay-Changes-142.csv':out,'G4-Pay-Start.csv':safe,'review-only.csv':review,
    'evidence.csv':ev,'searches.csv':searches,'id-check.csv':roster,'conflicts-13.csv':bridges,
    'terms-diff.csv':end_diffs,'types-diff.csv':type_diffs,'advertising-5.csv':ads,'bonuses-conditional.csv':bonuses,
    'VHL-MHL.csv':references,'clubs.csv':byclub,'checks.csv':audits}.items():
    emit(name,items)
print('Rows',len(out),'checks',len(audits),'references',len(ev),'URLs',len({r['url'] for r in ev}),'searches',len(searches))
print('Actions',Counter(p['action'] for p in out))
print('Strict',Counter(p['event_source_kind'] for p in selected),sum(p['start_known_rub'] for p in selected))
print('Held',Counter(p['result'] for p in held))
print('13',Counter(p['action'] for p in bridges))
print('Events',Counter(p['contract_event'] for p in out))
print('Rates/bonuses',sum(bool(p['amount_source']) for p in out),len(bonuses))

