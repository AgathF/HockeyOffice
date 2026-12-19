"""Build the read-only G5.1 history for the local host, never for distribution.

Run after the historical stage of skills3 and after RuSeasons / InitialSeasons.
No game ratings, contracts or roster assignments are read into the extract.
"""
from collections import defaultdict, Counter
import os
import csv
import gzip
import hashlib
from itertools import groupby
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
LOCAL = HERE / 'local'
V3 = ROOT / 'Research-PlayerSkills-v3/research/skills3'
STAGE = V3 / 'local/stage'
NHL = Path(os.environ.get('HO_NHL_TABLES',LOCAL/'NHL'))
GAME = ROOT / 'Work-G341-Skills'
OUT = ROOT / 'Work-G342-Skills/artifacts'
HOLD = {'sim100041','sim100254','sim100386','vhl44424'}
NAMES = dict(KHL='КХЛ', VHL='ВХЛ', MHL='МХЛ', NMHL='НМХЛ', AHL='АХЛ', NHL='НХЛ',
             **{'SWEDEN-JR.':'J20 Nationell', 'FINLAND-JR.':'U20 SM-sarja',
                'CZECHIA-JR.':'Czechia U20', 'HIGH-MN':'USHS-MN', 'SWISS':'NL',
                'GERMANY':'DEL', 'CZECHIA':'Czechia', 'SLOVAKIA':'Slovakia'})
HAWK = dict(zip(
    'Dynamo M|Dinamo Mn|SKA|Lokomotiv|Spartak|Severstal|CSKA|Torpedo|Dragons|HC Sochi|Vityaz|Metallurg|Avangard|Salavat Yulaev|Ak Bars|Avtomobilist|Traktor|Lada|Amur|Neftekhimik|Sibir|Admiral|Barys'.split('|'),
    'Динамо М|Динамо Мн|СКА|Локомотив|Спартак|Северсталь|ЦСКА|Торпедо|Куньлунь Ред Стар|ХК Сочи|Витязь|Металлург Мг|Авангард|Салават Юлаев|Ак Барс|Автомобилист|Трактор|Лада|Амур|Нефтехимик|Сибирь|Адмирал|Барыс'.split('|')))
# /tournament/5974/teams/{id}/players/, also crosschecked against single-team Hawk rows.
TEAM24 = dict(zip(map(str,range(255642,255688,2)), HAWK.values()))
STAGES = {'RS':'Регулярка','REG':'Регулярка','РЧ':'Регулярка','2':'Регулярка',
          'PO':'Плей-офф','ПО':'Плей-офф','3':'Плей-офф','Плей-ин':'Плей-ин','INT':'Турнир','ALL':'Весь сезон'}
FIELDS = 'gp goals assists pim shots plusMinus seconds starts saves against shutouts'.split()
EXTRA = ['stage_'+f for f in ('shots','seconds','plusMinus','pim','starts','shutouts')]
COLS = ['rating_id','season','league','stage','team','stint','partial','feed',*FIELDS,'pct','gaa',*EXTRA,'source']
counts = Counter()
audit = []
choices = defaultdict(list)


def csvrows(path, sep=';'):
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f, delimiter=sep)


def jsonrows(path):
    with path.open(encoding='utf-8-sig') as f:
        for line in f:
            if line.strip():
                yield json.loads(line)


def stage(name):
    path = STAGE / (name+'.jsonl')
    manifest = json.loads((V3/'local/historical.json').read_text(encoding='utf-8-sig'))
    assert hashlib.sha256(path.read_bytes()).hexdigest() == manifest[name]
    return jsonrows(path)


def number(x):
    if x is None or x in ('','-','—'):
        return None
    v = float(x)
    assert v.is_integer(), x
    return int(v)


def club(team, year):
    if team in ('Все команды','Итого',None,'TOT','-','—'):
        return ''
    if team in ('Dragons','Драконы') and year==2025:
        return 'Шанхай Дрэгонс'
    team = {'Нефтяник Ал':'Нефтяник','Динамо-Алтай Б':'Динамо-Алтай'}.get(team, team)
    return HAWK.get(team, team).replace('|',' / ')


def reject(k, feed, reason):
    audit.append(dict(zip(COLS[:4],k),feed=feed,reason=reason))
    counts[reason] += 1


def row(pid, year, league, part, team, feed, source, data, partial=False, stint=1):
    if pid not in alias:
        counts['unknown_or_held']+=1
        return None
    rid = alias[pid]
    year = int(str(year)[:4])
    assert 1900<year<=2025
    k = (rid, year, NAMES.get(league,league), STAGES[str(part)])
    d = dict(zip(COLS[:4], k), team=club(team,year), feed=feed, source=source,
             partial=int(partial),stint=int(stint or 1))
    for f in FIELDS:
        value=data.get(f)
        d[f] = round(float(value)) if f=='seconds' and value else number(value)
    if not d['gp'] or d['gp']<1:
        counts['no_games']+=1
        return None
    if goalie[rid]:
        d['goals']=d['assists']=d['pim']=d['plusMinus']=None
        if d['shots'] is not None and d['saves'] is not None:
            ga = d['shots']-d['saves']
            if ga<0 or d['against'] not in (None,ga):
                reject(k,feed,'goalie_counts_withheld')
                d['shots']=d['saves']=None
                data={} # Withhold ratios derived from conflicting denominators.
            else:d['against']=ga
        elif d['shots'] is not None and d['against'] is not None:
            d['saves']=d['shots']-d['against']
        pct = data.get('savePct') or data.get('svPct') or data.get('save_pct')
        if pct not in ('',None) and not d['shots'] and 0<=float(pct)<=1:
            d['pct'] = round(float(pct)*100,3)
        if data.get('gaa') not in ('',None) and (d['against'] is None or not d['seconds']):
            d['gaa'] = round(float(data['gaa']),3)
    else:
        d['saves']=d['starts']=d['against']=d['shutouts']=None
    if d['seconds']==0:
        d['seconds']=None
    assert all(d[f] is None or d[f]>=0 for f in FIELDS if f!='plusMinus'), d
    assert all(not d.get(f) or d[f]<=d['gp'] for f in ['starts','shutouts']),d
    return d


def key(d):
    return tuple(d[f] for f in COLS[:4])


def submit(rank, batch):
    if not batch or not all(batch):
        return
    k=key(batch[0])
    assert all(key(r)==k for r in batch)
    assert len({(r['team'],r['stint']) for r in batch})==len(batch),batch
    choices[k].append((rank,batch))


def addgroup(rank, group):
    for batch in group.values():
        submit(rank,batch)


def total(rows, field):
    values=[r[field] for r in rows]
    return None if None in values else sum(values)


def compatible(a,b):
    # GP is mandatory, goals and assists (or SA and saves) are additional checks.
    for field in ('gp','goals','assists','shots','saves','against'):
        x,y=total(a,field),total(b,field)
        if x is not None and y is not None and x!=y:
            return False
    return True


def choose(k, candidates):
    # Entire alternatives compete. No seasonal aggregate is appended to its stints.
    ordered=sorted(candidates,key=lambda c:(c[1][0]['partial'],-c[0]))
    best=ordered[0][1]
    for rank,alt in ordered[1:]:
        if not compatible(best,alt):
            reject(k,alt[0]['feed'],'partial_not_added' if alt[0]['partial'] else 'different_totals')
            continue
        if len(alt)>1 and len(best)==1:
            if alt[0]['feed']=='Протоколы' and not all(r['team'] for r in alt):
                continue
            # A matching GP and per-role counting line must support a breakdown.
            required=('shots','saves') if goalie[k[0]] else ('goals','assists')
            if not all(total(alt,f) is not None and total(best,f) is not None for f in required):
                continue
            if alt[0]['feed']=='Протоколы' and any(total(alt,f) is None for f in FIELDS if total(best,f) is not None):
                continue
            if alt[0]['partial'] and best[0]['partial']==0:
                for r in alt:r['partial']=0
            best=alt
        elif len(alt)==len(best)==1:
            a,b=best[0],alt[0]
            if not a['team'] and b['team'] and not b['partial']:
                a['team']=b['team']
                a['source']+=' | '+b['source']
            if (not a['team'] or a['team']==b['team']) and not b['partial']:
                missing=[f for f in FIELDS if a[f] is None and b[f] is not None]
                if missing:
                    a.update({f:b[f] for f in missing})
                    a['source']+=' | '+b['source']
    if len(best)>1:
        # Preserve the club sequence when a separate dated archive provides it.
        # A team number by itself is not a chronology.
        for _,batch in ordered:
            if len(batch)==1 and batch[0]['feed']=='PreviousRegular' and compatible(batch,best):
                order=batch[0]['team'].split(' / ')
                if sorted(order)==sorted(x['team'] for x in best):
                    best.sort(key=lambda x:order.index(x['team']))
                    break
        teams=Counter(r['team'] for r in best)
        if len(teams)==2 and len(best)==3 and all(r['feed']=='NHL · по клубам' for r in best):
            repeated=teams.most_common(1)[0][0]
            best.sort(key=lambda x:x['stint']*2 if x['team']==repeated else 3)
        # A separate set of fields belongs to the stage, never to the first
        # stint. For example, club splits may lack shots but sum to the same G/A.
        for field in EXTRA:
            f=field[6:]
            if total(best,f) is not None:continue
            for _,batch in ordered:
                if len(batch)==1 and not batch[0]['partial'] and batch[0][f] is not None and compatible(batch,best):
                    best[0][field]=batch[0][f]
                    best[0]['source']+=' | '+batch[0]['source']
                    break
    return best


def old():
    direct=defaultdict(set)
    for name,rank in [('PreviousRegular',45),('PlayerHistory',50),('GoalieHistory',62)]:
        group=defaultdict(list)
        for x in csvrows(GAME/(name+'.csv')):
            pid=x.get('player', x.get('id'))
            year=int(x.get('season','2025')[:4])
            gp=int(x.get('gp',x.get('games')))
            if gp>0:direct[pid].add(year)
            data=dict(x,gp=gp,goals=x.get('g',x.get('goals')),assists=x.get('a',x.get('assists')),against=x.get('ga'))
            d=row(pid,year,x.get('league','КХЛ'),x.get('stage','РЧ'),x['club'],name,x['source'],data)
            if d:group[key(d)].append(d)
        addgroup(rank,group)
    return direct


def historic():
    teams={}
    games={}
    for x in csvrows(Path(os.environ['HO_SEASON_EVENTS']),','):
        if x['feed']=='K25':
            teams[x['player_id']]=x['team']
        if x['feed'] in ('protocol','club') and x['player_id']:
            games[x['player_id'],x['league'],x['observed_on']]=x['team']
    named24={x['id']:' / '.join(TEAM24[t] for t in x['teams']) for x in jsonrows(V3/'ru/local/khl24.jsonl')}
    verified=set()
    draft=[]
    for x in stage('PlayerSeasons'):
        if x.get('excluded'):continue
        pid=x['id']
        yr=x['season']
        feed=x.get('feed') or 'NHL'
        tm=''
        if feed.startswith('K25'):tm=teams.get(pid)
        if feed=='Championat24':tm=named24[pid]
        if feed=='Hawk_REG':verified.add((pid,yr))
        if x['stage']=='draft_snapshot':
            draft.append(x)
            continue
        # The annual VHL table may name only the last team. Do not assign the
        # entire season to that club without a full set of verified games.
        if x.get('identity_rule')=='unique_full_label_role' and 'name_collision' in identities[pid]['identityStatus']:
            reject((alias[pid],yr,'ВХЛ','Регулярка'),feed,'ambiguous_label')
            continue
        if x.get('goals_against') is not None:x['against']=x['goals_against']
        d=row(pid,yr,x['observedLeague'],x['stage'],tm,feed,x['source'],x)
        submit(78 if feed!='EqObservations' else 35,[d])
    for src in jsonrows(V3/'ru/local/hawk.jsonl'):
        pid=src['id']
        group=defaultdict(list)
        for year,name,*line in src['splits']:
            if not name or (pid,year) not in verified and (year!=2025 or (pid,2024) not in verified):
                continue
            values=dict(zip(['gp','goals','assists','plusMinus','pim','shots','draws','won','seconds'],line))
            d=row(pid,year,'KHL','RS',name,'Матч-центр Авангарда',src['source'],values)
            if d:group[key(d)].append(d)
        for k,batch in group.items():
            if k[1]==2025 and not any(compatible(batch,b) for _,b in choices[k]):
                reject(k,'Матч-центр Авангарда','incomplete_or_conflicting_split')
                continue
            submit(85,batch)
    return games,draft


def north():
    # HistoricalStatistics limits the calibration window to 2021/22 onwards.
    # The source career records also carry older regular-season games.
    careers={r['nhl_id']:r for r in csvrows(NHL/'EqCareers.csv')}
    conflicts={(r['nhl_id'],r['league'],r['year']) for r in csvrows(NHL/'EqConflicts.csv')}
    for x in csvrows(NHL/'EqObservations.csv'):
        pid='nhl'+x['nhl_id']
        if pid not in alias or x['year']>='2021':continue
        career=careers[x['nhl_id']]
        assert career['birth_date']==identities[pid]['birth'] and career['position']==identities[pid]['position']
        if (x['nhl_id'],x['league'],x['year']) in conflicts:continue
        if x['minutes']:x['seconds']=int(x['minutes'])*60
        d=row(pid,x['year'],x['league'],'RS','','EqObservations',career['source_url'],x)
        submit(35,[d])
    splits=defaultdict(list)
    for name in ['HistoricalStatistics','NHLClubStints','InternationalObservations']:
        for x in csvrows(NHL/(name+'.csv')):
            if x['as_of']!='2026-08-01':raise ValueError(name)
            pid='nhl'+x['nhl_id']
            if pid not in alias:continue
            if goalie[alias[pid]]!=(x['role']=='G'):raise ValueError(pid)
            if x.get('review_fields'):
                reject((alias[pid],int(x['season'][:4]),x['league'],STAGES[x['game_type']]),name,'review_fields')
                continue
            intgame=name=='InternationalObservations'
            if intgame:assert x['event_date']<'2026-08-01'
            league=x['competition'] if intgame else x['league']
            team=x['country'] if intgame else x.get('club',x.get('clubs'))
            data=dict(x,plusMinus=x.get('plus_minus'),seconds=x.get('toi_seconds'),against=x.get('goals_against'))
            if x['role']=='G':
                data['shots']=x.get('shots_against')
                # When NHL counted shots disagree with SV+GA, retain GA. A
                # second counting line may resolve SA if it agrees on SV and GA.
                if x.get('sa_balance') not in (None,'','0') and x.get('provider_sa') and x.get('xg_url') and (
                    x.get('provider_saves')==x['saves'] and int(x['provider_sa'])==int(x['saves'])+int(x['goals_against'])):
                    data['shots']=x['provider_sa']
                    x['source_url']+=' | '+x['xg_url']
                    counts['shot_count_crosschecked']+=1
            feed='NHL · по клубам' if name=='NHLClubStints' else ('Международный турнир' if intgame else x['source'])
            d=row(pid,x['season'],league,'INT' if intgame else x['game_type'],team,feed,x.get('source_url') or x['source'],
                  data,stint=x.get('club_entry',1))
            if not d:continue
            if name=='NHLClubStints':
                splits[key(d)].append(d)
            else:submit(90 if league=='NHL' else 58,[d])
    for k,batch in splits.items():
        if not any(compatible(batch,a) for rank,a in choices[k] if rank==90):
            reject(k,batch[0]['feed'],'incomplete_or_conflicting_split')
            continue
        submit(94 if len(batch)>1 else 82,batch)


def protocols(games):
    grouped=defaultdict(list)
    seen=set()
    for x in stage('PlayerGameStats'):
        if x.get('segment')=='shootout_only' or x.get('gp',1)!=1:continue
        pid=x['id']
        if pid not in alias:continue
        league=x['observedLeague']
        date=x['date']
        assert date<'2026-08-01'
        # https://www.khl.ru/news/2026/03/20/559765.html
        part=x['stage']
        if league=='KHL' and date>'2026-03-20':
            assert date>='2026-03-23'
            part='PO'
        event=(alias[pid],league,x.get('game_id',x.get('game')))
        if event in seen:continue
        seen.add(event)
        team=x.get('team') or x.get('club') or games.get((pid,league,date))
        values=dict(x,gp=1,starts=x.get('starter'))
        d=row(pid,x['season'],league,part,team,'Протоколы',x['source'],values,True)
        if d:grouped[key(d)].append((date,d))
    for k,events in grouped.items():
        parts=[]
        for i,(name,block) in enumerate(groupby(sorted(events,key=lambda x:x[0]),lambda e:e[1]['team']),1):
            segment=list(block)
            rows=[r for _,r in segment]
            d=dict(rows[0],stint=i,source=' | '.join(dict.fromkeys(r['source'] for r in rows)))
            d.update({f:total(rows,f) for f in FIELDS})
            d['feed']='Протоколы'
            parts.append(d)
        # Exact GP/box reconciliation can prove that a set of games covers a season.
        if not any(not b[0]['partial'] for rank,b in choices[k]):
            submit(20,parts)
        elif any(not b[0]['partial'] and compatible(b,parts) for rank,b in choices[k]):
            for d in parts:d['partial']=0
            submit(65,parts)
        else:
            reject(k,'Протоколы','partial_not_added')


def additions():
    ahl=LOCAL/'NhlAhlPartial.csv'
    if ahl.exists():
        for x in csvrows(ahl,','):
            if x['review_fields']:continue
            assert x['reviewed_through']<='2026-04-05'
            d=row(x['id'],x['season'],x['league'],x['game_type'],x['clubs'],'АХЛ · 05.04.2026',x['source_url'],x,True)
            submit(30,[d])
    for path in [LOCAL/(f+'.csv') for f in ('InitialSeasons','RuSeasons','PricePlayoffs','SecondAhl',
                                             'HistoryExtra','RuSchool','RuBelarus','HistoryReviewExtra')]:
        if not path.exists():continue
        with path.open(encoding='utf-8-sig') as f:
            delimiter=';' if ';' in f.readline() else ','
        group=defaultdict(list)
        for x in csvrows(path,delimiter):
            partial=x.get('partial','0').lower() not in ('0','false','')
            if path.stem=='InitialSeasons' and (x['stage']!='REG' or partial):continue
            if x['id'] not in alias:continue
            if path.stem in ('HistoryExtra','HistoryReviewExtra'):
                who=identities[x['id']]
                assert x['identity']==who['birth'] and x['role']==who['position']
                assert not x['published'] or x['published']<'2026-08-01'
            # A roster count can include every backup dressing, without ice time.
            if goalie[alias[x['id']]] and 'championat.com' in x['source']:
                counts['keeper_roster_only']+=1
                continue
            if x.get('shotsAgainst'):x['shots']=x['shotsAgainst']
            if x.get('ga'):x['against']=x['ga']
            if path.stem=='RuBelarus' and x.get('pct'):
                assert 0<=float(x['pct'])<=100
                x['savePct']=float(x['pct'])/100
            feed=path.stem
            if path.stem=='SecondAhl' and x.get('observedLeague')=='AHL' and partial and 'ahl_team_stats_04052026' in x['source']:
                feed='АХЛ · 05.04.2026'
            d=row(x['id'],x['season'],x.get('observedLeague') or x['league'],x['stage'],x['team'],feed,x['source'],x,partial)
            if d:group[key(d)].append(d)
        for k,batch in group.items():
            if len({r['team'] for r in batch})!=len(batch):
                reject(k,path.stem,'ambiguous_clubs')
                continue
            submit(96 if path.stem in ('PricePlayoffs','HistoryExtra','HistoryReviewExtra') else 71,batch)


def save(name, cols, rows):
    with (LOCAL/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        out=csv.DictWriter(f,fieldnames=cols)
        out.writeheader()
        out.writerows(rows)


def run():
    global identities,alias,goalie
    LOCAL.mkdir(exist_ok=True)
    OUT.mkdir(exist_ok=True)
    identities={x['id']:x for x in stage('PlayerIdentity')}
    alias={}
    goalie={}
    def bind(pid,rid):
        if pid and pid not in HOLD:
            assert alias.setdefault(pid,rid)==rid,(pid,rid)
    for pid,x in identities.items():
        if pid in HOLD or x['rating_id'] in HOLD:continue
        rid=x['rating_id']
        assert rid not in HOLD and goalie.setdefault(rid,x['position']=='G')==(x['position']=='G')
        bind(pid,rid)
        bind(x.get('person_id'),rid)
    for x in csvrows(GAME/'VhlAudit.csv'):
        if x['khlId'] in alias:
            bind(x['id'],alias[x['khlId']])
    direct=old()
    games,draft=historic()
    north()
    additions()
    protocols(games)
    for x in draft:
        d=row(x['id'],x['season'],x['observedLeague'],'RS','','Драфтовый отчёт',x['source'],x,True)
        if d and not choices[key(d)]:submit(1,[d])
    result=[d for k in sorted(choices) if choices[k] for d in choose(k,choices[k])]
    assert len({tuple(d[f] for f in COLS[:6]) for d in result})==len(result)
    all_seasons={key(r)[:3] for r in result if r['stage']=='Весь сезон'}
    assert all(r['stage']=='Весь сезон' or key(r)[:3] not in all_seasons for r in result)
    assert all(d['rating_id'] not in HOLD and d['season']<=2025 and d['gp']>0 for d in result)
    for r in result:
        r['source']=' | '.join(dict.fromkeys(r['source'].split(' | ')))
    save('History',COLS,result)
    save('HistoryReview',COLS[:4]+['feed','reason'],audit)
    save('HistoryAliases',['id','rating_id'],[{'id':i,'rating_id':r} for i,r in sorted(alias.items())])
    per=defaultdict(set)
    full=defaultdict(set)
    for d in result:
        per[d['rating_id']].add(d['season'])
        if not d['partial']:full[d['rating_id']].add(d['season'])
    summary=[]
    cohorts={lg:[i for i,x in identities.items() if x['league']==lg] for lg in ['KHL','VHL','NHL']}
    if (LOCAL/'NhlScope.csv').exists():
        scope=list(csvrows(LOCAL/'NhlScope.csv',','))
        assert {r['id'] for r in scope}==set(cohorts['NHL'])
        cohorts['NHL_lineup']=[r['id'] for r in scope if r['scope']=='1' and r['status']!='dated_UFA']
        cohorts['NHL_plus_UFA']=[r['id'] for r in scope if r['scope']=='1']
    for lg,ids in cohorts.items():
        rids=[identities[i]['rating_id'] for i in ids]
        old1=sum(len(direct[i])==1 for i in ids)
        old2=sum(len(direct[i])>=2 for i in ids)
        if lg=='KHL':assert (old1,old2)==(321,76),(old1,old2)
        if lg=='VHL':assert old1+old2==0
        summary.append(dict(league=lg,registry=len(ids),before1=old1,before2plus=old2,
                            after1=sum(len(per[r])==1 for r in rids),after2plus=sum(len(per[r])>=2 for r in rids),
                            completeStage=sum(bool(full[r]) for r in rids),partialOnly=sum(bool(per[r]) and not full[r] for r in rids),
                            noHistory=sum(not per[r] for r in rids)))
    save('HistoryCoverage',list(summary[0]),summary)
    detail=[]
    for i,x in identities.items():
        rid=x['rating_id']
        detail.append(dict(id=i,rating_id=rid,league=x['league'],name=x['name'],before=len(direct[i]),
                          after=len(per[rid]),completeStageYears=len(full[rid]),years='|'.join(map(str,sorted(per[rid]))),
                          status='identity_hold' if rid in HOLD else 'available' if full[rid] else
                                 'partial_only' if per[rid] else 'no_accepted_games'))
    save('HistoryPlayers',list(detail[0]),detail)
    # The host gets a local numeric table. URLs and private identity checks stay in research.
    lines=['G51/1']
    for i,r in sorted(alias.items()):
        if i!=r:lines.append('@\t'+i+'\t'+r)
    for d in result:
        values=['' if d.get(k) is None else str(d[k]) for k in COLS[:-1]]
        assert not any(set(v)&set('\t\n\r') for v in values)
        lines.append('\t'.join(values))
    payload=('\n'.join(lines)+'\n').encode()
    binary=gzip.compress(payload,compresslevel=9,mtime=0)
    assert gzip.decompress(binary)==payload
    (OUT/'History51.gz').write_bytes(binary)
    print(summary)
    print(len(result),'stints',len({x['rating_id'] for x in result}),'identities',Counter(x['stage'] for x in result),counts)
    print('SHA256',hashlib.sha256(binary).hexdigest())


if __name__=='__main__':
    run()
