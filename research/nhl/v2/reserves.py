"""Apply the 24 dated reserve dossiers after the contract build, before projection."""
from common import *

def apply():
    checks=index('ReserveReview',src=HERE/'delivery')
    fixes=index('ReserveFixes',src=LOCAL/'contracts')
    series=read('ReserveYears',LOCAL/'contracts')
    assert set(fixes)==set(checks) and len(fixes)==24
    assert len({(x['nhl_id'],x['season']) for x in series})==len(series)
    deals=index('Contracts'); roster=index('Roster'); review=index('OrganizationReview')
    years=read('ContractYears')
    original={(x['nhl_id'],x['season']):x for x in years}
    salaries=[x for x in read('SalaryEstimates') if x['nhl_id'] not in fixes]
    audit=[x for x in read('ContractAudit') if x['nhl_id'] not in fixes]
    by_year=[x for x in years if x['nhl_id'] not in fixes]
    changes={r['nhl_id']:r for r in read('Transactions') if r['nhl_id'] in fixes}
    fields='cap_hit_usd cash_usd base_usd signing_bonus_usd performance_bonus_usd minor_salary_usd'.split()
    if all(deals[i]['cap_basis']=='puckpedia_season' for i in fixes):
        assert all(deals[i]['organization_status']=='reported' for i in fixes)
        return
    for i,x in fixes.items():
        club=x['club']; d=deals[i]; src=x['source_url']; secondary=x['independent_url']
        assert d['club']==club==checks[i]['club'] and d['organization_status']=='candidate'
        assert checks[i]['player_name']==x['player_name'] and d['player_name'].lower().split()[-1]==x['player_name'].lower().split()[-1],i
        assert x['signed_date']<=DAY and x['published_at']<=DAY and x['start_season']<=YEAR<=x['end_season']
        flag=x['review']
        dispute=flag in ('club_vs_secondary','slide_review') or i=='8485142'
        reason=x['note'] if dispute else ''
        term='slide_review' if flag=='slide_review' else 'matched_reserve_term'
        for k in fields+['aav_usd','start_season','end_season','one_way','signed_date','organization_status']:
            value='reported' if k=='organization_status' else x[k]
            if value!=d[k] or k=='cap_hit_usd':
                audit.append(dict(nhl_id=i,season=YEAR,field=k,v1_or_input=d[k],selected=value,
                  resolution=x['note'],source_url=src if k=='organization_status' else secondary,retrieved_at='2026-12-18'))
            d[k]=value
        d.update(status='reported',confidence='medium' if not dispute else 'low',flags=reason,
            financial_status='disputed' if i=='8483659' else 'reported',finance_review=reason,
            nominal_end_date=x['end_season'][4:]+'-06-30',expiry_date='',expiry_basis='',
            event_date=x['signed_date'],published_at=x['published_at'],source_url=src,
            term_basis=term,term_source_url=src,term_check_url=secondary,term_published_at=x['published_at'],
            cap_basis='puckpedia_season',salary_basis='puckpedia_season',cap_source_url=secondary,salary_source_url=secondary,
            cap_published_at='',other_sources=secondary,other_publications='',tiers='AB' if 'nhl.com' in src else 'BB')
        roster[i].update(organization=club,contract_owner=club,rights_club=club,rights_basis='active_spc',
            contract_status='reported',active_contract='1',organization_basis='reserve_dual_source',confidence='medium',evidence=src)
        a=review[i]
        a.update(organization=club,decision='reserve_dual_source',document=src,verification=secondary,
            reference_date=x['published_at'],issue=reason,announcement_club=d['signing_club'])
        if i in changes:
            m=changes[i]; assert m['club']==club and m['event_date']<=DAY
            a.update(latest_move=m['event_date'],moved_to=club,move_source=m['source_url'])
        for (person,ss),y in original.items():
            if person!=i or not x['start_season']<=ss<YEAR:continue
            y.update(organization_status='reported',segment_start_season=x['start_season'],segment_end_season=x['end_season'],term_basis=term)
            if flag=='slide_review':
                y.update({k:'' for k in fields})
                y.update(salary_basis='slide_review',cap_basis='slide_review',aav_usd='')
            by_year.append(y)
        annual=[y for y in series if y['nhl_id']==i]
        assert {y['season'] for y in annual}=={str(z)+str(z+1) for z in range(2026,int(x['end_season'][:4])+1)}
        for part in annual:
            ss=part['season']
            if ss==YEAR: assert all(part[k]==d[k] for k in fields)
            assert int(part['base_usd'])+int(part['signing_bonus_usd'] or 0)==int(part['cash_usd'])
            y=dict.fromkeys(years[0],'')
            y.update({k:d[k] for k in ['nhl_id','signing_club','currency','one_way','clauses','aav_usd','cap_basis',
                'salary_basis','cap_source_url','salary_source_url','retrieved_at','organization_status','term_basis']})
            y.update({k:part[k] for k in fields})
            y.update(season=ss,snapshot_club=club,source_url=secondary,published_at='',
                segment_start_season=x['start_season'],segment_end_season=x['end_season'],
                financial_status_at_snapshot=d['financial_status'],contract_segment='current',future_terms_review='0',
                bonus_exception='ELC' if part['performance_bonus_usd'] and d['contract_type']=='ELC' else '')
            by_year.append(y)
            salaries.append(dict(nhl_id=i,season=ss,club=club,game_salary_usd=y['cash_usd'],game_cap_usd=y['cap_hit_usd'],
                game_net_cap_usd=y['cap_hit_usd'],retaining_club='',retained_cap_usd='',salary_method='scheduled_nhl_cash',
                cap_method='puckpedia_season',estimate_confidence=d['confidence'],review_required=1,currency='USD',
                group_count='',contract_segment='current',as_of=DAY))
    for name,rows in [('Contracts',deals.values()),('Roster',roster.values()),('OrganizationReview',review.values()),
                      ('ContractAudit',audit),('ContractYears',by_year),('SalaryEstimates',salaries)]:
        write(name,rows)

def verify():
    d=index('Contracts');r=index('Roster');s=index('OrganizationReview')
    fixes=index('ReserveFixes',src=LOCAL/'contracts')
    assert all(r[i]['profile_ready']=='0' and r[i]['rights_club']==d[i]['club']==x['club']==s[i]['organization'] for i,x in fixes.items())
    assert d['8485470']['signing_club']=='BUF' and r['8485470']['organization']=='WSH'
    assert d['8483659']['financial_status']=='disputed' and d['8483659']['aav_usd']=='855000'
    assert [int(d[i]['cash_usd']) for i in ['8486126','8485163','8486151']]==[1025000,930000,952500]
    assert all(d[i]['start_season']=='20262027' for i in ('8486134','8486151'))
    assert d['8483918']['start_season']=='20252026'
    assert {x['nhl_id'] for x in read('OpeningPlayers')}.isdisjoint(fixes)
    for x in read('OpeningObligations'):
        if x['season']==YEAR:
            totals=[y for y in read('SalaryEstimates') if y['season']==YEAR and y['club']==x['club']]
            assert int(x['contracts'])==len(totals)
            assert int(x['game_net_cap_usd'])==sum(int(y['game_net_cap_usd']) for y in totals)
if __name__=='__main__':
    import export,quality,check
    apply();export.build();verify();quality.inputs();quality.metrics();print(check.audit())
