"""Expand only signed terms present at the G8.1 cutoff. Never equate AAV, cap and cash."""
from curate import CACHE, ROOT, SEASON, Counter, asof, book, csv, data, re, sort, source_by_id, write, y
from collections import defaultdict
# Reported annual salary schedules in the corresponding club announcements in deals.csv.
cash_schedules={
    8481559:[9000,8500,8500,8500,8000,7500,7000,7000],  # Hughes
    8482116:[5000,6500,9000,9000,10000,10000,9900,7400], # Stützle
    8480208:[2500,3500,5400,5400,6500,6550],              # Batherson
    8482245:[4000,4800,4800,4800],                        # Zub
}
# First affected season, retaining club, published percentage (can be rounded), annual cap sum,
# evidence for amount, date of transaction, publication, club URL and secondary if applicable.
retention={
    8474578:(2023,'SJS',13.04,1500000,'reported','2023-08-06','2023-08-06',
        'https://www.nhl.com/sharks/news/sharks-acquire-2024-pick-three-players-from-pittsburgh-in-karlsson-tra-345527768','',''),
    8476881:(2023,'SJS',17,1387500,'reported','2024-03-08','2024-03-08',
        'https://www.nhl.com/sharks/news/sharks-acquire-a-2025-first-round-selection-and-center-david-edstrom-from-the-vegas-golden-knights',
        'https://www.dailyfaceoff.com/news/vegas-golden-knights-tomas-hertl-sidelined-for-three-game-road-trip-injury','2025-03-24'),
    8476914:(2024,'OTT',25,1000000,'reported','2024-06-24','2024-06-24',
        'https://www.nhl.com/bruins/news/bruins-acquire-mark-kastelic-joonas-korpisalo-and-2024-first-round-draft-pick-from-ottawa-senators-in-exchange-for-linus-ullmark',
        'https://www.nhl.com/sv/news/linus-ullmark-i-bytesaffar-fran-boston-bruins-till-ottawa-senators','2024-06-25'),
    8477495:(2024,'CHI',26,2500000,'reported','2025-03-01','2025-03-02',
        'https://www.nhl.com/blackhawks/news/release-blackhawks-trade-seth-jones-to-panthers',
        'https://insidetherink.com/seth-jones-traded-to-the-florida-panthers/','2025-03-01'),
    8475172:(2025,'CGY',20,1400000,'percentage_times_aav','2026-03-06','2026-03-06',
        'https://www.nhl.com/news/flames-acquire-victor-olofsson-max-curran-picks-from-colorado','',''),
    8475848:(2026,'MTL',50,3250000,'percentage_times_aav','2026-06-29','2026-06-29',
        'https://www.nhl.com/canadiens/news/topic/personnel-moves/canadiens-trade-forward-brendan-gallagher-to-the-vancouver-canucks-june-29-2026','',''),
}
parts={(r['contract_key'],r['season']):r for r in data['years']}
clauses=defaultdict(list)
for c in data['conditions']:
    if not c['conflicts']:clauses[c['contract_key']].append(c)
draft={int(r['nhl_id']):r for r in csv.DictReader(open(ROOT.parent/'draft'/'signings.csv',encoding='utf-8-sig')) if r['nhl_id']}
fields=('base_usd','signing_bonus_usd','performance_bonus_usd','minor_salary_usd','cash_usd')
out=[]
for d in sorted(book.values(),key=sort):
    pid=d['nhl_id']
    raw=source_by_id.get(pid,{})
    key=raw.get('contract_key')
    first=int(d['start_season'][:4]);last=int(d['end_season'][:4])
    if key and (int(raw['start_season'][:4])!=first or int(raw['end_season'][:4])!=last):key=None
    if key and (raw['team']!=d['signing_club'] and pid not in [8478483,8477949,8480817]):key=None
    for year in range(first,last+1):
        ss=f'{year}-{(year+1)%100:02d}'
        row=parts.get((key,ss),{})
        annual={k:None for k in fields}
        if ss==SEASON:
            annual.update({k:d[k] for k in fields})
        elif (row and not row['conflicts'] and 'term_review' not in d['flags']
              and not re.search('suspicious_amount|salary_from_cap_hit|season_sum_mismatch|season_span_mismatch|term_vs_breakdown',raw['flags'])):
            base=row['base_salary_usd'];sb=row['signing_bonus_usd'];total=row['total_salary_usd']
            pb=row['performance_bonus_usd'];minor=row['minors_salary_usd']
            if minor and minor>1000000:minor=None
            if total is not None and (base is None or sb is None or total!=base+sb):total=None
            if (max(base or 0,sb or 0,total or 0)<=20800000 and (pb or 0)<=10000000 and
                (d['contract_type']!='ELC' or max(base or 0,sb or 0,total or 0)<=1100000)):
                annual.update(base_usd=base,signing_bonus_usd=sb,performance_bonus_usd=pb,minor_salary_usd=minor,cash_usd=total)
        if pid==8483515 and year==2025:annual['signing_bonus_usd']=7000000
        if pid in draft:
            entry=draft[pid]
            for k,field in [('base_usd',f'base_nhl_{year}_usd'),('minor_salary_usd','ahl_pay_usd')]:
                if entry.get(field):annual[k]=int(entry[field])
        if pid in cash_schedules:
            assert len(cash_schedules[pid])==last+1-first
            assert sum(cash_schedules[pid])*1000==d['aav_usd']*(last+1-first)
            annual['cash_usd']=cash_schedules[pid][year-first]*1000
        claims=[]
        for c in clauses[key]:
            if (c['season_from'] or 'X')<=ss<=(c['season_to'] or ''):
                claims.append(c)
            elif first==last and not c['season_from'] and not c['season_to']:
                claims.append(c)
        kinds={c['kind'] for c in claims}
        lengths={c['list_size'] for c in claims if c['list_size']}
        if ss==SEASON:kinds.update(filter(None,(d['clauses'] or '').split('|')))
        if row.get('clause') and not row['conflicts']:
            clause=row['clause'].upper()
            if re.search(r'NMC|NO MOVE',clause):kinds.add('NMC')
            if re.search(r'NTC|NO TRADE',clause):
                m=re.search(r'(\d{1,2})\s*T',clause)
                if m:lengths.add(int(m[1]))
                if m or 'M-NTC' in clause:kinds.add('M-NTC')
                elif 'M-NTC' not in kinds:kinds.add('NTC')
        p=retention.get(pid)
        if not p or year<p[0]:p=(None,'',None,None,'','','','','','')
        bonus_rule='ELC' if d['contract_type']=='ELC' and annual['performance_bonus_usd'] else ''
        if pid in (8471214,8471215):bonus_rule='35plus_one_year'
        out.append(dict(nhl_id=pid,season=y(year),snapshot_club=d['club'],signing_club=d['signing_club'],currency='USD',
            organization_status=d['organization_status'],financial_status_at_snapshot=d['financial_status'],
            aav_usd=d['aav_usd'],cap_hit_usd=d['cap_hit_usd'],**annual,paid_usd=None,
            one_way=row['one_way'] if row.get('one_way') is not None and ss!=SEASON else d['one_way'] if ss==SEASON else None,
            bonus_exception=bonus_rule,performance_gp_trigger=10 if pid==8471214 else None,
            clauses='|'.join(sorted(kinds)),trade_list_size=next(iter(lengths)) if len(lengths)==1 else None,
            retaining_club=p[1],retained_pct=p[2],retained_cap_usd=p[3],retention_basis=p[4],
            retention_event_date=p[5],retention_published_at=p[6],retention_source_url=p[7],
            retention_amount_url=p[8],retention_amount_published_at=p[9],retrieved_at=asof))
for r in out:
    if r['one_way'] is not None:r['one_way']=int(r['one_way'])
for r in out:
    if r['nhl_id']==8475184 and r['season']=='20262027':r['paid_usd']=1000000
write('years.csv',out)
print(len(out),{k:sum(r[k] not in ('',None) for r in out) for k in (*fields,'aav_usd','cap_hit_usd','clauses','retained_cap_usd')})
if (ROOT/'years.csv').exists():
    print('years.csv', 'identical' if (CACHE/'years.csv').read_bytes()==(ROOT/'years.csv').read_bytes() else 'differs; review before updating')
