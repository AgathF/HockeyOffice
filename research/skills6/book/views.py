"""Filtered, read-only views of the statistical tables. No experiment imports."""
from pathlib import Path
import json
from collections import defaultdict
import textwrap

ROOT=Path(__file__).resolve().parents[1]
TABLES=ROOT/'local/tables'
WORK=ROOT/'local/book'
OUTPUT=ROOT/'outputs/skills6/HockeyOffice-PlayerSkills-v6.xlsx'
LEAGUES={'KHL':'КХЛ','VHL':'ВХЛ','NHL':'НХЛ'}
POSITIONS={'F':'Нападающий','D':'Защитник','G':'Вратарь'}
USAGE={'missing':'Нет минут','short':'1–9 игр','lower':'Нижняя треть','middle':'Средняя треть','upper':'Верхняя треть'}
ROLES={'finisher':'Завершение','forecheck':'Прессинг','transition':'Переходы','wing':'Край','shutdown':'Сдерживание',
       'point':'На синей','C':'Центр','G_PK':'Меньшинство','G_solo':'Один на один','G_load':'Нагрузка'}
CONF={'high':'Высокое','low':'Низкое','medium':'Среднее'}
STAGES=['v5.1','Проба','Сокращение','v6']

def data(table):
    with (TABLES/(table+'.jsonl')).open(encoding='utf-8-sig') as file:
        for line in file:
            if line.strip():
                yield json.loads(line)

def col(i):
    return (col(i//26-1) if i>=26 else '')+chr(65+i%26)

def flag(v):
    return 'Да' if v in [1,'1',True] else 'Нет' if v in [0,'0',False] else v

def render_cell(x,key,labels):
    val=x.get(key)
    if val=='' or val is None:return None
    if isinstance(val,list): val=', '.join(map(str,val))
    mapping={'role6a':ROLES,'role6b':ROLES,'league':LEAGUES,'position':POSITIONS,'role':ROLES,'usage':USAGE,'role_model_A':ROLES,
             'role_model_B':ROLES,'confidence':CONF,'trust':CONF}
    if key in mapping:return mapping[key].get(val,val)
    if key=='unit' and val=='blocks/60':return 'на 60 мин · секунды'
    if key=='origin':return 'v'+str(val) if str(val)[:1].isdigit() else str(val)
    if key in ('pct2','pct25'):return val/100
    if key in ('strengths','lows'):return ', '.join(labels.get(z.strip(),z.strip()) for z in str(val).replace('|',',').split(','))
    if key in ('leader','specialist','risk','new_lt_2','new_lt_2_5'):return flag(val)
    if key=='gaps_external' and isinstance(val,str):return val.replace('Контроль тела','Баланс')
    if isinstance(val,str):return val.strip().replace('\r\n','\n')
    return val

def text_height(value,width):
    if not isinstance(value,str):return 0
    return 5+15*sum(max(1,len(textwrap.wrap(part,width=max(6,int(width*.84))))) for part in value.split('\n'))

def make_page(name,title,note,rows,spec,labels,height=30,kind='main'):
    formats={'d':'0.00','diff':'+0.000;-0.000;0.000','count':'#,##0','distance':'0.0000','pct':'0.000%','lead':'0.00'}
    cols=[]
    keys={k for row in rows for k in row}
    for line in spec.strip().split('|'):
        code,label,width,*rest=line.strip().split('~')
        if code not in keys:raise KeyError((name,code))
        typ=rest[0] if rest else ''
        cols.append(dict(key=code,title=label,width=int(width),kind=typ,format=formats.get(typ)))
    assert len({c['title'] for c in cols})==len(cols)
    matrix=[];heights=[]
    for row in rows:
        values=[render_cell(row,c['key'],labels) for c in cols]
        h=max(height,*[text_height(v,c['width']) for v,c in zip(values,cols) if c['kind']!='link'])
        heights.append(min(399,h));matrix.append(values)
    head_h=max([39]+[text_height(c['title'],c['width']-3) for c in cols])
    return dict(name=name,title=title,note=note,type=kind,rows=matrix,cols=cols,height=height,heights=heights,headerHeight=head_h)

def front(pages,profiles,pairs):
    controls=[];league_formulas=[];pair_formulas=[];dist=[]
    def ranges(sheet):
        p=next(x for x in pages if x['name']==sheet)
        return {c['key']:"'%s'!$%s$5:$%s$%d"%(sheet,col(j),col(j),len(p['rows'])+4) for j,c in enumerate(p['cols'])}
    R=ranges('Игроки')
    for i,league in enumerate(LEAGUES,6):
        group=[x for x in profiles if x['league']==league]
        controls.append([len(group),sum(x['edits']>0 for x in group)]+[sum(x[key] for x in group) for key in ('edits','merges','merge_changes','gaps','unconfirmed_E')])
        condition=f"{R['league']},$A{i}"
        league_formulas.append([f"=COUNTIFS({condition})",f"""=COUNTIFS({condition},{R['edits']},">0")"""]+
            [f"=SUMIFS({R[key]},{condition})" for key in ('edits','merges','merge_changes','gaps','unconfirmed_E')])
    controls.append(list(map(sum,zip(*controls))))
    R=ranges('Сходство')
    for i,stage in enumerate(STAGES,13):
        [x]=[p for p in pairs if p['league']==p['position']==p['cohort']=='Все' and p['stage']==stage]
        dist.append([x['pairs'],x['lt15'],x['lt2'],x['lt25'],x['lt25']/x['pairs'],x['added25'],x['left25']])
        assert x['pairs']==115945
        condition=','.join(f'{R[k]},"Все"' for k in ('league','position','cohort'))+f",{R['stage']},$A{i}"
        pair_formulas.append([f"=SUMIFS({R[key]},{condition})" if key else f"=E{i}/B{i}" for key in ('pairs','lt15','lt2','lt25',None,'added25','left25')])
    assert [r[2] for r in dist[:2]]==[17,42]
    return dict(stages=STAGES,leagueFormulas=league_formulas,pairFormulas=pair_formulas,controls=controls,dist=dist)

def prepare():
    guide=list(data('Guide6'))
    labels={x['skill']:x['label'] for x in guide}
    profiles=list(data('Profiles6'))
    tactics=defaultdict(list)
    for row in data('Roles6'):
        if row['kind']=='tactic':tactics[row['rating_id']].append(row)
    for x in profiles:
        choices=tactics[x['rating_id']]
        assert len(choices)=={'F':8,'D':6,'G':5}[x['position']]
        for ver in ['score51','v6']:
            top=max(r[ver] for r in choices)
            x['top_'+ver]=', '.join(r['label'] for r in choices if r[ver]==top)
            x['fit_'+ver]=top
        x['card_changed']=int(x['overall']!=x['display51'])
    profiles.sort(key=lambda x:(x['league'],-x['exact6'],x['name']))
    assert len({x['rating_id'] for x in profiles})==len(profiles)==2428 and len(labels)==41
    edits=[x for x in data('Skills6') if x['delta']]
    assert len(edits)==sum(x['edits'] for x in profiles)
    edits.sort(key=lambda x:(x['league'],-abs(x['impact']),x['name']))
    dist=[x for x in data('Distribution6') if x['group']=='all']
    for x in dist:x['stage']={'51':'v5.1','reduced':'Сокращение','6':'v6'}.get(str(x['stage']),x['stage'])
    pairs=list(data('PairsSummary'))
    pairs178=list(data('Pairs178'))
    goalies=list(data('Goalies6'));risk=list(data('Risk6'))
    assert len(pairs178)==178 and len(goalies)==253 and len(risk)==75
    registry=sorted(data('Registry6'),key=lambda x:x['origin'],reverse=True)
    pages=[]
    def add(name,title,note,rows,spec,height=30,kind='main'):
        pages.append(make_page(name,title,note,rows,spec,labels,height,kind))

    add('Игроки','Сила и профиль каждого игрока',
        'Число игр и средние минуты относятся к сезону 2025/26. Тактическое амплуа с наивысшей оценкой показывает пригодность игрока. Его фактическая роль в звене может отличаться.',
        profiles,
        'name~Игрок~30~key|league~Лига~11|position~Амплуа~18|club~Клуб~23|overall51~v5.1~12~d|reduced~Сокращение~17~d|exact6~v6~12~lead|overall~Карточка~14|edits~Правок по данным~15|gaps~Оценок с E~14|unconfirmed_E~Из них без подтверждения~20|changes~Что изменили по данным~48|strengths~Сильные стороны~48|lows~Относительно слабые стороны~48|role~Роль в выборке v5.1~21|top_score51~Лучшая тактика v5.1~27|fit_score51~Пригодность v5.1~19~d|top_v6~Лучшая тактика v6~27|fit_v6~Пригодность v6~19~d|usage~Нагрузка~22|games~Игр~11|toi~Минут за матч~15~d|age~Возраст~13|leader~Топ 5%~13|specialist~Специалист~17|merges~Объединено оценок~17|merge_changes~Из них сменили балл~17|card_changed~Карточка изменилась (1)~18|rating_id~ID рейтинга~21|id~ID игрока~21',32)
    add('Правки','Оценки, изменённые по статистике',
        'Вклад измеряется в баллах общей силы. Объём учитывает оба окна. Для блоков и передач показана частота второго окна. Для скорости — взвешенная скорость за две регулярки.',
        edits,
        'name~Игрок~30~key|league~Лига~11|label~Навык~29|before~v5.1~12|reduced~Сокращение~16|v6~v6~12|delta~Изменение~15|impact~Вклад~13~diff|confidence~Доверие~18|value~Показатель~17~d|unit~Единицы показателя и объёма~24|denominator~Объём~16~count|note~Почему изменили~72|source_id~Источники~30|url~Ссылка~15~link|url2~Сверка~15~link|rating_id~ID рейтинга~21|skill~Ключ навыка~24',47)
    add('Сила','Распределение силы по лигам и амплуа',
        'P1, P50, P90 и P99 — процентили общей силы. Разброс измерен стандартным отклонением в баллах. Строки сравнивают одних и тех же хоккеистов.',
        dist,
        'league~Лига~12~key|position~Амплуа~19|stage~Схема~20|n~Игроков~13~count|p1~P1~12~d|p50~Медиана~14~lead|p90~P90~12~d|p99~P99~12~d|sd~Разброс силы~15~d|skill_sd~Средний разброс навыков~20~d|edits~Правок по данным~15~count|gaps~Оценок с E~15~count')
    extra='overall51~Сила v5.1~15~d|reduced~Сокращение~17~d|exact6~Сила v6~15~lead|edits~Правок по данным~16|changes~Правки по данным~45|gaps~Оценок с E~14|unconfirmed_E~Из них без подтверждения~20|rating_id~ID рейтинга~21'
    add('Вратари','Наблюдения по вратарям трёх лиг',
        'Охват — число навыков из 17 с внешними признаками. Зоны EDGE и броски НХЛ пересекаются. Повтор в створ через 1–3 с не показывает направление отскока. Пустое поле — нет данных.',
        goalies,
        'name~Вратарь~30~key|league~Лига~11|risk~В парах~13|signals21~Охват до~14|signals6~Охват после~14|shots~Бросков~15~count|goals~Голов~13~count|freeze~Остановок вратарём~17~count|freeze_n~Сейвов для остановок~17~count|repeat~Повторных бросков~16~count|repeat_n~Сейвов для повторов~17~count|so_attempts~Буллитов~16~count|edge_n~Бросков EDGE~16~count|development_gp~Игр в лигах развития~19~count|trust~Доверие~35|source_ids21~Коды v2.1~34|new_sources~Новые карточки источников~38|derived~Новые разрезы~56|gaps_count~Нет внешних данных~17|gaps_external~Какие навыки не подтверждены~65|reasons~Ограничения~62|'+extra,50)
    add('Полевые НХЛ','Проверка игровой практики полевых НХЛ',
        'Регулярный сезон 2025/26. Охват прошлых сезонов показан до и после проверки. Ноль игр в НХЛ не исключает практику в других лигах. Пустое поле в статистике означает отсутствие данных.',
        risk,
        'name~Игрок~30~key|position~Амплуа~19|club~Клуб~15|games25~Игр в базе~14|verified_gp~Игр по протоколам~17|seasons_before~Сезонов до~16|seasons_after~Сезонов после~16|shifts~Смен~14~count|toi_min~Минут НХЛ~16~d|old_ahl_gp25~АХЛ до, игр~15|ahl_gp25~АХЛ после, игр~15|verify~Сверка~41|note~Особые случаи~54|other25~Практика вне НХЛ~51|old_ahl_partial~Неполный ряд АХЛ до сверки (1)~24|ahl_shots25~Бросков АХЛ~16|ahl_so25~Буллиты АХЛ~18|old_source~Прежний источник~25|new_sources~Новые источники~40|action_types~Действия~51|peak_kmh~Пик, км/ч~15~d|takeaways~Отборов~15|giveaways~Потерь~15|hits~Силовых приёмов~17|shots_on_goal~В створ~14|shots_with_location~С координатами~19|pp_sec_gp~В большинстве, с за игру~21|pk_sec_gp~В меньшинстве, с за игру~21|ev_sec_gp~В равных составах, с за игру~22|confidence~Доверие~30|transfer~Перенос~45|gaps_external~Что неизвестно~47|'+extra,53)
    add('Пары','Причины сближения в 178 парах',
        'Пары пересекли порог 2 или 2,5 в пробном расчёте. Δ показывает изменение расстояния v6 относительно пробы. Знак минус означает сближение.',
        pairs178,
        'name_A~Первый~29~key|name_B~Второй~29~key|league~Лига~11|position~Амплуа~18|distance_v51~v5.1~13~distance|distance_trial~Проба~13~distance|distance_reduced~Сокращение~17~distance|distance_v6~v6~13~distance|delta_vs_trial~Δ к пробе~14~diff|delta_stats~Δ от данных~16~diff|stats_changes~Правки по данным~40|common_axes~Общих признаков~17|cause~Почему сблизились~55|contrast~Различия~55|verdict~Что сохранилось~55|observation_A~Наблюдения по первому~54|observation_B~Наблюдения по второму~54|rating_v51_A~Сила 1~13|rating_v51_B~Сила 2~13|games25_A~Игр 1~13|games25_B~Игр 2~13|role_model_A~Роль 1~22|role_model_B~Роль 2~22|new_lt_2~Ниже 2 впервые~17|new_lt_2_5~Ниже 2,5 впервые~17|rating_id_A~ID первого~20|rating_id_B~ID второго~20',60,'pair')
    add('Сходство','Сходство профилей в одних и тех же парах',
        'Переходы считаются от v5.1. Группы пересекаются. Для сравнения до округления в пробе объединены целые оценки, в остальных схемах использованы дробные значения.',
        pairs,
        'league~Лига~12~key|position~Амплуа~19|cohort~Группа~27|stage~Схема~20|pairs~Пар~15~count|lt15~Ниже 1,5~14~count|lt2~Ниже 2~14~count|lt25~Ниже 2,5~14~count|pct2~Доля < 2~16~pct|pct25~Доля < 2,5~16~pct|added2~Новые < 2~15~count|left2~Вышли из < 2~15~count|added25~Новые < 2,5~16~count|left25~Вышли из < 2,5~16~count|raw_lt2~До округления < 2~20~count|raw_lt25~До округления < 2,5~20~count|same_role~Сопоставимая роль~19~count|cross5~У каждого перевес от 5~19~count',30,'pair')
    add('Навыки','Что измеряют 24 полевых и 17 вратарских навыков',
        'Охват и доверие относятся к указанным наблюдениям. Измерение действия само по себе не подтверждает точность перевода в игровую шкалу 1–99.',
        guide,
        'label~Навык~30~key|skill~Ключ навыка~26|measure~Что наблюдаем~52|unit~Единица и возможности~32|method~Как определён балл~62|trust~Доверие~39|coverage~Охват~56|sources~Источники~56|need~Чего не хватает~56',62,'source')
    add('Реестр','Источники и условия использования',
        'Включены источники с данными, описания методов и отклонённые материалы. Несколько публикаций об одном эпизоде не увеличивают число наблюдений.',
        registry,
        'source_id~Код~20~key|name~Источник~40|status~Статус~31|url~Открыть~16~link|origin~Версия~16|provider~Организация~40|league~Лиги~23|seasons~Период~35|fields~Содержание~57|license~Лицензия~55|rights~Право использования~56|note~Ограничения~66|version~Снимок источника~50',66,'source')
    maps=list(data('Mapping6'))
    for x in maps:
        if not x['labels']:x['labels']={'hidden_physiology':'Скрытое восстановление','non_sport':'Вне спортивной силы'}[x['new']]
        x['branch']='Вратарь' if x['old'].startswith('g_') else 'Полевой'
    add('Переход','Соответствие ключей старой и сокращённой схем',
        'Скрытое восстановление сохраняет значение для усталости. Сторона ловушки хранится отдельно от игры руками. Названия показаны для каждой исходной характеристики.',
        maps,
        'label~Было~30~key|branch~Амплуа~19|labels~Стало~35|old~Ключ до сокращения~26|new~Ключ после сокращения~34',35,'source')
    prices=list(data('Price6'))
    prices.sort(key=lambda x:(-x['review6'],x['exact6']))
    add('Цена','Проверка по сопоставимым контрактам',
        'Первый игрок дороже и выше по внешнему ориентиру. Разрыв равен силе первого минус сила второго. Оклад в КХЛ и нагрузку на потолок в НХЛ сравнивают отдельно.',
        prices,
        'name1~Первый~29~key|name2~Второй~29~key|league~Лига~11|position~Амплуа~19|before~Разрыв v5.1~15|gap6~Разрыв v6~15|exact6~Разрыв v6 до округления~21~d|currency~Валюта~15|amount1~Сумма 1~21~count|amount2~Сумма 2~21~count|age1~Возраст 1~14|age2~Возраст 2~14|end1~До года 1~14|end2~До года 2~14|role6a~Роль 1 v5.1~21|role6b~Роль 2 v5.1~21|tactic6a~Тактика 1 v6~24|tactic6b~Тактика 2 v6~24|source1~Цена 1~14~link|source2~Цена 2~14~link|performance1~Игра 1~14~link|performance2~Игра 2~14~link',32,'source')
    import csv
    with (ROOT/'migration/consumers.csv').open(encoding='utf-8-sig') as file:
        consumers=list(csv.DictReader(file,delimiter=';'))
    add('Потребители','Где используются изменённые навыки',
        'План перехода по коду RC5. Изменения ещё не внедрены. Для каждого места указана проверка после будущего переноса.',
        consumers,
        'area~Система~32~key|consumer~Механика~44|rc5~Как работает в RC5~50|v6~Переход на v6~59|check~Что проверить~48|file~Файл~37|lines~Строки~25',48,'source')
    return dict(pages=pages,summary=front(pages,profiles,pairs))
