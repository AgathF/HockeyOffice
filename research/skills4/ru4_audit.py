"""Read-only checks on the frozen v4 domestic supplements and the v3 baseline."""
from collections import Counter, defaultdict
from datetime import date
from hashlib import sha256
from ru4 import LOCAL, RAW, Q, FIELDS, khl, ru, read

def main():
    for item in read(LOCAL/'RuInputHashes.csv'):
        assert sha256((RAW/item['file']).read_bytes()).hexdigest()==item['sha256']
    people,previous,_=ru.load()
    roles={d['id']:d['position'] for d in people}
    annual={(d['id'],d['season'],d['observedLeague']):d['gp'] for d in previous}
    totals=defaultdict(int)
    seasons,extra,school,belarus=[read(LOCAL/(name+'.csv')) for name in
                                  ('RuSeasons','RuExtra','RuSchool','RuBelarus')]
    allrows=seasons+school+belarus
    assert not Q.intersection(d['id'] for d in allrows+extra)
    assert len({tuple(d[k] for k in FIELDS[:5]) for d in allrows})==len(allrows)
    for d in allrows:
        year=int(d['season'])
        assert year<=2025 and roles[d['id']]==d['role']
        assert 0<int(d['gp'])<=72 and d['source'].startswith('https://')
        if d['role']=='G':
            assert 'championat.com' not in d['source']
            assert d['partial']=='1' or int(d['seconds'])>0
            if d['shots']:
                assert 0<=int(d['saves'])<=int(d['shots'])
            if d['shutouts']:
                assert 0<=int(d['shutouts'])<=int(d['gp'])
        elif d['shots'] and d['goals']:
            assert 0<=int(d['goals'])<=int(d['shots'])
        if d['draws']:
            assert 0<=int(d['drawsWon'])<=int(d['draws'])
    assert len(school)==8 and len(belarus)==10
    for d in seasons:
        key=d['id'],int(d['season']),d['observedLeague']
        known=d['stage']=='REG' and key in annual
        assert d['novel']==str(int(not known))
        if known:
            totals[key]+=int(d['gp'])
    assert all(annual[k]==v for k,v in totals.items())
    new=[d for d in seasons if d['novel']=='1']
    assert len(seasons)==13234 and len({d['id'] for d in new})==1325
    assert Counter(d['observedLeague'] for d in new)==dict(KHL=2744,VHL=3964,MHL=2898,NMHL=78)
    old={(d['id'],d['season'],d['metric']) for d in khl.extra()}
    keys={(d['id'],int(d['season']),d['metric']) for d in extra}
    assert len(keys)==len(extra)==254 and not keys.intersection(old)
    for d in extra:
        assert d['id'] in roles and int(d['season'])<=2025
        assert date.fromisoformat(d['published'])<date(2026,8,1)
        if d['metric']=='speed_kmh':
            assert roles[d['id']]!='G' and 0<float(d['value'])<50
    ids=lambda items:{pid for pid,_,metric in items if metric=='speed_kmh'}
    assert len(ids(keys))==38 and len(ids(keys)-ids(old))==34
    print('Domestic rows',len(seasons),'New',len(new),'Telemetry',len(extra),
          'New skaters with a speed measurement',len(ids(keys)-ids(old)))
if __name__=='__main__':main()
