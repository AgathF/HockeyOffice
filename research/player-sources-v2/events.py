"""PlayerSources v2 — G04 and a single G11 sample, with explicit overlap and identity holds."""
from core import Counter, defaultdict, csv, filehash, get, hashlib, json, local, read, rows, save, tables
from g01 import base, norm, num, repo, rev
import re,os
import urllib.request

INPUT = local/'events'
START,END = 16957,17004
SAMPLE = '2783714'
PBP_DIGEST = 'fcd93625b13d4c0c3ee6c51acf1944bdbda668800cd95317c9ada651215989ce'
PBP_FIELDS = 'game_id season season_end_year stage_id stage_type index seconds period type time_s score text'.split()


def inputs():
    for name,blob in [('goals.csv','8061a592d204b46e2f7a044f96400749e5bf6aff'),
                      ('penalties.csv','0dad2c5b18031cfeb4c644786ef4f26d6489c63e'),
                      ('collection_report.json','a0d148fde6434175f3d33dd69d7a67218b9dc6f0')]:
        get('events',name,repo,rev,'data/processed/'+name,blob)
    part = INPUT/f'play_by_play.{START}-{END}.csv'
    if not part.exists():
        if os.getenv('HO_OFFLINE')=='1':raise FileNotFoundError(part)
        # Keep one complete game. No full PBP download or redistribution.
        url = f'https://raw.githubusercontent.com/{repo}/{rev}/data/processed/play_by_play.csv'
        with urllib.request.urlopen(url,timeout=60) as stream:
            block = []
            for n,line in enumerate(stream,1):
                if n>=START:
                    block.append(line.decode('utf-8').rstrip('\r\n'))
                if n==END:
                    break
        fragment = '\n'.join(block)
    else:
        fragment = part.read_text(encoding='utf-8-sig').strip()
    assert hashlib.sha256(fragment.encode()).hexdigest()==PBP_DIGEST
    if not part.exists():
        part.write_text(fragment+'\n',encoding='utf-8',newline='\n')
    report = json.loads((INPUT/'collection_report.json').read_text(encoding='utf-8-sig'))
    assert report['rows']['play_by_play']==88718 and report['stage_types_requested']==['regular']
    sample = list(csv.DictReader(fragment.splitlines(),fieldnames=PBP_FIELDS))
    assert len(sample)==48 and all(x['game_id']==SAMPLE and int(x['index'])==i for i,x in enumerate(sample,1))
    return report,sample


def main():
    report,sample = inputs()
    games = {r['game_id']:r for r in read('GamesKHL')}
    raw_games = {r['game_id']:r for r in rows(local/'g01/games.csv') if r['game_id'] in games}
    identities = {r['khl_id']:r for r in read('IdentityKHL') if r['confirmed']}
    roster = defaultdict(list)
    exposure = defaultdict(Counter)
    issues = Counter()
    facts,events,trace = [],[],[]
    goals = Counter()
    by_slot = Counter()
    for r in read('StatsKHL'):
        roster[r['game_id'],r['source_club'],norm(r['name'])].append(r)
        if r['identity_ok']:
            assert r['khl_id'] in identities and identities[r['khl_id']]['rating_id']==r['rating_id']
            if r['seconds'] and r['role']!='goaltender':
                exposure[r['rating_id'],r['season'],r['club'],r['role']].update(games=1,seconds=r['seconds'])

    def player(gid,club,name,jersey=None):
        options = [s for s in roster.get((gid,club,norm(name)),())
                   if jersey is None or s['number']==jersey]
        return options[0] if len(options)==1 else None

    def valid(p):
        return bool(p and p['identity_ok'] and p['seconds']>0 and p['khl_id'] in identities)

    def card(e,p,skill,metric,value=1,kind='context',unit='event',overlap='season_count'):
        assert valid(p)
        k = p['khl_id']
        assert skill.startswith('g_')==(p['role']=='goaltender')
        d = dict(rating_id=p['rating_id'],skill=skill,league='KHL',club=p['club'],period=e['period'],stage='REG',
                 metric=metric,value=value,unit=unit,url=e['url'],source=e['source'],row=e['row'],kind=kind,
                 game=e['game'],game_id=e['game_id'],event_id=e['event_id'],file=e['file'],season=e['season'],
                 khl_id=k,roster_row=p['row'],current_league=identities[k]['league'],role=p['role'],
                 situation=e['situation'],empty_net=e['empty_net'],reason=e['reason'],segment=e['segment'],
                 seconds=e['seconds'],protocol=e['protocol'],overlap=overlap)
        facts.append(d)
        if p['role']!='goaltender' and e['source']=='G04':
            exp = exposure[p['rating_id'],p['season'],p['club'],p['role']]
            if skill=='discipline':
                exp['penalty_events']+=1
                exp['reason:'+d['reason']]+=1
            else:
                exp[metric]+=1
                exp[metric+'_'+d['situation']]+=1
                exp['empty_net_assists']+=d['empty_net']

    def event(g,src,file,i,segment,seconds):
        return dict(source=src,file=file,row=i,url=f'{base}{file}#L{i}',event_id=f'{src}:{file}:{i}',
                    game_id=g['game_id'],game=g['game'],season=g['season'],period=g['date'],segment=segment,
                    seconds=seconds,league='KHL',stage='REG',protocol=f"https://text.khl.ru/clubs/{g['game']}.html",
                    situation=None,empty_net=None,reason=None)

    for name,ix in [('goals','goal_index'),('penalties','penalty_index')]:
        seen,detail=set(),set()
        for i,r in enumerate(rows(INPUT/(name+'.csv')),2):
            gid=r['game_id']
            if gid not in games:
                assert r['season']=='2026/2027'
                issues[name+'_excluded']+=1
                continue
            g=games[gid]
            assert g['date']<'2026-08-01' and g['stage']=='REG' and r['stage_type']=='regular'
            assert r['season']==f"{g['season']}/{g['season']+1}" and r['stage_id']==raw_games[gid]['stage_id']
            assert int(r['season_end_year'])==g['season']+1
            ident=(gid,r[ix])
            key=tuple(v for k,v in r.items() if k!=ix)
            assert ident not in seen and key not in detail
            seen.add(ident)
            detail.add(key)
            m,s=map(int,r['time_mmss'].split(':'))
            sec=int(r['time_seconds'])
            assert m*60+s==sec and 0<=s<60 and 0<=sec<=3900
            e=event(g,'G04',name+'.csv',i,num(r['period']),sec)
            side=r['side']
            team=g[side] if side else None
            if team:
                assert num(r['team_id'])==int(g[side+'_id'])
            label=r.get('scorer',r.get('player'))
            p=player(gid,team,label,num(r['shirt_number'])) if team else None
            assert bool(p)==bool(label)
            e.update(club=p['club'] if p else None,idx=int(r[ix]),khl_id=p['khl_id'] if p else None,
                     roster_row=p['row'] if p else None,rating_id=p['rating_id'] if valid(p) else None,
                     assist_1_khl=None,assist_2_khl=None,assist_1_id=None,assist_2_id=None,
                     minutes=None,status=None,review=None)
            if name=='goals':
                goals[gid,side]+=1
                e.update(situation='EV' if r['situation']=='EN' else r['situation'],
                         empty_net=int(r['is_empty_net']),status=r['status'])
                assert int(r['assists_count'])==sum(bool(r[k]) for k in ('assist_1','assist_2'))
                assert (e['situation']=='SO')==bool(int(r['is_shootout']))
                assert e['situation'] not in ('SO','PS') or r['assists_count']=='0'
                assert e['situation']=='SO' or e['segment'] in (1,2,3,4)
                for k in ('assist_1','assist_2'):
                    if not r[k]:
                        continue
                    a=player(gid,team,r[k])
                    e[k+'_khl']=a['khl_id'] if a else None
                    if not valid(a):
                        issues['assist_no_roster' if not a else 'assist_no_time' if not a['seconds'] else 'assist_no_id']+=1
                        continue
                    e[k+'_id']=a['rating_id']
                    skill='g_stick' if a['role']=='goaltender' else 'passing'
                    card(e,a,skill,k,kind='proxy',overlap='same_goal_as_G01_and_season_assists')
                    by_slot[k]+=1
                assert not e['assist_1_khl'] or e['assist_1_khl']!=e['assist_2_khl']
            else:
                e.update(reason=r['reason'],minutes=num(r['minutes']))
                hold=('team_or_unassigned' if not p else 'missing_minutes' if not e['minutes']
                      else 'zero_toi' if not p['seconds'] else 'unlinked' if not valid(p)
                      else 'goalie_no_discipline_skill' if p['role']=='goaltender' else None)
                e['review']=hold
                if hold:
                    issues['penalty_'+hold]+=1
                else:
                    card(e,p,'discipline','penalty_reason',kind='context',overlap='season_PIM')
            events.append(e)
        assert i-1==report['rows'][name]
        issues[name+'_before_cutoff']=len(seen)
    assert len(games)==1530
    assert all(goals[gid,side]==int(r[col]) for gid,r in raw_games.items()
               for side,col in (('home','score_h'),('away','score_a')))

    # A matched event is reused for verification, never inserted as another goal/penalty.
    g=games[SAMPLE]
    assert g['game']=='897491' and g['date']=='2025-09-05'
    control=[e for e in events if e['game_id']==SAMPLE]
    for i,r in enumerate(sample,START):
        assert r['season']=='2025/2026' and r['stage_type']=='regular'
        typ=r['type']
        e=event(g,'G11','play_by_play.csv',i,num(r['period']),None)
        e.update(kind=typ,feed_seconds=int(r['seconds']),index=int(r['index']),score=r['score'],
                 link=None,shooter_khl=None,goalie_khl=None,scored=None)
        if typ in ('goal','violation'):
            e['seconds']=int(r['seconds'])
            candidates=[a for a in control if a['seconds']==e['seconds'] and
                        (a['file']=='goals.csv')==(typ=='goal') and (a['club'] or '') in r['text']]
            assert len(candidates)==1
            a=candidates[0]
            assert not a['reason'] or a['reason'] in r['text']
            e.update(link=a['event_id'],reason=a['reason'],situation=a['situation'],empty_net=a['empty_net'])
            if e['seconds']==3130:
                assert a['assist_1_id']=='sim100149' and a['assist_2_id']=='sim100024'
                assert a['situation']=='PP' and r['text'].index('Григоренко')<r['text'].index('Ливо')
        if typ=='bullet':
            pattern=r'Выполнил (\d+)\.(.+?) \(([^)]+)\)\. В воротах (\d+)\.(.+?) \(([^)]+)\)\. (Гол|Вратарь)\.'
            sn,sh,sc,gn,go,gc,result=re.search(pattern,r['text']).groups()
            shooter=player(SAMPLE,sc,sh,int(sn))
            goalie=player(SAMPLE,gc,go,int(gn))
            assert shooter and goalie and goalie['role']=='goaltender' and sc!=gc
            e.update(shooter_khl=shooter['khl_id'],goalie_khl=goalie['khl_id'],
                     scored=int(result=='Гол'),situation='SO')
            for person,skill,metric,v in ((shooter,'shootout','shootout_goal',e['scored']),
                                          (goalie,'g_shootout','shootout_save',1-e['scored'])):
                if valid(person):
                    card(e,person,skill,metric,v,'direct','binary','one_game_shootout_attempt')
        trace.append(e)
    assert sum(e['scored'] or 0 for e in trace)==3 and sum(e['kind']=='bullet' for e in trace)==6
    assert len(control)==17 and {e['link'] for e in trace if e['link']}=={e['event_id'] for e in control}
    # Manual anchors in the league and club protocols linked in events.md.
    assert any(e['game']=='897491' and e['seconds']==3037 and e['minutes']==2 and
               e['reason']=='Толчок на борт' and e['rating_id']=='khl17786' for e in control)
    assert any(e['game']=='897516' and e['seconds']==3456 and e['assist_2_id']=='pleshkov' and
               e['assist_1_id']=='grimaldi' and e['empty_net']==1 for e in events)
    assert len({(f['event_id'],f['rating_id'],f['metric']) for f in facts})==len(facts)
    rates=[]
    for (rid,season,club,role),v in sorted(exposure.items()):
        rates.append(dict(rating_id=rid,season=season,league='KHL',stage='REG',club=club,role=role,
                          games=v['games'],seconds=v['seconds'],penalty_events=v['penalty_events'],
                          penalties_per60=round(3600*v['penalty_events']/v['seconds'],4),
                          reasons=' | '.join(k[7:]+'='+str(v[k]) for k in sorted(v) if k.startswith('reason:')) or None,
                          empty_net_assists=v['empty_net_assists'],small_sample=int(v['seconds']<3600),
                          **{k+s:v[k+s] for k in ('assist_1','assist_2') for s in ('','_EV','_PP','_SH')}))
    issues.update(by_slot)
    issues.update(Counter(x['metric'] for x in facts if not x['metric'].startswith('assist_')))
    issues.update(games_reconciled=len(games),pbp_sample=len(trace),pbp_reused=len(control),
                  pbp_archive=report['rows']['play_by_play'],pbp_bullets=6)
    assert sum(r['penalty_events'] for r in rates)==issues['penalty_reason']
    assert sum(r['assist_1']+r['assist_2'] for r in rates)==sum(f['skill']=='passing' for f in facts)
    save('EventRows',events)
    save('EventFacts',facts)
    save('EventSample',trace)
    save('EventRates',rates)
    save('EventAudit',({'test':k,'n':v} for k,v in sorted(issues.items())))
    print(issues)
    print('People',len({x['rating_id'] for x in facts}),'skills',Counter(x['skill'] for x in facts))
    print('Leagues',Counter(x['current_league'] for x in facts))
    (INPUT/'hashes.json').write_text(json.dumps({f.name:filehash(f) for f in [
        tables/'StatsKHL.jsonl',tables/'GamesKHL.jsonl',tables/'IdentityKHL.jsonl',
        INPUT/'goals.csv',INPUT/'penalties.csv',INPUT/'collection_report.json']},indent=2),encoding='utf-8')


if __name__=='__main__':
    main()
