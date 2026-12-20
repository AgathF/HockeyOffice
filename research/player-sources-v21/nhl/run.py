"""NHL observations for PlayerSources 2.1, read-only on prior archives."""
import csv, json, statistics, math, hashlib, argparse
from collections import Counter, defaultdict
from pathlib import Path
from urllib.request import urlopen
from urllib.parse import quote

here=Path(__file__).resolve().parents[1]
root=here.parents[2]
v=root/'Research-PlayerSources-v2/research/player-sources-v2/local'
a=root/'Research-NHL-v3/research/nhl/local'
p4=root/'Research-PlayerSkills-v4/research/skills4/local/stage4'
out=here/'local/nhl'
out.mkdir(parents=True,exist_ok=True)
def js(name,folder=v/'tables'):
    with (folder/(name+'.jsonl')).open(encoding='utf-8-sig') as f:
        for x in f: yield json.loads(x)
def csv_rows(path,sep=','):
    with path.open(encoding='utf-8-sig',newline='') as f:
        yield from csv.DictReader(f,delimiter=sep)
def write(name,data):
    dest=out/(name+'.jsonl')
    with dest.with_suffix('.tmp').open('w',encoding='utf8',newline='\n') as f:
        for x in data: f.write(json.dumps(x,ensure_ascii=False,allow_nan=False)+'\n')
    dest.with_suffix('.tmp').replace(dest)
    print(name,len(data))
def verify(path,h):
    assert hashlib.sha256(path.read_bytes()).hexdigest()==h,path
people={k[3:]:x for x in js('Start') for k in x['aliases'].split('|') if k.startswith('nhl')}
assert len(people)==sum(k.startswith('nhl') for x in js('Start') for k in x['aliases'].split('|'))
registry={x['source_id']:x for x in js('Registry')}
sources={}
facts=[]
review=[]
def source(key,name,url,provider,version,seasons,units,fields,skills,note,status='добавлен',license='Открытая лицензия на материалы не подтверждена',identity='Полное имя, NHL ID, амплуа и клуб сезона'):
    sources[key]=dict(source_id=key,name=name,url=url,provider=provider,version=version,seasons=seasons,units=units,fields=fields,
                      skills=skills,note=note,status=status,license=license,identity=identity,
                      rights='Для локального исследования. В Git только метод, ссылки и агрегаты. Перепубликация данных и применение в игре не разрешены автоматически.',league='NHL')
def old(key,skills,fields,units,note):
    r=registry[key]
    source(key,r['name'],r['url'],r['provider'],r['version'],'2025/26',units,fields,skills,note,'уже применён',r['license'],'NHL ID, протокол и клуб')
def emit(pid,key,team,skill,season,stage,metric,value,unit,n,kind,loc,note,novelty,confidence='low',url=None,event_id=None,league_code='NHL',**extra):
    src=sources[key]
    rid=people[pid]['rating_id']
    assert (people[pid]['position']=='G')==skill.startswith('g_')
    facts.append(dict(rating_id=rid,skill=skill,source_id=key,observed_league=league_code,club=team,season=season,stage=stage,
                      date=None,game=None,metric=metric,value=value,unit=unit,denominator=n,kind=kind,url=url or src['url'],source_row=str(loc),
                      identity=src['identity'],confidence=confidence,novelty=novelty,note=note,
                      event_id=event_id or f'{key}:{rid}:{season}:{team}:{stage}:{metric}',**extra))

def stints():
    table=a/'stage3/NHLClubStints.json'
    verify(table,'b672bdcd46ab1a0a873992246fb59d0c2830ebe531a7ad946bd16fdccbeabfd6')
    idx=json.loads((a/'stage3/index.json').read_text(encoding='utf8'))
    names=[k for k,_ in next(x for x in idx if x['name']=='NHLClubStints')['fields']]
    result={}
    for values in json.loads(table.read_text(encoding='utf8')):
        r=dict(zip(names,values,strict=True))
        if r['game_type'] not in (2,3) or r['league']!='NHL' or r['role']!='G':continue
        k=(str(r['nhl_id']),r['season']//10000,r['club'],'REG' if r['game_type']==2 else 'PO')
        assert k not in result,k
        result[k]=r
    return result

mp1='blairjdaniel/NHL_points_projection'
rev1='deb3d09f38631a9890eb2bfc7929186d57333924'
mp2='Reben80/Data110-21843--fall25'
rev2='6a9977e2afcfaa035f89748769950816e76ea224'
mpfile='dataset/NHL goalies 24-25 season.csv'
blobs={2021:'444444daff68d5ec39e03b44d52a2cc81a543dbb',2022:'179811b36b733d6bc3935bad278de47744231cda',
       2023:'b92c7a54a02ab3f1f4117c61c39c542257792b83',2024:'ac0605204a5889e148ac40bfeee4bbb2f3bdcc59',2025:'251b6f7b246863096c00e32abd9e7f32caa24b88'}
def getseason(y,fetch):
    if y==2025: p=v/'nhl/g25.csv'
    else:
        repo,rev,path=(mp1,rev1,f'files/goalies/goalies_{y}.csv') if y<2024 else (mp2,rev2,mpfile)
        p=out/(f'mp{y}.csv' if y<2024 else 'mp2024final.csv')
        if fetch and not p.exists():
            with urlopen(f'https://raw.githubusercontent.com/{repo}/{rev}/{quote(path)}',timeout=40) as res: raw=res.read()
            assert hashlib.sha1(b'blob '+str(len(raw)).encode()+b'\0'+raw).hexdigest()==blobs[y]
            p.write_bytes(raw)
    raw=p.read_bytes()
    assert hashlib.sha1(b'blob '+str(len(raw)).encode()+b'\0'+raw).hexdigest()==blobs[y]
    return p

def money(st,fetch):
    license='Некоммерческий анализ с указанием MoneyPuck.com. Для иного использования нужен запрос. https://moneypuck.com/data.htm'
    skills='g_rebound_control g_puck_freeze'
    fields='rebounds, xRebounds, freeze, xFreeze, highDangerShots, highDangerGoals, highDangerxGoals, ongoal, icetime, situation'
    note='Зеркало PS-N3. Не независимый поставщик. В сводке только ситуации, all используется отдельно для сверки.'
    u1=f'https://github.com/{mp1}/blob/{rev1}/files/goalies/'
    u2=f'https://github.com/{mp2}/blob/{rev2}/{quote(mpfile)}'
    source('PS-V21-N01','MoneyPuck · архив blairjdaniel',u1+'goalies_2023.csv','MoneyPuck.com',rev1,'2021/22–2023/24','события, с',fields,skills,note,license=license,identity='NHL ID, амплуа G, клуб, игры, секунды, броски и голы')
    source('PS-V21-N02','MoneyPuck · Reben80',u2,'MoneyPuck.com',rev2,'2024/25','события, с',fields,skills,note,license=license,identity='NHL ID, амплуа G, клуб, игры, секунды, броски и голы')
    source('PS-V21-N03','MoneyPuck · неполный 2024/25',u1+'goalies_2024.csv','MoneyPuck.com',rev1,'2024/25','игры','games_played',skills,'Игры не совпали с окончанием сезона, например 49 вместо 61 у Шестёркина. Заменён N02.','отклонён',license,'Проверка GP по ID')
    old('PS-N10',skills,fields,'события, с',note)
    dataset=[]
    for y in range(2021,2026):
        key='PS-V21-N01' if y<2024 else 'PS-V21-N02' if y==2024 else 'PS-N10'
        url=u1+f'goalies_{y}.csv' if y<2024 else sources[key]['url']
        groups=defaultdict(dict)
        for i,x in enumerate(csv_rows(getseason(y,fetch)),2):
            assert int(x['season'])==y and x['position']=='G'
            p=x['playerId']
            if p not in people:continue
            k=x['situation']
            assert k not in groups[p]
            groups[p][k]=(i,x)
        for p,g in groups.items():
            assert set(g)=={'5on5','4on5','5on4','all','other'}
            i,r=g['all'];team=r['team'];s=st.get((p,y,team,'REG'))
            mismatches=[k for k,c in [('games_played','gp'),('icetime','toi_seconds'),('ongoal','shots_against'),('goals','goals_against')] if not s or float(r[k])!=s[c]]
            if mismatches or not float(r['ongoal']):
                review.append(dict(rating_id=people[p]['rating_id'],source_id=key,season=y,club=team,url=f'{url}#L{i}',reason='Несовпадение или пустой матчевый итог: '+','.join(mismatches),
                                   source_row=str(i),nhl_id=p))
                continue
            for sit,(j,x) in g.items():
                assert x['team']==team and x['games_played']==r['games_played']
                n=int(float(x['ongoal']))
                if not n:continue
                for m,skill in [('rebounds','g_rebound_control'),('freeze','g_puck_freeze')]:
                    obs=int(float(x[m])); ex=float(x['x'+m.title()])
                    assert obs>=0 and ex>=0
                    if sit=='all':
                        dataset.append(dict(nhl_id=p,club=team,season=y,metric=m,n=n,obs=obs,expected=ex,url=f'{url}#L{j}'))
                        continue
                    emit(p,key,team,skill,y,'REG',m+'_'+sit,obs,'events',n,'proxy',j,
                         f'{sit}, {int(float(x["icetime"]))} с. Ожидание {ex}. Высокая опасность: {x["highDangerShots"]} попыток, {x["highDangerGoals"]} голов, {x["highDangerxGoals"]} xG. Знаменатель — броски в створ, не все попытки.',
                         'new' if y<2025 else 'derived','medium' if n>=200 else 'low',f'{url}#L{j}',
                         situation=sit,expected=ex,seconds=int(float(x['icetime'])),high_danger_attempts=int(float(x['highDangerShots'])),
                         high_danger_goals=int(float(x['highDangerGoals'])),high_danger_xg=float(x['highDangerxGoals']))
    write('totals',dataset)
    # Forecast a player's rate above the cohort, not a game attribute. Fixed before the final season.
    checks=[]
    for m in ['rebounds','freeze']:
        splits={y:[x for x in dataset if x['season']==y and x['metric']==m] for y in range(2021,2026)}
        def rate(xs,k):return sum(x[k] for x in xs)/sum(x['n'] for x in xs)
        baselines={y:rate(xs,'obs')-rate(xs,'expected') for y,xs in splits.items()}
        prior=defaultdict(list)
        for y in (2023,2024):
            for x in splits[y]:prior[x['nhl_id']].append(x)
        pairs=[]
        for x in splits[2025]:
            xs=prior[x['nhl_id']];n=sum(i['n'] for i in xs)
            if n<500 or x['n']<500:continue
            pred=sum(i['obs']-i['expected']-i['n']*baselines[i['season']] for i in xs)/(n+1000)
            target=(x['obs']-x['expected'])/x['n']-baselines[2025]
            pairs.append((pred,target))
        checks.append(dict(metric=m,players=len(pairs),corr=round(statistics.correlation(*zip(*pairs)),4),
                           reference_mae_100=round(statistics.mean(100*abs(t) for _,t in pairs),4),
                           model_mae_100=round(statistics.mean(100*abs(t-p) for p,t in pairs),4)))
    write('holdout',checks)
    print(checks)
    recommendations(dataset)

def recommendations(dataset):
    # A sensitivity scenario only. This gate was not tested as a game skill.
    residuals=defaultdict(dict)
    for year in (2023,2024,2025):
        rows=[x for x in dataset if x['season']==year and x['metric']=='freeze']
        mean=sum(x['obs']-x['expected'] for x in rows)/sum(x['n'] for x in rows)
        for x in rows:
            residuals[x['nhl_id']][year]=(x['obs']-x['expected']-mean*x['n'],x)
    decisions=[]
    for pid,ys in residuals.items():
        if not all(y in ys and ys[y][1]['n']>=500 for y in (2023,2024,2025)):continue
        n=ys[2023][1]['n']+ys[2024][1]['n']
        pred=100*(ys[2023][0]+ys[2024][0])/(1000+n)
        clear=abs(pred)>=1 and ys[2023][0]*ys[2024][0]>0
        actual=100*ys[2025][0]/ys[2025][1]['n']
        same=pred*actual>0
        shift=(1 if pred>0 else -1) if clear and same else 0
        decisions.append(dict(rating_id=people[pid]['rating_id'],skill='g_puck_freeze',delta=shift,value=round(pred,4),
            unit='excess_freezes_per_100_sog',denominator=n,source_id='PS-V21-N02',
            note=f'PS-V21-N01, N02. Избыток фиксаций относительно xFreeze и выборки 2023–25, сжатие N/(N+1000). Подтверждение PS-N10: {actual:+.2f} на 100 за 2025/26. Только гипотеза о стиле.',
            url=ys[2024][1]['url'],url23=ys[2023][1]['url'],url25=ys[2025][1]['url'],
            test_value=round(actual,4),test_n=ys[2025][1]['n'],gate=int(clear),sign_match=int(same)))
    write('recommendations',decisions)
    print('pre-gate',sum(x['gate'] for x in decisions),'confirmed',sum(abs(x['delta']) for x in decisions))

def sequences():
    """Spatial labels condition on the action. Never treat a missing block or attempt as failure."""
    key='PS-N7'
    old(key,'shot_block off_puck g_rebound_control','eventId, xCoord/yCoord, homeTeamDefendingSide, goalieInNetId, blockingPlayerId, shootingPlayerId, timeInPeriod',
        'ft, s, events','Архив NHL-v3, сезон 2025/26. Пространственная разметка действий. Нет траектории шайбы и игроков.')
    folder=a/'NHL-Opening-v3/raw/v2/skills'
    verify(folder/'box25.csv','af23fcd0a5557443fc12b2a4b564e01d0785f83be2c4dac4cda5704db4d52564')
    verify(folder/'pbp25.csv','ebdfa0ea9f2f01bfca93ed113fb6ab480610ca2fbbcb672deb4c07242655c206')
    box={(x['gameid'],x['playerId']):x for x in csv_rows(folder/'box25.csv') if x['playerId'] and x['seasonIdx'] in ('2','3')}
    pairs={(x['game'],x['event']):x for x in js('NHLShotPairs')}
    needed={x['first_row'] for x in pairs.values()}
    prev={}
    audit=Counter()
    observed=set()
    by=defaultdict(list)
    def pid(x,k):
        v=x['details.'+k+'Id']
        return str(int(float(v))) if v else None
    def add(p,skill,metric,value,opp,first=None):
        if p not in people or (game,p) not in box:return
        b=box[game,p]
        assert b['gameDate']==date and b['abbrev']!=opp
        actor='G' if b['position']=='G' else 'S'
        if actor!=('G' if skill.startswith('g_') else 'S'):return
        team=b['abbrev']
        sec,rem=map(int,b['toi'].split(':'))
        by[p,skill,team,stage,metric].append((i,int(value),game,ev,date,opp,first,shooter,other,first_shooter if first else None,
                                             60*sec+rem,dx,dy,x['timeInPeriod'],int(x['periodDescriptor.number'])))
    for i,x in enumerate(csv_rows(folder/'pbp25.csv'),2):
        game=x['gameid'];ev=x['eventId'];date=x['gameDate']
        if x['seasonIdx'] not in ('2','3') or x['periodDescriptor.periodType']=='SO':continue
        assert '2025-09-01'<=date<'2026-07-01' and x['idx_season']=='20252026'
        stage='REG' if x['seasonIdx']=='2' else 'PO'
        t=x['typeDescKey']
        if i in needed:
            assert t=='shot-on-goal'
            prev[i]=x
        if t!='blocked-shot' and (game,ev) not in pairs: continue
        assert (game,ev) not in observed
        observed.add((game,ev))
        if not x['details.xCoord'] or not x['details.yCoord'] or x['homeTeamDefendingSide'] not in ('left','right'):
            audit['missing_xy_side']+=1
            continue
        px=float(x['details.xCoord']);py=float(x['details.yCoord'])
        if abs(px)>100 or abs(py)>42.5:
            audit['outside']+=1
            continue
        shooter=pid(x,'scoringPlayer' if t=='goal' else 'shootingPlayer')
        other=pid(x,'blockingPlayer' if t=='blocked-shot' else 'goalieInNet')
        if (game,other) not in box or (game,shooter) not in box:
            audit['no_id_in_box']+=1
            continue
        att=box[game,shooter]['abbrev'];defn=box[game,other]['abbrev']
        if att==defn or (t=='blocked-shot' and x['details.reason']!='blocked'):
            audit['same_club_or_other_reason']+=1
            continue
        sign=1 if (x['homeTeamDefendingSide']=='right')==(box[game,other]['teamloc']=='home') else -1
        dx,dy=89-sign*px,sign*py
        if dx<0 or dx>64:
            audit['not_defensive_zone']+=1
            continue
        if t=='blocked-shot':
            audit['blocks']+=1
            add(other,'shot_block','inner_blocks',dx<=25 and abs(dy)<=15,att)
            continue
        prior=pairs[game,ev]
        assert prior['row']==i and prior['goalie']=='nhl'+other and prior['shooter']=='nhl'+shooter
        fst=prev[prior['first_row']]
        assert fst['gameid']==game and fst['eventId']==prior['first_event'] and 1<=prior['sec']<=3
        first_shooter=pid(fst,'shootingPlayer')
        assert box[game,first_shooter]['abbrev']==att
        fx=89-sign*float(fst['details.xCoord']);fy=sign*float(fst['details.yCoord'])
        if not 0<=fx<=64 or abs(fy)>42.5:
            audit['first_outside']+=1
            continue
        origin='near' if math.hypot(fx,fy)<=25 else 'far'
        central=dx<=25 and abs(dy)<=15
        audit['repeats']+=1
        add(other,'g_rebound_control','central_followups_after_'+origin,central,att,prior['first_row'])
        if shooter!=first_shooter:
            audit['different_shooter']+=1
            add(shooter,'off_puck','central_teammate_followups',central,defn,prior['first_row'])
    details=[]
    for (p,skill,team,stage,metric),seq in sorted(by.items()):
        n=len(seq);in_center=sum(x[1] for x in seq)
        k=f'N7:{p}:{team}:{stage}:{metric}'
        url=f'https://github.com/justinjjlee/NHL-Analytics/blob/{registry[key]["version"]}/latest/play/2025_playbyplay.csv#L{seq[0][0]}'
        for i,v0,g,e,date,opp,first,s,o,prior_id,toi,depth,lateral,clock,period in seq:
            details.append(dict(event_id=k,rating_id=people[p]['rating_id'],club=team,stage=stage,metric=metric,game=g,date=date,event=e,
                                opponent=opp,row=i,first_row=first,central=v0,shooter=s,blocker_or_keeper=o,first_shooter=prior_id,game_toi_s=toi,
                                depth_ft=depth,lateral_ft=lateral,clock=clock,period=period))
        note={'shot_block':'Блоки в прямоугольнике 25×30 футов перед воротами среди локализованных блоков. Точка блока, не броска.',
              'g_rebound_control':'Повторные попытки из центра среди повторов через 1–3 с. Ближний/дальний исходный бросок по порогу 25 футов. Направление движения шайбы неизвестно.',
              'off_puck':'Попытки из центра среди добиваний после броска партнёра. Не показаны передачи и путь к позиции.'}[skill]
        emit(p,key,team,skill,2025,stage,metric,in_center,'events',n,'direct' if skill=='shot_block' else 'proxy',
             '|'.join(str(x[0]) for x in seq),note,'derived','medium' if skill=='shot_block' and n>=20 else 'low',url,k)
    write('event_ledger',details)
    print('NHL geometry',audit)

def reports(st):
    nhl='https://www.nhl.com/news/'
    articles=[
      ('N04','NHLPA · опрос игроков','https://www.nhlpa.com/player-poll/player-poll-2025-26/','NHLPA','2025/26, до 17.04.2026','Место в перечне, без процентов. Клуб по протоколам сезона.'),
      ('N05','Seattle · ручная разметка действий Даккорда','https://soundofhockey.com/2024/01/15/more-on-joey-daccord-seattles-playmaking-goaltender/amp/','Sound of Hockey','2024-01-15','Субъективное сравнение с альтернативным вратарём.'),
      ('N06','Carolina · выход из зоны с Андерсеном',nhl+'puck-handling-skills-for-andersen-a-huge-asset-for-hurricanes','NHL.com, игроки и тренер CAR','2026-05-17','Не дублирует данные опроса N04. Учитываются лишь комментарии о технике.'),
      ('N07','Unmasked · обращение с шайбой',nhl+'unmasked-goalie-puck-handling-skills-can-provide-big-boost','Kevin Woodley / NHL.com','2026-03-13','Интервью и самооценки.'),
      ('N08','FLA–CAR · вратари',nhl+'sergei-bobrovsky-frederik-andersen-goalie-matchup-2025-eastern-conference-final','Kevin Woodley / NHL.com','2025-05','Попытки TOR выделены отдельно.'),
      ('N09','EDM–DAL · вратари',nhl+'oilers-skinner-stars-oettinger-goalie-matchup-2025-western-conference-final','Kevin Woodley / NHL.com','2025-05','Отбор по голам. Выводы только о технике.'),
      ('N10','MTL–CAR · вратари',nhl+'jakub-dobes-frederik-andersen-goalie-matchup-eastern-conference-final','Kevin Woodley / NHL.com','2026-05-20','Частичные выходы включены в определение автора.'),
      ('N11','VGK–COL · вратари',nhl+'carter-hart-scott-wedgewood-goalie-matchup-western-conference-final','Kevin Woodley / NHL.com','2026-05-17','Зона броска не устанавливает, чем отбита шайба.'),
      ('N12','VGK–CAR · вратари',nhl+'topic/playoffs/carter-hart-frederik-andersen-goalie-matchup-stanley-cup-final','Kevin Woodley / NHL.com','2026-05-31','Только новые серии. Ранние раунды N10 и N11 не пересчитаны.')]
    manual=out/'manual.tsv'
    verify(manual,'3ea6c6b575fe1a6379dea853af5a9a647c5775909750f93b079b2381e2ca55a9')
    entries=list(csv_rows(manual,'\t'))
    for code,name,url,who,version,note in articles:
        ls=[x for x in entries if x['source_id']==code]
        def vals(k):return ' '.join(sorted({x[k] for x in ls}))
        y=int(ls[0]['season'])
        source('PS-V21-'+code,name,url,who,version,f'{y}/{str(y+1)[-2:]}',vals('unit'),vals('metric'),vals('skill'),note)
    scope={x['nhl_id']:x['name_en'] for x in js('NhlScope',p4)}
    for i,x in enumerate(entries,2):
        p=x['player_id'];y=int(x['season']);t=x['club'];stage=x['stage']
        assert scope[p]==x['name'] and (p,y,t,stage) in st,(p,y,t,stage)
        n=int(x['denominator']) if x['denominator'] else None
        val=x['value'] if x['unit']=='qualitative' else int(x['value'])
        emit(p,'PS-V21-'+x['source_id'],t,x['skill'],y,stage,x['metric'],val,x['unit'],n,x['kind'],x['locator'],x['note'],'new')
    for num,name,url,version,note in [
        (13,'Hockey Graphs','https://hockey-graphs.com/2015/11/10/how-can-we-measure-a-goalies-rebound-control-examining-pekka-rinne-and-james-reimer/','2015-11-10','Фиксация и повторная попытка оцениваются отдельно. Событие после сэйва не показывает траекторию.'),
        (14,'Puck++','https://puckplusplus.com/2013/07/20/examining-rebound-control/','2013-07-20','Трёхсекундное окно, зависимость от защитников и соперников.')]:
        source('PS-V21-N'+str(num),name,url,name,version,'Вне расчёта','с','время, последовательность, исход','g_rebound_control g_puck_freeze',note,'только метод',identity='Без индивидуальных данных')

def skaters():
    path=out/'skaters.tsv'
    verify(path,'0c9459dff4371e5782bb49cd439d7c96280f9dcb393c6c0d49507df3c7089c26')
    articles=[
      ('N15','NHL Central Scouting · полевые','https://media.nhl.com/site/vasset/public/attachments/2025/01/18557/2025%20NHL%20Draft%20Prospect%20Profiles.pdf','NHL Central Scouting','2025-01','Связано с PS-W22. Зимний отчёт, только оценки полевых. Статистика драфта из v4 не учитывалась повторно.'),
      ('N16','Seattle · Оттавайнен','https://www.nhl.com/fi/news/ville-ottavainen-paasee-debytoimaan-pikatahdilla','NHL.com/fi, Dan Bylsma','2025-04-15','Финское интервью до дебюта. Отзыв за период в фарме, не наблюдение НХЛ.'),
      ('N17','Nashville · О’Хара','https://www.nhl.com/predators/news/topic/preds-prospects/preds-prospect-o-hara-gaining-confidence-during-first-professional-season-2025-12-20','Nashville Predators','2025-12-20','Самооценка после 20 матчей в АХЛ. Нельзя восстановить максимум или ускорение.'),
      ('N18','Calgary · Стрёмгрен','https://www.nhl.com/flames/news/stromgren-gets-nod-for-nhl-debut','Calgary Flames','2026-01-07','Задача от тренера, до дебюта. Не измерение.'),
      ('N19','Hockey Canada · Йегер','https://www.hockeycanada.ca/en-ca/news/yager-to-captain-team-canada-2025-wjc','Hockey Canada','2024-12-19','Назначение капитаном не устанавливает силу лидерства.')]
    ls=list(csv_rows(path,'\t'))
    scope={x['nhl_id']:x['name_en'] for x in js('NhlScope',p4)}
    draft={x['nhl_id']:x for x in csv_rows(a/'NHL-Opening-v3/exports/csv/Draft.csv',';')}
    for code,name,url,who,version,note in articles:
        selected=[x for x in ls if x['source_id']==code]
        def vals(k):return ' '.join(sorted({x[k] for x in selected}))
        y=int(selected[0]['season']);key='PS-V21-'+code
        rule='Имя, NHL ID и драфт' if code in ('N15','N19') else 'Имя, NHL ID и клубная система'
        source(key,name,url,who,version,f'{y}/{str(y+1)[-2:]}','описание',vals('metric'),vals('skill'),note,identity=rule)
        sources[key]['league']=vals('league')
        for x in selected:
            p=x['player_id']
            assert scope[p]==x['name'] and people[p]['position']!='G'
            if code in ('N15','N19'):
                info=draft[p]
                assert info['first_name']+' '+info['last_name']==scope[p] and info['year']==('2025' if code=='N15' else '2023')
            else:
                assert people[p]['club']=={'N16':'SEA','N17':'NSH','N18':'CGY'}[code]
            emit(p,key,x['club'],x['skill'],y,x['stage'],x['metric'],x['value'],'qualitative',None,x['kind'],x['locator'],note,'new',league_code=x['league'])

def run(fetch=False):
    st=stints()
    money(st,fetch)
    reports(st)
    skaters()
    sequences()
    assert len({x['event_id'] for x in facts})==len(facts)==4483
    assert all(0<=x['value']<=x['denominator'] for x in facts if x['denominator'] is not None)
    assert len(sources)==21 and len(review)==88
    write('sources',list(sources.values()))
    write('facts',facts)
    write('review',review)
    base={x['rating_id']:x for x in js('Players')}
    for k in ('NHL','KHL','VHL'):
        ls=[x for x in facts if base[x['rating_id']]['league']==k and x['kind']!='context']
        ids={x['rating_id'] for x in ls}
        e={(x['rating_id'],x['skill']) for x in ls if x['skill'] in base[x['rating_id']]['missing_keys'].split('|')}
        print(k,'people',len(ids),'no previous obs',sum(not base[p]['usable'] for p in ids),'new E',len(e),'facts',Counter(x['kind'] for x in ls))

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--fetch',action='store_true',help='Obtain missing, pinned MoneyPuck archive years')
    run(parser.parse_args().fetch)
