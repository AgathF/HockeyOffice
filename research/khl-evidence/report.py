"""Cross-league index, gap register, provenance and independent review."""
from facts import *
from urllib.parse import urlsplit
from collections import defaultdict
import platform

webrows=[x for x in observed if x['status']=='web']
new=defaultdict(list)
previous=defaultdict(list)
hist=defaultdict(list)
for z in observed:new[z['rating_id']].append(z)
for z in prior:previous[z['rating_id']].append(z)
for z in history:hist[z['rating_id']].append(z)
gcount=Counter(k[0] for k in games)
def joined(items):return ' | '.join(sorted(set(items)))
def speedrows(k):return [z for z in new[k] if z['metric']=='speed_max']
def tier(r):
    s=speedrows(r)
    if not s:return None
    if max(z['season'] for z in s)>=2022:return '2022–26'
    if any('www.khl.ru' in z['url'] for z in s):return 'Архив КХЛ'
    return 'Архив СМИ'
def row(x):
    r=x['rating_id']
    h=hist[r]
    w=[z for z in new[r] if z['status']=='web']
    t=sorted({z['team'] for z in h if z['season']==2025 and z['team']})
    flag='Проверить ID' if x['id'] in holds else ('Новые сведения' if w else 'Только смены из архива' if new[r] else 'Нет новых данных')
    sr=sorted(speedrows(r),key=lambda z:(z['season'],z['published'] or ''),reverse=True)
    gp=[z for z in w if z['metric']=='g_stick_pass_pct']
    return dict(**baseline(x),clubs25=' / '.join(t),result=flag,history_rows=len(h),games=gcount[r],
        prior_khl=sum(z['observed_league']=='KHL' for z in previous[r]),web=len(w),
        direct=sum(z['kind']=='direct' for z in w),indirect=sum(z['kind']=='indirect' for z in w),
        expert=sum(z['kind']=='expert' for z in w),shift_boxes=len(new[r])-len(w),
        metrics=joined(z['metric'] for z in new[r]),speed_window=tier(r),
        latest_peak=sr[0]['value'] if sr else None,peak_period=sr[0]['period'] if sr else None,
        peak_url=sr[0]['url'] if sr else None,stick_pass_windows=len(gp) if x['position']=='G' else None,
        behind_episodes=sum(z['metric'].startswith('g_behind_net') for z in w) if x['position']=='G' else None)
index=[row(x) for x in khl.values()]
save('Registry554',index)
others=[row(x) for lg in ('VHL','NHL') for x in per_league[lg].values()]
save('OtherLeagues',others)
save('LinkedKHL',[x for x in others if x['history_rows'] or x['prior_khl'] or x['web'] or x['games']])
save('MissingSeasons',[x for x in saved('MissingSeasons') if x['rating_id'] in set(khl)|set(per_league['NHL'])|set(per_league['VHL'])])
save('Evidence51',(dict(profile=x['id'],rating_id=r,skill=k,label=z['label'],grade=z['grade51'],features=z['features'],extra=z['extra'],ref=z['ref'])
     for r,x in khl.items() for k,z in ev[r].items()))
def gaps():
    for x in index:
        r=x['rating_id']
        for k in split(x['missing']):
            found=[]
            status='Нет прямого подтверждения'
            if k=='speed':
                found=speedrows(r)
                if found:status='Есть замер в окне 2022–26' if tier(r)=='2022–26' else 'Только архивный замер'
            elif k in ('g_stick','g_behind_net'):
                found=[z for z in new[r] if z['metric'].startswith(k)]
                if found:status='Есть точные передачи и попытки' if any(z['metric']=='g_stick_pass_pct' for z in found) else 'Без полного числа возможностей'
            else:
                mm={'acceleration':['accel_gt_0p5','skating_review'],'agility':['skating_review'],
                    'endurance':['game_distance_m','distance_m','game_shifts'],'long_shot':['shot_kmh'],
                    'net_front':['screens'],'puck_battle':['battles_won'],'passing':['passes','pass_pct','advancing_pass_m'],
                    'finishing':['xg','scored_shot_probability'],'off_puck':['received_passes'],'positioning':['pk_seconds_per_game']}
                found=[z for z in new[r] if z['metric'] in mm.get(k,[])]
                if found:status='Есть контекст для разбора'
            yield dict(rating_id=r,name=x['name'],skill=k,label=ev[r][k]['label'],baseline='E',status=status,
                       evidence_ids=joined(z['fact_id'] for z in found))
save('Gaps',gaps())
save('Speed425',(x for x in index if x['speed']=='E'))
save('Goalies56',(x for x in index if x['position']=='G'))
save('Feedback',(dict(**take(x,'name club position id rating_id clubs25'),reviewer='',build='',game_date='',category='',skill='',role='',scouting='',episode='',expected='',actual='',attachment='') for x in index))
# Only the contested metric is held back. Do not lose unrelated data from the same source.
for r,metric,a,b,pct,ref in [
    ('sim100147','passes',1037,1250,85.8,'2023/01/11/508161'),('khl25404','battles_won',220,408,43.9,'2023/01/11/508161'),
    ('nhl8481721','battles_won',276,459,50.3,'2023/01/11/508161'),('sim100294','battles_won',51,114,47.7,'2022/10/05/503298'),
    ('nhl8478905','g_stick_pass_pct',284,341,83.6,'2024/01/26/526755')]:
    issue(r,2023 if r=='nhl8478905' else 2022,'REG',metric,f'{a}/{b} = {100*a/b:.2f}%, опубликовано {pct}%',
          'https://www.khl.ru/news/'+ref+'.html','В v5.1 сохранена дробь. Без нового зачёта' if r=='nhl8478905' else 'Исключено из добавлений')
issue('sim100068',2025,'PO','bursts32','В тексте больше девяти, в таблице 9','https://www.khl.ru/news/2026/03/25/560007.html','Не присваивать точное число')
issue('grudinin',2023,'REG','club_gp','History содержит только 3 игры за ЦСКА. Клубная карточка подтверждает ещё 50 за Северсталь. Переход подтверждён КХЛ.',
      'https://severstalclub.ru/team-roster/grudinin-vladimir-f3cf491dac/ | https://www.khl.ru/news/2023/12/16/524556.html','Учтён пик Северстали. Перепроверить пропущенный отрезок до G3.4.4')
for z in records:
    if z['duplicate'] and z['feed'] in newfiles:issue(z['rating_id'],z['season'],z['stage'],z['metric'],'Повтор максимума в той же регулярке' if z['metric']=='speed_max' else 'Повтор той же выборки после уточнения округления',z['url'],'Исключено из прироста')
    if z['feed']=='pk' and z['rating_id']!='sim100222':issue(z['rating_id'],2025,'PO','assists / TOI',z['note'],z['url'],'Сохранено только время в меньшинстве')
save('Conflicts',issues)
save('Duplicates', (dict(**take(z,'rating_id name season stage metric feed fact_id url'),same_as=z['overlap'],
    reason='Параллельный импорт одной строки v3 и v5.1' if z['feed'] not in newfiles else 'Совпадение пика или повторное округление') for z in records if z['duplicate']))
def summary(lg,ps):
    rs=set(ps)
    ws=[x for x in webrows if x['rating_id'] in rs]
    def people_n(q):return len({z['rating_id'] for z in q})
    return dict(group=lg,players=len(rs),web=people_n(ws),**{k:people_n(x for x in ws if x['kind']==k) for k in ('direct','indirect','expert')},
        recovered=sum(any(z['status']=='recovered' for z in new[r]) for r in rs),
        combined=sum(bool(new[r]) for r in rs),no_new=sum(not new[r] for r in rs),
        E_speed=sum(grade(r,'speed')=='E' for r in rs),
        gap_22_26=sum(grade(r,'speed')=='E' and tier(r)=='2022–26' for r in rs),
        gap_archive=sum(grade(r,'speed')=='E' and tier(r) in ('Архив КХЛ','Архив СМИ') for r in rs),
        remaining_speed=sum(grade(r,'speed')=='E' and not tier(r) for r in rs),
        E_stick=sum(grade(r,'g_stick')=='E' for r in rs),
        E_behind=sum(grade(r,'g_behind_net')=='E' for r in rs))
summaries=[summary(lg,ps) for lg,ps in per_league.items()]
for name,cond in [('F',lambda x:x['position']=='F'),('D',lambda x:x['position']=='D'),('G',lambda x:x['position']=='G'),
 ('Нижняя треть v4',lambda x:x['bottom_v4']),('До 23 лет',lambda x:x['age']!=None and x['age']<=22),
 ('Полевые < 10 мин',lambda x:x['position']!='G' and x['toi25'] and x['toi25']<10),
 ('Вратари 1–20 игр',lambda x:x['position']=='G' and 0<x['gp25']<=20)]:
    summaries.append(summary(name,[x['rating_id'] for x in index if cond(x)]))
save('Coverage',summaries)
for x in summaries:print(list(x.values()))
