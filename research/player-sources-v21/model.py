"""A research-only, evidence-limited challenger. Does not open the game or its saves."""
from panel import *
from compare.raw51 import raw51
def nhl_panel():
    people=index(read('Profiles51'));events=defaultdict(Counter);ref=defaultdict(list)
    for i,x in enumerate(rows(NHL/'NHL-Opening-v3/raw/v2/skills/box25.csv'),2):
        r='nhl'+x['playerId'];date=x['gameDate']
        if x['seasonIdx']!='2' or r not in people or x['position']=='G' or not x['toi'] or not x['blockedShots']:continue
        pos='D' if x['position']=='D' else 'F'
        if people[r]['position']!=pos:continue
        assert '2025-08-01'<=date<'2026-08-01'
        m,s=map(int,x['toi'].split(':'));sec=m*60+s
        if not sec:continue
        t=2024 if date<'2026-01-01' else 2025
        events[r,t].update(seconds=sec,blocks=int(float(x['blockedShots'])),games=1)
        ref[r,t].append((x['abbrev'],str(i),x['gameid']))
    for (r,t),v in sorted(events.items()):
        ls=ref[r,t]
        yield dict(rating_id=r,position=people[r]['position'],league='NHL',season=2025,stage='REG',part='Oct-Dec' if t==2024 else 'Jan-Apr',seconds=v['seconds'],block_seconds=v['seconds'],blocks=v['blocks'],blocks60=v['blocks']*3600/v['seconds'],clubs='|'.join(sorted({x[0] for x in ls})),games=v['games'],source_rows='|'.join(x[1] for x in ls),source_id='PS-N7',url='https://api-web.nhle.com/v1/gamecenter/'+ls[0][2]+'/boxscore')
def proposals():
    pro=index(read('Profiles51')); sc={(x['rating_id'],x['season']):x for x in read('SpeedPanel')}
    tests=[];updates={};analysis=[];nh=list(nhl_panel());save('NHLBlocks',nh)
    srows=list(read('SeasonPanel'))+nh
    def add(r,sk,value,unit,n,source,url,explanation,delta,trust='low',other=None):
        assert (r,sk) not in updates
        updates[r,sk]=dict(rating_id=r,skill=sk,value=round(value,5),unit=unit,denominator=n,source_id=source,url=url,note=explanation,proposal=round(delta,6),confidence=trust,url2=other)
    # Calculate club-position peers without the focal player. Multi-club stints remain in the data only.
    for lg in ('KHL','VHL','NHL'):
        for pos in ('D','F'):
            for feat,den,num,mult,sk,min_n,unit in [('blocks60','block_seconds','blocks',3600,'shot_block',10800,'blocks/60'),('pass_pct','attempts','complete',100,'passing',400,'pct')]:
                if sk=='passing' and lg!='KHL':continue
                part={}
                for j,y in enumerate((2024,2025)):
                    subset=[u for u in srows if u['league']==lg and u['position']==pos and u[den]>=min_n and '|' not in u['clubs'] and (u['season']==y if lg!='NHL' else u['part']==('Oct-Dec','Jan-Apr')[j])]
                    bench=median(u[feat] for u in subset)
                    scale=max(.1,1.4826*median(abs(u[feat]-bench) for u in subset))
                    group=defaultdict(list)
                    for u in subset:group[u['clubs']].append(u)
                    part[j]={}
                    for u in subset:
                        r=u['rating_id'];mates=[v for v in group[u['clubs']] if v['rating_id']!=r]
                        if len(mates)<3:continue
                        exposure=sum(v[den] for v in mates); team=sum(v[num] for v in mates)*mult/exposure
                        peer=.5*(team+bench)
                        residual=(u[feat]-peer)/scale
                        record=dict(rating_id=r,league=lg,position=pos,season=u['season'],window=u.get('part','REG'),club=u['clubs'],skill=sk,value=u[feat],unit=unit,exposure=u[den],attempts_or_sec=den,team=team,peers=len(mates),league_median=bench,mad_scale=scale,z=residual,source_id=u['source_id'],url=u['url'])
                        part[j][r]=record;analysis.append(record)
                ids=sorted(part[0].keys() & part[1].keys());a,b=part[0],part[1]
                test=report('club_'+sk,lg,pos,[a[r]['z']*.5 for r in ids],[b[r]['z'] for r in ids],[0]*len(ids),'MAD × 1.4826','до 01.01.26 → после' if lg=='NHL' else '2024→2025')
                tests.append(test)
                for r in ids:
                    if pro[r]['league']!=lg:continue
                    x,z=a[r],b[r];sample=x['exposure']+z['exposure']
                    d=0;reason='Нет повторения в обеих выборках'
                    if test['low']<=0:reason='Нет надёжного выигрыша прогноза по группе'
                    elif x['z']*z['z']>0 and min(abs(x['z']),abs(z['z']))>=.65:
                        sign=1 if z['z']>0 else -1
                        # Require both season and teammate comparisons to agree.
                        if all((t['value']-baseline)*sign>0 for t in (x,z) for baseline in (t['team'],t['league_median'])):
                            d=sign;reason='Устойчивое отличие от клуба и амплуа'
                        else:reason='Сравнение с клубом не подтверждает знак'
                    reason+=f". За два окна {x['value']:.2f} и {z['value']:.2f}, у партнёров {x['team']:.2f} и {z['team']:.2f}. "
                    reason+=('Частота на 60 минут, без числа всех угроз.' if sk=='shot_block' else 'Доля точных передач, давление неизвестно.')
                    add(r,sk,z['value'],unit,sample,z['source_id'],z['url'],reason,d,other=x['url'])
    save('RolePanel',analysis);save('RoleTests',tests)
    # Temporal validation with information from the first season only as predictor.
    train=[x for (r,y),x in sc.items() if y==2024 and x['games']>=30]
    evidence=[];cal=[]
    for x in train:
        r=x['rating_id'];z=sc.get((r,2025))
        if not z or z['games']<30:continue
        same=[t for t in train if t['rating_id']!=r and pro[t['rating_id']]['position']==pro[r]['position']]
        center=median(v['adjusted_p90'] for v in sorted(same,key=lambda t:abs(t['seconds']/t['games']-x['seconds']/x['games']))[:40])
        estimate=center+(x['adjusted_p90']-center)*x['games']/(x['games']+30)
        evidence.append(dict(rating_id=r,position=pro[r]['position'],train_n=x['games'],held_n=z['games'],role_prior=center,forecast=estimate,target=z['adjusted_p90'],raw_target=z['p90']))
    for name in ['target','raw_target']:
        cal.append(report('forecast_'+name,'KHL','F+D',[q['forecast'] for q in evidence],[q[name] for q in evidence],[q['role_prior'] for q in evidence],'km/h'))
    save('IndependentSpeed',evidence);save('SpeedTests',cal)
    grades={key(x):x['grade'] for x in read('Cells20')}
    for r,p in pro.items():
        current=sc.get((r,2025));prior=sc.get((r,2024))
        if p['league']!='KHL' or not current or grades[r,'speed']!='E':continue
        a=current;include=prior and prior['games']>=30 and prior['arenas']>=6
        n=a['games'];k=prior['games'] if include else 0
        v=(a['adjusted_p90']*n+(.5*k*prior['adjusted_p90'] if include else 0))/(n+.5*k)
        weight=(n+.5*k)/(n+.5*k+30)
        delta=clip((75+12.8*(v-34)/1.5-int(p['speed']))*weight,-12,12)
        reason=f"P90 с поправкой на арену {a['adjusted_p90']:.2f} км/ч за {n} игр на {a['arenas']} аренах. "
        if include:reason+=f"Ранее {prior['adjusted_p90']:.2f} за {k}. "
        if n<30 or a['arenas']<6 or a['seconds']/n<480:
            reason+='Мало игр, арен или времени.';delta=0
        elif include and abs(prior['adjusted_p90']-a['adjusted_p90'])>2.5:
            reason+='Проверить расхождение сезонов.';delta=0
        elif min(t['low'] for t in cal)<=0:
            reason+='Не подтверждено.';delta=0
        else:reason+='Подстановка E, шкала повторной скорости v4. Вес '+str(round(weight,2))+'.'
        add(r,'speed',v,'km/h',n+k,'PS-G01',a['url'],reason,delta,'medium' if delta else 'low',prior['url'] if include else None)
    for x in read('recommendations',L/'nhl'):
        r=x['rating_id']
        if pro[r]['league']=='NHL':
            add(r,x['skill'],x['value'],x['unit'],x['denominator'],'PS-V21-N01 PS-V21-N02 PS-N10',x['url'],x['note'],x['delta'],other=x['url25'])
    save('Proposals',updates.values())
    print('nonzero',Counter((pro[r]['league'],s) for (r,s),u in updates.items() if u['proposal']))
    for t in tests+cal:print(t['league'],t['position'],t['test'],t['n'],t['gain'],t['low'])
    return updates
def apply():
    raw=raw51();der=proposals();profiles=index(read('Profiles51'))
    allcells=defaultdict(list)
    for u in read('Cells20'):allcells[u['rating_id']].append(u)
    decisions=[];out=[]
    for r,p in profiles.items():
        q=dict(p);edits=[];ovr=0
        for c in allcells[r]:
            s=c['skill'];u=der.get((r,s));before=raw[r,s];d=u['proposal'] if u else 0
            after=clip(before+d,1,99);j=floor(after+.5);inc=j-c['before']
            if inc:edits.append(s)
            q['raw_'+s]=after;q[s]=str(j);ovr+=j*c['weight']
            decisions.append(dict(rating_id=r,name=p['name'],league=p['league'],position=p['position'],skill=s,label=c['label'],grade51=c['grade'],raw51=before,raw21=after,before=c['before'],after=j,delta=inc,weight=c['weight'],impact100=c['weight']*inc,changed=int(bool(inc)),estimate='research' if inc else 'v5.1',**({k:v for k,v in u.items() if k not in ('skill','rating_id')} if u else dict(note='Оставлено v5.1. Нет проверенного основания для изменения.'))))
        assert sum(x['before']*x['weight'] for x in allcells[r])==int(p['overall100'])
        q.update(overall100=str(ovr),overall=str((ovr+50)//100),changed=len(edits),skills_changed='|'.join(edits),before100=int(p['overall100']),delta100=ovr-int(p['overall100']))
        for k in ('strengths','relative_lows','missing','grades','personal','new_cells','synthetic'):q[k+'51']=q.pop(k)
        out.append(q)
    save('Decisions',decisions);save('Profiles21',out);save('Edits',(x for x in decisions if x['changed']))
    print(Counter(x['league'] for x in out if x['changed']))
    checkpoint('profiles')
if __name__=='__main__':apply()
