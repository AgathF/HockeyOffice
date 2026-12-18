"""Generate reviewable, host-only planning views. This is not a game importer."""
from common import *
from statistics import mean

def allocate(pool,slots,score):
    """Exact maximum-weight assignment with interchangeable places of each role."""
    targets=tuple(slots.values())
    states={(0,)*len(slots):(0,())}
    for i in sorted(pool):
        options=[score(i,slot) for slot in slots]
        nxt=states.copy()
        for state,(total,choices) in states.items():
            for j,value in enumerate(options):
                if value is None or state[j]>=targets[j]:continue
                k=state[:j]+(state[j]+1,)+state[j+1:]
                if k not in nxt or total+value>nxt[k][0]:
                    nxt[k]=(total+value,choices+((i,list(slots)[j]),))
        states=nxt
    best=max(states,key=lambda z:(sum(z),states[z][0]))
    return states[best][1]

def build():
    p=index('Players'); r=index('Roster'); d=index('Contracts'); pot=index('PlayerPotential')
    prior=index('Roster',src=BASE/'exports/csv')
    clubs=index('ClubOverview','club');assessment=index('ClubAssessment','club')
    prospects=index('Prospects');missing=index('MissingData'); injuries=index('Injuries')
    audit=index('OrganizationReview'); pos={(x['nhl_id'],x['position']):int(x['fit']) for x in read('PlayerPositions')}
    coaches={x['club']:x for x in read('Coaches') if x['club'] and x['status']=='active'}
    staff=read('Staff')
    rules={x['rule']:int(x['value']) for x in read('ContractRules') if x['season']==YEAR and x['rule'] in ('cap_ceiling','cap_floor')}
    cap=rules['cap_ceiling'];floor=rules['cap_floor']
    salaries=read('SalaryEstimates')
    current={x['nhl_id']:x for x in salaries if x['season']==YEAR}
    adj=read('ClubCapAdjustments')
    skills=defaultdict(Counter)
    for table in ('PlayerSkills','GoalieSkills'):
        for x in read(table):skills[x['nhl_id']][x['evidence']]+=1
    photos=Counter(x['nhl_id'] for x in read('Portraits') if x['file_path'] and x['sha256'])
    profile={}; blockers=[]; lineups=[]; summaries=[]; ledger=[]; orgpros=[];alternatives=[]
    def group(i):
        z=p[i]['position']
        return z if z in ('D','G') else 'F'
    def add(i,c,level,reason):
        blockers.append(dict(club=c,nhl_id=i,person_id=p[i]['person_id'] if i else '',name_ru=p[i]['name_ru'] if i else '',
           severity=level,reason=reason,as_of=DAY))
    for i,x in p.items():
        w=r[i];org=w['organization'];doc=d.get(i,{});salary=current.get(i,{})
        loan=w['assignment'];health=w['inactive_flag'] or ('injury' if i in injuries else '')
        known=bool(org and w['organization_basis']!='continuing_payroll')
        if doc.get('end_season') and audit[i]['issue']=='term_unverified':audit[i]['issue']=''
        year_issue=not doc.get('end_season') or doc.get('term_basis')=='observed_year_only'
        counts=skills[i];direct=counts['direct'];proxy=counts['proxy']
        total=sum(counts.values());obs=direct+proxy;gp=cash(w['nhl_gp_202526'])
        complete=all(x[k] for k in ('birth_date','position','shoots_catches','height_cm','weight_kg'))
        physical_ok=complete and x['measurement_source'] not in ('profile_date_unknown','august_id_dob')
        w['core_complete']=yn(complete and org and gp)
        w['core_and_finance']=yn(w['core_complete'] and doc.get('financial_status')=='reported')
        w['estimated_prospect']=yn(i in prospects)
        if i in prospects:prospects[i].update(organization=org,contract_status=w['contract_status'],person_id=x['person_id'])
        outside=w['outside_contract']=='1'
        state=('outside_contract' if outside else 'external' if loan else 'inactive' if health and org else 'historical' if health else
          'contract' if org else w['free_agent_status'] or ('unsigned_prospect' if i in prospects else
          'unresolved' if gp or i in d else 'historical'))
        base_elig=known and not health and not loan and w['rights_club']==org and w['active_contract']=='1'
        eligible=bool(base_elig and complete and x['position']!='F' and obs and salary.get('game_salary_usd') and total==(24 if group(i)=='G' else 34))
        termok=not year_issue and (doc.get('term_basis') in ('official_term','matching_sources') or doc.get('expiry_date') or (doc.get('contract_type')=='ELC' and 'slide_unknown' not in doc.get('flags','')))
        finance_ok=bool(doc.get('financial_status')=='reported' and doc.get('cap_basis') not in ('inferred_v1','phr_rounded','') and not doc.get('finance_review'))
        review=bool(audit[i]['issue'] in ('different_payroll_team','exclude_later_agreement'))
        ready=bool(eligible and physical_ok and termok and finance_ok and not review)
        w['availability']='external' if loan or outside else 'not_available' if health else 'projected_only' if eligible else 'review'
        w['registration_status']='not_cleared' if not base_elig else 'requires_league_check'
        w['review_required']=1;w['auto_import']=0
        w['estimated_group']=('external' if loan else 'inactive' if health else 'reserve') if org else ''
        w['group_basis']='opening_projection_v2' if org else ''
        w['roster_status']=state
        w['profile_ready']=yn(eligible);w['document_ready']=yn(ready)
        nameok=x['name_method'] in ('existing','verified_ru','draft_ru')
        issues=multi([not x['citizenship'] and 'citizenship',not x['jersey_last'] and 'jersey_last',not nameok and 'name_ru_check',
           not w['actual_team'] and 'actual_team',not org and 'contract',not w['rights_club'] and w['contract_status']!='UFA' and 'rights',
           not physical_ok and 'measurements_review',x['position']=='F' and 'position',obs<total and 'unmeasured_skills',not gp and 'no_202526_regular',
           org and year_issue and 'term_review',org and not finance_ok and 'finance_review',review and 'organization_review',
           loan and 'external',health])
        missing[i].update(person_id=x['person_id'],name_ru=x['name_ru'],position=x['position'],organization=org,position_review=yn(x['position']=='F'),
           measurements_missing=yn(not complete),skills_without_stat_proxy=total-obs,contract_review=yn(not finance_ok or not termok),
           model=pot[i]['method'],issues=issues,issue_count=len(issues.split('|')),strict_complete=yn(not issues))
        profile[i]=dict(nhl_id=i,person_id=x['person_id'],name_ru=x['name_ru'],name_en=x['first_name']+' '+x['last_name'],
           name_method=x['name_method'],organization=org,position=x['position'],position_group=group(i),age=x['age'],
           state=state,contract_owner=w['contract_owner'],rights_owner=w['rights_club'],actual_team=w['actual_team'],loan_status=loan,
           nhl_market=w['free_agent_status'],outside_market_status=w['outside_market_status'],availability=w['availability'],registration_status=w['registration_status'],is_prospect=yn(i in prospects),
           gp_202526=gp if gp else '',overall=pot[i]['overall'],direct=direct,proxy=proxy,prior=total-obs,measurement_ok=yn(physical_ok),
           term_review=yn(year_issue),financial_status=doc.get('financial_status','') if org else '',cap_method=salary.get('cap_method',''),
           game_salary_usd=salary.get('game_salary_usd',''),game_net_cap_usd=salary.get('game_net_cap_usd',''),
           photo=yn(photos[i]),profile_ready=yn(eligible),document_ready=yn(ready),confirmed_registration=0,
           projected_group=w['estimated_group'],line='',slot='',as_of=DAY,auto_import=0)
        if org and (health or loan):add(i,org,'hold',loan or health)
        if outside:add(i,w['rights_club'] or w['last_played_club'],'hold','outside_contract')
        if review:add(i,org,'review',audit[i]['issue'])
        if org and year_issue:add(i,org,'review','term_unverified')
        if not org and w['free_agent_status']=='RFA':add(i,w['rights_club'],'hold','RFA_no_contract')
        if not org and not w['free_agent_status'] and not health and (i in d or gp>=30):
            add(i,doc.get('club') or w['last_played_club'],'review','unresolved_identity_or_club')
        if i in prospects:
            rights=w['rights_club']
            orgpros.append(dict(nhl_id=i,person_id=x['person_id'],draft_club=prospects[i]['draft_club'],draft_year=prospects[i]['draft_year'],
               organization=org,rights_club=rights,review_club=rights or prospects[i]['draft_club'],
               status='contract' if org else 'RFA' if rights else 'draft_reference_only',
               as_of=DAY,automatic_assignment=0))
    starts={x['nhl_id']:cash(x['starts']) for x in read('GoalieStats') if x['season']=='20252026' and x['game_type']=='2'}
    def score(i,slot):
        x=profile[i]; fit=pos.get((i,slot),-1)
        if slot=='C' and x['position']!='C' and fit<1:return None
        if fit==0:return None
        # The model assigns a side to a D only for this lineup. No handedness inference.
        use=cash(x['gp_202526']);reg=min(1.,use/(35 if slot=='G' else 60))
        role_score=0 if group(i)=='D' else (2 if fit==3 else 0 if fit>0 else -2)
        history=min(1.,cash(pot[i]['regular_gp'])/(60 if slot=='G' else 120))
        if slot=='G':return cash(x['overall'])+starts.get(i,0)*.16+history
        return cash(x['overall'])+reg*3+history*2+role_score
    def fullcount(ids):
        z=Counter(group(i) for i in ids)
        return int(z['G']>=2 and z['F']>=12 and z['D']>=6 and sum(p[i]['position']=='C' or pos.get((i,'C'),-1)>0 for i in ids)>=4)
    for c,club in clubs.items():
        pool=[i for i in p if r[i]['organization']==c]
        playing=[i for i in pool if profile[i]['profile_ready']]
        strict=[i for i in pool if profile[i]['document_ready']]
        orgnames=Counter(group(i) for i in pool); available=Counter(group(i) for i in playing)
        ages=[int(p[i]['age']) for i in pool if p[i]['age']]
        base=dict(reported_org=len(pool),age_sample=len(ages),mean_age_reported_org=round(mean(ages),2))
        club.update(base);assessment[c].update(**base,goalies=orgnames['G'],defense=orgnames['D'],forwards=orgnames['F'])
        assignments=[]
        for g,slots in [('F',{'C':4,'LW':4,'RW':4}),('D',{'LD':3,'RD':3}),('G',{'G':2})]:
            assignments+=allocate([i for i in playing if group(i)==g],slots,score)
        active=set(i for i,s in assignments)
        order=Counter();keeper=Counter()
        def lineup(i,slot,line,basis,grp):
            a=profile[i];r[i]['estimated_group']=grp
            a.update(projected_group=grp,slot=slot,line=line)
            lineups.append(dict(club=c,org_id=club['org_id'],slot=slot,line=line,nhl_id=i,person_id=p[i]['person_id'],
               name_ru=a['name_ru'],position=p[i]['position'],fit=pos.get((i,slot),''),basis=basis,overall=a['overall'],
               gp_202526=a['gp_202526'],document_ready=a['document_ready'],game_net_cap_usd=a['game_net_cap_usd'],
               cap_method=a['cap_method'],projection=1,as_of=DAY))
            if not a['document_ready']:
                reasons=multi([not a['measurement_ok'] and 'measurement_date',not d[i]['end_season'] and 'term_unknown',
                   d[i]['end_season'] and not d[i]['expiry_date'] and 'verify_term',not d[i]['cash_usd'] and 'cash_estimate',
                   a['cap_method']=='aav_proxy' and 'cap_proxy',d[i]['finance_review'],audit[i]['issue']])
                add(i,c,'lineup_review',reasons or 'term_or_financial_review')
        for i,slot in sorted(assignments,key=lambda pair:(-score(*pair),pair[0])):
            order[slot]+=1
            basis='listed' if pos[i,slot]>=1 else 'side_projection' if group(i)=='D' else 'wing_projection'
            keeper[basis]+=1
            lineup(i,slot,order[slot],basis,'regular')
        sunk=sum(cash(z['amount_usd']) for z in adj if z['season']==YEAR and z['club']==c)
        retained=sum(cash(z['retained_cap_usd']) for z in current.values() if z['retaining_club']==c)
        injured_cap=sum(cash(current[i]['game_net_cap_usd']) for i in pool if i in injuries)
        long_absence=sum(cash(current[i]['game_net_cap_usd']) for i in pool if r[i]['inactive_flag'])
        budget=cap-sunk-retained-injured_cap-sum(cash(current[i]['game_net_cap_usd']) for i in active)
        bench=[]
        # An expensive contract does not disappear when a player misses the game.
        # Reserve charge is a scenario only. There is no assumed league clearance.
        relief=1225000
        def residual(i):
            amt=cash(current[i]['game_net_cap_usd'])
            return amt if 'NMC' in d[i]['clauses'] else max(0,amt-relief)
        budget-=sum(residual(i) for i in pool if i not in active and not r[i]['assignment'] and not r[i]['inactive_flag'] and i not in injuries)
        for g in ('D','F','F'):
            options=[i for i in playing if i not in active and i not in bench and group(i)==g and cash(current[i]['game_net_cap_usd'])-residual(i)<=budget]
            if options:
                i=max(options,key=lambda j:(cash(pot[j]['overall'])+min(cash(r[j]['nhl_gp_202526']),60)*.15,j))
                budget-=cash(current[i]['game_net_cap_usd'])-residual(i)
                bench.append(i);lineup(i,'BENCH',len(bench),'reserve_projection','bench')
        if len(active)!=20:add('',c,'hold','missing_position')
        first=active|set(bench)
        aav=sum(cash(current[i]['game_net_cap_usd']) for i in first)
        reserve_cost=sum(residual(i) for i in pool if r[i]['estimated_group']=='reserve')
        for i in pool:
            if r[i]['estimated_group']=='reserve' and residual(i):add(i,c,'scenario','reserve_charge_check')
        load=aav+sunk+retained+injured_cap+reserve_cost
        assert budget==cap-load
        status='over' if load>cap else 'below' if load<floor else 'range'
        if status!='range':add('',c,'scenario','projected_cap_'+status)
        if status=='over':
            for old,slot in assignments:
                if 'NMC' in d[old]['clauses']:continue
                for new in playing:
                    if group(new)!=group(old) or new in first or score(new,slot) is None:continue
                    delta=cash(current[old]['game_net_cap_usd'])-residual(old)-cash(current[new]['game_net_cap_usd'])+residual(new)
                    if delta>=load-cap:
                        alternatives.append(dict(club=c,slot=slot,out_id=old,out_name=p[old]['name_ru'],in_id=new,in_name=p[new]['name_ru'],
                          saving_usd=delta,space_after_usd=cap-load+delta,selection_cost=round(score(old,slot)-score(new,slot),2),
                          review='conditional_on_waivers_and_clauses',apply_automatically=0,as_of=DAY))
        included=[x for x in salaries if x['club']==c]
        for yr in sorted({z['season'] for z in included}|{z['season'] for z in salaries if z['retaining_club']==c}|{z['season'] for z in adj if z['club']==c}):
            groupY=[z for z in included if z['season']==yr]
            ledger.append(dict(club=c,season=yr,contracts=len(groupY),game_full_nhl_cash_usd=sum(cash(x['game_salary_usd']) for x in groupY),
             game_net_cap_usd=sum(cash(x['game_net_cap_usd']) for x in groupY),
             outgoing_retention_usd=sum(cash(x['retained_cap_usd']) for x in salaries if x['season']==yr and x['retaining_club']==c),
             adjustments_usd=sum(cash(x['amount_usd']) for x in adj if x['season']==yr and x['club']==c),
             term_unknown_today=sum(profile[i]['term_review'] for i in pool),scope='all_listed_at_nhl_rate',currency='USD',as_of=DAY))
        summaries.append(dict(club=c,org_id=club['org_id'],name_ru=club['name_ru'],division=club['division'],arena=club['arena'],
          hockey_capacity=club['hockey_capacity'],head_coach=club['head_coach'],coach_id=coaches[c]['staff_id'],gm=club['gm'],
          staff_count=sum(x['club']==c and bool(x['staff_id']) for x in staff),organization_v1=sum(t['organization']==c for t in prior.values()),
          organization=len(pool),org_skaters=len(pool)-orgnames['G'],org_goalies=orgnames['G'],forwards=available['F'],defenders=available['D'],goalies=available['G'],
          centers=sum(p[i]['position']=='C' for i in playing),eligible=len(playing),document_ready=len(strict),projected_twenty=len(active),
          complete_20=yn(len(active)==20),complete_documented=fullcount(strict),bench=len(bench),
          reserve=sum(r[i]['estimated_group']=='reserve' for i in pool),unavailable=sum(r[i]['estimated_group'] in ('inactive','external') for i in pool),
          signed_prospects=sum(i in prospects for i in pool),rights_only=sum(x['rights_club']==c and not x['organization'] for x in r.values()),
          review_draft_only=sum(x['review_club']==c and x['status']=='draft_reference_only' for x in orgpros),
          wing_projections=keeper['wing_projection'],side_projections=keeper['side_projection'],strength=round(mean(cash(pot[i]['overall']) for i in active),2) if active else '',
          lineup_to_review=sum(not profile[i]['document_ready'] for i in first),
          cap_floor_usd=floor,planning_limit_usd=cap,lineup_net_cap_usd=aav,retained_usd=retained,other_cap_usd=sunk,reserve_cap_usd=reserve_cost,injured_cap_usd=injured_cap,long_absence_review_usd=long_absence,scenario_cap_usd=load,
          projected_space_usd=cap-load,cap_check=status,cap_estimates=sum(current[i]['review_required']=='1' for i in first),
          scenario_cash_usd=sum(cash(current[i]['game_salary_usd']) for i in first),currency='USD',as_of=DAY,auto_import=0))
    for n,rows in [('Roster',r.values()),('Prospects',prospects.values()),('MissingData',missing.values()),('OrganizationReview',audit.values()),
       ('ClubOverview',clubs.values()),('ClubAssessment',assessment.values()),('ImportProfiles',profile.values()),('OpeningClubs',summaries),
       ('OpeningLines',sorted(lineups,key=lambda x:(x['club'],x['slot']=='BENCH',x['line'],x['slot']))),('OpeningProspects',orgpros),
       ('OpeningObligations',ledger),('ImportBlockers',sorted(blockers,key=lambda x:(x['club'],x['severity'],x['nhl_id'])))]:
        write(n,rows)
    write('OpeningPlayers',[dict(x,person_id=p[i]['person_id'],shoots_catches=p[i]['shoots_catches'],
       height_cm=p[i]['height_cm'],weight_kg=p[i]['weight_kg'],birth_date=p[i]['birth_date'],jersey_last=p[i]['jersey_last'],
       contract_end_season=d[i]['end_season'],cash_usd=d[i]['cash_usd'],cap_hit_usd=d[i]['cap_hit_usd'],
       aav_usd=d[i]['aav_usd'],currency='USD') for i,x in profile.items() if x['profile_ready']])
    if alternatives:write('BudgetOptions',sorted(alternatives,key=lambda x:(x['club'],x['selection_cost'],-x['saving_usd'])))
    outside=[]
    with (LOCAL/'contracts/historical_player_seasons_2010_2027.csv').open(encoding='utf-8-sig',newline='') as f:
        for x in csv.DictReader(f):
            if x['player_id'] not in p:outside.append(dict(nhl_id=x['player_id'],name_en=x['player_name'],position=x['position'],
                source_url=x['nhlpa_url'],status='outside_v1_check_effective_date',auto_import=0))
    write('OutsideCohort',outside)
    checks=read('SampleChecks')
    for x in checks:
        i=x['nhl_id'];x.update(person_id=p[i]['person_id'],name=p[i]['name_ru'],organization=r[i]['organization'])
    write('SampleChecks',checks)
    write('ContractRules',[x for x in read('ContractRules') if x['rule']!='reserve_relief_scenario']+[dict(rule='reserve_relief_scenario',scope='planning',valid_from='',valid_through='',
          season=YEAR,value=1225000,unit='USD',reference='50.5',explanation_ru='Ориентир для резерва. Минимум НХЛ плюс 375 000 USD. Отправка на понижение и прохождение отказов не подтверждены.',
          source_url='https://puckpedia.com/salary-cap/minimum-nhl-salary-buried-cap-hit',published_at='',retrieved_at='2026-12-18')])
    v=read('Version')[0];v.update(version='G8.1.2-v2',base_sha=PIN,status='research_review_reserves24',automatic_import=0);write('Version',[v])
    print('Opening:',sum(x['complete_20'] for x in summaries),'complete teams;',sum(x['eligible'] for x in summaries),'eligible;',sum(x['document_ready'] for x in summaries),'documented.',flush=True)
