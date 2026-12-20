"""Statistical release. No training, no experiment input."""
from core import *
def rules():
    base={}
    for role,label,terms in re.findall(r'new Role31\("([^"]+)", "([^"]+)", "([^"]+)"\)',rc('SkillKeys31.cs')):
        w={k:int(v) for k,v in (kv.split('=') for kv in terms.split())}
        base[role]=(label,w,'G' if role.startswith('G') else 'FD')
    assert len(base)==18
    for pos,k,label,skills in re.findall(r'new Tactic42\(([FDG]),"([^"]+)","([^"]+)",[^\n]+\s*"([^"]+)"',rc('Tactics42.cs')):
        base['t_'+k]=(label,dict(zip(skills.split(),[26,21,17,12,10,8,6],strict=True)),pos)
    assert len(base)==37,len(base)
    out={}
    for role,(label,w,positions) in base.items():
        assert sum(w.values())==100
        if role=='captain':continue
        if role in ('F','D','G'):positions=role
        if role in ('finisher','forecheck','wing','C'):positions='F'
        if role in ('point','shutdown'):positions='D'
        v=Counter()
        for k,b in w.items():
            if k=='leadership' or (k in ('recovery','g_recovery') and role not in ('load','G_load')):continue
            if k=='coordination':
                v['agility']+=b/2;v['reception']+=b/2
            else:v[{'g_blocker':'g_hands','g_glove':'g_hands','composure':'concentration','g_composure':'g_concentration'}.get(k,k)]+=b
        out[role]=dict(role=role,label=label,positions=positions,kind='physiology' if role in ('load','G_load') else 'tactic' if role.startswith('t_') else 'sport',old=w,new=dict(v),den=sum(v.values()))
    return out
def score(sk,w):return sum(sk[k]*b for k,b in w.items())/sum(w.values())
def blend(s,pos,old,cells):
    if s not in MERGE:return 0.,'Без объединения'
    a,b=origins(s)
    if s=='g_hands':return .5,'Равные веса двух рук, сторона ловушки хранится отдельно'
    x,y=cells[a],cells[b]
    if (set(x['features51'].split(',')) & set(y['features51'].split(','))) - {''}:return 0.,'Общий показатель. Второй голос исключён'
    if y['grade']=='E' and x['grade']!='E':return 0.,'Не разбавлять подтверждённый навык подстановкой'
    if b=='coordination':
        share=old[b]/2
        return share/(old[a]+share),'Половина веса координации к каждому навыку'
    return .25,'Концентрация 75%, самообладание 25%'
def convert(d,extra,nhl):
    k=d['skill'];r=d['rating_id']
    if k=='g_puck_freeze':return 0,'Частота остановок описывает стиль. Нет независимого подтверждения качества.'
    if k not in ('speed','passing','shot_block'):return 0,None
    if d['league']=='NHL':
        if k!='shot_block' or r not in nhl:return 0,None
        e=nhl[r];sign=e['shot_block_sign'];note=e['reason']
    else:
        if r not in extra:return 0,None
        e=extra[r];sign=e[k+'_sign'] or 0;note=e[k+'_reason']
    if not sign:return 0,note
    assert sign in (-1,1) and sign*d.get('proposal',0)>0,(r,k,sign,d)
    assert k!='speed' or d['grade51']=='E'
    return int(sign),note
def dist(profiles,mats):
    q=[]
    for lg in ('KHL','VHL','NHL'):
        for pos in 'FDG':
            ids=[r for r,x in profiles.items() if x['league']==lg and x['position']==pos]
            groups={'all':ids,**{z:[r for r in ids if profiles[r][z]] for z in ('specialist','leader')}}
            for k in ('usage','role'):
                for label in sorted(set(profiles[r][k] for r in ids)):groups[k+'_'+label]=[r for r in ids if profiles[r][k]==label]
            for group,sub in groups.items():
                if not sub:continue
                for stage,k in [('51','overall51'),('reduced','reduced'),('6','exact6')]:
                    a=np.array([profiles[r][k] for r in sub]);m=np.array([list(mats[r][stage].values()) for r in sub])
                    q.append(dict(league=lg,position=pos,group=group,stage=stage,n=len(sub),**{'p'+str(i):round(float(np.percentile(a,i)),4) for i in [1,10,50,90,95,99]},sd=round(float(a.std()),4),skill_sd=round(float(m.std(axis=0).mean()),4),edits=sum(profiles[r]['edits'] for r in sub) if stage=='6' else 0,gaps=sum(profiles[r]['gaps' if stage!='51' else 'gaps51'] for r in sub),maximum=float(a.max())))
    save('Distribution6',q);csvout(HERE/'distribution.csv',q)
def run():
    assert (L/'source-lock.json').exists()
    for path,digest in json.loads((L/'source-lock.json').read_text('utf8')).items():assert sha(HERE/path)==digest,path
    assert sha(RC/'PublicPositions32.csv').upper() in rc('PublicPositions32.cs')
    hands={x[0]:x for x in csv.reader((RC/'PublicPositions32.csv').open(encoding='utf-8-sig'),delimiter='|')}
    nhands=idx(csv.DictReader((N.parents[2]/'exports/csv/Players.csv').open(encoding='utf-8-sig'),delimiter=';'),'nhl_id')
    rules6=rules();pro=idx(x for x in read('Profiles51',P) if x['league'] in ('KHL','VHL','NHL') and x['scope']=='1')
    ctrl=idx(read('Profiles51'));pro={r:pro[r] for r in ctrl}
    assert len(pro)==2428
    missing=set(map(key,read('Missing6',T)))
    extra=idx(read('players',L/'skaters'));nhl=idx(read('NHLContext',T));guide=idx(read('SkillGuide'),'skill')
    comp=idx(read('ProfileComparison'));pot=idx(x for x in read('Potential51',P) if x['league'] in ('KHL','VHL','NHL'))
    cells=defaultdict(dict);dec={key(x):x for x in read('Decisions')};blank=set(map(key,read('RemainingE')))
    for x in read('Cells20'):cells[x['rating_id']][x['skill']]=x
    save('Weights6',({**z,'old':enc(z['old']),'new':enc(z['new'])} for z in rules6.values()))
    maps=[]
    for k,g in guide.items():
        onto=' '.join(s for s in kept(guide) if k in origins(s))
        maps.append(dict(old=k,label=g['label'],new=onto or ('hidden_physiology' if 'recovery' in k else 'non_sport'),labels=' · '.join(display(s,guide) for s in onto.split())))
    save('Mapping6',maps);csvout(HERE/'mapping.csv',maps)
    skillrows=[];roles=[];profiles={};mats={};out=[];hidden=[];reviews=[]
    for r,p in pro.items():
        c=cells[r];pos=p['position'];lg=p['league'];meta=bookid(p);x=comp[r]
        side=nhands[r[3:]]['shoots_catches'] if lg=='NHL' else hands[p['id']][4]
        if side not in ('L','R'):side='?'
        old=rules6[pos]['old'];w=rules6[pos]['new'];raw={k:dec[r,k]['raw51'] for k in c}
        before={k:int(p[k]) for k in c}
        assert all(rnd(raw[k])==v for k,v in before.items())
        assert rnd(score(before,old)*100)==int(p['overall100'])==x['before100']
        red={};new={};rawred={};raw6={};records=[]
        for s in kept(c):
            main=origins(s)[0];b=origins(s)[-1];d=dec[r,main]
            frac,why=blend(s,pos,old,c);fr=(1-frac)*raw[main]+frac*raw[b]
            adjust,note=convert(d,extra,nhl)
            rawred[s]=fr;raw6[s]=min(99,max(1,fr+adjust));red[s]=rnd(fr);new[s]=rnd(raw6[s])
            delta=new[s]-red[s];gap=int(c[main]['grade']=='E' and (s!='g_hands' or c[b]['grade']=='E'))
            value=pick(d,'value unit denominator source_id url url2')
            if adjust and lg!='NHL':
                for f,j in [('source_id','source'),('url','url'),('value','value'),('denominator','n')]:
                    value[f]=extra[r][s+'_'+j]
                value['unit']={'speed':'км/ч · игры','passing':'% · попытки','shot_block':'на 60 мин · секунды'}[s]
            if adjust and lg=='NHL':value.update(source_id='PS-N7 PS-A05',url2=nhl[r]['prior_url'])
            reason=(note or d.get('note')) if s not in MERGE else why
            row=dict(**meta,skill=s,label=display(s,guide),main=main,old_keys=' '.join(origins(s)),before=before[main],secondary=before[b] if main!=b else None,
              raw51=raw[main],secondary_raw=raw[b] if main!=b else None,secondary_share=frac,raw_reduced=fr,reduced=red[s],raw6=raw6[s],v6=new[s],
              merge=int(s in MERGE),merge_delta=red[s]-before[main],delta=delta,weight=w.get(s,0)/sum(w.values()),impact=round(delta*w.get(s,0)/sum(w.values()),6),
              grade=c[main]['grade'],features51=c[main]['features51'],sources51=c[main]['sources20'],gap=gap,no_external6=int((r,s) in missing),main_without_signal21=int((r,main) in blank),
              confidence='низкое' if gap or adjust or c[main]['grade']=='D' else 'v5.1 '+c[main]['grade'],**value,note=reason,prior_test=d.get('proposal'),base_rule=why)
            records.append(row)
        skillrows.extend(records)
        assert len(new)==(17 if pos=='G' else 24) and all(1<=n<=99 for n in new.values())
        physiology='g_recovery' if pos=='G' else 'recovery'
        hidden.append(dict(rating_id=r,key=physiology,value=before[physiology],grade=c[physiology]['grade']))
        first_role=len(roles)
        for role,rule in rules6.items():
            if pos not in rule['positions']:continue
            d=rule['new'];a=score(before,rule['old']);m=score({physiology:before[physiology],**red},d);n=score({physiology:before[physiology],**new},d)
            roles.append(dict(rating_id=r,role=role,label=rule['label'],kind=rule['kind'],score51=round(a,4),reduced=round(m,4),v6=round(n,4),score100=rnd(100*n),display=rnd(n)))
        m=rnd(100*score(red,w));n=rnd(100*score(new,w));assert 100<=n<=9900
        diff=[u for u in records if u['delta']];special=x['special_skills'].split()
        loss=[s for s in special if s not in new or new[s]<before[s]]
        strong=sorted(new,key=lambda k:-new[k]);desc=' · '.join(f"{u['label']} {u['reduced']}→{u['v6']}" for u in diff)
        profiles[r]=dict(**meta,tactic6=max((z for z in roles[first_role:] if z['kind']=='tactic'),key=lambda z:z['v6'])['label'],id=p['id'],club=p['club'],age=pot[r]['age'],**pick(x,'games toi role usage leader specialist special_skills'),
            lost_special=' '.join(loss),overall51=x['before'],reduced=m/100,exact6=n/100,overall=(n+50)//100,overall100=n,display51=x['display51'],display_reduced=(m+50)//100,
            raw_overall51=score(raw,old),raw_reduced=score(rawred,w),raw6=score(raw6,w),rounding6=n/100-score(raw6,w),
            merges=sum(u['merge'] for u in records),merge_changes=sum(u['merge_delta']!=0 for u in records),edits=len(diff),gaps=sum(u['gap'] for u in records),unconfirmed_E=sum(u['gap']*u['no_external6'] for u in records),gaps51=sum(z['grade']=='E' for z in c.values()),
            changes=desc,strengths=' · '.join(display(k,guide) for k in strong[:3]),lows=' · '.join(display(k,guide) for k in strong[-3:]))
        mats[r]={'51':before,'reduced':red,'6':new}
        out.append(dict(id=p['id'],**meta,club=p['club'],catches=side if pos=='G' else None,shoots=side if pos!='G' else None,overall100=n,overall=(n+50)//100,**new))
        reviews.append(dict(rating_id=r,conflict51=int(pot[r]['base']*1000+.01<x['before100']*10),conflict6=int(pot[r]['base']*1000+.01<n*10)))
    save('Skills6',skillrows);save('Roles6',roles);save('Profiles6',profiles.values());save('Ratings6',out);save('Physiology6',hidden);save('MigrationFlags',reviews)
    csvout(L/'Ratings6.csv',out);dist(profiles,mats)
    for name,fold in [('Goalies6','goalies'),('Risk6','nhlrisk')]:
        ar=idx(read('players',L/fold));assert len(ar)==(253 if fold=='goalies' else 75)
        save(name,({**u,'gaps_external':u.get('gaps'),**profiles[r]} for r,u in ar.items()))
    price=[]
    for z in read('PriceAudit'):
        a,b=[profiles[z[k]] for k in ['first','second']]
        price.append({**{k:v for k,v in z.items() if k not in ('after','exact21','review21')},'role6a':a['role'],'role6b':b['role'],'tactic6a':a['tactic6'],'tactic6b':b['tactic6'],'gap6':a['overall']-b['overall'],'exact6':round(a['exact6']-b['exact6'],2),'review6':int(a['overall']-b['overall']<=-3)})
    save('Price6',price)
    print('skills',len(skillrows),'edits',Counter((u['league'],u['skill']) for u in skillrows if u['delta']),'flags',sum(z['conflict6'] for z in reviews))
    print('players',len(out),'roles',len(roles),'price',len(price))
    assert len(skillrows)==56501 and len(price)==134
    checkpoint('ratings')
if __name__=='__main__':run()
