"""Deduplicate links and measure the gain over v2, separately from model edits."""
from base import *
from datetime import date
MODULES='khl vhl nhl intl methods'.split()
PRIORITY=['direct','tracking','proxy','expert']
NEW={'V02':'Utica Comets','V03':'Maple Leafs Hot Stove','N04':'NHLPA','N05':'Sound of Hockey',
     **{f'N{i:02}':'Woodley / NHL.com' for i in range(7,13)},'N16':'Seattle / Bylsma','N17':'Nashville',
     'I02':'Jukurit','I03':'Frölunda','I04':'Český hokej','M14':'Sportlogiq'}
def norm(x,m):
    x=dict(x)
    if m=='intl' and x['source_id']=='PS-W04':
        x['source_id']='PS-V21-I06'
        if 'event_id' in x:x['event_id']=x['event_id'].replace('PS-W04','PS-V21-I06')
        if 'fields' in x:
            x.update(version='2025-06, с. 28–29',skills='g_lateral g_rebound_control g_stick g_pass_read g_positioning g_pads',note='Гид с верной датой рождения. Статья W04 с противоречием отклонена. Просмотры авторов могут совпадать.')
    return x
def collect():
    reg={}
    for x in old('Registry'):
        status='уже применён' if x['status_v2'] in ['Обработан','История'] or x.get('usage_count') else 'проверен без новых данных'
        if status!='уже применён' and x.get('status_v1') in ['Запросить','Подписка','Доступ по заказу','Нет просмотра строк','Ограничения описаны']:status='ограничен'
        reg[x['source_id']]=dict(source_id=x['source_id'],name=x['name'],provider=x['provider'],url=x['url'],version=x['version'],license=x['license'],rights=x['publication'],league=x['league'],seasons=x['period'],units=x.get('units') or 'не заданы',fields=x.get('content') or x.get('usage') or x.get('kind'),identity=x.get('quality') or 'см. карточку 2.0',skills=x.get('applied_skills') or x.get('skills') or '—',status=status,note=x.get('caution') or 'Сведения из v2.0',origin='2.0',checked='2026-12-20',dataset_id=x['dataset_id'],renewal='По снимку v2.0',prior_rows=x.get('applied_rows') or 0)
    before=set(reg);feeds=[];candidates=[];reviews=[]
    for m in MODULES:
        for x in read('sources',L/m):
            x=norm(x,m);s=x['source_id']
            assert s not in feeds;feeds.append(s)
            reg[s]=dict(**{**reg.get(s,{}),**x,'origin':'2.0' if s in before else '2.1','checked':'2026-12-20','renewal':m,'dataset_id':reg.get(s,{}).get('dataset_id','DS-'+s[3:])})
        candidates.extend((m,norm(x,m)) for x in read('facts',L/m))
        if (L/m/'review.jsonl').exists():
            for x in read('review',L/m):reviews.append(dict(module=m,**{k:enc(v) if isinstance(v,(list,dict)) else v for k,v in x.items()}))
    guide=next(f for m,f in candidates if f['source_id']=='PS-V21-I06')
    for skill,val in json.loads((L/'guide.json').read_text(encoding='utf8')).items():
        candidates.append(('intl',dict(guide,skill=skill,value=val,source_row='p. 29 · Mathieu Paradis · 11 просмотров',event_id='PS-V21-I06/sim100455/Paradis',url=guide['url'].replace('page=28','page=29'),note='Отдельная оценка. Игры могли совпасть с выборкой Servant. Без оценки вероятностей.')))
    for s,path in [('B01','https://arxiv.org/abs/1412.1035'),('B02','https://pubmed.ncbi.nlm.nih.gov/27373723/')]:
        v=s=='B01'
        k='PS-V21-'+s
        reg[k]=dict(source_id=k,name='Schuckers / Macdonald · Rink Effects' if v else 'Predicting coin flips · буллиты',provider='arXiv' if v else 'PubMed',url=path,version='1412.1035' if v else 'PMID 27373723',license='Статья, открытого разрешения на массив нет',rights='Ссылка и методика',league='NHL',seasons='Метод, без загрузки наблюдений',units='события' if v else 'попытки',fields='Эффект арены и команды' if v else 'Иерархическая оценка вероятностей',identity='Нет индивидуальной привязки',skills='speed shot_block' if v else 'shootout g_shootout',status='только метод',note='Для км/ч применена собственная аддитивная поправка. Статья изучает счётчики.' if v else 'Небольшие выборки. В проверке использовано частичное сглаживание.',origin='2.1',checked='2026-12-20',dataset_id='DS-'+k[3:],renewal='panel')
    candidates.extend(('actions',x) for x in read('ActionLinks'))
    for code,fields,skills,units in [('PS-V6','ВХЛ, индивидуальные сводки регулярки, блоки и вбрасывания','faceoff shot_block','с, блоки, вбрасывания'),('PS-G01','Ряд пиков на разных аренах, блоки, попытки паса и вбрасывания','speed passing shot_block faceoff g_stick','км/ч, с, события'),('PS-G02','Отборы, перехваты, попытки, игровое время','passing shot_block faceoff hockey_sense stick_check','с, события'),('PS-N7','Зона и соперник на точке, блоки из boxscore','faceoff shot_block','попытки, с, события')]:
        u=reg[code];u['fields']+= ' / '+fields;u['skills']+=' '+skills;u['units']+=' / '+units
        u['identity']+=' / проверка по ID и заявкам из v2.0';u['renewal']+=' + actions'
    cells={key(s):s for s in read('Cells20')};persons=index(read('People20'));rows=[];seen=set()
    by=defaultdict(list);by_src=defaultdict(list)
    for m,x in candidates:
        r,s=key(x);code=x['source_id'];p=persons[r];c=cells[r,s]
        assert code in reg and x['identity'] and x['url'].startswith(('http://','https://')) and x['source_row'] and x['unit']
        assert 1990<=x['season']<=2025
        if x['date']:
            d=date.fromisoformat(x['date']);assert d<date(2026,8,1) and d.year-(d.month<8)==x['season']
        assert x['kind'] in PRIORITY+['context'] and x['confidence'] in ('high','medium','low')
        assert x['novelty'] in ('new','derived','check') and x['stage'] in ('REG','PO','INT','UNSPLIT','TEST','CUP')
        if x['denominator'] is not None:assert x['denominator']>0
        if x['unit']=='binary':assert x['value'] in [0,1] and x['denominator']==1
        if x['unit'] in ['%','pct','pct_min']:assert 0<=x['value']<=100
        if x['unit'] in ['wins','passes','no_goal'] and x['denominator']:assert 0<=x['value']<=x['denominator']
        check=(code,x['event_id'],r,s,x['metric'])
        assert check not in seen,check
        seen.add(check)
        u=dict(fact_key='21/'+hashlib.sha256(enc(check).encode()).hexdigest()[:20],module=m,current_league=p['league'],name=p['name'],grade51=c['grade'],**x)
        val=u.pop('value')
        u['value']=val if isinstance(val,(float,int)) else None;u['observation']=val if isinstance(val,str) else None
        rows.append(u);by_src[code].append(u)
        if x['kind']!='context' and x['novelty']!='check':by[r,s].append(u)
    assert len({x['fact_key'] for x in rows})==len(rows)
    save('FactIndex21',rows);save('Deferred',reviews)
    before_pairs={k for k,x in cells.items() if x['signal20']}
    newpairs=set(by)-before_pairs
    before_people={r for r,s in before_pairs}
    for s,x in reg.items():
        ls=by_src[s];sig=[t for t in ls if t['kind']!='context' and t['novelty']!='check']
        gain={key(t) for t in sig}&newpairs
        group=NEW.get(s[7:]) if s.startswith('PS-V21-') else None
        x.update(rows21=len(ls),usable_links=len(sig),signals=len({t['rating_id'] for t in sig}),new_people=len({t['rating_id'] for t in sig}-before_people),new_pairs=len(gain),new_E=sum(cells[k]['grade']=='E' for k in gain),new_family=group if sig else None,example=sig[0]['url'] if sig else None)
        if not x.get('skills'):x['skills']='—'
        x['skills']=' '.join(sorted(set(x['skills'].replace('|',' ').split())|{t['skill'] for t in sig}))
    save('Registry21',reg.values());save('Applied21',(x for x in reg.values() if x['rows21']))
    decisions={key(x):x for x in read('Decisions')};pstats=defaultdict(Counter);gstats=defaultdict(Counter)
    additions=[];rest=[];lstats=defaultdict(Counter);peoplelinks=defaultdict(list)
    for k,c in cells.items():
        r,s=k;p=persons[r];lg=p['league'];ls=by[k];fresh=[x for x in ls if x['novelty']=='new']
        kinds={x['kind'] for x in ls};direct=k in newpairs and 'direct' in kinds
        typ=next((x for x in PRIORITY if x in kinds),'none')
        gap=c['grade']=='E' and k not in before_pairs
        gain=k in newpairs
        agg=dict(total=1,old_signal=int(k in before_pairs),added=int(gain),E20=int(gap),gained_E=int(gap and gain),left_E=int(gap and not gain),fresh_E=int(gap and bool(fresh)),derived_E=int(gap and gain and not fresh),added_external=int(gain and bool(fresh)),only_derived=int(gain and not fresh),**{t:int(gain and typ==t) for t in PRIORITY},**{'E_'+t:int(gap and gain and typ==t) for t in PRIORITY},touched=int(bool(ls)),edits=decisions[k]['changed'],replaced_E=int(decisions[k]['changed'] and c['grade']=='E'))
        for stt in (pstats[r],gstats[lg,p['position'],s,c['label']],lstats[lg],lstats['ALL']):stt.update(agg)
        if ls:peoplelinks[r].extend(ls)
        detail=dict(rating_id=r,name=p['name'],league=lg,position=p['position'],skill=s,label=c['label'],grade=c['grade'],signal20=c['signal20'],signal21=len(ls),primary=typ,external=int(bool(fresh)),before=c['before'],after=decisions[k]['after'],changed=decisions[k]['changed'])
        if gain:
            first=min(ls,key=lambda x:(PRIORITY.index(x['kind']),x['novelty']!='new',x['confidence']!='high',x['confidence']=='low',-x['season']))
            additions.append(dict(**detail,sources=' '.join(sorted({x['source_id'] for x in ls})),example=first['fact_key'],url=first['url'],metric=first['metric'],observed_league=first['observed_league'],confidence=first['confidence'],note=first['note']))
        if gap and not gain:rest.append(detail)
    cmp=index(read('ProfileComparison',L/'compare'));persons21=[]
    for r,p in persons.items():
        c=pstats[r];ls=peoplelinks[r];g=p['group20'];f=any(x['novelty']=='new' for x in ls);new=g!='signal' and bool(ls)
        person=dict(rating_id=r,name=p['name'],league=p['league'],club=p['club'],position=p['position'],group20=g,status=p['status'],**c,first_person=int(new),external=int(f),sources21=' '.join(sorted({x['source_id'] for x in ls})),before=cmp[r]['before'],after=cmp[r]['after'],role=cmp[r]['role'],usage=cmp[r]['usage'],changes=cmp[r]['changes'])
        persons21.append(person)
        for t in (lstats[p['league']],lstats['ALL']):
            t.update(players=1,first=int(new),first_external=int(new and f),with_signal=int(g=='signal' or bool(ls)),people21=int(bool(ls)),changed=int(bool(c['edits'])),was_none=int(g=='none' and new),was_context=int(g=='context' and new))
    save('People21',persons21);save('First178',(x for x in persons21 if x['group20']!='signal'))
    save('NewPairs',additions);save('RemainingE',rest)
    gaps=[dict(league=l,position=p,skill=s,label=b,**v) for (l,p,s,b),v in sorted(gstats.items())]
    save('Gaps21',gaps)
    leagues=[dict(league=k,**lstats[k]) for k in ('KHL','VHL','NHL','ALL')]
    save('Leagues21',leagues)
    for t in leagues:
        assert t['left_E']+t['gained_E']==t['E20'] and sum(t['E_'+v] for v in PRIORITY)==t['gained_E']
        print(t)
    assert lstats['ALL']['E20']==20912 and len(rest)==lstats['ALL']['left_E']
    print('registry',len(reg),'sources with signals',sum(bool(x['usable_links']) for x in reg.values()),'new cards with signals',sum(bool(x['usable_links']) and x['origin']=='2.1' for x in reg.values()),'families',sorted({x['new_family'] for x in reg.values() if x['new_family']}))
    print('new players by status',Counter(x['group20'] for x in persons21 if x['first_person']))
    for path in sorted((L/'compare').glob('*.jsonl')):save(path.stem,lines(path))
    for src,dest in [('event_ledger','NHLEvents'),('holdout','GoalieTest'),('totals','NHLGoalies'),('recommendations','GoalieProposals')]:save(dest,read(src,L/'nhl'))
    for f in ('Registry','AppliedSources','Baseline','Players','FactIndex'):save(f+'20',old(f))
    checkpoint('combined')
if __name__=='__main__':collect()
