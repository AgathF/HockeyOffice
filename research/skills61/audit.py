"""PlayerSkills 6.1. Reconcile all skater seasons before calculating any rating."""
import csv, json, hashlib, sys
from pathlib import Path
from collections import Counter, defaultdict

ROOT=Path(__file__).resolve().parent
H=ROOT.parents[2]
L=ROOT/'local'
V3=H/'Research-PlayerSources-v3/research/sources3/local'
V6=H/'Research-PlayerSkills-v6/research/skills6/local/tables'
NHL=H/'Research-NHL-v3/research/nhl'
V4=H/'Research-PlayerSkills-v4/research/skills4/local'
YEARS=(2021,2022)
assert __debug__

def csvrows(f):
    with f.open(encoding='utf-8-sig',newline='') as h:
        yield from csv.DictReader(h)
def jsonrows(f):
    with f.open(encoding='utf-8-sig') as h:
        yield from map(json.loads,h)
def output(name,rows):
    rows=list(rows)
    with (L/(name+'.csv')).open('w',encoding='utf-8',newline='') as h:
        w=csv.DictWriter(h,fieldnames=list(rows[0]),lineterminator='\n')
        w.writeheader()
        w.writerows(rows)
def indexed(rows,key):
    result={}
    for x in rows:
        k=key(x)
        assert k not in result,k
        result[k]=x
    return result
def asint(x):
    if x in (None,'','-'):return None
    n=float(x)
    assert n>=0 and n.is_integer()
    return int(n)
def digest(f):
    with f.open('rb') as h:return hashlib.file_digest(h,'sha256').hexdigest()
def github_file(f,expected):
    raw=f.read_bytes()
    options=[raw,raw.replace(b'\r\n',b'\n').replace(b'\n',b'\r\n')]
    assert any(hashlib.sha1(f'blob {len(b)}\0'.encode()+b).hexdigest()==expected for b in options),f
def pair(r):
    return int(r['season']),r['playerId']

def risk():
    base=list(csvrows(V3/'validation/comparison.csv'))
    data=list(jsonrows(V3/'tables/ValidationComparison.jsonl'))
    assert len(base)==len(data)==1820
    idx=indexed(data,lambda x:(x['season'],x['rating_id']))
    for r in base:
        v=idx[int(r['season']),r['rating_id']]
        assert all((float(v[k])==float(r[k]) if k=='blocks_per100' else str(v[k])==r[k]) for k in r)
    b=[r for r in data if r['season'] in YEARS and r['gp_match']]
    cases=[x for x in b if not x['count_ok']]
    strict=[x for x in b if x['club_pos_gp'] and x['time_ok']]
    assert (len(b),len(cases),len(strict),sum(1-x['count_ok'] for x in strict))==(1141,909,1106,879)
    assert all(x['blocks_mp']>x['blocks_ice'] for x in cases)
    assert sum(x['blocks_mp']-x['blocks_ice'] for x in cases)==9176
    ids={x['rating_id'] for x in cases}
    people=[x for x in jsonrows(V6/'Profiles6.jsonl') if x['rating_id'] in ids]
    assert len(set(x['id'] for x in people))==len(ids)==536
    assert Counter(x['league'] for x in people)=={'NHL':528,'KHL':8}
    assert sum(x['overall']>=80 for x in people)==418
    output('risk',(dict(rating_id=x['rating_id'],season=x['season'],old_blocks=x['blocks_ice'],
                        new_blocks=x['blocks_mp'],club=x['club'],GP=x['gp_ice']) for x in cases))
    return {(x['season'],x['rating_id'][3:]) for x in cases}

def reconcile():
    cases=risk()
    profiles={x['rating_id']:x for x in jsonrows(V6/'Profiles6.jsonl')}
    samples=indexed((x for x in jsonrows(V4/'FeatureSamples.jsonl') if x['metric']=='blocks60'
                     and x['lg']=='NHL' and x['year'] in YEARS),lambda x:(x['year'],x['ref'].split('/')[0][3:]))
    assert len(samples)==1625
    manifest=json.loads((NHL/'sources.json').read_text('utf-8-sig'))
    registry={x['source']:x for x in jsonrows(V3/'tables/Registry.jsonl')}
    orig={};mp={};links={};games={};orphans=[]
    for y,blob in zip(YEARS,['99c8c4e7d97283bd44d4d3a35e87b00167264bdb','5cc33a6d796717396fb645fa90152d6a2625808d']):
        sched=L/f'games_{y}{y+1}.csv'
        github_file(sched,blob)
        games.update(indexed(csvrows(sched),lambda r:r['game_id']))
        filename=f'{y}-{y+1}_skater_data.csv'
        meta=next(r for r in manifest if r['file']==filename)
        file=NHL/'local/NHL-Opening-v3/raw/v1'/filename
        assert digest(file)==meta['sha256']
        for n,r in enumerate(csvrows(file),2):
            k=(y,r['PlayerID'])
            if not k[1]:
                orphans.append(dict(season=y,alias=r['playerStripped'],gp=r['GP'],blocks=r['Shots Blocked'],
                                    url=meta['source_url']+f'#L{n}',decision='Нет ID в строке. Не присоединять по имени.'))
                continue
            assert k not in orig
            orig[k]=r
            links[k]=meta['source_url']+f'#L{n}'
        for r in csvrows(V3/f'validation/raw/mp{y}.csv'):
            k=pair(r)
            assert k[0]==y and r['situation']=='all' and k not in mp
            assert r['sha'] in registry['PS3-MP-'+str(y)]['version']
            mp[k]=r
    output('orphan',orphans)
    assert len(orphans)==4
    github_file(L/'player_seasons.csv','83404c7e6d763950b5d688256ea06af56b86b980')
    real=indexed(csvrows(L/'player_seasons.csv'),lambda r:(int(r['seasonId'][:4]),r['playerId']))
    control=[r for r in csvrows(V3/'validation/comparison.csv') if r['season']=='2023' and not int(r['count_ok'])]
    assert len(control)==1 and real[2023,control[0]['rating_id'][3:]]['blockedShots']==control[0]['blocks_mp']
    output('control23',[dict(control[0],nhl_blocks=33,decision='Контроль 2023/24 вне двух сезонов. Сохранено 34.')])
    bygame=indexed(csvrows(L/'origin/games.csv'),lambda x:x['gameid'])
    assert games.keys()==bygame.keys() and len(games)==2624
    box=indexed(csvrows(L/'events/seasons.csv'),pair)
    assert orig.keys()==box.keys() and len(box)==1955 and mp.keys()<=box.keys()
    assert {k for k in real if k[0]==2022}=={k for k in box if k[0]==2022}
    zero=Counter(); omitted=Counter(); played=Counter(); pos=defaultdict(set)
    checked=Counter()
    for r in csvrows(L/'events/box.csv'):
        k=pair(r)
        g=games[r['gameid']]
        assert g['date']==r['gameDate'] and (g['home'],g['away'])==(r['home'],r['away'])
        assert g['venue']==bygame[r['gameid']]['venue']
        pos[k].add('D' if r['position']=='D' else 'F')
        checked[k]+=1
        if int(r['seconds'])==0:
            assert int(r['shifts'])==int(r['blockedShots'])==0
            zero[k]+=1
        else:played[k]+=1
        omitted[k]+=int(r['blockedShots'])*int(bygame[r['gameid']]['drop'])
    assert sum(zero.values())==8 and sum(checked.values())==94424
    results=[]
    for k,b in sorted(box.items()):
        y,i=k
        x=orig[k]
        m=mp.get(k,{})
        n=real.get(k,{})
        s=samples.get(k,{})
        model=s.get('rating_id','')
        club=profiles.get(model,{})
        old=asint(x['Shots Blocked'])
        target=asint(b['blockedShots'])
        other=asint(m.get('shotsBlockedByPlayer'))
        nhl=asint(n.get('blockedShots'))
        gp=asint(x['GP'])
        assert checked[k]==int(b['gp']) and (gp is None or gp==played[k])
        if n:assert asint(n['gamesPlayed'])==played[k] and target==nhl
        if s:assert abs(s['value']*s['n']/60-old)<0.0001
        if k in cases:assert model=='nhl'+i and old<other
        delta=target-old if old!=None else None
        residual=delta-omitted[k] if old!=None else None
        assert residual in (0,1,None)
        results.append(dict(rating_id='nhl'+i,model_id=model,season=y,name=club.get('name',x['Player']),
          clubs=b['clubs'],trade=int('|' in b['clubs']),gp_ice=gp,gp_mp=asint(m.get('games_played')),gp_box=played[k],
          sec_ice=round(float(x['TOI'])*60) if x['TOI'] else None,sec_mp=asint(m.get('icetime')),sec_box=int(b['seconds']),
          sec_sample=round(s['n']*60,4) if s else None,old_blocks=old,mp_blocks=other,box_blocks=target,
          event_blocks=None,nhl_blocks=nhl,checked_games=checked[k],new_blocks=old,confirmed=0,risk=int(k in cases),
          decision='Ждёт сверки',reason='',source='PS-A05 BOX'+(' MP' if m else '')+(' REAL' if n else ''),
          original_club=x['Team'],original_position=x['Position'],box_position='|'.join(sorted(pos[k])),
          gp_zero=zero[k],home_blocks=int(b['home_blocks']),away_blocks=int(b['away_blocks']),
          missed_blocks=omitted[k],residual=residual,attempts_blocked=asint(n.get('shotAttemptsBlocked')),
          onice_blocks=asint(m.get('OnIce_A_blockedShotAttempts')),league=club.get('league',''),id=club.get('id',''),
          old_url=links[k],mp_url=registry['PS3-MP-'+str(y)]['url']+'#L'+m['line'] if m else ''))
    assert sum(x['risk'] for x in results)==909
    assert sum(x['residual']==1 for x in results)==2
    print(Counter((r['season'],r['old_blocks']!=r['box_blocks'],r['risk']) for r in results))
    return results

if __name__=='__main__':
    output('screen',reconcile())
