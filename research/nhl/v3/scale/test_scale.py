"""Read back the generated tables. Usage: python test_scale.py OUTPUT."""
from collections import Counter
from pathlib import Path
import math
import sys
import scale


def check(where):
    tables={}
    keys=dict(Panel='study_id season_start_to', Factors='metric league age_band',
              Ratings='league player_key metric season', Benchmarks='league position age_band metric season',
              Shared='person_id league_a league_b metric season', Validation='metric scope',
              LeagueSamples='league position metric source season')
    if (where/'ScaleProspectChecksV3.csv').is_file():
        keys['ProspectChecks']='nhl_id league season_start'
    for table,key in keys.items():
        rows=scale.read(where/f'Scale{table}V3.csv')
        assert rows and all(r['as_of']==scale.DAY and r['model']==scale.VERSION for r in rows)
        assert len(rows)==len({tuple(r[k] for k in key.split()) for r in rows}),table
        assert all(r[k] for r in rows for k in key.split())
        tables[table]=rows
    pairs=tables['Panel']
    assert len(pairs)==627 and len({r['study_id'] for r in pairs})==327
    assert sum(r['origin']=='ScaleTransitions' for r in pairs)==611
    assert all(2013<=int(r['season_start_from'])==int(r['season_start_to'])-1<=2024 for r in pairs)
    assert sum(r['direct_khl_nhl']=='1' for r in pairs)==78
    assert sum(r['direct_khl_nhl']=='1' and r['position']=='G' for r in pairs)==9
    assert len({r['study_id'] for r in pairs if not r['nhl_id']})==6
    assert all(r['origin']=='extra.csv' for r in pairs if not r['nhl_id'])
    for row in pairs:
        assert row['league_from']!=row['league_to']
        for tag in ('_from','_to'):
            assert bool(row['attack'+tag])==(row['position']!='G')
            assert bool(row['goaltending'+tag])==(row['position']=='G')
    factors={(r['metric'],r['league'],r['age_band']):r for r in tables['Factors']}
    for r in tables['Factors']:
        assert bool(r['estimate'])==(r['support'] not in ('insufficient','physical_units_only'))
        if r['estimate']:
            assert r['transform']==('multiply' if r['metric']=='attack' else 'add')
        if r['bootstrap_p05']:
            assert float(r['bootstrap_p05'])<=float(r['bootstrap_p95'])
    assert factors['attack','KHL','31+']['estimate']==''
    assert not factors['goaltending','VHL','all']['estimate']
    assert 0.4<float(factors['attack','KHL','all']['estimate'])<0.7
    assert -4<float(factors['goaltending','KHL','all']['estimate'])<-1
    assert scale.age('2000-08-02',2026)==25 and scale.age('2000-08-01',2026)==26
    ratings=tables['Ratings']
    assert len({(r['league'],r['player_key']) for r in ratings})==2705
    assert sum(bool(r['index_1_99']) for r in ratings)==6744
    for r in ratings:
        assert r['season']=='20252026'
        assert (r['metric']=='goaltending')==(r['position']=='G')
        if r['metric']=='speed':
            assert r['observed']==r['equivalent_nhl']
        if r['index_1_99']:
            assert 1<=float(r['index_1_99'])<=99 and r['equivalent_nhl']
            if r['metric']!='speed':
                factor=factors[r['metric'],r['league'],r['factor_band']]
                k,x=float(factor['estimate']),float(r['observed'])
                assert math.isclose(x*k if r['metric']=='attack' else x+k,
                                    float(r['equivalent_nhl']),abs_tol=1e-6)
        else:
            assert not r['equivalent_nhl']
    assert len({(r['person_id'],r['league_a'],r['league_b']) for r in tables['Shared']})==64
    for r in tables.get('ProspectChecks',[]):
        assert r['used_in_fit']=='0' and int(r['nhl_season_start'])<=2025
        assert 'NHL:'+r['nhl_id'] not in {p['study_id'] for p in pairs}
        assert bool(r['estimated_nhl_rate'])==(r['league']=='AHL')
    print('PASS scale:', {k:len(v) for k,v in tables.items()})


if __name__=='__main__':
    check(Path(sys.argv[1]))
