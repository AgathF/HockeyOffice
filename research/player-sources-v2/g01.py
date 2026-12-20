from core import *
import re,statistics as st,math,sys
from datetime import datetime,timezone,timedelta
repo='MasterDEH/khl-predictor'
rev='af5dd47c1d8d698e2f1ac057f796922443495829'
base=f'https://github.com/{repo}/blob/{rev}/data/processed/'
def fetch():
    for f,sha in [('games.csv','3850a3188de54c37c70230fed2e4f9313b601a16'),('player_game_stats.csv','2ce69ffc57c9010a9a032f0e02617d68b3c8fa9f')]:
        get('g01',f,repo,rev,'data/processed/'+f,sha)
def norm(s):return re.sub('[^а-яa-z]','',s.lower().replace('ё','е'))
def key(s,archive=False):
    a=[norm(w) for w in s.split() if len(norm(w))>1]
    return (a[-1],a[0]) if not archive else tuple(a[:2])
def num(s):return int(float(s)) if s else None
def quant(a,p):
    if not a:return None
    t=sorted(a);k=(len(t)-1)*p;i=int(k)
    return round(t[i]+(t[min(i+1,len(t)-1)]-t[i])*(k-i),3)
def main():
    fetch()
    start={x['rating_id']:x for x in read('Start')}
    leads={x['rating_id']:x for x in read('CatalogLeads')}
    ids={x['khl_id']:rid for rid,x in leads.items() if x['khl_id']}
    assert len(ids)==486
    names={x['rating_id']:x for x in read('Names')}
    assert len(names)==20
    if (tables/'KeeperNames.jsonl').exists():names.update({x['rating_id']:x for x in read('KeeperNames')})
    games={};skipped=Counter()
    for i,x in enumerate(rows(local/'g01/games.csv'),2):
        gid=x['game_id']
        date=datetime.fromisoformat(x['start_at_utc']).astimezone(timezone(timedelta(hours=3))).date().isoformat()
        if date>='2026-08-01' or int(x['season_end_year'])>2026:
            skipped['games_future']+=1;continue
        assert x['state']=='finished' and x['stage_type']=='regular' and gid not in games
        assert int(x['season'][:4])<=int(date[:4])<=int(x['season_end_year'])
        games[gid]=dict(game_id=gid,game=x['khl_id'],season=int(x['season'][:4]),date=date,stage='REG',home=x['home_team'],away=x['away_team'],home_id=x['home_team_id'],away_id=x['away_team_id'],source='G01',row=i,url=x['outer_url'])
    assert len(games)==len(set(x['game'] for x in games.values()))==1530
    save('GamesKHL',games.values())
    boxes={(x['game'],x['rating_id']):x for x in evidence('Games') if x['stage']=='REG' and x['seconds'] and x['rating_id'] in start}
    shifts={(x['rating_id'],x['event_date']):x for x in evidence('Facts') if x['metric']=='game_shifts' and x['stage']=='REG'}
    distance={(x['rating_id'],x['event_date']):x for x in evidence('Facts') if x['metric']=='game_distance_m' and x['stage']=='REG'}
    history=defaultdict(set); index=defaultdict(set)
    for x in evidence('History'):
        if x['league']=='KHL' and x['stage']=='REG' and x['gp'] and x['season'] in (2024,2025):
            history[x['rating_id']].add((x['season'],x['team']))
    for rid,x in start.items():index[key(x['name'])].add(rid)
    by=defaultdict(list);seen=set();labels=defaultdict(set)
    for i,x in enumerate(rows(local/'g01/player_game_stats.csv'),2):
        gid=x['game_id'];kid=x['khl_id']
        if gid not in games:
            assert x['season']=='2026/2027'
            skipped['lines_future']+=1;continue
        g=games[gid];side=x['side'];club=x['team_name']
        assert x['stage_type']=='regular' and x['season']==f"{g['season']}/{g['season']+1}" and int(x['season_end_year'])==g['season']+1
        assert club==g[side] and g[side+'_id']==x['team_id']
        assert (kid,gid) not in seen;seen.add((kid,gid))
        assert abs(float(x['toi'])*60-round(float(x['toi'])*60))<1e-5
        sec=round(float(x['toi'])*60);speed=float(x['topSpeed']) if x['topSpeed'] else None
        km=float(x['distanceTravelled']) if x['distanceTravelled'] else None
        att=num(x['allPasses']);ok=num(x['successfulPasses'])
        assert (att is None and ok is None) or 0<=ok<=att
        if not sec:skipped['zero_time']+=1
        if not sec and speed:skipped['invalid_positive']+=1
        if speed is None:skipped['missing_tracking']+=1
        flags=[]
        if not sec:flags.append('no_time')
        if not speed:flags.append('no_speed')
        elif speed<10 or speed>45: flags.append('speed_review')
        if sec and km and speed and km*3600/sec>speed+1:flags.append('mean_gt_peak')
        if sec and sec<60:flags.append('under_minute')
        if int(g['season'])==2024 and club=='Драконы':club='Куньлунь Ред Стар'
        labels[kid].add(key(x['name'],True))
        by[kid].append(dict(source='G01',row=i,game_id=gid,game=g['game'],season=g['season'],stage='REG',date=g['date'],club=club,source_club=x['team_name'],khl_id=kid,player_id=x['player_id'],name=x['name'],role=x['role'],number=num(x['shirt_number']),toi_min=float(x['toi']),seconds=sec,shifts=num(x['si']),topSpeed=speed,distance_km=km,attempts=att,completed=ok,shots=num(x['shots']),blocks=num(x['bls']),draws=num(x['fo']),wins=num(x['fow']),goals=num(x['goals']),g=num(x['g']),flags='|'.join(flags),speed_ok=int(not flags and x['role']!='goaltender')))
    checks=[];lookup=[];probes=[]
    external=defaultdict(dict);assists=Counter()
    for r in read('NhlDevelopment',v4):
        if r['league']=='KHL' and r['season']==2024 and r['stage']=='RS' and r['feature'] in ('goals','assists') and r['rate'] is not None:
            external[r['id']][r['feature']]=round(r['gp']*r['rate'])
            external[r['id']]['gp']=r['gp']
            external[r['id']]['url']=r['url']
    for r in rows(local/'g01/player_game_stats.csv'):
        if r['season_end_year']=='2025':assists[r['khl_id']]+=int(r['a'])
    for kid,seq in by.items():
        rid=ids.get(kid)
        if not rid:
            candidates=set().union(*(index[k] for k in labels[kid]))
            for cand in sorted(candidates):
                if cand in leads or cand in ids.values():continue
                if (start[cand]['position']=='G')!=(seq[0]['role']=='goaltender'):continue
                common=sum(1 for r in seq if r['seconds'] and boxes.get((r['game'],cand),{}).get('seconds')==r['seconds'])
                teams=len(history[cand]&{(r['season'],r['club']) for r in seq})
                nh=external[cand]
                ss=[r for r in seq if r['season']==2024]
                seasonal=bool(nh and abs(len(ss)-nh['gp'])<=3 and sum(r['goals'] or 0 for r in ss)==nh.get('goals') and assists[kid]==nh.get('assists') and assists[kid]>0)
                club_check=False
                if cand=='nhl8477484' and kid=='44835':
                    club_check=sum(r['season']==2025 and r['club']=='ЦСКА' and r['seconds']>0 for r in seq)==14
                    nh['url']='https://www.nhl.com/rangers/news/rangers-agree-to-terms-with-spencer-martin'
                if cand=='nhl8479346' and kid=='44128':
                    club_check=len(ss)==42 and all(r['club']=='Динамо Мн' for r in ss) and sum(r['goals'] for r in ss)==4 and assists[kid]==7
                    nh['url']='https://www.nhl.com/blues/news/blues-sign-dube-to-ahl-professional-tryout'
                sure=bool((common or seasonal or club_check) and len(candidates)==1)
                probes.append(dict(rating_id=cand,khl_id=kid,shared=common,teams=teams,unique=int(len(candidates)==1),decision='matched' if sure else 'hold',row=seq[0]['row'],archive_url=nh.get('url'),goals_assists_match=int(seasonal)))
                if sure:rid=cand;ids[kid]=rid;break
        if not rid:continue
        p=start[rid];hint=leads.get(rid,{}).get('identity_hint','Имя + матч')
        matchkey=key(p['name']) in labels[kid]
        qty=0
        for r in seq:
            if not r['seconds']:continue
            bx=boxes.get((r['game'],rid))
            sh=shifts.get((rid,r['date']))
            dc=distance.get((rid,r['date']))
            if not (bx or sh or dc):continue
            eq=(bx['seconds']==r['seconds']) if bx else None
            if eq:qty+=1
            checks.append(dict(rating_id=rid,row=r['row'],game=r['game'],date=r['date'],source_url=bx['source'] if bx else None,sec=r['seconds'],official_sec=bx['seconds'] if bx else None,shifts=r['shifts'],official_shifts=sh['value'] if sh else None,shift_url=sh['url'] if sh else None,km=r['distance_km'],club_m=dc['value'] if dc else None,club_url=dc['url'] if dc else None,toi_match=int(eq) if bx else None,shift_match=int(r['shifts']==sh['value']) if sh else None,dc_match=int(abs((r['distance_km'] or 0)*1000-dc['value'])<=5.001) if dc else None))
        manual=rid in names and names[rid]['decision']=='confirmed' and str(names[rid]['khl_id'])==kid
        if rid not in leads and not qty:hint='Имя + голы + передачи + сезон'
        confirmed=bool(manual or (hint=='ID + имя' and matchkey) or (qty and (matchkey or hint=='Вариант имени + матч')) or (hint=='Карточка + игры' and leads[rid]['name_review']) or (hint=='Имя + голы + передачи + сезон' and matchkey))
        if rid in ('nhl8477484','nhl8479346'):hint='Имя + клуб + участие по релизу НХЛ'
        lookup.append(dict(rating_id=rid,khl_id=kid,league=p['league'],name=p['name'],method='DOB + проверка' if manual else hint,name_equal=int(matchkey),same_seconds=qty,confirmed=int(confirmed),row=seq[0]['row']))
        for r in seq:r.update(rating_id=rid,identity_ok=int(confirmed))
    save('IdentityKHL',lookup);save('ChecksKHL',checks);save('CrossLeagueKHL',probes)
    save('StatsKHL',(dict(r,rating_id=r.get('rating_id'),identity_ok=r.get('identity_ok',0)) for seq in by.values() for r in seq))
    sums=[];byid={r['rating_id']:r for r in lookup}
    for rid in sorted(set(leads)|set(byid)):
        p=start[rid];z=byid.get(rid,{});kid=z.get('khl_id');lead=leads.get(rid,{});isg=p['position']=='G'
        seq=[r for r in by[kid] if r['seconds']]
        q=[r for r in seq if (r['attempts'] if isg else r['topSpeed'])]
        if lead:
            assert len(q)==(lead['games'] or 0),(rid,len(q),lead)
            assert all(sum(r['season']==y for r in q)==(lead['games'+str(y-2000)] or 0) for y in (2024,2025))
        valid=[r for r in q if isg or r['speed_ok']]
        vals=[r['topSpeed'] for r in valid] if not isg else []
        peak=max(valid,key=lambda r:r['topSpeed']) if vals else {}
        att=sum(r['attempts'] or 0 for r in seq);ok=sum(r['completed'] or 0 for r in seq)
        sums.append(dict(rating_id=rid,khl_id=kid,league=p['league'],name=p['name'],position=p['position'],group=lead.get('group','Другая лига'),identity=z.get('confirmed',0),games=len(seq),positive=len(q),games25=sum(r['season']==2025 for r in q),valid=len(valid),median=quant(vals,.5),p90=quant(vals,.9) if len(vals)>=10 else None,repeat_high=st.median(sorted(vals,reverse=True)[1:6]) if len(vals)>=6 else None,raw_max=max((r['topSpeed'] for r in q),default=None) if not isg else None,max_kmh=peak.get('topSpeed'),peak_date=peak.get('date'),peak_club=peak.get('club'),peak_game=peak.get('game'),peak_row=peak.get('row'),attempts=att or None,completed=ok if att else None,pct=round(ok*100/att,2) if att else None,pass_games=sum(bool(r['attempts']) for r in seq),first_row=q[0]['row'] if q else None,old_peak=p['latest_peak'],old_period=p['peak_period'],old_url=p['peak_url']))
    save('SummaryKHL',sums)
    quality=Counter(skipped)
    for f in ('toi_match','shift_match','dc_match'):
        quality[f]=sum(r[f]==1 for r in checks);quality[f+'_n']=sum(r[f]!=None for r in checks)
    for g in sorted(set(r['group'] for r in sums)):
        rows1=[r for r in sums if r['group']==g]
        print(g,len(rows1),sum(r['positive']>0 for r in rows1),sum(r['positive']>=30 for r in rows1),sum(r['identity'] and r['valid']>0 for r in rows1))
    print(quality);print('hold',[(r['name'],r['method']) for r in lookup if not r['confirmed']])
    save('AuditKHL',(dict(test=k,n=v) for k,v in sorted(quality.items())))
if __name__=='__main__':fetch() if '--fetch' in sys.argv else main()
