"""Use box scores for workload and context. Restrict on-target modelling to pre-cutoff events."""
from collections import Counter, defaultdict
from datetime import date
import csv
from math import hypot, degrees, atan2


def seconds(t):
    m, s = t.split(':')
    return 60*int(m)+int(s)


def numeric(value):
    x = float(value)
    return int(x) if x.is_integer() else x


def box(path, season, manifest, people, seasons):
    """Played games only. Do not copy future cumulative stats or box xG over the season source."""
    games, lineups, by_club, seen = [], defaultdict(list), defaultdict(list), set()
    with path.open(encoding='utf-8-sig', newline='') as fh:
        for r in csv.DictReader(fh):
            if r['seasonIdx'] not in ('2','3'):
                continue
            d, gid, p = r['gameDate'], r['gameid'], 'nhl'+r['playerId']
            if not (f'{season}-09' <= d < f'{season+1}-08' and gid.startswith(str(season))):
                raise ValueError(f'Undated or wrong year: {gid}')
            toi, keeper = seconds(r['toi']), r['position']=='G'
            if not toi:
                continue
            if p not in people or (p,gid) in seen:
                raise ValueError(f'Unresolved or duplicate box event {gid}/{p}')
            seen.add((p,gid))
            g = dict(id=p, season=season, game_id=gid, date=d, stage='RS' if r['seasonIdx']=='2' else 'PO',
                     club=r['abbrev'], seconds=toi, position=r['position'], home=int(r['teamloc']=='home'),
                     source=manifest['source_url'], published=manifest['published_at'], retrieved=manifest['retrieved_at'])
            for src,dst in [('pim','pim'), ('goals','goals'), ('assists','assists'), ('sog','shots'),
                            ('blockedShots','blocks'), ('hits','hits'), ('giveaways','giveaways'),
                            ('takeaways','takeaways'), ('plusMinus','plusMinus'), ('powerPlayGoals','ppGoals'),
                            ('shifts','shifts'), ('shotsAgainst','shots'), ('saves','saves')]:
                if r[src]:
                    g[dst]=numeric(r[src])
            if keeper:
                g['starter']=int(r['starter']=='True')
                g['pk_saves'],g['pk_sa']=map(int,r['powerPlayShotsAgainst'].split('/'))
                if g['saves']>g['shots'] or g['pk_saves']>g['pk_sa']:
                    raise ValueError('Impossible box score')
            games.append(g)
            if g['stage']=='RS':
                lineups[gid].append(g)
                by_club[g['club'],gid].append(g)
    # Back-to-back starts require consecutive team games. Days are calendar days.
    last={}
    for (club,gid),roster in sorted(by_club.items(),key=lambda z:(z[1][0]['date'],z[0][1])):
        starter=[g for g in roster if g.get('starter')]
        if len(starter)!=1:
            last.pop(club,None)
            continue
        g=starter[0]
        p=g['id']
        agg=seasons[p,season]
        d=date.fromisoformat(g['date'])
        prev=last.get(club)
        last[club]=(p,d)
        same=bool(prev and prev[0]==p)
        g['repeat_start']=int(same)
        g['b2b']=int(same and (d-prev[1]).days==1)
        for key,val in [('repeated_starts', g['repeat_start']), ('b2b_starts',g['b2b']),
                        ('b2b_sa',g['b2b']*g['shots']), ('b2b_saves',g['b2b']*g['saves'])]:
            agg[key]=agg.get(key,0)+val
    if season==2025:
        game_context(lineups,seasons,season)
    return games


def game_context(lineups,seasons,season):
    # Leave out current game, use all skaters dressed rather than claim simultaneous shifts.
    yearly=defaultdict(Counter)
    for roster in lineups.values():
        for g in roster:
            if g['position']!='G':
                yearly[g['id']].update(seconds=g['seconds'],points=g['goals']+g['assists'])
    # Fixed prior avoids including the target player, even indirectly through a league-wide mean.
    prior=1.65
    partners=defaultdict(set)
    sums=defaultdict(Counter)
    for roster in lineups.values():
        strengths=defaultdict(Counter)
        for g in roster:
            if g['position']=='G':
                continue
            y=yearly[g['id']]
            rate=(3600*(y['points']-g['goals']-g['assists'])+10*3600*prior)/(y['seconds']-g['seconds']+36000)
            g['own_prior_p60']=rate
            strengths[g['club']].update(w=g['seconds'], wx=g['seconds']*rate)
        if len(strengths)!=2:
            raise ValueError('Unpaired NHL teams')
        for g in roster:
            c=g['club']
            partners[g['id']].update(r['id'] for r in roster if r['club']==c and
                                     r['position']!='G' and r['id']!=g['id'])
            other=next(k for k in strengths if k!=c)
            g['opponent']=other
            team,opp=strengths[c],strengths[other]
            w=g['seconds'] if g['position']!='G' else 0
            team_rate=(team['wx']-w*g.pop('own_prior_p60',0))/(team['w']-w)
            opp_rate=opp['wx']/opp['w']
            g['teammates_p60'],g['opponents_p60']=round(team_rate,5),round(opp_rate,5)
            sums[g['id']].update(w=g['seconds'],tm=team_rate*g['seconds'],opp=opp_rate*g['seconds'])
    for p,s in sums.items():
        mean=round(s['tm']/s['w'],5)
        seasons[p,season].update(teammates_p60=mean, opponents_p60=round(s['opp']/s['w'],5),
                                 partnerP60=mean,partnerCount=len(partners[p]))


def spatial(path,seasons):
    """Smoothed league chance of scoring conditional on hitting the net, holding out each goalie."""
    total, by_goalie=Counter(),defaultdict(Counter)
    events=[]
    previous=None
    seen=set()
    with path.open(encoding='utf-8-sig', newline='') as fh:
        reader=csv.reader(fh)
        header=next(reader)
        if (header[9],header[12],header[13],header[18],header[23])!=(
                'typeDescKey','details.xCoord','details.yCoord','details.shotType','details.goalieInNetId'):
            raise ValueError('Unknown play-by-play schema')
        for r in reader:
            if r[2]!='2':
                continue
            if r[1]!='20252026' or not '2025-09'<=r[3]<'2026-05':
                raise ValueError('Wrong event season')
            event=(r[0],r[4])
            if event in seen:
                raise ValueError('Duplicate play-by-play event')
            seen.add(event)
            prior,previous=previous,None
            if r[9] not in ('shot-on-goal','goal') or r[8]=='SO' or not r[23] or r[14]!='O' or not r[12] or not r[13]:
                continue
            keeper='nhl'+r[23].split('.')[0]
            x,y=89-abs(float(r[12])),float(r[13])
            if x<0:  # behind the goal line requires its own context
                continue
            key=(r[0],r[7],keeper)
            t=seconds(r[5])
            goal=int(r[9]=='goal')
            repeated=bool(prior and prior[0]==key and 0<=t-prior[1]<=4)
            lateral=repeated and y*prior[2]<0 and abs(y-prior[2])>=10
            if not goal:
                previous=(key,t,y)
            d,a=hypot(x,y),degrees(atan2(abs(y),x))
            typ='tip' if r[18] in ('bat','tip-in','deflected') else 'snap' if r[18] in ('snap','wrist') else r[18] or 'other'
            band=sum(d>v for v in (10,20,30,45,60))
            bins=((),(band,), (band,int(a//25)), (band,int(a//25),typ,repeated))
            for s in bins:
                total[s,0]+=1
                total[s,1]+=goal
                by_goalie[keeper][s,0]+=1
                by_goalie[keeper][s,1]+=goal
            splits=dict(near=d<=20, sharp=a>=55, snap=typ=='snap', lateral=lateral)
            events.append((keeper,goal,bins,splits))
    counts=defaultdict(Counter)
    score=baseline=0
    for keeper,goal,bins,splits in events:
        own=by_goalie[keeper]
        p=0.
        for b,k in zip(bins,(0,100,60,35)):
            p=(total[b,1]-own[b,1]+p*k)/(total[b,0]-own[b,0]+k)
            if b==():
                baseline+=(goal-p)**2
        score+=(goal-p)**2
        for split,yes in splits.items():
            c=counts[keeper]
            c[split+'_sa']+=int(yes)
            c[split+'_saves']+=int(yes)*(1-goal)
            c[split+'_expected_saves']+=int(yes)*(1-p)
    for keeper,count in counts.items():
        seasons[keeper,2025].update({k:round(v,5) for k,v in count.items()})
    return dict(events=len(seen),sog=len(events),goalies=len(counts),brier=round(score/len(events),7),
                brier_mean=round(baseline/len(events),7),lateral=sum(c['lateral_sa'] for c in counts.values()))
