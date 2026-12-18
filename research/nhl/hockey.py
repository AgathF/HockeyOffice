"""Season-specific facts. No current roster fallback, no forecast input."""
from collections import Counter, defaultdict
from datetime import date
import json, unicodedata, re
from inputs import LOCAL, ROOT, check, read, write

YEARS = [2023,2024,2025]
CUTOFF = '2026-08-01'
def code(y): return y*10000+y+1
def num(s):
    if s in ('',None,'-','--','NA','N/A','—'): return None
    n=float(s)
    return int(n) if n.is_integer() else n

def norm(s):
    return re.sub('[^a-z]','',unicodedata.normalize("NFKD",s.lower().replace("ø","o").replace("ł","l")))

def pid(s): return str(int(float(s)))
def rows(f): return read(LOCAL/f)
def jsonlines(f):
    with open(LOCAL/f, encoding="utf-8-sig") as file:
        yield from map(json.loads,file)

def add(d,**fields):
    d.update({k:v for k,v in fields.items() if v not in (None,"","-","--")})
def team(t):
    return {'S.J':'SJS','L.A':'LAK','T.B':'TBL','N.J':'NJD','Mtl':'MTL','Utah':'UTA','WSH.':'WSH'}.get(t,t)
def birth(d,s):
    if not s: return
    if d.get("birth_date") and d['birth_date']!=s:
        raise ValueError((d,s))
    d["birth_date"]=date.fromisoformat(s).isoformat()

def newplayer(i):
    return dict(nhl_id=i, first_name=None,last_name=None,birth_date=None,position=None,shoots_catches=None,
                birth_city=None,birth_region=None,birth_country=None,nationality_reported=None,citizenship=None,
                height_cm=None,weight_kg=None,jersey_last=None,draft_year=None,draft_club=None,draft_round=None,
                draft_pick=None,bio_source=None)
def bio(d,r,src):
    h,w=num(r["Height (in)"]),num(r["Weight (lbs)"])
    add(d, birth_city=r["Birth City"],birth_country=r["Birth Country"],birth_region=r["Birth State/Province"],
        nationality_reported=r["Nationality"],height_cm=round(h*2.54) if h else None,
        weight_kg=round(w*.45359237) if w else None, draft_year=num(r["Draft Year"]),
        draft_club=team(r["Draft Team"]),draft_round=num(r["Draft Round"]),draft_pick=num(r["Overall Draft Position"]),
        bio_source=src if r["Date of Birth"] else None)
    birth(d,r["Date of Birth"])

def from_boxes(people):
    m=defaultdict(list)
    goalies=Counter()
    outcomes=Counter()
    games=set()
    for r in rows("box25.csv"):
        i=r["playerId"]
        t=int(r["seasonIdx"])
        assert t in (2,3) and r["gameid"].startswith("20250"+str(t))
        assert '2025-10-01'<=r["gameDate"]<=CUTOFF
        games.add((t,r["gameid"]))
        if r["toi"]=="00:00" and not num(r["shotsAgainst"]) and not r['decision'] and not num(r['shifts']):
            continue
        if r["position"]=="G":
            goalies[r['gameid'],r['abbrev']]+=1
        else:
            outcomes[r['gameid'],r['abbrev']]+=num(r['goals']) or 0
        p=people.setdefault(i,newplayer(i))
        if r["gameDate"]>=p.get('last_game_date',''):
            p.update(position=r['position'],jersey_last=num(r["sweaterNumber"]),last_game_date=r["gameDate"])
        m[i,t,r["abbrev"]].append(r)
    assert Counter(t for t,g in games)=={2:1312,3:82}
    out=[]
    scores=defaultdict(dict)
    for (g,c),v in outcomes.items():scores[g][c]=v
    assert len(scores)==1394 and all(len(s)==2 for s in scores.values())
    for (i,t,club),b in m.items():
        def total(k):
            a=[num(u[k]) for u in b]
            return round(sum(a),4) if None not in a else None
        sec=sum(int(u["toi"].split(':')[0])*60+int(u["toi"].split(':')[1]) for u in b)
        s=dict(nhl_id=i,season=20252026,game_type=t,club=club,gp=len(b),goals=total("goals"),assists=total("assists"),
               shots=total("sog"),toi_seconds=sec,pim=total("pim"),plus_minus=total("plusMinus"),pp_goals=total("powerPlayGoals"),
               hits=total("hits"),blocks=total("blockedShots"),giveaways=total("giveaways"),takeaways=total("takeaways"),
               shifts=total("shifts"),source="box25.csv",first_game=min(x["gameDate"] for x in b),last_game=max(x["gameDate"] for x in b))
        if people[i]['position']=='G':
            s.update(saves=total("saves"),goals_against=total("goalsAgainst"),shots_against=total("shotsAgainst"),
                     starts=sum(x["starter"]=="True" for x in b),wins=sum(x["decision"]=="W" for x in b),
                     shutouts=sum(num(x["goalsAgainst"])==0 and goalies[x['gameid'],club]==1 and
                                  sum(scores[x['gameid']].values())==outcomes[x['gameid'],club] for x in b))
            for strength in ('evenStrength','powerPlay','shorthanded'):
                a=[x[strength+"ShotsAgainst"] for x in b]
                if all('/' in x for x in a):
                    s[strength+'_sa']=sum(int(x.split('/')[1]) for x in a)
                    s[strength+'_saves']=sum(int(x.split('/')[0]) for x in a)
        out.append(s)
    return out

def combine(parts):
    grouped=defaultdict(list)
    for x in parts: grouped[x['nhl_id'],x['season'],x['game_type']].append(x)
    stats={}
    for key,b in grouped.items():
        i,y,t=key
        s=dict(nhl_id=i,season=y,game_type=t,clubs="|".join(sorted({x['club'] for x in b})),source=b[0]['source'])
        for k in set().union(*(x.keys() for x in b))-{'club','first_game','last_game',*s}:
            a=[x.get(k) for x in b]
            if None not in a: s[k]=round(sum(a),4)
        stats[key]=s
    return stats

def compile_stats():
    check()
    people,parts,history,conflicts={},[],[],[]
    source_lookup=defaultdict(set)
    for r in jsonlines("seasons.jsonl"):
        i=str(r["player_id"])
        p=people.setdefault(i,newplayer(i))
        birth(p,r["birth_date"])
        a,b=r["full_name"].split(" ",1)
        add(p,first_name=a,last_name=b,position=r["position"])
        source_lookup[code(int(r["season"][:4])),i].add(r['team'])
    for y in YEARS[:2]:
        for r in rows(f'le{y}.csv'):
            i=pid(r["playerId"])
            if not num(r['gamesPlayed']): continue
            p=people.setdefault(i,newplayer(i))
            add(p,first_name=r["firstName.default"],last_name=r["lastName.default"],position=r["positionCode"])
            gp=num(r["gamesPlayed"])
            s=dict(nhl_id=i,season=code(y),game_type=int(r["idx_season_type"]),club=r["team_tri"],gp=gp,
                goals=num(r["goals"]),assists=num(r["assists"]),shots=num(r["shots"]),pim=num(r["penaltyMinutes"]),
                toi_seconds=num(r["timeOnIce"]) if r["positionCode"]=="G" else round(gp*num(r["avgTimeOnIcePerGame"])),
                source=f'le{y}.csv')
            for k,v in [('pp_goals','powerPlayGoals'),('sh_goals','shorthandedGoals'),('gw_goals','gameWinningGoals'),
                        ('goals_against','goalsAgainst'),('saves','saves'),('shots_against','shotsAgainst'),('wins','wins'),
                        ('starts','gamesStarted'),('shutouts','shutouts'),('plus_minus','plusMinus')]:
                if r.get(v): s[k]=num(r[v])
            parts.append(s)
    for r in rows('ids25.csv'):
        p=people.setdefault(r["playerId"],newplayer(r["playerId"]))
        add(p,first_name=r['firstName.default'],last_name=r['lastName.default'],position=r['positionCode'])
    parts+=from_boxes(people)
    stats=combine(parts)
    def discrepancy(k,field,left,right,src):
        if left is not None and right is not None and left!=right:
            conflicts.append(dict(nhl_id=k[0],season=k[1],game_type=k[2],field=field,retained=left,alternate=right,comparison=src))
    for f in ('past.csv','pastpo.csv','skater26.csv','goalie26.csv'):
        for r in rows(f):
            i=r['playerId']
            t=3 if f=='pastpo.csv' else 2
            y=int(r['seasonId'])
            k=(i,y,t)
            if r.get("skater_report")=="realtime":
                if t==3:
                    for m,c in [('hits','hits'),('blocks','blockedShots'),('takeaways','takeaways'),('giveaways','giveaways')]:
                        stats[k][m]=num(r[c])
                continue
            if r.get("goalie_report")=="advanced":continue
            p=people.setdefault(i,newplayer(i))
            fullname=r.get("skaterFullName") or r["goalieFullName"]
            last=r["lastName"]
            if fullname.endswith(last):
                add(p,first_name=fullname[:-len(last)].strip(),last_name=last)
            add(p,position=r.get('positionCode','G'),shoots_catches=r['shootsCatches'],hand_source=f)
            if y==20252026: continue # early file is not a season total
            gp=num(r['gamesPlayed'])
            s=dict(nhl_id=i,season=y,game_type=t,clubs='|'.join(sorted(r['teamAbbrevs'].split(','))),source=f,gp=gp,
                   toi_seconds=round(gp*num(r['timeOnIcePerGame'])))
            for m,c in [('goals','goals'),('assists','assists'),('pim','penaltyMinutes'),('shots','shots'),('plus_minus','plusMinus'),
                        ('pp_goals','ppGoals'),('pp_points','ppPoints'),('sh_goals','shGoals'),('sh_points','shPoints'),
                        ('gw_goals','gameWinningGoals'),('ot_goals','otGoals'),('ev_goals','evGoals'),('ev_points','evPoints')]:
                s[m]=num(r[c])
            if k in stats and 'ARI' not in s['clubs']:
                for m in ['gp','goals','assists','shots']:
                    discrepancy(k,m,s[m],stats[k].get(m),stats[k]['source'])
            stats[k]=s
    aliases={'zacharyastonreese':'zachastonreese','maxwellcrozier':'maxcrozier','mat?jblumel':'matejblumel',
             'pierreolivierjoseph':'pojoseph','frederickgaudreau':'fredericgaudreau','samuelpoulin':'sampoulin',
             'maximshabanov':'maxshabanov','egorchinakhov':'yegorchinakhov','josephveleno':'joeveleno','zacharybolduc':'zackbolduc'}
    def key(r):return aliases.get(r['playerStripped'],r['playerStripped'])
    for year in YEARS:
        y=code(year)
        prefix=f"{year}-{year+1}_"
        bfile=prefix+'skater_bios.csv'
        records=rows(bfile)
        mapids={key(x):x['PlayerID'] for x in records if x['PlayerID']}
        assert len(mapids)==sum(bool(x['PlayerID']) for x in records)
        for r in records:
            i=mapids[key(r)]
            p=people.setdefault(i,newplayer(i))
            if r['Date of Birth']:
                discrepancy((i,y,None),'birth_date',p['birth_date'],r['Date of Birth'],bfile)
                if not p['birth_date'] or p['birth_date']==r['Date of Birth']:bio(p,r,bfile)
                elif p['birth_date'] and r['Date of Birth'] in ('-', '--'): bio(p,dict(r,**{'Date of Birth':''}),bfile)
            if year<2025 and not p.get('last_game_date') and r['Jersey Number']:p['jersey_last']=num(r['Jersey Number'])
        for suf,fields in [
            ('skater_data.csv',dict(hits="Hits",blocks="Shots Blocked",faceoff_wins="Faceoffs Won",faceoff_losses="Faceoffs Lost",
             takeaways="Takeaways",giveaways="Giveaways",minor_penalties="Minor",major_penalties="Major",penalties_drawn="Penalties Drawn",
             primary_assists="First Assists",secondary_assists="Second Assists",ixg="ixG",high_danger_chances="iHDCF",
             rush_attempts="Rush Attempts",rebounds_created="Rebounds Created",hits_taken="Hits Taken",attempts="iCF",unblocked_attempts="iFF")),
            ('skater_onice_data.csv',dict(cf_pct="CF%",xgf_pct="xGF%",offensive_start_pct="Off.\xa0Zone Start %",ff_pct="FF%",
                     xgf60="xGF/60",xga60="xGA/60",scf_pct="SCF%",hdcf_pct="HDCF%",pdo="PDO"))]:
            for r in rows(prefix+suf):
                if not r['GP']:continue
                k=(mapids[key(r)],y,2)
                if k not in stats:
                    raise ValueError(('unmatched skater',k,r))
                s=stats[k]
                for field,col in [('gp','GP'),('goals','Goals'),('assists','Total Assists'),('shots','Shots')]:
                    discrepancy(k,field,s.get(field),num(r.get(col)),prefix+suf)
                if s['gp']!=num(r['GP']):continue
                for field,col in fields.items():
                    value=num(r.get(col))
                    if value is not None:
                        if field in s:discrepancy(k,field,s[field],value,prefix+suf)
                        else:s[field]=value
                if s.get('faceoff_wins') is not None and s.get('faceoff_losses') is not None:
                    s['faceoffs']=s['faceoff_wins']+s['faceoff_losses']
                s['extra_sources']=(s.get('extra_sources','')+'|'+prefix+suf).strip('|')
        goalie_alias={'sammontembeault':'samuelmontembeault','calpetersen':'calvinpetersen','georgiromanov':'georgiiromanov'}
        def gkey(n):return goalie_alias.get(norm(n),norm(n))
        goalies={gkey(x['first_name']+' '+x['last_name']):i for i,x in people.items() if x['position']=='G' and (y,i) in source_lookup}
        gbfile=prefix+'goalie_bios.csv'
        for r in rows(gbfile):
            if not r['Player']:continue
            i=goalies[gkey(r['Player'])]
            discrepancy((i,y,None),'birth_date',people[i]['birth_date'],r['Date of Birth'],gbfile)
            if people[i]['birth_date']==r['Date of Birth']:bio(people[i],r,gbfile)
        for r in rows(prefix+'goalie_data.csv'):
            if not r['GP']:continue
            i=goalies[gkey(r['Player'])]
            k=i,y,2
            counts=dict(gp=num(r['GP']),shots_against=num(r['Shots Against']),goals_against=num(r['Goals Against']),
                        saves=num(r['Saves']),toi_seconds=round(num(r['TOI'])*60))
            if k not in stats or 'ARI' in source_lookup[y,i]:
                stats[k]=dict(nhl_id=i,season=y,game_type=2,clubs='|'.join(sorted(source_lookup[y,i])),source=prefix+'goalie_data.csv',**counts)
            s=stats[k]
            for field in counts:discrepancy(k,field,s.get(field),counts[field],prefix+'goalie_data.csv')
            if counts['gp']!=s['gp']: continue
            s.update(xg_against=num(r['xG Against']),high_danger_shots_against=num(r['HD Shots Against']),
                     high_danger_saves=num(r['HD Saves']),rebound_attempts_against=num(r['Rebound Attempts Against']),
                     rush_attempts_against=num(r['Rush Attempts Against']),extra_sources=prefix+'goalie_data.csv')
    for r in read(ROOT/'facts/ari.csv'):
        s=stats[r['nhl_id'],20232024,2]
        s.update({k:num(r[k]) for k in ('starts','wins','shutouts','goals','assists','pim')})
        s['extra_sources']=(s.get('extra_sources','')+'|facts/ari.csv').strip('|')
    for k,s in sorted(stats.items()):
        if s['season']==20232024 and 'ARI' in s['clubs']:
            splits=[x for x in parts if (x['nhl_id'],x['season'],x['game_type'])==k]
            assert 'ARI' not in {x['club'] for x in splits}
            sub=dict(nhl_id=k[0],season=k[1],game_type=k[2],club='ARI',source=s['source']+'|ARI_residual')
            for field in ('gp','toi_seconds','goals','assists','shots','plus_minus','pim','pp_goals','sh_goals','gw_goals',
                          'goals_against','saves','shots_against','shutouts','wins','starts'):
                if field in s and all(x.get(field)!=None for x in splits):sub[field]=s[field]-sum(x[field] for x in splits)
            parts.append(sub)
        if s.get('shots_against'):
            s['save_pct']=round(s['saves']/s['shots_against'],6)
            s['gaa']=round(s['goals_against']*3600/s['toi_seconds'],5)
            discrepancy(k,'SA vs SV+GA',s['shots_against'],s['saves']+s['goals_against'],s['source'])
            if s.get('xg_against') is not None:s['gsax']=round(s['xg_against']-s['goals_against'],3)
        if s.get('goals') is not None and s.get('assists') is not None:s['points']=s['goals']+s['assists']
        if s.get('shots'):s['shooting_pct']=round(s['goals']/s['shots'],6)
        if s.get('faceoffs'):s['faceoff_pct']=round(s['faceoff_wins']/s['faceoffs'],6)
        if s.get('toi_seconds'):
            for field in ('goals','points','assists','shots','ixg','hits','blocks','pim','primary_assists'):
                if s.get(field)!=None:s[field+'_60']=round(s[field]*3600/s['toi_seconds'],4)
        if s.get('gp'):s['atoi_seconds']=round(s['toi_seconds']/s['gp'],2)
    for r in rows('bios.csv'):
        i=r['playerId']
        if i not in people:continue
        p=people[i]
        if r['birthDate'] and not p['birth_date']:birth(p,r['birthDate'])
        if r['birthDate']==p['birth_date'] and not p['height_cm'] and num(r['height']) and num(r['weight']):
            p.update(height_cm=round(num(r['height'])*2.54),weight_kg=round(num(r['weight'])*.45359237),bio_source='bios.csv')
        if r['birthDate'] and r['birthDate']!=p['birth_date']:discrepancy((i,None,None),'birth_date',p['birth_date'],r['birthDate'],'bios.csv')
    for name in ['facts/hands.csv','model/keepers.csv']:
        for r in read(ROOT/name):
            p=people[r['nhl_id']]
            birth(p,r.get('birth_date'))
            for field in ('birth_city','birth_country','birth_region','shoots_catches'):
                if not p[field] and r.get(field):p[field]=r[field]
            p['hand_source']=name
            if name=='model/keepers.csv' and p['bio_source'] is None:p['bio_source']=name
    for i,p in people.items():
        if p['birth_date']:
            d=date.fromisoformat(p['birth_date'])
            p['age']=2026-d.year-((d.month,d.day)>(8,1))
        p['bio_source']=p.get('bio_source') or 'seasons.jsonl'
        p['history_evidence']='played' if any((i,code(y),t) in stats for y in YEARS for t in (2,3)) else 'roster_only'
    return people, [dict(sorted(s.items())) for k,s in sorted(stats.items())],parts,conflicts

if __name__=="__main__":
    players,stats,parts,conflicts=compile_stats()
    for n,v in [('players',players.values()),('stats',stats),('parts',parts),('conflicts',conflicts)]:write(LOCAL/(n+'.csv'),v)
    print(len(players),len(stats),len(parts),Counter(x['field'] for x in conflicts))
