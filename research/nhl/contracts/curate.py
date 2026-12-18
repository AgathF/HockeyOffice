"""Reconcile the optional raw checkpoint with the reviewed G8.1 evidence.
Writes comparison CSVs only into cache/, preserving the published inputs.
"""
from extract import CACHE, CUTOFF, ROOT, SEASON, csv, json, identity, news, re, rows, text, Counter
from collections import defaultdict
data=json.loads((CACHE/'checkpoint.json').read_text(encoding='utf-8'))
dd=[d for d in data['deals'] if (d['start_season'] or 'X')<=SEASON<=(d['end_season'] or '') and d['contract_type']!='PTO']
history=[h for h in rows('seasons','player_seasons') if '2016'<=h['season']<'2026']
players={r['player_id']:(r['full_name'],None) for r in rows('players','players')}
people=identity.PlayerIndex(players,history,SEASON)
last=defaultdict(set)
for h in history:
    if h['season']=='2025-26':last[h['player_id']].add(h['team'])
def norm(n):return text.alias_key(n)
aliases={'Nicholas Robertson':'Nick Robertson','Philip Tomasino':'Philip Tomasino','Nick Perbix':'Nick Perbix','Alex Ovechkin':'Alex Ovechkin','Jack St. Ivany':'John St. Ivany','Zachary L\'Heureux':"Zachary L'Heureux",'JJ Peterka':'JJ Peterka','Jacob Middleton':'Jake Middleton'}
def identify(name,club,date):
    p=people.resolve(name,club,date)
    if not p.player_id and name in aliases:p=people.resolve(aliases[name],club,date)
    return p.player_id
trades=defaultdict(list)
v=json.loads((ROOT/'corrections.json').read_text(encoding='utf-8'))
ft=set(v['free_crosscheck_ids'])
for tr in csv.DictReader(open(ROOT/'transfers.csv',encoding='utf-8-sig')):
    assert tr['event_date']<=CUTOFF
    pid=int(tr['nhl_id'])
    trades[pid].append(dict(date=tr['event_date'],club=tr['club'],former=tr['former_club'],source=tr['source_url']))
for tr in trades.values():tr.sort(key=lambda t:t['date'])
drop={'8475171|ARI|2018-07','8476792|BOS|2020-10','8481528|BUF|2023-04','8480796|WSH|2023-07','8481711|ARI|2023-07','8481533|ANA|2023-10','8483460|STL|2024-07','8478882|CAR|2025-07','8478483|TOR|2025-07','8479550|VGK|2026-03','8477949|BUF|2026-06','8476967|BUF|2026-06','8480849|PHI|2026-07','8484258|COL|2026-07','8477950|NYR|2026-06','8477960|LAK|2026-05','8480807|BUF|2023-04','8482679|CGY|2025-09','8482726|BUF|2024-07'}
drop_names={'Jeff Skinner','Jonathan Drouin','David Kampf','Patrik Laine','Logan Couture'}
fixids={'Sacha Boisvert':8484793,'Anton Silayev':8484987,'Brady Tkachukl':8480801,'Conner Hellebuyck':8476945}
profiles={norm(name):(int(pid),link) for name,pid,link in v['profiles']}
profiles.pop(norm('Lane Pederson'))
profiles[norm('John St. Ivany')]=profiles[norm('Jack St. Ivany')]
draftees={int(r['nhl_id']):r for ff in ['archive','picks'] for r in csv.DictReader(open(ROOT.parent/'draft'/(ff+'.csv'),encoding='utf-8-sig')) if r['nhl_id']}
dn=defaultdict(list)
for r in draftees.values():dn[norm(r['first_name']+' '+r['last_name'])].append(r)
def fix(d):
    if d['contract_key'] in drop or (d['team']=='FLA' and d['signed_at']=='2024-07-01' and '2024-nhl-free-agency-buzz' in d['source_urls'][0]) or d['player_name'] in drop_names:
        return
    pid=fixids.get(d['player_name'],d['player_id'])
    if not pid and norm(d['player_name']) in profiles:
        pid,link=profiles[norm(d['player_name'])]
        d['profile_link']=link
    if not pid and len(dn[norm(d['player_name'])])==1:
        draft=dn[norm(d['player_name'])][0]
        if draft['club']==d['team'] and (not d['positions'] or any(identity.position_group(v)==identity.position_group(draft['position']) for v in d['positions'])) and draft['event_date']<=d['signed_at']:
            pid=int(draft['nhl_id'])
    if not pid:return
    d['player_id']=pid
    d['history']=last[pid]
    ts=[t for t in trades.get(pid,[]) if t['date']>=d['signed_at']]
    d['trade']=ts[-1] if ts else None
    d['updated']=d['trade']['club'] if ts else ('UTA' if d['team'] in ('ARI',None) else d['team'])
    return d
selected=[d for d in dd if fix(d)]
FOLDER='ANA ducks BOS bruins BUF sabres CAR hurricanes CBJ bluejackets CGY flames CHI blackhawks COL avalanche DAL stars DET redwings EDM oilers FLA panthers LAK kings MIN wild MTL canadiens NJD devils NSH predators NYI islanders NYR rangers OTT senators PHI flyers PIT penguins SEA kraken SJS sharks STL blues TBL lightning TOR mapleleafs UTA utah VAN canucks VGK goldenknights WPG jets WSH capitals'.split()
teams=dict(zip(FOLDER[::2],FOLDER[1::2]))
slug={s.url:teams[s.author_tag[:3].upper()] for s in news() if s.author_tag and s.author_tag[:3].upper() in teams}
def url(s):
    if s in slug:return s.replace('nhl.com/news/',f'nhl.com/{slug[s]}/news/')
    return s
def y(i):return str(i)+str(i+1)
def write(filename,rows):
    with (CACHE/filename).open('w',newline='',encoding='utf-8') as file:
        w=csv.DictWriter(file,list(rows[0]),lineterminator='\n')
        w.writeheader();w.writerows(rows)
def normalized(x):return None if x is None else int(bool(x))
def source_trade(t):return t['source']
asof='2026-12-18'
cash={r['contract_key']:r for r in data['years'] if r['season']==SEASON}
conditions=defaultdict(set)
for c in data['conditions']:
    if (c['season_from'] or 'X')<=SEASON<=(c['season_to'] or ''):
        conditions[c['contract_key']].add(c['kind'])
book={}
ignore={'Michael McLeod','Teemu Pulkkinen','Erik Brannstrom'}
for d in selected:
    if d['player_name'] in ignore:continue
    pid=d['player_id']
    profile=people.people.get(pid)
    name=profile.name if profile else d['player_name']
    raw=d['contract_key']
    season=cash.get(raw,{})
    flags=d['flags']
    club=d['updated']
    first=int(d['start_season'][:4]);end=int(d['end_season'][:4])
    if name in ['Tomas Hertl','Hampus Lindholm','Jesperi Kotkaniemi','Mattias Samuelsson','Dylan Cozens','Jonathan Huberdeau','Bo Horvat','Frederick Gaudreau','Tom Wilson']:
        expected={'Tomas Hertl':2022,'Hampus Lindholm':2022,'Jesperi Kotkaniemi':2022,'Mattias Samuelsson':2023,'Dylan Cozens':2023,'Jonathan Huberdeau':2023,'Bo Horvat':2023,'Frederick Gaudreau':2023,'Tom Wilson':2024}[name]
        end+=expected-first;first=expected
    t=d['trade']
    extras=[url(x) for x in d['source_urls']]
    if t:extras.append(source_trade(t))
    if d.get('profile_link'):extras.append(d['profile_link'])
    if str(pid) in v['extras']:
        club,link=v['extras'][str(pid)];extras.append(link)
    signing=d['team'] or ''
    risk=[]
    linked=bool(d['direct'] or (d['history'] and (signing in d['history'] or t)) or (pid in ft and d['positions']) or (profile and profile.position and any(identity.position_group(pos)==profile.position for pos in d['positions'])))
    if d.get('profile_link') and 'A' in d['tiers'] and d['player_name']!='Tomas Cibulka':linked=True
    if pid in draftees and norm(name)==norm(draftees[pid]['first_name']+' '+draftees[pid]['last_name']) and draftees[pid]['club']==signing and draftees[pid]['event_date']<=d['signed_at']:
        linked=True
        risk.append('draft_check')
    if not linked:risk.append('id_review')
    if not signing:risk.append('signing_club')
    if d['conflicts']:risk.append('disputed')
    if re.search('suspicious|mismatch|ambig|ruled_out',flags):risk.append('check_amount_or_term')
    if d['tiers'] in ('C','D'):risk.append('single_wire_or_post')
    if d['history'] and club not in d['history'] and d['signed_at']<'2026-05-01' and not (t and t['date']>='2026-04-01'):risk.append('club_review')
    if d['contract_type']=='ELC':risk.append('slide_unknown')
    if any(f in flags for f in ('start_season_assumed','derived:span_from_signing_date','derived:start_next_season')):risk.append('span_inferred')
    if name in ['Torey Krug','Pierre Engvall','Juha Jaaska','Colten Ellis','Jacob Bryson','Filip Ruzicka']:risk.append('review')
    if name in ['Carter Hart','Juuso Välimäki'] and not linked:risk.append('review')
    if name in ['Anton Silaev','Sacha Boisvert']:risk.append('corrected_id')
    aav=d['aav_usd'];cap=d['cap_hit_usd']
    if d['contract_type']=='ELC' and aav and aav>1100000:aav=None
    if aav and cap and abs(aav-cap)>5000:aav=None
    if 'salary_from_cap_hit' in flags or 'derived:aav_from_nhl_salary' in flags:aav=None
    if 'cap_hit_unlabeled' in flags:risk.append('cap_inferred')
    def money(k):return season.get(k+'_usd')
    base=money('base_salary');sb=money('signing_bonus');pb=money('performance_bonus');total=money('total_salary');minor=money('minors_salary')
    if minor and minor>1000000:minor=None;risk.append('minor_outlier')
    if 'suspicious_amount' in flags or 'salary_from_cap_hit' in flags or 'season_sum_mismatch' in flags:
        base=sb=pb=total=minor=None
    if aav and aav>20800000:aav=None;risk.append('aav_outlier')
    if total is not None and (base is None or sb is None or total!=base+sb):total=None
    if d['contract_type']=='ELC' and base and base>1100000:base=sb=pb=total=None
    if total and total>20800000:base=sb=pb=total=None

    if (aav and aav<850000) or (base and base<850000) or (cap and cap<850000):risk.append('minimum_review')
    if not d['contract_type'] or not d['term_years']:risk.append('term_review')
    if d['contract_type']=='ELC' and aav and cap and aav!=cap:aav=None
    status='candidate' if (not linked or any(f in risk for f in ['review','single_wire_or_post','club_review','signing_club','term_review','check_amount_or_term','disputed'])) else 'reported'
    confidence='low' if status=='candidate' else 'high' if d['best_tier']=='A' and d['n_sources']>1 and 'span_inferred' not in risk else 'medium'
    day=d['signed_at'] if d['signing_date_stated'] else ''
    book[pid]=dict(nhl_id=pid,player_name=name,club=club,signing_club=signing,contract_type=d['contract_type'],start_season=y(first),end_season=y(end),season='20262027',currency='USD',aav_usd=aav,cap_hit_usd=cap,cash_usd=total,base_usd=base,signing_bonus_usd=sb,performance_bonus_usd=pb,minor_salary_usd=minor,one_way=normalized(season.get('one_way') if season.get('one_way') is not None else d['one_way']),clauses='|'.join(sorted(conditions[raw])),expiry_status=d['expiry_status'],status=status,confidence=confidence,flags='|'.join(risk),tiers=d['tiers'],event_date=day,published_at=d['dates'][0],retrieved_at=asof,source_url=extras[0],other_sources='|'.join(dict.fromkeys(extras[1:])),other_publications='|'.join(d['dates'][1:]))
for x in v['supp']:
    pid=identify(x['name'],x['signing_club'],x['published_at']) or {'Elias Pettersson':8480012}[x['name']]
    tr=[t for t in trades.get(pid,[]) if t['date']>=x['published_at']]
    club=tr[-1]['club'] if tr else ('UTA' if x['signing_club']=='ARI' else x['signing_club'])
    links=[x['extra_url']] if x['extra_url'] else []
    if tr and source_trade(tr[-1]) not in links:links.append(source_trade(tr[-1]))
    if str(pid) in v['extras']:
        club,link=v['extras'][str(pid)]
        if link not in links+[x['source_url']]:links.append(link)
    first=x['first'];elc=x['name']=='Matvei Michkov'
    book[pid]=dict(nhl_id=pid,player_name=people.people[pid].name,club=club,signing_club=x['signing_club'],contract_type='ELC' if elc else 'SPC',start_season=y(first),end_season=y(first+x['term']-1),season='20262027',currency='USD',aav_usd=x['aav'],cap_hit_usd=x['cap'],cash_usd=x.get('cash'),base_usd=None,signing_bonus_usd=None,performance_bonus_usd=None,minor_salary_usd=None,one_way=0 if elc else None,clauses='',expiry_status='RFA' if elc else '',status='reported',confidence='high',flags='manual',tiers='B' if 'nhl.com/news/' in x['source_url'] else 'A',event_date={'Chris Kreider':'2020-02-24','Matvei Michkov':'2024-07-01'}.get(x['name'],''),published_at=x['published_at'],retrieved_at=asof,source_url=x['source_url'],other_sources='|'.join(links),other_publications='')
def sort(r):return r['club'],r['nhl_id']
ivanov=book[8483738]
ivanov.update(source_url='https://www.nhl.com/bluejackets/news/blue-jackets-sign-goaltender-sergei-ivanov-to-entry-level-contract',
              published_at='2026-07-08',other_publications=ivanov['published_at'],other_sources=ivanov['source_url'],
              status='reported',confidence='high',flags='manual|KHL_expected',tiers='AD')
book[8484410]['flags']='KHL_loan'

book[8478483]['signing_club']='TOR'
book[8477949]['signing_club']='BUF'
for pid in (8478483,8477949):
    book[pid]['flags']+='|sign_and_trade'
for d in book.values():
    if d['player_name']=='Sergei Bobrovsky':d['aav_usd']=None
    if d['player_name']=='Matyas Melovsky':d['flags']+='|corrected_id'
    if d['player_name']=='David Jiricek':d['flags']+='|id_review';d.update(status='candidate',confidence='low')
    if d['player_name']=='Vadim Moroz':d.update(published_at='2026-07-01')
    if 'minimum_review' in d['flags']:d.update(status='candidate',confidence='low')
    d['flags']=d['flags'].strip('|')
for r in csv.DictReader(open(ROOT.parent/'draft'/'signings.csv',encoding='utf-8-sig')):
    if r['year']!='2026' or not r['nhl_id']:continue
    pid=int(r['nhl_id'])
    d=book[pid]
    assert d['club']==r['club']
    if d['source_url']!=r['source_url']:
        d['other_sources']='|'.join(filter(None,[d['source_url'],d['other_sources']]))
        d['other_publications']='|'.join(filter(None,[d['published_at'],d['other_publications']]))
    d.update(contract_type='ELC',status='reported',confidence='high',flags='draft_check|slide_unknown',tiers='A'+d['tiers'].replace('A',''),
             source_url=r['source_url'],published_at=r['published_at'],event_date=r['event_date'])
    for k,j in [('aav_usd','reported_nhl_aav_usd'),('base_usd','base_nhl_2026_usd'),('minor_salary_usd','ahl_pay_usd')]:
        if r[j]:d[k]=int(r[j])
book[8484154].update(start_season='20262027',end_season='20282029',status='reported',confidence='high',flags='manual|draft_check',event_date='2026-03-30')
for d in book.values():
    if d['contract_type']=='ELC' and d['published_at']>='2026-02-01' and d['start_season']=='20252026' and d['nhl_id'] not in last:
        d.update(status='candidate',confidence='low',flags=d['flags']+'|term_review')
        for field in ('cash_usd','base_usd','signing_bonus_usd','performance_bonus_usd','minor_salary_usd'):d[field]=None
for r in csv.DictReader(open(ROOT.parent/'draft'/'archive_signings.csv',encoding='utf-8-sig')):
    if not r['nhl_id']:continue
    pid=int(r['nhl_id'])
    if pid in book and book[pid]['contract_type']!='ELC':continue
    if pid not in book:
        if r['event_date']<'2024-07-01' or r['years']!='3':continue
        prospect=draftees[pid]
        club=r['club'];first=int(r['event_date'][:4])-int(r['event_date'][5:7]<'07')
        links=''
        for t in trades.get(pid,[]):
            if t['date']>=r['event_date']:club=t['club'];links=source_trade(t)
        d={k:None for k in next(iter(book.values()))}
        d.update(nhl_id=pid,player_name=prospect['first_name']+' '+prospect['last_name'],club=club,signing_club=r['club'],
                 start_season=y(first),end_season=y(first+2),season='20262027',currency='USD',contract_type='ELC',status='candidate',confidence='low',
                 source_url=r['source_url'],other_sources=links,other_publications='',published_at=r['published_at'],retrieved_at=asof,
                 flags='draft_check|slide_unknown|span_inferred',tiers='A')
        book[pid]=d
    d=book[pid]
    if abs(int(d['start_season'][:4])-int(r['event_date'][:4]))>1:continue
    if d['signing_club'] and r['club']!=d['signing_club']:continue
    d['signing_club']=r['club']
    if d['source_url']!=r['source_url']:
        d['other_sources']='|'.join(filter(None,[d['source_url'],d['other_sources']]))
        d['other_publications']='|'.join(filter(None,[d['published_at'],d['other_publications']]))
    d.update(source_url=r['source_url'],published_at=r['published_at'],event_date=r['event_date'],tiers='A'+d['tiers'].replace('A',''))
    if r['reported_nhl_aav_usd']:d['aav_usd']=int(r['reported_nhl_aav_usd'])
    if r['reported_cap_hit_usd']:d['cap_hit_usd']=int(r['reported_cap_hit_usd'])
    if d['status']=='candidate' and 'term_review' not in d['flags']:
        d.update(flags='draft_check|slide_unknown|span_inferred',status='reported',confidence='medium')
for pid in (8475784,8477494,8479339,8479415,8475800):
    assert pid not in book
source_by_id={d['player_id']:d for d in selected if d['player_name'] not in ignore}
def cite(pid,source_path,pub,signing=None):
    d=book[pid]
    new='https://www.nhl.com/'+source_path
    if d['source_url']!=new:
        links=d['other_sources'].split('|') if d['other_sources'] else []
        if new not in links:
            d['other_sources']='|'.join(links+[new])
            d['other_publications']='|'.join(filter(None,[d['other_publications'],pub]))
    if signing:d['event_date']=signing
cite(8471214,'news/alex-ovechkin-to-return-for-2026-2027-season','2026-07-02','2026-07-02')
cite(8471215,'penguins/news/penguins-re-sign-forward-evgeni-malkin-to-a-one-year-contract','2026-05-26','2026-05-26')
cite(8475683,'mapleleafs/news/maple-leafs-sign-goaltender-sergei-bobrovsky','2026-07-01','2026-07-01')
cite(8476881,'sharks/news/tomas-hertl-agrees-to-terms-on-eight-year-extension-with-sharks-331909556','2022-03-16')
cite(8476914,'news/topic/trade-coverage/joonas-korpisalo-traded-to-new-york-rangers-by-boston-bruins','2026-07-01','2023-07-01')
cite(8475172,'flames/news/flames-sign-nazem-kadri-335310996','2022-08-18','2022-08-18')
cite(8477495,'news/seth-jones-traded-to-florida-panthers-by-chicago-blackhawks','2025-03-03','2021-07-28')
cite(8474578,'news/erik-karlsson-traded-to-pittsburgh-in-3-team-trade-345528364','2023-08-06','2019-06-17')
book[8471214].update(aav_usd=4250000,flags='manual|aav_resolved|performance_conditional')
book[8471215].update(aav_usd=5500000,flags='manual|aav_resolved|performance_conditional')
book[8475683].update(source_url='https://www.nhl.com/mapleleafs/news/maple-leafs-sign-goaltender-sergei-bobrovsky',published_at='2026-07-01',other_sources='https://www.nhl.com/news/sergei-bobrovsky-signs-three-year-contract-with-toronto-maple-leafs|https://bsky.app/profile/puckpedia.com/post/3mpmwpws7wc26',other_publications='2026-07-03|2026-07-02',flags='manual|disputed')
book[8475172].update(source_url='https://www.nhl.com/flames/news/flames-sign-nazem-kadri-335310996',published_at='2022-08-18',other_sources='https://www.nhl.com/news/nazem-kadri-traded-to-colorado-avalanche-by-calgary-flames|https://www.nhl.com/news/2025-26-nhl-trades',other_publications='2026-03-06',flags='manual')
book[8476881].update(source_url='https://www.nhl.com/sharks/news/tomas-hertl-agrees-to-eight-year-contract-with-san-jose-sharks-331818886',flags='manual')
book[8476914].update(source_url='https://www.nhl.com/senators/news/ottawa-senators-sign-joonas-korpisalo-to-5-year-contract-344850288',flags='manual')
for pid in (8471214,8471215,8475683,8475172,8476881,8476914):
    d=book[pid]
    d.update(status='reported',confidence='high',tiers='A'+d['tiers'].replace('A',''))
# Fresh checks by club or NHL.com resolve the organization even if the cash split remains uncertain.
for pid,pub,date,src in [
    (8476461,'2021-08-26','','https://www.nhl.com/flyers/news/flyers-sign-sean-couturier-to-eight-year-contract-extension-326026982'),
    (8480830,'2021-08-26','','https://www.nhl.com/hurricanes/news/canes-agree-to-terms-with-andrei-svechnikov-326025730'),
    (8479325,'2021-10-15','','https://www.nhl.com/bruins/news/bruins-sign-charlie-mcavoy-to-8-year-contract-extension-326871132'),
    (8476853,'2021-10-29','','https://www.nhl.com/mapleleafs/news/maple-leafs-sign-morgan-rielly-to-eight-year-contract-extension-327362052'),
    (8476456,'2022-08-05','2022-08-04','https://www.nhl.com/news/flames-huberdeau-signs-eight-year-contract-extension-335188644'),
    (8481528,'2025-03-08','2023-02-07','https://www.nhl.com/news/dylan-cozens-traded-to-ottawa-senators-by-buffalo-sabres-for-josh-norris'),
    (8478407,'2023-07-21','2023-07-21','https://www.nhl.com/news/vince-dunn-signs-four-year-contract-with-seattle-kraken-344900042'),
    (8478048,'2024-12-08','2024-12-07','https://www.nhl.com/news/topic/catching-up-with/igor-shesterkin-signs-eight-year-contract-with-new-york-rangers'),
    (8480817,'2025-07-02','2025-07-01','https://www.nhl.com/news/topic/trade-coverage/k-andre-miller-traded-to-hurricanes-by-rangers-signs-eight-year-contract'),
    (8478444,'2025-07-01','','https://www.nhl.com/canucks/news/canucks-agree-to-terms-with-forward-brock-boeser-on-a-seven-year-contract'),
    (8481581,'2025-10-29','2025-10-28','https://www.nhl.com/news/thomas-harley-signs-8-year-contract-with-dallas-stars'),
]:
    d=book[pid]
    if d['source_url']!=src:
        d.update(other_sources='|'.join(filter(None,[d['source_url'],d['other_sources']])),
            other_publications='|'.join(filter(None,[d['published_at'],d['other_publications']])))
    tier='B' if src.startswith('https://www.nhl.com/news/') else 'A'
    d.update(published_at=pub,source_url=src,event_date=date,status='reported',confidence='high',
             flags='manual'+('|minimum_review' if pid==8478048 else '|cap_inferred' if pid==8478444 else ''),
             tiers=''.join(sorted(set(d['tiers']+tier))))
book[8475848]['other_publications']='2026-06-29'
book[8476881].update(cap_hit_usd=8137500)
cite(8476881,'sharks/news/sharks-acquire-a-2025-first-round-selection-and-center-david-edstrom-from-the-vegas-golden-knights','2024-03-08')
book[8476881]['other_sources']+='|https://www.dailyfaceoff.com/news/vegas-golden-knights-tomas-hertl-sidelined-for-three-game-road-trip-injury'
book[8476881]['other_publications']+='|2025-03-24'
book[8479325]['cap_hit_usd']=9500000
book[8478048]['aav_usd']=11500000
book[8480817].update(aav_usd=7500000, signing_club='CAR')
cite(8476479,'news/los-angeles-kings-trade-phillip-danault-to-montreal-canadiens','2025-12-20','2021-07-28')
book[8476479].update(status='reported',tiers='BC',confidence='high',flags='manual')
for pid,amount in ((8475184,1000000),(8476479,1000000),(8483515,3000000)):
    d=book[pid]
    d['other_sources']='|'.join(filter(None,[d['other_sources'],'https://www.sportsnet.ca/nhl/article/geoff-molson-committed-to-making-canadiens-a-winner-on-off-the-ice/']))
    d['other_publications']='|'.join(filter(None,[d['other_publications'],'2025-12-22']))
    d['signing_bonus_usd']=amount
book[8474578].update(cash_usd=7500000,base_usd=1500000,signing_bonus_usd=6000000)
book[8474578]['other_sources']+='|https://thehockeynews.com/news/latest-news/nhl-rumor-roundup-penguins-not-moving-erik-karlsson-latest-red-wings-buzz'
book[8474578]['other_publications']='2023-08-06|2026-03-26'
# Only the pre-cutoff compensation terms from these retrospective confirmations.
book[8475184].update(base_usd=4000000,cap_hit_usd=6500000,cash_usd=5000000)
book[8475184]['other_sources']+='|https://nypost.com/2026/09/09/sports/chris-kreider-set-to-be-waived-by-ducks-one-season-after-rangers-split/'
book[8475184]['other_publications']+='|2026-09-09'
for pid,d in book.items():
    raw=source_by_id.get(pid,{})
    flags=set(d['flags'].split('|'))
    conflicts=set(raw.get('conflicts','').split(';'))
    review={'single_wire_or_post','id_review','club_review','review','signing_club','term_review'}
    term_conflict=bool(conflicts & {'term_years','start_season','end_season','contract_type'})
    term_error=re.search('season_span_mismatch|term_vs_breakdown_mismatch|season_breakdown_mismatch',raw.get('flags',''))
    if (d['status']=='candidate' and not (flags & review) and not term_conflict and not term_error
        and (flags & {'check_amount_or_term','disputed','minimum_review'}) and set(d['tiers']) & {'A','B'}):
        d.update(status='reported',confidence='medium')
    # A disputed amount cannot invalidate a separately attested employer.
    if flags & {'minimum_review','disputed','check_amount_or_term','aav_outlier','minor_outlier'}:
        fin='disputed'
    elif not any(v is not None for k,v in d.items() if k.endswith('_usd')):
        fin='unknown'
    elif d['aav_usd'] and d['cap_hit_usd'] and d['cash_usd'] and 'cap_inferred' not in flags:
        fin='reported'
    else:fin='partial'
    # The expiry of ELCs can shift. A nominal June 30 date is derived only on directly supported terms.
    d.update(signed_date=d['event_date'],expiry_date='',nominal_end_date=d['end_season'][4:]+'-06-30',
        organization_status=d['status'],financial_status=fin,expiry_basis='')
    if (d['status']=='reported' and d['contract_type'] in ('standard','extension','SPC') and not flags & {'span_inferred','term_review'}):
        d.update(expiry_date=d['nominal_end_date'],expiry_basis='derived_league_year')

write('deals.csv',sorted(book.values(),key=sort))
print(len(book),Counter(d['status'] for d in book.values()),Counter(d['club'] for d in book.values()))

unresolved=[]
for d in dd:
    if d['player_id'] or d['player_name'] in ['After','When','And','Sounds','Kent Jackson','Josh Mason','Kyler Keyser','Spencer Stastney When','Tins Luc Koblar','Signed Ryan Leonard','RHD Ryan Chesley']:continue
    if d['team'] not in teams:continue
    name=d['player_name']
    if any(norm(a['player_name'])==norm(name) for a in book.values()):continue
    unresolved.append(dict(name_as_reported=name,signing_club=d['team'],contract_type=d['contract_type'],term_years=d['term_years'],event_date=d['signed_at'] if d['signing_date_stated'] else '',published_at=d['dates'][0],retrieved_at=asof,source_url=url(d['source_urls'][0]),status='unresolved'))
write('unresolved.csv',unresolved)


for filename in ('deals.csv','unresolved.csv'):
    print(filename, 'identical' if (CACHE/filename).read_text(encoding='utf-8')==(ROOT/filename).read_text(encoding='utf-8') else 'differs; review before updating')
