"""Offline G8.1 contract integrity and snapshot checks. Python 3.10+ standard library."""
from collections import Counter
import csv
from datetime import date
from pathlib import Path
ROOT=Path(__file__).resolve().parent
CUTOFF='2026-08-01'
SNAP='20262027'
CLUBS=set('ANA BOS BUF CAR CBJ CGY CHI COL DAL DET EDM FLA LAK MIN MTL NJD NSH NYI NYR OTT PHI PIT SEA SJS STL TBL TOR UTA VAN VGK WPG WSH'.split())

def read(name):
    with (ROOT/(name+'.csv')).open(encoding='utf-8-sig',newline='') as stream:
        result=list(csv.DictReader(stream))
    assert result
    for i,r in enumerate(result,start=2):
        assert None not in r and None not in r.values(),(name,i)
        assert r['retrieved_at']=='2026-12-18'
        if 'source_url' in r:assert r['source_url'].startswith(('http://','https://')),(name,i)
        if 'nhl_id' in r:assert len(r['nhl_id'])==7 and r['nhl_id'].isdigit()
        for k,v in r.items():
            if v and k.endswith(('_date','_at')) or v and k in ('as_of','valid_from','valid_through'):
                date.fromisoformat(v)
                if k in ('event_date','retention_event_date','signed_date','as_of'):assert v<=CUTOFF,(name,i,k,v)
                if k.endswith('published_at'):assert v<=r['retrieved_at'],(name,i,k,v)
            if v and k.endswith('_usd'):assert v.isdigit() and 0<=int(v)<=20800000,(name,i,k,v)
    return result

def unique(rows,*keys):
    ix={tuple(row[k] for k in keys):row for row in rows}
    assert len(ix)==len(rows),keys
    return ix

def check():
    deals=read('deals')
    assert set(r['club'] for r in deals)==CLUBS
    assert set(r['club'] for r in deals if r['status']=='reported')==CLUBS
    index={r['nhl_id']:r for r in deals}
    assert len(index)==len(deals)
    years=unique(read('years'),'nhl_id','season')
    total=0
    for d in deals:
        pid=d['nhl_id']
        assert d['published_at']<=CUTOFF and d['season']==SNAP and d['currency']=='USD'
        assert d['start_season']<=SNAP<=d['end_season'],(pid,d['start_season'],d['end_season'])
        assert d['organization_status']==d['status'] in {'candidate','reported'}
        assert d['financial_status'] in {'unknown','partial','disputed','reported'}
        assert d['signed_date']==d['event_date']
        if d['expiry_date']:
            assert d['expiry_date']==d['end_season'][4:]+'-06-30' and d['expiry_basis']=='derived_league_year'
            assert d['contract_type']!='ELC'
        for y in range(int(d['start_season'][:4]),int(d['end_season'][:4])+1):
            total+=1
            r=years[(pid,str(y)+str(y+1))]
            assert r['snapshot_club']==d['club'] and r['signing_club']==d['signing_club']
            assert r['organization_status']==d['status'] and r['financial_status_at_snapshot']==d['financial_status']
            assert r['currency']=='USD' and r['one_way'] in {'','0','1'}
            for k in ('aav_usd','cap_hit_usd'):assert r[k]==d[k]
            if y==2026:
                for k,v in d.items():
                    if k.endswith('_usd'):assert r[k]==v,(pid,k,r[k],v)
            if r['cash_usd'] and r['base_usd'] and r['signing_bonus_usd']:
                assert int(r['cash_usd'])==int(r['base_usd'])+int(r['signing_bonus_usd'])
            if r['retaining_club']:
                assert r['retaining_club'] in CLUBS and 0<float(r['retained_pct'])<=50
                assert r['retention_source_url'] and r['retention_event_date'] and r['retention_published_at']
                if r['retention_basis']=='percentage_times_aav':
                    assert int(r['retained_cap_usd'])*100==int(r['aav_usd'])*int(r['retained_pct'])
    assert total==len(years)
    payments=read('payments')
    paid=Counter()
    for r in payments:
        paid[r['nhl_id'],r['season']]+=int(r['paid_usd'])
        assert r['event_date']<=CUTOFF and r['secondary_url']
    assert dict(paid)=={k:int(r['paid_usd']) for k,r in years.items() if r['paid_usd']}
    assert index['8475184']['club']=='ANA'
    assert index['8484154']['start_season']==SNAP and index['8484154']['club']=='CGY'
    assert index['8471214']['organization_status']=='reported'
    assert years['8471214',SNAP]['cash_usd']=='4250000' and years['8471214',SNAP]['performance_bonus_usd']=='4750000'
    assert index['8478483']['signing_club']=='TOR' and index['8478483']['club']=='VGK'
    fa=read('rights')
    unique(fa,'nhl_id')
    assert not set(index).intersection(r['nhl_id'] for r in fa)
    for r in fa:
        assert r['as_of']==CUTOFF and r['published_at']<=CUTOFF
        if r['rights_status']=='RFA':
            assert r['qualifying_offer']=='1' and r['rights_club'] in CLUBS
        else:assert r['rights_status']=='UFA' and not r['rights_club']
    moves=read('transfers')
    unique(moves,'nhl_id','event_date','former_club','club')
    for t in moves:assert t['former_club'] in CLUBS and t['club'] in CLUBS and t['club']!=t['former_club']
    quarantine=read('unresolved')
    assert all(r['status']=='unresolved' for r in quarantine)
    rules=read('rules')
    assert any(r['rule']=='cap_ceiling' and r['season']==SNAP and r['value']=='104000000' for r in rules)
    print('contracts',len(deals),Counter(r['status'] for r in deals),Counter(r['financial_status'] for r in deals))
    print('signed dates',sum(bool(r['signed_date']) for r in deals),'estimated expiries',sum(bool(r['expiry_date']) for r in deals))
    print('years',len(years),'payments',len(payments),'rights',len(fa),'transfers',len(moves),'rules',len(rules),'quarantine',len(quarantine))
    for label,rr in [('snapshot',deals),('terms',list(years.values()))]:
        print(label,{k:sum(bool(r[k]) for r in rr) for k in rr[0] if k.endswith('_usd') or k in ('clauses','one_way')})

if __name__=='__main__':check()
