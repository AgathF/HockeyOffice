"""Additional public MHL and NMHL season splits. Data and URL keys are private."""
from base import *
def run():
    p=compact('Profiles6');audit=idx(csvin(RC/'VhlAudit.csv',';'),'id')
    former=defaultdict(list)
    for x in csvin(W/'JuniorRecords.csv'):
        if x['feed']=='SM':former[x['player_id'],x['source_season'][:4]].append(x)
    known={(z['id'],int(z['season']),z['observedLeague'],z['stage'],z['team']):z for z in csvin(W/'RuSeasons.csv')}
    archive={('vhl'+z['id'],int(row[0]),z['lg'],row[1],row[2]) for path in (W/'ru4input').glob('MHL*.jsonl') for z in rows(path.stem,path.parent) for row in z['s']}
    data=[];new=[];reg={};seen=set()
    for x in csvin(L/'youth.tsv','\t'):
        i=x['id'];y=int(x['season']);lg=x['lg'];stage=x['stage'];a=audit[i]
        assert p[i]['id']==i and p[i]['position']==x['pos'] and a['birth']==x['dob'] and x['url'].endswith('/'+i[3:]+'/')
        tokens=lambda s:s.lower().replace('ё','е').split()[:2]
        assert tokens(x['name'])==tokens(a['fullName']) and stage in ('REG','PO','PI') and 2020<=y<=2025
        code=(i,y,lg,stage,x['club'])
        assert code not in seen,code
        seen.add(code);v=x['stats'].split()
        assert len(v)==27
        n,g,ast,pt,pim,shots,fo,win=map(lambda k:int(v[k]),(1,2,3,4,8,15,18,19))
        assert n>0 and g+ast==pt and 0<=g<=shots and 0<=win<=fo
        toi=None
        if ':' in v[21]:
            mm,ss=map(int,v[21].split(':')); assert 0<=ss<60
            toi=mm*60+ss or None
        # FHR pages repeat zeros in whole groups of event fields. Absence of tracking is unknown.
        hit,blk,tk,it=[int(z) if lg=='MHL' and z!='-' else None for z in v[23:]]
        src='Y3-'+lg+'-'+i[3:]
        prev=former[i,x['season']] if lg=='MHL' and stage=='REG' else []
        history=' / '.join(str(z['games']) for z in prev)
        kind='mirror' if code in known else 'derived' if code in archive else 'fact'
        if kind=='mirror':
            old=known[code]
            if any(old[k] and int(old[k])!=b for k,b in [('gp',n),('goals',g),('shots',shots),('draws',fo),('drawsWon',win)]):kind='context'
        data.append(dict(novelty=kind,rating_id=i,name=p[i]['name'],position=x['pos'],observed_league=lg,season=y,stage=stage,
            club=x['club'],number=v[0],games=n,goals=g,assists=ast,pim=pim,shots=shots,draws=fo or None,wins=win if fo else None,
            mean_seconds=toi,hits=hit,blocks=blk,takeaways=tk,intercepts=it,prior_partial_gp=history,source=src,url=x['url']))
        reg[src]=dict(source=src,url=x['url'],version='2026-12-20 · сезоны до 2025/26 включительно',access='Открытая карточка '+lg+', ID + ФИО + дата рождения + амплуа',license='Открытая лицензия не указана. Локальная сверка',unit='Голы, броски, точка, секунды, события',denominator='Клуб, сезон, стадия. Броски, вбрасывания или матчи',limitation='Не суммировать с частичными протоколами. У НМХЛ исключены сомнительные нули. Нет пересчёта между лигами.')
        def add(k,val,unit,den,desc):
            if den and val is not None:new.append(dict(rating_id=i,skill=k,value=val,unit=unit,n=den,source=src,kind=kind,reason=f"{lg} {y}/{(y+1)%100} {stage} · {x['club']}. "+desc))
        add('finishing',g,'голы / броски',shots,'Все зарегистрированные броски. Сравнение без поправки на качество.')
        add('faceoff',win,'победы / попытки',fo,'Только при участии на точке.')
        add('discipline',pim,'штрафные минуты / матчи',n,'Частота штрафов зависит от роли и тяжести нарушения.')
        if toi:add('endurance',toi,'средние секунды на льду / игра',n,'Среднее на указанном числе игр. Нагрузка, физическая готовность отдельно не измерена.')
        if lg=='MHL' and toi and y>=2023:
            add('shot_block',blk,'блоки / матчи',n,'Нет числа достижимых бросков.')
            add('stick_check',tk,'отборы / матчи',n,'Перехваты не входят в отборы. Неизвестны неудачные попытки.')
            add('strength',hit,'силовые приёмы / матчи',n,'Частота контактов, косвенная связь с силой.')
    save('YouthSeasons',data)
    dest=L/'youth';dest.mkdir(exist_ok=True)
    outcsv(dest/'new.csv',new,',');outcsv(dest/'registry.csv',reg.values(),',')
    print(len(reg),len(data),len(new),Counter(x['observed_league'] for x in data))
if __name__=='__main__':run()
