"""Optional 2026/27 potential signal. Never import in the opening, fitting or validation code."""
import csv
from collections import Counter,defaultdict
from pathlib import Path
from . import O1, read, digest, frozen
from .events import game_context, seconds

BASE='https://github.com/justinjjlee/NHL-Analytics/blob/f21ebfabb76500d948420ba9ed8758e564ce24be/latest/'
BOX=BASE+'box/2026_box_player.csv'
PBP=BASE+'play/2026_playbyplay.csv'
SOURCE=BOX+'|'+PBP
HERE=Path(__file__).resolve().parent
STAGE=HERE/'local'
HASHES={'games26':'7604acdc69262492267e690111cf4911722ef769eef68d04304a63105b334d8f',
        'draws26':'e3ffd9aa7cac3fb9049263b2e2209713a606d16edc23f3b4ca6ce8011e7d9714',
        'keepers26':'763eaaa72a64dcb3cea264afffa4ee6737b748d999ccd7ed43bf8e81d617eaf4'}
KEYS={'id','season','gp','shots','assists','seconds','ppGoals','draws','partnerCount','partnerP60',
      'starts','saves','high_danger_shots_against','high_danger_saves','source'}


def stage(box_file,pbp_file,target=STAGE):
    """Recreate the minimal, club-free inputs from previously acquired, pinned NHL-Analytics CSVs."""
    products=defaultdict(list)
    totals=Counter()
    def valid(r):
        return r['seasonIdx']=='2' and r['gameid'].startswith('202602') and '2026-09-29'<=r['gameDate'][:10]<='2026-12-16'
    with Path(box_file).open(encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f):
            if not valid(r) or seconds(r['toi'])==0:
                continue
            def integer(k):
                if not r[k] and r['position']=='G' and float(r['shotsAgainst'])==0:
                    return 0
                x=float(r[k])
                if x<0 or int(x)!=x:
                    raise ValueError(f'Invalid integer {k}')
                return int(x)
            row=[int(r['gameid'][-4:]),int(r['teamloc']=='home'),int(r['playerId']),seconds(r['toi'])]
            if r['position']=='G':
                products['keepers26'].append(row+[int(r['starter']=='True')]+[
                    integer(k) for k in ('shotsAgainst','saves','hd_shots_against','hd_goals_against')])
            else:
                products['games26'].append(row+[integer(k) for k in ('goals','assists','powerPlayGoals','sog')])
    seen=set()
    with Path(pbp_file).open(encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f):
            if not valid(r) or r['idx_season']!='20262027' or r['typeDescKey']!='faceoff':
                continue
            event=r['gameid'],r['eventId']
            if event in seen:
                raise ValueError('Duplicate event')
            seen.add(event)
            pair=[r['details.'+k+'PlayerId'] for k in ('winning','losing')]
            if all(pair):
                totals.update(int(float(i)) for i in pair)
    products['draws26']=sorted(totals.items())
    target.mkdir(exist_ok=True,parents=True)
    for name in HASHES:
        f=target/(name+'.csv')
        with f.open('w',encoding='ascii',newline='') as out:
            csv.writer(out,lineterminator='\n').writerows(products[name])
        if digest(f)!=HASHES[name]:
            raise ValueError('Different input release for '+name)


def goalie_before():
    """Only for this comparison. Historical NHL-Analytics estimates replace the IceAnalytics HD definition."""
    path=O1/'ShotEstimates.csv'
    if digest(frozen(path))!='9cae95a1e611aaf717d36e41e0b0accf9cd53810bcf87d45db2377023d4dbf6e':
        raise ValueError('Unexpected NHL-Analytics 2025/26 denominator')
    src=next(r['source_url'] for r in read(O1/'InputFiles.csv') if r['file']=='box25.csv')
    return [dict(id='nhl'+r['nhl_id'],high_danger_shots_against=int(r['high_danger_shots_against']),
                 high_danger_saves=int(r['high_danger_saves']),source=src)
            for r in read(path) if r['season']=='20252026' and r['game_type']=='2' and r['source']=='box25.csv'
            and r['high_danger_shots_against'] and r['high_danger_saves']]


def load():
    """Return no signal when the optional isolated snapshot is absent. Reject partial or altered snapshots."""
    if not any((STAGE/(name+'.csv')).exists() for name in HASHES):
        return []
    def rows(name):
        path=STAGE/(name+'.csv')
        if digest(path)!=HASHES[name]:
            raise ValueError('Unexpected supplemental source: '+name)
        with path.open(encoding='ascii',newline='') as f:
            for r in csv.reader(f):
                yield tuple(map(int,r))
    lineups=defaultdict(list)
    seasons=defaultdict(Counter)
    draws=dict(rows('draws26'))
    seen=set()
    for name in ('games26','keepers26'):
        for game,side,raw,sec,*v in rows(name):
            if (game,raw) in seen or sec<=0 or side not in (0,1):
                raise ValueError('Unresolved or duplicate appearance')
            seen.add((game,raw))
            p='nhl'+str(raw)
            a=seasons[p,2026]
            a.update(gp=1,seconds=sec)
            # side is only a within-game home/away bit, never an organization or transfer.
            g=dict(id=p,club=side,seconds=sec)
            if name=='keepers26':
                start,sa,sv,hard,ga=v
                if sv>sa or ga>hard:
                    raise ValueError('Invalid goalie splits')
                a.update(shots=sa,saves=sv,starts=start,high_danger_shots_against=hard,high_danger_saves=hard-ga)
                g.update(position='G')
            else:
                goals,assists,pp,shots=v
                a.update(shots=shots,assists=assists,ppGoals=pp)
                a['draws']=draws.get(raw,0)
                g.update(position='F',goals=goals,assists=assists)
            lineups[game].append(g)
    if len(lineups)!=550 or sum(draws.values())!=62680:
        raise ValueError('Incomplete 2026/27 sample')
    game_context(lineups,seasons,2026)
    return [dict(id=p,season=y,source=SOURCE,**{k:v for k,v in row.items() if k in KEYS})
            for (p,y),row in sorted(seasons.items())]


if __name__=='__main__':
    import sys
    if len(sys.argv)!=3:
        raise SystemExit('python -m nhl.future 2026_box_player.csv 2026_playbyplay.csv')
    stage(*sys.argv[1:])
