"""Preserve original units and show the outstanding speed gaps, without duplicating v4 in v2 gain."""
from core import *
a={x['rating_id']:x for x in read('Start')}
aliases={k:r['rating_id'] for r in a.values() for k in r['aliases'].split('|')}
assert filehash(v4/'NhlPeaks.jsonl')=='e113a3fa3b9301ed22247a8ef88f8754757627fd19006e469afc45e80b05caf8'
sample=[]
for i,row in enumerate(read('NhlPeaks',v4),1):
    if row['id'] not in aliases:continue
    rid=aliases[row['id']]
    assert row['date']<'2026-08-01' and str(row['game'])[4:6]=='02'
    assert abs(row['raw_mph']*1.609344-row['speed_kmh'])<.0000051
    sample.append(dict(**row,source_id='PS-A08',source_row=i,rating_id=rid,current_league=a[rid]['league'],observed_league='NHL',stage='REG',included_in_gain=0))
save('PreviousNHLPeaks',sample)
print('Prior peaks',Counter(x['current_league'] for x in sample),len({x['rating_id'] for x in sample}))
current=defaultdict(set)
for x in read('FactIndex'):
    if x['skill']=='speed' and x['kind']!='context':current[x['rating_id']].add(x['observed_league'])
gaps=[]
for rid,r in a.items():
    if r['position']=='G' or r['speed']=='A':continue
    if r['latest_peak'] is not None or current[rid]:continue
    gaps.append(dict(rating_id=rid,name=r['name'],league=r['league'],club=r['club'] or None,status=r['status'],grade=r['speed'],reason='short_ice_time' if r['name']=='Всеволод Матвеев' else 'no_eligible_peak',skill='speed'))
print('No peak',Counter(r['league'] for r in gaps))
assert sum(r['league']=='KHL' for r in gaps)==45
save('SpeedGaps',gaps)
