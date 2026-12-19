"""Private exports. Every quantity is derived from bounded frozen observations."""
from report import *
import subprocess,os

directions={
'speed_max':'Пики в отдельных обзорах, по клубу и раунду. Полного открытого списка не найдено.',
'speed_band_time_pct':'Время в скоростных зонах не восстановлено из пройденных метров.',
'bursts32':'Число рывков по порогу публикации. Не распределение скорости.',
'accel_gt_0p5':'Не смешивать с порогом 2 м/с².',
'accel_gt_2':'Прежние наблюдения. v3 и v5.1 используют одни и те же десять строк. Частота зависит от длительности окна.',
'first_step_time':'Нет измеренного времени на первых метрах.',
'game_distance_m':'Выборка матчей, DC из отчётов клуба. Секунды из тех же строк.',
'game_shifts':'Расшифровано из исходного времени со сменами. Не суммировать с полным сезоном.',
'distance_per_minute':'Производная. Не дополнительный замер.',
'shot_kmh':'Скорость шайбы, точка попадания не указана.',
'shot_xy':'В документации есть сетка для карты бросков. Разрешённого массива по КХЛ нет.',
'shot_distance_m':'Нет точного перевода координат в метры.',
'shot_target_accuracy':'Доля голов среди бросков в створ не измеряет точность попадания в цель.',
'movement_xy':'Координаты траектории игрока нельзя подменять позициями бросков.',
'xg':'Модель СТМ. Разрешение авторов и полный состав попыток не установлены.',
'goals_minus_xg':'Только полное совпадающее окно и один клуб. Предварительное сравнение.',
'chance_assists':'Общий объём и дальность передач не выделяют ключевые пасы.',
'zone_entries':'Индивидуальные входы с контролем не найдены.',
'giveaways':'Нет новых сопоставимых полных счётчиков потерь полевых. Эпизоды вратарей отдельно.',
'blocks':'Сезоны и матчи в SeasonDetails и Games. Нет новых серий.',
'takeaways':'В части наблюдений свои минуты и дата. См. SeasonDetails.',
'intercepts':'Покрытие прерывистое. Отсутствие значения не заменять нулём.',
'pk_seconds_per_game':'Среднее время в меньшинстве из четырёх карточек. Роль, без оценки качества.',
'quality_of_competition':'Нет соперников по каждой смене. partnerP60 характеризует окружение.',
'g_stick_pass_pct':'Все передачи, включая короткие. Не выделены передачи под давлением.',
'g_first_pass_success':'Нет устойчивых серий по первому пасу и выбору адресата.',
'g_behind_net_opportunities':'Нет полного числа доступных вбросов по вратарю.',
'g_return_seconds':'Есть описание возврата, нет измерений в секундах.'}
def counts():
    old_boxes=defaultdict(set)
    for z in list(source_seasons())+list(games.values()):
        if z['rating_id'] not in khl:continue
        for m in ['blocks','takeaways','intercepts']:
            if z.get(m)!=None:old_boxes[m].add(z['rating_id'])
    for m in sorted(set(directions)|{x['metric'] for x in records}):
        rows=[x for x in records if x['rating_id'] in khl and x['metric']==m and x['observed_league']!='NHL']
        units={x['unit'] for x in rows}
        assert len(units)<=1,(m,units)
        def unique(status):return len({x['rating_id'] for x in rows if x['status']==status})
        yield dict(metric=m,unit=joined(units) or ('count' if old_boxes[m] else ''),prior=unique('prior')+len(old_boxes[m]),web=unique('web'),recovered=unique('recovered'),
                   derived=unique('derived'),repeat=unique('repeat'),note=directions.get(m,'По отдельным публикациям. Уточнять окно и объём в Facts.'))
save('Metrics',counts())
access=list(read(HERE/'sources.csv'))
save('Access',access)
sources=defaultdict(lambda:defaultdict(set))
def link(addr,t,r='',m='',y='',st=''):
    for url in re.split(r'\s*\|\s*',addr or ''):
        if not url or url=='PlayerGameStats: takeaways':continue
        assert url.startswith(('https://','http://')),url
        a=sources[url]
        for k,v in [('feed',t),('player',r),('metric',m),('year',y),('stage',st)]:
            if v:a[k].add(str(v))
for x in access:link(x['url'],x['scope'])
for x in records:
    if x['kind']!='derived':link(x['url'],x['feed'],x['rating_id'],x['metric'],x['season'],x['stage'])
    for addr in re.findall(r'https?://\S+',x['note'] or ''):link(addr,'cross_check',x['rating_id'],'identity')
for x in issues:link(x['url'],'conflict',x['rating_id'],x['metric'],x['season'],x['stage'])
for x in history:link(x['source'],'history',x['rating_id'],x['feed'],x['season'],x['stage'])
for x in games.values():
    for key in ('source','shootoutSource'):link(x.get(key),'games',x['rating_id'],'box',x['season'],x['stage'])
for x in source_seasons():
    for k in ('url','takeawaysSource','interceptsSource'):link(x[k],x['feed'],x['rating_id'],'stage_details',x['season'],x['stage'])
for x in saved('ReviewSources'):link(x['source'],'review',aliases[x['id']],'cross_check',x['season'],'REG')
for url in oldurls:link(url,'prior_register')
for x in unresolved:link(x['url'],'v4_hold')
save('Sources',(dict(url=url,host=urlsplit(url).netloc,feeds=joined(a['feed']),people=len(a['player']),years=joined(a['year']),
      stages=joined(a['stage']),metrics=joined(a['metric']),rights='Ссылка и производные сведения. Без публичного переноса исходных таблиц.')
      for url,a in sorted(sources.items())))
progress=[]
for (year,st),cnt in sorted(Counter((z['season'],z['stage']) for z in observed).items()):
    rows=[z for z in observed if z['season']==year and z['stage']==st]
    d=L/'cache'/str(year)
    d.mkdir(exist_ok=True)
    file=d/(st+'.jsonl')
    file.write_text(''.join(json.dumps(z,ensure_ascii=False)+'\n' for z in rows),encoding='utf8')
    progress.append(dict(season=year,stage=st,rows=cnt,people=len({x['rating_id'] for x in rows}),khl=len({x['rating_id'] for x in rows if x['rating_id'] in khl}),
                         sha256=hashlib.sha256(file.read_bytes()).hexdigest()))
save('Progress',progress)
def versions():
    yield dict(name='PlayerSkills v5.1',version=BASE)
    yield dict(name='Python',version=platform.python_version())
    yield dict(name='Node',version=subprocess.check_output([os.environ.get('NODE','node'),'--version'],text=True).strip())
    deps=Path(os.environ.get('HO_PARQUET_DEPS', ROOT/'Research-NHL-v3/research/nhl/local/deps'))
    for pkg in ['hyparquet','hyparquet-writer']:
        yield dict(name=pkg,version=json.loads(pin(deps/'node_modules'/pkg/'package.json').read_text(encoding='utf8'))['version'])
    yield dict(name='cutoff_exclusive',version='2026-08-01T00:00:00+03:00')
save('Versions',versions())
def label(f):
    if f.is_relative_to(HERE.parent):return 'research/'+f.relative_to(HERE.parent).as_posix()
    return str(f.relative_to(ROOT) if f.is_relative_to(ROOT) else f.name).replace('\\','/')
hashes={label(f):v for f,v in inputs.items() if not f.is_relative_to(L/'cache')}
lock=HERE/'inputs.json'
if lock.exists():
    known=json.loads(lock.read_text(encoding='utf8'))
    assert known==hashes,[f for f in set(hashes)|set(known) if hashes.get(f)!=known.get(f)]
save('Inputs',(dict(file=k,sha256=v) for k,v in sorted(hashes.items())))
(L/'inputs.json').write_text(json.dumps(hashes,ensure_ascii=False,indent=2,sort_keys=True)+'\n',encoding='utf8')
(L/'tables.json').write_text(json.dumps(tables,indent=2),encoding='utf8')
print('Tables',tables)
