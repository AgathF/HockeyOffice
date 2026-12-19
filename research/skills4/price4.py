"""Audit only. Read final ratings without feeding prices or votes back into them."""
from collections import defaultdict
import json
from itertools import combinations
from argparse import ArgumentParser
from inputs4 import load,L,Q,csvout,index,people

KEYS={'F':'passing finishing off_puck hockey_sense puck_battle'.split(),
      'D':'positioning stick_check shot_block passing puck_battle'.split(),
      'G':'g_positioning g_reaction g_rebound_control g_shot_read g_lateral'.split()}

def f(x):return float(x)if x!='' else None

def rank(data,col):
    # Equal values share a mid-rank. Missing values are excluded from both rank and N.
    valid=[r for r in data if r.get(col) not in ('',None)]
    for r in valid:
        v=float(r[col]);r[col+'_rank']=.5+sum(float(t[col])>v for t in valid)+.5*sum(float(t[col])==v for t in valid)
        r[col+'_n']=len(valid)

def qualified(r):
    return r['id'] not in Q and bool(r['age']) and int(r['regular_gp'] or 0)>=(10 if r['position']=='G' else 20)

def comparable(a,b):
    if not qualified(a) or not qualified(b) or a['rating_id']==b['rating_id']:return False
    if abs(int(a['age'])-int(b['age']))>6:return False
    if max(int(a['regular_gp']),int(b['regular_gp']))>2*min(int(a['regular_gp']),int(b['regular_gp'])):return False
    if a['position']!='G' and a['rs_seconds_per_game'] and b['rs_seconds_per_game']:
        if abs(float(a['rs_seconds_per_game'])-float(b['rs_seconds_per_game']))>300:return False
    roles={a['role'],b['role']}
    return not ('C' in roles and roles.intersection({'R','L','RW','LW'}))

def external(a,b):
    if a['series'] and (a['series'],a['nomination'])==(b['series'],b['nomination']) and a['votes'] and b['votes']:
        return 'votes' if a['votes']!=b['votes'] else None
    col,delta=('playoff_start_share',.15)if a['position']=='G' else ('playoff_seconds_per_game',60)
    if a[col] and b[col] and abs(float(a[col])-float(b[col]))>=delta:return col
    return None

def cost(a,b):
    if not a['value'] or not b['value']:return 'missing'
    if a['kind']=='ELC' or b['kind']=='ELC' or '1' in (a['medical_hold'],b['medical_hold']):return 'status'
    if a['one_way'] and b['one_way'] and a['one_way']!=b['one_way']:return 'two_way'
    if a['kind'] and b['kind'] and ('two-way' in (a['kind'],b['kind'])) and a['kind']!=b['kind']:return 'two_way'
    if a['end_year'] and b['end_year'] and abs(int(a['end_year'])-int(b['end_year']))>3:return 'term'
    if a['rights'] and b['rights'] and a['rights']!=b['rights']:return 'rights'
    if a['age_at_signing'] and b['age_at_signing'] and abs(int(a['age_at_signing'])-int(b['age_at_signing']))>6:return 'age_at_signing'
    if int(a['value'])*10>=11*int(b['value']):return 'agrees'
    if int(b['value'])*10>=11*int(a['value']):return 'opposite'
    return 'close'

def margin(x):return 2 if int(x['regular_gp'])>=(25 if x['position']=='G' else 40) else 4

def different_usage(a,b):
    # Post-hoc diagnostic. No removal from the frozen sample.
    if not a['draws_per_game'] or not b['draws_per_game']:return False
    x,y=sorted((float(a['draws_per_game']),float(b['draws_per_game'])))
    return x<=3 and y>=7

def intervals(data,post):
    """Conservative sensitivity using all current per-skill ranges, not independent samples."""
    def read(name):
        with (L/(name+'.jsonl')).open(encoding='utf-8-sig')as f:
            for line in f: yield json.loads(line)
    weights={r['key']:json.loads(r['weights']) for r in read('SkillRules')}
    trace=defaultdict(dict)
    for r in read('SkillTrace'):trace[r['rating_id']][r['skill']]=r
    for i,x in data.items():
        t=trace[x['rating_id']];pos=x['position']
        w={k:by_pos[pos] for k,by_pos in weights.items() if pos in by_pos}
        assert sum(w.values())==100
        assert all(t[k]['game']==int(post[i][k])for k in w),i
        for bound in ('low','high'):
            x['overall_'+bound]=round(sum(t[k][bound]*v for k,v in w.items())/100,2)
        x['role_without_E']=int(all(t[k]['grade']!='E' for k in KEYS[pos]))

def pair(a,b,k,pre,post):
    if float(a[k])<float(b[k]):a,b=b,a
    assert a['league']==b['league'] and a['position']==b['position'] and a['metric']==b['metric']
    i,j=a['id'],b['id']
    group=a['group'] if a['group']==b['group'] else 'mixed'
    money=cost(a,b);confirmed=bool(a['confirmed']=='1' and b['confirmed']=='1')
    rr=dict(league=a['league'],position=a['position'],split=group,first=i,second=j,name1=a['name'],name2=b['name'],
            signal=k,signal1=f(a[k]),signal2=f(b[k]),amount1=f(a['value']),amount2=f(b['value']),
            money=money,confirmed_pair=int(confirmed),age1=a['age'],age2=b['age'],regular_gp1=a['regular_gp'],
            regular_gp2=b['regular_gp'],playoff_gp1=a['playoff_gp'],playoff_gp2=b['playoff_gp'],
            known_signing_ages=int(bool(a['age_at_signing'] and b['age_at_signing'])),
            known_rights=int(bool(a['rights'] and b['rights'])),sum_margin=margin(a)+margin(b),
            draws_per_game1=a['draws_per_game'],draws_per_game2=b['draws_per_game'],
            role_warning=int(different_usage(a,b)),opening_pair=int(a['scope']=='1' and b['scope']=='1'))
    if 'overall_high' in a:
        rr.update(disjoint_after=int(a['overall_high']<b['overall_low']),
                  role_without_E=int(a['role_without_E'] and b['role_without_E']))
    for stage,t in [('before',pre),('after',post)]:
        u,v=t[i],t[j]
        gap=int(u['overall'])-int(v['overall'])
        all_below=all(float(u[c])<float(v[c]) for c in KEYS[a['position']])
        for col,val in [('overall1',u['overall']),('overall2',v['overall']),('gap',gap),
                        ('inversion',int(gap<0)),('review',int(gap<=-3)),
                        ('robust',int(gap < -rr['sum_margin'])),('all_below',int(all_below))]:
            rr[stage+'_'+col]=val
    return rr

def status(row,post):
    a=post[row['first']];b=post[row['second']]
    action='проверка без изменения контрактов'
    if row['after_gap']>=0 and row['before_gap']<0:
        result='порядок восстановлен'
        action='повторный расчёт спортивных навыков'
    elif row['after_gap']>=0:result='нужна проверка' if row['after_all_below'] else 'противоречие устранено'
    elif row['after_gap']>=-2:result='не хватает данных'
    else:result='нужна проверка'
    if row['signal']=='votes':reason='Приоритет в голосовании за сезон, проверка веса подтверждённых действий'
    elif row['signal']=='playoff_start_share':reason='Доля стартов в плей-офф зависит от партнёра по бригаде и числа матчей команды'
    else:reason='Больше минут в плей-офф, возможны спецбригады, овертаймы и состав соперников'
    if row['money']!='agrees':reason+=' · согласованного ценового сигнала нет'
    if not row['after_robust']:reason+=' · разрыв не больше суммарного сценарного допуска'
    if row['after_all_below']:reason+=' · отставание во всех пяти проверяемых навыках'
    delta={k:int(a[k])-int(b[k]) for k in KEYS[row['position']]}
    if row['role_warning']:
        reason+=' · разная роль на точке'
        if row['after_gap']<0 and 'nhl8479525' in (row['first'],row['second']):
            reason+=' · переход Колтона на край подтверждён до среза'
            result='обоснованное исключение'
    if row['first']=='vhl23638' and row['second']=='vhl24806' and row['after_gap']<0:
        reason+=' · признание Шалагина другими игроками и более сильная регулярка'
        result='обоснованное исключение'
    if row['first']=='sim100098' and row['second']=='sim100084':
        reason+=' · обратный порядок по предотвращённым голам в регулярке'
    if row['first']=='sim100036' and row['second']=='khl17695':
        reason+=' · проверен выбор между первичными и всеми передачами при разном объёме практики'
    if row['before_gap']!=row['after_gap']:
        action='повторный расчёт спортивных навыков без ценовой надбавки'
    return dict(league=row['league'],position=row['position'],first=row['first'],second=row['second'],
                name1=row['name1'],name2=row['name2'],split=row['split'],signal=row['signal'],
                money=row['money'],before_gap=row['before_gap'],after_gap=row['after_gap'],
                robust=row['after_robust'],reason=reason,action=action,status=result,
                differences=' | '.join(k+' '+format(v,'+d')for k,v in delta.items()),
                personal1=a['personal'],personal2=b['personal'])

def summary(pairs):
    groups={'all':lambda r:True,'expert':lambda r:r['signal']=='votes',
            'no_price':lambda r:r['money']=='missing','opposite_price':lambda r:r['money']=='opposite',
            'aligned':lambda r:r['money']=='agrees','club_aligned':lambda r:r['money']=='agrees' and r['confirmed_pair'],
            'expert_aligned':lambda r:r['signal']=='votes' and r['money']=='agrees',
            'opening_aligned':lambda r:r['opening_pair'] and r['money']=='agrees',
            'usage_aligned':lambda r:not r['role_warning'] and r['money']=='agrees'}
    for league in ('KHL','VHL','NHL'):
        data=[r for r in pairs if r['league']==league]
        for pos in ('all','F','D','G'):
            for split in ('all','audit','holdout','mixed'):
                selected=[r for r in data if (split=='all' or split==r['split']) and (pos=='all' or pos==r['position'])]
                for group,pred in groups.items():
                    subset=[r for r in selected if pred(r)]
                    row=dict(league=league,position=pos,split=split,group=group,n=len(subset))
                    for phase in ('before','after'):
                        for k in ('inversion','review','all_below','robust'):
                            row[phase+'_'+k]=sum(r[phase+'_'+k] for r in subset)
                        row[phase+'_rate']=round(row[phase+'_inversion']/len(subset),6) if subset else None
                    if subset and 'disjoint_after' in subset[0]:
                        row['after_disjoint']=sum(r['disjoint_after']for r in subset)
                        row['after_all_below_no_E']=sum(r['after_all_below'] and r['role_without_E'] for r in subset)
                    yield row

def save(name,rows):
    fields=list(dict.fromkeys(k for r in rows for k in r))
    csvout(name,rows,fields)

def report(summary_rows,pairs,audit):
    rows=['# G3.4.2 · Независимая сверка силы',
          '',
          'Меньший рейтинг у игрока с более сильным внешним сигналом считается инверсией. '
          'Одинаковый рейтинг не даёт инверсии. Проценты отражают пары, многие из которых имеют общих участников. '
          'Цена указывает на оклад без рекламы в КХЛ и на cap hit в НХЛ.',
          '',
          '| Лига | Набор | Сигнал | Пар | Инверсий до | После | Вне допуска | По всем пяти |',
          '|---|---|---|---:|---:|---:|---:|---:|']
    labels={'all':'все спортивные','expert':'голосование','aligned':'цена и спорт',
            'club_aligned':'суммы обоих клубов и спорт','expert_aligned':'цена и голоса',
            'no_price':'нет пары сумм','usage_aligned':'без явной разницы на точке'}
    for r in summary_rows:
        if r['position']!='all' or r['group'] not in labels or r['split']=='mixed':continue
        if r['split']!='all' and r['group'] not in ('aligned','all'):continue
        values=[r['league'],{'all':'вся выборка','audit':'первый проход','holdout':'контроль'}[r['split']],
                labels[r['group']],r['n']]
        for key in ('before_inversion','after_inversion','after_robust','after_all_below'):
            values.append(r[key] if r['n'] else '—')
        rows.append('| '+' | '.join(map(str,values))+' |')
    rows.extend(['','## Наибольшие расхождения по лигам',
                 '',
                 'Сначала показаны пары с согласованным направлением цены и спорта, затем с любым внешним сигналом. '
                 'Отрицательное значение означает, что первый хоккеист уступает второму по общей силе. '
                 'Подробности и ссылки на договоры и голосования доступны по ID в PriceAudit.',
                 '',
                 '| Лига | Пара | Основание | Цена | Разрыв до | После |',
                 '|---|---|---|---|---:|---:|'])
    for lg in ('KHL','VHL','NHL'):
        selected=[x for x in pairs if x['league']==lg and x['after_gap']<0]
        top=[x for x in selected if x['money']=='agrees'][:4]
        for x in top+[y for y in selected if y not in top][:3]:
            unit={'votes':'баллы','playoff_seconds_per_game':'с/игру','playoff_start_share':'доля стартов'}[x['signal']]
            price={'agrees':'поддерживает','opposite':'противоречит'}.get(x['money'],'—')
            rows.append(f"| {lg} | {x['name1']} / {x['name2']} | {unit} {x['signal1']:g} и {x['signal2']:g} | {price} | {x['before_gap']} | {x['after_gap']} |")
    rows.extend(['','## Лауреаты и участники голосований',
                 '',
                 'Процентиль в амплуа среди прошедших порог матчей регулярки. Выше означает сильнее. Баллы разных номинаций напрямую не сопоставляются.',
                 '',
                 '| Лига | Хоккеист | Номинация | Баллы | Рейтинг | Процентиль |',
                 '|---|---|---|---:|---:|---:|'])
    for x in sorted((a for a in audit if a['series']),key=lambda r:(r['league'],r['nomination'],-int(r['votes'] or 0))):
        rows.append(f"| {x['league']} | [{x['name']}]({x['votes_url']}) | {x['nomination']} | {x['votes'] or '—'} | {x['after']} | {x.get('percentile','—')} |")
    (L/'PriceReview.md').write_text('\n'.join(rows)+'\n',encoding='utf8')

def build(first=False):
    pre=index(load(L/'FirstProfiles.csv'))
    post=pre if first else index(load(L/'Profiles.csv'))
    data=index(load(L/'PriceEvidence.csv'))
    assert set(pre)==set(post)==set(data)==set(people)
    if not first:intervals(data,post)
    groups=defaultdict(list);votes=defaultdict(list)
    for i,r in data.items():
        if first and r['group']!='audit':continue
        assert r['rating_id']==pre[i]['rating_id']==post[i]['rating_id']
        assert r['position']==post[i]['position'] and r['league']==post[i]['league']
        r.update(before=int(pre[i]['overall']),after=int(post[i]['overall']),personal=post[i]['personal'],scope=post[i]['scope'],
                 qualified=int(qualified(r)),role_checked=int(r['role'] in ('D','G','C','L','R','RW','LW')))
        groups[r['league'],r['position']].append(r)
        if r['series']:votes[r['series'],r['nomination'],r['position']].append(r)
    for group in votes.values():rank(group,'votes')
    pairs=[];audit=[]
    for group in groups.values():
        core=[a for a in group if qualified(a)]
        rank(group,'value')
        for k in ('before','after','playoff_seconds_per_game','playoff_start_share'):rank(core,k)
        for a in core:a['percentile']=round(100*(a['after_n']+.5-a['after_rank'])/a['after_n'],2)
        audit.extend(group)
        candidates=[r for r in core if r['votes'] or r['playoff_seconds_per_game'] or r['playoff_start_share']]
        for a,b in combinations(candidates,2):
            if not comparable(a,b):continue
            k=external(a,b)
            if k:pairs.append(pair(a,b,k,pre,post))
    assert len({tuple(sorted([r['first'],r['second']]))for r in pairs})==len(pairs)
    pairs.sort(key=lambda r:(r['league'],r['after_gap'],r['first'],r['second']))
    findings=[status(r,post) for r in pairs if any(r[k] for k in ('before_inversion','after_inversion','before_all_below','after_all_below'))]
    summary_rows=list(summary(pairs))
    if first:
        if (L/'PriceInitialPairs.csv').exists():
            saved=list(load(L/'PriceInitialPairs.csv'))
            assert {(r['first'],r['second'],int(r['before_gap'])) for r in saved}=={(r['first'],r['second'],r['before_gap']) for r in pairs}
        save('PriceInitialPairs',pairs)
    else:
        saved=list(load(L/'PriceInitialPairs.csv'))
        assert {(r['first'],r['second'],int(r['before_gap'])) for r in saved}=={(r['first'],r['second'],r['before_gap']) for r in pairs if r['split']=='audit'}
        save('PriceAudit',audit);save('PricePairs',pairs);save('PriceCorrections',findings)
        save('PriceSummary',summary_rows)
        report(summary_rows,pairs,audit)
    for r in summary_rows:
        if r['split']=='all' and r['position']=='all' and r['group']!='opposite_price':
            print(*(r[k]for k in ('league','group','n','before_inversion','after_inversion','after_robust','after_all_below')))
    for lg in ('KHL','VHL','NHL'):
        for r in [r for r in pairs if r['league']==lg][:3]+[r for r in pairs if r['league']==lg and r['money']=='agrees'][:3]:
            print(*(r[k]for k in ('league','first','name1','name2','second','after_gap','signal','signal1','signal2','regular_gp1','regular_gp2','money')))
if __name__=='__main__':
    args=ArgumentParser()
    args.add_argument('--first',action='store_true')
    build(args.parse_args().first)
