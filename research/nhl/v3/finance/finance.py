"""NHL-Opening-v3. Off-season exposure, dated rights and a fixed-roster projection.
python finance.py PATH_TO_V2_CSV PATH_TO_V3_CSV
No network, no roster optimization, no approval or transaction inferred.
"""
from pathlib import Path
from collections import Counter, defaultdict
from decimal import Decimal
import csv
import hashlib
import sys
from rules import LTIR, rules, DAY, SEASON, PREV_DAYS, DAYS, FLOOR, MID, LIMIT, SUMMER, CUSHION, BURIED, ALS, READ_DATE, MYERS, QO, OFF
ROOT = Path(__file__).resolve().parent


def read(folder, table):
    with (folder/(table+'.csv')).open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=';'))


def write(folder, table, rows):
    rows = list(rows)
    assert rows, table
    with (folder/(table+'.csv')).open('w', encoding='utf-8-sig', newline='') as f:
        out = csv.DictWriter(f, fieldnames=list(dict.fromkeys(k for r in rows for k in r)),
                             delimiter=';', lineterminator='\n')
        out.writeheader()
        out.writerows(rows)


def key(rows, *keys):
    ind = {tuple(r[k] for k in keys) if keys else r['nhl_id']:r for r in rows}
    assert len(ind) == len(rows), keys
    return ind


def usd(x):
    return int(Decimal(str(x))) if x is not None and x != '' else None


def july(season):
    return season[:4]+'-07-01' if season else ''


def full_schedule(contract, years):
    """Audit the NHL guaranteed component only. Refuse missing salary, slide or minimum adjustments."""
    first, last = contract['start_season'][:4], contract['end_season'][:4]
    if not first or not last or contract['contract_type']=='ELC' or contract['finance_review']:
        return None
    if sorted(int(r['season'][:4]) for r in years)!=list(range(int(first),int(last)+1)):
        return None
    terms=[]
    for y in years:
        base, signing, cash=map(usd,(y['base_usd'],y['signing_bonus_usd'],y['cash_usd']))
        if y['salary_basis'] not in {'nhlpa_history','nhlpa_via_hockeyskytte','individual_report','reported_schedule'}:
            return None
        if None in (base, signing, cash) or base+signing!=cash:
            return None
        if first<'2026' and y['season']>=SEASON and base<=850000:
            return None
        terms.append(cash)
    value=round(sum(terms)/len(terms))
    aav=usd(contract['aav_usd'])
    return value if aav and abs(value-aav)<=1 else None


def off_charge(net, days, total=PREV_DAYS):
    if days is None:
        return None
    if total<=0 or not 0<=days<=total:
        raise ValueError('roster days outside regular season')
    return round(net*days/total, 2)


def loan(one, net, minor=None, guarantee=None, bonuses=None):
    if one == '1':
        return max(0, net-BURIED)
    if None in (minor, guarantee, bonuses):
        return None
    return max(0,max(minor,guarantee)+bonuses-BURIED)


def daily(annual, elapsed=0, accrued=0, days=DAYS):
    """Charge for one new day plus projected season total at current daily rate."""
    if not 0<=elapsed<days or accrued<0:
        raise ValueError('invalid accrued salary or elapsed days')
    return round(annual/days,6), round(accrued+annual*(days-elapsed)/days,2)


def playoff(skaters,goalies,season_charges):
    """Pre-netted face values excluding performance and GP. No IR or LTIR pool."""
    if len(skaters)!=18 or len(goalies)!=2:
        raise ValueError('requires 18+2')
    return sum(skaters)+sum(goalies)+season_charges


def verified_checks():
    paths=[ROOT/'private',ROOT.parents[1]/'local/finance']
    src=next((x for x in paths if (x/'SeasonCapChecks.csv').is_file()),None)
    if src is None:
        raise FileNotFoundError('Restore local/finance/SeasonCapChecks.csv from the permitted local inputs')
    sha=hashlib.sha256((src/'SeasonCapChecks.csv').read_bytes()).hexdigest()
    if sha!=(ROOT/'checks.sha256').read_text(encoding='utf-8-sig').split()[0]:
        raise ValueError('Different cap evidence. Review and re-pin first.')
    checks=key(read(src,'SeasonCapChecks'))
    for i,r in checks.items():
        assert r['signed_date']<=DAY and r['season']==SEASON and usd(r['cap_hit_usd'])>0
    return checks


def adjustments(src):
    rows=read(src,'ClubCapAdjustments')
    for row in rows:
        row.update(effective_from='2026-07-01',published_at='',evidence='v2_unchanged',other_source_url='',alternate_usd='')
        if row['kind']=='prior_overage':
            row.update(event_date='',other_source_url=OFF)
    for club,value,other in [('COL',2291841,'colorado-avalanche'),('EDM',250000,'edmonton-oilers'),
                              ('NJD',1250000,'new-jersey-devils'),('SJS',813694,'san-jose-sharks')]:
        rows.append(dict(club=club,season=SEASON,kind='prior_overage',player_name='',
                         event_date='',effective_from='2026-07-01',published_at='',retrieved_at=READ_DATE,
                         amount_usd=value,currency='USD',confidence='medium',review_required=1,
                         source_url='https://puckpedia.com/team/'+other,other_source_url=OFF,
                         evidence='2025_26_final_overage_retrospective' if club=='SJS' else '2025_26_overage',
                         alternate_usd=918694 if club=='SJS' else ''))
    key(rows,'club','season','kind','player_name')
    assert all(r['event_date']<=DAY and r['season']==SEASON for r in rows)
    assert len({r['club'] for r in rows if r['kind']=='prior_overage'})==8
    return rows


def openings(src, out, terms):
    players=key(read(src,'Players'))
    clubs=key(read(src,'OpeningClubs'),'club')
    org=key(read(out,'OpeningRosterAugust'))
    pool=key(read(out,'ProjectedSeasonRoster'))
    avail=key(read(out,'PlayerAvailability'))
    base=key(read(src,'Roster'))
    salary=key([r for r in read(src,'SalaryEstimates') if r['season']==SEASON])
    contract=key([r for r in read(src,'Contracts') if r['nhl_id'] in salary])
    years=defaultdict(list)
    future=[]
    for y in read(src,'ContractYears'):
        if y['contract_segment']=='extension_2027':
            assert y['season']>SEASON and y['published_at']<=DAY
            future.append({**y,'as_of':DAY,'effective_from':july(y['segment_start_season']),
                           'in_august_cap':0,'effective_season_from':july(y['season'])})
        elif y['contract_segment']=='current' and y['nhl_id'] in salary:
            years[y['nhl_id']].append(y)
    write(out,'FutureExtensions',future)
    current=key([y for rows in years.values() for y in rows if y['season']==SEASON])
    for i in sorted(set(org)-set(salary)):
        r=terms[i]
        assert r['usable']=='1' and r['club']==org[i]['club']
        assert r['signed_date']<=DAY and r['cap_hit_usd']
        y={k:'' for k in next(iter(current.values()))}
        y.update(r,season=SEASON,contract_segment='current',salary_source_url=r['source_url'],
                 cap_source_url=r['source_url'],salary_basis='august_checked')
        years[i].append(y)
        current[i]=y
        d={k:'' for k in next(iter(contract.values()))}
        d.update(r,contract_type=r.get('contract_type') or ('ELC' if i=='8484183' else 'review'),player_name=players[i]['first_name']+' '+players[i]['last_name'])
        contract[i]=d
        salary[i]=dict(nhl_id=i,club=r['club'],game_cap_usd=r['cap_hit_usd'],cap_method='new_august_spc',game_salary_usd=r['cash_usd'])
    assert set(salary)==set(current)==set(contract)==set(org)
    assert set(pool)<=set(org)<=set(avail)
    assert len(clubs)==32
    return players,org,pool,avail,base,salary,contract,years,current


def run(src,out):
    evidence=verified_checks()
    terms=key(read(out,'AugustTermReviews'))
    players,org,pool,avail,base,salary,contract,years,current=openings(src,out,terms)
    assert set(evidence)<=set(org)
    adjust=adjustments(src)
    for row in adjust:
        key_text='|'.join((row['club'],row['season'],row['kind'],row['player_name'] or 'club'))
        row['adjustment_id']='adj:'+hashlib.sha256(key_text.encode('utf-8')).hexdigest()[:20]
    write(out,'EffectiveCapAdjustments',adjust)
    write(out,'DatedCapRules',rules())
    rights=[r for r in read(src,'PlayerRights') if r['qualifying_offer']=='1']
    offers=[]
    for r in rights:
        i=r['nhl_id']
        assert r['event_date']<=DAY
        # NHL.com's June 30 list includes Xavier Parent under New Jersey.
        offer_club=r['rights_club'] or ('NJD' if i=='8483841' else '')
        assert offer_club
        offers.append(dict(nhl_id=i,club=offer_club,as_of=DAY,status='reported' if i=='8483841' else r['status'],
                           offer_usd=r['qualifying_offer_usd'],source_url=r['qo_source_url'] or r['source_url'],
                           published_at=r['qo_published_at'] or r['published_at'],event_date='',
                           default_expiry='2026-07-15',extension_verified='',decision='signed' if i in org else 'expired_unless_extended',
                           charge_usd='',active_verified='',rule_url=QO,retrieved_at=READ_DATE))
    write(out,'QualifyingOfferReview',offers)
    old=key(read(src,'OpeningClubs'),'club')
    injured=key(read(src,'Injuries'))
    result=[]
    retained=[]
    for i,spc in sorted(current.items()):
        g=contract[i]
        s=salary[i]
        club=s['club']
        assert club==org[i]['club']
        p=pool.get(i,{})
        assert p.get('club',club)==club
        t=terms.get(i,{})
        hold=t.get('review_flags','') if t and t.get('usable')!='1' else ''
        e=evidence.get(i,{})
        if hold:
            e={}
        if t.get('usable')!='1':
            t={}
        if t:
            assert t['signed_date']<=DAY and t['club']==club
        if e:
            assert e['club']==club and (not e.get('cash_usd') or usd(e['cash_usd'])==usd(spc['cash_usd']))
        reported=usd(spc['cap_hit_usd'])
        value=usd(s['game_cap_usd'])
        basis=s['cap_method']
        cap_source=spc['cap_source_url'] or g['cap_source_url'] or spc['source_url']
        cap_date=g['cap_published_at']
        annual=full_schedule(g,years[i])
        if annual and basis=='aav_proxy' and not hold:
            value,basis=annual,'calculated_full_spc'
            cap_source,cap_date=spc['salary_source_url'],''
        conflict=hold
        row=next((z for z in (t,e) if z.get('cap_hit_usd')),None)
        if row:
            if t.get('cap_hit_usd') and e and usd(t['cap_hit_usd'])!=usd(e['cap_hit_usd']):
                conflict='two_season_reports'
            elif reported and reported!=usd(row['cap_hit_usd']):
                conflict='v2_report_differs'
            value=usd(row['cap_hit_usd'])
            basis='annual_crosscheck' if row is t else e['method']
            cap_source,cap_date=row['source_url'],row.get('published_at','')
        bonus=usd(t.get('performance_bonus_usd') or e.get('performance_bonus_usd') or spc['performance_bonus_usd'])
        bonus_url=next((x['source_url'] for x in (t,e,spc) if x.get('performance_bonus_usd')),'')
        way=t.get('one_way') or e.get('one_way') or spc['one_way']
        # A PA breakdown and an outside annual total are alternative descriptions,
        # never components to be added to each other.
        money=t if t.get('cash_usd') and not spc['salary_basis'].startswith('nhlpa') else spc
        gross_cash=usd(money['cash_usd'])
        salary_method='annual_crosscheck' if money is t else spc['salary_basis']
        imputed_cash=salary_method in {'one_year_nhl_minimum','minimum_adjustment'}
        minor=usd(t.get('minor_salary_usd') or spc['minor_salary_usd'])
        guarantee=usd(t.get('guaranteed_min_usd'))
        cash_diff=int(bool(t and any(t.get(field) and spc[field] and usd(t[field])!=usd(spc[field])
                      for field in ('base_usd','signing_bonus_usd','cash_usd'))))
        if money['base_usd'] and money['signing_bonus_usd']:
            assert usd(money['base_usd'])+usd(money['signing_bonus_usd'])==gross_cash
        assert value>0 and way in ('0','1')
        retained_by=spc['retaining_club']
        held=usd(spc['retained_cap_usd'])
        held_pct=spc['retained_pct']
        held_url=spc['retention_source_url']
        held_event=spc['retention_event_date']
        held_pub=spc['retention_published_at']
        if i=='8474574':
            assert club=='DAL' and value==3000000
            held,held_pct,retained_by,held_url=1500000,'50','VAN',MYERS
            held_event=held_pub='2026-03-04'
        if retained_by:
            assert held_event<=DAY and 0<held<=value/2 and retained_by!=club
            retained.append(dict(nhl_id=i,season=SEASON,club=retained_by,spc_owner=club,
                                 cap_retained_usd=held,retained_pct=held_pct,currency='USD',
                                 event_date=held_event,published_at=held_pub,retrieved_at=READ_DATE,as_of=DAY,
                                 source_url=held_url,amount_url=spc['retention_amount_url'] or held_url,
                                 confidence='high' if i=='8474574' else 'medium'))
        else:
            assert held is None
        net=value-held if retained_by else value
        projected=p.get('projected_group','')
        prior=base[i]
        gp=usd(prior['nhl_gp_202526'])
        # At least one distinct roster day per regular-season appearance.
        # All NHL/IR/NR status days are needed for an exact result.
        start=t.get('start_season') or g['start_season']
        end=t.get('end_season') or g['end_season']
        alternate=t.get('signed_date') or e.get('signed_date','')
        signed=org[i]['signed_date'] or alternate
        alternate=alternate if alternate and signed!=alternate else ''
        earliest=max(july(start),signed)
        no_prior=(way=='0' and g['contract_type']=='ELC' and start==SEASON
                  and '2026-04-16'<signed<=DAY and not gp)
        days=PREV_DAYS if way=='1' else (0 if no_prior else None)
        low=off_charge(net,days if days is not None else (gp if gp is not None else 0))
        scenario=off_charge(net,days) if days is not None else (round(net*min(82,gp)/82,2) if gp is not None else None)
        if projected in ('regular','bench'):
            duty=projected
            reg=net
        elif i in injured or i in {'8474565','8473575','8474053','8476792'} or prior['estimated_group']=='inactive':
            duty='medical_hold'
            reg=net
        else:
            duty='external_review' if prior['estimated_group']=='external' else 'loan_scenario'
            reg=loan(way,net,minor,guarantee)
        if duty in ('external_review','loan_scenario') and 'NMC' in spc['clauses']:
            raise ValueError(f'Cannot assume movement consent for {i}')
        provisional=('other_bonuses_missing' if guarantee else 'two_way_guarantee_missing') if reg is None else ''
        if reg is None and max(minor or 0,guarantee or 0)>BURIED:
            raise ValueError('Verify high minor league obligation')
        # Separate plausible bonus-eligible cases from all absent bonus fields.
        single=(start==end==SEASON)
        dob=players[i]['birth_date']
        age35=bool(dob and start and dob<=str(int(start[:4])-35)+'-06-30')
        clause=spc['clauses']
        if age35 and start<SEASON and duty in ('loan_scenario','external_review'):
            provisional='35plus_clause_review'
        health=injured.get(i,{})
        health_url=health.get('source_url') or prior['availability_reference']
        health_date=health.get('published_at') or prior['availability_publication']
        if i=='8473575':
            health_url='https://www.nhl.com/islanders/news/takeaways-from-darche-s-post-draft-press-conference'
            health_date='2026-06-28'
        if i=='8474565':
            health_url=LTIR
            health_date='2026-07-02'
        if duty!='medical_hold':
            health_url=health_date=''
        assert health_date<=DAY
        conf='low' if basis.endswith('_proxy') or conflict else 'medium'
        if basis in ('club_reported','reported_v1') and g['confidence']=='high' and not conflict:
            conf='high'
        result.append(dict(
            nhl_id=i,person_id=org[i]['person_id'],club=club,season=SEASON,as_of=DAY,
            contract_type=g['contract_type'],signed_date=signed,
            alternate_signed_date=alternate,signature_review=int(bool(alternate)),
            signature_basis='august_roster' if org[i]['signed_date'] else ('supplement' if signed else 'unknown'),
            event_date=g['event_date'] or signed,start_season=start,end_season=end,effective_from=earliest,
            effective_basis='season_and_signature_bound' if signed else 'season_bound_only',
            term_basis=t.get('review_flags') or ('annual_crosscheck' if t else g['term_basis']),
            accounting_from=max('2026-07-01',earliest),currency='USD',one_way=way,
            base_usd=usd(money['base_usd']) if not imputed_cash else None,
            signing_bonus_usd=usd(money['signing_bonus_usd']) if not imputed_cash else None,
            performance_bonus_usd=bonus,bonus_source_url=bonus_url,minor_salary_usd=minor,guaranteed_min_usd=guarantee,
            nhl_cash_usd=None if imputed_cash else gross_cash,paid_usd=usd(spc['paid_usd']),salary_basis=salary_method,
            planning_cash_usd=gross_cash,cash_components_review=cash_diff,
            cash_confidence='low' if imputed_cash or cash_diff or 'cash' in hold else 'high' if salary_method.startswith('nhlpa') else 'medium',
            salary_source_url=t['source_url'] if money is t else spc['salary_source_url'],
            aav_usd=usd(g['aav_usd']),v2_cap_hit_usd=reported,v2_method=s['cap_method'],
            v2_planning_usd=usd(s['game_cap_usd']) if s['cap_method']!='new_august_spc' else None,
            full_schedule_usd=annual,cap_hit_usd=value if basis not in ('aav_proxy','salary_proxy','calculated_full_spc') else None,
            planning_cap_usd=value,cap_method=basis,confidence=conf,cap_conflict=conflict,
            cap_source_url=cap_source,cap_published_at=cap_date,retaining_club=retained_by,
            retained_cap_usd=held,retained_pct=held_pct,retention_source_url=held_url,net_cap_usd=net,
            prior_gp=gp,prior_days=days if way!='1' else None,offseason_rule='full_one_way' if way=='1' else 'first_elc_after_season' if no_prior else 'roster_days_required',
            offseason_min_usd=low,offseason_max_usd=0 if no_prior else net,offseason_gp_scenario_usd=scenario,
            duty=duty,registration_usd=reg,registration_review=provisional,projected_group=projected,
            availability=avail[i]['availability'],medical_source_url=health_url,medical_published_at=health_date,
            ltir_status='reported' if i=='8474565' else 'not_verified',ltir_event_date='2026-07-01' if i=='8474565' else '',
            ltir_authorized='',ltir_applied_usd=0,clauses=clause,clause_url=spc['clause_url'],
            bonus_terms_review=int(bonus is None and (g['contract_type']=='ELC' or single or not start)),
            deferred_review=int('deferred' in g['finance_review']),
            source_url=g.get('organization_url') or g['source_url'] or spc['source_url'],published_at=g.get('organization_published_at') or g['published_at'],retrieved_at=READ_DATE,
            initial_review=g['finance_review'],crosscheck_hold=hold))
    write(out,'ContractObligations',result)
    write(out,'RetainedObligations',retained)
    summarize(out,result,retained,adjust,offers,old,players)


def summarize(out,obs,retained,adj,offers,old,players):
    regular=[]
    offseason=[]
    options=[]
    stages=[]
    total=lambda rows,k:sum(r[k] for r in rows if r[k] is not None)
    for (club,),prior in sorted(old.items()):
        members=[r for r in obs if r['club']==club]
        active=[r for r in members if r['duty'] in ('regular','bench')]
        core=[r for r in active if r['duty']=='regular']
        medical=[r for r in members if r['duty']=='medical_hold']
        loans=[r for r in members if r['duty'] in ('loan_scenario','external_review')]
        one=[r for r in members if r['one_way']=='1']
        two=[r for r in members if r['one_way']=='0']
        assert len(one)+len(two)==len(members)
        assert len(core)==20 and len(active)<=23
        outgoing=[r for r in retained if r['club']==club]
        ret=total(outgoing,'cap_retained_usd')
        assert len(outgoing)<=3 and ret<=LIMIT*15//100
        cost=lambda kind:sum(usd(r['amount_usd']) for r in adj if r['club']==club and (r['kind']=='prior_overage')==kind)
        over=cost(True)
        buy=cost(False)
        other=ret+buy+over
        base=dict(club=club,org_id=prior['org_id'],as_of=DAY,season=SEASON,currency='USD',
                  buyouts_usd=buy,retained_out_usd=ret,prior_overage_usd=over,
                  current_spcs=len(members),aav_proxy_count=sum(r['cap_method']=='aav_proxy' for r in members),
                  held_crosschecks=sum(bool(r['crosscheck_hold']) for r in members),
                  ltir_applied_usd=0,ltir_reported=int(club=='VGK'),ltir_approved='',certified=0)
        # Integrate each line only once. The lower bound omits unobserved positive components.
        # It only describes the listed records, at the selected rates, before LTIR.
        low=round(total(members,'offseason_min_usd')+other)
        high=round(total(members,'offseason_max_usd')+other)
        point=round(total(members,'offseason_gp_scenario_usd')+other)
        probonus=round(sum(r['performance_bonus_usd']*r['offseason_min_usd']/r['net_cap_usd']
                           for r in members if r['performance_bonus_usd'] is not None))
        allbonus=total([r for r in members if r['offseason_max_usd']],'performance_bonus_usd')
        summer_low=low+max(0,probonus-CUSHION)
        summer_high=high+max(0,allbonus-CUSHION)
        signal='above_without_exception' if summer_low>SUMMER else 'exposure_overlap' if summer_high>SUMMER else 'listed_within'
        offseason.append(dict(**base,stage='august_before_exceptions',limit_usd=SUMMER,
                    one_way_count=len(one),two_way_count=len(two),one_way_usd=total(one,'net_cap_usd'),
                    prior_roster_days_required=sum(r['prior_days'] is None for r in two),prior_regular_days=PREV_DAYS,
                    two_way_min_usd=round(total(two,'offseason_min_usd')),two_way_max_usd=total(two,'net_cap_usd'),
                    gp_proxy_partial_usd=point,gp_proxy_unknown=sum(r['offseason_gp_scenario_usd'] is None for r in two),
                    qos_to_confirm=sum(r['club']==club and r['decision']!='signed' for r in offers),
                    active_qo_usd=None,open_offer_sheets_usd=None,grievance_usd=None,recapture_usd=None,
                    summer_base_min_usd=low,summer_base_max_usd=high,
                    listed_bonus_min_usd=probonus,listed_bonus_max_usd=allbonus,
                    scenario_min_usd=summer_low,scenario_max_usd=summer_high,
                    min_excess_usd=max(0,summer_low-SUMMER),max_excess_usd=max(0,summer_high-SUMMER),
                    cap_status=signal,confirmed_violation=None,as_of_exact_usd=None,
                    summer_ltir_report_url=LTIR if club=='VGK' else '',
                    min_gap_after_max_ordinary_usd=max(0,summer_low-SUMMER-ALS) if club=='VGK' else None,
                    max_gap_after_max_ordinary_usd=max(0,summer_high-SUMMER-ALS) if club=='VGK' else None,
                    min_gap_after_max_season_ending_usd=max(0,summer_low-SUMMER-8800000) if club=='VGK' else None,
                    max_gap_after_max_season_ending_usd=max(0,summer_high-SUMMER-8800000) if club=='VGK' else None,
                    source_rule='summer_spc|summer_limit|carryover|qualifying_offer|bonus_cushion'))
        active_net=total(active,'net_cap_usd')
        hold=total(medical,'net_cap_usd')
        buried=total(loans,'registration_usd')
        bonus=total(active+medical,'performance_bonus_usd')
        pressure=max(0,bonus-CUSHION)
        floor_amount=active_net+hold+buried+ret+buy
        registration=floor_amount+over+pressure
        gap=LIMIT-registration
        status='over_without_exception' if gap<0 else 'floor_review' if floor_amount<FLOOR else 'range_scenario'
        daily_rate,_=daily(registration)
        goalies=[r['net_cap_usd'] for r in core if players[r['nhl_id']]['position']=='G']
        skaters=[r['net_cap_usd'] for r in core if players[r['nhl_id']]['position']!='G']
        po=playoff(skaters,goalies,other+buried)
        standard=min(ALS,hold) if club=='VGK' else None
        full=hold if club=='VGK' else None
        regular.append(dict(**base,stage='fixed_projection_no_relief',roster_deadline='2026-09-28',
                   regular_from='2026-09-29',regular_through='2027-04-10',floor_usd=FLOOR,midpoint_usd=MID,
                   limit_usd=LIMIT,effective_ceiling_usd=LIMIT-over,
                   projected_twenty=len(core),bench=len(active)-len(core),active_count=len(active),
                   lineup_usd=total(core,'net_cap_usd'),bench_usd=active_net-total(core,'net_cap_usd'),
                   active_amount_usd=active_net,medical_hold_count=len(medical),medical_hold_usd=hold,
                   effective_loan_count=len(loans),loan_residual_usd=buried,
                   loan_verifications=sum(bool(r['registration_review']) for r in loans),
                   performance_known_usd=bonus,bonus_cushion_usd=CUSHION,
                   bonus_excess_usd=pressure,bonus_terms_open=sum(r['bonus_terms_review'] for r in active+medical),
                   floor_basis_usd=floor_amount,projected_usd=registration,
                   projected_space_usd=gap,required_reduction_usd=max(0,-gap),
                   prior_scenario_usd=usd(prior['scenario_cap_usd']),
                   difference_vs_v2_usd=registration-usd(prior['scenario_cap_usd']),cap_status=status,
                   standard_ltir_bound_usd=standard,season_ending_bound_usd=full,
                   daily_planning_usd=daily_rate,regular_days=DAYS,playoff_constant_roster_usd=po,
                   source_rule='roster|loan|minimum_floor|bonus_cushion|carryover|daily|playoff'))
        for stage,when,through,minimum,maximum,ceiling,projection in [
            ('august',DAY,DAY,summer_low,summer_high,SUMMER,'listed_day_bounds'),
            ('camp_end','2026-09-28','2026-09-28',summer_low,summer_high,SUMMER,'unchanged_contracts'),
            ('submission','2026-09-28','2026-09-28',registration,registration,LIMIT,'fixed_selection'),
            ('regular','2026-09-29','2027-04-10',registration,registration,LIMIT,'constant_daily_rates'),
            ('playoff_window','2027-04-11','2027-06-30',po,po,LIMIT,'hypothetical_same_18_plus_2')]:
            stages.append(dict(club=club,as_of=DAY,season=SEASON,stage=stage,
                valid_from=when,valid_through=through,projection=projection,lower_scenario_usd=minimum,
                upper_scenario_usd=maximum,limit_usd=ceiling,ltir_applied_usd=0,
                daily_usd=daily_rate if stage=='regular' else None,certified=0))
        def offer(action,requirement,delta=None,i='',window='submission',source=''):
            options.append(dict(club=club,as_of=DAY,action=action,stage=window,nhl_id=i,
                                scenario_delta_space_usd=delta,
                                projection_after_usd=registration-delta if delta is not None and window=='submission' else None,
                                condition_ru=requirement,source_url=source,apply_automatically=0))
        if club=='DAL':
            offer('optional_bench','При наличии допуска и места добавить Оскара Бека. Остаток сверить после премий и окончательных назначений.',
                  -next(r['net_cap_usd'] for r in members if r['nhl_id']=='8480840'),'8480840')
        if club=='COL':
            offer('review_bench_loan','Проверить защиту и драфт отказов Ноа Юульсена, доступность места в резерве и минимальный состав. Возможна потеря игрока.',
                  min(BURIED,next(r['net_cap_usd'] for r in members if r['nhl_id']=='8478454')),'8478454')
        if club=='VGK':
            offer('summer_ltir_review','Есть сообщение о LTIR с 1 июля. Запросить дату, расчётный лимит и доступный пул у лиги. Сверить реальные дни двусторонних контрактов.',
                  None,'8474565','august',LTIR)
            offer('ordinary_ltir_max','Предельный эффект до учёта свободного места и фактической суммы замен. Обычная льгота не решает дефицит полностью.',standard,'8474565',source=QO)
            offer('season_ending_max','Предельный эффект при полном использовании пула и одобрении NHL и NHLPA. Возвращение исключено до конца плей-офф.',full,'8474565',source=LTIR)
            offer('reduce_without_ltir','При отсутствии льготы рассмотреть согласованный обмен с передачей расходов. Учесть цену замены, ограничения и согласие игрока.')
        if club in ('NYI','SJS','STL'):
            target=next(r for r in medical)
            message={'NYI':'Сохранить полную ставку. Уточнить заключение врача и место для третьего вратаря в случае допуска.',
                'SJS':'Сохранить всю стоимость, проверить допустимые премии молодых и их влияние на лимит. Льгота не нужна для базового прогноза.',
                'STL':'Сохранить всю стоимость и проверить медицинские документы к регистрации. Не резервировать льготу заранее.'}[club]
            offer('medical_recheck',message,None,target['nhl_id'],source=target['medical_source_url'])
        if gap>=0 and gap<1000000:
            offer('small_margin','Перед новой сделкой проверить выкупы, удержание, гарантии резерва и премии. Запросить точные данные реестра.')
    assert len(regular)==len(offseason)==32
    assert len(stages)==160
    assert sum(x['retained_out_usd'] for x in regular)==sum(r['planning_cap_usd']-r['net_cap_usd'] for r in obs)
    assert sum(r['projected_twenty'] for r in regular)==640 and sum(r['bench'] for r in regular)==87
    assert not any(r['ltir_applied_usd'] for r in obs)
    assert not any(r['signed_date']>DAY or r['event_date']>DAY for r in obs)
    write(out,'OffseasonCap',offseason)
    write(out,'RegularSeasonCap',regular)
    write(out,'CapWindows',stages)
    write(out,'ManagementScenarios',options)
    print('SPCs',len(obs),'retentions',len(retained),'adjustments',len(adj),'methods',Counter(r['cap_method'] for r in obs))
    print('Summer',Counter(r['cap_status'] for r in offseason),'Registration',Counter(r['cap_status'] for r in regular))
    print('Exposure',[(r['club'],r['min_excess_usd']) for r in offseason if r['min_excess_usd']])
    print('Projected',[(r['club'],r['projected_usd']) for r in regular if r['club'] in ('DAL','VGK','SJS','STL','NYI') or r['projected_space_usd']<0])


if __name__=='__main__':
    if len(sys.argv)!=3 or not __debug__:
        raise SystemExit('python finance.py V2_CSV V3_CSV (without -O)')
    run(Path(sys.argv[1]),Path(sys.argv[2]))
