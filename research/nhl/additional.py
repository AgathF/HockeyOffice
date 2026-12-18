"""Independent observations that stay out of training and rating windows."""
from collections import Counter, defaultdict
from hockey import rows,num,norm,code,pid
from inputs import SOURCES

def complete(stats,people):
    players={p['nhl_id']:p for p in people}
    inputs={s['file']:s for s in SOURCES}
    grouped=defaultdict(list)
    for year in range(2021,2025):
        f=f'le{year}.csv'
        for r in rows(f):
            if r.get('playerId'):
                grouped[int(pid(r['playerId'])),code(year),int(r['idx_season_type'])].append(dict(r,gp=num(r['gamesPlayed']),file=f))
        if year>=2023:continue
        f=f'{year}-{year+1}_skater_onice_data.csv'
        records={int(pid(r['PlayerID'])):r for r in rows(f) if r['PlayerID']}
        for s in stats:
            if s['season']!=code(year) or s['game_type']!=2:continue
            rec=records.get(s['nhl_id'])
            if not rec or num(rec['GP'])!=s['gp']:continue
            for field,c in [('cf_pct','CF%'),('ff_pct','FF%'),('xgf_pct','xGF%'),('scf_pct','SCF%'),('hdcf_pct','HDCF%'),
                 ('xgf60','xGF/60'),('xga60','xGA/60'),('pdo','PDO'),('offensive_start_pct','Off.\xa0Zone Start %')]:
                s[field]=num(rec[c])
            s['extra_sources']=((s['extra_sources'] or '')+'|'+f).strip('|')
    for r in rows('box25.csv'):
        if r['toi']=='00:00' and not num(r['shotsAgainst']) and not r['decision'] and not num(r['shifts']):continue
        grouped[int(r['playerId']),20252026,int(r['seasonIdx'])].append(dict(r,gp=1,file='box25.csv'))
    byname=defaultdict(list)
    for p in people:byname[norm(p['first_name']+' '+p['last_name'])].append(p['nhl_id'])
    dd=rows('dd2025.csv')
    unique=Counter(norm(x['Name']) for x in dd)
    match={}
    for x in dd:
        k=norm(x['Name'])
        if unique[k]==len(byname[k])==1:match[byname[k][0]]=x
    alternate=[]
    for s in stats:
        i=s['nhl_id']
        isg=players[i]['position']=='G'
        k=i,s['season'],s['game_type']
        if not isg and k[1:]==(20252026,2) and i in match:
            rec=match[i]
            if (s['gp'],s['goals'],s['assists'],s['pp_goals'],s['shots'])==tuple(num(rec[col]) for col in ('GP','G','A','PPG','S')):
                assert num(rec['PPA'])<=s['assists']
                s.update(pp_points=num(rec['PPA'])+s['pp_goals'],pp_points_source='dd2025.csv',pp_points_confidence='limited')
        a=grouped[k]
        if isg:
            s['sa_balance']=s['saves']+s['goals_against']-s['shots_against']
            assert abs(s['sa_balance'])<=2
        if not a or sum(r['gp'] for r in a)!=s['gp']:continue
        def total(field):
            values=[num(r.get(field)) for r in a]
            return None if None in values else round(sum(values),4)
        src=a[0]['file']
        meta=inputs[src]
        ref=dict(nhl_id=i,season=k[1],game_type=k[2],gp=s['gp'],source=src,published_at=meta['published_at'],retrieved_at=meta['retrieved_at'])
        if isg:
            if total('goalsAgainst')!=s['goals_against'] or total('xga')==None:continue
            ref.update(xg_against=total('xga'),gsax=round(total('xga')-s['goals_against'],4),high_danger_shots_against=total('hd_shots_against'),
                       high_danger_goals=total('hd_goals_against'))
            hd=ref['high_danger_shots_against']
            if hd!=None and ref['high_danger_goals']!=None:
                assert 0<=ref['high_danger_goals']<=hd
                ref.update(high_danger_saves=hd-ref['high_danger_goals'],high_danger_sv=round(1-ref['high_danger_goals']/hd,6) if hd else None)
            if s['xg_against']==None:
                s.update({key:ref.get(key) for key in ('xg_against','gsax','high_danger_shots_against','high_danger_saves','high_danger_sv')})
                s['xg_source']=src
        else:
            if total('goals')!=s['goals'] or total('ixg')==None:continue
            ref.update(ixg=total('ixg'),fenwick_shots=total('fenwick_shots'),hd_shots=total('hd_shots'),md_shots=total('md_shots'),
                       ld_shots=total('ld_shots'),rebound_shots=total('rebound_shots'),rush_shots=total('rush_shots'))
            if s['ixg']==None:
                s.update(ixg=ref['ixg'],xg_source=src)
            if s['ixg']!=None and s['ixg_60']==None and s['toi_seconds']:
                s['ixg_60']=round(s['ixg']*3600/s['toi_seconds'],5)
        alternate.append(ref)
    for s in stats:
        isg=players[s['nhl_id']]['position']=='G'
        if s.get('xg_source'):s['xg_family']='NHL-Analytics'
        elif (s['xg_against'] if isg else s['ixg'])!=None:
            s['xg_family']='IceAnalytics'
            s['xg_source']=str(s['season'])[:4]+'-'+str(s['season'])[4:]+('_goalie_data.csv' if isg else '_skater_data.csv')
    return alternate
