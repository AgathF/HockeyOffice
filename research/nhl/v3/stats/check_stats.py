"""Independent acceptance checks for the nine statistics outputs of NHL-Opening-v3."""
from collections import Counter
import csv
from pathlib import Path
import sys

def check(folder):
    def records(name,n,key):
        with (folder/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:
            rows=list(csv.DictReader(f,delimiter=';'))
        assert n==len(rows)==len({tuple(r[k] for k in key.split()) for r in rows}),name
        return rows
    coverage=records('StatisticsCoverage',2328,'nhl_id')
    assert Counter(r['status'] for r in coverage)=={'nhl':1367,'other_only':635,'no_observation':326}
    for k,n in [('nhl_core_five',599),('nhl_core_five_clean',562),('rich_last',516),('all_requested_five',0)]:
        assert sum(int(r[k]) for r in coverage)==n,k
    players={r['nhl_id'] for r in coverage}
    hist=records('HistoricalStatistics',8426,'stat_id')
    nhl={r['stat_id']:r for r in hist if r['league']=='NHL'}
    assert len(nhl)==6666
    for r in hist:
        assert r['nhl_id'] in players and r['as_of']=='2026-08-01'
        y=int(r['season'][:4])
        assert 2021<=y<=2025 and int(r['season'][4:])==y+1
        assert r['game_type'] in ('2','3') and r['source_url'].startswith('https://')
        if r['role']!='G' and not r['assists']:
            assert r['source']=='G31_K25' and not r['points'] and not r['points_60']
        elif r['role']!='G':
            assert int(r['goals'])+int(r['assists'])==int(r['points'])
            if r['toi_seconds']:
                assert abs(float(r['points_60'])-3600*int(r['points'])/float(r['toi_seconds']))<.000001
            else:
                assert not r['points_60']
        if r['league']=='NHL':
            assert r['xg_family'] in ('IceAnalytics','NHL-Analytics')
            if r['role']=='G':
                assert abs(float(r['save_pct'])-int(r['saves'])/int(r['shots_against']))<.00001
                assert not r['stick_plays']
    assert sum(r['pp_points_source']=='skater26.csv' for r in hist)==515
    stints=records('NHLClubStints',7101,'stint_id')
    gp=Counter()
    for r in stints:
        gp[r['stat_id']]+=int(r['gp'])
    assert gp=={k:int(r['gp']) for k,r in nhl.items()}
    for r in records('SkaterFiveOnFive',2175,'nhl_id season game_type'):
        z=nhl[':'.join((r['nhl_id'],r['season'],r['game_type'],'NHL'))]
        assert int(r['gp'])==int(z['gp']) and r['xg_family']=='MoneyPuck_5v5'
        assert 0<=float(r['xgf_pct'])<=1 and int(r['toi_seconds'])<=float(z['toi_seconds'])
    records('SkaterFiveOnFiveReview',290,'nhl_id season game_type')
    other=records('OtherLeagueStats',1760,'stat_id')
    assert len({r['league'] for r in other})==35
    assert {r['stat_id'] for r in other}=={r['stat_id'] for r in hist if r['league']!='NHL'}
    with (folder/'OtherLeagueComparisons.csv').open(encoding='utf-8-sig',newline='') as f:
        assert len(list(csv.DictReader(f,delimiter=';')))==122
    intl=records('InternationalObservations',44,'stat_id')
    assert all(r['nhl_id'] in players and r['event_date']<='2026-08-01' for r in intl)
    totals=records('ObservedCareerTotals',3363,'nhl_id league game_type')
    assert Counter(t for r in totals for t in r['stat_ids'].split('|'))==Counter(r['stat_id'] for r in hist)
    assert sum(int(r['gp']) for r in totals)==sum(int(r['gp']) for r in hist)
    print('Statistics v3 OK: 9 tables, 2328 profiles, 8426 league rows, 44 international rows')

if __name__=='__main__':
    check(Path(sys.argv[1]))
