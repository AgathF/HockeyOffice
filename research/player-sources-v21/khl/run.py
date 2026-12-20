"""PlayerSources 2.1: KHL game event links. Run with -B and use --fetch only when G11 is missing."""
from pathlib import Path
from collections import defaultdict, Counter
import csv, io, re, json, hashlib, sys, urllib.request

here=Path(__file__).resolve().parents[1]
local=here/'local/khl'
local.mkdir(exist_ok=True,parents=True)
base=here.parents[2]/'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
rev='af5dd47c1d8d698e2f1ac057f796922443495829'
remote='MasterDEH/khl-predictor'
path='data/processed/play_by_play.csv'
link=f'https://github.com/{remote}/blob/{rev}/{path}'
digest='d8b26c8ebc9c7ae1ff555889b94d0dd07f4c1ea1e06271389276b9407e6649ec'
def read(table):
    with (base/(table+'.jsonl')).open(encoding='utf-8-sig') as f:
        for x in f:
            yield json.loads(x)
def save(file,rows):
    target=local/file
    with target.with_suffix('.tmp').open('w',encoding='utf-8',newline='\n') as f:
        for x in rows:
            f.write(json.dumps(x,ensure_ascii=False,allow_nan=False)+'\n')
    target.with_suffix('.tmp').replace(target)
def tape():
    p=local/'g11.csv'
    if not p.exists() and '--fetch' in sys.argv:
        with urllib.request.urlopen(f'https://raw.githubusercontent.com/{remote}/{rev}/{path}',timeout=120) as stream:
            # GitHub line numbers include embedded newlines within quoted records.
            body=b''.join(line.rstrip(b'\r\n')+b'\n' for i,line in enumerate(stream,1) if i>=16957)
        assert hashlib.sha256(body).hexdigest()==digest
        p.write_bytes(body)
    body=p.read_text(encoding='utf8')
    assert hashlib.sha256(body.encode()).hexdigest()==digest
    assert hashlib.sha256('\n'.join(body.split('\n')[:48]).encode()).hexdigest()=='fcd93625b13d4c0c3ee6c51acf1944bdbda668800cd95317c9ada651215989ce'
    reader=csv.reader(io.StringIO(body))
    seen=set()
    while True:
        line=16957+reader.line_num
        row=next(reader,None)
        if row is None:break
        assert len(row)==12
        gid,year,last,st,stage,seq,seconds,period,typ,minute,score,comment=row
        game=games[gid]
        assert int(year[:4])==game['season']==int(last)-1 and st in ('323','370') and stage=='regular'
        assert (gid,seq) not in seen and game['date']<'2026-08-01'
        seen.add((gid,seq))
        yield line,gid,int(seq),period,typ,minute,comment
    assert len(seen)==71794 and {g for g,_ in seen}==games.keys()
def norm(s):return ' '.join(s.lower().replace('ё','е').split())
def club(s):return 'Куньлунь Ред Стар' if s=='Куньлунь РС' else s
def valid(p):
    return p and p['khl_id'] in ids and p['rating_id'] in (None,ids[p['khl_id']])
def note_hold(line,gid,why,subject):
    review.append(dict(source_id='PS-G11',source_row=str(line),game=games[gid]['game'],reason=why,subject=subject,url=link+'#L'+str(line)))
def person(gid,team,no,name,goalie):
    matches=[p for p in rosters[gid] if p['number']==int(no) and p['club']==team and norm(p['name'])==norm(name)
             and (p['role']=='goaltender')==goalie]
    return matches[0] if len(matches)==1 else None
def emit(line,gid,seq,p,skill,metric,value,what,action,*,quality='medium',novelty='new',kind='direct',unit='binary',den=None):
    g=games[gid]
    rid=ids[p['khl_id']]
    assert (rid,skill) in grades
    parent=f'G11:{g["game"]}:{seq}'
    key=rid,skill,parent
    assert key not in unique
    unique.add(key)
    facts.append(dict(rating_id=rid,skill=skill,source_id='PS-G11',observed_league='KHL',club=p['club'],season=g['season'],
        stage='REG',date=g['date'],game=g['game'],metric=metric,value=value,unit=unit,denominator=den,
        kind=kind,url=link+'#L'+str(line),source_row=str(line),identity=what+' / G01 #'+str(p['row'])+' / KHL '+p['khl_id'],
        confidence=quality,novelty=novelty,note=action,event_id=parent,opponent=next(x for x in teams[gid] if x!=p['club']),
        seconds_played=p['seconds'],protocol='https://text.khl.ru/clubs/'+g['game']+'.html'))
bullet_pattern=re.compile(r'Послематчевый буллит\. Выполнил (\d+)\.(.+?) \(([^)]+)\)\. В воротах (\d+)\.(.+?) \(([^)]+)\)\. (Гол|Вратарь|Мимо)\.')
def series_check(gid,a):
    # Play-by-play indices run backwards. The opening series shortened in September 2025.
    length=5 if games[gid]['season']==2024 else 3
    attempts=Counter()
    goals=Counter()
    end=[]
    for i,(_,_,_,sc,gc,outcome,_,_) in enumerate(reversed(a),1):
        assert {sc,gc}==teams[gid]
        attempts[sc]+=1
        goals[sc]+=int(outcome=='Гол')
        if abs(attempts[sc]-attempts[gc])>1:return False
        if i<=length*2:
            decided=goals[sc]>goals[gc]+length-attempts[gc] or goals[gc]>goals[sc]+length-attempts[sc]
        else:
            decided=attempts[gc]==attempts[sc] and goals[sc]!=goals[gc]
        if decided:end.append(i)
    return end==[len(a)] and max(goals,key=goals.get)==winners[gid]
def shootout(gid,a):
    if not series_check(gid,a):
        for line,*_ in a:note_hold(line,gid,'series_inconsistent',gid)
        return
    for line,seq,period,sc,gc,result,shooter,goalie in a:
        assert period=='5.0'
        for p,is_goalie,other in [(shooter,False,goalie),(goalie,True,shooter)]:
            if not valid(p):
                note_hold(line,gid,'no_identity' if p else 'roster_mismatch',p['name'] if p else ('goalie' if is_goalie else 'shooter'))
                continue
            if is_goalie and result=='Мимо':continue
            rid=ids[p['khl_id']]
            skill='g_shootout' if is_goalie else 'shootout'
            key=(line,rid,skill)
            if key in prior:
                matched.add(key)
                continue
            metric='shootout_save_on_target' if is_goalie else 'shootout_goal'
            val=int(result==('Вратарь' if is_goalie else 'Гол'))
            opponent=other['khl_id'] if other else '?'
            # Aggregate SO rates may already include these events. Expose a disaggregation only.
            reused=bool(grades[rid,skill]['features'] in ('so','g_so') or rid in career_so)
            why='Возможное пересечение с итогом v5.1 или карьеры.' if reused else 'Одиночная попытка.'
            emit(line,gid,seq,p,skill,metric,val,'ФИО, номер, роль, клуб, состав',f'Серия. {result}. Оппонент KHL {opponent}. {why}',
                 quality='high',novelty='derived' if reused else 'new',den=1)
games={x['game_id']:x for x in read('GamesKHL')}
ids={x['khl_id']:x['rating_id'] for x in read('IdentityKHL') if x['confirmed']}
ids.update({x['khl_id']:x['rating_id'] for x in read('IdentityReview') if x['decision']=='confirmed'})
grades={(x['rating_id'],x['skill']):x for x in read('Baseline')}
winners={x['game_id']:x['club'] for x in read('EventRows') if x['situation']=='SO'}
prior={(x['row'],x['rating_id'],x['skill']) for x in read('EventFacts') if x['source']=='G11'}
career_so={x['rating_id'] for x in read('PreviousFacts') if x['metric']=='shootoutAttempts' and x['observed_league']=='KHL'}
rosters=defaultdict(list)
for p in read('StatsKHL'):rosters[p['game_id']].append(p)
teams={gid:{p['club'] for p in r} for gid,r in rosters.items()}
assert all(len(x)==2 for x in teams.values())
bullets=defaultdict(list)
facts,review,infos=[],[],[]
unique,matched=set(),set()
for line,gid,seq,period,typ,minute,comment in tape():
    if typ=='bullet':
        sn,sh,sc,gn,go,gc,result=bullet_pattern.fullmatch(comment).groups()
        sc,gc=club(sc),club(gc)
        bullets[gid].append((line,seq,period,sc,gc,result,person(gid,sc,sn,sh,False),person(gid,gc,gn,go,True)))
    if typ=='info' and period in ('1.0','2.0','3.0','4.0'):
        infos.append((line,gid,seq,period,minute,comment))
assert len(bullets)==158 and winners.keys()==bullets.keys()
for gid,a in bullets.items():shootout(gid,a)
assert matched==prior and len(matched)==7
print('G11 SO',Counter((f['skill'],f['novelty']) for f in facts),len(infos),Counter(x['reason'] for x in review))


# Descriptions are sampled by the live ticker, not a census of saves or duels.
# One unambiguous surname in the whole game sheet, one code per player and message.
keepers=[
 ('g_puck_freeze','puck_not_frozen',r'(?:не зафиксировал|[^.,]{1,41}, но не зафиксировал)\b'),
 ('g_rebound_control','rebound_front',r'от(?:бил|бивает|ражает|бивает|ыграл) (?:шайбу )?(?:ловушкой )?перед собой\b'),
 ('g_rebound_control','rebound_side',r'(?:отбил|отбивает|парирует|отражает) (?:шайбу |бросок )?(?:щитком |блином |щитками )?(?:в сторону|в угол|к борту|за ворота)\b'),
 ('g_puck_freeze','puck_frozen',r'(?:надежно |сразу )?(?:зафиксировал|фиксирует|накрывает|накрыл) шайбу\b'),
 ('g_glove','glove_contact',r'(?:ловушкой (?:отбивает|ловит|отражает|забирает|поймал|отбил|фиксирует|отразил|парирует)|(?:отбивает|забирает|ловит|поймал|отражает|отбил|поймал|отразил|накрывает|парирует) (?:шайбу |бросок )?ловушкой)\b'),
 ('g_blocker','blocker_contact',r'(?:блином (?:отбивает|парирует|отражает|отбил|спасает)|(?:отбил|отбивает|отражает|парирует|отразил) (?:шайбу |бросок )?блином|играет блином и отбивает)\b'),
 ('g_pads','pad_contact',r'(?:щитк(?:ом|ами) (?:отбивает|блокирует|отражает|парирует|отбил|спасает|остановил|останавливает)|(?:отбил|отбивает|отражает|парирует|блокирует|остановил|останавливает) (?:шайбу |бросок )?щитк(?:ом|ами))\b'),
 ('g_post','post_covered',r'(?:успел |успевает |надежно )?(?:закрыл|прикрыл|закрывает|прижал|прижимает) (?:ближнюю |дальнюю )?штангу\b')]
skaters=[
 ('puck_battle','battle_won',r'(?:выиграл|выигрывает) борьб[уа]\b'),
 ('net_front','screen',r'(?:(?:на пята[кч][а-я]*|в это время) )?перекрыл (?:обзор|видимость)\b'),
 ('off_puck','opened_for_pass',r'(?:открылся|открывается) (?:на|под|в|у)\b'),
 ('stick_check','takeaway',r'(?:отобрал|отбирает|отнял) шайбу\b'),
 ('stick_check','interception',r'(?:(?:на|в) [а-я-]+ )?(?:перехватил|перехватывает) (?:шайбу|передачу|пас)\b'),
 ('shot_block','block_described',r'(?:блокирует|заблокировал) (?:опасный |мощный )?(?:бросок|щелчок)\b')]
rules=[[(s,m,re.compile(p)) for s,m,p in arr] for arr in (skaters,keepers)]
candidates=defaultdict(list)
for gid,roster in rosters.items():
    byname=defaultdict(list)
    for p in roster:byname[norm(p['name']).split()[0]].append(p)
    candidates[gid]={name:pp[0] for name,pp in byname.items() if len(pp)==1 and len(name)>2 and pp[0]['seconds'] and valid(pp[0])}
labelled={
  19583:('Трушков','g_pass_read','cross_pass_missed','Сдвинулся к противоположной штанге после скрытого паса Рожкова. Бросок принял полевой.'),
  23049:('Плешков','g_stick','clear_on_challenge','Вышел навстречу, выбил шайбу из зоны клюшкой. Сапего сдерживал атакующего.'),
  24454:('Самонов','g_behind_net','behind_net_missed','Уехал за ворота, не сыграл по шайбе. Атака Кузнецова и Козлова завершилась голом.'),
  45412:('Смолин','g_positioning','late_return','Опоздал с возвратом после выхода, бросок по пустым воротам заблокировал Орехов.'),
  57024:('Мишуров','g_stick','outlet_intercepted','После выхода отдал неточный пас, перехват Грошева. Положение за воротами не установлено.'),
  60428:('Моторыгин','g_behind_net','behind_net_exit','Выход за ворота для остановки шайбы. Под давлением ошибся защитник, исход касания вратаря неизвестен.'),
  86316:('Галкин','g_behind_net','behind_net_mishandle','При попытке опередить Гончарука на выходе из-за ворот шайба сошла с клюшки.')}
assigned=set()
for line,gid,seq,period,minute,comment in infos:
    normed=norm(comment)
    done=set()
    for hit in re.finditer(r'\b[а-я-]+(?= )',normed):
        name=hit.group()
        p=candidates[gid].get(name)
        if not p or name in done:continue
        goalie=p['role']=='goaltender'
        tail=normed[hit.end()+1:]
        desc='Описан эпизод. Число возможностей неизвестно.'
        if line in labelled and name==norm(labelled[line][0]):
            assert goalie
            _,skill,metric,desc=labelled[line]
            assigned.add(line)
        else:
            found=next(((s,m) for s,m,rx in rules[int(goalie)] if rx.match(tail)),None)
            if not found:continue
            skill,metric=found
            if skill=='shot_block' and not p['blocks']:continue
            if skill=='net_front' and 'своему вратарю' in tail:continue
        # The same shot or takeaway may be reflected in the season totals.
        reused=skill in {'stick_check','shot_block'} and grades[ids[p['khl_id']],skill]['features']
        emit(line,gid,seq,p,skill,metric,1,'Фамилия уникальна в заявке, время, роль',
             f'Период {int(float(period))}, {minute}. {desc}',unit='event',novelty='derived' if reused else 'new')
        done.add(name)
assert assigned==labelled.keys(),set(labelled)-assigned
print('G11 comments',Counter(f['metric'] for f in facts if f['unit']=='event'))

registry={x['code']:x for x in read('Registry')}
sources=[]
def source(code,name,provider,version,league,seasons,units,fields,identity,note,url=None,status='уже применён',license='Свободная лицензия данных не установлена'):
    sources.append(dict(source_id='PS-'+code,name=name,url=url or registry[code]['url'],provider=provider,version=version,
                        license=license,rights='Локальный анализ. Публично ссылки, методика и собственные сводки.',
                        league=league,seasons=seasons,units=units,fields=fields,identity=identity,skills='',status=status,note=note))
source('G11','MasterDEH · Текст событий','КХЛ / Webcaster → MasterDEH',rev,'KHL','2024/25–2025/26 REG','binary, event',
       'Серии, авторы, вратари, промах, сейв, гол. В текстах характер отскока, тип защиты, борьба и заслон',
       'G01, ID КХЛ, заявка и амплуа. У текста уникальная фамилия в матче',
       'Расширение с 1 до 1530 игр. Отсутствие описания не считается отсутствием события. Серия 890551 отложена.')
source('V21-K01','Итоговые обзоры драфта 2024 и 2025','Smaht Scouting','2024-06-22 / 2025-06-02','KHL, MHL, RUS','2023/24–2024/25',
       'description','Наблюдения аналитиков, партнёры, давление, темп, работа без шайбы, вратарская техника',
       'Сопоставление имени, команды, позиции и драфта','По сезону, точные матчи не раскрыты. Другая публикация Smaht W01 касается иной выборки.',
       'https://smahtscouting.com/2024/06/22/final-2024-nhl-draft-rankings/','добавлен')
source('V21-K02','ХК «Авангард» · Разбор матча с «Торпедо»','Ги Буше / клубная пресс-служба','2026-03-11','KHL','2025/26 REG',
       'description','Игра у борта','КХЛ 21257, клуб, дата, G01 #47247','Одно мнение тренера. Число единоборств не выводится.',
       'https://hawk.ru/news/58761/','добавлен')
source('V21-K03','МХЛ · Составы на игру 899614','МХЛ, стартовый протокол','2025-10-12 13:01:56','MHL','2025/26 REG',
       'role','Роль C или A в заявке','Фамилия, дата рождения, номер, позиция','Статус в одном матче не определяет лидерство.',
       'https://mhl.khl.ru/pdf/1371/899614/game-899614-start-en.pdf#page=1','добавлен')
source('V3','МХЛ · Игра 899614','МХЛ, текстовый протокол','2025-10-12','MHL','2025/26 REG','binary, event',
       'Вбрасывания по зонам и соперникам, блоки по соперникам','#19, #39, #70 и PDF стартовых составов',
       'Разбивка старых видов статистики, возможен пересчёт одних итогов. Не складывать с сезоном.','https://text.mhl.khl.ru/899614.html')
source('W01','Smaht · Ручная разметка двух вратарей','Josh Tessler','2023-06-25','DRAFT','Драфт 2023','%',
       'Доли сейвов ловушкой и отскоков по зонам, происхождение опасных отскоков','Имя, позиция и драфт 2023. Связь с NHL ID',
       'По 6 игр. Даты, клубы и лиги отдельных матчей неизвестны. Время перемещения без явной единицы исключено.',status='добавлен')
source('W22','NHL Central Scouting · Вратарь «Красной Армии»','NHL Central Scouting','Draft 2025 p.85','MHL','2024/25','description',
       'Ловушка, баланс, реакция, отскоки, обзор при заслонах','Пётр Андреянов, Красная Армия, МХЛ 43282','В v4 была история из того же PDF.')
source('MHL-NEWS','МХЛ · Редакционные подборки сейвов','МХЛ, пресс-служба','2024-06-03 / 2026-06-03','MHL','2023/24 и 2025/26 PO',
       'mention','Отметки ловушки и реакции','МХЛ 41933, 43282, 42279, сезон и клуб','Смещение отбора. Только контекст.',
       'https://mhl.khl.ru/news/20086/1173007/','добавлен','Права ООО «КХЛ», обязательна прямая ссылка.')
source('W04','TSLH · Техника Андреянова','Mathieu Paradis','2025-03-31','MHL','2024/25','description',
       'Ловушка и обзор при передачах','Есть расхождение в дате рождения','21 января в тексте, 22 января в карточке МХЛ 43282 и в v3. В оценку не входит.',status='отклонён')
source('V21-K04','Смена регламента бросков после ОТ','КХЛ','2025-07-30','KHL','2024/25–2025/26','attempts',
       'Смена длины стартовой серии','Правило лиги','Пять пар попыток в 2024/25, три в 2025/26.',
       'https://www.khl.ru/news/2025/07/30/548914.html','только метод')
urls={s['source_id']:s['url'] for s in sources}
review.append(dict(source_id='PS-W04',source_row='Born',game=None,reason='birth_mismatch',subject='sim100455',url=urls['PS-W04']))
manual=local/'observations.tsv'
assert hashlib.sha256(manual.read_bytes()).hexdigest()=='7ac4cd46cd6da5f1a3524c3c7797203f42f3c0374cd8f731ef6d5fff1eba975d'
birth={x['id']:x['birth'] for x in map(json.loads,(here.parents[2]/'Research-PlayerSkills-v3/research/skills3/local/stage/PlayerIdentity.jsonl').read_text(encoding='utf-8-sig').splitlines())}
crosscheck=('graf', 'gusev', 'vhl41185', 'khl42531', 'vhl41375', 'vhl42067', 'sim100455', 'sim100041')
assert hashlib.sha256(json.dumps({r:birth[r] for r in crosscheck},separators=(',',':')).encode()).hexdigest()=='9a0fabffee3087b1579c2e276b47c7bdea82a919e02cf7f40c203ac5413e89d7'
for x in csv.DictReader(manual.read_text(encoding='utf-8').splitlines(),delimiter='\t'):
    sid='PS-'+x['source']
    s=next(s for s in sources if s['source_id']==sid)
    rid=x['rating_id']
    assert (rid,x['skill']) in grades
    y=int(x['season'])
    date,game,url=None,None,s['url']
    if sid in ('PS-V3','PS-V21-K03'):date,game='2025-10-12','899614'
    if sid=='PS-V21-K02':date,game='2026-03-11','898193'
    if sid=='PS-V21-K01' and y==2024:url='https://smahtscouting.com/2025/06/02/final-2025-nhl-draft-rankings/amp/'
    if sid=='PS-MHL-NEWS' and y==2023:url='https://mhl.khl.ru/news/20086/1051514/'
    key=x['row'] if game or sid=='PS-MHL-NEWS' else str(y)
    event=f'{sid}:{game or y}:{rid}:{key}'
    value=x['value']
    if x['unit']=='%':value=float(value)
    elif x['unit'] in ('binary','event','mention'):value=int(value)
    facts.append(dict(rating_id=rid,skill=x['skill'],source_id=sid,observed_league=x['league'],club=x['club'] or None,season=y,
                      stage=x['stage'],date=date,game=game,metric=x['metric'],value=value,unit=x['unit'],
                      denominator=1 if x['unit']=='binary' else None,kind=x['kind'],url=url,source_row=x['row'],identity=s['identity'],
                      confidence='low' if not game or x['kind']=='expert' else 'high',novelty=x['novelty'],note=x['note'],event_id=event))
for s in sources:s['skills']=' '.join(sorted({x['skill'] for x in facts if x['source_id']==s['source_id']}))
assert len(facts)==len({(x['event_id'],x['rating_id'],x['metric'],x['skill']) for x in facts})
assert all(x['season']<=2025 and (not x['date'] or x['date']<'2026-08-01') for x in facts)
v3rows=[x for x in facts if x['source_id']=='PS-V3']
assert Counter(x['rating_id'] for x in v3rows)=={'graf':15,'vhl41375':4,'gusev':6}
assert sum(x['value'] for x in v3rows if x['rating_id']=='graf')==7
for rid in ('sim100001','nhl8484170'):
    d={x['metric']:x['value'] for x in facts if x['rating_id']==rid and x['source_id']=='PS-W01'}
    assert abs(sum(d[k+'_rebounds_per_save'] for k in ('high','medium','low'))-d['rebounds_per_save'])<0.02
save('facts.jsonl',facts)
save('review.jsonl',review)
save('sources.jsonl',sources)
print('Rows',len(facts),Counter(f['source_id'] for f in facts))
