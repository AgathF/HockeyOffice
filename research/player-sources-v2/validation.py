"""Reconcile KHL REG telemetry windows with the local G01 extract, without changing either."""
import hashlib
import json
from collections import Counter, defaultdict
from datetime import date, timedelta
from pathlib import Path
from statistics import median

LOCAL = Path(__file__).resolve().parent / 'local'
UNITS = {'speed_max':'km/h', 'distance_m':'m', 'game_distance_m':'m', 'passes':'count',
         'pass_pct':'%', 'g_stick_pass_pct':'%'}
SKILLS = dict(speed_max='speed', distance_m='endurance', game_distance_m='endurance',
              passes='passing', pass_pct='passing', g_stick_pass_pct='g_stick')
CLUB = {'Сочи':'ХК Сочи', 'Динамо Москва':'Динамо М', 'Динамо Мск':'Динамо М',
        'Металлург':'Металлург Мг', 'Шанхайские Драконы':'Драконы', 'Куньлунь Ред Стар':'Драконы'}
# Official MHL cards manually matched to PlayerIdentity v3 by DOB, position and name.
# These five links are local to the comparison. They never overwrite the G01 identity map.
CARDS = {
    '31046': ('sim100022','Афанасьев Егор Ю.',False),
    '41762': ('nhl8485594','Бориков Егор',False),
    '23157': ('vhl23157','Лозебников Дмитрий',True),
    '19184': ('sim100177','Загидулин Артём',True),
    '17592': ('sim100414','Хомченко Павел',True),
}
FINAL = {'2025-03-24','2026-03-22'}
FROZEN = 'https://github.com/MasterDEH/khl-predictor/blob/af5dd47c1d8d698e2f1ac057f796922443495829/data/processed/player_game_stats.csv#L'


def read(stem):
    p = LOCAL / (stem + '.jsonl')
    print(stem, hashlib.sha256(p.read_bytes()).hexdigest())
    with p.open(encoding='utf-8-sig') as f:
        yield from map(json.loads, f)


def club(name):
    return CLUB.get(name, name)


def interval(f, games):
    if f['event_date']:
        return 'match', f['event_date'], f['event_date']
    season = [v['date'] for v in games.values() if v['season'] == f['season']]
    if f['published'] in FINAL:
        assert max(season) < f['published']
        return 'full', min(season), max(season)
    if f['period'] == '2025-09':
        return 'month', '2025-09-01', '2025-09-30'
    day = date.fromisoformat(f['published'])
    return 'partial', min(season), (day - timedelta(days=1)).isoformat()


def aggregate(metric, rows):
    if not rows:
        return None
    if metric == 'speed_max':
        return max((r['topSpeed'] for r in rows if r['speed_ok']), default=None)
    if metric in ('distance_m','game_distance_m'):
        return sum(round(1000*r['distance_km']) for r in rows)
    successful, attempts = sum(r['completed'] for r in rows), sum(r['attempts'] for r in rows)
    if metric == 'passes':
        return successful
    return 100*successful/attempts if attempts else None


def compare(f, pool, games):
    met = f['metric']
    assert UNITS[met] == f['unit']
    scope, lo, hi = interval(f, games)
    window = [r for r in pool if lo <= r['date'] <= hi]
    assert window and hi < '2026-08-01', f['fact_id']
    assert {club(k.strip()) for k in f['club'].split('/')} == {club(r['club']) for r in window}, f
    assert len({r['khl_id'] for r in window}) == 1
    assert len({r['game'] for r in window}) == len(window)
    for r in window:
        assert 0 <= r['completed'] <= r['attempts']
        assert 0 <= r['distance_km'] and abs(100*r['distance_km']-round(100*r['distance_km'])) < 1e-6
        if r['speed_ok']:
            assert r['topSpeed'] > 0
    khl_id = str(window[0]['khl_id'])
    goalie = met == 'g_stick_pass_pct'
    passing = met in ('passes', 'pass_pct', 'g_stick_pass_pct')
    assert all((r['role']=='goaltender') == goalie for r in window)
    result = aggregate(met, window)
    assert result is not None
    ref = f['value']
    attempt = sum(r['attempts'] for r in window) if passing else None
    success = sum(r['completed'] for r in window) if passing else None
    if goalie:
        assert f['den_unit']=='passes' and f['n_unit'] in ('completed','successes')
        assert 0 <= f['n'] <= f['denominator'] and f['denominator'] > 0
        ref = 100*f['n']/f['denominator']
        assert abs(ref - f['value']) < .000501
    delta = result - ref
    eps = 1e-9
    tol = 0
    if met == 'speed_max':
        tol = .05
    elif met == 'pass_pct':
        # Precision of the column, including rows without trailing zeroes.
        tol = .05 if f['published']=='2024-10-11' else .005
    elif met == 'distance_m':
        tol = 5 * len(window)
    exact = (success,attempt) == (f['n'],f['denominator']) if goalie else abs(delta)<eps
    agree = exact if goalie else abs(delta) <= tol+eps
    peak = met=='speed_max'
    ranked = sorted((r for r in window if r['speed_ok']), key=lambda r: -r['topSpeed']) if peak else []
    anchor = ranked[0] if peak else window[0] if scope=='match' else None
    if scope=='match':
        assert len(window)==1 and met=='game_distance_m' and f['den_unit']=='s'
    same_day = [r for r in pool if r['date']==f['published']] if scope=='partial' else []
    provisional = scope=='partial'
    # Sensitivity checks never select the most favourable cutoff.
    less_day = [r for r in window if r['date']<hi]
    rel = abs(delta)/ref
    off = ('duplicate' if f['duplicate'] else 'agree' if agree else 'review')
    return dict(fact_id=f['fact_id'], event_group=f['event_group'], rating_id=f['rating_id'],
                khl_id=khl_id, name=f['name'], observed_league='KHL', season=f['season'], stage='REG',
                club=f['club'], metric=met, skill=SKILLS[met], unit=f['unit'], scope=scope,
                published=f['published'], period=f['period'], date_from=lo, date_to=hi,
                dates_inferred=int(provisional), games=len(window),
                first_game=window[0]['date'], last_game=window[-1]['date'],
                official=round(ref,6), observed=round(result,6), delta=round(delta,6),
                abs_relative_pct=round(100*rel,5), tolerance=tol, exact=int(exact), agree=int(agree),
                within_1pct=int(rel<=.01+eps), duplicate=int(f['duplicate']), status=off,
                source='G01', url=f['url'], evidence_feed=f['feed'], evidence_status=f['status'],
                identity_url='https://mhl.khl.ru/players/'+khl_id+'/' if khl_id in CARDS else None,
                local_id_check=int(any(not r['identity_ok'] for r in window)),
                rows='|'.join(str(r['row']) for r in window), games_list='|'.join(str(r['game']) for r in window),
                source_row=anchor['row'] if anchor else None,
                game_id=anchor['game_id'] if anchor else None, game=anchor['game'] if anchor else None,
                game_url=games[anchor['game']]['url'] if anchor else None,
                event_date=anchor['date'] if anchor else None, event_club=anchor['club'] if anchor else None,
                source_url=FROZEN+str((anchor or window[0])['row']),
                raw_peak=max(row['topSpeed'] for row in window) if peak else None,
                next_peak=ranked[1]['topSpeed'] if len(ranked)>1 else None,
                peak_games=len(ranked) if peak else None,
                official_sec=f['denominator'] if scope=='match' else None,
                observed_sec=window[0]['seconds'] if scope=='match' else None,
                sec_match=int(f['denominator']==window[0]['seconds']) if scope=='match' else None,
                official_completed=f['n'] if goalie else None,
                official_attempts=f['denominator'] if goalie else None,
                completed_hint=f['n'] if f['n_unit']=='success_lower_bound' else None,
                completed_hint_met=int(success>=f['n']) if f['n_unit']=='success_lower_bound' else None,
                completed=success, attempts=attempt,
                passing_games=sum(r['attempts']>0 for r in window) if passing else None,
                zero_dc=sum(r['distance_km']==0 for r in window) if not goalie else None,
                mean_gt_peak=sum('mean_gt_peak' in r['flags'] for r in window) if not goalie else None,
                day_before_value=aggregate(met,less_day) if provisional else None,
                publication_day_value=aggregate(met,window+same_day) if provisional else None,
                publication_day_games=len(same_day) if provisional else None)


def run():
    if not __debug__:
        raise RuntimeError('Run without -O')
    facts = [r for r in read('evidence/Facts') if r['season'] in (2024,2025)
             and r['observed_league']=='KHL' and r['stage']=='REG' and r['metric'] in UNITS]
    assert len(facts)==349 and len({r['fact_id'] for r in facts})==349
    games = {r['game']:r for r in read('tables/GamesKHL') if r['season'] in (2024,2025) and r['stage']=='REG'}
    counts = Counter((r['season'],r[side]) for r in games.values() for side in ('home','away'))
    assert len(games)==1530 and len(counts)==45 and set(counts.values())=={68}
    ids = {x['rating_id'] for x in facts}
    index = defaultdict(list)
    for r in read('tables/StatsKHL'):
        if r['seconds']<=0 or r['game'] not in games or r['stage']!='REG':
            continue
        if str(r['khl_id']) in CARDS:
            rid, name, goalie = CARDS[str(r['khl_id'])]
            assert r['rating_id'] in (rid,None,'') and r['name']==name and (r['role']=='goaltender')==goalie
        elif r['identity_ok']:
            rid = r['rating_id']
        else:
            continue
        if rid not in ids:
            continue
        game = games[r['game']]
        assert r['game_id']==game['game_id'] and r['date']==game['date'] and r['season']==game['season']
        assert club(r['club']) in {club(game['home']),club(game['away'])}
        index[rid,r['season']].append(r)
    for pool in index.values():
        pool.sort(key=lambda r:r['date'])
    output = [compare(f, index[f['rating_id'],f['season']], games) for f in facts]
    keep = [r for r in output if not r['duplicate']]
    assert len(keep)==348
    assert Counter(r['metric'] for r in keep)=={'speed_max':54,'distance_m':58,'passes':104,
                                                 'pass_pct':39,'g_stick_pass_pct':21,'game_distance_m':72}
    assert len({r['url'] for r in keep if r['scope']!='match'})==12
    assert len({(r['rating_id'],r['url'],r['metric']) for r in keep})==len(keep)
    for name in UNITS:
        rows=[r for r in keep if r['metric']==name]
        for season in (2024,2025,None):
            a=[r for r in rows if season is None or r['season']==season]
            if not a:
                continue
            print(name,season,'n',len(a),'players',len({r['rating_id'] for r in a}),
                  'exact',sum(r['exact'] for r in a),'agree',sum(r['agree'] for r in a),
                  'within1%',sum(r['within_1pct'] for r in a),
                  'median_error',round(median(abs(r['delta']) for r in a),4),
                  'max_error',round(max(abs(r['delta']) for r in a),4))
    dst=LOCAL/'tables/ValidationKHL.jsonl'
    tmp=dst.with_suffix('.tmp')
    with tmp.open('w',encoding='utf-8',newline='\n') as out:
        for record in output:
            out.write(json.dumps(record,ensure_ascii=False,allow_nan=False)+'\n')
    tmp.replace(dst)
    print(dst.name,len(output),hashlib.sha256(dst.read_bytes()).hexdigest())


if __name__ == '__main__':
    run()
