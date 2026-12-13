"""Offline G31-start-v2, Python 3.12. Inputs are host-only. No network or game writes."""
from pathlib import Path
import collections, csv, hashlib, json, re, shutil, sqlite3, sys, tempfile, zipfile
from datetime import date, datetime

V1='747a3c2eaaaf5604befd33952d699372c45cb1a360f91b76a615ce2668df4f7e'
P1='27cc6fc799fd2846ee1e6963abf0dd12926c8fb2c4ae27de7e483730d0e233ba'
V1DB='8624b9bcce1a3ce0567b5b53775013987a32f770f79e9e518e23ba63c9048555'
HERE=Path(__file__).resolve().parent
MODES=('strict','archive')
SLOTS=('LW','C','RW','LD','RD','G')
CUTOFF='2026-08-01'
DAY='2026-12-13'
SEP=' | '
def check(cond,why):
    if not cond: raise ValueError(why)
def digest(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def read(path,delimiter=','):
    with path.open(encoding='utf-8-sig',newline='') as f: return list(csv.DictReader(f,delimiter=delimiter))
def write(path,rows):
    rows=list(rows)
    with path.open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fieldnames=rows[0],lineterminator='\n')
        w.writeheader()
        w.writerows(rows)
def index(rows,key='player_id'):
    result={r[key]:r for r in rows}
    check(len(result)==len(rows) and '' not in result,'duplicate or empty '+key)
    return result
def query(db,sql,*params):
    return [{k:'' if v is None else str(v) for k,v in dict(row).items()} for row in db.execute(sql,params)]
def sqlrows(db,table,mode,columns,order):
    return query(db,'select '+','.join(columns)+' from '+table+' where mode=? order by '+order,mode)
def mh(n):return f'https://mhl.khl.ru/players/{n}/'
def urls(seq):return SEP.join(dict.fromkeys(x for x in seq if x))
def was_rated(r):return any(r[s] in ('1','2','3') for s in SLOTS)
def verify_tree(root):
    entries=(root/'SHA256.txt').read_text('utf-8-sig').splitlines()
    expect={line[66:]:line[:64] for line in entries}
    check(len(entries)==len(expect) and expect=={p.relative_to(root).as_posix():digest(p) for p in root.rglob('*') if p.is_file() and p!=root/'SHA256.txt'},'manifest mismatch '+str(root))
def filter_csv(base,mode,ids):
    folder=base/mode
    check(index(read(folder/'id-map.csv'))==ids,'map')
    held={(r['player_id'],r['field']) for r in read(folder/'field-holds.csv')}
    result={}
    for k,row in index(read(folder/'position-fit.csv')).items():
        if ids[k]['action']=='REVIEW' and ids[k]['start_day']=='0':
            for field in ('shoots','catches'):
                if (k,field) in held: row[field]=''
            result[k]=row
    return result

def original(data,base,db,ids,people):
    sides=index(read(data/'sides.csv'))
    obs=index(read(data/'observed.psv','|'))
    generated={r['excluded_id'] for r in read(base/'snapshot/generated.csv')}
    pool=index(read(data/'pool.csv'),'id')
    check(len(ids)==2496 and ids.keys()==people.keys()==sides.keys(),'2496 keys')
    check(len(generated)==21 and obs.keys()-ids.keys()==generated and ids.keys()-obs.keys()=={k for k in ids if ids[k]['action']=='DEFER'},'day zero')
    trial={mode:filter_csv(base,mode,ids) for mode in MODES}
    for mode,rows in trial.items():
        check(len(rows)==2474 and rows==index(query(db,'select * from (select player_id,season,as_of,LW,C,RW,LD,RD,G,shoots,catches from trial_positions where mode=?)',mode)),mode)
    holds={r['player_id'] for r in read(base/'archive/field-holds.csv')}
    p1={};staff=[];missing=[]
    for k,i in ids.items():
        person=people[k];kind=i['game_position'];league=i['league']
        check(all(i[n]==person[n] for n in ('game_position','league','club_id','start_day')),k)
        if k in obs:
            x=obs[k]
            check((x['kind'],x['league'],x['name'],x['year'])==(kind,league,person['name'],person['birth_year_game']),k)
        if league=='FA':
            x=pool[k]
            check((x['position'],x['day'],x['name'],x['birth'])==(kind,i['start_day'],person['name'],person['birth_year_game']),k)
        field='catches' if kind=='G' else 'shoots'
        check(not sides[k]['shoots' if kind=='G' else 'catches'],k)
        ref=sides[k][field]
        check(ref in ('','L','R'),k)
        cards=[];seen={ref}
        for mode in MODES:
            r=trial[mode].get(k)
            if r:
                seen.add(r[field])
                cards.append(''.join(r[s] or '?' for s in (*SLOTS,field)))
            else:cards.append('???????')
        if k in holds or len(seen-{''})>1 or k not in trial['archive']:
            cards=[c[:6]+'?' for c in cards];side='!'
        else:side=next(iter(seen-{''}),'?')
        p1[k]=[k,kind,*cards,side]
        if side not in ('L','R'):missing.append(k)
        if league=='KHL':
            x=obs[k]
            check(x['team']==i['club_id'] and x['p1']==cards[1][:6] and x['hand']==('?' if side=='!' else side),k)
            if x['staff']=='1':staff.append(k)
    rebuilt=''.join('|'.join(p1[k])+'\n' for k in sorted(p1)).encode()
    check(rebuilt==(data/'PublicPositions32.csv').read_bytes() and hashlib.sha256(rebuilt).hexdigest()==P1,'P1 bytes')
    check(len(staff)==152 and set(staff)=={k for k,i in ids.items() if i['league']=='KHL' and i['game_position']!='G' and set(p1[k][3][:6])=={'?'}},'staff')
    check(index(query(db,'select * from id_map'))==ids,'SQL ID map')
    check(len(missing)==34 and sum(not (r['shoots'] or r['catches']) for r in sides.values())==2,'missing')
    for league,counts in zip(('KHL','VHL','MHL','FA'),[(11,1),(3,1),(3,2),(11,2)]):
        check(tuple(sum(ids[k]['league']==league and (ids[k]['game_position']=='G')==g for k in missing) for g in (False,True))==counts,league)
    return trial,staff,missing,sides,p1

def side_cases(data,base,out,db,ids,people,missing,sides):
    snap=base/'snapshot'
    cases=read(snap/'case-refs.csv')+read(data/'late-checks.csv')
    links=read(data/'attribution.csv')
    famap=index(read(data/'fa-source.csv'));pool=index(read(data/'pool.csv'),'id')
    late=index(read(data/'agents.psv','|')); reviews=index(read(data/'sides.psv','|'))
    aliases=index(read(snap/'identity.csv')); pairs=index(read(data/'pairs.psv','|'),'case_id')
    check(len(aliases)==8 and len(pairs)==4 and len(reviews)==13 and len(late)==13,'cases')
    rights='https://www.khl.ru/news/2026/06/01/561886.html'
    for code,pair in pairs.items():
        a,b=[k for k,row in aliases.items() if row['case_id']==code]
        check(aliases[a]['other_id']==b and aliases[b]['other_id']==a and ids[a]['game_position']==ids[b]['game_position'],code)
        check(all(people[k]['birth_source_raw']==pair['dob'] and aliases[k]['official_id']==pair['official_id'] and ids[k]['action']=='PAIR_REVIEW' and aliases[k]['merge']=='forbidden' for k in (a,b)),code)
        pair.update(first_id=a,second_id=b,first_club=people[a]['club'],second_club=people[b]['club'],identity='same_person_high',registration='unresolved',merge='forbidden',history=aliases[a]['reference'],profile=mh(pair['official_id']),crosscheck=rights if code in ('P1','P2','P4') else '')
        db.execute("INSERT INTO proposed_people VALUES(?,?,'unresolved',0)",(code,pair['official_id']))
        for k in (a,b):db.execute('INSERT INTO proposed_alias VALUES(?,?,0)',(k,code))
    write(out/'pairs.csv',pairs.values())
    write(out/'aliases.csv',query(db,'SELECT * FROM proposed_alias ORDER BY person_key,player_id'))
    old={mode:index(read(base/mode/'position-fit.csv')) for mode in MODES}
    exceptions={mode:index(read(base/mode/'exceptions.csv')) for mode in MODES}
    held=index(read(base/'archive/field-holds.csv'))
    audit=[];evidence=[]
    for k in sorted(missing):
        i=ids[k];person=people[k];kind=i['game_position'];field='catches' if kind=='G' else 'shoots'
        ref=sides[k][field];code=i['case_id'];value='';confidence='high'
        def proof(url,label,reported='',event='',published='',precision='undated'):
            if not url:return
            check(url.startswith('https://') or url.startswith('http://'),url)
            for d in (event,published):
                if d:check(date.fromisoformat(d)<=date.fromisoformat(DAY),d)
            page=re.search(r'/transfer/(\d{4}/\d\d/\d\d)/',url)
            path_date=page[1].replace('/','-') if page else ''
            if path_date:check(date.fromisoformat(path_date)<=date.fromisoformat(DAY),path_date)
            evidence.append(dict(player_id=k,purpose=label,reported=reported,event_date=event if precision!='as_of' else '',as_of=event if precision=='as_of' else '',published=published,url_date=path_date,precision=precision,checked=DAY,url=url))
        for row in links:
            if row['player_id']==k:proof(row['url'],'G3 '+row['field'],row['value'])
        for r in cases:
            if code and r['case_id']==code:
                dt=r['observed_on'];basis=r['date_basis']
                proof(r['url'],code+' '+basis,r['reported_value'],dt if basis in ('event','issue_game','lineup_47_38_seconds','album_no_verified_grip') else '',dt if basis=='publication' else '',r['precision'])
        if k in held:
            for d,v,url in re.findall(r'(\d{4}-\d\d-\d\d) ([LR]) (https:\S+)',held[k]['detail']):
                is_draft=held[k]['reason']=='scouting_conflict'
                proof(url,held[k]['reason'],v,'' if is_draft else d,d if is_draft else '','ranking' if is_draft else 'as_of')
        if k in reviews:
            r=reviews[k]
            proof(r['extra_url'],r['extra_label'],r['extra_value'])
        if k in late:
            row=late[k];gr=famap[k]
            dob=datetime.strptime(row['birth'],'%b %d, %Y').strftime('%d.%m.%Y')
            check(person['birth_source_raw']==dob and ref==row['side']==gr['value'] and gr['field']==field and i['action']=='DEFER',k)
            proof(pool[k]['profile'],'AgentPool / ID')
            proof(gr['url'],'EP '+field,ref)
            proof(row['url'],'EP / повторная сверка только стороны и даты рождения',ref)
            decision='deferred';group='DEFER';value=ref
            reason='День '+i['start_day']+'. В P1 блокируется по action. Совпали ID, имя, класс, дата рождения и сторона. Показывать только после реального появления.'
        elif k in aliases:
            pair=pairs[code];decision='pair_hold';group='PAIR'
            proof(pair['identity_url'],'полное имя и дата рождения')
            proof(pair['rights_url'],'права',published=pair['published'],precision='publication')
            proof(pair['crosscheck'],'таблица ЦИБ, обновляемая страница',published='2026-06-01',precision='publication')
            reason=pair['note']+' Сторона не выдаётся до решения о регистрации и единой карьере.'
        else:
            r=reviews[k];check(person['birth_source_raw']==r['date_of_birth'],k)
            decision=r['decision'];confidence=r['confidence'];reason=r['reason']
            group='CLASS' if i['action']=='HOLD' else 'DOB' if field=='catches' else 'SIDE'
            proof(mh(r['profile']) if r['profile'].isdigit() else r['profile'],'профиль / '+('shoots D' if group=='CLASS' else 'сверка даты' if group=='DOB' else 'shoots'),r['side'] if group!='DOB' else r['date_of_birth'])
            proof(r['secondary'],'контекст, не переносить')
            if k not in held and group=='SIDE':
                check(ref in ('L','R') and old['archive'][k][field]==old['strict'][k][field] and ref!=old['archive'][k][field],k)
                for x in query(db,"select * from position_history where player_id=? and mode='strict' and field='shoots'",k):
                    proof(x['reference'],'IIHF as_of',x['value'],x['observed_on'],precision='as_of')
            if decision=='ordinary':
                check(ref==r['side'] and any(x['value']==ref and x['field']==field and x['player_id']==k for x in links),k)
                value=ref
        byid=[r for r in evidence if r['player_id']==k]
        check(byid and all(k in exceptions[mode] for mode in MODES),k)
        audit.append(dict(player_id=k,name=person['name'],club_at_cut_game=person['club'],league=i['league'],game_position=kind,birth_reference=person['birth_source_raw'],field=field,old_strict=old['strict'][k][field],old_archive=old['archive'][k][field],directory=ref,p1_display='?',block=held[k]['reason'] if k in held else 'disagreement' if group=='SIDE' else i['action'],group_code=group,case_id=code,start_day=i['start_day'],decision=decision,side=value,confidence=confidence,reason=reason,event_date=urls(r['event_date'] for r in byid),published=urls(r['published'] for r in byid),checked=DAY,links=urls(r['url'] for r in byid)))
        for f in ('as_of','url_date'):audit[-1][f]=urls(r[f] for r in byid)
        db.execute('INSERT INTO side_audit VALUES(?,?,?,?,?,?,?,?)',(k,field,group,ref or None,decision,value or None,confidence,reason))
    write(out/'cases-34.csv',audit);write(out/'case-sources.csv',evidence)
    write(out/'deferred.csv',query(db,'select * from deferred_reference order by player_id'))
    write(out/'ordinary.csv',query(db,'select * from ordinary_overrides order by player_id'))
    return audit

def valid_stamp(day):
    return day and date.fromisoformat(day).isoformat()==day and day<CUTOFF
def eligible_roles(rows,mode,kind):
    allowed={'F':SLOTS[:3],'D':SLOTS[3:5]}[kind]
    result={}
    for s in allowed:
        bunch=[r for r in rows if r['slot']==s]
        sheets=[r for r in bunch if r['kind']=='sheet' and valid_stamp(r['event'])]
        sufficient=len({r['event'] for r in sheets})>=2
        assigned=[r for r in bunch if kind=='F' and (r['kind']=='list' and valid_stamp(r['published']) or mode=='archive' and r['kind']=='profile')]
        if sufficient or assigned:result[s]=(sheets if sufficient else [])+assigned
    return result
def role_cases(data,base,out,db,ids,people,staff,trial):
    histories=read(base/'snapshot/links.csv')
    identity=index(read(data/'identities.psv','|'))
    for k,j in identity.items():
        person=people[k]
        dob=datetime.strptime(j['date_of_birth'],'%d.%m.%Y')
        check(j['date_of_birth']==person['birth_source_raw'] and dob.month==12 and dob.year+1==int(person['birth_year_game']) and 2025-dob.year==int(ids[k]['age_ref']),k)
        links=[r['reference'] for r in histories if r['player_id']==k and r['rule']=='historical_name_dob_position_unique' and r['position']==ids[k]['game_position']]
        check(links,k)
        j.update(name=person['name'],game_year=person['birth_year_game'],historical=urls(links),profile=mh(j['profile_id']),scope='identity_only_no_birth_change')
    write(out/'year-check.csv',identity.values())
    rows=read(data/'slots.csv')+read(data/'roles.psv','|')
    ep='https://www.eliteprospects.com/'
    for item in read(data/'archive.psv','|'):
        k=item['player_id']
        check(people[k]['birth_source_raw']==item['date_of_birth'],k)
        check(item['source'].endswith('/'+item['season'][:4]+'-20'+item['season'][-2:]),k)
        for slot in item['slot'].split('/'):
            rows.append(dict(player_id=k,slot=slot,kind='profile',season=item['season'],event='',published='',reference=ep+item['source'],locator=item['name']+' / '+item['note'],dated_by=''))
    byid=collections.defaultdict(list)
    for r in rows:
        k=r['player_id'];i=ids[k]
        check(k in staff and r['reference'].startswith('https://'),k)
        check(all(valid_stamp(d) for d in (r['event'],r['published']) if d),r)
        check(r['slot'] in (SLOTS[:3] if i['game_position']=='F' else SLOTS[3:5]),r)
        check(r['kind']!='sheet' or valid_stamp(r['event']),r)
        check(r['kind']!='list' or valid_stamp(r['published']),r)
        check(r['kind']!='profile' or not (r['published'] or r['event']),r)
        if 'year_difference' in i['flags'] and r['kind'] in ('sheet','list','profile'):check(k in identity,k)
        db.execute('INSERT INTO role_review VALUES(?,?,?,?,?,?,?,?,?)',tuple(r[f] or None for f in 'player_id slot kind season event published reference locator dated_by'.split()))
        byid[k].append(r)
    write(out/'role-evidence.csv',rows)
    checks=[];delta={m:[] for m in MODES}
    for k in sorted(staff,key=lambda key:(int(ids[key]['club_id']),key)):
        i=ids[k];person=people[k];kind=i['game_position'];proof=byid[k]
        matches=query(db,"select distinct observed_on,reference,draws from observations where player_id=? and observed_on is not null and observed_on<? order by observed_on,reference",k,CUTOFF)
        draws={x['observed_on'] for x in matches if int(x['draws'] or 0)>=7}
        check(len(draws)<3,k)
        found={}
        for mode in MODES:
            choices=eligible_roles(proof,mode,kind) if k in trial[mode] else {}
            found[mode]=urls(choices)
            for slot,support in choices.items():
                check(not trial[mode][k][slot],k)
                trial[mode][k][slot]='1'
                db.execute('UPDATE positions SET '+slot+'=1 WHERE mode=? AND player_id=? AND '+slot+' IS NULL',(mode,k))
                for r in support:
                    stamp=r['event'] or r['published']
                    sid='V2-'+str(1+len(delta[mode])).zfill(4)
                    desc={'sheet':'Две и более даты на одном фланге или позиции','list':'Явная роль в датированном списке или сообщении','profile':'Архивная специализация в профиле'}[r['kind']]
                    source=dict(source_id=sid,source_season=r['season'],observed_on=stamp,precision='day' if stamp else 'season',reference=r['reference'],basis=desc+'. '+r['locator'])
                    db.execute('INSERT INTO sources VALUES(?,?,?,?,?,?,?)',(mode,*(v or None for v in source.values())))
                    item=dict(player_id=k,field=slot,value='1',origin='v2_'+r['kind'],confidence='low',source_id=sid,dated_by=r['dated_by'])
                    db.execute('INSERT INTO position_proof VALUES(?,?,?,?,?,?,?,?)',(mode,*(v or None for v in item.values())))
                    db.execute('INSERT INTO role_delta VALUES(?,?,?,?)',(mode,k,slot,sid))
                    delta[mode].append((source,item))
        slots=collections.defaultdict(set)
        for r in proof:
            if r['kind']=='sheet':slots[r['slot']].add(r['event'])
        if found['archive']:reason='Уровень 1. Основная специализация и приоритет остальных не установлены.'
        elif i['action']!='REVIEW':reason='Изолированная пара '+i['case_id']+'. До регистрации перенос запрещён.'
        elif slots:reason='Менее двух разных дат по каждой роли. Нужен второй протокол с совпадающей позицией.'
        elif any(r['kind']=='reject' for r in proof):reason='Отклонён тёзка. Нужен документ с датой рождения именно этого игрока.'
        elif proof:reason='Общий список турнира или мнение о составе не подтверждает две матчевые заявки.'
        elif kind=='D':reason='Недостаточно заявок ЛЗ или ПЗ. Порядок перечисления пары не определяет фланг.'
        else:reason='Нет отдельной роли в источниках до среза. Для ЦН недостаточно матчей с семью вбрасываниями.'
        links=[r['reference'] for r in histories if r['player_id']==k]
        for item in read(data/'archive.psv','|'):
            if item['player_id']==k:
                x=item['profile']
                links.append(x if x.startswith('https://') else ep+x)
        checks.append(dict(player_id=k,name=person['name'],club_id=i['club_id'],club=person['club'],kind=kind,flags=i['flags'],p1='staff',strict=found['strict'],archive=found['archive'],primary='',additional='',confidence='low' if found['archive'] else '',sheet_dates=urls(f"{s} {','.join(sorted(days))}" for s,days in sorted(slots.items())),box_dates=len({r['observed_on'] for r in matches}),draw7_dates=len(draws),reason=reason,role_links=urls(r['reference'] for r in proof),checks=urls(links+[r['reference'] for r in matches]+[i['birth_reference']])))
    write(out/'roles-152.csv',checks)
    write(out/'role-queue.csv',(r for r in checks if not r['archive']))
    return delta,checks

def coverage(out,ids,people,p1,trial,checks):
    result=[]
    for club in range(22):
        keys=[k for k,i in ids.items() if i['league']=='KHL' and int(i['club_id'])==club]
        check(len({people[k]['club'] for k in keys})==1,club)
        before=sum(any(ch in '123' for ch in p1[k][3][:6]) for k in keys)
        g=sum(ids[k]['game_position']=='G' and p1[k][3][:6]=='??????' for k in keys)
        staff=[r for r in checks if r['player_id'] in keys]
        after=sum(k in trial['archive'] and was_rated(trial['archive'][k]) for k in keys)
        strict=sum(k in trial['strict'] and was_rated(trial['strict'][k]) for k in keys)
        check(len(staff)+before+g==len(keys) and after==before+sum(bool(r['archive']) for r in staff),club)
        result.append(dict(club_id=club,club=people[keys[0]]['club'],total=len(keys),p1_rated=before,goalie_class=g,staff_before=len(staff),strict_before=strict-sum(bool(r['strict']) for r in staff),strict_after=strict,archive_after=after,staff_after=len(keys)-after-g))
    check([sum(r[c] for r in result) for c in ('total','p1_rated','goalie_class','staff_before','strict_before')]==[554,390,12,152,245],'coverage')
    write(out/'clubs-22.csv',result)
    return result

def exchange(out,db,base,mode,rows,delta,ids,cross):
    folder=out/mode;folder.mkdir()
    raw=base/mode
    holds=read(raw/'field-holds.csv');check(len(holds)==11,'holds')
    extra=dict(player_id=cross['player_id'],field=cross['field'],reason='cross_snapshot',detail='IIHF '+cross['old_'+mode]+' / MHL '+cross['directory'],baseline=cross['old_'+mode],import_action='skip_field')
    holds.append(extra)
    db.execute('INSERT INTO field_holds VALUES(?,?,?,?,?,?,?)',(mode,*extra.values()))
    check(extra['field']=='shoots' and rows[extra['player_id']]['shoots']==extra['baseline'] and extra['baseline'] in ('L','R'),'cross-snapshot')
    rows[extra['player_id']]['shoots']=''
    write(folder/'field-holds.csv',holds)
    exc=read(raw/'exceptions.csv')
    row=index(exc)[extra['player_id']]
    row['reason']+='|cross_snapshot';row['detail']+='|shoots_hold'
    write(folder/'exceptions.csv',exc)
    shutil.copyfile(raw/'id-map.csv',folder/'id-map.csv')
    sources=read(raw/'sources.csv')+[a for a,_ in delta]
    blocked={(r['player_id'],r['field']) for r in holds}
    proof=[p for p in read(raw/'position-proof.csv') if p['player_id'] in rows and (p['player_id'],p['field']) not in blocked]+[b for _,b in delta]
    skills=read(raw/'skills-start.csv')
    projected=list(rows.values())
    for name,table,content,order in [('position-fit','trial_positions',projected,'player_id'),('skills-start','trial_skills',skills,'player_id,key'),('sources','sources',sources,'source_id')]:
        cols=content[0].keys()
        write(folder/(name+'.csv'),content)
        check(sorted(read(folder/(name+'.csv')),key=lambda r:tuple(r[x] for x in order.split(',')))==sqlrows(db,table,mode,cols,order),name)
    write(folder/'position-proof.csv',proof)
    check({(p['player_id'],p['field'],p['value']) for p in proof}=={(k,f,r[f]) for k,r in rows.items() for f in (*SLOTS,'shoots','catches') if r[f]},'position proof')
    for s in sources:
        check(s['precision']=='day' and valid_stamp(s['observed_on']) or mode=='archive' and not s['observed_on'] and s['precision']=='season' and s['source_season']<'2026/27',s)
    check(len(skills)==(8467 if mode=='strict' else 9043) and all(ids[r['player_id']]['action']=='REVIEW' for r in skills),'skills')
    check((raw/'skills-start.csv').read_bytes()==(folder/'skills-start.csv').read_bytes(),'skill bytes')
    check(all(r['season']=='2026/27' and r['as_of']==CUTOFF for r in projected+skills),'date')
    check(len(rows)==2474 and not any(rows[k][f] for k,f in blocked),'filters')
    existing=index(read(raw/'position-fit.csv'))
    for k,r in rows.items():
        kind=ids[k]['game_position']
        # F and D share the skater class. The baseline includes a documented D/C.
        check(not any(r[f] for f in (('LW','C','RW','LD','RD','shoots') if kind=='G' else ('G','catches'))),k)
        if kind=='D' and (r['LW'] or r['C'] or r['RW']):
            check((mode,r['LW'],r['C'],r['RW'])==('archive','','2','') and existing[k]['C']==r['C'],'unexpected D/C')
        if kind=='F':check(not (r['LD'] or r['RD']),k)
    return dict(positions=len(rows),role_ids=sum(map(was_rated,projected)),shoots=sum(bool(r['shoots']) for r in projected),catches=sum(bool(r['catches']) for r in projected),skill_values=len(skills),skill_ids=len({r['player_id'] for r in skills}),new_fields=len({(p['player_id'],p['field']) for _,p in delta}),holds=len(holds))

def build(data,out):
    verify_tree(data)
    check(digest(data/'SHA256.txt')=='5067374e76eff2295e9fc72fd8aa447b1154033cb130209b0c8e530fc40035de','input version')
    check(digest(data/'G31-start-v1.zip')==V1,'v1')
    out.mkdir(parents=True,exist_ok=False)
    with tempfile.TemporaryDirectory(dir=out.parent) as tmp:
        base=Path(tmp)
        with zipfile.ZipFile(data/'G31-start-v1.zip') as archive:archive.extractall(base)
        verify_tree(base)
        check(digest(base/'evidence.sqlite')==V1DB,'database')
        shutil.copyfile(base/'evidence.sqlite',out/'evidence.sqlite')
        db=sqlite3.connect(out/'evidence.sqlite')
        db.row_factory=sqlite3.Row
        db.execute('pragma foreign_keys=on')
        db.executescript((HERE/'schema.sql').read_text('utf-8'))
        ids=index(read(base/'snapshot/id-map.csv'))
        people=index(read(data/'people.csv'))
        trial,staff,missing,sides,p1=original(data,base,db,ids,people)
        audit=side_cases(data,base,out,db,ids,people,missing,sides)
        delta,checks=role_cases(data,base,out,db,ids,people,staff,trial)
        clubs=coverage(out,ids,people,p1,trial,checks)
        summary=dict(package='G31-start-v2',schema=2,model='G31.1',base='03234b108314305f33939426e162543550b3952f',game='527a3e11ab5c6cac89521134e228dcde43b79f09',P1='d8cad478f9bbdae72a86abb18d12224f955247ab',cutoff=CUTOFF+'T00:00:00+03:00',checked_on=DAY,sqlite=sqlite3.sqlite_version,input_manifest=digest(data/'SHA256.txt'),v1_zip=V1,p1_reference=P1)
        changes=[]
        cross,=[r for r in audit if r['block']=='disagreement']
        for mode in MODES:
            summary[mode]=exchange(out,db,base,mode,trial[mode],delta[mode],ids,cross)
            for k,slot in sorted({(p['player_id'],p['field']) for _,p in delta[mode]}):
                changes.append(dict(player_id=k,mode=mode,field=slot,before='',after='1',action='review',reference=urls(s['reference'] for s,p in delta[mode] if (p['player_id'],p['field'])==(k,slot))))
            changes.append(dict(player_id=cross['player_id'],mode=mode,field=cross['field'],before=cross['old_'+mode],after='',action='skip_field',reference=cross['links']))
        for r in audit:
            if r['side']:changes.append(dict(player_id=r['player_id'],mode='ordinary',field=r['field'],before='?',after=r['side'],action=r['decision'],reference=r['links']))
        write(out/'changes.csv',changes)
        write(out/'side-queue.csv',(r for r in audit if not r['side']))
        totals={k:sum(r[k] for r in clubs) for k in list(clubs[0])[2:]}
        summary.update(KHL=totals,side_decisions=dict(collections.Counter(r['decision'] for r in audit)),raw_missing=2,examined=2496)
        check(query(db,'PRAGMA foreign_key_check')==[] and db.execute('pragma integrity_check').fetchone()[0]=='ok','sqlite')
        db.commit();db.close()
        (out/'versions.json').write_bytes((json.dumps(summary,ensure_ascii=False,indent=2)+'\n').encode())
        print(json.dumps(summary['KHL']),summary['strict'],summary['archive'])
if __name__=='__main__':build(*map(Path,sys.argv[1:]))
