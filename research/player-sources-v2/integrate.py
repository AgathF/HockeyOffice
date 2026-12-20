"""Build reversible fact pointers, per-league skill coverage and per-person gaps."""
from core import *
import re,sys
from g01 import base
def observations():
    extra={r['khl_id']:r['rating_id'] for r in read('IdentityReview') if r['decision']=='confirmed'}
    for i,x in enumerate(read('StatsKHL'),1):
        if x['khl_id'] in extra:
            x.update(rating_id=extra[x['khl_id']],identity_ok=1)
        if not (x['identity_ok'] and x['seconds']):continue
        g=x['role']=='goaltender'
        fields=[]
        if x['speed_ok'] and x['row']!=71948:fields.append(('speed','topSpeed',x['topSpeed'],'km/h',None,'tracking'))
        if x['attempts']:fields.append(('g_stick' if g else 'passing','successfulPasses',x['completed'],'passes',x['attempts'],'proxy'))
        if not g and x['distance_km'] and 'mean_gt_peak' not in x['flags']:fields.append(('endurance','distance_km',x['distance_km'],'km',x['seconds'],'proxy'))
        for s,m,val,u,den,k in fields:
            yield 'StatsKHL',i,dict(rating_id=x['rating_id'],skill=s,metric=m,value=val,unit=u,denominator=den,league='KHL',club=x['club'],period=x['date'],stage='REG',game=x['game'],url=base+'player_game_stats.csv#L'+str(x['row']),row=x['row'],source='G01',kind=k,season=x['season'])
    for i,x in enumerate(read('G02Seasons'),1):
        if not x['usable']:continue
        for sk,m in [('endurance','ev_s_g'),('positioning','pk_s_g'),('off_puck','pp_s_g')]:
            if x[m] is None:continue
            yield 'G02Seasons',i,dict(rating_id=x['rating_id'],skill=sk,metric=m,value=x[m],unit='s/game',denominator=x['gp'],league='KHL',club=x['club'],period=str(x['season'])+'/'+str(x['season']+1)[-2:],stage=x['stage'],url=x['url'],row=x['source_row'],source='G02',kind='context',season=x['season'])
    for i,x in enumerate(read('GapsFacts'),1):
        if x['status'] not in ('official_peak','official_pass'):continue
        yield 'GapsFacts',i,dict(rating_id=x['rating_id'],skill=x['skill'],metric=x['metric'],value=x['value'],unit=x['unit'],denominator=x['denominator'],league=x['observed_league'],club=x['club'],period=str(x['season'])+'/'+str(x['season']+1)[-2:],stage=x['stage'],url=x['url'],row=x['locator'],source=x['source_code'],kind='direct' if x['skill']=='speed' else 'proxy',season=x['season'])
    for t in ['VHLFacts','NHLFacts','ExtraNHL','EventFacts','G03Facts','ReserveFacts']:
        if '--partial' in sys.argv and not (tables/(t+'.jsonl')).exists():continue
        for i,x in enumerate(read(t),1):yield t,i,x
def csvout(path,arr):
    with path.open('w',encoding='utf-8-sig',newline='') as h:
        f=csv.DictWriter(h,fieldnames=list(arr[0]),delimiter=';')
        f.writeheader();f.writerows(arr)
def main():
    global active
    prof={r['rating_id']:r for r in read('Start')}
    active=set(prof)
    grade={(r['rating_id'],r['skill']):r['grade'] for r in read('Baseline')}
    skills={r['skill']:r['label'] for r in read('CatalogSkills')}
    speed={r['rating_id']:r for r in read('SummaryKHL')}
    basecov={(r['league'],r['skill']):r for r in read('BaseCoverage')}
    old={x['rating_id']:x for x in evidence('Speed425')}
    assert Counter(x['speed_window'] for x in old.values())=={None:373,'Архив КХЛ':22,'Архив СМИ':2,'2022–26':28}
    assert [sum(x['group']=='Нужна скорость' and x['positive']>=n for x in speed.values()) for n in (1,30)]==[327,290]
    assert sum(x['group']=='Нужны передачи' and x['positive']>0 for x in speed.values())==19
    assert all(x['identity'] for x in speed.values() if x['group'] in ('Нужна скорость','Нужны передачи') and x['positive'])
    # Keep one original order pointer even when two skills point to one row.
    counter=Counter();codes=defaultdict(set);info=defaultdict(set);periods=defaultdict(set);by=defaultdict(set);feeds=defaultdict(set)
    sources={x['code']:x for x in read('Catalog')}
    def obsindex():
        for t,i,x in observations():
            rid=x['rating_id'];sk=x['skill'];k=x['kind'];src=x['source'];p=prof[rid];lg=p['league']
            if (rid,sk) not in grade:raise ValueError((t,i,rid,sk,x))
            assert k in ('direct','tracking','proxy','context'),(t,k)
            dt=str(x.get('date') or x['period']);season=int(x.get('season') or dt[:4])
            if season>=10**6:season//=10000
            if re.fullmatch(r'\d{4}-\d\d-\d\d',dt):
                assert dt<'2026-08-01',x
                season=int(dt[:4])-int(int(dt[5:7])<8)
            assert season<=2025,(t,season,dt)
            window='recent' if season>=2022 else 'archive'
            row=str(x['row']);url=x['url'];obs=x['league']
            assert url and row and obs
            key=f'{t}/{i}/{sk}'
            counter[src]+=1;codes[src].add(sk)
            for tag,v in [('url',url),('unit',x['unit']),('stage',x['stage']),('league',obs),('year',season)]:info[src,tag].add(v)
            periods[rid].add(obs);feeds[rid].add(src)
            for tag in [k,'any',window,'same' if obs==lg else 'foreign']:
                by[rid,tag].add(sk)
            if k!='context':
                by[rid,'usable'].add(sk)
                by[rid,'usable_'+window].add(sk)
                if obs==lg:by[rid,'local'].add(sk)
            yield dict(fact_key=key,rating_id=rid,skill=sk,grade51=grade[rid,sk],current_league=lg,observed_league=obs,club=x['club'],period=dt,stage=x['stage'],window=window,game=str(x.get('game') or x.get('game_id') or '') or None,source_id='PS-'+src,source_row=row,metric=x['metric'],value=x['value'],unit=x['unit'],denominator=x.get('denominator'),kind=k,table=t,table_row=i,url=url)
    save('FactIndex',obsindex())
    save('AppliedSources',(dict(source_id='PS-'+k,code=k,n=counter[k],skills='|'.join(sorted(codes[k])),league='|'.join(sorted(info[k,'league'])),stage='|'.join(sorted(info[k,'stage'])),units='|'.join(sorted(str(x) for x in info[k,'unit'])),start=min(info[k,'year']),end=max(info[k,'year']),example=min(info[k,'url'])) for k in sorted(counter)))
    def labelset(items):return ', '.join(skills[k] for k in skills if k in items)
    persons=[]
    for rid,x in prof.items():
        lg=x['league'];known={s for s in skills if (rid,s) in grade and grade[rid,s]!='E'}
        gap={s for s in skills if grade.get((rid,s))=='E'}
        usable=by[rid,'usable'];allsk=by[rid,'any'];summary=speed.get(rid,{})
        notes=[]
        if not x['club']:notes.append('Стартовый клуб не подтверждён')
        if x['position']=='G':
            if 'g_stick' in gap and not summary.get('attempts') and rid!='sim100350':notes.append('Нужны попытки передач')
            if 'g_behind_net' in gap:notes.append('Нужны ситуации выбора выхода')
        else:
            if x['speed']!='A' and 'speed' not in usable:notes.append('Проверить пик')
            if 'speed' in by[rid,'tracking']:notes.append('Проверить ряд G01' if summary.get('valid',0)>=30 else 'Короткий ряд G01')
        if rid=='sim100070':notes.append('Пик 39,17 отложен')
        persons.append(dict(league=lg,name=x['name'],club=x['club'] or None,position=x['position'],status=x['status'],id=x['id'],rating_id=rid,known51=len(known),missing51=len(gap),direct=len(by[rid,'direct']),tracking=len(by[rid,'tracking']),proxy=len(by[rid,'proxy']),context=len(by[rid,'context']),recent=len(by[rid,'usable_recent']),archive=len(by[rid,'usable_archive']),usable=len(usable),same_league=len(by[rid,'local']),new_E=len(usable&gap),direct_E=len(by[rid,'direct']&gap),observed_leagues=' | '.join(sorted(periods[rid])),sources=' '.join(sorted(feeds[rid])),known=labelset(known),added=labelset(usable),context_only=labelset(allsk-usable),check=' · '.join(notes) or 'Сравнить роль и длительность',absent=labelset(gap-usable),new_E_keys='|'.join(sorted(usable&gap)),missing_keys='|'.join(sorted(gap-usable)),aliases=x['aliases']))
    for r in persons:
        rid=r['rating_id'];p=prof[rid]
        known2=set()
        if p['latest_peak'] is not None:known2.add('speed')
        if p['stick_pass_windows']:known2.add('g_stick')
        r['overlap_evidence']=len(set(r['new_E_keys'].split('|'))&known2)
        r['after_evidence']=r['new_E']-r['overlap_evidence']
    save('Players',persons)
    csvout(out/'HockeyOffice-PlayerSources-v2.csv',persons)
    coverage=[];leagues=[]
    for lg in ['KHL','VHL','NHL']:
        z=[x for x in persons if x['league']==lg]
        for s in skills:
            current=basecov[lg,s];rs=[r['rating_id'] for r in z if (r['rating_id'],s) in grade]
            assert len(rs)==current['profiles']
            q=dict(current)
            for a in ('direct','tracking','proxy','context','any','usable','local','usable_recent','usable_archive'):
                q[a]=sum(s in by[r,a] for r in rs)
            q['direct_E']=sum(s in by[r,'direct'] and grade[r,s]=='E' for r in rs)
            q['new_E']=sum(s in by[r,'usable'] and grade[r,s]=='E' for r in rs)
            q['missing']=q['E']-q['new_E']
            coverage.append(q)
        stats=dict(league=lg,profiles=len(z),unique=len({r['rating_id'] for r in z}),goalies=sum(x['position']=='G' for x in z))
        for a in ('any','direct','tracking','proxy','context','local','usable','usable_recent','usable_archive','recent','archive'):
            stats[a]=sum(bool(by[r['rating_id'],a]) for r in z)
        stats['only_context']=stats['any']-stats['usable'];stats['none']=len(z)-stats['any']
        for k in ('missing51','new_E','direct_E','overlap_evidence','after_evidence'):stats[k]=sum(x[k] for x in z)
        stats['players_E']=sum(x['new_E']>0 for x in z);stats['remaining_E']=stats['missing51']-stats['new_E']
        stats['no_gain_skills']=sum(q['usable']==0 for q in coverage if q['league']==lg)
        print(stats);leagues.append(stats)
    save('SkillCoverage',coverage);save('LeagueCoverage',leagues)
    assert sum(x['profiles'] for x in coverage)==65960
    assert sum(x['new_E'] for x in coverage)==sum(x['new_E'] for x in persons)
    print(counter)
if __name__=='__main__':main()
