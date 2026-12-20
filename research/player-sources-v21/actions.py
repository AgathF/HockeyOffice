"""NHL faceoff matchups and Russian panels. Do not treat a re-aggregation as new tracking."""
from panel import *
def run():
    path=NHL/'NHL-Opening-v3/raw/v2/skills'
    assert sha(path/'pbp25.csv')=='ebdfa0ea9f2f01bfca93ed113fb6ab480610ca2fbbcb672deb4c07242655c206'
    box={(x['gameid'],'nhl'+x['playerId']):x['abbrev'] for x in rows(path/'box25.csv') if x['playerId']}
    ids={a:r['rating_id'] for r in old('Start') for a in r['aliases'].split('|') if a.startswith('nhl')}
    prof=index(read('Profiles51'));known={(r['rating_id'],r['lg'],r['year'],r['metric']) for r in read('FeatureSamples',V4.parent)}
    pairs=[];seen=set();reject=Counter();faces=defaultdict(list);facts=[]
    for i,x in enumerate(rows(path/'pbp25.csv'),2):
        if x['typeDescKey']!='faceoff' or x['seasonIdx'] not in ['2','3']:continue
        g=x['gameid'];d=x['gameDate'];e=x['eventId']
        assert d<'2026-08-01' and x['idx_season']=='20252026' and (g,e) not in seen;seen.add((g,e))
        if not (x['details.winningPlayerId'] and x['details.losingPlayerId']):reject['no_id']+=1;continue
        a,b=['nhl'+str(int(float(x['details.'+k+'PlayerId']))) for k in ('winning','losing')]
        c,o=box.get((g,a)),box.get((g,b));z=x['details.zoneCode']
        if not c or not o or c==o or c!=x['details.eventOwnerTeam'] or z not in ['O','N','D']:reject['box_or_zone']+=1;continue
        stage='REG' if x['seasonIdx']=='2' else 'PO';url=f'https://api-web.nhle.com/v1/gamecenter/{g}/play-by-play'
        pairs.append(dict(event_id=g+'-'+e,game=g,date=d,stage=stage,winner=ids.get(a),loser=ids.get(b),winner_nhl=a,loser_nhl=b,winner_zone=z,club=c,opponent=o,source_row=i,url=url))
        for p,q,zone,club,win in [(a,b,z,c,1),(b,a,dict(O='D',D='O',N='N')[z],o,0)]:
            if stage=='REG':faces[p].append((d,q,zone,club,win,i,url))
    save('Faceoffs',pairs)
    print('faceoff exclusions',reject)
    # Opponent success against other skaters only. Never use post-boundary results in a prediction.
    metrics={};tests=[]
    for window in ('train','test','full'):
        def include(d):return window=='full' or ((window=='train')==(d<'2026-01-01'))
        tot=defaultdict(Counter);duel=defaultdict(Counter)
        for p,ls in faces.items():
            for d,q,z,c,w,i,url in ls:
                if not include(d):continue
                tot[p].update(n=1,w=w);duel[p,q].update(n=1,w=w)
        for p,ls in sorted(faces.items()):
            r=ids.get(p)
            if not r or prof[r]['position']=='G':continue
            groups=defaultdict(list)
            for d,q,z,c,w,i,url in ls:
                if not include(d):continue
                rest=tot[q]-duel[q,p]
                opp=(rest['w']+100)/(rest['n']+200)
                groups[z,c].append((w,opp,i,url))
            if not groups:continue
            n=tot[p]['n'];w=tot[p]['w'];adj=sum(opp-.5 for v in groups.values() for _,opp,_,_ in v)/n
            metrics[r,window]=dict(rating_id=r,window=window,draws=n,wins=w,actual_pct=100*w/n,opponent_pp=100*adj,estimate_pct=50+100*(w-.5*n+n*adj)/(n+200),clubs='|'.join(sorted({k[1] for k in groups})),url=next(iter(groups.values()))[0][3])
            if window!='full':continue
            for (z,c),v in sorted(groups.items()):
                facts.append(dict(rating_id=r,skill='faceoff',observed_league='NHL',club=c,season=2025,stage='REG',date=None,game=None,metric='wins_zone_'+z,value=sum(t[0] for t in v),unit='wins',denominator=len(v),kind='direct',source_id='PS-N7',url=v[0][3],source_row=str(v[0][2]),identity='NHL ID + обе заявки и команда победителя',confidence='high' if len(v)>=100 else 'low',novelty='derived',note='Исходы по зоне игрока. События в Faceoffs. Соперник против остальных, сглаженная доля '+str(round(100*mean(t[1] for t in v),2))+'%.',event_id=f'zone-{r}-{z}-{c}'))
    save('FaceoffModel',metrics.values())
    sub=[r for r in prof if all(metrics.get((r,w),{}).get('draws',0)>=100 for w in ('train','test'))]
    for k in ['prior','matchup']:
        a=[metrics[r,'train'] for r in sub];b=[metrics[r,'test']['actual_pct'] for r in sub]
        prior=[100*(x['wins']+100)/(x['draws']+200) for x in a]
        pred=prior if k=='prior' else [x['estimate_pct'] for x in a]
        tests.append(report(k,'NHL','F+D',pred,b,[50]*len(a) if k=='prior' else prior,'pp','до 01.01.26 → после, REG'))
    save('FaceoffTest',tests)
    # Russian seasonal panels. Personal league appearances, never roster assignments.
    for u in read('SeasonPanel'):
        r=u['rating_id'];year=u['season'];lg=u['league']
        if u['position']=='G':continue
        for skill,metric,src,val,den,unit,kind,threshold in [
          ('faceoff','win_pct','fo',u['wins'],u['draws'],'wins','direct',100),
          ('shot_block','blocks60','blocks60',u['blocks'],u['block_seconds'],'blocks','direct',10800),
          ('passing','pass_pct','accuracy',u['complete'],u['attempts'],'passes','proxy',300)]:
            if not den or (metric=='pass_pct' and year>=2024):continue
            seen51=(r,lg,year,src) in known
            # A season total already in v5.1 is an audit, not a new measurement.
            facts.append(dict(rating_id=r,skill=skill,observed_league=lg,club=u['clubs'],season=year,stage='REG',date=None,game=None,metric='reg_'+metric,value=val,unit=unit,denominator=den,kind=kind,source_id=u['source_id'],url=u['url'],source_row=u['source_rows'],identity='ID после проверок G01/G02/V6',confidence='medium' if den>=threshold else 'low',novelty='check' if seen51 else 'derived',note='Итог из SeasonPanel. Знаменатель '+('секунды' if unit=='blocks' else 'попытки')+'. Не складывать с протоколами. '+('Вход v5.1 уже есть.' if seen51 else 'Новый срез прежних строк.'),event_id=f'{lg}-{year}-{r}-{metric}'))
    for x in old('G02Seasons'):
        if not x['usable'] or x['season'] not in (2023,2024):continue
        r=x['rating_id'];y=x['season'];seconds=x['gp']*x['toi_s_g']
        if r not in prof or not seconds:continue
        for col,s,oldmetric in [('intercepts','hockey_sense','intercept'),('takeaways','stick_check','take')]:
            if x[col] is None:continue
            facts.append(dict(rating_id=r,skill=s,observed_league='KHL',club=x['club'],season=y,stage='REG',date=None,game=None,metric=col,value=x[col],unit='events',denominator=seconds,kind='proxy',source_id='PS-G02',url=x['url'],source_row=str(x['source_row']),identity=x['identity'],confidence='low',novelty='check' if (r,'KHL',y,oldmetric) in known else 'derived',note=f"Знаменатель в секундах по среднему. {x['exposure_role']}. Нет всех попыток.",event_id=f"G02-{x['source_row']}-{col}"))
    save('ActionLinks',facts)
    print(tests);print(Counter((a['metric'],a['novelty']) for a in facts))
    checkpoint('actions')
if __name__=='__main__':run()
