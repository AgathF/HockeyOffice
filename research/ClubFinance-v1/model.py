"""ClubFinance v1. Scenario engine. Money in millions of local ledger currency."""
from math import exp, log
from statistics import median
from collections import defaultdict
from datetime import date
CUT='2026-08-01'
SEASON='2026/27'
CA='NCGY NEDM NMTL NOTT NTOR NVAN NWPG'.split()
# Explicit fictional internal transfers (only the specified share of farm cost).
FARM={'V78':('K03',.72),'V80':('K05',.48),'V85':('K20',.70),'V88':('K12',.72),
      'V93':('K04',.65),'V96':('K00',.75),'V104':('K19',.55)}
CASES={
 'base':{},'bad':dict(form=-1,gate=.88,partner=.83),
 'playoffs':dict(form=.5,playoff=4),'wages':dict(wage=1.15),
 'attendance':dict(gate=.75),'cut':dict(cut=.25,delay=2,partner=.78),
 'price':dict(price=1.35),'no_retail':dict(partner=0,retail=0),
 'crisis':dict(form=-1,gate=.72,cut=.30,delay=2,partner=.45,wage=1.12),
 'fx':dict(cad=.85),'star':dict(star=1),'injury':dict(star=-1,injury=1)}
NAMES=dict(zip(CASES,['Базовый','Плохой сезон','Плей-офф','Зарплаты +15%','Спрос −25%','Сокращение и задержка','Билеты +35%','Без партнёров и мерча','Сочетание шоков','CAD −15%','Новая звезда','Травма лидера']))
def bound(a,x,b):return max(a,min(b,x))
def num(x):return float(x or 0)
def date_ok(d):
    try:return date.fromisoformat(d)<date.fromisoformat(CUT)
    except (ValueError,TypeError):return False
def demand(base,capacity,price=1,form=0,gate=1,star=0,derby=0,opponent=0,weekend=0,holiday=0,streak=0,
           competition=0,pop=1,metro=1,income=1,popularity=0,playoff=0,elasticity=.72):
    """Ratios to home baseline, centred binary/event scores. Capacity is a hard constraint."""
    if min(price,pop,metro,income,capacity)<=0:raise ValueError('positive denominators required')
    logp=log(price/income**.55)
    z=.12*log(pop)+.08*log(metro)+.17*log(income)+.12*form+.07*star+.14*derby+.07*opponent
    z+=.07*weekend+.05*holiday+.035*bound(-2,streak,2)-.08*competition+.10*popularity+.27*playoff
    return round(bound(0,base*gate*exp(z-elasticity*logp-1.10*max(0,logp)**2),capacity))
def split_loan(wage,parent_fraction=1.0,*,secondment=True):
    if secondment and parent_fraction!=1:raise ValueError('KHL secondment is paid by sending club')
    if not 0<=parent_fraction<=1 or wage<0:raise ValueError('loan')
    return wage*parent_fraction,wage*(1-parent_fraction)
def pool(hrr,first,later,need,weights):
    """Article 49 funding bridge, independent of the net-revenue baseline."""
    if len(weights)!=11 or min(hrr,first,later,need,*weights)<0 or not sum(weights):raise ValueError('pool')
    base=.06055*hrr
    target=min(need,base+.15*later)
    leaders=min(target,.50*base)
    post=.35*first+.50*later
    central=max(0,target-leaders-post)
    return dict(base=base,target=target,leaders=[leaders*w/sum(weights) for w in weights],post=post,
                central_per_club=central/32,excess=max(0,leaders+post-target))
def escrow(gross,rate):
    if not 0<=rate<=1:raise ValueError('escrow rate')
    return gross*(1-rate),gross*rate
def params(g,facts,prior,a):
    k=g['club_id']; L=k[0]; n=L=='N'; v=L=='V'; m=float(g['media'])/100
    def lookup(metric,year):
        return next((r for r in facts if r['metric']==metric and r['season']==year and r['eligible'] and r['amount'] is not None),None)
    cap=200 if k=='V88' else int(g['capacity'])
    venue=lookup('capacity','2025/26') if k in ('V86','V93','V94') else None
    if venue:cap=int(venue['amount'])
    hist=[r for y in ['2025/26','2024/25','2023/24'] if (r:=lookup('attendance_avg',y)) and (k!='K21' or y=='2025/26')]
    baseline=cap*float(g['demand_rc9'])
    if n:baseline=cap*(.70*.969+.30*m)
    if v:baseline*=.59
    if k=='V103':baseline=2430
    if hist:
        w=[.62,.26,.12][:len(hist)]
        h=sum(r['amount']*s for r,s in zip(hist,w))/sum(w) if n else hist[0]['amount']
        baseline=.86*h+.14*baseline
    if k=='K00' and hist:baseline=.83*hist[0]['amount']+.17*cap*float(g['demand_rc9'])
    baseline=bound(50,baseline,cap)
    trace=['RC9','CF1']+[r['source_id'] for r in hist]
    if n:trace+=['C33']
    if k=='V88':trace+=['C32','KHMFA']
    if venue:trace.append(venue['source_id'])
    if k=='V103':trace+=['C34']
    trace+=sorted(set(r['source_id'] for r in facts if r['eligible'] and r['metric'] in ('sponsor','partner','owner','player_payroll','regional_support','regional_grant','liquidity_event','season_budget','regional_support_plan','payroll','farm_allocation')))
    home={'K':34,'V':29,'N':42}[L]
    rights=int(g['rights_rc9']); share=1-float(g['operator_rc9'])/100
    price=float(g['price_rc9']); pay=prior.get(k,{})
    league=0;rev=op=None
    if n:
        r=lookup('revenue','2024/25');o=lookup('operating_income','2024/25')
        def million(r):
            assert r['currency']=='USD',r
            return r['amount']*{'million':1,'billion':1000,'USD':1e-6}[r['unit']]
        rev=million(r) if r else 175+300*(m-.72)
        op=million(o) if o else .10*rev
        trace+=['PAY','C04','C05','C06','C07']+[x['source_id'] for x in (r,o) if x]
        grade='A' if op/rev>=.20 and rev>=220 else 'B' if op/rev>=.10 else 'C' if op>=0 else 'D'
        # Historical spending is not the current wage bill. Avoid sorting solely by franchise valuation.
        price=round(bound(58,rev*1e6*.34/(home*baseline),215),1)
        core=0;partner=.143*rev;region=0;ext=bound(.045,.07+.22*op/rev,.15)
        wage=num(pay['cash']);cap_plan=num(pay['cap']);floor_base=num(pay['floor_base'])
        channel='commercial';reason='Оценка операционной маржи и рынка. '+('Доходы в CAD, ведомость в USD' if k in CA else 'Внутренний рынок USD')
        if not r:reason+=' • нет датированной выручки'
        budget=rev*1.10
    else:
        grade=a['grade'];channel=a['channel'];reason=a['reason']
        wage=num(a['wage_cash']);cap_plan=None if v else num(a['cap_plan']);floor_base=cap_plan
        core=num(a['core']);partner=num(a['other_sponsors']);region=core*num(a['regional_share']);ext=num(a['extension'])
        if v:
            price=round(120+240*m);trace+=['C09']
        else:
            p=lookup('league_payout','2024/25') if k!='K21' else None
            if p:assert p['unit']=='million' and p['currency']=='RUB',p
            league=.7*p['amount']+.3*87 if p else 87
            trace+=['C08','C19',p['source_id'] if p else 'C30']
            trace+=dict(K00=['C10','C11','C12','C18'],K01=['C14'],K02=['C15'],K03=['C16'],K12=['C17'],K20=['C13'],K06=['C20']).get(k,[])
        budget=core+partner+price*baseline*home/1e6+league
    if k=='NNYR':trace+=['C01']
    if not n and not v:trace+=['ATP2']
    sport=1-(int(g['rank'])-1)/{'K':22,'V':30,'N':32}[L]
    level='DCBA'.index(grade)
    risk=bound(.01,(.29,.17,.095,.045)[level]*(1.25-.35*m)*(.62 if n else 1),.40)
    # This score governs the terms, never the annual amount of an existing agreement.
    reserve=budget*(.060+.025*level+.025*m)
    extra=budget*ext
    support=FARM.get(k,('',0))[1]*core
    body=dict(club_id=k,league=g['league'],season=SEASON,currency='USD' if n else 'RUB',unit='million',name=g['name'],
       channel=channel,grade=grade,reason=reason,core=core,core_low=core*.75,core_high=core*1.25,region=region,
       parent=FARM.get(k,('',0))[0] or None,parent_transfer=support,external_core=core-region-support,
       partner=partner,league_payout=league,net_revenue_anchor=rev,operating_anchor=op,reference_budget=budget,
       opening_reserve=reserve,emergency_limit=extra,performance_limit=budget*(.01+.005*level) if not n else 0,
       cut_probability=risk,sport_weight=.30+.35*sport,commercial_weight=.70-.35*sport,ambition=sport,
       loss_tolerance=budget*(.015+.018*level),dismissal_risk=.035+.09*sport+.07*risk,
       max_growth=.025+.015*level+.02*m,terms='нет регулярного взноса' if n else 'квартал' if channel=='regional' else 'месяц',
       mandate='результат и лимит' if sport>.65 else 'ликвидность и развитие',wages=wage,cap_plan=cap_plan,
       floor_base=floor_base,cap_limit=104 if n else None if v else 950,cap_min=76.9 if n else None if v else 525,
       capacity=cap,home=home,price=price,crowd=round(baseline),hist_points=len(hist),arena_rights=rights,
       share=share,media=m,travel=float(g['travel'])/100,rent_game=float(g['rent_rc9']),
       elasticity=.62+.35*(1-m)+(.14 if v else 0),source_ids='|'.join(dict.fromkeys(trace)),confidence='low',status='scenario')
    return body
def gate(p,s):
    k=p['club_id']; L=k[0];v=L=='V';n=L=='N';home=p['home'];m=p['media']
    rate=s.get('price',1);regular=p['price']*rate
    attendance=demand(p['crowd'],p['capacity'],rate,s.get('form',0),s.get('gate',1),s.get('star',0),elasticity=p['elasticity'])
    seats=0 if k in ('K01','K20','K21') else int(attendance*(.48 if n else .11 if v else .24))
    ticket=regular*home/1e6
    factor=s.get('cad',1) if k in CA else 1
    rev=dict(single=(attendance-seats)*ticket*factor,passes=seats*ticket*.82*factor)
    post=s.get('playoff',0)
    visitors=demand(p['crowd'],p['capacity'],rate*1.23,s.get('form',0),s.get('gate',1),s.get('star',0),playoff=1,elasticity=p['elasticity'])
    po=visitors*regular*1.23*factor/1e6
    covered=post if k in ('K10','K11','K13','K16') else min(post,2) if k in ('K15','V82') else 0
    rev['playoff_gate']=po*(post if not n else .65*min(post,2)+.50*max(post-2,0))-min(visitors,seats)*regular*1.23*covered/1e6
    volume=(attendance*home+visitors*post)/1e6
    share=p['share']
    rev.update(premium=(rev['single']+rev['passes'])*(.18 if n else .025 if v else .085),
        food_net=volume*factor*(11 if n else 44 if v else 160)*(.50 if k=='NNYR' else share),
        merch=volume*factor*(13 if n else 65 if v else 125)*s.get('retail',1)*(1+.22*s.get('star',0)),
        parking_net=volume*factor*(3 if n else 7 if v else 24)*share)
    return attendance,rev,visitors
def ledger(p,s):
    k=p['club_id'];L=k[0];v=L=='V';n=L=='N';m=p['media'];home=p['home']
    crowd,I,_=gate(p,s)
    factor=s.get('cad',1) if k in CA else 1
    cut=s.get('cut',0);post=s.get('playoff',0)
    I.update(external=p['external_core']*(1-cut),region=p['region']*(1-cut),parent=p['parent_transfer'],
             partner=p['partner']*s.get('partner',1)*factor,league=p['league_payout'])
    I['performance']=p['performance_limit']*bound(0,s.get('form',0)*p['sport_weight']+(crowd/p['crowd']-1)*p['commercial_weight'],1)
    I['tenant']=6*34 if k=='K00' else 0
    I['events_net']=(65 if k=='K00' else 0 if v or n or p['arena_rights']>1 else 12*m)
    I['transfer_in']=s.get('sale',0);I['compensation']=s.get('compensation',0)
    wages=p['wages']*s.get('wage',1);payroll=p['wages']
    O=dict(players=wages,goods=I['merch']*.51)
    if n:
        ref=gate(p,{})[1];total=p['reference_budget']
        residual=total-sum(ref.values())-p['partner']
        assert residual>0
        # The following components partition the remainder. No second distribution on top of net revenues.
        I.update(national_net=residual*.51,local_media=residual*.32*factor,other_net=residual*.17*factor)
        costs=max(63,(p['net_revenue_anchor']-p['operating_anchor']-89)*1.045-ref['merch']*.51)
        weights=dict(coaches=9,admin=13,taxes=6,venue=15,training=4,travel=6,lodging=3,medical=3,insurance=4,
                     equipment=2,scouting=4,marketing=5,development=6,draft=1,game_day=10,operations=9)
        assert sum(weights.values())==100
        O.update({x:costs*z/100 for x,z in weights.items()})
        O['game_day']*=1+post/home
        O['travel']*=1+post/home
        capex=total*.017
    elif v:
        t=2.6 if k=='V100' else 1.4 if k in ('V97','V83','V93','V89','V105') else 1
        O.update(coaches=10+.05*payroll,admin=10+8*m,taxes=.17*(wages+20),venue=15+11*m,training=7+6*m,
                 travel=33*t,lodging=(6 if k=='V79' else 9*t),medical=5,insurance=.04*wages,equipment=9,
                 scouting=3,marketing=5*m,development=8*m,game_day=.41*(home+post),operations=14+9*m)
        capex=6+6*m
    else:
        O.update(coaches=45+.055*payroll,admin=38+41*m,taxes=.135*(wages+120),venue=p['rent_game']*(home+(0 if k=='K21' else post))+(285 if k=='K00' else 26+22*m),
              training=34+22*m,travel=104*p['travel']*(1+post/home)*(1.34 if k in ('K06','K07') else 1),
              lodging=19*p['travel'],medical=17+15*m,insurance=.045*wages,equipment=21,scouting=13+10*m,
              marketing=33*m,development=55+40*m,game_day=(home+post)*(1.45+.00012*p['capacity']),operations=46+26*m)
        capex=20+27*m
    O.update(affiliate=p['farm_out'],injury=s.get('injury',0)*payroll*.022,transfer_out=s.get('buy',0))
    if k=='K00':O['tenant_services']=34*2.35
    # Season plan, not an actual audited P&L. Discretionary purchases and debt are out of scope unless supplied.
    F=dict(capex=capex,interest=s.get('interest',0),principal=s.get('principal',0))
    return crowd,I,O,F
def schedule(p,s,I,O,F):
    # Aug..Jul, no duplicate June/July SC season, cash carried to next period.
    n=p['club_id'][0]=='N';h=p['home']
    games=([0,1,6,6,6,6,5,7,5,0,0,0] if n else [0,4,5,4,4,5,4,3,0,0,0,0] if h==29 else [0,5,5,5,5,5,5,4,0,0,0,0])
    assert sum(games)==h
    monthly=[defaultdict(float) for _ in range(12)]
    def post(cat,item,val,weights,delay=0):
        if not val:return
        z=sum(weights);assert z>0
        for i,w in enumerate(weights):
            if w:monthly[min(i+delay,11)][cat]+=val*w/z
    regular=list(range(11 if n else 10));quarter=[0,3,6,9];postseason=[8,9] if n else [7,8]
    def at(ids):return [int(i in ids) for i in range(12)]
    crowd,_,po_crowd=gate(p,s)
    visitors=[g*crowd+b*po_crowd*s.get('playoff',0)/2 for g,b in zip(games,at(postseason))]
    for key,v in I.items():
        w=at(range(12));delay=0
        if key in ['single','premium']:w=games
        if key in ['food_net','merch','parking_net']:w=visitors
        if key=='passes':w=at([0,1])
        if key in ['league','transfer_in','compensation']:w=at([1])
        if key in ['external','region']:
            w=at(quarter if p['terms']=='квартал' or key=='region' else regular);delay=s.get('delay',0)
        if key in ['parent','partner','national_net','local_media']:w=at(quarter)
        if key=='performance':w=at([9])
        if key=='tenant':w=[0,5,5,5,5,5,5,4,0,0,0,0]
        if key=='playoff_gate':w=at(postseason)
        post('income',key,v,w,delay)
    for key,v in O.items():
        w=at(range(12))
        if key=='players':w=at(regular)
        if key=='affiliate':w=at(quarter)
        if key in ['travel','lodging','game_day']:w=[g+b*s.get('playoff',0)/2 for g,b in zip(games,at(postseason))]
        if key=='goods':w=visitors
        if key=='transfer_out':w=at([0])
        if key=='venue' and p['club_id']=='K21':
            post('other',key,6*h,games);v-=6*h
        post('wages' if key=='players' else 'other',key,v,w)
    for key,v in F.items():post('financing',key,v,at([1,9] if key=='capex' else regular))
    return monthly
def simulate(p,s,state=None):
    """Pass the returned board state to simulate another season; no reset of debt or rescue rights."""
    state=state or {};cash=state.get('cash',p['opening_reserve']);arrears=state.get('arrears',0)
    trust=state.get('trust',80);years=state.get('bad_years',0)
    cash0=cash;arrears0=arrears;monthly=[]
    crowd,I,O,F=ledger(p,s)
    grant=0;raw=cash-arrears;minimum=raw
    remaining=max(0,min(p['emergency_limit'],p['emergency_limit']*1.5-sum(state.get('last_two',[]))))
    if years>=2 or trust<40 or s.get('buy',0)>0:remaining=0
    for i,r in enumerate(schedule(p,s,I,O,F)):
        opening=cash;old=arrears
        cash+=r['income']-r['other']-r['financing']
        due=r['wages']+old
        raw+=r['income']-r['other']-r['financing']-r['wages'];minimum=min(minimum,raw)
        # One board decision opens a bounded line. No rescue for elective buys or for investments in isolation.
        draw=min(remaining,max(0,due-cash),due) if due else 0
        if draw>0 and not grant:trust-=14
        cash+=draw;grant+=draw;remaining-=draw
        paid=min(due,max(0,cash));cash-=paid;arrears=due-paid
        month=f'{2026+(i>=5)}-{(7+i)%12+1:02}'
        monthly.append(dict(month=month,opening=opening,inflows=r['income'],operating_other=r['other'],capex_debt=r['financing'],
          wages_due=r['wages'],wages_paid=paid,arrears_start=old,emergency=draw,cash=cash,arrears=arrears,without_rescue=raw))
    op=sum(I.values())-I['external']-I['parent']-I['region']-I['performance']-sum(O.values())
    margin=sum(I.values())-sum(O.values());net=margin-sum(F.values())
    assert abs(net+grant-(cash-arrears-cash0+arrears0))<1e-6
    bad=net<-p['loss_tolerance'] or arrears>1e-6
    years=years+1 if bad else 0
    trust=bound(0,trust+(-13 if bad else 3)-int(7*p['sport_weight']*max(0,-s.get('form',0))),100)
    prob=bound(0,p['dismissal_risk']+.19*years+.18*(trust<40)+.11*(grant>0),1)
    action='dismissal_review' if years>=3 or trust<25 else 'freeze' if years>=2 or arrears>.001 else 'reduce' if bad or grant else 'normal'
    growth=p['max_growth']*max(0,min(1,net/p['reference_budget']*8)) if action=='normal' else 0
    charge=p['cap_plan']*s.get('wage',1) if p['cap_plan'] else None
    status='club_budget' if charge is None else 'over' if charge>p['cap_limit'] else 'under' if p['floor_base']*s.get('wage',1)<p['cap_min'] else 'in_range'
    summary=dict(attendance=crowd,revenue=sum(I.values()),expenses=sum(O.values()),operating_before_backing=op,
        after_backing=margin,capex_debt=sum(F.values()),net=net,minimum_without_rescue=minimum,emergency=grant,
        closing_cash=cash,peak_arrears=max(r['arrears'] for r in monthly),arrears=arrears,wages=O['players'],
        charge=charge,cap_check=status,trust=trust,decision=action,dismissal_risk=prob,growth_limit=growth,
        payroll_org=O['players']+O['coaches']+O['admin'],outflow=sum(O.values())+sum(F.values()))
    return summary,monthly,(I,O,F),dict(cash=cash,arrears=arrears,trust=trust,bad_years=years,last_two=(state.get('last_two',[])+[grant])[-2:])
