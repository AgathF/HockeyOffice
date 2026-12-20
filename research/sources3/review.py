"""One-axis scenarios, named examples and descriptive comparison by role."""
from base import *
def clubs():
    vc={x['id']:x['name'] for x in csvin(RC/'VhlClubs.csv',';')}
    kc=[x['club'] for x in csvin(RC/'LeagueClubs.csv',';')]
    v={x['id']:vc[x['vhl']] for x in csvin(RC/'VhlReserve.csv',';')}
    k={x['id']:kc[int(x['club'])] for x in csvin(RC/'LeaguePlayers.csv',';') if x['club'].isdigit() and int(x['club'])<len(kc)}
    return {**v,**k}
def analyze():
    p=compact('Profiles6');r=compact('Ratings6');s=idx(rows('Skills6'),key)
    old=compact('Profiles51');weights={x['role']:json.loads(x['new']) for x in rows('Weights6')}
    roles=idx(rows('Roles6'),lambda x:(x['rating_id'],x['role']))
    club=clubs()
    def team(i):return p[i]['club'] or (club[p[i]['id']]+' · RC6' if p[i]['id'] in club else 'нет привязки')
    gp={frozenset((x['a'],x['b'])):x for x in load('GoaliesPairs')}
    nc={frozenset((x['left'],x['right'])):x for x in load('NhlCases')}
    cohort=compact('NhlCohort',T);g=compact('GrowthGrowth',T);allpairs=load('Pairs276');strict=[]
    def line(i):
        z=cohort[i]
        if z['ahl_gp'] and z['ahl_shots'] is not None:
            return f"АХЛ {z['ahl_shots']} броск. в створ за {z['ahl_gp']} игр ({z['ahl_shots']/z['ahl_gp']:.2f} за игру)"
        return z['other25'] or 'нет сопоставимого окна'
    for z in allpairs:
        i,j=z['rating_id_A'],z['rating_id_B'];ab=frozenset((i,j))
        for letter,id_ in zip('AB',(i,j)):
            z['team_'+letter]=team(id_)
            for k in ['age_checked','expected3','adjusted','headroom6','over_6']:z[k+'_'+letter]=g[id_][k]
        if not z['strict']:continue
        if z['position']=='G':
            d=gp[ab];a,b,c=d['comment'],d['decision'],d['anchors']
        elif ab in nc:
            d=nc[ab];a,b,c=d['contrast'],d['limit'],d['source']
        else:
            x,y=cohort[i],cohort[j]
            a=f"А · {line(i)}. Б · {line(j)}. Смены НХЛ {x['shifts'] or 0} и {y['shifts'] or 0}."
            if not x['ahl_gp'] or not y['ahl_gp']:b='Разные турниры. Без пересчёта частоты между лигами.'
            else:
                rates=[v['ahl_shots']/v['ahl_gp'] for v in (x,y)]
                b=('Чаще бросал А. ' if rates[0]>rates[1] else 'Чаще бросал Б. ' if rates[0]<rates[1] else 'Частоты совпали. ')+'Нет минут АХЛ и качества моментов. Сила броска и реализация не установлены.'
            c='NhlCohort · NhlAHL · PS-N7 · ProspectPlayers'
        z.update(contrast=a,limit=b,sources=c)
        strict.append(z)
    assert len(strict)==44 and len(gp)==11 and all('нет привязки' not in (x['team_A'],x['team_B']) for x in strict)
    assert len({x['rating_id_'+k] for x in allpairs for k in 'AB'})==190
    save('PairsDetail',allpairs);save('Strict44',strict)
    tables=[]
    for f in ('same_role','same_tactic'):
        groups=defaultdict(lambda:defaultdict(Counter))
        for x in load('RoleStrata'):groups[x['league'],x['position'],x['games']][x[f]].update(take(x,'n lt2 lt25'))
        for label in ('all','NHL_FD','G'):
            sub=[d for (lg,pos,_),d in groups.items() if label=='all' or (label=='NHL_FD' and lg=='NHL' and pos!='G') or (label=='G' and pos=='G')]
            both=[d for d in sub if d[0]['n'] and d[1]['n']]
            total=sum(d[0]['n']+d[1]['n'] for d in both)
            for match in [0,1]:
                n=sum(d[match]['n'] for d in sub)
                result=dict(group=label,field=f,same=match,pairs=n,common_population=total)
                for k in ('lt2','lt25'):
                    m=sum(d[match][k] for d in sub)
                    rate=sum((d[0]['n']+d[1]['n'])*d[match][k]/d[match]['n'] for d in both)/total
                    result.update({k:m,k+'_per10k':round(10000*m/n,3),k+'_std10k':round(10000*rate,3)})
                tables.append(result)
    save('RoleEffect',tables)
    print(tables[:2]);print(tables[6:8])
    # Each row changes at most one visible attribute, holding all other inputs fixed.
    variants=[]
    def add(i,k,new,action,source,fact,confidence,why):
        x=p[i];role=x['role'];pos=x['position'];base=r[i][k];step=new-base
        changes={}
        for label,key in [('overall',pos),('role',role)]:
            w=weights[key];a=roles[i,key]
            diff=w.get(k,0)*step/sum(w.values())
            changes[label+'_before']=a['v6']
            changes[label+'_after']=round(a['v6']+diff,4)
        w=weights[pos]
        raw=sum(r[i][key]*v for key,v in w.items())/sum(w.values())
        assert intmark(raw*100)==x['overall100']
        projected=intmark((raw+w.get(k,0)*step/sum(w.values()))*100)
        changes.update(overall_before=x['exact6'],overall_after=projected/100,card_before=x['overall'],card_after=(projected+50)//100)
        variants.append(dict(action=action,rating_id=i,name=x['name'],league=x['league'],club=team(i),position=pos,skill=k,label=s[i,k]['label'],
             before=base,variant=new,role=roles[i,role]['label'],**changes,source=source,fact=fact,confidence=confidence,reason=why))
    for x in load('ValidationReview'):
        i=x['rating_id']
        add(i,x['skill'],x['variant'],'Сверить источник',x['basis'],f"2022/23 · {x['games']} игр. В архиве {x['old_blocks']} блоков, в двух сверках {x['observed_blocks']}.",x['confidence'],x['reason'])
        assert all(abs(x[k]-variants[-1][k])<.0002 for k in ('role_after','overall_after','before','card_after'))
    for i,x in p.items():
        for k in x['lost_special'].split():
            if k not in ('reception','agility'):continue
            u=s[i,k]
            add(i,k,u['before'],'Проверить объединение','Skills6 · SkillTrace · Weights6',f"Основной компонент {u['raw51']:.2f}, координация {u['secondary_raw']:.2f}, её доля {u['secondary_share']:.1%}. Признаки {u['features51']}.",
              'Высокое по арифметике, низкое по навыку','Проба с прежним основным компонентом при неизменных весах роли. Это проверка чувствительности к смешиванию. Нет независимой шкалы. Не выделять специалиста отдельным правилом.')
    def hold(i,k,src,obs,why):add(i,k,r[i][k],'Оставить',src,obs,'Факт подтверждён, перенос не установлен',why)
    for z in load('NhlCases'):
        for i in [z['left'],z['right']]:
            k={'N3-012':'faceoff','N3-050':'long_shot','N3-006':'finishing'}[z['source'].split('/')[0]]
            hold(i,k,z['source'],z['contrast'],z['limit'])
    # Key each case by its reviewed sources. A single feed may cover more than one question.
    goalie_questions={
        'G3-N7 G3-WO G3-GU G3-GS':'g_rebound_control','G3-U17 G3-VB NetHistory':'g_balance',
        'G3-MH G3-MX NetHistory':'g_puck_freeze','G3-N7 G3-KS G3-KF G3-BW':'g_rebound_control',
        'NetHistory G3-VO G3-VP':'g_pads','G3-K1 G3-KX':'g_stick','G3-U17 NetHistory':'g_behind_net',
        'G3-K1':'g_stick','NetHistory':'g_stick'}
    for z in load('GoaliesPairs'):
        if z['anchors']=='G3-N7':
            k='g_hands' if 'ловушк' in z['decision'] else 'g_rebound_control'
        else:k=goalie_questions[z['anchors']]
        for i in [z['a'],z['b']]:
            hold(i,k,z['anchors'],z['comment'],z['decision'])
    for z in load('YouthSeasons'):
        if z['novelty']=='derived' and z['season']==2025 and z['stage']=='REG':
            hold(z['rating_id'],'shot_block',z['source'],f"МХЛ · {z['blocks']} блоков за {z['games']} игр. Среднее время {z['mean_seconds']} с.",
                'Восстановлена привязка. До оценки на уровне ВХЛ нужны данные о роли и числе угроз.')
    for x in load('Evidence'):
        if x['source']=='PS3-REC':hold(x['rating_id'],'reception',x['source'],x['reason'],'Проверить на современной разметке приёма под давлением.')
    assert len([z for z in variants if z['action']=='Проверить объединение'])==24
    print('Options',Counter(x['action'] for x in variants),Counter(x['action'] for x in variants if x['card_before']!=x['card_after']))
    save('Options',variants)
    for name,items in [('Options',variants),('Strict44',strict),('Registry',load('Registry')),('GapMap',load('GapMap')),('Pairs276',allpairs),('Coverage',load('Coverage'))]:
        outcsv(O/('HockeyOffice-'+name+'-v3.csv'),items)
if __name__=='__main__':analyze()
