"""Audit the fixed NHL skater cohort before any rating changes. No fitting."""
from pathlib import Path
import sys
import unicodedata
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from core import HOME,S,L,N,read,lines,sha,idx,save,csv,json,defaultdict,Counter

OUT=L/'nhlrisk'
V4=HOME/'Research-PlayerSkills-v4/research/skills4/local/stage4'
V3=HOME/'Research-PlayerSkills-v3/research/skills3/local/stage'
NH=HOME/'Research-NHL-v3/research/nhl/local'
SRC=Path(__file__).parent
def table(p,sep=','):
    with p.open(encoding='utf-8-sig',newline='') as f:
        yield from csv.DictReader(f,delimiter=sep)
def fold(n):
    return ''.join(t for t in unicodedata.normalize('NFKD',n.lower()) if t.isalpha())
def integer(s):
    return int(float(s)) if s not in ('',None,'-') else None
def check(p,h):
    assert sha(p)==h,p
def run():
    check(OUT/'strength.ndjson','3a6a47c61a38831ac7d9fc59ce55e72bd6d7a75f193ecb045c6e10ad5bc029a8')
    check(OUT/'scouting.ndjson','550a8c41f7b3c04893f56289e069fd4193f6408de6e55b9f7631ebfde1f59a1a')
    check(N/'box25.csv','af23fcd0a5557443fc12b2a4b564e01d0785f83be2c4dac4cda5704db4d52564')
    pairs=[p for p in table(HOME/'Notes/HockeyOffice-v6-Pairs.csv',';')
           if p['league']=='NHL' and p['position']!='G' and p['new_lt_2_5']=='1']
    cohort=sorted({p['rating_id_'+i] for p in pairs for i in 'AB'})
    assert len(cohort)==75 and len(pairs)==113
    initial=idx(read('Profiles51'))
    known=idx(read('People21'))
    roster={'nhl'+str(x[0]):x for x in json.load(open(NH/'stage3/OpeningRosterAugust.json',encoding='utf8'))}
    scope=idx(read('NhlScope',V4))
    toi=idx(lines(OUT/'strength.ndjson'))
    catalog=idx(table(SRC/'sources.csv',';'),'source_id')
    old=idx(read('Registry21'),'source_id')
    assert set(old).isdisjoint(catalog)
    assert not {r['url'] for r in old.values()} & {r['url'] for r in catalog.values()}
    v1=N.parents[1]/'v1'
    summary={'nhl'+x['playerId']:x for x in table(v1/'skater26.csv') if x['skater_report']=='summary' and x['seasonId']=='20252026'}
    season={'nhl'+x['PlayerID']:x for x in table(v1/'2025-2026_skater_data.csv')}
    history=defaultdict(list)
    for x in read('History',V4):
        k=x['rating_id']
        if k not in cohort:continue
        assert int(x['season'])<=2025
        history[k].append({**x,'season':int(x['season']),'gp':int(x['gp'])})
    tracker=defaultdict(dict)
    for x in read('PlayerTracking',V3):
        if x['id'] in cohort and x['season']==2025 and x['stage']=='RS':
            tracker[x['id']][x['metric']]=x['value']
    oldso={(x['rating_id'],x['season'],x['club']):(x['value'],x['denominator']) for x in read('FactIndex21')
           if x['source_id']=='PS-N8' and x['metric']=='shootout_goals' and x['rating_id'] in cohort}
    published={}
    for part in ('cards','extra'):
        for aid,name,dob,pos,y,club,gp,g,a,pct in read(part,S/'local/intl'):
            published[str(aid),y,club]=(gp,g,a)
    extra=defaultdict(list)
    seen=set()
    for x in lines(OUT/'scouting.ndjson'):
        k=x['rating_id']
        assert k in cohort and 2021<=x['season']<=2025
        x.setdefault('stage','REG')
        key=(k,x['season'],x['league'],x['club'],x['stage'])
        assert key not in seen and x['source_id'] in (old|catalog)
        seen.add(key)
        for f in ('shots','blocks','so_attempts','so_goals','ppg','shg','shifts','sec','fow','fo','dob','role','points'):
            x.setdefault(f,None)
        if x['g'] is not None and x['a'] is not None:x['points']=x['g']+x['a']
        if x['so_attempts'] is not None:
            assert 0<=x['so_goals']<=x['so_attempts']
        x['old_card']=0
        if x['source_id']=='PS-N8':
            assert x['dob']==roster[k][9]
            assert (x['role']=='D')==(initial[k]['position']=='D')
            assert fold(x['name'])==fold(roster[k][6]) or k in ('nhl8481679','nhl8481737'),(x['name'],roster[k][6])
            aid=x['url'].split('/player/')[1].split('/')[0]
            oldrow=published.get((aid,x['season'],x['club']))
            if oldrow:
                assert oldrow==(x['gp'],x['so_goals'],x['so_attempts']),(x,oldrow)
                x['old_card']=1
            x['url']='https://theahl.com/stats/player/'+aid
        elif x['url']!=catalog[x['source_id']]['url']:
            raise ValueError(x)
        x['old_so']=0
        prev=oldso.get((k,x['season'],x['club'])) if x['league']=='AHL' else None
        if prev and x['so_attempts'] is not None:
            assert prev==(x['so_goals'],x['so_attempts'])
            x['old_so']=1
        x['match51']=int(any(h['season']==x['season'] and h['league'] in (x['league'],{'AHL':'АХЛ'}.get(x['league'])) for h in history[k]))
        x['source_scope']='same AHL feed' if x['league']=='AHL' else 'separate competition'
        extra[k].append(x)
    indicators=[]
    for k in cohort:
        for x in extra[k]:
            # Context-dependent finishing, not a pure skill. No inferred strength.
            def link(skill,kind,value,unit,den):
                indicators.append(dict(rating_id=k,skill=skill,kind=kind,source_id=x['source_id'],
                    observed_league=x['league'],season=x['season'],stage=x['stage'],club=x['club'],
                    value=value,unit=unit,denominator=den,url=x['url'],observation=None))
            if x['shots'] and x['g'] is not None:
                assert 0<=x['g']<=x['shots']
                link('finishing','proxy',x['g'],'goals / shots on target',x['shots'])
            if x['blocks'] is not None and x['gp']:
                link('shot_block','direct',x['blocks'],'blocks / games',x['gp'])
            if x['so_attempts'] and not x['old_so']:
                link('shootout','direct',x['so_goals'],'goals / shootout attempts',x['so_attempts'])
            if x['fo']:
                assert 0<=x['fow']<=x['fo']
                link('faceoff','direct',x['fow'],'wins / draws',x['fo'])
    for k,s,y,league,club,observation in [
        ('nhl8485395','PS-V6-N27',2024,'NCAA','Boston College','Хейгенс. Автор отмечает создание моментов передачами и сохранение контроля под давлением. Полный знаменатель неизвестен.'),
        ('nhl8484148','PS-V6-N28',2022,'OHL','London Knights','Бонк. Обзор указывает на рискованные передачи при выходе из зоны без очевидного адресата. Полный знаменатель неизвестен.')]:
        indicators.append(dict(rating_id=k,skill='passing',kind='expert',source_id=s,
            observed_league=league,season=y,stage='REVIEW',club=club,value=None,unit='qualitative',
            denominator=None,url=catalog[s]['url'],observation=observation))
    save('links',indicators,OUT)
    print('links',Counter(x['skill'] for x in indicators),len({x['rating_id'] for x in indicators}))
    save('external',[x for k in cohort for x in extra[k]],OUT)
    save('history',[x for k in cohort for x in history[k]],OUT)
    matches=defaultdict(lambda:defaultdict(int))
    data=defaultdict(list)
    for i,x in enumerate(table(N/'box25.csv'),2):
        if x['seasonIdx'] not in ('2','3'):continue
        assert '2025-08-01'<=x['gameDate']<'2026-07-01'
        k='nhl'+x['playerId']
        m=x['gameid']
        matches[m][x['abbrev']]+=integer(x['goals']) or 0
        if k not in cohort:continue
        assert (x['position']=='D')==(initial[k]['position']=='D')
        minute,sec=map(int,x['toi'].split(':'))
        fields={f:integer(x[f]) for f in 'hits takeaways giveaways blockedShots shifts sog goals assists'.split()}
        data[k].append(dict(rating_id=k,stage='RS' if x['seasonIdx']=='2' else 'PO',
            game=m,club=x['abbrev'],date=x['gameDate'],seconds=minute*60+sec,**fields,
            source_id='PS-N7',source_row=i,url='https://api-web.nhle.com/v1/gamecenter/'+m+'/boxscore'))
    assert {m for m in matches if m.startswith('202502')}=={str(2025020000+j) for j in range(1,1313)}
    assert all(len(v)==2 for v in matches.values())
    registered=Counter(t for m,v in matches.items() if m.startswith('202502') for t in v)
    assert len(registered)==32 and set(registered.values())=={82}
    # Prior regular-season goal difference per game, leaving current game out.
    # Excludes shootout deciders, because the box reports individual goals.
    fixture={x['game']:x['date'] for yy in data.values() for x in yy}
    for x in table(N/'box25.csv'):
        if x['gameid'] in matches:fixture[x['gameid']]=x['gameDate']
    before={}
    gd=Counter()
    games=Counter()
    for m in sorted(matches,key=lambda t:(fixture[t],t)):
        for t,g in matches[m].items():
            before[m,t]=(games[t],round(gd[t]/games[t],4) if games[t] else None)
            if m.startswith('202502'):
                games[t]+=1
                gd[t]+=2*g-sum(matches[m].values())
    for k in cohort:
        for x in data[k]:
            opp,=set(matches[x['game']])-{x['club']}
            n,rate=before[x['game'],opp]
            x.update(opponent=opp,opponent_prior_games=n,opponent_prior_gd_gp=rate)
    save('games',[x for k in cohort for x in data[k]],OUT)
    shots=defaultdict(list)
    for x in read('NhlShotEvents',V4):
        if x['id'] in cohort and x['stage']=='RS':
            assert x['date']<'2026-07-01'
            shots[x['id']].append(x)
    group=Counter()
    persons=[]
    roles=[]
    for k in cohort:
        p=initial[k]
        who=known[k]
        brief=roster[k]
        assert p['id']==k==scope[k]['id'] and scope[k]['name_en']==brief[6] and p['league']=='NHL'
        reg=[x for x in data[k] if x['stage']=='RS']
        gp=len(reg)
        assert gp==len(set(x['game'] for x in reg))==int(p['gp25'])
        assert (k in season)==(gp>0)==(k in toi)==('speed_kmh' in tracker[k])
        check1=integer(summary[k]['gamesPlayed']) if k in summary else None
        check2=integer(season[k]['GP']) if gp else None
        assert (check1 is None or 0<check1<=gp) and (check2 is None or check2==gp)
        assert not gp or gp in (check1,check2)
        reports=(f"skater26 {check1 or '—'}, IceAnalytics {check2 or '—'}")
        group['0' if not gp else '1-9' if gp<10 else '10+']+=1
        seconds=sum(x['seconds'] for x in reg)
        shifts=sum(x['shifts'] for x in reg)
        t=toi.get(k,{})
        if gp:
            assert t['games']==gp and fold(t['name'])==fold(brief[6])
            err=seconds/gp-(t['ev']+t['pp']+t['pk'])
            roles.append({**t,'difference_sec':round(err,3),'accepted':int(abs(err)<=2)})
            if abs(err)>2:t={}
        oldahl=[x for x in history[k] if x['season']==2025 and x['league']=='АХЛ' and x['stage']=='Регулярка']
        latest=[x for x in extra[k] if x['season']==2025 and x['stage']!='PO']
        ahl=[x for x in latest if x['league']=='AHL']
        def total(seq,f):
            return sum(x[f] for x in seq) if seq and all(x[f] is not None for x in seq) else None
        attempts=total(ahl,'so_attempts')
        so=f"{total(ahl,'so_goals')}/{attempts}" if attempts else ('нет попыток' if attempts==0 else None)
        signals=set(x['source_id'] for x in extra[k] if x['source_id']!='PS-N8')
        checks={'nhl8485395':'PS-V6-N27','nhl8484148':'PS-V6-N28','nhl8482168':'PS-V6-N29',
                'nhl8483435':'PS-V6-N30','nhl8482873':'PS-V6-N31'}
        if k in checks:signals.add(checks[k])
        if t:signals.add(t['source_id'])
        note={'nhl8485395':'Обзор Хейгенса под давлением, нет серий попыток',
              'nhl8484148':'Ранний отчёт Бонка о выходах через пас, нет серии',
              'nhl8482168':'Амплуа D по клубу и протоколам, RW у поставщика времени',
              'nhl8483435':'Дата рождения расходится в АХЛ. Только сводка CHL',
              'nhl8482766':'Дата рождения расходится в АХЛ. Только сводка Calgary',
              'nhl8479644':'Сумма АХЛ двух клубов, не только Bridgeport'}.get(k)
        if not gp:assert latest and all(x['stage']!='PO' for x in data[k])
        beforeyrs={h['season'] for h in history[k]}
        afteryrs=beforeyrs|{x['season'] for x in extra[k]}
        near=shots[k]
        opponent=[x['opponent_prior_gd_gp'] for x in reg if x['opponent_prior_gd_gp'] is not None]
        ext=' · '.join(f"{x['league']} {x['club']} {x['gp']}" for x in latest)
        types=[]
        if reg:types.extend(['смены', 'контакты', 'отборы', 'пик EDGE'])
        if near:types.append('броски с геометрией')
        if t:types.append('EV/PP/PK')
        if ahl:types.append('практика АХЛ')
        if attempts:types.append('буллиты АХЛ')
        if any(x['league']!='AHL' for x in latest):types.append('другие турниры')
        persons.append(dict(rating_id=k,name=p['name'],name_en=brief[6],position=p['position'],club=p['club'],status=p['status'],role=who['role'],
            games25=int(p['gp25']),verified_gp=gp,verify='0 по 1312 играм, заявка организации есть' if not gp else
                reports,skater26_gp=check1,archive_gp=check2,
            nhl25_clubs=' / '.join(sorted({x['club'] for x in reg})),po25=len(data[k])-gp,
            shifts=shifts if gp else None,toi_min=round(seconds/60,2) if gp else None,
            ev_sec_gp=t.get('ev'),pp_sec_gp=t.get('pp'),pk_sec_gp=t.get('pk'),
            shift_avg_s=round(seconds/shifts,2) if shifts else None,opponent_gd_gp=round(sum(opponent)/len(opponent),3) if opponent else None,opponent_n=len(opponent),
            takeaways=total(reg,'takeaways'),giveaways=total(reg,'giveaways'),hits=total(reg,'hits'),
            shots_on_goal=total(reg,'sog'),shots_with_location=len(near) if reg else None,
            shot_mean_ft=round(sum(float(x['distance_ft']) for x in near)/len(near),2) if near else None,
            peak_kmh=tracker[k].get('speed_kmh'),bursts20=tracker[k].get('bursts_20plus'),
            seasons_before=len(beforeyrs),seasons_after=len(afteryrs),history_rows=len(history[k]),external_rows=len(extra[k]),
            old_ahl_gp25=total(oldahl,'gp'),old_ahl_partial=int(any(int(x['partial']) for x in oldahl)) if oldahl else None,
            other25=ext or None,ahl_gp25=total(ahl,'gp'),ahl_shots25=total(ahl,'shots'),ahl_so25=so,
            old_source='PS-N8' if any(x['source_id']=='PS-N8' for x in extra[k]) else None,new_sources=' '.join(sorted(signals)) or None,
            action_types=', '.join(types),note=note,
            confidence=('Низкая для переноса' if gp<10 else 'Средняя для роли, ограниченная для навыков'),
            gaps='Нет полной разметки давления, входов, выходов, возвратов и всех единоборств.'+(' Недостаточно минут НХЛ.' if gp<10 else ''),
            transfer='Без поправки по другим лигам, нет общей нагрузки и проверенного переноса.'))
    assert group=={'0':24,'1-9':47,'10+':4}
    save('players',persons,OUT)
    save('toi',roles,OUT)
    print(group,len(roles),len(seen),Counter(x['accepted'] for x in roles))
    print('TOI exceptions',[(x['name'],x['difference_sec']) for x in roles if not x['accepted']])
if __name__=='__main__':run()
