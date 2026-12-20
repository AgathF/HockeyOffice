from base import *
from panel import report,median
def cross():
    # A wider audit of overlapping seasons. FeatureSamples restricts us to known roles, not full lineups.
    pp=index(read('Profiles51'));b=defaultdict(dict)
    for x in read('FeatureSamples',V4.parent):
        r=x['rating_id']
        if r in pp and 2021<=x['year']<=2025 and x['lg'] in ('KHL','VHL','NHL','MHL') and x['metric'] in ('fo','blocks60','hits60','ice'):
            b[r,x['year'],x['lg']][x['metric']]=x
    data=[];seen=set()
    for (r,y,l),x in sorted(b.items(),key=lambda z:-z[0][1]):
        if not x.get('ice') or x['ice']['n']<10:continue
        for other in ['VHL','KHL','MHL','NHL']:
            if other<=l:continue
            u=b.get((r,y,other))
            if not u or not u.get('ice') or u['ice']['n']<10:continue
            for metric in ('fo','hits60','blocks60'):
                if metric not in x or metric not in u or (r,l,other,metric) in seen:continue
                q=x[metric];v=u[metric]
                if metric=='fo' and min(q['n'],v['n'])<30:continue
                seen.add((r,l,other,metric))
                data.append(dict(rating_id=r,position=pp[r]['position'],season=y,first=l,second=other,metric=metric,gp1=x['ice']['n'],gp2=u['ice']['n'],toi1=x['ice']['value'],toi2=u['ice']['value'],value1=q['value'],value2=v['value'],n1=q['n'],n2=v['n'],ref1=q['ref'],ref2=v['ref']))
    save('SharedLeagues',data)
    for a in ('KHL','MHL','NHL'):
        for m in ['hits60','blocks60','fo']:
            d=[x for x in data if x['first']==a and x['second']=='VHL' and x['metric']==m]
            if d:print('paired',a,m,len(d),median(x['value2']-x['value1'] for x in d))
def run():
    cross()
    inputs=[]
    for p in ([V4.parent/(s+'.jsonl') for s in ('SkillRules','SkillTrace','FeatureSamples')]+[V5/(s+'.jsonl') for s in ('Changes','NewSources','PriceCheck','PriceFacts')]+[PRE/'g01/games.csv',NHL/'NHL-Opening-v3/raw/v2/skills/box25.csv',NHL/'NHL-Opening-v3/raw/v2/skills/pbp25.csv',L/'guide.json']):
        inputs.append(dict(path=p.relative_to(ROOT).as_posix(),sha256=sha(p)))
    save('ModelInputs',inputs)
    cmp=index(read('ProfileComparison'));gaps=list(read('Gaps21'));prof=index(read('Profiles21'))
    reg=list(read('Registry21'));sigs=defaultdict(list);counts=defaultdict(Counter)
    for x in read('FactIndex21'):
        if x['novelty']=='check':continue
        sigs[key(x)].append(x)
        counts[x['skill']].update({x['kind']:1})
    panel={x['skill']:x for x in old('Skills48')}
    edits=list(read('Edits'));criteria=[]
    for sk,x in panel.items():
        stats=[y for y in gaps if y['skill']==sk];new=sum(y['added'] for y in stats);ch=sum(y['edits'] for y in stats)
        method,trust={
          'speed':('P90 на длинных рядах КХЛ с поправкой на арену. Подстановка E и проверка устойчивости.','Средняя для повторной скорости, шкала условна'),
          'shot_block':('На 60 минут, сопоставление с одноклубниками и амплуа в двух окнах. Ограничение ±1.','Низкая для качества блока'),
          'passing':('Доля успешных среди всех попыток в КХЛ. Сопоставление в двух окнах, предел ±1.','Низкая, нет давления и адресата'),
          'g_puck_freeze':('НХЛ, избыток фиксаций относительно xFreeze. Для просмотра три гипотезы ±1.','Низкая, больше остановок не всегда лучше')
        }.get(sk,('Сохранить v5.1. '+x['recommendation'],'Низкая, данных для поправки нет' if not new else 'Недостаточна для смены оценки'))
        criteria.append(dict(skill=sk,label=x['label'],role=x['role'],measure=x['measure'],constraint=x['caution'],method=method,trust=trust,model_sources=' '.join(sorted({code for z in edits if z['skill']==sk for code in z['source_id'].split()})),prior_type=x['evidence_type'],source21=' '.join(sorted({a['source_id'] for (r,s),ls in sigs.items() if s==sk for a in ls})),samples=sum(counts[sk].values()),new_pairs=new,gained_E=sum(y['gained_E'] for y in stats),left_E=sum(y['left_E'] for y in stats),edits=ch,**{t:counts[sk][t] for t in ['direct','tracking','proxy','expert','context']}))
    save('SkillGuide',criteria)
    changes=[]
    for x in edits:
        k=x['skill'];raw=x['denominator']
        n=f'{raw} игр' if k=='speed' else f'{round(raw/60)} мин' if k=='shot_block' else f'{raw} передач' if k=='passing' else f'{raw} бросков'
        changes.append(dict(**x,sample=n,effect=x['impact100']/100,minutes=cmp[x['rating_id']]['toi'],usage=cmp[x['rating_id']]['usage']))
    people=[]
    for x in read('People21'):
        u=cmp[x['rating_id']]
        people.append({**u,**x,'group20':{'none':'Нет связи','context':'Только контекст','signal':'Есть сведения'}[x['group20']],'usage':dict(lower='Нижняя треть',middle='Средняя треть',upper='Верхняя треть',short='До 10 игр',missing='Нет времени')[u['usage']]})
    gain=[];lookup={x['fact_key']:x for links in sigs.values() for x in links}
    for x in read('NewPairs'):
        y=lookup[x['example']]
        gain.append(dict(**x,value=y['value'] if y['value'] is not None else y['observation'],unit=y['unit'],denominator=y['denominator'],club=y['club'],season=y['season'],stage=y['stage'],src=y['source_id'],date=y['date'],method={'direct':'Действие','expert':'Эксперт','proxy':'Косвенно','tracking':'Телеметрия'}[x['primary']]))
    # One row per cell, even when there is no new observation.
    def joins():
        for d in read('Decisions'):
            k=key(d);added=sigs[k];s={x['source_id'] for x in added}
            yield dict(rating_id=k[0],skill=k[1],grade51=d['grade51'],n_rows=len(added),usable=sum(x['kind']!='context' for x in added),sources=' '.join(sorted(s)),kinds=' '.join(sorted({x['kind'] for x in added})),n_external=sum(x['novelty']=='new' and x['kind']!='context' for x in added),chosen=d.get('source_id'),candidate=d.get('confidence') or 'unchanged',changed=d['changed'],reason=d['note'] if d.get('source_id') else ('Только контекст.' if added and all(x['kind']=='context' for x in added) else 'Наблюдения оставлены для просмотра. Нет надёжного перевода в баллы.' if added else 'Нет новых данных для правки.'))
    save('DecisionSources',joins())
    tests=list(read('Validation21'))+list(read('SpeedTests'))+list(read('RoleTests'))+list(read('FaceoffTest'))
    for t in read('GoalieTest'):
        tests.append(dict(test=t['metric'],league='NHL',position='G',period='2023–24 → 2025',n=t['players'],unit='на 100 бросков',mae=t['model_mae_100'],mae_base=t['reference_mae_100'],gain=round(t['reference_mae_100']-t['model_mae_100'],5),correlation=t['corr']))
    save('AllTests',tests)
    for x in tests:x['period']=x['period'].replace('2024→2025','24/25 → 25/26').replace('2023–24 → 2025','23/24 + 24/25 → 25/26')
    chosen=[];seen=set()
    for x in sorted(gain,key=lambda z:(z['grade']!='E',not z['external'],z['confidence']=='low')):
        k=x['league'],x['skill'],x['src']
        if k not in seen:chosen.append(x);seen.add(k)
    sheets=[[x for x in read('Leagues21') if x['league']!='ALL'],sorted(reg,key=lambda x:(x['origin']=='2.0',-x['new_pairs'],x['source_id'])),people,
          sorted(changes,key=lambda x:(x['league'],-abs(x['delta']),x['name'])),[x for x in people if x['group20']!='Есть сведения'],gaps,criteria,chosen,
          [x for x in read('SpeedPanel') if x['games']>=10],list(read('ProfileExamples')),
          [x for x in read('ProfileGroups') if x['group']=='all'],[x for x in read('PairSimilarity') if x['group']=='all'],tests,
          [x for x in read('PriceAudit') if x['after']<0 or x['before']<0]]
    (L/'views.json').write_text(enc(sheets),encoding='utf8')
    for tbl,ls in [('Registry21',reg),('People21',people),('Changes',changes),('NewPairs',gain),('Gaps21',gaps),('First178',sheets[4]),('SkillGuide',criteria),('Leagues21',list(read('Leagues21'))),('Profiles21',[{k:v for k,v in x.items() if not k.startswith('raw_')} for x in prof.values()])]:
        allcols=dict.fromkeys(dict.fromkeys(k for row in ls for k in row))
        csvout(OUT/(tbl+'.csv'),({**allcols,**x} for x in ls))
    csvout(HERE/'coverage.csv',read('Leagues21'));csvout(HERE/'validation.csv',read('AllTests'))
    print('views',[len(x) for x in sheets])
    checkpoint('review')
if __name__=='__main__':run()
