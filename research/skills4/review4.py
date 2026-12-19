"""Evaluation only. Never imported by the estimator or host."""
from model4 import *
from itertools import combinations
def read(n):
    with (L/(n+'.jsonl')).open(encoding='utf8') as f:
        for line in f:yield json.loads(line)
def groups(xs,fn):
    out=defaultdict(list)
    for x in xs:out[fn(x)].append(x)
    return out
def pct(x):return round(float(x),4)
def comparison():
    profiles=index(read('Profiles')); cohort=index(load(L/'Cohorts.csv')); control=index(load(L/'Control.csv'))
    exp=index(load(PREV/'expected341.csv',';'))
    oldgame=index(load(PREV/'old341/g42.csv',';'))
    meta=index(load(L/'HistoryPlayers.csv')); nh=index(load(L/'NhlScope.csv'))
    keys0=gzip.decompress((PREV/'Skills341.gz').read_bytes()).decode().splitlines()[1:3]
    assert len(profiles)==len(cohort)==len(control)==3760
    scoped=[i for i in profiles if profiles[i]['scope']]
    first=index(load(L/'FirstProfiles.csv'))
    oldcat=defaultdict(dict)
    for r in old('SkillEvidence'):oldcat[r['id']][r['skill']]=r['category']
    stages={};flags={};methods={};rows=[];review=[];totals=[];counts=[];skills=[]
    hints=defaultdict(set)
    for t in read('ActionMetrics'):
        samples=json.loads(t['samples'])
        if any(a['new'] for a in samples):hints[t['rating_id']].add(t['metric'])
    extra=defaultdict(set);gained=defaultdict(set)
    for t in read('ActionMetrics'):
        if any(x['new'] and x['ref'].startswith(('NhlExtra:','RuExtra:','ReviewExtra:','new:','junior:','captain:','BLR:','youth:'))for x in json.loads(t['samples'])):
            extra[t['rating_id']].add(t['metric'])
    for a in read('SkillTrace'):
        if set(a['features'].split(',')) & extra[a['rating_id']]:gained[a['rating_id']].add(a['skill'])
    for i,r in profiles.items():
        p=people[i];g=p['position']=='G';ks=GK if g else SK
        names=keys0[int(g)].split('|')
        prior=dict(zip(names,base64.b64decode(exp[i]['points'])))
        st={'G341':(int((int(exp[i]['overall100'])+50)//100),prior),
             'Control':(int(control[i]['overall']),{k:int(control[i][k])for k in ks}),
             'V4':(r['overall'],{k:r[k]for k in ks})}
        if i in oldgame and cohort[i]['old'] and oldgame[i]['detail']:
            raw=base64.b64decode(oldgame[i]['detail'])
            if len(raw)==len(names):st['G42']=(int(cohort[i]['old']),dict(zip(names,raw)))
        stages[i]=st;methods[i]=dict(zip(ks,r['grades']))
        assert score(st['V4'][1],p['position'])==r['overall100']
        flags[i]=dict(bottom=int(cohort[i]['bottom']),small=int(r['gp25']<10 or (r['toi25'] or 100)<12))
        speed=methods[i].get('speed','');old_speed=oldcat[i].get('speed','')
        search='NhlSearch' if i in nh else 'RuQueries, G31, history, MHL, VHL'
        review.append(dict(id=i,rating_id=rid(i),name=p['name'],league=p['league'],position=p['position'],club=r['club'],status=r['status'],
            scope=r['scope'],searched=search,years=meta[i]['years'],frozen_bottom=flags[i]['bottom'],quarantine=rid(i) in Q,
            personal3=int(cohort[i]['personal3']),personal4=r['personal'],personal_control=int(control[i]['personal']),total=len(ks),
            synthetic=r['synthetic'],new_inputs=len(gained[rid(i)]),speed3=old_speed,speed4=speed,
            changed_review=first[i]['overall']!=str(r['overall']),review_delta=r['overall']-int(first[i]['overall']),
            issue='identity hold' if rid(i) in Q else ('no individual signal' if not r['personal'] else 'missing sensors' if r['missing'] else 'complete'),
            action='verify transfer, date of birth and rights' if rid(i) in Q else 'obtain dated match/event evidence for '+r['missing'] if r['missing'] else 'monitor'))
    csvout('SearchIndex',review)
    for lg in ('KHL','VHL','NHL','NHL+UFA','NHL-all'):
        subset=[i for i in profiles if profiles[i]['league']==lg[:3] and (lg!='NHL' or (i in nh and nh[i]['status'] in ['regular','bench','reserve'])) and (lg!='NHL+UFA' or profiles[i]['scope'])]
        if lg=='NHL':assert len(subset)==996
        bypos=groups(subset,lambda i:people[i]['position'])
        for pos,ids in bypos.items():
            n=len(ids)//3
            for key,fn in [('lower3',lambda i:float(cohort[i]['v3'])),('lower4',lambda i:profiles[i]['overall100'])]:
                for j,i in enumerate(sorted(ids,key=lambda i:(fn(i),i))):flags[i][key]=int(j<n)
        for pos,group in [('all',subset),*bypos.items()]:
            for sel in ('all','lower3','lower4','small','regular10'):
                ids=[i for i in group if sel=='all' or (sel=='regular10' and int(cohort[i]['gp25'] or 0)>=10) or flags[i].get(sel)]
                if not ids:continue
                if pos=='all' and sel=='all':
                    field=[i for i in ids if people[i]['position']!='G']
                    n0=lambda i:int(cohort[i]['personal3'])==0
                    counts.append(dict(league=lg,players=len(ids),people=len({rid(i) for i in ids}),cells=sum(len(methods[i])for i in ids),
                       before_none=sum(map(n0,ids)),after_none=sum(profiles[i]['synthetic']for i in ids),
                       gained_person=sum(n0(i) and profiles[i]['personal']>0 for i in ids),
                       lost_person=sum(not n0(i) and profiles[i]['personal']==0 for i in ids),
                       gained_vs_control=sum(int(control[i]['personal'])==0 and profiles[i]['personal']>0 for i in ids),
                       new_source_cells=sum(len(gained[rid(i)]) for i in ids),new_source_players=sum(bool(gained[rid(i)])for i in ids),
                       personal_cells=sum(profiles[i]['personal']for i in ids),
                       field=len(field),speed_before=sum(oldcat[i]['speed']!='E' for i in field),
                       new_speed=sum(oldcat[i]['speed']=='E' and methods[i]['speed']!='E'for i in field),
                       measured=sum(methods[i]['speed']=='A' for i in field),expert=sum(methods[i]['speed']=='C' for i in field),
                       no_speed=sum(methods[i]['speed']=='E' for i in field),quarantine=sum(rid(i)in Q for i in ids)))
                if pos!='all':
                    for k in (GK if pos=='G'else SK):
                        marks=[profiles[i][k]for i in ids]
                        counter=Counter(methods[i][k]for i in ids)
                        mode,num=Counter(marks).most_common(1)[0]
                        skills.append(dict(league=lg,role=pos,group=sel,skill=k,n=len(ids),label=labels[k],v3_evidence=sum(oldcat[i][k]!='E'for i in ids),
                          v4_direct=counter['A'],v4_proxy=counter['B']+counter['D'],v4_opinion=counter['C'],v4_model=counter['E'],
                          source_used=sum(k in gained[rid(i)]for i in ids),added_evidence=sum(k in gained[rid(i)] and control[i]['grades'][list(methods[i]).index(k)]=='E'for i in ids),
                          sd=pct(np.std(marks)),mode=mode,mode_share=pct(num/len(ids))))
                for version in ('G42','G341','Control','V4'):
                    data=[i for i in ids if version in stages[i]]
                    if not data:continue
                    a=np.array([stages[i][version][0]for i in data])
                    tri=Counter(tuple(stages[i][version][1][k] for k in ('speed','acceleration','agility')) for i in data if people[i]['position']!='G')
                    item=dict(league=lg,role=pos,group=sel,version=version,n=len(a),avg=pct(a.mean()),sd=pct(a.std()),lo=int(a.min()),hi=int(a.max()),
                        ge80=int(sum(a>=80)),ge85=int(sum(a>=85)),triple73=tri[(73,73,73)],mode='-'.join(map(str,tri.most_common(1)[0][0])) if tri else '',mode_n=max(tri.values(),default=0),
                        nearest=None,near_pairs=None,twins=None,comparable=None,role_gap=None)
                    if pos!='all' and len(a)>1:
                        # Centred RMS distance across common individual action keys; changed composites excluded.
                        ks=[k for k in (GK if pos=='G'else SK)if k not in ('hockey_sense','coordination','g_pads','g_positioning','g_balance')]
                        X=np.array([[stages[i][version][1][k] for k in ks] for i in data],float)
                        X-=X.mean(axis=1,keepdims=True)
                        D=np.sum(X*X,axis=1)
                        dist=np.sqrt(np.maximum(0,(D[:,None]+D[None,:]-2*X@X.T)/len(ks)))
                        paired=(abs(a[:,None]-a[None,:])<=2)
                        np.fill_diagonal(paired,False)
                        nearest=np.where(paired,dist,np.inf).min(axis=1);close=np.triu(paired)
                        item.update(nearest=pct(np.median(nearest[np.isfinite(nearest)])) if np.isfinite(nearest).any()else None,
                            near_pairs=int(((dist<2)&close).sum()),comparable=int(close.sum()),
                            twins=sum(n*(n-1)//2 for n in Counter(tuple(stages[i][version][1].values())for i in data).values()))
                        if version in ('V4','Control') and close.any():
                            rr=['G_load','G_PK','G_solo'] if pos=='G'else ['forecheck','shutdown','finisher','PP','PK']
                            m=np.array([[score(stages[i][version][1],r)/100 for r in rr]for i in data])
                            item['role_gap']=pct((np.max(abs(m[:,None,:]-m[None,:,:]),axis=2)[close]>=5).mean())
                    totals.append(item)
        if lg in ('KHL','NHL','VHL'):
            rows.extend(pair_search(lg,bypos,flags,profiles))
    csvout('Coverage',counts);csvout('Comparison',totals);csvout('PerSkill',skills)
    csvout('Pairs',rows)
    assert len(rows)==15
    for r in counts:print(r)
    for r in totals:
        if r['league'] in ('KHL','VHL','NHL') and r['role']=='all' and r['group']=='all':print(r)
    for r in rows:print(r['league'],r['position'],r['name1'],r['name2'],r['rating1'],r['rating2'],r['skill1'],r['skill2'])
ACTIONS={
 'passing':('Розыгрыш через пас','map_pass60 a1 a'),
 'finishing':('Завершение атак','finish_xg conversion g'),
 'shot_block':('Перекрытие линии броска','blocks60'),
 'stick_check':('Отбор при прессинге','take intercept'),
 'net_front':('Добивания у ворот','map_crease60 inner high_share'),
 'puck_battle':('Силовая борьба у борта','duels hits60'),
 'faceoff':('Вбрасывание в своей зоне','fo'),
 'off_puck':('Открывания под бросок','ixg danger sog'),
 'discipline':('Сдерживание при риске удаления','minor60 pim60'),
 'speed':('Длинный рывок','speed'),
 'g_positioning':('Позиционная оборона ворот','gsax60 sv'),
 'g_endurance':('Длинная игровая нагрузка','starts goaltime'),
 'g_shootout':('Серия буллитов','g_so'),
 'g_reaction':('Бросок после рикошета','deflect repeat close'),
 'g_post':('Ближний бой','near close'),
 'g_concentration':('Матч с нерегулярной нагрузкой','heavy_save shut idle'),
 'g_lateral':('Перемещение после поперечного паса','lateral')}
def pair_search(lg,bypos,flags,profiles):
    report=[]
    for pos in ('F','D','G'):
        n=1 if pos=='G' else 2
        ids=[i for i in bypos[pos]if profiles[i]['club'] and profiles[i]['personal']>=4 and (pos=='G' or flags[i]['lower3'])]
        cases=[]
        for i,j in combinations(ids,2):
            x=profiles[i];y=profiles[j]
            if abs(x['overall']-y['overall'])>2:continue
            options=[]
            for k,(task,fs) in ACTIONS.items():
                if k not in x:continue
                f=next((f for f in fs.split() if f in evidence[rid(i),k] and f in evidence[rid(j),k] and min(metrics[rid(i),f]['reliability'],metrics[rid(j),f]['reliability'])>.16),None)
                if f is None:continue
                options.append((x[k]-y[k],k,f))
            if len(options)<2:continue
            high=max(options);low=min(options)
            if high[0]<2 or low[0]>-2:continue
            bonus=100 if {i,j} in ({'sim100320','sim100326'},{'kvochko','veryaev'},{'nhl8482623','nhl8478413'}) else 0
            cases.append((bonus+min(high[0],-low[0])+.25*(high[0]-low[0])-abs(x['overall']-y['overall']),i,j,high,low))
        taken=set();found=0
        for _,i,j,hi,lo in sorted(cases,reverse=True):
            if i in taken or j in taken:continue
            taken.update([i,j]);x,y=profiles[i],profiles[j]
            row=dict(league=lg,position=pos,group='lower3' if pos!='G'else 'goalies')
            for m,(p,q,choice) in enumerate([(x,y,hi),(y,x,lo)],1):
                _,k,f=choice;metric=metrics[p['rating_id'],f]
                sample=max(json.loads(metric['samples']),key=lambda z:z['eff'])
                ref=sample['ref'];link=urls[ref].split(' | ')[0]
                row.update({a+str(m):v for a,v in dict(id=p['id'],name=p['name'],club=p['club'],rating=p['overall'],skill=labels[k],mark=p[k],opponent=q[k],
                    purpose=ACTIONS[k][0],metric=f,season=sample['year'],competition=sample['lg'],value=sample['value'],exposure=round(sample['n'],2),source=link,
                    other_value=round(sum(z['value']*z['eff']for z in json.loads(metrics[q['rating_id'],f]['samples']))/sum(z['eff']for z in json.loads(metrics[q['rating_id'],f]['samples'])),5)).items()})
            report.append(row);found+=1
            if found==n:break
        assert found==n,(lg,pos,found)
    return report
if __name__=='__main__':
    metrics={(a['rating_id'],a['metric']):a for a in read('ActionMetrics')}
    evidence=defaultdict(set,{(a['rating_id'],a['skill']):set(a['features'].split(',')) for a in read('SkillTrace')})
    urls={a['record_id']:a['source']for a in read('Sources4')}
    comparison()
