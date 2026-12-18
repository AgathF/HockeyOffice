"""Cross-league study, G8.1. Python 3.10+ standard library. No network."""
import csv
from collections import defaultdict, Counter
from datetime import date
from math import exp, log, sqrt
from pathlib import Path
from statistics import mean, pstdev
from random import Random

HERE = Path(__file__).resolve().parent
DATA = HERE.parent / "local/export"
GAME = HERE.parents[2]
LEAGUES = ('NHL', 'KHL', 'AHL', 'SHL', 'Liiga', 'VHL', 'ECHL', 'MHL')
ROLES = ('F', 'D', 'G')


def read(file, delim=','):
    with file.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=delim))


def save(file, rows):
    rows = list(rows)
    with (HERE / (file+'.csv')).open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0]), lineterminator='\n')
        w.writeheader()
        for row in rows:
            w.writerow({k:round(v, 6) if isinstance(v, float) else v for k,v in row.items()})


def age_on(dob, year):
    b = date.fromisoformat(dob)
    return year - b.year - int((b.month, b.day) > (8, 1))


def band(a):
    return '18-22' if a < 23 else '23-26' if a < 27 else '27-30' if a < 31 else '31+'


def clipped(x, low, high):
    return max(low, min(x, high))


def create(key, year, league, pos, age, gp, g, a, minutes, sv, source, team=None):
    if not (2013 <= year <= 2025 and league in LEAGUES and pos in ROLES):
        raise ValueError((year, league, pos))
    gp = int(gp)
    if gp < (10 if pos == 'G' else 15) or age < 18:
        return
    goalie = pos == 'G'
    if goalie and (not sv or not minutes):
        return
    if not goalie and (g in (None, '') or a in (None, '')):
        return
    toi = float(minutes)/gp if minutes else None
    if goalie and not (0 < float(sv) <= 1 and 0 < toi <= 80):
        raise ValueError((key, year, minutes, gp, sv))
    if not goalie and toi and not (0 < toi <= 36):
        raise ValueError((key, year, minutes, gp))
    return dict(key=key, year=year, league=league, position=pos, age=age, gp=gp,
                goals=None if goalie else int(g), assists=None if goalie else int(a),
                points=None if goalie else int(g)+int(a), sv=float(sv) if goalie else None,
                toi=toi, team=team, source=source, peer_ratio=None)


def load():
    people = {r['nhl_id']:r for r in read(DATA/'players.csv')}
    roles = {r['nhl_id']:r['role'] for r in read(DATA/'profiles.csv')}
    links = {r['existing_id']:r['nhl_id'] for r in read(DATA/'bridge.csv') if r['status']=='matched'}
    nhl, khl = {}, {}
    peers = defaultdict(Counter)
    totals = defaultdict(Counter)
    for r in read(DATA/'team_splits.csv'):
        y = int(r['season'][:4])
        if r['game_type']!='2' or y not in (2023, 2024, 2025) or roles[r['nhl_id']]=='G':
            continue
        if not (r['goals'] and r['assists'] and r['club']):
            continue
        bucket = dict(gp=int(r['gp']), points=int(r['goals'])+int(r['assists']), players=1)
        peers['NHL',y,r['club']].update(bucket)
        totals['NHL',y].update(bucket)
    for r in read(DATA/'stats.csv'):
        i = r['nhl_id']
        y = int(r['season'][:4])
        if r['game_type']!='2' or y not in (2021, 2022, 2023, 2024, 2025) or not people[i]['birth_date']:
            continue
        pos = roles[i]
        m = float(r['toi_seconds'])/60 if r['toi_seconds'] else None
        row = create(i,y,'NHL',pos,age_on(people[i]['birth_date'],y),r['gp'],
                     r['goals'],r['assists'],m,r['save_pct'],'stats',r['clubs'])
        if row:
            nhl[i,y] = row
    co = {r['existing_id']:r for r in read(HERE/'khl_cohort.csv')}
    for r in read(GAME/'LeagueSkillInputs.csv',';'):
        if r['season']!='2025' or r['id'] not in co:
            continue
        d = co[r['id']]
        i = links.get(r['id'], 'ho:'+r['id'])
        team = r['sourceClub'] if r['sourceClub']!='Все команды' else None
        if d['position']!='G' and team:
            bucket = dict(gp=int(r['games']),points=int(r['goals'])+int(r['assists']),players=1)
            peers['KHL',2025,team].update(bucket)
            totals['KHL',2025].update(bucket)
        if not i.startswith('ho:') and roles.get(i) != d['position']:
            continue
        sv = float(r['saves'])/float(r['shots']) if r['saves'] and float(r['shots']) else None
        row = create(i,2025,'KHL',d['position'],int(d['age_20250801']),r['games'],r['goals'],
                     r['assists'],float(r['seconds'])/60,sv,'LeagueSkillInputs',team)
        if row:
            if i in khl:
                raise ValueError(('duplicate KHL',i))
            khl[i] = row
    for r in [*nhl.values(), *khl.values()]:
        if not r['team'] or r['position']=='G':
            continue
        league, year = r['league'], r['year']
        p, t = peers[league,year,r['team']], totals[league,year]
        if p['players'] >= 11 and p['gp'] - r['gp'] >= 250:
            other = (p['points']-r['points'])/(p['gp']-r['gp'])
            r['peer_ratio'] = clipped(other/(t['points']/t['gp']), .75, 1.25)
    career = {r['nhl_id']:r for r in read(HERE/'careers.csv')}
    minutes = {(r['nhl_id'],int(r['year']),r['league']):r for r in read(HERE/'minutes.csv')}
    panel, conflicts = {}, []
    for r in read(HERE/'observations.csv'):
        i, y = r['nhl_id'], int(r['year'])
        info = career[i]
        if people[i]['birth_date'] != info['birth_date'] or roles[i] != info['position']:
            raise ValueError(('identity', i))
        obs = create(i,y,r['league'],info['position'],age_on(info['birth_date'],y),r['gp'],
                     r['goals'],r['assists'],r['minutes'],r['save_pct'],'career')
        if not obs or (i,y) in panel:
            raise ValueError(('bad observation',i,y))
        primary = nhl.get((i,y)) if obs['league']=='NHL' else khl.get(i) if obs['league']=='KHL' and y==2025 else None
        if primary:
            for k in ('gp','goals','assists','sv','age'):
                x,z = obs[k],primary[k]
                if x!=z and (k!='sv' or abs(x-z)>.001):
                    conflicts.append(dict(nhl_id=i,league=r['league'],year=y,field=k,
                                          observed=x,primary=z,source=primary['source']))
            obs = primary
        extra = minutes.pop((i,y,obs['league']), None)
        if extra:
            if int(extra['gp']) != obs['gp'] or obs['toi'] or not (0 < int(extra['atoi_seconds']) < 2160):
                raise ValueError(('invalid time',i,y))
            obs = dict(obs,toi=int(extra['atoi_seconds'])/60,source='career+minutes')
        panel[i,y] = obs
    if minutes:
        raise ValueError(('minutes not matched',minutes))
    return panel, nhl, khl, conflicts

def response(r, context=True):
    """Log points per game on a partial equal-usage basis, or raw save fraction."""
    if r['position']=='G':
        return r['sv']
    prior, minutes = (.45,15) if r['position']=='F' else (.27,19)
    value = log((r['points'] + 6*prior)/(r['gp']+6))
    if context and r['toi']:
        value -= .50*log(clipped(r['toi']/minutes,.6,1.4))
    if context and r['peer_ratio']:
        value -= .25*log(r['peer_ratio'])
    return value


def weight(a,b):
    if a['position']=='G':
        exposure = min(a['gp']*a['toi'],b['gp']*b['toi'])
        return min(1.,exposure/1500)
    exposure = min(1.,min(a['gp'],b['gp'])/45)
    return exposure * (.8 if not a['toi'] else 1.) * (.8 if not b['toi'] else 1.)


def dataset(panel):
    pairs = []
    for (i,y), b in panel.items():
        a = panel.get((i,y-1))
        if a and a['position']==b['position']:
            pairs.append((a,b))
    return pairs


def fit(pairs, context=True):
    """Symmetric league contrasts, with NHL fixed at zero. One group at a time."""
    slopes = defaultdict(float)
    counts = Counter()
    changes = []
    for a,b in pairs:
        k = a['position'],band(b['age'])
        delta = response(b,context)-response(a,context)
        if a['league']==b['league']:
            slopes[k] += delta*weight(a,b)
            counts[k] += weight(a,b)
        else:
            changes.append((a,b,k,delta))
    for k in slopes:
        slopes[k] /= counts[k]+10
    # Subtract within-league age change and solve the regularized graph Laplacian.
    n = len(LEAGUES)-1
    matrix = [[0.]*(n+1) for _ in range(n)]
    for j in range(n):
        matrix[j][j] = .25
    for a,b,k,delta in changes:
        x,y = LEAGUES.index(a['league'])-1, LEAGUES.index(b['league'])-1
        w = weight(a,b)
        for j,h,sign in ((x,y,-1),(y,x,1)):
            if j < 0:
                continue
            matrix[j][j] += w
            if h >= 0:
                matrix[j][h] -= w
            matrix[j][n] += sign*w*(delta-slopes[k])
    for j in range(n):
        pv = matrix[j][j]
        matrix[j] = [x/pv for x in matrix[j]]
        for k in range(n):
            if k!=j:
                matrix[k] = [x-matrix[k][j]*y for x,y in zip(matrix[k],matrix[j])]
    return dict(zip(LEAGUES,[0.]+[row[-1] for row in matrix])),slopes


def quantile(values, q):
    v = sorted(values)
    i = (len(v)-1)*q
    a = int(i)
    return v[a] + (i-a)*(v[min(a+1,len(v)-1)]-v[a])


def pair_detail(a,b):
    result = dict(nhl_id=a['key'],position=a['position'],age_at_transition=b['age'],
                  year_from=a['year'],year_to=b['year'],league_from=a['league'],league_to=b['league'])
    for side, r in [('from',a),('to',b)]:
        for key in ('gp','goals','assists','sv','toi','peer_ratio','source'):
            result[key+'_'+side]=r[key]
    return dict(result, weight=weight(a,b), role_minutes_change=(
        b['toi']-a['toi'] if a['toi'] and b['toi'] else None))


def estimate(pairs, kind):
    grouped = defaultdict(list)
    for a,b in pairs:
        grouped[a['key']].append((a,b))
    player_ids = sorted(grouped)
    beta, age = fit(pairs)
    plain, _ = fit(pairs,False)
    changes = [pair for pair in pairs if pair[0]['league']!=pair[1]['league']]
    seed = Random(260801)
    samples = []
    for _ in range(160):
        resample = [p for i in seed.choices(player_ids,k=len(player_ids)) for p in grouped[i]]
        samples.append(fit(resample)[0])
    def transform(offset):
        return -100*offset if kind=='G' else exp(-offset)
    factors = []
    keep = {}
    for league in LEAGUES:
        subset = [(a,b) for a,b in changes if league in (a['league'],b['league'])]
        people = {a['key'] for a,b in subset}
        direct = sum('NHL' in (a['league'],b['league']) for a,b in subset)
        if len(people) >= 8 or league=='NHL':
            keep[league]=beta[league]
        support = 'reference' if league=='NHL' else (
            'insufficient' if len(people)<8 else 'limited' if len(people)<30 or direct<10 else 'sample')
        samples_l = [transform(s[league]) for s in samples]
        factors.append(dict(group=kind,league=league,transitions=len(subset),players=len(people),direct_nhl=direct,
                            method='sv_percentage_point_shift' if kind=='G' else 'smoothed_points_multiplier',
                            estimate=transform(beta[league]) if league in keep else None,
                            bootstrap_p05=quantile(samples_l,.05) if league in keep else None,
                            bootstrap_p95=quantile(samples_l,.95) if league in keep else None,
                            no_context=transform(plain[league]) if league in keep else None,
                            both_toi=sum(bool(a['toi']) and bool(b['toi']) for a,b in subset),
                            support=support))
    validation = []
    errors = defaultdict(list)
    for fold in range(5):
        training = [item for item in pairs if int(item[0]['key'])%5!=fold]
        contrasts, slopes = fit(training)
        for a,b in changes:
            if int(a['key'])%5!=fold or a['league'] not in keep or b['league'] not in keep:
                continue
            base = response(a) + slopes[a['position'],band(b['age'])]
            observed = response(b)
            prediction = base + contrasts[b['league']] - contrasts[a['league']]
            if kind=='G':
                raw, corrected = abs(base-observed)*100, abs(prediction-observed)*100
            else:
                raw, corrected = abs(exp(base)-exp(observed)), abs(exp(prediction)-exp(observed))
            errors['all','all'].append((raw,corrected))
            errors[a['league'],b['league']].append((raw,corrected))
    for (src,dst), vals in sorted(errors.items()):
        validation.append(dict(group=kind,league_from=src,league_to=dst,pairs=len(vals),
                               metric='sv_percentage_points' if kind=='G' else 'adjusted_ppg',
                               same_league_mae=mean(x for x,y in vals),translated_mae=mean(y for x,y in vals)))
    return keep, factors, validation

def project(r, offset):
    """Common productive skill, not overall or market value."""
    if r['position']=='G':
        workload = r['gp'] * r['toi']
        return .896 + (r['sv']-offset-.896)*workload/(workload+1500)
    return exp(response(r)-offset)


def summarize(panel,nhl,khl,coeff):
    samples = []
    for r in panel.values():
        samples.append(('transition_seasons', r))
    for (i,y),r in nhl.items():
        if y==2025:
            samples.append(('season_2025',r))
    for r in khl.values():
        samples.append(('season_2025',r))
    for r in panel.values():
        if r['year']==2025 and r['league'] not in ('NHL','KHL'):
            samples.append(('season_2025',r))
    references = {}
    for pos in ROLES:
        values = [project(r,0.) for (i,y),r in nhl.items() if y==2025 and r['position']==pos]
        references[pos] = (mean(values),pstdev(values))
    ratings = []
    for scope,r in samples:
        pos,league = r['position'],r['league']
        by_league = coeff['G' if pos=='G' else 'S']
        if league not in by_league:
            continue
        mu,sd = references[pos]
        x = project(r,by_league[league])
        rating = clipped(75+8*(x-mu)/sd,1.,99.)
        ratings.append(dict(scope=scope,league=league,position=pos,age_group=band(r['age']),
                            year=r['year'],key=r['key'],rating=rating,equivalent=x))
    by_key = defaultdict(list)
    for r in ratings:
        for age in ('all',r['age_group']):
            by_key[r['scope'],r['league'],r['position'],age].append(r)
    distribution = []
    for (scope,league,pos,age), sample in sorted(by_key.items()):
        xs = [r['rating'] for r in sample]
        distribution.append(dict(scope=scope,league=league,position=pos,age_group=age,
                                 signal='save_skill' if pos=='G' else 'offensive_production',
                                 player_seasons=len(xs),players=len({r['key'] for r in sample}),
                                 mean=mean(xs),p10=quantile(xs,.10),p50=quantile(xs,.50),
                                 p90=quantile(xs,.90),maximum=max(xs),
                                 above_reference=sum(x>75 for x in xs),small_sample=int(len(xs)<10)))
    return distribution, references


def main():
    panel, nhl, khl, conflicts = load()
    pairs = dataset(panel)
    transitions = [pair_detail(a,b) for a,b in pairs if a['league']!=b['league']]
    coefficients, factors, validation = {},[],[]
    for kind in ('S','G'):
        group = [p for p in pairs if (p[0]['position']=='G')==(kind=='G')]
        coefficients[kind], f, v = estimate(group,kind)
        factors.extend(f)
        validation.extend(v)
    distribution, refs = summarize(panel,nhl,khl,coefficients)
    if {r['league_from'] for r in transitions} != set(LEAGUES):
        raise ValueError('missing leagues')
    if not all(r['year_from']+1==r['year_to']<=2025 for r in transitions):
        raise ValueError('invalid time sequence')
    if not all(r['age_at_transition'] >= 19 and r['weight']>0 for r in transitions):
        raise ValueError('invalid eligibility')
    if not all(f['estimate'] in (0.,1.) for f in factors if f['league']=='NHL'):
        raise ValueError('NHL anchor')
    save('pairs',transitions)
    save('factors', factors)
    save('distribution',distribution)
    save('validation',validation)
    save('conflicts',conflicts)
    save('reference',[dict(position=p, mean=mu,sd=sd) for p,(mu,sd) in refs.items()])
    print(len(panel),'seasons,',len({r['nhl_id'] for r in transitions}),'players,',len(transitions),'transitions')


if __name__ == '__main__':
    main()
