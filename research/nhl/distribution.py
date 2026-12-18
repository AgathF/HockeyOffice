"""League/position/age distributions. Read only G31 strict day-zero observations."""
from collections import Counter,defaultdict
from statistics import mean,median
from inputs import ROOT,LOCAL,read,write,digest
import sqlite3

def summarize(db):
    strict=ROOT.parents[2]/'Data-G31-v2/private/verified/strict'
    cache=ROOT/'facts/rating_groups.csv'
    if not (strict/'skills-start.csv').exists():
        return read(cache)
    src=[strict/'id-map.csv',strict/'skills-start.csv']
    other={p['player_id']:p for p in read(src[0])}
    v=defaultdict(list)
    def add(league,position,age,metric,value,basis):
        band='unknown' if age is None else 'U18' if age<18 else '18-22' if age<23 else '23-26' if age<27 else '27-30' if age<31 else '31+'
        for a in ('all',band):v[league,position,a,metric,basis].append(value)
    for r in read(src[1]):
        p=other[r['player_id']]
        assert r['as_of']=='2026-08-01' and p['start_day']=='0'
        if p['league']=='FA' or p['action']=='HOLD':continue
        age=int(p['age_ref']) if p['age_ref'].isdigit() else None
        add(p['league'],p['game_position'],age,r['key'],int(r['value']),'G31-v2 strict')
    selected={k[3] for k in v}
    for row in db.execute("""SELECT role,age,overall,potential FROM profiles WHERE regular_gp>0"""):
        for field,value in zip(('overall','potential'),row[2:]):add('NHL',*row[:2],field,value,'NHL 2023-26')
    for pos,age,key,value in db.execute("""SELECT role,age,skill,value FROM profiles JOIN skills USING(nhl_id)
                                       WHERE regular_gp>0 AND skills.method='stat_proxy'"""):
        if key in selected:add('NHL',pos,age,key,value,'NHL 2023-26')
    def pct(a,p):
        i=(len(a)-1)*p
        return round(a[int(i)]+(a[min(int(i)+1,len(a)-1)]-a[int(i)])*(i-int(i)),3)
    records=[]
    for (lg,pos,a,metric,basis),values in sorted(v.items()):
        s=sorted(values)
        records.append(dict(league=lg,position=pos,age_group=a,metric=metric,basis=basis,as_of='2026-08-01',players=len(s),
                     avg=round(mean(s),3),p10=pct(s,.1),p50=median(s),p90=pct(s,.9),small_sample=int(len(s)<10)))
    write(cache,records)
    write(ROOT/'facts/rating_inputs.csv',[dict(file=f.name,cutoff='2026-08-01',sha256=digest(f)) for f in src])
    return records
