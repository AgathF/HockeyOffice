"""Verify the frozen v2 deliverables against the ZSTD round-trip receipts and coverage."""
from core import *
import re
def verify():
    dest=local/'parquet'
    manifest=json.loads((dest/'manifest.json').read_text(encoding='utf8'))
    counts={x['table']:x['rows'] for x in manifest}
    assert set(counts)=={p.stem for p in tables.glob('*.jsonl') if p.stat().st_size}
    for r in manifest:
        t=r['table']
        stamp=json.loads((dest/(t+'.verified.json')).read_text(encoding='utf8'))
        assert r['codec']=='ZSTD' and r==stamp['file'] and filehash(dest/(t+'.parquet'))==r['sha256'],t
        assert stamp['input']==filehash(tables/(t+'.jsonl')),t
    for t,n in dict(Start=2428,Baseline=65960,Players=2428,SkillCoverage=144,Skills48=48,Registry=134,CatalogUsage=318,Names=20,KeeperNames=6,GapsCheck=57,GamesKHL=1530,StatsKHL=65895,ValidationKHL=349,G02Seasons=4498,G03Shots=72798,G03Facts=36782,GoalieView=253,NHLShifts=851,ExtraNHL=23327,ReserveFacts=2046,FactIndex=257434).items():
        assert counts[t]==n,(t,counts[t])
    print(len(manifest),'tables,',sum(counts.values()),'rows including prior and intermediate layers')
    people={r['rating_id']:r for r in read('Players')}
    assert len(people)==2428
    with (out/'HockeyOffice-PlayerSources-v2.csv').open(encoding='utf-8-sig',newline='') as h:
        assert list(csv.DictReader(h,delimiter=';'))==[{k:str(v) if v is not None else '' for k,v in r.items()} for r in people.values()]
    grades={(r['rating_id'],r['skill']):r['grade'] for r in read('Baseline')}
    assert len(grades)==65960
    reg={x['source_id']:x for x in read('Registry')}
    assert len(reg)==134 and len(set(x['dataset_id'] for x in reg.values()))==130
    src=Counter();classes=Counter();seen=set();pairs=defaultdict(set);examples={x['fact_key']:x for x in read('Examples')}
    for r in read('FactIndex'):
        sid=r['source_id'];key=r['fact_key'];pid=r['rating_id'];sk=r['skill']
        assert sid in reg and r['url'].startswith(('https://','http://')) and r['source_row']
        assert 1<=r['table_row']<=counts[r['table']] and key==f"{r['table']}/{r['table_row']}/{sk}"
        assert key not in seen and grades[pid,sk]==r['grade51'] and people[pid]['league']==r['current_league']
        assert r['stage'] and r['observed_league']
        if re.fullmatch(r'\d{4}-\d\d-\d\d',r['period']):assert r['period']<'2026-08-01'
        else:assert not re.search(r'2026[/–-](?:20)?27',r['period'])
        if r['window']=='archive':assert sid=='PS-G02' and r['kind']=='context'
        if sid=='PS-G01' and sk=='speed':assert r['source_row']!='71948' and 10<=r['value']<=45
        if key in examples:
            example=examples.pop(key)
            assert all(example[k]==v for k,v in r.items())
        src[sid]+=1;classes[r['kind']]+=1;seen.add(key)
        if r['kind']!='context':pairs[pid].add(sk)
    assert not examples and src==Counter({k:v['applied_rows'] for k,v in reg.items()})
    for i,r in people.items():
        assert r['usable']==len(pairs[i])
        assert r['new_E']==sum(grades[i,s]=='E' for s in pairs[i])
    for s in read('SkillCoverage'):
        a=[i for i in people if people[i]['league']==s['league'] and s['skill'] in pairs[i]]
        assert len(a)==s['usable'] and s['new_E']==sum(grades[i,s['skill']]=='E' for i in a)
        assert s['missing']+s['new_E']==s['E']
    for lg in read('LeagueCoverage'):
        ps=[x for x in people.values() if x['league']==lg['league']]
        assert len(ps)==lg['profiles']==lg['unique']==lg['usable']+lg['only_context']+lg['none']
        assert sum(bool(pairs[x['rating_id']]) for x in ps)==lg['usable']
        assert lg['new_E']==sum(x['new_E'] for x in ps)
    print('FactIndex',classes,'unique keys',len(seen),'pairs',sum(map(len,pairs.values())))
    print('Verified CSV and all player, skill and league coverage.')
if __name__=='__main__':verify()
