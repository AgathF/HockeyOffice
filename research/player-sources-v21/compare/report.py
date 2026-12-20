"""Only original summaries and selected examples are included in the public report."""
from pathlib import Path


def f(value):
    return f'{value:.2f}'.replace('.',',')


def both(a,b):
    return f'{f(a)} → {f(b)}' if a != b else f(a)


def table(headers, rows):
    return '\n'.join(['| '+' | '.join(map(str,row))+' |' for row in [headers,['---']*len(headers),*rows]])


def report(sheets,dest,control):
    p = sheets['ProfileComparison']
    leagues = {'KHL':'КХЛ','VHL':'ВХЛ','NHL':'НХЛ'}
    positions = {'F':'нападающие','D':'защитники','G':'вратари'}
    lgpos = [(lg,pos) for lg in leagues for pos in positions]
    members = {(lg,pos):[x for x in p if (x['league'],x['position'])==(lg,pos)] for lg,pos in lgpos}
    pair = {(x['league'],x['position'],x['support'],x['version']):x for x in sheets['PairSimilarity'] if x['group']=='all'}
    ga = {(x['league'],x['position'],x['version']):x for x in sheets['ProfileGroups'] if x['group']=='all'}
    def totals(v,field):
        return sum(pair[l,pos,'full',v][field] for l,pos in lgpos)
    changed = [x for x in p if x['changed_skills']]
    n = len(p)
    lines = ['# Индивидуальные профили · PlayerSkills v5.1 и вариант PlayerSources v2.1',
      f"На 1 августа 2026 года сравниваются профили одних и тех же {n:,} хоккеистов. После округления навыков изменения остались у {len(changed)} игроков. "
      f"Взвешенная сила изменилась у {sum(x['before']!=x['after'] for x in p)}, "
      f"оценка на карточке — у {sum(x['display51']!=x['display21'] for x in p)}. "
      f"В сумме изменено {sum(x['changed_skills'] for x in p)} из 65 960 оценок.".replace('2,428','2 428'),
      'В таблицах слева указана v5.1, справа — вариант v2.1. Одно число обозначает совпадение. Две цифры после запятой скрывают часть малых изменений. Полная точность до шести знаков и дополнительные разрезы доступны в архиве.',
      '## Распределение силы',
      'Сила вычислена из 28 или 20 целочисленных навыков с весами v5.1. SD — стандартное отклонение внутри указанной выборки. P1, P90 и P99 получены линейной интерполяцией. Шкалы лиг не выравнивались.']
    rows=[]
    for lg in leagues:
        for pos in ('all','F','D','G'):
            x,y = (ga[lg,pos,'skills'+v] for v in ('51','21'))
            rows.append([leagues[lg]+' · '+positions.get(pos,'все'),x['n'],*[both(x[k],y[k]) for k in ('p1','median','p90','p99','maximum','sd')]])
    lines += [table(['Лига и амплуа','N','P1','Медиана','P90','P99','Максимум','SD'],rows),
      'В ProfileGroups приведены те же показатели по нагрузке, специализации и третям исходной силы. Поле mean_skill_sd — среднее стандартных отклонений отдельных навыков в группе. В SkillGroups сохранены распределения по каждому навыку. Изменения разброса без контрольных наблюдений не доказывают рост точности.',
      '## Насколько похожи профили',
      'По [плану сравнения](PLAN.md) близость означает среднеквадратичное расстояние менее двух баллов после удаления общего сдвига. '
      f"Включены {totals('skills51','pairs'):,} пар с расхождением исходной силы до двух баллов в пределах лиги и амплуа. "
      'Пары пересекаются по игрокам. Точные дубли проверены дополнительно и без ограничения на силу.',
      table(['Этап','Точные без ограничения','Близкие <1,5','Близкие <2','Близкие <2,5','Преимущество ≥5 у каждого'],
        [[stage,*[totals(k,t) for t in ('unrestricted_exact','near15','near','near25','cross5')]] for k,stage in
         [('raw51','v5.1 до округления'),('raw21','v2.1 до округления'),('skills51','v5.1 после округления'),('skills21','v2.1 после округления')]]),
      'Для восстановления дробной исходной шкалы использованы 65 915 значений SkillTrace v4 и 45 поправок в клубной выборке по NewSources и FeatureSamples. Все 65 960 чисел после ограничения 1–99 и округления совпали с Profiles51. '
      'Последняя колонка показывает число пар, где каждый игрок сильнее другого минимум на пять баллов хотя бы по одному навыку.']
    for precision,stage in [('raw','до округления'),('skills','после округления')]:
        added = [x for x in sheets['NearPairs'] if x[precision+'21_near'] and not x[precision+'51_near']]
        left = [x for x in sheets['NearPairs'] if x[precision+'51_near'] and not x[precision+'21_near']]
        lines.append(f"Изменение состава близких пар {stage}. Добавилось {len(added)}, вышло {len(left)}.")
        for x in added:
            lines.append(f"{x['name1']} и {x['name2']}. Расстояние {both(x[precision+'51'],x[precision+'21'])}. Правки первого — {x['changes1'] or 'только дробная оценка или без изменений'}. Правки второго — {x['changes2'] or 'только дробная оценка или без изменений'}.")
    rows=[]
    for lg,pos in lgpos:
        a,b = [pair[lg,pos,'full',v] for v in ('skills51','skills21')]
        c,d = [pair[lg,pos,'common',v] for v in ('skills51','skills21')]
        rows.append([leagues[lg]+' · '+positions[pos],a['pairs'],f"{a['near']} → {b['near']}",c['pairs'],f(c['axes']),
                     f"{c['near']} → {d['near']}",f"{c['exact']} → {d['exact']}"])
    lines += [table(['Группа','Все пары','Близкие по всем','С общей опорой','Медиана осей','Близкие по опоре','Совпали по опоре'],rows),
      'Общая опора — минимум три разных входных признака, доступных обоим игрокам ещё в v5.1. Повторный голос одного поля исключён. Разные признаки могут происходить из одной статистики. '
      'Особенно осторожно следует судить о вратарях ВХЛ. У них медиана всего три сопоставимых оси. Совпадение на трёх осях не означает совпадения всех двадцати. Подстановки E могут создавать видимые различия при нехватке индивидуальных фактов.',
      '## Игроки с малой нагрузкой',
      'Использована нижняя треть по среднему времени в своей лиге за 2025/26 при минимум десяти играх. Это приближение к нижним звеньям. Полевые с 1–9 матчами и без минут в выборку не включены, в общем итоге они остаются.']
    if sheets.get('CommonTransitions'):
        extra = []
        for step,title in [('raw','до округления'),('skills','после округления')]:
            moved = [x for x in sheets['CommonTransitions'] if x['stage']==step]
            if moved:
                enter = sum(x['near21']>x['near51'] for x in moved)
                leave = sum(x['near21']<x['near51'] for x in moved)
                extra.append(f"В проверке на общих показателях {title} новых близких пар {enter}, вышло {leave}. Изменившиеся оси и исходные ID перечислены в CommonTransitions.")
        lines[-2:-2] = extra
    rows=[]
    for lg,pos in lgpos:
        if pos=='G':
            continue
        pop = members[lg,pos]
        a = [x for x in pop if x['usage']=='lower']
        r = {x['version']:x for x in sheets['ProfileGroups'] if x['league']==lg and x['position']==pos and x['group']=='usage' and x['category']=='lower'}
        q = {x['version']:x for x in sheets['PairSimilarity'] if x['league']==lg and x['position']==pos and x['group']=='usage' and x['category']=='lower' and x['support']=='common'}
        rows.append([leagues[lg]+' · '+positions[pos],len(a),f(a[0]['load_low']),sum(bool(x['changed_skills']) for x in a),
                     both(r['skills51']['sd'],r['skills21']['sd']),both(r['skills51']['mean_skill_sd'],r['skills21']['mean_skill_sd']),
                     f"{q['skills51']['near']} → {q['skills21']['near']} из {q['skills51']['pairs']}"])
    lines += [table(['Группа','N','До, мин','С правкой','SD силы','Средняя SD навыков','Близкие по общей опоре'],rows),
              '## Лидеры и узкие специалисты',
              'Лидеры входят в верхние 5% своей лиги и амплуа по исходной силе. У специалиста исходный навык с опорой A–D входит в верхние 5% и превосходит силу на десять и более баллов. Один игрок может входить в обе группы. В таблице отмечено любое ослабление такого навыка.']
    rows=[]
    for lg,pos in lgpos:
        pop = members[lg,pos]
        a = [x for x in pop if x['leader']]
        star = max(a,key=lambda x:x['before'])
        rows.append([leagues[lg]+' · '+positions[pos],star['name'],both(star['before'],star['after']),len(a),sum(x['delta']<0 for x in a),
                     sum(x['specialist'] for x in pop),sum(bool(x['lost_skills']) for x in pop)])
    lines += [table(['Группа','Первый в v5.1','Сила','Лидеры','Снизились','Специалисты','Ослаблен навык'],rows)]
    alerts = [x for x in p if x['leader_alert'] or x['lost_skills']]
    if alerts:
        lines += ['Потери от 0,50 точной силы или одного целого балла у лидеров и все ослабления выделенных навыков приведены ниже. В скобках — вклад каждой правки в силу по весам амплуа. Полная привязка к расчёту хранится по rating_id и коду навыка.',
            table(['Игрок','Лига','Сила','Лидер','Особый навык со снижением','Вклад'],[[x['name'],leagues[x['league']],both(x['before'],x['after']),
              'да' if x['leader'] else '—',x['lost_skills'] or '—',x['changes'].replace(' | ',', ')] for x in sorted(alerts,key=lambda x:x['delta'])])]
    else:
        lines += ['Ни один лидер не потерял 0,50 точной силы или целый балл на карточке. Выделенные навыки специалистов сохранились.']
    for lg in leagues:
        trace = sorted((x for x in p if x['league']==lg and x['leader'] and x['delta']<0),key=lambda x:x['delta'])
        if trace:
            x = trace[0]
            lines.append(f"{leagues[lg]}. Наибольшее снижение у лидера — {x['name']}, {both(x['before'],x['after'])}. Вклад по весам амплуа — {x['changes'].replace(' | ',', ')}.")
    lines += ['## Разброс внутри одинаковой роли',
              'В каждой ячейке приведены размер группы и среднее стандартных отклонений отдельных навыков. Роль зафиксирована по лучшей оценке v5.1 в выбранном наборе игровых задач. Например, игрок с лучшей оценкой на краю мог играть в центре. Такая группировка описывает профиль, а фактическое использование проверяется отдельно по нагрузке.']
    roles = {'C':'Центр','finisher':'Завершение','forecheck':'Прессинг','transition':'Переходы','wing':'Край',
             'shutdown':'Сдерживание','point':'На синей','G_load':'Нагрузка','G_PK':'Меньшинство','G_solo':'Один на один'}
    rg = {(x['league'],x['position'],x['category'],x['version']):x for x in sheets['ProfileGroups'] if x['group']=='role'}
    rows = []
    for pos in positions:
        for role,title in roles.items():
            if ('KHL',pos,role,'skills51') not in rg:
                continue
            row = [pos+' · '+title]
            for lg in leagues:
                a,b = [rg[lg,pos,role,v] for v in ('skills51','skills21')]
                row.append(str(a['n'])+' · '+both(a['mean_skill_sd'],b['mean_skill_sd']))
            rows.append(row)
    lines += [table(['Пригодность по v5.1',*leagues.values()],rows)]
    lines += ['## Одинаковый уровень, разные сильные стороны',
          'В каждой строке игроки перечислены в одном порядке. Оба навыка имеют опору не ниже D в v5.1 у каждого игрока. Примеры специально отобраны по встречным различиям, это не случайная выборка. Для F даётся нижняя треть нагрузки, для D и G — верхняя.']
    rows=[]
    for x in sheets['ProfileExamples']:
        if x['usage'] != ('lower' if x['position']=='F' else 'upper'):
            continue
        rows.append([leagues[x['league']]+' '+x['position'],x['name1']+' / '+x['name2'],f"{both(x['before1'],x['after1'])} / {both(x['before2'],x['after2'])}",
           *[f"{x['label'+n]} {x['new'+n+'_1']} / {x['new'+n+'_2']}" for n in ('1','2')]])
    lines += [table(['Группа','Игроки','Сила','Преимущество первого','Преимущество второго'],rows),
          'В ProfileExamples даны и другие пары с оценками и классами опоры. Это различия внутри модели. Конкретный игровой результат из них не следует.',
          '## Сверка с ценой',
          'Взяты уже сопоставленные пары PriceCheck v5.1. В зачёт идут только пары, где и спортивный ориентир, и цена выше у первого. Минимальный разрыв сумм — 10%. КХЛ использует оценки базового оклада из прессы, НХЛ — нагрузку контракта на потолок. В ВХЛ сопоставимых подтверждённых сумм нет. Договор и игровая сила считаются отдельно.',
          table(['Лига','Суммы','Пар с ценой','В зачёте','Сила ниже','Отставание ≥3'], [
             [leagues[x['league']],x['amounts'],x['candidates'],x['n'],f"{x['inversions51']} → {x['inversions21']}" if x['n'] else '—',
              f"{x['review51']} → {x['review21']}" if x['n'] else '—'] for x in sheets['PriceSummary21']])]
    for x in sheets['PriceAudit']:
        if not (x['review51'] or x['review21']):
            continue
        line = f"{x['name1']} и {x['name2']}. Первая сумма выше второй на {f(100*(x['amount1']/x['amount2']-1))}%. Разница в силе на карточке {x['before']} → {x['after']}. "
        if x['signal']=='votes':
            line += f"Итог голосования — {x['signal1']:g} против {x['signal2']:g}. Возраст — {x['age1']} и {x['age2']} лет. Договоры действуют до {x['end1']} и {x['end2']} года."
        else:
            line += f"В плей-офф первый проводил на льду {f(x['signal1']/60)} мин за матч, второй {f(x['signal2']/60)} мин. " if x['signal']=='playoff_seconds_per_game' else 'Нагрузка в плей-офф различалась. '
            line += ('Объём вбрасываний у игроков различается, их задачи нельзя считать одинаковыми. ' if x['role_warning'] else '')+f"Возраст {x['age1']} и {x['age2']} лет. Условия на момент подписания и назначение в составе требуют отдельной проверки."
        lines.append(line)
    lines += ['Обе спорные пары в КХЛ включают Галкина. Два расхождения с одним и тем же соперником нельзя считать независимыми доказательствами. Голоса могут отражать командный результат. Для разбора нужны качество бросков и отскоки в сопоставимых эпизодах.', 'Источники по каждой контрольной паре записаны в PriceAudit. Несовпадение с ценой — причина для проверки. Прибавка за оклад не применяется.',
              '## Повторение',
              'Из каталога исследования выполните `python -B compare/run.py` после получения Profiles21. Требуются Python, NumPy и локальные архивы PlayerSkills v4 и v5.1. Ключ `--control` проверяет равенство исходного профиля самому себе в отдельной папке local/compare/control.']
    path = (dest if control else Path(__file__).parent)/'README.md'
    path.write_text('\n\n'.join(lines).replace('2,428','2 428').replace('115,945','115 945')+'\n',encoding='utf8',newline='\n')
