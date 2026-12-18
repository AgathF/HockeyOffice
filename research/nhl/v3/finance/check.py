"""Run after finance.py. No simulation or network."""
from collections import Counter
from pathlib import Path
import sys
from finance import read, key, usd, off_charge, loan, daily, playoff, full_schedule
from rules import LIMIT, SUMMER, FLOOR, CUSHION, PREV_DAYS, DAYS, BURIED, ALS, DAY, SEASON


def checks(folder):
    assert LIMIT==104000000 and SUMMER==114400000 and FLOOR==76900000 and CUSHION==7800000
    assert (PREV_DAYS,DAYS,BURIED,ALS)==(192,194,1225000,3973228)
    assert off_charge(525000,46,184)==131250
    assert off_charge(525000,None) is None and off_charge(525000,0)==0
    assert loan('1',1450000)==225000 and loan('1',850000)==0
    assert loan('0',900000,90000,None,10000) is None
    assert loan('0',900000,90000,1300000,10000)==85000
    assert usd('') is None and usd('0')==0
    assert daily(97000000,97,40000000)==(500000,88500000)
    assert playoff([5000000]*18,[2500000]*2,1000000)==96000000
    for func,args in [(off_charge,(525000,200)),(daily,(100000000,194)),(playoff,([1]*19,[2]*2,0))]:
        try:
            func(*args)
        except ValueError:
            pass
        else:
            raise AssertionError('must reject invalid range/count')
    c=dict(start_season=SEASON,end_season=SEASON,contract_type='standard',finance_review='',aav_usd=1000000)
    y=dict(season=SEASON,base_usd=850000,signing_bonus_usd=150000,cash_usd=1000000,salary_basis='nhlpa_via_hockeyskytte')
    assert full_schedule(c,[y])==1000000 and full_schedule(c,[{**y,'base_usd':''}]) is None
    assert full_schedule({**c,'contract_type':'ELC'},[y]) is None
    obs=key(read(folder,'ContractObligations'))
    summer=key(read(folder,'OffseasonCap'),'club')
    reg=key(read(folder,'RegularSeasonCap'),'club')
    o=key(read(folder,'OpeningRosterAugust'))
    assert set(o)==set(obs) and len(obs)==1306
    assert len(summer)==len(reg)==32
    assert len(key(read(folder,'CapWindows'),'club','stage'))==160
    assert len(key(read(folder,'DatedCapRules'),'rule_id'))>=21
    assert len(key(read(folder,'RetainedObligations'),'nhl_id','season'))==8
    assert len(key(read(folder,'EffectiveCapAdjustments'),'club','kind','player_name'))==21
    assert len(key(read(folder,'FutureExtensions'),'nhl_id','season'))==61
    assert all(r['in_august_cap']=='0' and r['season']>SEASON for r in read(folder,'FutureExtensions'))
    assert all(not int(r['apply_automatically']) for r in read(folder,'ManagementScenarios'))
    assert all(not r['ltir_authorized'] and r['ltir_applied_usd']=='0' for r in obs.values())
    assert all(r['event_date']<=DAY and r['signed_date']<=DAY and r['season']==SEASON for r in obs.values())
    assert all(r['source_url'] and r['salary_source_url'] and r['cap_source_url'] for r in obs.values())
    assert Counter(r['one_way'] for r in obs.values())=={'1':706,'0':600}
    assert sum(r['offseason_rule']=='roster_days_required' for r in obs.values())==579
    assert sum(r['v2_method']=='aav_proxy' for r in obs.values())==755
    assert sum(r['cap_method']=='aav_proxy' for r in obs.values())==79
    for i,r in obs.items():
        assert r['club']==o[i]['club']
        assert usd(r['planning_cap_usd'])==usd(r['net_cap_usd'])+(usd(r['retained_cap_usd']) or 0)
        if r['cap_method']=='aav_proxy':
            assert not r['cap_hit_usd'] and r['confidence']=='low'
        if r['base_usd'] and r['signing_bonus_usd']:
            assert usd(r['nhl_cash_usd'])==usd(r['base_usd'])+usd(r['signing_bonus_usd'])
        if r['crosscheck_hold']:
            assert r['cap_method']==r['v2_method']
    assert obs['8474574']['retaining_club']=='VAN' and obs['8474574']['net_cap_usd']=='1500000'
    assert obs['8474565']['ltir_status']=='reported'
    assert obs['8483841']['guaranteed_min_usd']=='200000'
    assert obs['8484183']['net_cap_usd']=='945833'
    parent=key(read(folder,'QualifyingOfferReview'))['8483841']
    assert parent['decision']=='signed' and parent['club']=='NJD'
    assert sum(usd(r['retained_out_usd']) for r in reg.values())==13152500
    for club,r in reg.items():
        s=summer[club]
        assert int(s['scenario_min_usd'])<=int(s['scenario_max_usd'])
        assert not s['confirmed_violation'] and not s['as_of_exact_usd']
        assert int(r['floor_basis_usd'])==sum(usd(r[k]) for k in ('lineup_usd','bench_usd',
                 'medical_hold_usd','loan_residual_usd','retained_out_usd','buyouts_usd'))
        assert usd(r['projected_usd'])+usd(r['projected_space_usd'])==LIMIT
        assert usd(r['projected_usd'])==usd(r['floor_basis_usd'])+usd(r['prior_overage_usd'])+max(0,usd(r['performance_known_usd'])-CUSHION)
    for club,value in dict(DAL=102785333,COL=104470841,NYI=100615833,
                           SJS=96836612,STL=99630832,VGK=112212830).items():
        assert usd(reg[club,]['projected_usd'])==value
    assert {r['club'] for r in reg.values() if r['cap_status']=='over_without_exception'}=={'VGK','COL'}
    assert {r['club'] for r in summer.values() if r['cap_status']=='above_without_exception'}=={'VGK'}
    print('Finance OK: 1,306 SPCs, 32 teams, 160 windows, 8 retentions, 21 adjustments, 61 extension years.')


if __name__=='__main__':
    if len(sys.argv)!=2 or not __debug__:
        raise SystemExit('python check.py V3_CSV (without -O)')
    checks(Path(sys.argv[1]))
