"""Build the frozen historical stage. The optional update runs only AFTER sealing this output."""
import argparse, csv, hashlib, importlib, os, sys
from collections import Counter, defaultdict
from datetime import date
from statistics import mean
from model import *
from validation import validate
from potential import baseline
from audit import base, export
import scale
L=HERE/'local'
OUT=L/'HockeyOffice-PlayerSkills-v3'
RAW=L/'stage'
NHL2=KHL/'Research-NHL-v2/research/nhl/local/NHL-Opening-v2/exports/csv'
DATE='2026-08-01'
FETCH='2026-12-18'
SLOTS=('LW','C','RW','LD','RD','G')
def digest(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def save(name,rows,folder=RAW):
    folder.mkdir(exist_ok=True,parents=True)
    file=folder/(name+'.jsonl')
    with file.with_suffix('.tmp').open('w',encoding='utf8',newline='\n') as f:
        for r in rows:f.write(js(r)+'\n')
    file.with_suffix('.tmp').replace(file)
def read(name,folder=RAW):
    with (folder/(name+'.jsonl')).open(encoding='utf8') as f:return [json.loads(l) for l in f]
def load_inputs():
    import nhl,ru,khl
    people,seasons,games=ru.load()
    if (HERE/'khl/roster.py').exists():
        from khl.roster import load as roster
        byid={p['id']:p for p in people}
        for r in roster():
            p=byid[r['id']]
            if p['league']!='KHL' or p['identityStatus'].startswith('PAIR_REVIEW'):continue
            assert r['published']<DATE and r['source']
            if p.get('club') and p['club']!=r['club']:
                p.update(club=None,contractThrough=None,registrationStatus='conflict_review',
                    registrationSource=p['registrationSource']+' | '+r['source'])
            elif not p.get('club') and p['registrationStatus']!='conflict_review':
                p.update(club=r['club'],registrationSource=r['source'],registrationPublished=r['published'],
                    registrationStatus='dated_report',contractThrough=r.get('contractThrough'))
    pn,sn,tn,gn=nhl.load()
    tracking=khl.extra()+tn
    seasons+=sn;games+=gn;people+=pn
    if (HERE/'scale/prospects.py').exists():
        from scale import prospects
        seen={(r['id'],r['season']) for r in sn}
        for r in prospects.load():
            if (r['id'],r['season']) not in seen:seasons.append(dict(r,junior=True))
    return people,seasons,tracking,games,nhl.load.audit

def check_dates(r):
    if not isinstance(r['season'],int) or not 1980<=r['season']<=2025:raise ValueError('Season after historical cutoff')
    for f in ('date','observed','event_date'):
        s=str(r.get(f) or '')
        if re.match(r'\d{4}-\d\d-\d\d',s) and s[:10]>=DATE:raise ValueError(f'Observation outside window {s}')
    if not r.get('source'):raise ValueError('Missing source '+str(r)[:180])
def prep(people,seasons,tracking,games):
    person={p['id']:p for p in people}
    assert len(person)==len(people)
    for p in people:
        assert p['position'] in ('G','F','D') and p['league'] in ('KHL','NHL','VHL')
        p['as_of']=DATE
        p['canonical_id']=p['id']
        p['retrieved']=p.get('retrieved') or FETCH
        if p.get('club'):
            dt=p.get('registrationPublished') or p.get('contract_published')
            assert dt and dt<=DATE,(p['id'],dt)
        if p.get('nhl_id') and p['league']!='NHL':
            other=person['nhl'+str(p['nhl_id'])]
            if other.get('existing_id')==p['id'] and p['birth']==other['birth'] and p['position']==other['position']:
                p['canonical_id']=other['id']
    full_keys={(person[r['id']]['canonical_id'],r['season'],r['observedLeague']) for r in seasons if not r.get('junior')}
    seen=set()
    for r in seasons+tracking+games:
        check_dates(r)
        assert r['id'] in person
        r.setdefault('retrieved',FETCH)
        r.setdefault('published',None)
        r.setdefault('observedLeague',person[r['id']]['league'])
        r.setdefault('stage','RS')
        r.setdefault('observed',r.get('date') or f"{r['season']}/{r['season']+1} {r['stage']}")
    for r in seasons:
        k=r['id'],r['season'],r['observedLeague']
        if r.get('junior') and (person[k[0]]['canonical_id'],*k[1:]) in full_keys:r['excluded']='full_season_present'
        assert k not in seen,k
        seen.add(k)
        assert r['gp']>=0
        r['record_id']=recid(*k)
    tied=defaultdict(list)
    for p in people:tied[p['canonical_id']].append(p)
    # One underlying hockey player, one representative chosen before reading any future feed.
    minutes=defaultdict(float)
    for r in seasons:
        if not r.get('junior') and r['observedLeague']==person[r['id']]['league'] and r['season']>=2021:
            minutes[r['id']]+=(r.get('seconds') or r['gp']*750)*(.35**(2025-r['season']))
    for group in tied.values():
        rep=max(group,key=lambda p:(minutes[p['id']],p['league']!='NHL'))
        for p in group:p['rating_id']=rep['id']
    track=defaultdict(dict)
    for r in tracking:
        if r['stage']!='RS':continue
        k=r['id'],r['season'],r['observedLeague']
        assert r['metric'] not in track[k]
        if r['metric'].startswith('shootout') and any(v.get('shootoutAttempts') for v in seasons if v['id']==r['id']):
            r['excluded']='season_attempts_available'
            continue
        track[k][r['metric']]=r
    gamegroups=defaultdict(list)
    for r in games:
        if r['stage']=='RS' and r.get('date') and r.get('seconds') and person[r['id']]['position']!='G':
            gamegroups[r['id'],r['season'],r['observedLeague']].append(r)
    for r in seasons:
        group=gamegroups[r['id'],r['season'],r['observedLeague']]
        if len(group)<.85*r['gp'] or len(group)<20:continue
        by_day=sorted([(date.fromisoformat(g['date']),g['seconds']) for g in group])
        short=[];other=[]
        for (d0,_),(d1,n) in zip(by_day,by_day[1:]):
            (short if (d1-d0).days==1 else other).append(n)
        if len(short)>=4 and len(other)>=10:
            r.update(shortRestGP=len(short),shortRestRate=round(mean(short)/mean(other)-1,6))
    return person,track

def recid(i,y,lg):return f'{i}/{y}/{lg}'
TRACK_INPUTS={
    'speed':'speed_kmh','power':'shot_kmh','dist':'distance_m distance_km60','bursts':'bursts32 bursts_20plus',
    'control':'carrying_m','accuracy':'pass_pct','pass_rate':'passes','accel':'accelerations','duels':'battles_won',
    'traffic':'screens','gsax60':'gsax','ixg':'xg','finish_xg':'xg','captain':'captain alternate','oz':'oz_time_ev',
    'inner':'crease_sog','so':'shootoutAttempts shootoutWon','g_so':'shootoutAttempts shootoutWon',
    'close':'g_near_sa g_near_saves','side':'g_sharp_sa g_sharp_saves','deep':'g_point_sa g_point_saves','mid':'g_mid_sa g_mid_saves'}
def links(chosen,tracked,i):
    refs={'identity:'+i}
    for f,v in chosen.items():
        for obs in v[3]:
            key=obs[0]
            refs.add(key)
            for field in TRACK_INPUTS.get(f,'').split():
                extra=key+'/'+field
                if extra in tracked:refs.add(extra)
    return js(sorted(refs))
def positions(p):
    fit=p.get('positionFit') or '??????'
    values={s:int(c) if c.isdigit() else None for s,c in zip(SLOTS,fit)}
    raw=p.get('position_raw')
    if p['position']=='G':values=dict(zip(SLOTS,(0,0,0,0,0,3)))
    else:
        values['G']=0
        key={'L':'LW','R':'RW'}.get(raw,raw)
        if key in SLOTS[:5] and values[key] is None:values[key]=3
    return dict(id=p['id'],hand=p.get('hand'),source=p.get('positionSource') or p['source'],**values)
def source_table(person,seasons,tracking):
    for p in person.values():
        for prefix,field in [('physical','physicalSource'),('identity','source')]:
            yield dict(record_id=prefix+':'+p['id'],id=p['id'],type=prefix,source=p.get(field) or p['source'],
                observed='2025/26' if prefix=='physical' and p.get('physicalSource') else p.get('observed') or DATE,
                published=p.get('published'),retrieved=p.get('retrieved'))
    for r in seasons+tracking:
        code=r.get('record_id') or recid(r['id'],r['season'],r['observedLeague'])+'/'+r['metric']
        yield dict(record_id=code,id=r['id'],type='track' if 'metric' in r else 'season',
            observed=r['observed'],published=r['published'],retrieved=r['retrieved'],source=r['source'],
            extras=js({k:v for k,v in r.items() if k.lower().endswith('source') and k!='source'}))
def make_records(person,seasons,track):
    result=defaultdict(list);samples=[]
    for r in seasons:
        i=r['id'];p=person[i];lg=r['observedLeague'];y=r['season']
        if y<2021 or not r.get('gp') or r.get('excluded'):continue
        ff=features(r,p,track.get((i,y,lg),{}))
        samples.append(((lg,p['position'],y),ff))
        result[p['canonical_id']].append((lg,y,ff,r['record_id']))
    keys={(r['id'],r['season'],r['observedLeague']) for r in seasons}
    for (i,y,lg),tr in track.items():
        if (i,y,lg) not in keys and 'captain' in tr:
            p=person[i]
            result[p['canonical_id']].append((lg,y,features({},p,tr),recid(i,y,lg)+'/captain'))
    return result,samples

def current(p,roles,sg):
    """Keep the game role score and the independent assessment of on-ice performance separate."""
    pos=p['position']
    if pos=='G':
        components=[(.64,'gsax60 sv junior_sv'),(.12,'g_danger near'),(.14,'starts goaltime'),(.10,'pk')]
    elif pos=='D':
        components=[(.31,'ice'),(.24,'a assists_game junior_a'),(.12,'g goals_game junior_g'),(.12,'xgf'),
                    (.10,'take intercept'),(.07,'blocks60'),(.04,'sog')]
    else:
        components=[(.28,'g goals_game junior_g'),(.27,'a assists_game junior_a'),(.20,'ice'),
                    (.10,'ixg sog'),(.09,'xgf'),(.06,'take intercept')]
    selected={}
    for w,keys in components:
        key=next((k for k in keys.split() if k in sg),None)
        if key:selected[key]=w
    z=sum(sg[k][0]*sg[k][1]*w for k,w in selected.items())
    anchor={'G':{'KHL':73,'NHL':75,'VHL':71},'S':{'KHL':73,'NHL':77,'VHL':68}}['G' if pos=='G' else 'S'][p['league']]
    trust=sum(sg[k][1]*w for k,w in selected.items())
    role=roles[pos]
    target=clamp(anchor+14*z,40,98)
    mix=min(.65,trust*1.12)
    return dict(role_score=role,performance=round(target,3),performance_weight=round(mix,5),
                components=js(selected),overall=round(role*(1-mix)+target*mix,2))

def contrasts(skills):
    trusted=sorted((k for k,v in skills.items() if v[2]>=.32),key=lambda k:skills[k][0])
    if len(trusted)<3:return None,None
    center=statistics.median(skills[k][0] for k in trusted)
    strengths=[k for k in trusted[::-1] if skills[k][0]>=center+2][:3]
    weaker=[k for k in trusted if skills[k][0]<=center-2][:3]
    return '|'.join(strengths) or None,'|'.join(weaker) or None

def profile(p,records,norm):
    """Pure single-person scoring, with frozen reference cohorts."""
    sg=signals(p,records,norm)
    scores=list(rate(p,sg))
    skills={k:(value,cat,c) for k,value,cat,c,*_ in scores}
    roles={k:round(sum(skills[s][0]*v for s,v in factors.items())/100,2)
           for k,(label,factors) in ROLES.items() if set(factors)<=set(skills)}
    role=sorted([k for k in roles if k not in ('F','D','G','captain','load')],key=lambda k:-roles[k])
    strength=current(p,roles,sg)
    overall=strength['overall']
    n=sum(v[1]!='E' for v in skills.values())
    strengths,weaker=contrasts(skills)
    confidence=round(mean(v[2] for v in skills.values()),4)
    header=dict(id=p['id'],person=p['canonical_id'],name=p['name'],league=p['league'],position=p['position'],
        age=age(p),club=p.get('club'),status=p.get('roster_status') or p.get('registrationStatus'),
        **strength,individual=n,skills=len(scores),confidence=confidence,
        best_roles='|'.join(role[:2]) if n>=4 else None,strengths=strengths,
        limitations=weaker,as_of=DATE,import_mode='host_review_only')
    return header,roles,skills,scores,sg
def compute(people,seasons,tracking,games,shot_audit):
    person,track=prep(people,seasons,tracking,games)
    records,samples=make_records(person,seasons,track)
    norm=standards(samples)
    print('Time split',flush=True)
    test,projections,fits,stability=validate(person,seasons,track)
    tables=defaultdict(list)
    tables.update(PlayerIdentity=people,PlayerSeasons=seasons,PlayerGameStats=games,PlayerTracking=tracking,
        SkillSources=list(source_table(person,seasons,tracking)),LeagueTranslations=scale.load(),
        ModelValidation=test,Projections=projections,FittedModels=fits,ShotValidation=[shot_audit],Stability=stability)
    for (lg,pos,y,f),(mu,sd,n) in norm.items():
        tables['Standards'].append(dict(league=lg,position=pos,season=y,feature=f,center=mu,scale=sd,n=n))
    for k,(idx,label,g) in SKILLS.items():
        tables['SkillDictionary'].append(dict(skill=k,idx=idx,label=label,domain=g,spec=SPEC[k],
            direct=k in DIRECT,weak_proxy=k in WEAK))
        for pos in ('G',) if k.startswith('g_') else ('F','D'):
            peak,slope=curves(k,pos)
            tables['AgeCurves'].append(dict(skill=k,position=pos,peak=peak,decline_after=peak+3,
                annual_risk=slope,basis='scenario prior'))
    for f,(mu,sd,k,q,units,fixed) in REF.items():
        tables['Features'].append(dict(feature=f,center=mu,scale=sd,half_exposure=k,quality=q,unit=units,fixed=fixed))
    by_key={(r['id'],r['season'],r['observedLeague']):r for r in seasons if not r.get('junior')}
    tracked={r['record_id'] for r in tables['SkillSources'] if r['type']=='track'}
    packets=[]
    print('Individual estimates',flush=True)
    for p in people:
        i=p['id'];lg=p['league'];pos=p['position']
        recs=records[p['canonical_id']]
        representative=person[p['rating_id']]
        header,roles,skills,scores,sg=profile(representative,recs,norm)
        header.update(id=i,name=p['name'],league=lg,club=p.get('club'),rating_id=p['rating_id'],
            status=p.get('roster_status') or p.get('registrationStatus'))
        current=by_key.get((i,2025,lg),{})
        header['gp25']=current.get('gp')
        header['evidence_seasons']=len(recs)
        tables['OpeningProfiles'].append(header)
        tables['PlayerRoles'].append(dict(id=i,**roles))
        loc=positions(p)
        packets.append(dict(**loc,league=lg,position=pos,skills=skills))
        tables['PlayerPositions'].append(loc)
        tables['PlayerPhysical'].append(dict(id=i,height_cm=p.get('height'),weight_kg=p.get('weight'),source=p.get('physicalSource') or p['source']))
        rid,rlg=representative['id'],representative['league']
        b=baseline(representative,header['overall'],header['confidence'],by_key.get((rid,2025,rlg),{}),by_key.get((rid,2024,rlg),{}))
        tables['BaselinePotential'].append(dict(b,id=i,rating_id=rid))
        for f,(z,rel,v) in sg.items():
            tables['Observations'].append(dict(id=i,feature=f,z=round(z,7),reliability=round(rel,7),samples=js(v)))
        for k,value,cat,c,low,high,w,mu,target,chosen in scores:
            row=dict(id=i,skill=k)
            tables['GoalieSkills' if pos=='G' else 'PlayerSkills'].append(dict(row,value=value,category=cat))
            tables['SkillWeights'].append(dict(row,individual=w,group=round(1-w,6),prior=mu,signal=target))
            tables['SkillConfidence'].append(dict(row,confidence=c,low=low,high=high))
            tables['SkillEvidence'].append(dict(row,category=cat,inputs=js({f:v[0] for f,v in chosen.items()}),
                sources=links(chosen,tracked,rid),
                formula=SPEC[k],sample_sizes=js({f:round(sum(s[2] for s in v[3]),3) for f,v in chosen.items()})))
            if cat=='E':
                tables['MissingData'].append(dict(row,reason='no suitable signal' if not any(t.lstrip('-') in sg for term in SPEC[k].split() for t in term.split(':')[1].split(',')) else 'insufficient reliability'))
        for field in ('club','height','weight','hand'):
            if not p.get(field):tables['MissingData'].append(dict(id=i,field=field,reason='unconfirmed at cutoff'))
    tables['Coverage']=coverage(tables,person)
    print('CSV preflight',export.write(OUT/'csv',packets),flush=True)
    for name,rows in tables.items():
        assert rows,name
        save(name,rows)
    seal={k:digest(RAW/(k+'.jsonl')) for k in tables}
    (L/'historical.json').write_text(js(seal),encoding='utf8')
    print({k:len(v) for k,v in tables.items()})
    return tables
def coverage(tables,person):
    old=Counter()
    for r in base.coverage():old[r['league'],r['skill'],r['category']]=r['count']
    import nhl
    for r in nhl.read(nhl.O2/'SkillCoverage.csv'):
        for c,fields in [('A',['direct']),('B',['proxy']),('E',['age','group'])]:
            old['NHL',r['skill'],c]=sum(int(r[x]) for x in fields)
    new=Counter((person[r['id']]['league'],r['skill'],r['category']) for k in ('PlayerSkills','GoalieSkills') for r in tables[k])
    out=[]
    for lg in ('KHL','VHL','NHL'):
        for k in SKILLS:
            rec=dict(league=lg,skill=k,label=SKILLS[k][1])
            for nm,counts in [('before',old),('after',new)]:
                for c in 'ABCDE':rec[nm+'_'+c]=counts[lg,k,c]
            assert sum(old[lg,k,c] for c in 'ABCDE')==sum(new[lg,k,c] for c in 'ABCDE'),rec
            out.append(rec)
    return out
def update():
    # The second pass reads historical outputs only. Verify historical hashes before and after.
    from potential import adjust
    seal=json.loads((L/'historical.json').read_text())
    def check():
        for k,v in seal.items():assert digest(RAW/(k+'.jsonl'))==v,k
    check()
    import ru
    feeds={'KHL':ru.future()}
    for lg in ('vhl','nhl'):
        if (HERE/lg/'future.py').exists():feeds[lg.upper()]=importlib.import_module(lg+'.future').load()
    index={}
    for lg,rows in feeds.items():
        for r in rows:
            key=lg,r['id']
            if key in index or r['season']!=2026:raise ValueError(key)
            index[key]=r
    old={(r['observedLeague'],r['id']):r for r in read('PlayerSeasons') if r['season']==2025 and not r.get('junior')}
    if feeds.get('NHL'):
        from nhl.future import goalie_before
        definitions={r['id']:r for r in goalie_before()}
        for (lg,i),r in old.items():
            if lg=='NHL' and 'saves' in r:
                for k in ('high_danger_saves','high_danger_shots_against'):r.pop(k,None)
                if i in definitions:r.update(definitions[i])
    people={p['id']:p for p in read('PlayerIdentity')}
    final=[]
    for b in read('BaselinePotential'):
        p=people[b['rating_id']];key=p['league'],p['id']
        r=adjust(b,p,old.get(key),index.get(key))
        assert not r['delta'] or .10<=r['future_weight']<=.15 and .85<=r['original_weight']<=.90
        assert abs(r['adjusted']-r['original']-r['delta'])<1e-6
        final.append(r)
    save('PlayerPotential',final)
    check()
    print('Isolated input', {lg:len(v) for lg,v in feeds.items()},'changed persons',Counter(people[r['id']]['league'] for r in final if r['delta'] and r['id']==r['rating_id']))
    print('Frozen tables unchanged:',len(seal))
if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--update-only',action='store_true')
    args.add_argument('--historical-only',action='store_true')
    opt=args.parse_args()
    if not opt.update_only:compute(*load_inputs())
    if not opt.historical_only:update()
