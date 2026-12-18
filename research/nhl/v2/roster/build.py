"""Reconcile summer events for existing identities. No post-cutoff transaction is replayed."""
import csv, json, os, re, sys, unicodedata
from collections import defaultdict, Counter
from pathlib import Path
src,dst=map(Path,sys.argv[1:3])
dst.mkdir(parents=True,exist_ok=True)
here=Path(__file__).resolve().parent
cache=here.parents[1]/'local'
day='2026-08-01'
year='20262027'
qo_url='https://www.nhl.com/news/qualifying-offers-extended-to-restricted-free-agents-2026'
fa_url='https://www.nhl.com/news/free-agency-signings-nhl-2026-27'
mirror='https://github.com/Meta-CTO/ducks-offseason-tracker/blob/673c86dcee8e471b042e47636055de2540c6b522/src/data/league/'
def load(n,folder=src,sep=';'):
    with (folder/(n+'.csv')).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f,delimiter=sep))
def save(n,rows):
    rows=list(rows)
    with (dst/(n+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,dict.fromkeys(k for r in rows for k in r),delimiter=';',lineterminator='\n')
        w.writeheader();w.writerows(rows)
def byid(rows,k='nhl_id'):
    m={x[k]:x for x in rows}
    assert len(m)==len(rows)
    return m
def norm(n):
    return re.sub('[^a-z]','',unicodedata.normalize('NFKD',n.lower().replace('ø','o').replace('ł','l')))
def other(n):return load(n,cache/'contracts',',')
p,r,d,rights=[byid(load(n)) for n in ('Players','Roster','Contracts','PlayerRights')]
a,h,b=[byid(other(n),'player_id') for n in ('all_contracts','historical_player_seasons_2010_2027','previous')]
aug={str(x[1]):x for x in json.loads((cache/'roster/aug.json').read_text(encoding='utf8'))}
clubs={x['name_en'].upper():x['club'] for x in load('Clubs')}
names=defaultdict(set)
for i,x in p.items():
    for s in [x['first_name']+' '+x['last_name'],*(pool.get(i,{}).get('player_name','') for pool in (d,a,h,b,rights))]:
        if s:names[norm(s)].add(i)
for name,i in {'Vincent Hinostroza':'8476994','Vinnie Hinostroza':'8476994','Nicolas Daws':'8482076','Daemen Hunt':'8482094','Alex Alexeyev':'8480863'}.items():
    if i in p and norm(name).endswith(norm(p[i]['last_name'])):names[norm(name)].add(i)
def lookup(s):
    z=names[norm(s)]
    return next(iter(z)) if len(z)==1 else None
def who(i):return p[i]['first_name']+' '+p[i]['last_name']
def season(s):
    return s[:4]+str(int(s[:4])+1) if s else ''
fa,qo={},{}
for full,g,name,result in json.loads((cache/'roster/rights.json').read_text(encoding='utf8')):
    i=lookup(name)
    if not i:continue
    if g=='QO':qo[i]=clubs[full]
    else:fa[i]=(clubs[full],g,result)
deals=byid(load('deals',here))
renewals=byid(load('continuity',here))
after=byid(load('late_checks',here))
after['8480291']=after['8480051']
after['8482785']=after['8480051']
for i,c in qo.items():
    if i not in fa and i in after:fa[i]=(c,'QO','renew')
history={}
for x in load('PlayerHistory'):
    i=x['nhl_id']
    if x['season']=='20252026' and x['last_game']>history.get(i,{}).get('last_game',''):
        history[i]=x
# A later disposition can refute the use of today's club. It cannot itself create membership.
moves=defaultdict(list); later=defaultdict(list)
for t in other('trade_assets_2015_2027'):
    i=t['player_id'] or lookup(t['player_name'])
    if i not in p or t['asset_type']!='player' or t['receiving_team'] not in clubs.values():continue
    if t['trade_date']>day:later[i].append(t);continue
    moves[i].append((t['trade_date'],t['from_team'],t['receiving_team'],'trade',t['trade_article_url'] or 'https://www.nhl.com/news/2026-27-nhl-trades'))
for i,t,old,new,link in [
 ('8481789','2026-02-27','SEA','NYR','rangers/news/rangers-claim-tye-kartye-off-waivers'),
 ('8482090','2026-02-07','TBL','STL','blues/news/blues-claim-finley-off-waivers'),
 ('8481133','2026-03-06','VGK','FLA','panthers/news/florida-panthers-claim-forward-cole-reinhardt-off-waivers')]:
    moves[i].append((t,old,new,'waiver','https://www.nhl.com/'+link))
for i in moves:moves[i].sort()
manual={
 '8481789':'NYR','8482090':'STL','8481133':'FLA','8481030':'WPG',
 '8478007':'CBJ','8483548':'CAR','8475311':'LAK','8476341':'LAK','8481611':'CAR',
 '8482137':'SJS','8477968':'SJS','8482982':'CBJ'}
references={
 '8481030':'jets/news/jets-acquire-defenceman-jack-st-ivany-from-the-pittsburgh-penguins-for-forward-david-gustafsson',
 '8478007':'bluejackets/news/columbus-blue-jackets-sign-g-elvis-merzlikins-to-five-year-extension-326246678',
 '8483548':'hurricanes/news/canes-sign-bussi-to-three-year-extension',
 '8475311':'kings/news/kings-acquire-kuemper-from-washington',
 '8476341':'kings/news/la-kings-sign-anton-forsberg',
 '8481611':'hurricanes/team/contract-tracker',
 '8482137':'sharks/news/sharks-acquire-goaltender-yaroslav-askarov-from-nashville',
 '8477968':'sharks/news/sharks-sign-goaltender-alex-nedeljkovic-to-a-two-year-contract-extension',
 '8482982':'bluejackets/news/blue-jackets-sign-goaltender-jet-greaves-to-three-year-contract'}
for i,c in manual.items():assert i in p and c in clubs.values()
# July UFA inferred from the NHL list and a dated later signing, never from mere absence.
early_ufa={'8476422':'hurricanes/news/topic/press-releases/canes-sign-reilly-to-one-year-two-way-contract',
 '8477369':'bluejackets/news/blue-jackets-sign-carson-soucy',
 '8473503':'news/new-york-rangers-sign-james-reimer-to-one-year-contract'}
inactive={'8473604':'retired','8471685':'retired','8476346':'historical_only','8474053':'step_away','8474565':'step_away','8476792':'injury_review','8473575':'injury_review'}
transactions=load('Transactions')
move_keys={(x['nhl_id'],x['event_date'],x['club'])for x in transactions}
for x in transactions:x['event_kind']='trade'
for i,seq in moves.items():
    for t,old,new,kind,link in seq:
        if (i,t,new) not in move_keys:
            transactions.append(dict(nhl_id=i,player_name=who(i),former_club=old,club=new,event_date=t,
               published_at=t if kind=='waiver' else '',retrieved_at='2026-12-18',source_url=link,confidence='medium',event_kind=kind))
            move_keys.add((i,t,new))
availability=byid(load('availability',here))
audit=[];events=[]
for i,row in r.items():
    before=row['organization']; pending=d.get(i,{}); contract=a.get(i,{}); past=b.get(i,{}); reg=h.get(i,{})
    fa_club,group,market=fa.get(i,('','',''))
    last=history.get(i,{})
    pa=reg.get('team',''); prior=past.get('team','')
    # Only use the delayed payroll to cross-check a pre-existing claim.
    check=pa
    for deal in sorted(later[i],key=lambda t:t['trade_date'],reverse=True):
        if check==deal['receiving_team']:check=deal['from_team']
    if i=='8482076':check='NJD'
    late=contract.get('signed_date','')>day or i in after
    reason='';org=before
    if before:reason='prior_document'
    ok26=contract.get('signed_date') and not late and contract['start_season']<='2026-27' and contract['end_season']>='2026-27'
    suffix=reg.get('nhlpa_url','')
    anchor=aug.get(i,[''])[0]
    stable=bool(prior and prior==check and not group and i not in qo and past['aav_usd']==reg.get('aav_usd') and reg.get('aav_usd') and not late)
    if i in manual:
        org=manual[i];reason='club_report'
        suffix='https://www.nhl.com/'+references[i] if i in references else moves[i][-1][-1]
    elif i in deals:
        org=deals[i]['club'];reason='club_signing' if i!='8476994' else 'dated_signing'
        assert org==pa
        suffix=deals[i]['url']
    elif not before and i not in rights and i not in ('8476346','8476422'):
        if pending and pending['club']==check and not late and pending['published_at']<=day:
            org=check;reason='announcement_and_payroll'
        elif ok26 and check and (check in (prior,anchor) or contract['signing_team']==check):
            org=check;reason='term_and_payroll'
        elif stable and (not anchor or anchor==check) and (float(reg['aav_usd'])!=850000 or int(p[i]['age'])<=23):
            org=check;reason='continuing_payroll'
            if i in renewals:
                clue=renewals[i]
                assert clue['club']==org and clue['published_at']<=day
                reason='supported_by_club' if 'nhl.com' in clue['source_url'] else 'supported_by_signing'
                suffix=clue['source_url']
    if org and not pending:
        pending=d[i]={k:'' for k in next(iter(d.values()))}
        pending.update(nhl_id=i,player_name=who(i),club=org,season=year,currency='USD',retrieved_at='2026-12-18',
           confidence='medium',source_url=reg['nhlpa_url'],financial_status='unknown',contract_type='unknown',flags='term_unverified')
        if i in renewals:
            pending.update(other_sources=renewals[i]['source_url'],other_publications=renewals[i]['published_at'])
        if ok26:
            pending.update(start_season=season(contract['start_season']),end_season=season(contract['end_season']),
               signing_club=contract['signing_team'],source_url=contract['source_url'] or reg['nhlpa_url'],flags='term_secondary')
        if i in deals:
            x=deals[i];end=int(x['years'])+2025
            pending.update(start_season=year,end_season=str(end)+str(end+1),contract_type=x['contract_type'],signing_club=org,
               published_at=x['published_at'],source_url=x['url'],one_way=x['one_way'],cap_hit_usd=x['cap_hit_usd'],
               flags='slide_unknown' if x['contract_type']=='ELC' else '',tiers='A' if x['url'].startswith('https://www.nhl.com/') else 'D')
    if org:
        assert org in clubs.values() and row['contract_status'] not in ('UFA','RFA'),(i,org)
        pending.update(club=org,organization_status='reported',status='reported')
        if pending['confidence']=='low':pending['confidence']='medium'
        row.update(organization=org,contract_status='signed_ELC' if row['contract_status']=='signed_ELC' else 'reported',
             evidence='OrganizationReview' if reason!='prior_document' else row['evidence'])
    if group or i in qo:
        events.append(dict(nhl_id=i,person_id=p[i]['person_id'],prior_club=fa_club or qo[i],qualifying_club=qo.get(i,''),
            qualifying_date='2026-06-29' if i in qo else '',free_agent_group=group,market_date='2026-07-01' if group and group!='QO' else '',
            outcome_org=org,source_url=fa_url if group and group!='QO' else qo_url,qo_url=qo_url if i in qo else '',retrieved_at='2026-12-18'))
    if not org and group:
        state='RFA' if group in ('2','QO') else 'UFA'
        # Keep NHL rights separate from an overseas contract or actual availability.
        reported=(market=='open' or late or i in early_ufa or (group=='2' and market=='other' and i not in h))
        old=rights.get(i,{})
        if old.get('status')=='reported':reported=True
        if not old or (reported and old['status']=='candidate'):
            if not old:old=rights[i]={k:'' for k in next(iter(rights.values()))}
            old.update(nhl_id=i,player_name=who(i),prior_club=fa_club,rights_status=state,
               rights_club=fa_club if state=='RFA' and reported else '',as_of=day,event_date='2026-07-01',published_at='2026-12-04',
               retrieved_at='2026-12-18',source_url=fa_url,confidence='medium' if reported else 'low',
               status='reported' if reported else 'candidate',qualifying_offer='1' if i in qo or group=='2' else ('0' if group=='NQ' else ''),
               qo_source_url=qo_url if i in qo else '',qo_published_at='2026-06-30' if i in qo else '')
            if i in after:
                old.update(secondary_url=after[i]['source_url'],secondary_published_at=after[i]['published_at'])
            if group=='QO':old.update(source_url=qo_url,published_at='2026-06-30',event_date='2026-06-29')
            if i in early_ufa:old['secondary_url']='https://www.nhl.com/'+early_ufa[i]
        if reported:
            row.update(contract_status=state,rights_club=old['rights_club'],evidence='PlayerRights')
    # A non-NHL player may still be restricted in the NHL. Free agency here
    # never confers permission to sign a second active professional contract.
    proof=availability.get(i,{})
    decision=proof.get('decision','')
    if decision=='retired':inactive[i]=decision
    if decision in ('termination','buyout'):
        assert not org and i not in rights and proof['published_at']<=day and i not in h
        old=rights[i]={k:'' for k in next(iter(rights.values()))}
        old.update(nhl_id=i,player_name=who(i),prior_club=last['club'],rights_status='UFA',as_of=day,
            event_date=proof['published_at'],published_at=proof['published_at'],retrieved_at='2026-12-18',
            source_url=proof['source_url'],confidence='medium',status='reported')
        row.update(contract_status='UFA',rights_club='',evidence='PlayerRights')
    if decision in ('foreign','late_only'):
        assert not org and i in rights and i not in h and (proof['published_at']>day)==(decision=='late_only')
        old=rights[i]
        if old['rights_status']=='UFA':
            old.update(status='reported',confidence='medium',secondary_url=proof['source_url'],secondary_published_at=proof['published_at'])
            row.update(contract_status='UFA',rights_club='',evidence='PlayerRights')
        if decision=='foreign':row['actual_team']=proof['actual_team']
    row.update(outside_contract=int(decision=='foreign'),outside_market_status='under_contract' if decision=='foreign' else
               'inactive' if i in inactive else 'requires_check',availability_reference=proof.get('source_url',''),
               availability_publication=proof.get('published_at',''),availability_evidence=decision)
    if i in rights and i in qo:
        rights[i].update(qualifying_offer='1',qo_source_url=qo_url,qo_published_at='2026-06-30')
    if i in rights and rights[i]['status']=='reported':assert not org
    if row['contract_status']=='candidate' and not org:row['review_required']='1'
    row.update(contract_owner=org,rights_club=org or row['rights_club'],rights_basis='active_spc' if org else ('qualifying_offer' if row['rights_club'] else ''),
        active_contract='1' if org else ('0' if row['contract_status'] in ('RFA','UFA') else ''),free_agent_status=row['contract_status'] if row['contract_status'] in ('UFA','RFA') else '',
        loan_status=row['assignment'],registration_status='review' if org else 'not_cleared',
        last_played_club=last.get('club',''),last_played_date=last.get('last_game',''),inactive_flag=inactive.get(i,''),
        organization_basis=reason,confidence='medium' if reason=='continuing_payroll' else pending.get('confidence','') if org else '')
    if org and not before: row.update(estimated_group='reserve',group_basis='preseason_projection',review_required='1')
    concern=''
    if i=='8476346':concern='historical_only'
    elif org and late:concern='exclude_later_agreement'
    elif org and check and check!=org:concern='different_payroll_team'
    elif not org and (pending or reg or anchor):concern='no_pre_cutoff_proof' if not late else 'late_signing_excluded'
    elif org and not pending.get('end_season'):concern='term_unverified'
    audit.append(dict(nhl_id=i,club_v1=before,organization=org,prior_team=last.get('club',''),prior_game=last.get('last_game',''),
        latest_move=moves[i][-1][0] if moves[i] else '',moved_to=moves[i][-1][2] if moves[i] else '',move_source=moves[i][-1][-1] if moves[i] else '',
        prior_compensation_club=prior,announcement_club=deals.get(i,{}).get('club',pending.get('club','')),
        decision=reason or row['contract_status'],document=pending.get('source_url',''),verification=suffix if org else '',reference_date=renewals.get(i,{}).get('published_at',''),
        payroll_url=reg.get('nhlpa_url','') if org else '',
        pa_match=int(bool(org and check==org)),archive_match=int(bool(org and anchor==org)),archive_url=mirror+anchor+'.json' if org and anchor==org else '',
        issue=concern,as_of=day,retrieved_at='2026-12-18'))
save('Contracts',sorted(d.values(),key=lambda x:x['nhl_id']))
save('Roster',r.values());save('PlayerRights',sorted(rights.values(),key=lambda x:x['nhl_id']))
save('OrganizationReview',audit);save('JulyMarket',events)
save('Transactions',sorted(transactions,key=lambda x:(x['event_date'],x['nhl_id'])))
print('Roster',Counter(x['decision'] for x in audit),'orgs',sum(bool(x['organization']) for x in audit),'issues',Counter(x['issue'] for x in audit))
