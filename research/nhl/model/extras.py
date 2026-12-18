"""Position evidence, deployment and lineup-context estimates for the 2026-08-01 snapshot."""
from collections import Counter, defaultdict
from datetime import date
import csv
import hashlib
import json
from math import exp, fsum, sqrt
from pathlib import Path
import re
from statistics import median, pstdev

from .ratings import CUTOFF, WEIGHT, KEYS, _id, _points, _rows

ROOT = Path(__file__).resolve().parents[1]
SLOTS = ('LW','C','RW','LD','RD','G')
BROAD = {'F':('LW','C','RW'), 'D':('LD','RD'), 'G':('G',)}
SLOT = dict(L='LW',LW='LW',C='C',R='RW',RW='RW',LD='LD',RD='RD',G='G')
RIDGE = 18.0
BASE = {'F':'flex','D':'general','G':'balanced'}


def _tactics():
    src = (ROOT.parents[1] / 'Tactics42.cs').read_text(encoding='utf-8-sig')
    weights = list(map(int,re.search(r'Weights=\{([\d,]+)\}',src)[1].split(',')))
    specs = re.findall(r'new Tactic42\(([FDG]),"([^"]+)","([^"]+)",(?:null|"[^"]+"),\s*"([^"]+)"',src)
    if Counter(s[0] for s in specs) != {'F':8,'D':6,'G':5} or sum(weights)!=100:
        raise ValueError('review Tactics42.cs before recalculating NHL roles')
    result = {}
    for family,key,title,terms in specs:
        keys = terms.split()
        if len(keys) != len(weights) or not set(keys).issubset(KEYS['G' if family=='G' else 'S']):
            raise ValueError(key)
        result[key] = (family,title,dict(zip(keys,weights)))
    return result


TACTICS = _tactics()


def _ridge(samples, penalty=RIDGE):
    """Solve (X'X + L)b = X'y on sparse game rows, unpenalised home offset."""
    if not samples or penalty <= 0:
        raise ValueError('positive penalty and games required')
    keys = sorted({key for terms,y in samples for key in terms})
    idx = {key:i+1 for i,key in enumerate(keys)}
    n = len(keys)+1
    matrix = [([(0,1.0)]+[(idx[k],v) for k,v in sorted(terms.items())],y)
              for terms,y in samples]

    def product(v):
        result = [penalty*x for x in v]
        result[0] = 0.
        for terms,_ in matrix:
            u = sum(v[i]*x for i,x in terms)
            for i,x in terms:
                result[i] += x*u
        return result

    b, residual = [0.]*n, [0.]*n
    for terms,y in matrix:
        for i,x in terms:
            residual[i] += x*y
    direction = residual[:]
    norm = sum(x*x for x in residual)
    initial = max(norm,1)
    for _ in range(80):
        if norm <= 1e-16 * initial:
            break
        v = product(direction)
        step = norm / sum(x*y for x,y in zip(direction,v))
        b = [x+step*y for x,y in zip(b,direction)]
        residual = [x-step*y for x,y in zip(residual,v)]
        new_norm = sum(x*x for x in residual)
        direction = [x+(new_norm/norm)*y for x,y in zip(residual,direction)]
        norm = new_norm
    if norm > 1e-12 * initial:
        raise ValueError('ridge solution failed residual check')
    return b[0],{key:b[i] for key,i in idx.items()}


def _games():
    path=ROOT/'local'/'box25.csv'
    manifest=json.loads((ROOT/'sources.json').read_text(encoding='utf-8-sig'))
    if hashlib.sha256(path.read_bytes()).hexdigest()!=next(x['sha256'] for x in manifest if x['file']==path.name):
        raise ValueError('unexpected box25 source')
    games=defaultdict(list)
    seen=set()
    with path.open(encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f):
            gameday=date.fromisoformat(r['gameDate'])
            stage=int(r['seasonIdx'])
            if not (date(2025,9,1)<=gameday<=CUTOFF and stage in (2,3) and r['gameid'].startswith('20250'+str(stage))):
                raise ValueError('unexpected game cutoff')
            pid=r['playerId']
            slot=(r['gameid'],pid)
            if slot in seen:
                raise ValueError(f'duplicate participant {slot}')
            seen.add(slot)
            m,s=map(int,r['toi'].split(':'))
            sec=60*m+s
            if sec <= 0:
                continue
            goalie=r['position']=='G'
            games[gameday,stage,r['gameid']].append((
                pid, r['teamloc'], sec, r['position'],
                float(r['gsax'] if goalie else r['ixg']),
                float(r['goalsAgainst'] if goalie else r['goals']),
                0 if goalie else float(r['assists'])))
    return [((day,stage,gid),sorted(rows)) for (day,stage,gid),rows in sorted(games.items())]


def _design(games):
    samples=[]
    for (_,stage,_),lineup in games:
        if stage != 2:
            continue
        terms={}
        xgd=0.
        for pid,side,sec,pos,ixg,_,_ in lineup:
            if pos=='G':
                continue
            sign=1 if side=='home' else -1
            terms[pid]=sign*sec/3600
            xgd+=sign*ixg
        samples.append((terms,xgd))
    return samples


def _context(games,profiles):
    """Roster exposure, not shared shifts. Postseason is kept out of the ridge."""
    game_rows=defaultdict(list)
    samples=_design(games)
    if not samples:
        return {}
    _,coeff=_ridge(samples)
    goals=0.
    for (day,stage,gid),lineup in games:
        groups={'home':[0.,0.],'away':[0.,0.]}
        for pid,side,sec,pos,xg,g,a in lineup:
            if stage==2 and pos!='G':
                goals+=g
            if pid in profiles:
                groups[side][0]+=sec*int(profiles[pid]['overall'])
                groups[side][1]+=sec
        for pid,side,sec,pos,xg,g,a in lineup:
            if pid not in profiles:
                continue
            own,opp=groups[side],groups['away' if side=='home' else 'home']
            if own[1]<=sec or not opp[1]:
                continue
            mates=(own[0]-sec*int(profiles[pid]['overall']))/(own[1]-sec)
            rivals=opp[0]/opp[1]
            game_rows[pid].append((stage,sec,pos,mates,rivals,xg,a))
    goals_per_win=goals/len(samples)
    context={}
    fringe=defaultdict(list)
    effects={}
    for pid,rows in game_rows.items():
        regular=[r for r in rows if r[0]==2]
        total=sum(r[1] for r in regular)
        item=dict(games=len(regular),post_games=len(rows)-len(regular),seconds=total,
                  slots=Counter(r[2] for r in rows),series=[])
        context[pid]=item
        if not total:
            continue
        family=profiles[pid]['role']
        item['qot']=round(fsum(r[1]*r[3] for r in regular)/total,2)
        item['qoc']=round(fsum(r[1]*r[4] for r in regular)/total,2)
        if family=='G':
            effects[pid]=fsum(r[5] for r in regular)/(total/3600+18)
        elif pid in coeff:
            effects[pid]=coeff[pid]
        else:
            raise ValueError(f'position mismatch in context {pid}')
        if (120 if family!='G' else 180) <= total/60 <= {'F':420,'D':500,'G':900}[family]:
            fringe[family].append(effects[pid])
        block=5 if family=='G' else 10
        for i in range(0,len(regular)-block+1,block):
            chunk=regular[i:i+block]
            # Save residuals (G) or individual xG plus half the assists (F/D).
            val=fsum(r[5]+.5*r[6] for r in chunk)
            item['series'].append(3600*val/sum(r[1] for r in chunk))
    for pid,effect in effects.items():
        item=context[pid]
        family=profiles[pid]['role']
        item['effect']=round(effect,4)
        if len(fringe[family])>=10 and goals_per_win>0:
            baseline=median(fringe[family])
            gar=(effect-baseline)*item['seconds']/3600
            item.update(replacement=round(baseline,4),replacement_n=len(fringe[family]),
                        goals_above=round(gar,2),wins_above=round(gar/goals_per_win,2))
    return context


def _fit(player,profile,regular,ctx):
    family=profile['role']
    main=SLOT.get(player.get('position'))
    alternate=SLOT.get(player.get('alternate_position_observed'))
    draws=[r for r in regular if r.get('faceoffs') not in ('',None)]
    n=sum(int(float(r['faceoffs'])) for r in draws)
    gp=sum(float(r['gp']) for r in draws)
    out=[]
    for slot in SLOTS:
        games=sum(num for pos,num in ctx.get('slots',{}).items() if SLOT.get(pos)==slot)
        fit,why,confidence=-1,'unknown','unknown'
        if (slot=='G') != (family=='G'):
            fit,why,confidence=0,'goalie_skater_boundary','high'
        elif slot==main:
            fit,why,confidence=3,'listed_position','medium'
        elif slot not in BROAD[family]:
            pass
        elif games>=5:
            fit,why,confidence=2,'box_position','medium'
        elif slot==alternate or games:
            fit,why,confidence=1,'alternate_report','low'
        elif slot=='C' and n>=100 and gp and n/gp>=3:
            fit,why,confidence=1,'faceoff_volume','low'
        # Conditional role score is distinct from verified positional familiarity.
        role_key={'LW':'wing','RW':'wing','C':'C','LD':'D','RD':'D','G':'G'}[slot]
        grade=profile.get('role_'+role_key) if slot in BROAD[family] else None
        out.append(dict(nhl_id=player['nhl_id'],position=slot,fit=fit,confidence=confidence,
                        projected_grade=float(grade) if grade not in ('',None) else None,
                        grade_basis=role_key if grade not in ('',None) else None,
                        basis=why,listed_games_202526=games if ctx else None,
                        as_of=CUTOFF.isoformat()))
    return out


def _tactical(family,profile,skills):
    scores={}
    for key,(group,_,weights) in TACTICS.items():
        scores['tactic_'+key]=(sum(int(skills[k]['value'])*w for k,w in weights.items())/100
                               if family==group else None)
    # A high imputed skill must not turn a goalie into a puck-handling specialist.
    support={key:sum(w for k,w in terms.items() if skills[k]['method'].endswith('proxy'))
             for key,(group,_,terms) in TACTICS.items() if family==group}
    ranked=sorted((k for k in support if support[k]>=20),
                  key=lambda k:(-scores['tactic_'+k],k))
    spread=scores['tactic_'+ranked[0]]-scores['tactic_'+ranked[-1]] if ranked else 0
    neutral=profile['method']=='prior' or spread<.5
    main=BASE[family] if neutral else ranked[0]
    second=None if neutral else ranked[1]
    direct=[(int(r['value'])-int(profile['overall']),k)
            for k,r in skills.items() if r['method'] in ('stat_proxy','game_proxy')]
    strong=sorted([(d,k) for d,k in direct if d>=2],key=lambda t:(-t[0],t[1]))[:3]
    weak=sorted([(d,k) for d,k in direct if d<=-2])[:3]
    return dict(primary_tactic=main,secondary_tactic=second,style_ru=TACTICS[main][1],
                primary_evidence_pct=support[main],
                tactic_basis='neutral_prior' if neutral else 'role_projection',
                strengths='|'.join(k for _,k in strong) or None,
                weaknesses='|'.join(k for _,k in weak) or None,**scores)


def _usage(family,profile,regular):
    def total(k):
        vals=[float(r[k]) for r in regular if r.get(k) not in ('',None)]
        return round(sum(vals)) if vals else None

    timed=[r for r in regular if r.get('toi_seconds') and float(r['toi_seconds'])>0]
    sec=sum(float(r['toi_seconds'])*WEIGHT[int(r['season'])] for r in timed)
    gp=sum(float(r['gp'])*WEIGHT[int(r['season'])] for r in timed)
    mins=sec/(60*gp) if gp else None
    status='unknown'
    if mins is not None and int(profile['regular_gp'])>=10:
        if family=='G':
            starts=[(float(r['starts']),WEIGHT[int(r['season'])]) for r in regular
                    if r.get('starts') not in ('',None)]
            if starts:
                use=sum(n*w for n,w in starts)/sum(w for n,w in starts)
                status='starter' if use>=41 else 'tandem' if use>=25 else 'backup'
        elif family=='F':
            status='top_six' if mins>=16 else 'middle_six' if mins>=13 else 'depth'
        else:
            status='first_pair' if mins>=21 else 'second_pair' if mins>=17 else 'third_pair'
    def seasons(k):
        return '|'.join(str(r['season']) for r in regular if r.get(k) not in ('',None)) or None
    pp_shots=total('powerPlay_sa')
    pp_saves=total('powerPlay_saves')
    zone_rows=[r for r in timed if r.get('offensive_start_pct') not in ('',None)]
    zone=(sum(float(r['offensive_start_pct'])*float(r['toi_seconds']) for r in zone_rows)
          /sum(float(r['toi_seconds']) for r in zone_rows)) if zone_rows else None
    return dict(deployment=status,avg_minutes=round(mins,2) if mins is not None else None,
                offensive_zone_start_pct=round(zone,2) if zone is not None else None,
                pp_fit=profile.get('role_PP') or None,
                pk_fit=profile.get('role_G_PK' if family=='G' else 'role_PK') or None,
                pp_goals=total('pp_goals'),pp_goals_seasons=seasons('pp_goals'),
                pp_points=total('pp_points'),pp_points_seasons=seasons('pp_points'),
                sh_points=total('sh_points'),sh_points_seasons=seasons('sh_points'),
                goalie_pp_sa=pp_shots,goalie_pp_seasons=seasons('powerPlay_sa'),
                goalie_pp_save_fraction=round(pp_saves/pp_shots,4)
                    if pp_shots and pp_saves is not None else None)


def _trajectory(profile):
    age=profile['age']
    role=profile['role']
    now=int(profile['overall'])
    if age in (None,'') or profile['potential'] in (None,''):
        return dict(age_stage='unknown',growth_room=None,projected_1y=None,projected_3y=None,
                    projected_5y=None,development_outlook='unknown')
    age=int(age)
    peak={'F':27,'D':28,'G':28}[role]
    ceiling=int(profile['potential'])
    stage=('prospect' if age<=21 else 'development' if age<peak-2 else
           'plateau' if age<=peak+3 else 'veteran')
    room=max(0,ceiling-now)
    outlook=('decline_risk' if stage=='veteran' else 'large_room' if room>=8 else
             'moderate_room' if room>=3 else 'limited_room')
    output=dict(age_stage=stage,growth_room=room,development_outlook=outlook)
    value=now
    for yr in range(1,6):
        age_now=age+yr-1
        learning=.30+1.22/(1+exp((value-75)/5.7))
        gain=2.2*learning/(1+exp((age_now-peak+1.5)/2.45))
        drift=max(0,age_now-peak-2)
        wear=.21*drift*drift/(3+drift)
        value=max(1,min(ceiling,value+min(max(0,ceiling-value),gain)-wear))
        if yr in (1,3,5):
            output['projected_'+str(yr)+'y']=_points(value)
    return output


def _uncertainty(profile,regular,ctx):
    family=profile['role']
    series=ctx.get('series',[])
    deviation=pstdev(series) if len(series)>=3 else None
    stability=50
    if deviation is not None:
        median_sd={'F':.35,'D':.22,'G':.71}[family]
        weight=len(series)/(len(series)+5)
        stability=_points(50+weight*40*(1-deviation/median_sd))
    # Recorded contact exposure is not a diagnosis. No inference from missed games.
    exposure=[r for r in regular if all(r.get(k) not in ('',None)
              for k in ('hits_taken','blocks','toi_seconds')) and float(r['toi_seconds'])>0]
    risk=50
    contact=None
    if family!='G' and exposure:
        minutes=sum(float(r['toi_seconds'])/60 for r in exposure)
        events=sum(float(r['hits_taken'])+float(r['blocks']) for r in exposure)
        contact=60*events/minutes
        prior=6.2 if family=='F' else 9.5
        risk=_points(50+max(-10,min(10,(contact-prior)*1.5*minutes/(minutes+900))))
    return dict(stability=stability,stability_blocks=len(series),
                stability_sd=round(deviation,4) if deviation is not None else None,
                stability_basis='regular_202526_blocks' if deviation is not None else 'neutral_prior',
                injury_tendency=risk,contact_events_per60=round(contact,3) if contact is not None else None,
                injury_basis='contact_exposure_only' if contact is not None else 'neutral_prior',
                injury_confidence='low')


def build(players,stats,profiles,skills):
    """Return six slot rows and one extended host-only record per rated ID."""
    roster,_=_rows(players,stats)
    refs={_id(row):row for row in profiles}
    if len(refs)!=len(profiles) or not refs.keys()<=roster.keys():
        raise ValueError('invalid profile set')
    ability=defaultdict(dict)
    for row in skills:
        pid=_id(row)
        key=row['skill']
        if key in ability[pid] or pid not in refs or not 1<=int(row['value'])<=99:
            raise ValueError(f'bad skill input {pid}/{key}')
        ability[pid][key]=row
    years=defaultdict(list)
    for row in stats:
        if int(row['game_type'])==2 and float(row['gp'] or 0)>0:
            years[_id(row)].append(row)
    for group in years.values():
        group.sort(key=lambda r:(int(r['season']),r.get('club') or ''))
    has_boxes=any('box25.csv' in str(r.get('source') or '').split('|') for r in stats)
    box=_context(_games(),refs) if has_boxes else {}
    positions=[]
    extra=[]
    for pid in sorted(refs,key=int):
        profile=refs[pid]
        player=roster[pid]
        family=profile['role']
        regular=years[pid]
        ctx=box.get(pid,{})
        if set(ability[pid])!=set(KEYS['G' if family=='G' else 'S']):
            raise ValueError(f'incomplete skill set {pid}')
        slots=_fit(player,profile,regular,ctx)
        positions.extend(slots)
        details=dict(nhl_id=player['nhl_id'],as_of=CUTOFF.isoformat(),model='nhl-context-v1',
                  position_main=player.get('position'),
                  position_extra='|'.join(r['position'] for r in slots if r['fit'] in (1,2)) or None,
                  position_map=''.join('?' if r['fit']==-1 else str(r['fit']) for r in slots),
                  context_regular_games=ctx.get('games'),context_playoff_games=ctx.get('post_games'),
                  context_source='box25.csv' if ctx else None,
                  teammate_overall=ctx.get('qot'),opponent_overall=ctx.get('qoc'),
                  contribution_model=('goalie_gsax' if family=='G' else 'lineup_ridge')
                        if ctx.get('effect') is not None else None,
                  effect_per60=ctx.get('effect'),replacement_per60=ctx.get('replacement'),
                  replacement_n=ctx.get('replacement_n'),gar_proxy=ctx.get('goals_above'),
                  war_proxy=ctx.get('wins_above'),confidence='low',host_only=1)
        details.update(_tactical(family,profile,ability[pid]))
        details.update(_usage(family,profile,regular))
        details.update(_trajectory(profile))
        details.update(_uncertainty(profile,regular,ctx))
        extra.append(details)
    return positions,extra


def validate_lineups():
    """Forward holdout of game-level xG differential, using only eligible regular games."""
    games=_design(_games())
    pivot=int(len(games)*.8)
    train,test=games[:pivot],games[pivot:]
    home,model=_ridge(train)
    average=fsum(y for terms,y in train)/len(train)
    residuals=[y-home-fsum(model.get(k,0)*v for k,v in terms.items()) for terms,y in test]
    return dict(train=len(train),test=len(test),
        mae_home_only=round(fsum(abs(y-average) for terms,y in test)/len(test),4),
        mae_lineup=round(fsum(abs(e) for e in residuals)/len(test),4),
        rmse_home_only=round(sqrt(fsum((y-average)**2 for terms,y in test)/len(test)),4),
        rmse_lineup=round(sqrt(fsum(e*e for e in residuals)/len(test)),4))


if __name__=='__main__':
    print(validate_lineups())
