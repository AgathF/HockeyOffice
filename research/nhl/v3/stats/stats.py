"""G8.1.3. Time-bounded statistical ledger. Uses stdlib only. See README.md."""
from __future__ import annotations
from collections import Counter, defaultdict
from datetime import datetime
import csv, hashlib, json, os, re, sys, unicodedata, urllib.request, urllib.parse
from pathlib import Path

HERE = Path(__file__).resolve().parent
CACHE = Path(os.environ.get('NHL3_STATS_CACHE', HERE.parent.parent/'local/stats'))
CUT = '2026-08-01'
FETCHED = '2026-12-18'
SEASONS = tuple(f'{n}{n+1}' for n in range(2021, 2026))

def require(value, note):
    if not value:
        raise ValueError(note)

def read(folder, name, sep=';'):
    with (folder/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f, delimiter=sep))

def write(folder, name, rows):
    rows = list(rows)
    require(rows, name)
    folder.mkdir(exist_ok=True, parents=True)
    with (folder/(name+'.csv')).open('w', encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f, fieldnames=list(dict.fromkeys(k for r in rows for k in r)),
                         delimiter=';', lineterminator='\n')
        w.writeheader()
        w.writerows(rows)

def hash_file(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()

def validate_inputs(fetch=False):
    for k,item in SOURCES.items():
        path=CACHE/(k+'.csv')
        if fetch and not path.is_file() and item.get('repo'):
            url='https://raw.githubusercontent.com/{}/{}/{}'.format(item['repo'], item['ref'], urllib.parse.quote(item['path']))
            with urllib.request.urlopen(url,timeout=60) as f:
                data=f.read()
            require(hashlib.sha256(data).hexdigest()==item['sha256'],k)
            path.parent.mkdir(exist_ok=True,parents=True)
            path.write_bytes(data)
        require(hash_file(path)==item['sha256'],('source changed',k))

def url(k):
    item=SOURCES[k]
    return 'https://github.com/{}/blob/{}/{}'.format(item['repo'], item['ref'], urllib.parse.quote(item['path']))

def role(r):
    return r['position'] if r['position'] in ('G','D') else 'F'

def key(r):
    return r['nhl_id'],r['season'],r['game_type']

def ratio(n,d,mult=1):
    if n not in (None,'') and d not in (None,'') and float(d)>0:
        return round(float(n)*mult/float(d),6)

def five_on_five(inp,out,p,season):
    valid,excluded=[],[]
    seen=set()
    for r in read(CACHE,'nhl_onice',','):
        pid,y=r['nhl_player_id'],r['season']
        k=pid,y,'2'
        require(y in SEASONS and r['situation']=='5on5' and k not in seen,k)
        seen.add(k)
        if r['onice_status']=='missing':
            continue
        gp=int(float(r['mp_games_played_5v5']))
        sec=round(60*float(r['mp_icetime_5v5']))
        require(k in season and role(p[pid])!='G' and sec<=int(season[k]['toi_seconds']),k)
        base=dict(nhl_id=pid,season=y,game_type='2',league='NHL',role=role(p[pid]),
                  minutes=round(sec/60,6),toi_seconds=sec,gp=gp,
                  cf_pct=r['cf_pct'],xgf_pct=r['xgf_pct'],ozs_pct=r['ozs_pct'],
                  unit='fraction',xg_family='MoneyPuck_5v5',situation='5v5',
                  source_url=url('nhl_onice'),published_at='',source_fetched_at=r['fetch_date'],
                  retrieved_at=FETCHED,as_of=CUT)
        if gp!=int(season[k]['gp']):
            excluded.append(dict(base,reason='gp_mismatch',expected_gp=season[k]['gp']))
        elif r['onice_status']=='thin':
            excluded.append(dict(base,reason='thin_missing_shares',expected_gp=gp))
        else:
            require(r['onice_status']=='ok' and all(0<=float(base[c])<=1 for c in ('cf_pct','xgf_pct','ozs_pct')),k)
            valid.append(base)
    write(out,'SkaterFiveOnFive',valid)
    write(out,'SkaterFiveOnFiveReview',excluded)
    return {key(r) for r in valid}

SOURCES={
  "nhl_onice": {
    "repo": "adamn03/cassis-2026-marchand-index",
    "ref": "8e1d78f8308709acd1cbe4458e89aad52f1c6488",
    "path": "marchand_index/raw/nhl_onice.csv",
    "blob": "0a48881b031d740bdbb2e42fb0a5aab562aa7ec4",
    "sha256": "a45230a3f01ce9e805f111c1d9b5f639ee6b7f4038658841773a5dfa928e9871"
  },
  "sean": {
    "repo": "SeanBoyd13/Similarity-Weighted-Translation-Projection-Model",
    "ref": "1ca5a6d025217fc73eeb5d389366dc5006c19165",
    "path": "data/Player Profiles (2023-24).csv",
    "blob": "74f678ee008b4b50de627027475decb0cd724f9b",
    "sha256": "991712c41ded1628a1279ab77be7cba25cab06d9d3156fff8a7ef49f60aa5f68"
  },
  "ohl24": {
    "repo": "NoahCornish/ohlpredictor",
    "ref": "cd9ad1947a71a636bab8c6811da718e13233f607",
    "path": "docs/OHL_STATS/LeagueStats_2024_2025.csv",
    "blob": "76a478a382893375c70a8d3155b9f3c3fa60ed7c",
    "sha256": "041b7acdad143e5da440fee5f2c389c1050f8d1c68973a7fcf5d5d69219ff759"
  },
  "observations": {
    "sha256": "6fdb3e298417ebbe3e12120a9c35934c2a0b491ec1785302da85e0c3270de95e"
  },
  "extra": {
    "sha256": "4e7c18b35969ed87dfead8a2775d3908f834bfa435b1f541d1e3bbb0095d4b9f"
  },
  "club_history": {
    "sha256": "e8662c12a7d74ca2e617a84c6a2a8bb4a8ccf982a259d63c5fa179e761b0ea5a"
  }
}

NHL_DRAFT = 'https://media.nhl.com/site/asset/public/ext/nhl%20stats/2026%20NHL%20Draft%20-%20Prospect%20Profiles_06182026.pdf'
NHL_DRAFT_25 = 'https://media.nhl.com/site/asset/public/ext/2024-25/2025%20Draft%20Profiles%20Final%20Release%20.pdf'
def slug(s):
    return ''.join(x for x in unicodedata.normalize('NFKD',s.casefold()) if 'a'<=x<='z')

def sum_known(rows,col):
    xs=[r.get(col) for r in rows]
    if all(x not in ('',None) for x in xs):
        value=sum(float(x) for x in xs)
        return int(value) if value.is_integer() else value

def other_leagues(inp,out,p):
    by_name=defaultdict(list)
    for pid,r in p.items():
        by_name[slug(r['first_name']+' '+r['last_name'])].append(pid)
    def find(name,pos,birth='',draft=''):
        ids=[i for i in by_name[slug(name)] if role(p[i])==pos and
             (not birth or p[i]['birth_date'].startswith(birth)) and
             (not draft or p[i]['draft_year']==draft)]
        return ids[0] if len(ids)==1 else None
    ids={r['existing_id']:r['nhl_id'] for r in read(inp,'PlayerIdentities') if r['status']=='matched'}
    obs=defaultdict(list)
    def add(pid,y,league,source,source_url,gp,goals='',assists='',stage='2',club='',published_at='',
            confidence='medium',**rest):
        if not pid or int(gp)<=0:
            return
        y=int(y)
        require(2021<=y<=2025 and league!='NHL' and pid in p,(pid,y,league))
        season=f'{y}{y+1}'
        r=dict(nhl_id=pid,season=season,game_type=stage,league=league,role=role(p[pid]),clubs=club,
               gp=int(gp),goals=goals,assists=assists,points=int(goals)+int(assists) if goals!='' and assists!='' else None,
               source=source,source_url=source_url,published_at=published_at,retrieved_at=FETCHED,
               confidence=confidence,as_of=CUT,**rest)
        obs[pid,season,stage,league].append(r)
    for r in read(HERE,'nhl_draft_facts'):
        pid=find(r['name'],r['role'],draft=r['draft_year'])
        link=NHL_DRAFT if r['draft_year']=='2026' else NHL_DRAFT_25
        if r['name']=='CHASE REID':
            link='https://www.nhl.com/kraken/news/seattle-kraken-select-defenseman-chase-reid-with-the-seventh-overall-pick-in-the-2026-nhl-draft'
        add(pid,r['year'],r['league'],'NHL_Draft_'+r['draft_year'],link,r['gp'],r['goals'],r['assists'],r['game_type'],
            published_at='2026-06-26' if r['name']=='CHASE REID' else '',
            save_pct=r['save_pct'],gaa=r['gaa'],confidence='high',match_method='draft_year_name_role')
    for r in read(CACHE,'extra'):
        if r['league']=='KHL' and r['year']>='2021' and r['nhl_id'] in p:
            add(r['nhl_id'],r['year'],'KHL','scale_extra',r['source'],r['gp'],r['goals'],r['assists'],
                club=r['club'],shots=r['shots'],hits=r['hits'],blocks=r['blocks'],atoi_seconds=r['atoi_seconds'],
                match_method='profile_id')
    for r in read(CACHE,'observations',','):
        if r['feed'] not in {'K25','A25','SM','S25'} or r['player_id'] not in ids:
            continue
        pid=ids[r['player_id']]
        require(r['source_season']=='2025/26' and r['precision']=='season' and role(p[pid])==r['role'],r['rec_id'])
        g=r['role']=='G'
        add(pid,2025,r['league'],'G31_'+r['feed'],r['reference'],r['games'],r['goals'],r['assists'],
            club=r['team'],match_method='existing_id_'+r['match_rule'],toi_seconds=r['seconds'],shots='' if g else r['shots'],
            saves=r['saves'],shots_against=r['shots'] if g else '',hits=r['hits'],blocks=r['blocks'],
            faceoffs=r['draws'],faceoff_wins=r['wins'],source_rec_id=r['rec_id'])
    for r in read(CACHE,'ohl24',','):
        if not r['BD_Y']:
            continue
        pid=find(r['Name'],'D' if r['Pos'].endswith('D') else 'F',str(int(float(r['BD_Y']))))
        if pid and int(r['PTS'])==int(r['G'])+int(r['A']):
            add(pid,2024,'OHL','OHL_2024',url('ohl24'),r['GP'],r['G'],r['A'],club=r['Team'],
                plus_minus=r['+/-'],pim=r['PIM'],pp_goals=r['PPG'],pp_points=r['PPP'],gw_goals=r['GWG'],
                match_method='name_birth_year_role')
    for r in read(CACHE,'sean',','):
        try:
            dob=datetime.strptime(r['Date of Birth'],'%m/%d/%Y').date().isoformat()
        except ValueError:
            continue
        pid=find(r['Player'],r['Position'],dob)
        if pid and int(r['TP'])==int(r['G'])+int(r['A']):
            add(pid,r['Season'],r['League'],'Prospects_2023',url('sean'),r['GP'],r['G'],r['A'],
                match_method='name_birth_date_role')
    add('8481592',2025,'AHL','AHL_PR','https://theahl.com/news/pelletier-kaliyev-win-ahl-scoring-races',
        63,28,49,club='Syracuse Crunch',sh_goals=5,pp_points=31,published_at='2026-04-19',confidence='high',match_method='manual')
    careers={r['nhl_id']:r for r in read(inp,'EqCareers')}
    for r in read(inp,'EqObservations'):
        if r['year']>='2021' and r['league']!='NHL':
            c=careers[r['nhl_id']]
            add(r['nhl_id'],r['year'],r['league'],'EqObservations',c['source_url'],r['gp'],r['goals'],r['assists'],
                save_pct=r['save_pct'],toi_seconds=60*int(r['minutes']) if r['minutes'] else None,
                time_resolution='minute' if r['minutes'] else '',match_method='nhl_id',published_at=c['published_at'])
    history=defaultdict(list)
    for r in read(CACHE,'club_history'):
        if r['player'] in ids and '2021'<=r['season'][:4]<='2025' and r['league']!='НХЛ' and r['stage'] in {'РЧ','ПО'}:
            league={'КХЛ':'KHL','ВХЛ':'VHL','МХЛ':'MHL','АХЛ':'AHL'}.get(r['league'],r['league'])
            history[ids[r['player']],r['season'][:4],league,'2' if r['stage']=='РЧ' else '3'].append(r)
    for (pid,y,league,stage),rs in history.items():
        add(pid,y,league,'ClubHistory', '|'.join(sorted({r['source'] for r in rs})),sum_known(rs,'gp'),
            sum_known(rs,'g') if sum_known(rs,'g') is not None else '',sum_known(rs,'a') if sum_known(rs,'a') is not None else '',
            stage,'|'.join(r['club'] for r in rs),goals_against=sum_known(rs,'ga'),pim=sum_known(rs,'pim'),match_method='existing_id')
    valid=[]
    residual=[]
    for k,rs in sorted(obs.items()):
        r=rs[0]
        g=r['role']=='G'
        if g and r.get('shots_against') and r.get('saves'):
            r['goals_against']=int(r['shots_against'])-int(r['saves'])
            r['save_pct']=ratio(r['saves'],r['shots_against'])
            r['gaa']=ratio(r['goals_against'],r.get('toi_seconds'),3600)
        diffs=set()
        for other in rs[1:]:
            changes=[f for f in ('gp','goals','assists','goals_against','saves','save_pct')
                     if r.get(f) not in ('',None) and other.get(f) not in ('',None) and
                     abs(float(r[f])-float(other[f]))>(.001 if f=='save_pct' else 0)]
            diffs.update(changes)
            residual.append(dict(other,main_source=r['source'],different_fields='|'.join(changes)))
        r.update(comparison_count=len(rs)-1,review_fields='|'.join(sorted(diffs)),stat_id=':'.join(k))
        valid.append(r)
    write(out,'OtherLeagueStats',valid)
    write(out,'OtherLeagueComparisons',residual)
    return valid

COUNTS = ('goals assists points shots pim blocks hits hits_taken giveaways takeaways faceoffs faceoff_wins '
          'penalties_drawn primary_assists secondary_assists pp_goals pp_points sh_goals sh_points '
          'scoring_chances high_danger_chances rush_attempts rebounds_created attempts unblocked_attempts '
          'ixg goals_against shots_against saves xg_against gsax rebound_attempts_against rush_attempts_against').split()

def rates(r):
    for k in COUNTS:
        if r.get(k) not in ('',None):
            r[k+'_60']=ratio(r[k],r.get('toi_seconds'),3600)
    if r['role']!='G':
        r['shooting_pct']=ratio(r.get('goals'),r.get('shots'))
        r['faceoff_pct']=ratio(r.get('faceoff_wins'),r.get('faceoffs'))
        r['ixg_per_unblocked']=ratio(r.get('ixg'),r.get('unblocked_attempts'))
    else:
        r['xga_per_shot_against']=ratio(r.get('xg_against'),r.get('shots_against'))
    return r

def detail(inp,out,p,season):
    assets={r['file']:r for r in read(inp,'InputFiles')}
    root=Path(os.environ['NHL3_STATS_V1']) if 'NHL3_STATS_V1' in os.environ else inp.parents[6]/'Research-NHL-v1/research/nhl/local'
    def source(name):
        require(hash_file(root/name)==assets[name]['sha256'],name)
        return read(root,name[:-4],',')
    def enrich(r,name):
        if name!=r['source']:
            r['extra_sources']='|'.join(dict.fromkeys(filter(None,r['extra_sources'].split('|')+[name])))
    for year in SEASONS:
        name=year[:4]+'-'+year[4:]+'_skater_data.csv'
        for t in source(name):
            k=t['PlayerID'],year,'2'
            if k not in season or not t['GP']:
                continue
            r=season[k]
            if not all(int(r[x])==int(float(t[v])) for x,v in [('gp','GP'),('goals','Goals'),('assists','Total Assists')]):
                continue
            require(r['xg_family']=='IceAnalytics', k)
            # Keep provider denominators apart where shot definitions differ.
            r['provider_shots']=int(float(t['Shots']))
            r['provider_sog_diff']=r['provider_shots']-int(r['shots'])
            for col,field in [('iSCF','scoring_chances'),('iHDCF','high_danger_chances'),
                              ('iCF','attempts'),('iFF','unblocked_attempts'),('Hits Taken','hits_taken'),
                              ('Rush Attempts','rush_attempts'),('Rebounds Created','rebounds_created'),
                              ('Second Assists','secondary_assists'),('Minor','minor_penalties'),
                              ('Major','major_penalties'),('Penalties Drawn','penalties_drawn'),
                              ('Faceoffs Lost','faceoff_losses')]:
                if r.get(field) in ('',None) and t[col] not in ('','-'):
                    r[field]=int(float(t[col]))
            enrich(r,name)
        name=year[:4]+'-'+year[4:]+'_goalie_data.csv'
        goalies=[r for r in season.values() if r['role']=='G' and r['season']==year and r['game_type']=='2' and r['xg_family']=='IceAnalytics']
        for t in source(name):
            # Some source rows lack NHL IDs. Require a unique exact name, GP and xGA.
            matches=[r for r in goalies if slug(t['Player'])==slug(p[r['nhl_id']]['first_name']+' '+p[r['nhl_id']]['last_name'])
                     and int(t['GP'])==int(r['gp']) and float(t['xG Against'])==float(r['xg_against'])]
            if len(matches)!=1:
                continue
            r=matches[0]
            r.update(provider_sa=t['Shots Against'],provider_saves=t['Saves'],
                     provider_sog_diff=int(t['Shots Against'])-int(r['shots_against']),
                     rush_attempts_against=t['Rush Attempts Against'],
                     md_sa=t['MD Shots Against'],md_saves=t['MD Saves'],ld_sa=t['LD Shots Against'],ld_saves=t['LD Saves'])
            enrich(r,name)
    name='skater26.csv'
    # The snapshot is incomplete. Only lines tied exactly to final totals are allowed.
    for t in source(name):
        k=t['playerId'],t['seasonId'],'2'
        if k not in season or k[1]!=SEASONS[-1] or t['skater_report']!='summary':
            continue
        r=season[k]
        if (not all(int(r[x])==int(float(t[v])) for x,v in [('gp','gamesPlayed'),('goals','goals'),
            ('assists','assists'),('shots','shots'),('pp_goals','ppGoals')]) or
            round(float(t['timeOnIcePerGame'])*int(r['gp']))!=int(r['toi_seconds'])):
            continue
        for col,field in [('ppPoints','pp_points'),('shGoals','sh_goals'),('shPoints','sh_points'),
                          ('gameWinningGoals','gw_goals'),('otGoals','ot_goals'),('evGoals','ev_goals'),('evPoints','ev_points')]:
            if r.get(field) in ('',None):
                r[field]=int(float(t[col]))
                if field=='pp_points':
                    r['pp_points_source']=name
                    r['pp_points_confidence']='matched_final_totals'
        require(int(r['pp_points'])+int(r['sh_points'])+int(r['ev_points'])==int(r['points']),k)
        require(int(r['pp_goals'])+int(r['sh_goals'])+int(r['ev_goals'])==int(r['goals']),k)
        enrich(r,name)
    for k,r in season.items():
        r['source_url']=assets[r['source']]['source_url']
        r['xg_url']=assets[r['xg_source']]['source_url']
        r['xg_published_at']=assets[r['xg_source']]['published_at']
        rates(r)
    return season

def nhl_stats(inp,out,p,s,fives):
    facets=read(inp,'AdvancedStats')+read(inp,'GoalieStats')
    require(len(facets)==len(s) and set(key(r) for r in facets)==set(s),'missing/duplicate season lines')
    for raw in facets:
        k=key(raw)
        r=s[k]
        require(all(r[f]==raw[f] for f in ('gp','toi_seconds','clubs','xg_family','xg_source')),k)
        r.update(raw,role=role(p[k[0]]),as_of=CUT,stat_id=':'.join((*k,'NHL')),has_5v5=int(k in fives))
        if r['role']=='G':
            require(int(r['shots_against'])>=int(r['saves']) and abs(float(r['gsax'])-(float(r['xg_against'])-int(r['goals_against'])))<.011,k)
            require(int(r['saves'])+int(r['goals_against'])-int(r['shots_against'])==int(r['sa_balance']),k)
        else:
            require(int(r['goals'])+int(r['assists'])==int(r['points']),k)
    tracks=Counter()
    for r in read(inp,'TrackingStats'):
        require(key(r) in s and r['event_date']<=CUT,key(r))
        tracks[key(r)]+=1
    for r in read(inp,'SkillEvents'):
        k=key(r)
        require(k in s,k)
        if r['role']=='G' and r['box_match']=='1':
            s[k].update(repeat_sa=r['repeat_sa'],repeat_saves=r['repeat_saves'],
                        repeat_save_pct=ratio(r['repeat_saves'],r['repeat_sa']),freeze_events=r['freezes'],
                        event_source_url=r['source_url'])
    grouped=defaultdict(list)
    stints=[]
    for r in read(inp,'PlayerHistory'):
        k=key(r)
        require(k in s and r['last_game']<=CUT,k)
        grouped[k].append(r)
        rec=dict(r,role=role(p[k[0]]),stat_id=s[k]['stat_id'],as_of=CUT,
                 stint_id=':'.join((s[k]['stat_id'],r['club'],r['club_entry'])))
        if rec['role']=='G':
            rec.update(save_pct=ratio(r['saves'],r['shots_against']),gaa=ratio(r['goals_against'],r['toi_seconds'],3600))
        else:
            rec.update(points=int(r['goals'])+int(r['assists']))
        stints.append(rates(rec))
    require(len({x['stint_id'] for x in stints})==len(stints),'duplicate stint')
    for k,r in s.items():
        require(k[1] in SEASONS and k[2] in ('2','3') and r['league']=='NHL',k)
        fields=('gp','toi_seconds')+(('shots_against','saves','goals_against','starts','shutouts') if r['role']=='G' else ('goals','assists','shots'))
        issues=[f for f in fields if sum_known(grouped[k],f)!=int(r[f])]
        require(not issues,(k,issues))
        r['tracking_n']=tracks[k]
        r['stints_n']=len(grouped[k])
    write(out,'NHLClubStints',stints)
    return detail(inp,out,p,s)

def career_and_coverage(out,p,rows):
    groups=defaultdict(list)
    by_pid=defaultdict(list)
    for r in rows:
        groups[r['nhl_id'],r['league'],r['game_type']].append(r)
        by_pid[r['nhl_id']].append(r)
    totals=[]
    for (pid,league,stage),rs in sorted(groups.items()):
        g=role(p[pid])=='G'
        core=('gp','toi_seconds','starts','shots_against','saves','goals_against','shutouts','wins') if g else (
            'gp','toi_seconds','goals','assists','points','shots','pim','hits','blocks','faceoff_wins','faceoffs','pp_goals','pp_points','sh_goals','sh_points')
        row=dict(nhl_id=pid,league=league,game_type=stage,role=role(p[pid]),as_of=CUT,
                 first_season=min(r['season'] for r in rs),last_season=max(r['season'] for r in rs),
                 n_seasons=len(rs),scope='observed_2021_26_only',
                 stat_ids='|'.join(sorted(r['stat_id'] for r in rs)),n_conflicts=sum(bool(r.get('review_fields')) for r in rs))
        for f in core:
            row[f]=sum_known(rs,f)
        if g:
            row.update(save_pct=ratio(row['saves'],row['shots_against']),gaa=ratio(row['goals_against'],row['toi_seconds'],3600))
        totals.append(rates(row))
    write(out,'ObservedCareerTotals',totals)
    quality=[]
    for pid,player in sorted(p.items()):
        rs=by_pid[pid]
        reg=[r for r in rs if r['game_type']=='2' and r['league']=='NHL']
        nhl=[r for r in rs if r['league']=='NHL']
        g=role(player)=='G'
        core=('gp','toi_seconds','starts','shots_against','saves','save_pct','gaa','shutouts','gsax','xg_against') if g else (
            'gp','toi_seconds','goals','assists','points','shots','pim','ixg')
        extra=('rebound_attempts_against','rush_attempts_against','powerPlay_sa','powerPlay_saves',
               'high_danger_shots_against','repeat_sa','stick_plays') if g else (
               'hits','blocks','faceoffs','giveaways','takeaways','pp_points','sh_points',
               'scoring_chances','high_danger_chances','rebounds_created')
        basic=[r for r in nhl if all(r.get(f) not in ('',None) for f in core)]
        rich=[r for r in reg if all(r.get(f) not in ('',None) for f in extra) and r['tracking_n'] and (g or r['has_5v5'])]
        latest=next((r for r in reg if r['season']==SEASONS[-1]),None)
        missing=[x for x in core+extra if latest and latest.get(x) in ('',None)]
        if latest and not latest['tracking_n']:
            missing.append('tracking')
        if latest and not g and not latest['has_5v5']:
            missing.append('5v5')
        core5=len(reg)==5 and len(basic)==len(nhl)
        review=sum(bool(r.get('review_fields')) for r in rs)
        balance=sum(int(r.get('sa_balance') or '0')!=0 for r in nhl)
        quality.append(dict(nhl_id=pid,person_id=player['person_id'],role=role(player),as_of=CUT,
            observed_rows=len(rs),other_rows=len(rs)-len(nhl),nhl_regular=len(reg),nhl_playoffs=len(nhl)-len(reg),
            competitions='|'.join(sorted({r['league'] for r in rs})),missing_nhl_regular='|'.join(
            y for y in SEASONS if all(r['season']!=y for r in reg)),
            nhl_core_rows=len(basic),nhl_core_all_observed=int(bool(nhl) and len(nhl)==len(basic)),
            nhl_core_five=int(core5),nhl_core_five_clean=int(core5 and not balance),
            rich_regular_seasons=len(rich),rich_last=int(bool(latest) and not missing and latest in basic),
            all_requested_five=int(core5 and not balance and len(rich)==5),
            missing_last='|'.join(missing) if latest else 'regular_not_observed',
            other_review_rows=review,sa_balance_flags=balance,
            status='nhl' if nhl else ('other_only' if rs else 'no_observation')))
    require(len(quality)==len(p),'quality')
    write(out,'StatisticsCoverage',quality)
    print('StatisticsCoverage',dict(Counter(r['status'] for r in quality)),
          {f:sum(r[f] for r in quality) for f in ['nhl_core_all_observed','nhl_core_five','nhl_core_five_clean',
           'rich_last','all_requested_five','sa_balance_flags','other_review_rows']})

def main(inp,out):
    require(inp!=out,'use distinct output folder')
    validate_inputs()
    p={r['nhl_id']:r for r in read(inp,'Players')}
    require(len(p)==2328 and all(r['as_of']==CUT for r in p.values()),'opening identity set')
    s={key(r):r for r in read(inp,'SeasonStats')}
    fives=five_on_five(inp,out,p,s)
    nhl=nhl_stats(inp,out,p,s,fives)
    other=other_leagues(inp,out,p)
    rows=[nhl[k] for k in sorted(nhl)]+[rates(r) for r in other]
    require(len({r['stat_id'] for r in rows})==len(rows),'duplicate stat_id')
    require(all(r['season'] in SEASONS and r['game_type'] in ('2','3') and r['nhl_id'] in p and
                r.get('source_url') and int(r['gp'])>0 for r in rows),'out of scope')
    write(out,'HistoricalStatistics',rows)
    career_and_coverage(out,p,rows)
    intl=[]
    for r in read(inp,'InternationalStats'):
        require(r['nhl_id'] in p and r['event_date']<=CUT and r['competition']=='OG2026','international event')
        r.update(role=role(p[r['nhl_id']]),season='20252026',as_of=CUT,
                 stat_id=r['nhl_id']+':'+r['competition'])
        if r['role']=='G' and r['shots_against'] and r['goals_against']:
            r['saves']=int(r['shots_against'])-int(r['goals_against'])
            r['save_pct']=ratio(r['saves'],r['shots_against'])
            r['gaa']=ratio(r['goals_against'],r['toi_seconds'],3600)
        elif r['goals'] and r['assists']:
            r['points']=int(r['goals'])+int(r['assists'])
        intl.append(r)
    # Numeric facts from the 2026 NHL draft profiles. Events are dated by competition.
    prospect_internationals=[
        ["GAVIN McKENNA","WJC","CAN",7,4,10],
        ["CHASE REID","WJC","USA",5,2,2],
        ["CARSON CARELS","WJC","CAN",5,0,1],
        ["TYNAN LAWRENCE","U18","CAN",5,2,4],
        ["WYATT CULLEN","U18","USA",5,3,6],
        ["RYAN LIN","U18","CAN",5,1,5],
        ["ADAM NEMEC","WJC","SVK",5,1,4],
        ["JAKUB VANECEK","U18","CZE",7,3,2],
        ["MATHIS PRESTON","U18","CAN",5,2,4],
        ["VICTOR PLANTE","U18","USA",5,1,4],
        ["LUKE SCHAIRER","U18","USA",5,0,4],
        ["MATIAS VANHANEN","WJC","FIN",7,0,6],
        ["IVAR STENBERG","WJC","SWE",7,4,6],
        ["IVAR STENBERG","WC","SWE",8,4,4],
        ["ALBERTS SMITS","WC","LAT",8,0,4],
        ["ALBERTS SMITS","WJC","LAT",5,1,4],
        ["VIGGO BJORCK","WJC","SWE",7,3,6],
        ["ELTON HERMANSSON","U18","SWE",7,4,8],
        ["WILLIAM HAKANSSON","WJC","SWE",7,0,2],
        ["ADAM GOLJER","U18","SVK",7,2,3],
        ["VILHO VANHATALO","U18","FIN",5,1,0],
        ["SAMU ALALAURI","U18","FIN",5,1,3],
        ["ADAM ANDERSSON","U18","SWE",7,1,3],
        ["TOMAS CHRENKO","WJC","SVK",5,5,3],
        ["AXEL ELOFSSON","U18","SWE",7,0,4],
        ["NILS BARTHOLDSSON","U18","SWE",7,4,0],
        ["OLA PALME","U18","SWE",7,1,4],
        ["LUCIAN BERNAT","U18","CZE",7,1,3],
        ["DOMAN SZONGOTH","WJC-D1","HUN",5,3,4],
        ["DOMAN SZONGOTH","WC","HUN",7,1,0]
    ]
    for name,event,country,gp,g,a in prospect_internationals:
        ids=[i for i,r in p.items() if r['draft_year']=='2026' and slug(r['first_name']+' '+r['last_name'])==slug(name)]
        if len(ids)!=1:
            continue
        pid=ids[0]
        intl.append(dict(nhl_id=pid,competition=event+'2026',country=country,role=role(p[pid]),gp=gp,
                         goals=g,assists=a,points=g+a,season='20252026',as_of=CUT,
                         source_url=NHL_DRAFT,published_at='',retrieved_at=FETCHED,stat_id=pid+':'+event+'2026'))
    require(len({r['stat_id'] for r in intl})==len(intl),'international duplicate')
    write(out,'InternationalObservations',intl)
    print('HistoricalStatistics',len(rows),'NHL',len(nhl),'other',len(other),'5v5',len(fives),
          'international',len(intl),'extra PP',sum(r.get('pp_points_source')=='skater26.csv' for r in rows))
    for name in ['HistoricalStatistics','StatisticsCoverage','ObservedCareerTotals','NHLClubStints',
                 'InternationalObservations','SkaterFiveOnFive','SkaterFiveOnFiveReview','OtherLeagueStats','OtherLeagueComparisons']:
        with (out/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:
            it=csv.reader(f,delimiter=';')
            fields=next(it)
            require(len(set(fields))==len(fields) and all(len(r)==len(fields) for r in it),name)

if __name__=='__main__':
    if sys.argv[1:]==['--fetch']:
        validate_inputs(fetch=True)
    else:
        main(Path(sys.argv[1]).resolve(),Path(sys.argv[2]).resolve())
