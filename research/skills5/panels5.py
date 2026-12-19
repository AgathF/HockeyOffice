"""Static, typed snapshots for the local owner workbook."""
from data5 import *
from datetime import date
totals=[];book=[]
ls=dict(KHL='КХЛ',VHL='ВХЛ',NHL='НХЛ',UFA='НСА НХЛ',archive='Архив',clubs='Три лиги')
pos=dict(F='Н',D='З',G='В',all='Все')
tags={'DEVELOPING':'До пика','LATE_WINDOW':'Позднее окно','JUNIOR_OR_GAP':'Юниор или пропуск','NO_VERIFIED_SEASON':'Нет полного сезона','ROLE_UP':'рост оценки','ROLE_DOWN':'снижение оценки','PLATEAU':'Плато','STALE':'давние наблюдения','SHOT_CONTEXT':'есть контекст бросков','NO_XG':'нет оценки сложности','DOB_UNKNOWN':'Нет даты рождения'}
grades={'A':'замер','B':'косвенные данные','C':'эксперт','D':'несколько признаков','E':'реконструкция'}
codes={'MAX':'Максимум скорости','COUNT':'Частота ускорений','EXPERT':'Экспертная оценка','PASS':'Передачи с объёмом','PCT_ONLY':'Только доля передач','STYLE_ONLY':'Описание стиля'}
prices=dict(agrees='Цена выше',close='Разница <10%',opposite='Цена ниже',term='Иной срок',status='Особый статус',rights='Разные права',two_way='Разный тип',age_at_signing='Разный возраст',missing='Нет суммы')
models=dict(A='А · старый запас',B='Б · перенос',path='В · траектория',age='Возраст и амплуа',signed_path='В · динамика',signed_age='Возраст · динамика',cap_A='Порог А',cap_B='Порог Б',cap_C='Порог В',zero='Без роста')
def tab(name,note,header,rows):
    cols=[x.split('~') for x in header.split('|')]
    rr=list(rows)
    assert len(set(q[0] for q in cols))==len(cols) and all(len(row)==len(cols) for row in rr),name
    book.append(dict(name=name,note=note,cols=cols,rows=rr))
def run():
    data=list(saved('Potential51'));curr=idx(data);pre=idx(saved('Potential50'))
    updated=idx(saved('Profiles51'));rost=idx(table('Roster'));sens=idx(saved('Sensitivity'))
    changes=defaultdict(list)
    for x in saved('Changes'):changes[x['id']].append(x)
    club=[x for x in data if active(x['league'])]
    def order(x):return (x['old_room']>=0,x['league'],x['old_room'],x['id'])
    def basic(x):return [x['name'],ls[x['league']],pos[x['position']],x['age']]
    h='Хоккеист~30|Лига~14|Амплуа~12|Лет~9'
    hdr=h+'|Сила v4~13~2|Порог v4~13~3|Запас v4~13~3|Сила v5~13~2|База v5~13~3|Поправка~13~3|Порог v5~13~3|Запас v5~13~3|Прогноз Δ3~15~2|П20 силы~12~2|П80 силы~12~2|Опора~11|Объяснение~44|Сезонов~12|Матчей за 5 лет~16|Игр в срезе~14|Мин за игру~14~2|Год старта сезона~16|Клуб~23|ID~18|rating_id~18|Источник~48'
    def main(x):
        i=x['id'];return basic(x)+[x[k] for k in ('v4','old_adjusted','old_room','level','base','delta','adjusted','room','expected3','p20','p80','confidence')]+[' · '.join(tags[a] for a in x['reason'].split('|'))]+[x[k] for k in ('years','history_gp','games','toi','latest')]+[rost[i]['game_club'],i,x['rating_id'],x['reference']]
    tab('U23','Возраст на 1 августа 2026 года. Первыми идут десять отрицательных остатков v4. Δ3 учитывает возможный спад.',hdr,(main(x) for x in sorted(club,key=order) if (x['age'] or 99)<23))
    tab('23–25','Запас и прогноз измерены в баллах силы. П20 и П80 описывают разброс результата за три сезона. Сортировка по старому дефициту внутри лиг.',hdr,(main(x) for x in sorted(club,key=order) if x['age_group']=='23–25'))
    for g,name in ((True,'Вратари'),(False,'Катание')):
        ks=['g_stick','g_behind_net','g_reaction','g_lateral','g_rebound_control','g_positioning','g_shot_read'] if g else ['speed','acceleration','agility']
        def line(x):
            i=x['id'];s=sens[i];p=updated[i]
            return basic(x)+[x['level'],x['room'],x['games'],x['toi']]+([x['starts'],x['shots']] if g else [])+sum(([int(prof[i][k]),int(p[k]),p['grades'][fields(x['position']).index(k)]] for k in ks),[])+[s['delta'],s['level_rank'],s['neutral_rank'],s['club'],i,x['reference']]
        desc='E — модельная подстановка. Δ — сдвиг силы при нейтральной замене только '+('игры клюшкой и за воротами. Пустые старты неизвестны.' if g else 'катания. Место по силе в клубе и амплуа, без тактики.')
        tab(name,desc,h+'|Сила~12~2|Запас~12~3|Игр в срезе~13|Мин за игру~13~2'+('|Стартов~12|Бросков~12' if g else '')+''.join('|'+m.labels[k]+' v4~20|'+m.labels[k]+' v5~20|Опора · '+m.labels[k]+'~22' for k in ks)+'|Δ замены~13~2|Место~12|Без E~12|Клуб~22|ID~18|Источник~45',(line(x) for x in sorted(club,key=lambda x:(x['league'],-x['level'])) if (x['position']=='G')==g))
    tab('Звёзды','32 разбора. Сезон в столбце — регулярный чемпионат, игры / очки у полевых или игры / процент отражений у вратарей. Прочерк означает пропуск.',
        h+'|Группа~23|Лига среза~15|Сила~11~2|Порог~12~3|Запас~12~3|Вывод~73~text|2023/24~27|2024/25~27|2025/26~27|Сильные стороны~42|Вес E, %~13|Источник~44|Доп. проверка~46|ID~17',
        (basic(curr[x['id']])+[x[k] for k in ('category','observed','strength','ceiling','room','reason','rs2023','rs2024','rs2025','best','reconstructed_weight','source','extra','id')] for x in saved('Cases')))
    tab('Рынок','Первый выше по внешнему признаку. Оклад КХЛ в рублях, нагрузка на потолок НХЛ в долларах. Отрицательный разрыв — ниже в игре. ВХЛ без пар.',
        'Первый~28|Второй~28|Лига~12|Амплуа~12|Сопоставление~20|Разрыв, баллы~15|Допуск ±~12|За допуском~14|Сумма 1~18~int|Сумма 2~18~int|Валюта~11|Внешний признак~26|Значение 1~15~3|Значение 2~15~3|Лет 1~10|Лет 2~10|Роль 1~11|Роль 2~11|До года 1~13|До года 2~13|Источник 1~45|Источник 2~45|ID 1~18|ID 2~18',
        ([x['name1'],x['name2'],ls[x['league']],pos[x['position']],prices[x['money']],x['gap'],x['margin'],'Да' if x['robust'] else 'Нет',x['amount1'],x['amount2'],x['currency'],{'votes':'Голоса','playoff_seconds_per_game':'Плей-офф, с/игру','playoff_start_share':'Плей-офф, доля стартов'}[x['signal']],x['signal1'],x['signal2'],int(x['age1']),int(x['age2']),x['role1'],x['role2'],val(x['end_year1']),val(x['end_year2']),x['source1'],x['source2'],x['first'],x['second']] for x in sorted(saved('PriceCheck'),key=lambda a:(a['money']!='agrees',a['gap']))))
    tab('Все профили','3 760 ID, 3 623 личности. Архив и НСА выделены отдельно. Порог v5.0 рассчитан при исходных навыках. Стартовый рейтинг вне тренировок не меняется.',hdr+'|Балл v4~12|Балл v5~12|Порог v5.0~14~3|Запас v5.0~14~3|Порог Б~13~3|Вес поздней поправки~15~pct|Статус~22|Изменения~48',
        (main(x)+[int(prof[x['id']]['overall']),x['overall'],pre[x['id']]['adjusted'],pre[x['id']]['room'],x['compare_B'],x['weight'],prof[x['id']]['status'],', '.join(a['label'] for a in changes[x['id']] if a['difference'])] for x in data))
    tab('Изменения','До и после по ID. Связанные записи имеют общий rating_id. Нулевой сдвиг отражает обновление основания. Вклад учитывает вес навыка.',
        'Хоккеист~28|Лига~14|Навык~26|Было~11|Стало~11|Δ навыка~13|Вклад в силу~15~2|Вес, %~11|Основа v4~14|Основа v5~14|Причина~25|Источник~48|ID~18|rating_id~18',
        ([x['name'],ls[x['league']],x['label'],x['previous'],x['current'],x['difference'],x['contribution'],x['weight'],x['old_grade'],x['grade'],codes[x['reason']],x['refs'],x['id'],x['rating_id']] for x in saved('Changes')))
    tab('Наблюдения','Исходные значения с единицами. Дата — публикация. Число эпизодов неизвестно для некоторых максимумов. Качественная оценка не измеряет скорость.',
        'Хоккеист~28|Навык~26|Публикация~16~date|Период~32|Наблюдение~25|Величина~14~3|Единица~25|Попытки~13|Удачные~13|Источник~55|ID~18|rating_id~18',
        ([curr[x['id']]['name'],m.labels[x['skill']],(date.fromisoformat(x['date'])-date(1899,12,30)).days,x['period'],codes[x['quality']],x['value'],x['unit'],x['episodes'],x['successful'],x['source'],x['id'],x['rating_id']] for x in saved('NewSources')))
    tab('Проверка','Пересечение контролей — новые личности в последнем завершённом сезоне. MAE и смещение в баллах. ρ — корреляция рангов Спирмена.',
         'Метод~25|Горизонт, лет~15|Контроль~23|Группа~13|Цель~23|Число~12|MAE~12~3|Смещение~14~3|ρ~12~3|Выше порога~15~pct|Минуты, n~13|Минуты, ρ~13~3|Действия, n~13|Действия, ρ~13~3',
         ([models[x['model']],x['horizon'],dict(both='Пересечение',ids='Личности',time='Последний сезон')[x['test']],ls.get(x['slice'],pos.get(x['slice'])),'Динамика' if x['target']=='change' else 'Прирост ≥ 0']+[x[k] for k in ('n','mae','bias','rank','above','role_n','role_rank','event_n','event_rank')] for x in sorted(saved('Validation'),key=lambda x:(x['test']!='both',x['slice']!='all',-x['horizon']))))
    tab('Блокировка','Только исторические старты с исчерпанным порогом А. Проверка при приросте от 1 балла, без статистики сезона 2026/27.',
         'Горизонт, лет~16|Контроль~23|Порог В~21|Наблюдений~17|Личностей~15|Любой рост~16|Рост от 1~15|Доля от 1~16~pct|Медиана Δ~17~2',
         ([x['horizon'],dict(both='Пересечение',ids='Личности',time='Последний сезон')[x['test']],'Открыт рост' if x['opened'] else 'Остался ноль']+[x[k] for k in ('starts','individuals','any_growth','at_least_one','share','median')] for x in sorted(saved('BlockedHistory'),key=lambda a:(a['test']!='both',-a['horizon']))))
    tab('Группы','Для неодинаковых выборок не суммируйте пересекающиеся категории. Нулевые остатки указаны для всей группы, включая ранее положительные.',
         'Лига~16|Амплуа~12|Возраст~13|Число~11|v4 ниже~13|v4 ноль~13|v4 от 0 до 1~15|Дефицит >5~15|Скрыто округлением~17|Открыт рост~14|Остался ноль~15|v5 ноль~12|v5 от 0 до 1~15|v5 выше~13|Сила v4~13~2|Сила v5~13~2|База~13~2|Порог~13~2|Запас~13~2|Прогноз Δ3~15~2',
         ([ls[x['league']],pos[x['position']],{'all':'Все','?':'Нет даты'}.get(x['ages'],x['ages'])]+[x[k] for k in ('n','old_room_negative','old_room_zero','old_room_small','old_room_deep','masked','opened','remained','room_zero','room_small','room_positive','v4_mean','level_mean','base_mean','adjusted_mean','room_mean','expected3_mean')] for x in saved('Groups51')))
    for name,g,ks in [('Полевые 28',False,m.SK),('Вратари 20',True,m.GK)]:
        tab(name,'Все ID. В каждой паре сначала исходная оценка v4, затем итоговая v5. Для v5.0 навыки совпадают с v4. Полные коды доказательств — Evidence.parquet.',
            h+'|ID~18|rating_id~18'+''.join('|'+m.labels[k]+' '+version+'~19' for k in ks for version in ('v4','v5')),
            (basic(x)+[x['id'],x['rating_id']]+[int(p[x['id']][k]) for k in ks for p in (prof,updated)] for x in data if (x['position']=='G')==g))
    summary=[[ls[x['league']],x['n'],x['old_room_negative'],x['opened'],x['remained'],x['room_zero'],x['overall_mean'],x['n80'],x['n85']] for x in saved('Groups51') if x['position']==x['ages']=='all' and active(x['league'])]
    with (L/'owner.json').open('w',encoding='utf-8') as f:json.dump(dict(summary=summary,book=book),f,ensure_ascii=False,allow_nan=False)
    print([(a['name'],len(a['rows'])) for a in book])
if __name__=='__main__':run()
