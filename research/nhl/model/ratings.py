"""HockeyOffice G8.1. Deterministic research estimates, never a save-game patch."""
from collections import defaultdict
from datetime import date
from math import exp, floor, fsum, isfinite
from pathlib import Path
import re

CUTOFF = date(2026, 8, 1)
WEIGHT = {20232024: .45, 20242025: .70, 20252026: 1.0}
SAVE_BASE = {20232024: .903, 20242025: .900, 20252026: .896}
VERSION = 'nhl-aggregate-v1'
POSITIONS = {'C':'F', 'L':'F', 'R':'F', 'LW':'F', 'RW':'F', 'F':'F',
             'D':'D', 'LD':'D', 'RD':'D', 'G':'G'}


def _schema():
    path = Path(__file__).resolve().parents[3] / 'SkillKeys31.cs'
    source = path.read_text(encoding='utf-8-sig')
    attrs = re.findall(r'new Skill31\((\d+),\s*"([^"]+)"', source)
    roles = re.findall(r'new Role31\("([^"]+)",\s*"[^"]+",\s*"([^"]+)"', source)
    keys = {'S': [k for _, k in attrs if not k.startswith('g_')],
            'G': [k for _, k in attrs if k.startswith('g_')]}
    weights = {role:{term.split('=')[0]:int(term.split('=')[1])
                     for term in spec.split()} for role, spec in roles}
    if ([int(i) for i, _ in attrs] != [*range(34), *range(24)] or
            len(set(k for _, k in attrs)) != 58 or len(weights) != 18 or
            any(sum(w.values()) != 100 for w in weights.values())):
        raise ValueError('review SkillKeys31 before using NHL model')
    return keys, weights


KEYS, ROLES = _schema()


def _id(row):
    pid = str(row['nhl_id']).strip()
    if not pid.isdigit() or int(pid) <= 0 or str(int(pid)) != pid:
        raise ValueError(f'not a canonical NHL ID: {pid}')
    return pid


def _number(row, field):
    x = row.get(field)
    if x is None or str(x).strip() == '':
        return None
    n = float(x)
    if not isfinite(n) or n < 0:
        raise ValueError(f'invalid {field} for {row["nhl_id"]}')
    return n


def _rows(players, stats):
    roster, data, seen = {}, defaultdict(list), defaultdict(set)
    for player in players:
        pid = _id(player)
        if pid in roster:
            raise ValueError(f'duplicate player {pid}')
        roster[pid] = player
    for row in stats:
        year, kind = int(row['season']), int(row['game_type'])
        if year not in WEIGHT or kind not in (2, 3):
            raise ValueError('season or game type outside NHL snapshot')
        if (row.get('league') or 'NHL').upper() != 'NHL':
            raise ValueError('provide NHL season totals only')
        if row.get('event_date') and date.fromisoformat(str(row['event_date'])[:10]) > CUTOFF:
            raise ValueError('future statistical event')
        pid = _id(row)
        if pid not in roster:
            raise ValueError(f'unlinked stats for {pid}')
        teams = seen[pid, year, kind]
        club = str(row.get('club') or '').strip().upper()
        if not re.fullmatch('[A-Z]{3}', club) or club in {'TOT','ALL','NHL'}:
            club = 'TOT'
        if club in teams or (teams and ('TOT' in teams or club == 'TOT')):
            raise ValueError(f'duplicate or overlapping totals {pid} {year} {kind}')
        teams.add(club)
        gp = _number(row, 'gp')
        if not gp:
            continue
        r = {k:_number(row,k) for k in (
            'goals','assists','shots','toi_seconds','pim','hits','blocks','faceoffs',
            'faceoff_wins','goals_against','shots_against','saves',
            'ixg','xg_against','high_danger_shots_against','high_danger_saves','rebound_attempts_against',
            'takeaways','giveaways','minor_penalties','primary_assists',
            'high_danger_chances','rush_attempts','cf_pct','xgf_pct')}
        for a,b in [('faceoff_wins','faceoffs'), ('saves','shots_against'), ('goals','shots'),
                    ('high_danger_saves','high_danger_shots_against'),
                    ('primary_assists','assists')]:
            if None not in (r[a],r[b]) and not 0 <= r[a] <= r[b]:
                raise ValueError(f'invalid {a}/{b} for {pid}')
        if any((r[key] or 0) > 100 for key in ('cf_pct','xgf_pct')):
            raise ValueError(f'percentage outside 0-100 for {pid}')
        # Keep recorded saves, shots and goals distinct when the reports disagree.
        r['discrepancy'] = (None not in (r['saves'],r['goals_against'],r['shots_against'])
            and r['saves'] + r['goals_against'] != r['shots_against'])
        data[pid].append(dict(r, gp=gp, season=year, game_type=kind, club=club,
                             w=WEIGHT[year] * (1 if kind == 2 else .35)))
    for group in data.values():
        group.sort(key=lambda r:(r['season'],r['game_type'],r['club']))
    # xGA scales vary by provider and year. Remove residual league-level bias
    # only when the sample is large enough, without consulting other seasons.
    residuals = defaultdict(list)
    for pid, group in data.items():
        if POSITIONS.get(str(roster[pid].get('position') or '').upper()) != 'G':
            continue
        for r in group:
            if r['shots_against'] and None not in (r['xg_against'],r['goals_against']):
                residuals[r['season'],r['game_type']].append((pid,r))
    for group in residuals.values():
        if len({pid for pid,r in group}) >= 30:
            exposure = fsum(r['shots_against'] for pid,r in group)
            offset = fsum(r['xg_against'] - r['goals_against'] for pid,r in group)/exposure
            for pid,r in group:
                r['gsax_offset'] = offset
    # Giveaways and takeaways are especially sensitive to scorer conventions.
    # Hold the baseline constant within each season, position and competition.
    groups = defaultdict(list)
    for pid, group in data.items():
        pos = POSITIONS.get(str(roster[pid].get('position') or '').upper())
        if pos in ('F','D'):
            for r in group:
                for key in ('giveaways','takeaways'):
                    if r['toi_seconds'] and r[key] is not None:
                        groups[pos,r['season'],r['game_type'],key].append((pid,r))
    for (*_,key),group in groups.items():
        if len({pid for pid,r in group}) >= 100:
            mean = fsum(r[key] for pid,r in group)*60/fsum(r['toi_seconds'] for pid,r in group)
            for pid,r in group:
                r[key+'_per_minute'] = mean
    return roster, data


def _age(d):
    if not d:
        return None
    born = date.fromisoformat(str(d)[:10])
    if born > CUTOFF:
        raise ValueError('birth date after snapshot')
    return CUTOFF.year - born.year - ((CUTOFF.month,CUTOFF.day) < (born.month,born.day))


def _points(x):
    return min(99, max(1, floor(x + .5)))


def _potential(ovr, age, role):
    if age is None:
        return None
    pivot = {'F':27, 'D':28, 'G':28}[role]
    # Game prior for available development room. No individual trajectory claimed.
    room = (.30 + 1.22 / (1 + exp((ovr-75)/5.7)))
    growth = 12 * room / (1 + exp((age-pivot+3)/2.3))
    return _points(ovr + growth)


# Per-60 game reference rates F/D, effect per unit, prior minutes.
RATES = {
    'goals':   (.87, .23, 11., 360),
    'assists': (1.17, .83, 10., 360),
    'shots':   (7.06, 4.15, 2.4, 360),
    'blocks':  (2.11, 4.71, 2.4, 360),
    'hits':    (4.90, 3.77, 3., 360),
    'pim':     (1.78, 1.59, -2., 520),
    'ixg':     (.88, .21, 12., 360),
    'primary_assists': (.70, .39, 13., 360),
    'high_danger_chances': (3.59, .43, 4., 360),
    'rush_attempts': (.46, .28, 10., 520),
    'takeaways': (1.32, .98, 5., 520),
    'giveaways': (2.11, 2.40, -2., 520),
    'minor_penalties': (.65, .62, -17., 520),
}


def _signals(rows, role):
    """Return bounded point contrasts, personal weights and denominator quality."""
    out = {}
    def add(key, sample, shrink, scale, approximate=False):
        den = sum(n*w for y,n,m,w in sample)
        if den:
            delta = sum((y-m*n)*w for y,n,m,w in sample) * scale / (den + shrink)
            out[key] = (max(-16., min(16.,delta)), den/(den+shrink), approximate)

    if role == 'G':
        add('sv', [(r['saves'],r['shots_against'],SAVE_BASE[r['season']],r['w'])
                   for r in rows if r['shots_against'] and r['saves'] is not None], 1500, 800)
        add('gsax', [(r['xg_against']-r['goals_against'],r['shots_against'],r.get('gsax_offset',0),r['w'])
                     for r in rows if r['shots_against'] and r['xg_against'] is not None
                     and r['goals_against'] is not None], 1500, 800)
        add('hd_sv', [(r['high_danger_saves'],r['high_danger_shots_against'],.808,r['w'])
                      for r in rows if r['high_danger_shots_against']
                      and r['high_danger_saves'] is not None], 600, 300)
        add('rebound_rate', [(r['rebound_attempts_against'],r['shots_against'],.187,r['w'])
                   for r in rows if r['shots_against'] and r['rebound_attempts_against'] is not None],
            1200, -180)
        return out
    minutes = 19 if role == 'D' else 15
    for stat,(f,d,scale,k) in RATES.items():
        subset = [r for r in rows if r[stat] is not None]
        approx = any(not r['toi_seconds'] for r in subset)
        add(stat, [(r[stat],(r['toi_seconds'] or r['gp']*60*minutes)/60,
                    r.get(stat+'_per_minute',(d if role == 'D' else f)/60), r['w']) for r in subset], k, 60*scale, approx)
    add('usage', [(r['toi_seconds']/60, r['gp'], minutes, r['w'])
                  for r in rows if r['toi_seconds']], 24, 1.75)
    add('faceoff', [(r['faceoff_wins'],r['faceoffs'],.5,r['w']) for r in rows
                    if r['faceoffs'] and r['faceoff_wins'] is not None], 80, 115)
    add('conversion', [(r['goals'],r['shots'],.06 if role == 'D' else .12,r['w'])
                       for r in rows if r['shots'] and r['goals'] is not None], 100, 100)
    add('above_xg', [(r['goals']-r['ixg'],r['shots'],0,r['w']) for r in rows
                     if r['shots'] and r['goals'] is not None and r['ixg'] is not None], 100, 100)
    for k in ('cf_pct','xgf_pct'):
        add(k, [(r[k]*r['toi_seconds']/60, r['toi_seconds']/60, 50., r['w']) for r in rows
                if r['toi_seconds'] and r[k] is not None], 720, .5)
    return out


# Each observed contrast is used at most once in any skill's blend.
BLEND = {
    'passing':{'assists':.30, 'primary_assists':.70},
    'net_front':{'high_danger_chances':.80},
    'speed':{'rush_attempts':.55},
    'stick_check':{'takeaways':.75},
    'positioning':{'xgf_pct':.70, 'cf_pct':.30, 'usage':.60},
    'anticipation':{'takeaways':.50,'usage':.35},
    'reception':{'giveaways':.40},
    'g_rebound_control':{'rebound_rate':1},
    'g_shot_read':{'hd_sv':.65, 'gsax':.35},
    'g_reaction':{'hd_sv':.65, 'gsax':.35},
    'finishing':{'above_xg':.65, 'goals':.35},
    'long_shot':{'shots':1},
    'off_puck':{'shots':.35,'ixg':.65},
    'hockey_sense':{'assists':.5,'usage':.5},
    'creativity':{'assists':.7},
    'shot_block':{'blocks':1},
    'aggression':{'hits':1},
    'puck_battle':{'hits':.40},
    'discipline':{'minor_penalties':1},
    'faceoff':{'faceoff':1},
    'endurance':{'usage':.70},
}
# Other skater skills use a shared level prior, never independent estimates.
FALLBACK = {'primary_assists':'assists', 'above_xg':'conversion','ixg':'goals',
            'minor_penalties':'pim', 'gsax':'sv', 'hd_sv':'sv'}
NEUTRAL = {'leadership','natural_fitness','shootout','composure','recovery',
           'teamwork','concentration','decisiveness','g_shootout','g_communication',
           'g_stick','g_behind_net','g_recovery','g_endurance'}


def _draft_prior(player, age):
    # Only for recent draft classes without NHL exposure. These are game scenarios.
    year, pick = player.get('draft_year'), player.get('draft_pick')
    if not year or not pick or age is None:
        return None
    if not str(year).isdigit() or not str(pick).isdigit():
        return None
    year, pick = int(year), int(pick)
    if not (2023 <= year <= CUTOFF.year and 1 <= pick <= (225 if year==2024 else 224) and 17 <= age <= 24):
        return None
    grade = (1 + (pick-1)/18)**(-.75)
    base = 62 + 15*grade + 1.6*min(3, max(0,age-18))
    target = 74 + 18*grade - .8*max(0,age-20)
    return base, _points(target)


def _estimate(rows, role, draft=None):
    gp = sum(r['gp']*r['w'] for r in rows)
    # From a reserve prior toward the NHL game anchor in Development33.cs.
    base = 74 + 10 * gp / (gp + (8 if role == 'G' else 16))
    if draft:
        base = draft[0]
    signals = _signals(rows,role)
    if role == 'G':
        level = base + .70*signals.get('gsax',signals.get('sv',(0,)))[0] + .30*signals.get('sv',(0,))[0]
    else:
        usage = .64 if role == 'D' else .42
        weights = {'usage':usage,'assists':.43,'goals':.32,'shots':.15}
        active = {k:w for k,w in weights.items() if k in signals}
        level = base + sum(signals[k][0]*w for k,w in active.items())
    attrs = {}
    kind = 'G' if role == 'G' else 'S'
    for key in KEYS[kind]:
        center = 75 if key == 'faceoff' else base
        value = center if key in NEUTRAL or key in BLEND else level
        method = 'prior' if value == center or not signals else 'level_prior'
        trace, confidence = '', 'low'
        present = defaultdict(float)
        for k,w in BLEND.get(key,{}).items():
            metric = k if k in signals else FALLBACK.get(k)
            if metric in signals:
                present[metric] += w
        if present:
            value = center + sum(signals[k][0]*w for k,w in present.items())
            method = 'game_proxy' if any(signals[k][2] for k in present) else 'stat_proxy'
            trace = '+'.join(present)
            if method == 'stat_proxy' and key in ('faceoff','aggression','shot_block'):
                if min(signals[k][1] for k in present) >= .5:
                    confidence = 'medium'
        attrs[key] = (_points(value),method,confidence,trace)
    return attrs, signals


def build(players, stats):
    """Return (profile rows, skill rows). Inputs must describe one cutoff and one league."""
    roster, data = _rows(players,stats)
    profiles, skills = [], []
    for pid in sorted(roster,key=int):
        player = roster[pid]
        role = POSITIONS.get(str(player.get('position') or '').upper())
        if not role:
            continue  # no defensible choice between 34 and 24
        age = _age(player.get('birth_date'))
        rows = data.get(pid,[])
        draft = None if rows else _draft_prior(player,age)
        attrs, signals = _estimate(rows,role,draft)
        mask = 0
        for i,(key,(value,method,confidence,trace)) in enumerate(attrs.items()):
            if method.endswith('prior'):
                mask |= 1 << i
            skills.append(dict(nhl_id=player['nhl_id'],skill=key,value=value,
                               skill_index=i,method=method,confidence=confidence,signal=trace))
        scores = {}
        for name,weights in ROLES.items():
            applies = (name == 'G' or name.startswith('G_')) == (role == 'G')
            scores['role_'+name] = (sum(attrs[k][0]*w for k,w in weights.items())/100
                                    if applies else None)
        overall = _points(scores['role_'+role])
        gp = sum(int(r['gp']) for r in rows if r['game_type']==2)
        playoff_gp = sum(int(r['gp']) for r in rows if r['game_type']==3)
        method = 'prior' if not signals else ('limited' if gp < 20 else 'aggregate')
        profiles.append(dict(nhl_id=player['nhl_id'],overall=overall,
            potential=max(overall,draft[1]) if draft else _potential(overall,age,role),age=age,
            prior_basis='draft_age' if draft else ('nhl_sample' if rows else 'reserve'),
            model=VERSION,as_of=CUTOFF.isoformat(),role=role,method=method,
            confidence='low',prior_mask=mask,regular_gp=gp,playoff_gp=playoff_gp,
            goalie_discrepancies=sum(r['discrepancy'] for r in rows),
            seasons='|'.join(map(str,sorted({r['season'] for r in rows}))),
            signals='|'.join(sorted(signals)),**scores))
    return profiles, skills
