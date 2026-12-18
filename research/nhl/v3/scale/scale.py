"""Age-aware cross-league indicators. Python 3.12 standard library, offline."""
from __future__ import annotations
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from statistics import mean, median, pstdev
from math import exp, log, isfinite
import os, csv, sys, hashlib

HERE = Path(__file__).resolve().parent
VERSION = "G8.1.3-scale.1"
DAY = '2026-08-01'
BANDS = ('18-22', '23-26', '27-30', '31+')
LEAGUES = ('NHL', 'KHL', 'AHL', 'SHL', 'Liiga', 'VHL', 'ECHL', 'MHL')
UNITS = dict(attack="smoothed_points/game", shooting="shots/60", defense="blocks/60",
             physical="hits/60", goaltending="save_pct_100", speed="km/h")
FIELDS = dict(shooting='shots', defense='blocks', physical='hits')
INP_HASH = {
    "baseline/snapshot/observations.csv":"6fdb3e298417ebbe3e12120a9c35934c2a0b491ec1785302da85e0c3270de95e",
    "verified/strict/id-map.csv":"c0a2413a3f14747285bde449bcac34613adf45dccac26112c389073224bfb743"
}
COHORT_HASH = "faf80da1869eba6de3b66632df76bc1c13525c7d0624f5902cd46bb0bf770e88"


def age(dob, year):
    born = date.fromisoformat(dob)
    return year - born.year - int((born.month, born.day) > (8, 1))


def band(a):
    return 'U18' if a < 18 else '18-22' if a < 23 else '23-26' if a < 27 else '27-30' if a < 31 else '31+'


def read(path, sep=';'):
    with path.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=sep))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(path, data, table=True):
    rows = list(data)
    if not rows:
        raise ValueError(f'empty table {path}')
    names = list(dict.fromkeys(k for row in rows for k in row))
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open('w', encoding='utf-8-sig', newline='') as f:
        w = csv.DictWriter(f, fieldnames=names+(['model', 'as_of'] if table else []),
                           delimiter=';', lineterminator='\n')
        w.writeheader()
        for row in rows:
            fmt = {}
            for k, v in row.items():
                if isinstance(v, float):
                    if not isfinite(v):
                        raise ArithmeticError(k)
                    v = round(v, 7)
                fmt[k] = v
            if table:
                fmt.update(model=VERSION, as_of=DAY)
            w.writerow(fmt)
    print(path.stem, len(rows))


def freeze(g31, file):
    """Project the minimal private input, keeping unmatched AHL records anonymous."""
    for rel, expected in INP_HASH.items():
        if digest(g31/rel) != expected:
            raise ValueError('G31 input changed: '+rel)
    identity = {x['player_id']:x for x in read(g31/'verified/strict/id-map.csv', ',')}
    cohort = []
    for r in read(g31/'baseline/snapshot/observations.csv', ','):
        if r['feed'] not in ('A25','SM','S25'):
            continue
        if r['source_season'] != '2025/26' or r['precision']!='season':
            raise ValueError('invalid season')
        who = identity.get(r['player_id'])
        if r['feed']=='A25':
            who = None   # name/year match alone is insufficient to identify an AHL player
        if who and (who['age_status']!='identity_only' or who['game_position']!=r['role']):
            who = None
        keep = ('rec_id','feed','league','reference','role','games','seconds','goals',
                'assists','shots','saves','blocks','hits')
        cohort.append(dict({k:r[k] for k in keep}, player_id=who['player_id'] if who else '',
                           age=who['age_ref'] if who else '', source_season=r['source_season']))
    write(file,cohort,False)
    print('cohort SHA256', digest(file))


def get_cohort(out):
    options=[out.parent.parent/'raw/scale/cohort.csv', HERE/'private/cohort.csv']
    if os.getenv('SCALE_COHORT'):
        options.insert(0,Path(os.environ['SCALE_COHORT']))
    found=next((x for x in options if x.is_file()),None)
    if not found:
        found=options[0]
        freeze(Path(os.getenv('G31_PRIVATE','F:/KHL/Data-G31-v2/private')),found)
    if digest(found)!=COHORT_HASH:
        raise ValueError('cohort.csv SHA mismatch')
    return read(found)


def fnum(v):
    return float(v) if v not in (None, '') else None


def number(r,k):
    return fnum(r.get(k))


def ppg(points, gp, pos):
    return (points + 6*(.45 if pos=='F' else .27)) / (gp+6)


def extension(src, players):
    """Add hand-checked adjacent regular seasons only. No roster or rights changes."""
    extra = {}
    years = defaultdict(set)
    for r in read(HERE/'extra.csv'):
        i,y = r['nhl_id'],int(r['year'])
        assert (i,y) not in extra and 2013<=y<=2025
        if i in players:
            p=players[i]
            assert p['birth_date']==r['birth_date']
            assert r['position']==(p['position'] if p['position'] in ('D','G') else 'F')
        else:
            assert r['position'] in ('G','D') and r['birth_source'].startswith('https://')
        extra[i,y]=r
        if r['league']=='KHL':
            years[i].update([y-1,y+1])
    for r in read(src/'SeasonStats.csv'):
        i,y=r['nhl_id'],int(r['season'][:4])
        if i not in years or y not in years[i] or r['game_type']!='2' or r['league']!='NHL':
            continue
        if (i,y) in extra:
            raise ValueError('duplicate seasonal evidence')
        p=players[i]
        extra[i,y]=dict(r, year=y, birth_date=p['birth_date'], club=r['clubs'],
                        source='SeasonStats/'+r['source'],position='D' if p['position']=='D' else 'F')
    for (i,y), b in sorted(extra.items()):
        a=extra.get((i,y-1))
        if not a or a['league']==b['league']:
            continue
        pos=b['position']
        assert pos==a['position'] and age(a['birth_date'],y-1)>=18
        row=dict(nhl_id=i, position=pos, age_at_transition=age(b['birth_date'],y),
                 league_from=a['league'], league_to=b['league'], year_from=y-1,year_to=y)
        for tag,r in (('_from',a),('_to',b)):
            gp=int(r['gp'])
            assert gp>=(10 if pos=='G' else 15)
            row['gp'+tag]=gp
            row['detail_source'+tag]=r['source']
            if pos=='G':
                row['sv_pct'+tag]=100*int(r['saves'])/int(r['shots_against'])
                row['workload_minutes'+tag]=float(r['minutes'])
                row['toi'+tag]=float(r['minutes'])/gp
            else:
                toi=float(r['toi_seconds'])/gp/60 if r.get('toi_seconds') else float(r['atoi_seconds'])/60
                row['toi'+tag]=toi
                row['points_per_game'+tag]=(int(r['goals'])+int(r['assists']))/gp
                for field in ('shots','hits','blocks'):
                    if r[field]!='':
                        row[field+'_per60'+tag]=float(r[field])*60/(gp*toi)
        yield row


def panel(src, players):
    base=read(src/'ScaleTransitions.csv')
    added=list(extension(src, players))
    assert len(base)==611 and len({r['nhl_id'] for r in base})==315
    assert len(added)==16 and len({r['nhl_id'] for r in added})==12
    assert {r['nhl_id'] for r in base}.isdisjoint(r['nhl_id'] for r in added)
    pairs=[]
    for r in base+added:
        i=r['nhl_id']
        y0,y1=int(r['year_from']),int(r['year_to'])
        assert y1==y0+1 and 2013<=y0<y1<=2025
        a,b=r['league_from'],r['league_to']
        assert a!=b and a in LEAGUES and b in LEAGUES
        pos=r['position']
        assert pos in ('F','D','G')
        age2=int(r['age_at_transition'])
        row=dict(study_id='NHL:'+i,nhl_id=i if i in players else None,position=pos,
                 season_start_from=y0,season_start_to=y1,age_at_transition=age2,age_band=band(age2),
                 league_from=a,league_to=b, retrieved_at='2026-12-18', origin='ScaleTransitions' if r.get('model') else 'extra.csv',
                 direct_khl_nhl=int({a,b}=={'KHL','NHL'}))
        for tag in ('_from','_to'):
            gp=int(r['gp'+tag])
            row['source'+tag]=r['detail_source'+tag]
            row['games'+tag]=gp
            row['minutes'+tag]=number(r,'workload_minutes'+tag) if pos=='G' else (
                number(r,'toi'+tag)*gp if number(r,'toi'+tag) is not None else None)
            if pos=='G':
                row['goaltending'+tag]=number(r,'sv_pct'+tag)
                assert 0<row['goaltending'+tag]<=100
            else:
                points=number(r,'points_per_game'+tag)*gp
                assert abs(points-round(points))<.001
                row['attack'+tag]=ppg(round(points),gp,pos)
                for k,field in FIELDS.items():
                    row[k+tag]=number(r,field+'_per60'+tag)
        pairs.append(row)
    assert len({(r['study_id'],r['season_start_to']) for r in pairs})==len(pairs)
    return pairs


def within(src):
    """Estimate age change separately from league transition using the original control panel."""
    careers={x['nhl_id']:x for x in read(src/'EqCareers.csv')}
    history={}
    for x in read(src/'EqObservations.csv'):
        i=x['nhl_id']
        y=int(x['year'])
        assert 2013<=y<=2025 and (i,y) not in history
        history[i,y]=x
    for (i,y),x in history.items():
        prev=history.get((i,y-1))
        if not prev or prev['league']!=x['league']:
            continue
        who=careers[i]
        pos=who['position']
        if pos=='G':
            d=(float(x['save_pct'])-float(prev['save_pct']))*100
            w=min(1.,float(prev['minutes'])/1500,float(x['minutes'])/1500)
        else:
            def value(r):
                return log(ppg(int(r['goals'])+int(r['assists']), int(r['gp']), pos))
            d=value(x)-value(prev)
            w=min(1.,int(prev['gp'])/45,int(x['gp'])/45)
        yield ('NHL:'+i, pos, band(age(who['birth_date'],y)), d, w)


def metric_rows(pairs, k):
    data=[]
    for r in pairs:
        a,b=r.get(k+'_from'),r.get(k+'_to')
        if a is None or b is None:
            continue
        d=log(b/a) if k=='attack' else b-a
        if k=='attack':
            w=min(1., min(r['games_from'],r['games_to'])/45)
        else:
            w=min(1., min(r['minutes_from'],r['minutes_to'])/(1500 if k=='goaltending' else 650))
        data.append((r['study_id'],r['position'],r['age_band'],r['league_from'],r['league_to'],d,w))
    return data


def solve(rows, prior, l2):
    """Ridge on signed league contrasts, with NHL fixed at zero."""
    names=LEAGUES[1:]
    n=len(names)
    a=[[0.]*(n+1) for _ in names]
    for j,k in enumerate(names):
        a[j][j]=l2
        a[j][-1]=prior.get(k,0.)*l2
    for left,right,d,w in rows:
        factors=[(names.index(k),sign) for k,sign in ((left,-1),(right,1)) if k!='NHL']
        for j,s in factors:
            a[j][-1]+=w*d*s
            for z,t in factors:
                a[j][z]+=w*s*t
    for j in range(n):
        pivot=a[j][j]
        assert pivot>0
        a[j]=[x/pivot for x in a[j]]
        for k in range(n):
            if k!=j:
                coef=a[k][j]
                a[k]=[x-coef*y for x,y in zip(a[k],a[j])]
    return {'NHL':0., **{name:a[j][-1] for j,name in enumerate(names)}}


def fit(rows, controls, k):
    slopes=defaultdict(float)
    counts=Counter()
    for i,pos,cohort,d,w in controls:
        if k==('goaltending' if pos=='G' else 'attack'):
            slopes[pos,cohort]+=d*w
            counts[pos,cohort]+=w
    for key in slopes:
        slopes[key]/=counts[key]+10
    repeats=Counter(x[0] for x in rows)
    by=defaultdict(list)
    for i,pos,cohort,left,right,d,w in rows:
        obs=(left,right,d-slopes[pos,cohort],w/repeats[i])
        by['all'].append(obs)
        by[cohort].append(obs)
    pooled=solve(by['all'],{},.25)
    return {'all':pooled, **{c:solve(by[c],pooled,8) for c in BANDS}}, slopes


def validation(rows, controls, k):
    errors=defaultdict(list)
    for fold in range(5):
        def held(i):
            return int(i.split(':')[-1])%5==fold
        training=[r for r in rows if not held(r[0])]
        fitted,slopes=fit(training,[c for c in controls if not held(c[0])],k)
        for i,pos,c,a,b,d,w in rows:
            if not held(i):
                continue
            delta=d-slopes[pos,c]
            def loss(cohort):
                return abs(delta-fitted[cohort][b]+fitted[cohort][a])
            for bucket in ['all', c]+(['KHL-NHL'] if {a,b}=={'NHL','KHL'} else []):
                errors[bucket].append((i,abs(delta),loss('all'),loss(c)))
    for bucket,errs in errors.items():
        n=len({e[0] for e in errs})
        yield dict(metric=k, scope=bucket, error_unit='log_points_rate' if k=='attack' else UNITS[k],
                   splits=5, players=n, transitions=len(errs), sparse=int(n<10),
                   age_only_mae=mean(x[1] for x in errs), pooled_leagues_mae=mean(x[2] for x in errs),
                   by_age_leagues_mae=mean(x[3] for x in errs))


def resample(rows, controls, k):
    """Resample careers with replacement, preserving each repeated player's annual rows."""
    from random import Random
    rng=Random(20260801)
    people=sorted({x[0] for x in rows})
    groups=defaultdict(list)
    background=defaultdict(list)
    for x in rows:
        groups[x[0]].append(x)
    for x in controls:
        if k==('goaltending' if x[1]=='G' else 'attack'):
            background[x[0]].append(x)
    boot=defaultdict(list)
    for _ in range(160):
        sample=[]
        ctrls=[]
        for j,i in enumerate(rng.choices(people,k=len(people))):
            sample.extend((j,*x[1:]) for x in groups[i])
            ctrls.extend((j,*x[1:]) for x in background[i])
        sampled,_=fit(sample,ctrls,k)
        for group,coefs in sampled.items():
            for league,value in coefs.items():
                boot[group,league].append(exp(-value) if k=='attack' else -value)
    return boot


def calibration(pairs, controls):
    factors=[]
    scores=[]
    for k in UNITS:
        if k=='speed':
            for league in ('NHL','KHL'):
                factors.append(dict(metric=k, unit=UNITS[k],league=league,age_band='all',
                     players=0,transitions=0,direct_nhl=0,transform='same_unit',estimate=None,
                     support='physical_units_only',age_specific_used=0))
            continue
        rows=metric_rows(pairs,k)
        fitted,slopes=fit(rows,controls,k)
        checks=list(validation(rows,controls,k))
        scores.extend(checks)
        bootstrap=resample(rows,controls,k)
        all_err=next(r for r in checks if r['scope']=='all')
        age_ok=all_err['by_age_leagues_mae']<all_err['pooled_leagues_mae']
        for league in LEAGUES:
            whole=[x for x in rows if league in x[3:5]]
            if not whole:
                continue
            for group in ('all',*BANDS):
                group_rows=[x for x in whole if group=='all' or x[2]==group]
                n=len({r[0] for r in group_rows})
                direct=sum('NHL' in x[3:5] for x in group_rows)
                b=-fitted[group][league]
                support=('reference' if league=='NHL' else 'insufficient' if n<8 else
                         'limited' if n<30 or direct<15 else 'moderate')
                est=exp(b) if k=='attack' else b
                interval=bootstrap[group,league]
                show=(n>=3 and league!='NHL')
                factors.append(dict(metric=k,unit=UNITS[k],league=league,age_band=group,players=n,
                    diagnostic_estimate=est if show else None,
                    bootstrap_p05=quantile(interval,.05) if show else None,
                    bootstrap_p95=quantile(interval,.95) if show else None,
                    underlying_age_slope_f=slopes['F',group] if k=='attack' and group!='all' else None,
                    underlying_age_slope_d=slopes['D',group] if k=='attack' and group!='all' else None,
                    underlying_age_slope_g=slopes['G',group] if k=='goaltending' and group!='all' else None,
                    transitions=len(group_rows),direct_nhl=direct,transform='multiply' if k=='attack' else 'add',
                    estimate=None if support=='insufficient' else est,support=support,
                    age_specific_used=int(group!='all' and n>=8 and age_ok)))
    return factors,scores


def profile(lg,key,person,nhl_id,pos,years,gp,minutes,points,sv,measures,src,source_ref):
    if pos=='G':
        if gp<10 or sv is None or not minutes:
            return
        assert 0<sv<=1
        measures['goaltending']=100*sv
    else:
        if gp<15 or points is None:
            return
        measures['attack']=ppg(points,gp,pos)
    return dict(league=lg,season='20252026',player_key=key,person_id=person,nhl_id=nhl_id or None,
                position=pos,age=years, age_band=band(years) if years is not None else 'unknown',
                games=gp, minutes=minutes,points=points, **measures,source=src,source_ref=source_ref)


def profiles(src,players,cohort):
    out=[]
    anonymous=[]
    for r in read(src/'ScaleProfiles.csv'):
        if r['season']!='20252026' or r['as_of']!=DAY:
            raise ValueError('invalid ScaleProfiles period')
        metrics={k:number(r,f+'_per60') for k,f in FIELDS.items()}
        metrics['speed']=number(r,'max_kmh')
        entry=profile(r['league'],r['player_key'],r['person_id'],r['nhl_id'],r['position'],
                      int(r['age']),int(r['games']),number(r,'minutes'),number(r,'points'),
                      number(r,'save_fraction'), metrics,'ScaleProfiles',r['source_key'])
        if entry:
            out.append(entry)
    links={r['existing_id']:r['nhl_id'] for r in read(src/'PlayerIdentities.csv') if r['status']=='matched'}
    for r in cohort:
        if r['source_season']!='2025/26':
            raise ValueError('cohort date')
        key=r['player_id']
        pos=r['role']
        minutes=float(r['seconds'])/60 if r['seconds'] else None
        metrics={}
        if pos=='G':
            sv=int(r['saves'])/int(r['shots']) if r['saves'] and int(r['shots'])>0 else None
            points=None
        else:
            points=int(r['goals'])+int(r['assists'])
            sv=None
            if minutes:
                metrics={k:float(r[f])*60/minutes for k,f in FIELDS.items() if r[f]!=''}
        entry=profile(r['league'],key,key,links.get(key),pos,int(r['age']) if r['age'] else None,
                      int(r['games']),minutes,points,sv,metrics,r['feed'],r['rec_id'])
        if entry:
            (out if key else anonymous).append(entry)
    # AHL aggregate sample uses A25. Its named sample and goaltenders use EqObservations.
    for r in read(src/'EqObservations.csv'):
        if r['league']!='AHL' or r['year']!='2025':
            continue
        i=r['nhl_id']
        p=players[i]
        pos=p['position'] if p['position'] in ('D','G') else 'F'
        points=int(r['goals'])+int(r['assists']) if pos!='G' else None
        entry=profile('AHL',i,p['person_id'],i,pos,age(p['birth_date'],2026),int(r['gp']),
                      number(r,'minutes'),points,number(r,'save_pct'),{},'EqObservations',i)
        if entry:
            out.append(entry)
    assert len({(r['league'],r['person_id']) for r in out})==len(out)
    return out, anonymous


def quantile(xs,p):
    ordered=sorted(xs)
    v=p*(len(ordered)-1)
    lo=int(v)
    return ordered[lo]+(v-lo)*(ordered[min(lo+1,len(ordered)-1)]-ordered[lo])


def summarize(xs):
    return dict(n=len(xs),median=median(xs),mean=mean(xs),p10=quantile(xs,.10),
                p90=quantile(xs,.90),sparse=int(len(xs)<10))


def sample_summary(study, anonymous):
    buckets=defaultdict(list)
    for r in study+anonymous:
        if r['league']=='AHL' and r['source']=='EqObservations' and r['position']!='G':
            continue
        for k in UNITS:
            if r.get(k) is not None:
                buckets[r['league'],r['position'],k,r['source']].append(r[k])
    for (lg,pos,k,src),xs in sorted(buckets.items()):
        yield dict(league=lg,season='20252026',position=pos,metric=k,unit=UNITS[k],
                   source=src, leader_selection=int(k=='speed' and lg=='KHL'),**summarize(xs))


def factor_index(factors):
    selected={}
    for x in factors:
        if x['age_band']=='all' or x['age_specific_used']:
            selected[x['metric'],x['league'],x['age_band']]=x
    return selected


def translate(index, k, lg, group, value):
    if group=='U18' and lg!='NHL':
        return None,'outside_age_panel',None
    row=index.get((k,lg,group),index.get((k,lg,'all')))
    if not row:
        return None,'no_pairs',None
    est=row['estimate']
    if k=='speed':
        return value,'leaders_only' if lg=='KHL' else 'observed_kmh','all'
    if est is None:
        return None,'insufficient',None
    v=value*est if k=='attack' else value+est
    if v<0 or (k=='goaltending' and v>100):
        return None,'outside_range',row['age_band']
    return v,row['support'],row['age_band']


def rankings(study, factors):
    refs=defaultdict(list)
    for r in study:
        if r['league']!='NHL':
            continue
        for k in UNITS:
            if r.get(k) is not None:
                refs[r['position'],k].append(r[k])
    norms={(pos,k):(mean(xs),pstdev(xs),len(xs)) for (pos,k),xs in refs.items()}
    idx=factor_index(factors)
    for r in study:
        for k in UNITS:
            if r.get(k) is None:
                continue
            x=r[k]
            pos=r['position']
            center,sd,n=norms[pos,k]
            eq,status,age_fit=translate(idx,k,r['league'],r['age_band'],x)
            reliability=1.
            if k=='goaltending':
                reliability=r['minutes']/(1500+r['minutes'])
            elif k in FIELDS:
                reliability=r['minutes']/(300+r['minutes'])
            val=max(1.,min(99.,75+8*reliability*(eq-center)/sd)) if eq is not None else None
            yield {**{a:b for a,b in r.items() if a not in UNITS},'metric':k,'unit':UNITS[k],
                   'observed':x,'equivalent_nhl':eq,'reliability_weight':reliability,
                   'reference_mean':center,'reference_sd':sd,'reference_n':n,'index_1_99':val,
                   'support':status,'factor_band':age_fit,'scope':'research_only'}


def benchmark(ratings):
    groups=defaultdict(list)
    for r in ratings:
        for c in ('all',r['age_band']):
            groups[r['league'],r['position'],c,r['metric']].append(r)
    for (lg,p,c,k),rows in sorted(groups.items()):
        values=[r['index_1_99'] for r in rows if r['index_1_99'] is not None]
        stats=summarize(values) if values else dict(n=0,sparse=1)
        yield dict(league=lg,season='20252026',position=p,age_band=c,metric=k,observed_n=len(rows),
                   leader_selection=int(k=='speed' and lg=='KHL'), **stats)


def paired(study):
    """Same-season assignment pairs are a validation set, never treated as annual transitions."""
    people=defaultdict(dict)
    for r in study:
        people[r['person_id']][r['league']]=r
    for person,leagues in sorted(people.items()):
        for weak,strong in [('VHL','KHL'),('MHL','KHL'),('MHL','VHL'),('AHL','NHL')]:
            if weak not in leagues or strong not in leagues:
                continue
            a,b=leagues[weak], leagues[strong]
            if a['position']!=b['position'] or a['age']!=b['age']:
                continue
            for k in UNITS:
                x,y=a.get(k),b.get(k)
                if x is None or y is None:
                    continue
                yield dict(person_id=person,season='20252026',position=a['position'],age=a['age'],
                           league_a=weak,league_b=strong,metric=k,unit=UNITS[k],value_a=x,value_b=y,
                           delta_b_a=y-x,games_a=a['games'],games_b=b['games'],source_a=a['source_ref'],
                           source_b=b['source_ref'],used_in_fit=0)


def prospects(src,out,players,pairs,factors):
    """Independent check conditioned on a substantial observed NHL season."""
    nhl={(r['nhl_id'],int(r['season'][:4])):r for r in read(src/'SeasonStats.csv')
         if r['game_type']=='2' and r['league']=='NHL'}
    used={x['study_id'] for x in pairs}
    idx=factor_index(factors)
    for r in read(out/'OtherLeagueStats.csv'):
        i=r['nhl_id']
        season=int(r['season'][:4])
        if r['game_type']!='2' or r['review_fields'] or r['confidence']=='low':
            continue
        if r['match_method'] not in ('name_birth_date_role','name_birth_year_role') or r['league'] not in ('AHL','OHL','NCAA','WHL'):
            continue
        if 'NHL:'+i in used or r['role']=='G' or not r['points'] or int(r['gp'])<40:
            continue
        if not players[i]['birth_date'] or age(players[i]['birth_date'],season)<18:
            continue
        after=nhl.get((i,season+1))
        if not after or int(after['gp'])<45 or not after['points']:
            continue
        if int(nhl.get((i,season),{'gp':0})['gp'])>=int(r['gp']):
            continue
        assert 2021<=season<2025
        pos=r['role']
        assert pos==('D' if players[i]['position']=='D' else 'F')
        season_age=age(players[i]['birth_date'],season+1)
        value=ppg(int(r['points']),int(r['gp']),pos)
        target=ppg(int(after['points']),int(after['gp']),pos)
        estimate,qual,c=translate(idx,'attack',r['league'],band(season_age),value)
        yield dict(nhl_id=i,league=r['league'],season_start=season,nhl_season_start=season+1,
                   position=pos,age_at_transition=season_age,games=int(r['gp']),nhl_games=int(after['gp']),
                   name_link=r['match_method'],source_url=r['source_url'],
                   rate=value,nhl_rate=target,estimated_nhl_rate=estimate,
                   absolute_error=abs(estimate-target) if estimate is not None else None,
                   support=qual,factor_band=c,source=r['stat_id'],selection='45plus_next_nhl',used_in_fit=0)


def main(src,out):
    cohort=get_cohort(out)
    players={r['nhl_id']:r for r in read(src/'Players.csv')}
    pairs=panel(src,players)
    controls=list(within(src))
    assert len(controls)==1666
    factors,scores=calibration(pairs,controls)
    study,anonymous=profiles(src,players,cohort)
    ratings=list(rankings(study,factors))
    outputs=dict(Panel=pairs,Factors=factors,Validation=scores,Ratings=ratings,
                 Benchmarks=benchmark(ratings),Shared=paired(study),LeagueSamples=sample_summary(study,anonymous))
    if (out/'OtherLeagueStats.csv').is_file():
        outputs['ProspectChecks']=prospects(src,out,players,pairs,factors)
    for name,data in outputs.items():
        write(out/('Scale'+name+'V3.csv'),data)


if __name__=='__main__':
    if len(sys.argv)==4 and sys.argv[1]=='--freeze':
        freeze(Path(sys.argv[2]),Path(sys.argv[3]))
    else:
        main(Path(sys.argv[1]),Path(sys.argv[2]))
