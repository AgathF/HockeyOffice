"""Targeted acceptance checks for local NHL research only."""
from shared import *

def check():
    for path,args in [('roster/test_roster.py',[CSV]),('finance/check.py',[CSV]),('stats/check_stats.py',[CSV]),
                      ('skills/check.py',[INPUT,CSV]),('scale/test_scale.py',[CSV]),
                      ('staff_media/test_staff_media.py',[INPUT,CSV,'--decode'])]:
        subprocess.run([sys.executable,'-B',str(HERE/path),*map(str,args)],cwd=NHL,check=True)
    profiles=index('ImportProfilesV3')
    candidate=index('ProjectedSeasonRoster')
    lines=index('ProjectedLinesV3')
    people=index('PlayerAvailability')
    money=index('ContractObligations')
    orgs=index('OpeningRosterAugust')
    assert set(money)==set(orgs)
    for i,x in money.items():
        assert not orgs[i]['signed_date'] or x['signed_date']==orgs[i]['signed_date']
        assert x['signed_date']<=x['effective_from']<=x['accounting_from']<=DAY
        assert x['alternate_signed_date']<=DAY and (x['signature_review']=='1')==bool(x['alternate_signed_date'])
    orig=index('OpeningLines',folder=INPUT)
    current=index('PlayerProfileV3')
    clubs=index('CareerReadiness','club')
    reg=index('RegularSeasonCap','club')
    summer=index('OffseasonCap','club')
    adjustments=read('EffectiveCapAdjustments')
    assert set(lines)==set(orig) and len(clubs)==32
    assert {k for k,x in profiles.items() if x['prototype_candidate']=='1'}==set(candidate)
    assert profiles.keys()==people.keys()==current.keys()
    assert not any(int(x['auto_import']) or int(x['confirmed_registration']) for x in profiles.values())
    assert all(x['host_only']=='1' for x in profiles.values())
    assert len({x['existing_id'] for x in profiles.values() if x['existing_id']})==173
    for i,x in lines.items():
        assert x['club']==candidate[i]['club']==money[i]['club']==people[i]['rights_owner']==orig[i]['club']
        assert x['slot']==orig[i]['slot'] and x['line']==orig[i]['line']
        assert x['net_cap_usd']==money[i]['net_cap_usd']
        assert x['overall']==current[i]['overall'] and x['person_id']==people[i]['person_id']
    for c,r in reg.items():
        selected=[x for x in lines.values() if x['club']==c]
        spcs=[v for v in money.values() if v['club']==c]
        assert len(spcs)==int(r['current_spcs'])==int(clubs[c]['organization'])
        assert sum(int(x['net_cap_usd']) for x in selected)==int(r['active_amount_usd'])
        assert sum(int(x['amount_usd']) for x in adjustments if x['club']==c)==int(r['buyouts_usd'])+int(r['prior_overage_usd'])
        assert int(summer[c]['limit_usd'])==int(r['limit_usd'])*11//10==114400000
        assert int(r['floor_usd'])==76900000 and int(r['midpoint_usd'])==90400000
        assert sum(int(x['prior_days']=='') for x in spcs if x['one_way']=='0')==int(summer[c]['prior_roster_days_required'])
        assert not int(r['certified']) and not int(summer[c]['certified'])
    assert all(r['in_august_cap']=='0' and r['season']>YEAR and r['published_at']<=DAY for r in rows('FutureExtensions'))
    assert all(r['apply_automatically']=='0' for r in rows('ManagementScenarios'))
    rules=index('DatedCapRules','rule_id')
    assert rules['prior_cba']['valid_through']=='2026-09-15' and rules['new_cba']['valid_from']=='2026-09-16'
    for n in ('ContractObligations','OpeningRosterAugust','PlayerAvailability','StaffReportsV3','SkillSamples','SkillSignals','InternationalObservations','HistoricalStatistics','NHLClubStints','ManagementScenarios','AugustRights'):
        for r in rows(n):
            assert not r.get('as_of') or r['as_of']==DAY
            for key in ('event_date','signed_date','last_move_date','known_by','rights_event_date','availability_event_date','last_game'):
                assert not r.get(key) or r[key]<=DAY,(n,key,r.get('nhl_id'))
            if n in ('HistoricalStatistics','NHLClubStints','InternationalObservations'):
                assert r['season']<YEAR and r['nhl_id'] in people
    assert all('20262027' not in x['season'] for x in rows('SkillSignals'))
    assert len({r['nhl_id'] for r in rows('LineupReviewV3')})==455
    assert len(index('ImportBlockers','blocker_id'))>0
    m={k:int(r['v3']) for k,r in index('DataQuality','metric').items()}
    assert m['people']==2328 and m['org']==1306 and m['profiles']==996
    assert m['review']==sum(r['document_screen']=='0' for r in lines.values())
    assert m['individual']==m['direct']+m['indirect']==30705
    assert m['lineup_individual']==16077 and m['core_strict']==12557
    assert m['proxy']==79 and m['registration']==0
    excel=dict(clubs=len(clubs),skater_goalie_profiles=len(current),lineup_slots=len(lines),
               retained_transfers=len(read('RetainedObligations')),reviewed_dossiers=len(read('AugustTermReviews')))
    summary=dict(as_of=DAY,version=3,base=PIN,metrics=m,joins=excel,
        off_season_status=dict(Counter(r['cap_status'] for r in summer.values())),
        regular_scenario_status=dict(Counter(r['cap_status'] for r in reg.values())),
        unresolved_roster_days=sum(int(r['prior_roster_days_required']) for r in summer.values()),
        checks=['validity_dates','roster','finance','statistics','ratings','equivalence','staff','licensed_images','identity','cap_reconciliation'],
        automatic_import=False,game_run=False,network_test=False)
    save(REPORT/'Verification.json',summary)
    print('Integrated acceptance OK',excel)
if __name__=='__main__':check()
