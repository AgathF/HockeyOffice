"""Create the review report from final rows. No raw third-party data enters the Git report."""
from build import *
from statistics import median
from collections import Counter
import shutil
leagues=('KHL','VHL','NHL')
labels=dict(KHL='КХЛ',VHL='ВХЛ',NHL='НХЛ',all='Все',U23='До 23 лет')
posnames={'F':'Н','D':'З','G':'В'}
def tab(header,rows):
    def line(items):return '| '+' | '.join(str(x).replace('|',', ') for x in items)+' |'
    return '\n'+'\n'.join([line(header),line(['---']*len(header))]+[line(x) for x in rows])+'\n'
def fmt(x):return f'{x:,}'.replace(',',' ')
def pr(x,n):return f'{x/n:.1%}'.replace('.',',')
def summarize():
    prof=read('OpeningProfiles');who={r['id']:r for r in prof}
    potential=read('PlayerPotential');pot={r['id']:r for r in potential}
    changed=[p for p in potential if p['delta'] and p['rating_id']==p['id']]
    main=[p for p in prof if p['rating_id']==p['id']]
    cov=read('Coverage');scores=read('ModelValidation');stab=read('Stability')
    raw=read('PlayerIdentity')
    skills=defaultdict(dict)
    for s in read('PlayerSkills')+read('GoalieSkills'):skills[s['id']][s['skill']]=s
    def players(lg):return [r for r in prof if r['league']==lg]
    body=['# HockeyOffice · G3.4 · PlayerSkills v3','**Срез на 1 августа 2026 года. Исследовательский выпуск для проверки у хоста.** Все рейтинги рассчитаны до загрузки последующей статистики. Отдельная поправка меняет только скрытый потенциал.',
      f'Подготовлено {fmt(len(prof))} профилей, {fmt(len(main))} разных людей по проверенным связям и {fmt(sum(p["skills"] for p in prof))} оценок. Хотя бы один индивидуальный сигнал есть у {fmt(sum(p["individual"]>0 for p in main))} человек. Остальным доступны возрастные и позиционные ориентиры. Повторные ID сохраняют одну и ту же силу, все навыки и потенциал. Считать уникальных людей нужно по rating_id.',
      '## Что подтверждено к старту',
      tab(['Реестр','Профили','Есть личные данные о навыках','Только группа','Клуб известен','Известен срок','Клубов с данными'],[
          [labels[lg],len(a),sum(p['individual']>0 for p in a),sum(p['individual']==0 for p in a),sum(bool(p['club']) for p in a),
           sum(bool(p.get('contractThrough') or p.get('contract_end')) for p in raw if p['league']==lg),len(set(p['club'] for p in a if p['club']))] for lg in leagues for a in [players(lg)]]),
      'Это реестры исследования. НХЛ включает архивных игроков, свободных агентов и проспектов. Клуб означает подтверждённую на дату связь с организацией. Официальная регистрация всего состава и зарплаты для всех трёх лиг не установлены. Из 237 дополнительных связей КХЛ одна удержана из-за спорной идентичности. Декабрьская заявка ВХЛ не восстанавливает состав августа. Неизвестные клубы и суммы остаются пустыми.',
      '## Насколько оценки индивидуальны',
      'A — измеряемый показатель действия. B — один косвенный признак. C — верифицированная экспертная оценка. D — комбинация личных признаков. E — ориентир группы, включая возраст. В выпуске нет случаев C. Один измеренный параметр не делает весь профиль достоверным.']
    rows=[]
    for lg in (*leagues,'Все'):
        for prefix in ('before','after'):
            a=[r for r in cov if lg=='Все' or r['league']==lg]
            counts=[sum(r[prefix+'_'+c] for r in a) for c in 'ABCDE']
            n=sum(counts)
            rows.append([labels.get(lg,lg),'до' if prefix=='before' else 'v3',fmt(n),*[f'{fmt(x)} · {pr(x,n)}' for x in counts],pr(n-counts[-1],n)])
    body += [tab(['Реестр','Срез','Значений','A','B','C','D','E','A–D'],rows),
        'В сравнении использованы архивные оценки G31-start-v2 для КХЛ и ВХЛ, SkillCoverage NHL-Opening-v2 для НХЛ. У G31 пустые ячейки попали в E как отсутствие индивидуального сигнала. В НХЛ раньше в прямые измерения включали частоты блоков, силовых приёмов и штрафов. В v3 они косвенные или смешанные, поэтому сравнение A отдельно завышает потери. Итоговое изменение A–D измеряет доступность индивидуального сигнала, а не точность.',
        '## Сила по лигам',
        'Сравниваются игроки с десятью и более матчами в соответствующей регулярке 2025/26. Оценка 1–99 учитывает роль и сопоставимую игровую практику. Одна строка на человека. Амплуа Н, З и В означают нападение, защиту и ворота. Результаты не являются официальным рейтингом лиги.']
    summary=[];tops=[];examples=[]
    for lg in leagues:
        for goal in (False,True):
            r=sorted([p for p in main if p['league']==lg and (p['position']=='G')==goal and (p['gp25'] or 0)>=10],key=lambda x:(-x['overall'],x['name']))
            grp='Вратари' if goal else 'Полевые'
            summary.append([labels[lg],grp,len(r),f"{mean(x['overall'] for x in r):.2f}",f"{median(x['overall'] for x in r):.2f}",r[0]['overall'],r[-1]['overall']])
            tops+=['### '+labels[lg]+' · '+grp.lower(),tab(['№','Хоккеист','Амплуа','Матчи','Сила','Роль G31','Личные навыки','Уверенность'],[
               [j+1,p['name'],posnames[p['position']],p['gp25'],p['overall'],p['role_score'],str(p['individual'])+'/'+str(p['skills']),f"{p['confidence']:.2f}"] for j,p in enumerate(r[:10 if goal else 20])])]
            if not goal:
                low=sorted([p for p in main if p['league']==lg and (p['gp25'] or 0) in range(1,10) and p['individual']],key=lambda p:-p['confidence'])
                for label,p in [('Лидер',r[0]),('Середина',r[len(r)//2]),('До 23 лет',next(q for q in r if q['age']<=22)),('Мало игр',low[0])]:
                    examples.append([labels[lg],label,p['name'],p['age'],p['gp25'],p['overall'],pot[p['id']]['original'],pot[p['id']]['adjusted'],
                        ', '.join(SKILLS[k][1] for k in (p['strengths'] or '').split('|') if k) or 'Недостаточно данных',
                        ', '.join(SKILLS[k][1] for k in (p['limitations'] or '').split('|') if k) or 'Недостаточно данных'])
    body+=[tab(['Лига','Амплуа','N','Среднее','Медиана','Максимум','Минимум'],summary),
        '## Разделение во времени',
        'Обучение на доступных соседних сезонах с последней целевой регуляркой 2024/25. Проверка на 2025/26. Все методы сравниваются на одних и тех же парах. В таблицах показана средняя абсолютная ошибка, меньше — лучше. База игры воспроизводит статистическую часть PlayerModel.Rate и сглаживание очков за матч FromVhl. Перенос этих формул на три лиги служит ориентиром. Сам клиент не прогнозирует наблюдаемые значения и не даёт готового аналога этих ошибок.',
        'Вариант «Возраст» учитывает возраст, позицию и лигу. «Инерция» дополнительно использует один прошлый показатель со сглаживанием. Модель v3 использует вектор навыков и отдельных событий с регуляризацией. Проверяется прогноз спортивных показателей. Прямой проверки всех 58 скрытых качеств и вероятности достижения потенциала нет.']
    names={'points':'Очки/60','ppg':'Очки/игру','goals':'Голы/60','assists':'Передачи/60','shots':'Броски/60','minutes':'Минуты/игру','hits':'Силовые/60','blocks':'Блоки/60','sv':'Доля отражений'}
    def val(group):
        vv=defaultdict(dict)
        for t in scores:
            if t['group']==group:vv[t['metric'],t['class_code']][t['model']]=t
        for (metric,c),x in vv.items():
            if group!='all' and metric not in ('points','ppg','sv'):continue
            yield [labels.get(group,group),names[metric]+(' · В' if c=='G' else ''),x['legacy']['n']]+[f"{x[m]['mae']:.5f}" for m in ['legacy','age','persistence','individual']]+[pr(x['legacy']['mae']-x['individual']['mae'],x['legacy']['mae'])]
    body+=[tab(['Группа','Метрика','Пар','База игры','Возраст','Инерция','v3','Выигрыш к базе'],[r for g in ['all',*leagues,'U23'] for r in val(g)]),
        'По очкам за 60 минут индивидуальная модель опережает статистическую базу в каждой лиге. По блокам на общей выборке и по очкам за матч в КХЛ она уступает базе. Для доли отражений на всей выборке простое сглаживание с возрастом немного лучше многомерной модели. Для этих задач предпочтителен простой ориентир до независимой перепроверки. Разрезы по вратарям КХЛ и игрокам до 23 лет малы. Переоценивать различия тысячных нельзя. Выборка включает только вернувшихся в ту же лигу, а данные КХЛ 2024/25 смещены к игрокам с очками.',
        'Для сравнения вратарей НХЛ отдельно разобраны 68 271 бросок в створ по 98 вратарям. При исключении проверяемого вратаря ошибка Брайера уменьшилась с 0,09807 до 0,09285. Это сравнение описывает опасность броска внутри сезона. Оно не является прогнозом следующего года.',
        '## Устойчивость и неполные наблюдения',
        'Stability сравнивает независимые годовые оценки 2024/25 и 2025/26 только по ячейкам с индивидуальными сигналами в оба года. Изменения включают смену роли, отличие источников и шум. Для групп с 30 и более парами приведены медианы по доступным навыкам.',
        tab(['Лига','Амплуа','Навыков','Медиана корреляции','Медиана модуля изменения'],[
          [labels[lg],posnames[pos],len(rows),round(median(r['correlation'] for r in rows),3),round(median(r['mean_abs_change'] for r in rows),2)]
          for lg in leagues for pos in ('F','D','G') for rows in [[r for r in stab if r['league']==lg and r['position']==pos and r['n']>=30 and r['correlation'] is not None]] if rows]),
        '## Что изменяет статистика 2026/27',
        'Старый конструктор при исключении только 463 и 542 строк меняет силу у 395 из 554 игроков КХЛ и двух игроков ВХЛ. Средний модуль сдвига в КХЛ 1,48 балла, диапазон от −10 до +9. Изменились 13 311 значений навыков и 399 зарплат КХЛ. У 76 игроков зарплата изменилась при неизменной силе. Полный эксперимент приведён в audit/README.md.',
        f'В v3 все 28 исторических таблиц имеют неизменные SHA-256 после поправки. Из {fmt(len(main))} хоккеистов изменение получили {len(changed)}. На уровне {len(potential)} ID это {sum(bool(r["delta"]) for r in potential)} строк, включая повторные ссылки. Вратарям поправок не потребовалось по заданным порогам.',
        tab(['Лига','Игроков с поправкой','До 23 лет','Средняя прибавка','Максимум'],[
          [labels[lg],len(xs),sum(who[r['id']]['age']<=22 for r in xs),round(mean(r['delta'] for r in xs),3),max(r['delta'] for r in xs)]
          for lg in leagues for xs in [[r for r in changed if who[r['id']]['league']==lg]]]),
        'В расчёте нет штрафа за пропуск последующих матчей или статистики. При достаточном подтверждении роста вес позднего сигнала 10–15%, иначе 0%. Поправка меняет только гипотезу о потолке. Динамика развития в игре и вероятности сценария остались прежними.',
        '## Покрытие каждого навыка',
        'В ячейках указано число оценок A–D до и после исследования, затем общее число профилей соответствующего класса. Дополнительные столбцы показывают распределение по всем трём реестрам в v3.']
    lines=[];absent=[]
    for k in SKILLS:
        group=[r for r in cov if r['skill']==k]
        values=[sum(r['after_'+c] for r in group) for c in 'ABCDE']
        if not sum(values[:-1]):absent.append(SKILLS[k][1].lower())
        lines.append([('В · ' if k.startswith('g_') else '')+SKILLS[k][1]]+[
            f"{sum(r['before_'+c] for c in 'ABCD')} → {sum(r['after_'+c] for c in 'ABCD')} / {sum(r['after_'+c] for c in 'ABCDE')}" for r in group]+values)
    body+=[tab(['Навык','КХЛ','ВХЛ','НХЛ','A','B','C','D','E'],lines),
        f'По {len(absent)} навыкам во всех трёх лигах сохранились только групповые ориентиры. Это '+', '.join(absent)+'.',
        'Психологические признаки и восстановление остаются косвенными. У вратарей направление попадания в створ неизвестно. Для дальности и угла есть данные, они не определяют ловушку и блин. Точные совместные смены и заслоны доступны не для всей выборки. Возрастные кривые, границы и вероятности сценарные.',
        '## Готовность',
        'Можно сравнивать профили и проводить изолированную проверку у хоста. Штатный Import31 прочитал 47 022 навыка 1 428 допущенных ID, ошибок 0. Отдельно оставлены 4 спорных ID и 2 328 записей НХЛ. Игра и действующие карьеры не изменены. До включения нужны подтверждение клубов, контрактов, прав на данные, проверка распределений и согласование способа перевода из 34/24 в игровой рейтинг.']
    (HERE/'RESULTS.md').write_text('\n\n'.join(body)+'\n',encoding='utf8')
    full=body+['## Примеры индивидуальных профилей','Сильные и слабые стороны выделены относительно собственной оценки при достаточном весе сигнала. Малая выборка служит примером резерва без утверждения о текущей заявке.',tab(['Лига','Группа','Игрок','Возраст','И','Сила','Исходный','Итог','Сильнее','Слабее'],examples),'## Лидеры по реестрам']+tops
    full+=['## Все индивидуальные поправки',tab(['Лига','Игрок','Возраст','База','Вес нового','Изменение','Итог','Обоснование'],[
      [labels[who[x['id']]['league']],who[x['id']]['name'],who[x['id']]['age'],x['original'],pr(x['future_weight'],1),x['delta'],x['adjusted'],x['reason']] for x in sorted(changed,key=lambda t:-t['delta'])])]
    (OUT/'REPORT.md').write_text('\n\n'.join(full)+'\n',encoding='utf8')
    print(len(absent),len(lines),len(changed))
if __name__=='__main__':summarize()
