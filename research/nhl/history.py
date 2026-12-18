"""Two additional archive seasons for people in the opening directory. No model input."""
from collections import defaultdict, Counter
from hockey import rows,num,pid,code,norm,team
from inputs import SOURCES,ROOT,read

def older(people):
    names=defaultdict(set)
    for i,p in people.items():
        if p['position']=='G':
            names[norm(p['last_name'])].add(i)
    totals={}
    partial=[]
    for f in ('past2.csv','pastpo2.csv'):
        t=2 if f=='past2.csv' else 3
        for r in rows(f):
            i=r['playerId']
            if i not in people:continue
            y=int(r['seasonId'])
            k=(i,y,t)
            if r.get('skater_report')=='realtime':
                if k in totals:
                    for m,c in [('hits','hits'),('blocks','blockedShots'),('takeaways','takeaways'),('giveaways','giveaways')]:
                        totals[k][m]=num(r[c])
                continue
            gp=num(r['gamesPlayed'])
            s=dict(nhl_id=i,season=y,game_type=t,clubs='|'.join(sorted(set(r['teamAbbrevs'].split(',')))),source=f,gp=gp,
                toi_seconds=round(gp*num(r['timeOnIcePerGame'])))
            for m,c in [('goals','goals'),('assists','assists'),('pim','penaltyMinutes'),('shots','shots'),('plus_minus','plusMinus'),
                    ('pp_goals','ppGoals'),('pp_points','ppPoints'),('sh_goals','shGoals'),('sh_points','shPoints'),
                    ('gw_goals','gameWinningGoals'),('ot_goals','otGoals'),('ev_goals','evGoals'),('ev_points','evPoints')]:
                s[m]=num(r[c])
            totals[k]=s
    for year in (2021,2022):
        y=code(year)
        prefix=f"{year}-{year+1}_"
        for r in rows(f'le{year}.csv'):
            i=pid(r['playerId'])
            if i not in people:continue
            gp=num(r['gamesPlayed'])
            k=i,y,int(r['idx_season_type'])
            s=dict(nhl_id=i,season=y,game_type=k[2],club=r["team_tri"],gp=gp,
                goals=num(r["goals"]),assists=num(r["assists"]),shots=num(r["shots"]),pim=num(r["penaltyMinutes"]),
                toi_seconds=num(r["timeOnIce"]) if r["positionCode"]=="G" else round(gp*num(r["avgTimeOnIcePerGame"])),
                source=f'le{year}.csv')
            for m,v in [('pp_goals','powerPlayGoals'),('sh_goals','shorthandedGoals'),('gw_goals','gameWinningGoals'),
                        ('goals_against','goalsAgainst'),('saves','saves'),('shots_against','shotsAgainst'),('wins','wins'),
                        ('starts','gamesStarted'),('shutouts','shutouts'),('plus_minus','plusMinus')]:
                if r.get(v): s[m]=num(r[v])
            partial.append(s)
            if r["positionCode"]=='G':
                g=totals.setdefault(k,dict(nhl_id=i,season=y,game_type=k[2],clubs='',source=s['source']))
                g['clubs']=(g['clubs']+'|'+s['club']).strip('|')
                for m,val in s.items():
                    if m not in ('season','game_type','source','club','nhl_id') and val is not None:g[m]=g.get(m,0)+val
        for r in rows(prefix+'skater_data.csv'):
            k=r['PlayerID'],y,2
            if k not in totals or num(r['GP'])!=totals[k]['gp']:continue
            totals[k].update(ixg=num(r['ixG']),hits=num(r['Hits']),blocks=num(r['Shots Blocked']),primary_assists=num(r['First Assists']),
                takeaways=num(r['Takeaways']),giveaways=num(r['Giveaways']),faceoff_wins=num(r['Faceoffs Won']),
                faceoffs=num(r['Faceoffs Lost'])+num(r['Faceoffs Won']),extra_sources=prefix+'skater_data.csv')
        gb={norm(r['Player']):r for r in rows(prefix+'goalie_bios.csv')}
        for r in rows(prefix+'goalie_data.csv'):
            b=gb.get(norm(r['Player']))
            if not b:continue
            candidates=[i for i in names[norm(r['Player'].split()[-1])] if people[i]['birth_date']==b['Date of Birth']]
            if len(candidates)!=1:continue
            i=candidates[0]
            k=i,y,2
            if k not in totals or num(r['GP'])!=totals[k]['gp']:
                if 'ARI' not in r['Team']:continue
                totals[k]=dict(nhl_id=i,season=y,game_type=2,clubs='|'.join(team(c.strip()) for c in r['Team'].split(',')),
                      gp=num(r['GP']),toi_seconds=round(num(r['TOI'])*60),saves=num(r['Saves']),goals_against=num(r['Goals Against']),
                      shots_against=num(r['Shots Against']),source=prefix+'goalie_data.csv')
            totals[k].update(xg_against=num(r['xG Against']),high_danger_shots_against=num(r['HD Shots Against']),
                    high_danger_saves=num(r['HD Saves']),rebound_attempts_against=num(r['Rebound Attempts Against']),
                    extra_sources=prefix+'goalie_data.csv')
    groups=defaultdict(list)
    for x in partial:groups[x['nhl_id'],x['season'],x['game_type']].append(x)
    for x in read(ROOT/'facts/ari_archive.csv'):
        k=x['nhl_id'],int(x['season']),2
        if k not in totals:continue
        for field in ('starts','wins','shutouts','goals','assists','pim'):
            if all(row.get(field) is not None for row in groups[k]):
                totals[k][field]=num(x[field])+sum(row[field] for row in groups[k])
        totals[k]['extra_sources']=totals[k].get('extra_sources','')+'|facts/ari_archive.csv'
    for k,s in totals.items():
        if len(groups[k])==1 and '|' not in s['clubs'] and groups[k][0]['toi_seconds']!=s['toi_seconds']:
            # One club only, retain the conflicting split alongside the season total.
            row=groups[k][0]
            row['alternate_toi_seconds']=row['toi_seconds']
            row['toi_seconds']=s['toi_seconds']
            row['toi_source']=s['source']
        if 'ARI' in s['clubs']:
            v=dict(nhl_id=k[0],season=k[1],game_type=k[2],club='ARI',source=s['source']+'|ARI_residual')
            for f in ('gp','toi_seconds','goals','assists','shots','plus_minus','pim','pp_goals','sh_goals','gw_goals','saves','shots_against','goals_against','starts','wins','shutouts'):
                if s.get(f)!=None and all(x.get(f)!=None for x in groups[k]):v[f]=s[f]-sum(x[f] for x in groups[k])
            if v['gp']>0:partial.append(v)
        if s.get('shots_against'):
            s['save_pct']=round(s['saves']/s['shots_against'],6)
            s['gaa']=round(s['goals_against']*3600/s['toi_seconds'],5)
            if s.get('xg_against') is not None:s['gsax']=round(s['xg_against']-s['goals_against'],3)
        if s.get('goals')!=None and s.get('assists')!=None:s['points']=s['goals']+s['assists']
        s['atoi_seconds']=round(s['toi_seconds']/s['gp'],2)
    return list(totals.values()),partial

def goalie_details(stats):
    special=defaultdict(list)
    for r in rows('box24g.csv'):
        if r['toi']!='00:00':
            special[r['playerId'],int(r['seasonIdx'])].append(r)
    for s in stats:
        if s.get('shots_against') is None:continue
        if s['season']==20242025:
            group=special[s['nhl_id'],s['game_type']]
            if len(group)==s['gp']:
                for strength in ('evenStrength','powerPlay','shorthanded'):
                    ab=[x[strength+"ShotsAgainst"] for x in group]
                    if all('/' in x for x in ab):
                        s[strength+'_sa']=sum(int(x.split('/')[1]) for x in ab)
                        s[strength+'_saves']=sum(int(x.split('/')[0]) for x in ab)
                s['extra_sources']=(s.get('extra_sources','')+'|box24g.csv').strip('|')
        if s.get('high_danger_shots_against'):
            s['high_danger_sv']=round(s['high_danger_saves']/s['high_danger_shots_against'],6)
        if s.get('rebound_attempts_against')!=None and s.get('shots_against'):
            s['rebound_attempts_per_100_sa']=round(s['rebound_attempts_against']*100/s['shots_against'],3)
        # NHL goalie box score strength labels refer to the attacking team.
        if s.get('powerPlay_sa'):
            s['pk_save_pct']=round(s['powerPlay_saves']/s['powerPlay_sa'],6)
        s['stick_plays']=None
