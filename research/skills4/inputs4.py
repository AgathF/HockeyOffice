"""Freeze the pre-model cohorts and inventory. No network or player ratings in the fact layer."""
from pathlib import Path
import csv, json, hashlib, base64, itertools, collections, gzip, re, statistics
from collections import Counter, defaultdict
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
L=HERE/'local'
L.mkdir(exist_ok=True)
V3=ROOT/'Research-PlayerSkills-v3/research/skills3/local'
PACK=V3/'HockeyOffice-PlayerSkills-v3'
PREV=ROOT/'Work-G341-Skills/artifacts'
GAME=ROOT/'Work-G342-Skills'
Q={'sim100041','sim100254','sim100386','vhl44424'}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def js(o):return json.dumps(o,ensure_ascii=False,sort_keys=True,separators=(',',':'),allow_nan=False)
def old(n):
    with (V3/'stage'/(n+'.jsonl')).open(encoding='utf8') as f:
        for l in f: yield json.loads(l)
def load(p,delim=','):
    with Path(p).open(encoding='utf-8-sig',newline='') as f:yield from csv.DictReader(f,delimiter=delim)
def csvout(n,rows,keys=None):
    it=iter(rows);first=next(it,None)
    if first is None and not keys:raise ValueError(n)
    with (L/(n+'.csv')).open('w',encoding='utf8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=keys or list(first),lineterminator='\n')
        w.writeheader()
        if first is not None:w.writerow(first)
        w.writerows(it)
def dump(n,rows):
    with (L/(n+'.jsonl')).open('w',encoding='utf8',newline='\n') as f:
        for r in rows:f.write(js(r)+'\n')
def index(rows):return {r['id']:r for r in rows}
people=index(old('PlayerIdentity'))
def rid(i):return people[i]['rating_id']
def freeze():
    for m in json.loads((PACK/'parquet/manifest.json').read_text())['files']:
        assert sha(V3/'stage'/(m['table']+'.jsonl'))==m['source_sha256'],m['table']
        assert sha(PACK/'parquet'/(m['table']+'.parquet'))==m['sha256']
    assert len(people)==3760 and len(set(map(rid,people)))==3623
    pp=index(old('OpeningProfiles'))
    before=index(load(PREV/'comparison341.csv',';'))
    nh=index(load(PREV/'nhl-comparison341.csv',';'))
    expected=index(load(PREV/'expected341.csv',';'))
    assert set(people)==set(before)|set(nh)==set(expected)
    # Cohort rules depend only on pre-existing v3. No outcomes from the new estimator.
    groups=defaultdict(list)
    for i,x in people.items():
        score=float(before[i]['v3'] if i in before else nh[i]['ps_overall'])
        assert rid(i)==expected[i]['rating_id'] and abs(score-pp[i]['overall'])<.001
        groups[x['league'],x['position']].append((score,i))
    cohorts=[]
    for (lg,pos),g in sorted(groups.items()):
        for no,(v,i) in enumerate(sorted(g)):
            vec=base64.b64decode(expected[i]['points'])
            cohorts.append(dict(id=i,rating_id=rid(i),league=lg,position=pos,v3=v,old=before.get(i,{}).get('old'),
               gp25=pp[i]['gp25'],bottom=int(no<len(g)//3),personal3=pp[i]['individual'],triple3=int(pos!='G' and vec[23:26]==bytes([73]*3))))
        print(lg,pos,len(g),'bottom',len(g)//3,'73x3',sum(a['triple3']*a['bottom'] for a in cohorts if (a['league'],a['position'])==(lg,pos)))
    csvout('Cohorts',cohorts)
    # Preserve the record_id trace and count units separately from dependent metrics.
    source={x['record_id']:x for x in old('SkillSources')}
    sets=[{(x['id'],x['skill'])for x in old(t)} for t in ('SkillEvidence','SkillWeights','SkillConfidence')]
    assert len(sets[0])==123540 and sets[0]==sets[1]==sets[2]
    assert all((x['id'],x['skill']) in sets[0] for x in old('MissingData') if x.get('skill'))
    refs={ref for x in old('SkillEvidence')for ref in json.loads(x['sources'])}
    print('sources',len(source),'unused',len(source.keys()-refs),'dangling',len(refs-source.keys()))
    used={(sample[0],x['feature'])for x in old('Observations')for sample in json.loads(x['samples'])}
    units=set(); events=set();parents=set();cnt=Counter()
    def registry():
        for table in ('PlayerSeasons','PlayerTracking','PlayerGameStats'):
            for r in old(table):
                i=r['id'];lg=r['observedLeague'];y=r['season'];stage=r['stage']
                assert y<=2025 and i not in Q and str(r.get('date') or '')<'2026-08-01'
                key=f'{i}/{y}/{lg}'
                game=r.get('game') or r.get('game_id')
                if game:
                    events.add((lg,y,stage,game));units.add((rid(i),lg,y,stage,game))
                    key+=f'/{stage}/{game}'
                elif 'metric' in r:key+='/'+r['metric']
                parents.add((rid(i),lg,y,stage))
                cnt[table]+=1
                yield dict(id=i,rating_id=rid(i),league=lg,season=y,stage=stage,table=table,record_id=key,period=r['observed'],
                    provider=r['source'],primary=f'{lg}/{y}/{stage}/'+str(game or 'season'),metric=r.get('metric') or '|'.join(k for k,v in r.items()if type(v)in (int,float) and k!='season'),
                    unit=r.get('unit','counts; time=s'),published=r.get('published'),retrieved=r['retrieved'],v3_cited=key in refs,
                    gap=r.get('excluded') or ('no ice time' if table=='PlayerSeasons' and not r.get('seconds') else ''))
    dump('Registry',registry())
    print(cnt,'player games',len(units),'events',len(events),'person competitions',len(parents),'metric samples',len(used))
    (L/'baseline.json').write_text(js(dict(cnt,player_games=len(units),events=len(events),windows=len(parents),features=len(used),unused_sources=len(source.keys()-refs),cohorts=sha(L/'Cohorts.csv'))))
def additions():
    snap=ROOT/'Data-G31-v2/private/baseline/snapshot/observations.csv'
    archive=[];picks={};drop=Counter()
    for a in load(snap):
        i=a['player_id']
        if i not in people or i in Q or a['league'] not in ('MHL','AHL') or a['source_season']!='2025/26':continue
        if a['role']!=people[i]['position'] or a['observed_on']>='2026-08-01':
            drop['identity/date']+=1;continue
        # AHL links lacking a full date cannot be promoted just by matching the year.
        if a['league']=='AHL':
            drop['AHL-year-only']+=1;continue
        if a['feed']!='series' and 'dob/roster' not in a['match_rule']:continue
        archive.append(a)
        if a['feed'] in ('SM','M25') and (i not in picks or a['feed']=='M25'):picks[i]=a
    csvout('JuniorRecords',archive)
    out=[]
    for i,a in sorted(picks.items()):
        full=a['feed']=='M25'
        out.append(dict(id=i,season=2025,observedLeague='MHL',stage='REG',team=a['team'],role=a['role'],
            gp=a['games'],goals=a['goals'],assists=a['assists'],plusMinus='',pim='',shots=a['shots'],
            draws=a['draws'],drawsWon=a['wins'],ppGoals='',shGoals='',seconds=a['seconds'],hits=a['hits'],
            blocks=a['blocks'],takeaways=a['takeaways'],intercepts=a['intercepts'],saves='',shutouts='',
            source=a['reference'],partial=int(not full),novel=1))
    csvout('InitialSeasons',out)
    have={rid(r['id']) for r in old('PlayerSeasons') if r['gp']}
    print('MHL',len(archive),len(picks),sum(not r['partial'] for r in out),'without previous season',len(set(map(rid,picks))-have),drop)
    print('sha256',sha(snap),sha(L/'InitialSeasons.csv'))
if __name__=='__main__':freeze();additions()
