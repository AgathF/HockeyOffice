"""Build from compact, checked-in observations. No network or game needed."""
from pathlib import Path
import csv, json, os, re, sys, hashlib, subprocess
from collections import Counter,defaultdict
from statistics import mean,median
from model import CUT, SEASON, FARM, CASES, NAMES, date_ok, params, simulate, pool, escrow, split_loan, demand
HERE=Path(__file__).resolve().parent
os.chdir(HERE)
OUT=HERE/'outputs'/'clubfinance-v1'; OUT.mkdir(parents=True,exist_ok=True)
WORK=HERE/'local';WORK.mkdir(exist_ok=True)
def load(name):
    with open('inputs/'+name+'.csv',encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))
def norm(x):
    if x=='':return None
    if isinstance(x,float):return round(x,7)
    return x
def clean(row):return {k:norm(v) for k,v in row.items()}
def numeric(x):
    if not x:return None
    if re.fullmatch(r'-?\d+',x):return int(x)
    if re.fullmatch(r'-?[0-9]+\.[0-9]+',x):return float(x)
    return x
def convert(r):return {k:numeric(v) if k not in ('season','club_id','source_id','link_rc9','parent') else v for k,v in r.items()}
def dump(path,ob):
    path.write_text(json.dumps(ob,ensure_ascii=False,separators=(',',':'),allow_nan=False),encoding='utf8')
def outcsv(name,rows):
    with (OUT/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n');w.writeheader();w.writerows(rows)
def part(r):
    a=r['metric']
    if a=='payroll' and r['source_id'].startswith('KH'):return 'organization'
    if a.startswith('group_'):return 'related_group'
    if a in ('payroll','payroll_preseason','payroll_archive','payroll_july','salary_cap','salary_floor','league_payout','attendance_avg','ticket_price'):return 'team_or_league'
    if a.startswith('arena_') or a=='capacity':return 'venue'
    if a in ('valuation','valuation_crosscheck') or r['club_id'][0]=='N' and not a.startswith('sec_'):return 'franchise_or_contract'
    return 'entity_or_program'
def enrich():
    g=load('game');G={x['club_id']:x for x in g}
    assert len(G)==84
    sources={};facts=[];by=defaultdict(list)
    for name in ('context','khl','vhl','nhl','payout','gates','extra'):
        if '--draft' in sys.argv and not Path('inputs/'+name+'.csv').exists():continue
        for r in load(name+'_sources'):
            assert r['source_id'] not in sources and r['url'] and r['title'] and not None in r,r
            d=r['published']
            r['window']='before_cut' if date_ok(d) else 'later' if d else 'undated'
            r['registry']=name;sources[r['source_id']]=r
        for r in load(name):
            assert None not in r and r['club_id'] in G and r['source_id'] in sources,r
            src=sources[r['source_id']];k=r['club_id'];a=r['amount']
            a=float(a.replace(',','.').replace(' ','')) if a else None
            if r['status']=='unknown':assert a is None,r
            lo=hi=a if r['status']=='confirmed' else None
            if 'lower_bound' in r['metric']:lo,hi=a,None
            band=re.search(r'Класс\s+([−\d.,-]+)…([−\d.,-]+)',r['notes'])
            if band:lo,hi=[float(x.replace('−','-').replace(',','.')) for x in band.groups()]
            period=r['season']
            # No inferred publication date for dynamic sources. No season result at or beyond kickoff.
            ok=src['window']=='before_cut' and r['status']!='unknown' and not r['metric'].startswith('sec_')
            if r['metric'] in ('revenue','operating_income','attendance_avg','league_payout') and period>='2026/27':ok=False
            if name=='khl' and r['metric']=='payroll':r['metric']='organization_payroll'
            r.update(amount=a,low=lo,high=hi,league=G[k]['league'],name=G[k]['name'],period=period,scope=part(r),
                url=src['url'],published=src['published'],retrieved=src['checked'],window=src['window'],eligible=int(ok),
                method='missing' if r['status']=='unknown' else 'source_estimate' if r['status']=='estimate' else 'reported',
                registry=name)
            facts.append(r);by[k].append(r)
    return g,sources,facts,by
def main():
    g,S,X,B=enrich(); games={r['club_id']:r for r in g}
    P={x['club_id']:x for x in load('prior_pay')};A={x['club_id']:x for x in load('assumptions')}
    pars={k:params(r,B[k],P,A.get(k)) for k,r in games.items()}
    T=defaultdict(list)
    T['sources']=list(S.values());T['financial_history']=X
    for name in ('inventory','prior_links','rc9_clubs','rc9_months','rc9_ska','rc9_desk','prior_pay'):
        T[name]=[convert(r) for r in load(name)]
        if name.startswith('rc9'):
            for r in T[name]:
                if 'League' in r:r['league_payment']=r.pop('League')
    def key(r):return {a:r[a] for a in ('club_id','league','name','season','currency','unit')}
    def missing(k,metric):
        return dict(club_id=k,name=games[k]['name'],league=games[k]['league'],season=SEASON,metric=metric,
          value=None,amount=None,currency=None,unit=None,source_id=None,url=None,published=None,retrieved='2026-12-21',
          status='unknown',confidence='low',method='missing',window='undated',eligible=0,period=SEASON,registry='gap',scope='unknown',
          low=None,high=None,notes='Не установлено в указанном периметре')
    def item(p,metric,z,scope,method='scenario',unit='million',detail=None):
        low,high=sorted([.75*z,1.25*z]) if z is not None else (None,None)
        return dict(**key(p),metric=metric,amount=z,low=low,high=high,status='scenario',confidence='low',period=SEASON,
             scope=scope,method=method,source_id='CF1',inputs=p['source_ids'],url='model.py',published='2026-12-21',
             retrieved='2026-12-21',notes=detail)
    for k,p in pars.items():
        p['farm_out']=sum(d['parent_transfer'] for d in pars.values() if d['parent']==k)
        f=B[k];real=[r for r in f if r['status']!='unknown']
        def has(metrics):return [r for r in real if r['metric'] in metrics.split()]
        def label(metrics):
            rows=sorted((r for r in has(metrics) if r['eligible']),key=lambda r:(r['published'],r['season']),reverse=True)
            return ' • '.join(dict.fromkeys(r['value'] for r in rows if r['value'])) or None
        clubs=dict(convert(games[k]),currency=p['currency'],as_of=CUT,source_id='RC9',status='game_reference',
                   legal_reference=label('legal_entity'),owner_reference=label('owner'),sponsor_reference=label('sponsor'))
        T['clubs'].append(clubs)
        cov=dict(club_id=k,league=p['league'],name=p['name'],observations=len(real),confirmed=sum(r['status']=='confirmed' for r in f),
          estimates=sum(r['status']=='estimate' for r in f),dated_pre=sum(r['eligible'] for r in real),undated=sum(not r['published'] for r in real),
          later=sum(r['window']=='later' for r in real),sources=len(set(r['source_id'] for r in real)),
          historical_seasons=len({r['season'] for r in real if r['season'] in ('2023/24','2024/25','2025/26') and r['amount'] is not None and r['metric'] not in ('salary_cap','salary_floor')}),
          fiscal_years=len({r['season'] for r in real if r['season'] in ('2023','2024','2025') and r['amount'] is not None}))
        groups={'ownership':'legal_entity owner founder founders registry_id ownership_change ownership_approval related_organization previous_owner parent_stake_closing',
                'sponsors':'sponsor partner sponsor_income sponsor_change sponsor_component brand parent_sponsor parent_partner sports_partner',
                'attendance':'attendance_avg attendance_total ticket_price season_ticket ticket_resale',
                'arenas':'capacity arena_control arena_relationship arena_lease arena_operator arena_naming arena_rent'}
        for dest,keys in groups.items():
            selected=has(keys)
            if dest=='arenas':selected+=[r for r in real if r['metric'].startswith('arena_') and r not in selected]
            if dest=='attendance':selected+=[r for r in real if r['registry']=='gates' and r['metric']!='capacity' and r not in selected]
            T[dest]+=selected
            for metric in {'ownership':['owner','legal_entity'],'sponsors':['sponsor'],'attendance':['attendance_avg'],'arenas':['capacity']}[dest]:
                if not has(metric):T[dest].append(missing(k,metric))
            if dest=='arenas':
                ar=missing(k,'capacity_rc9')
                ar.update(value=games[k]['arena'],amount=int(games[k]['capacity']),unit='seats',source_id='RC9',url=S['RC9']['url'],
                    status='game_reference',scope='game',method='game_reference',notes='Вместимость RC9. Не подтверждение доступного инвентаря',registry='game')
                T[dest].append(ar)
        for group,metrics in dict(legal='legal_entity',owner='owner',sponsor='sponsor',affiliate='reserve_affiliate farm_allocation parent_club parent_scope parent_allocation sports_partner',
                partner='partner',regional='regional_support regional_plan regional_support_plan regional_grant',municipal='municipal_support',commercial='revenue',
                financial_result='net_income operating_income',gates='attendance_avg',payroll='payroll payroll_preseason payroll_july player_payroll',
                arena='arena_control arena_relationship arena_lease arena_operator arena_operator_scope',risk_event='liquidity_event debt_update wage_arrears funding_risk',ticket='ticket_price season_ticket_min ticket_min_price ticket_price_min').items():
            matches=has(metrics)
            cov[group]='dated' if any(r['eligible'] for r in matches) else 'review' if matches else 'missing'
        cov['gaps']=', '.join(x for x,v in cov.items() if v=='missing')
        T['coverage'].append(cov)
        for r in real:
            if r['amount'] is None:continue
            a=r['metric']
            if re.search('owner_contribution|funding|donations|contribution|support|grant|sponsor_lower_bound|parent_allocation|farm_allocation',a):
                T['funding'].append(r)
            elif re.search('^revenue$|sponsor_income|ticket_revenue|merch_revenue|league_payout|sales_receipts|retail_sales|^sec_.*revenue$',a):
                T['revenue'].append(r)
            elif re.search('payroll|expense|payments|cost_of_sales|^capex|^sec_.*cost|^travel_expense|^funds_used$',a):
                T['expenses'].append(r)
        for name in ['external_core','region','parent_transfer','partner','performance_limit','emergency_limit','opening_reserve','league_payout']:
            T['funding'].append(item(p,name,p[name],'scenario_limits'))
        for case,s in CASES.items():
            summary,monthly,(income,expenses,finance),_=simulate(p,s)
            common=dict(**key(p),scenario=case,caption=NAMES[case],status='scenario',source_id='CF1')
            fx=100 if p['currency']=='USD' else 1
            T['scenarios'].append(dict(**common,**summary,fx_rub_per_usd=100,
                display_rub_m=summary['net']*fx,revenue_rub_m=summary['revenue']*fx,outflow_rub_m=summary['outflow']*fx))
            T['monthly'] += [dict(**common,**r) for r in monthly]
            if case=='base':
                for table,d,scope in [('revenue',income,'operating_and_backing'),('expenses',expenses,'operating'),('expenses',finance,'capital_or_debt')]:
                    for metric,v in d.items():T[table].append(item(p,metric,v,scope))
                # All other commitments fixed. Thresholds, not additional receipts.
                floor=max(0,p['core']-summary['net'])
                trough=min(monthly,key=lambda r:r['without_rescue'])
                liquidity=max(0,p['opening_reserve']-summary['minimum_without_rescue'])
                T['thresholds'].append(dict(**key(p),core=p['core'],core_break_even=floor,
                    core_gap=max(0,floor-p['core']),core_cut_tolerated=max(0,summary['net']/p['core']) if p['core'] else None,
                    opening_reserve=p['opening_reserve'],minimum_reserve=liquidity,shortfall=max(0,liquidity-p['opening_reserve']),
                    trough_month=trough['month'] if liquidity else None,commercial_without_core=summary['net']-p['core'],
                    status='scenario',method='fixed_cost_and_sales',source_id='CF1'))
        u=None
        for season in range(1,4):
            q,_,_,u=simulate(p,CASES['crisis'],u)
            T['repeat_stress'].append(dict(**key(p),stress_year=season,**q))
        T['financial_parameters'].append(dict(**p,method='scenario',url='model.py',period=SEASON,published='2026-12-21',retrieved='2026-12-21'))
    # A matrix of actual historical coverage, without manufacturing balanced history.
    for k,p in pars.items():
        for year in range(2023,2026):
            season=f'{year}/{str(year+1)[-2:]}';records=[r for r in B[k] if r['season']==season and r['status']!='unknown']
            fiscal=[r for r in B[k] if r['season']==str(year) and r['status']!='unknown']
            T['history_windows'].append(dict(club_id=k,league=p['league'],season=season,calendar_year=year,
                season_metrics='|'.join(sorted(set(r['metric'] for r in records))) or None,
                calendar_metrics='|'.join(sorted(set(r['metric'] for r in fiscal))) or None,
                dated_count=sum(r['eligible'] for r in records+fiscal),observed_amounts=sum(r['amount'] is not None for r in records+fiscal)))
    for row in T['rc9_clubs']:
        k=row['club_id'];p=pars[k]
        if row['league']!=p['league']:continue
        sim=next(r for r in T['scenarios'] if r['club_id']==k and r['scenario']=='base')
        T['comparison'].append(dict(club_id=k,name=p['name'],league=p['league'],currency=p['currency'],mode=row['mode'],years=row['seasons'],
           rc9_core=row['Founder']+row['Region'],rc9_income=row['cash_in'],rc9_cost=row['expense_due'],rc9_net=row['flow_due'],
           missed=row['any_overdue_seasons'],late_end=row['overdue_seasons'],model_core=p['core'],model_income=sim['revenue'],
           model_cost=sim['outflow'],model_net=sim['net'],model_rescue=sim['emergency'],model_peak=sim['peak_arrears']))
    checks(T,pars,B)
    for k,g in games.items():
        start=params(g,[r for r in B[k] if r['eligible']],P,A.get(k))
        assert all(pars[k][field]==v for field,v in start.items()),k
        assert set(start['source_ids'].split('|'))<=set(S)
        assert all(S[a]['window']=='before_cut' or a in ('RC9','CF1','PAY') for a in start['source_ids'].split('|')),k
    for name,rows in T.items():
        T[name]=[clean(r) for r in rows];dump(WORK/(name+'.json'),T[name])
    for name in ['sources','coverage','comparison','financial_parameters','scenarios','history_windows','thresholds']:outcsv(name,T[name])
    dump(WORK/'index.json',list(T))
    print({name:len(rows) for name,rows in T.items()})
    for l in ['KHL','VHL','NHL']:
        for c in ('base','bad','cut','crisis'):
            a=[r for r in T['scenarios'] if r['league']==l and r['scenario']==c]
            print(l,c,'net median',round(median(r['net'] for r in a),1),'rescue',sum(r['emergency']>0 for r in a),'late',sum(r['peak_arrears']>0 for r in a))
    if '--draft' not in sys.argv:subprocess.run(['node','parquet.mjs'],check=True)
def checks(T,P,B):
    assert len(P)==84 and len(T['scenarios'])==84*len(CASES) and len(T['monthly'])==84*len(CASES)*12
    assert len(T['rc9_months'])==3168 and sum(r['seasons'] for r in T['rc9_clubs'])==4536
    for k,p in P.items():
        assert abs(p['external_core']+p['region']+p['parent_transfer']-p['core'])<1e-6
        assert p['parent_transfer']>=0 and p['external_core']>=0
        assert 0<p['crowd']<=p['capacity']
        assert all(r['published']<CUT and r['published'] for r in B[k] if r['eligible'])
        assert demand(p['crowd'],p['capacity'],1.35)<=p['crowd']
        assert sum(r['emergency'] for r in T['repeat_stress'] if r['club_id']==k)<=p['emergency_limit']*1.5+1e-6
        assert simulate(p,dict(buy=1e4))[0]['emergency']==0
    assert abs(sum(p['parent_transfer']-p['farm_out'] for p in P.values()))<1e-6
    assert split_loan(123)==(123,0) and sum(split_loan(123,.63,secondment=False))==123 and sum(escrow(100,.06))==100
    try:split_loan(100,.5)
    except ValueError:pass
    else:raise AssertionError('duplicate payroll risk')
    a=pool(6400,120,125,600,list(range(11)));assert abs(sum(a['leaders'])+a['post']+32*a['central_per_club']-a['target']-a['excess'])<1e-7
    for r in T['monthly']:
        assert abs(r['wages_due']+r['arrears_start']-r['wages_paid']-r['arrears'])<1e-6
        assert abs(r['opening']+r['inflows']+r['emergency']-r['wages_paid']-r['operating_other']-r['capex_debt']-r['cash'])<1e-6
    for r in T['scenarios']:
        p=P[r['club_id']]
        assert abs(r['display_rub_m']-r['revenue_rub_m']+r['outflow_rub_m'])<1e-6
        assert r['emergency']<=p['emergency_limit']+1e-7
        if r['charge'] and r['charge']>p['cap_limit']:assert r['cap_check']=='over'
    for r in T['thresholds']:
        p=P[r['club_id']]
        zero=dict(p,opening_reserve=r['minimum_reserve'])
        q=simulate(zero,{})[0]
        assert q['emergency']<1e-6 and q['peak_arrears']<1e-6
        assert r['core_break_even']>=0 and q['net']-p['core']+r['core_break_even']>=-1e-6
if __name__=='__main__':main()
