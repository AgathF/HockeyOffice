"""Dated RUS observations. Local numerical extracts stay outside the redistributable repository."""
import csv
import json
import re
import sys
import hashlib
from collections import defaultdict, Counter
from pathlib import Path
from datetime import datetime

HERE=Path(__file__).resolve().parent
BASE=HERE.parents[2]
V3=BASE/'Research-PlayerSkills-v3/research/skills3'
sys.path.insert(0,str(V3))
import ru, khl

LOCAL=HERE/'local'
RAW=LOCAL/'ru4input'
Q={'sim100041','sim100254','sim100386','vhl44424'}
DATE='2026-12-19'
HCLUB=dict(zip('Admiral|Ak Bars|Amur|Avangard|Avtomobilist|Barys|CSKA|Dinamo Mn|Dinamo R|Dragons|Dynamo M|HC Sochi|Lada|Lokomotiv|Metallurg|Neftekhimik|Salavat Yulaev|Severstal|Sibir|SKA|Spartak|Torpedo|Traktor|Vityaz'.split('|'),
               'Адмирал|Ак Барс|Амур|Авангард|Автомобилист|Барыс|ЦСКА|Динамо Мн|Динамо Р|Шанхайские Драконы|Динамо М|ХК Сочи|Лада|Локомотив|Металлург Мг|Нефтехимик|Салават Юлаев|Северсталь|Сибирь|СКА|Спартак|Торпедо|Трактор|Витязь'.split('|')))
ALIAS={'Металлург':'Металлург Мг','Динамо Мск':'Динамо М','СЮ':'Салават Юлаев','КРС':'Куньлунь Ред Стар','Сочи':'ХК Сочи'}
ALIAS.update(HCLUB)
CLUBS=dict(zip(map(str,range(255642,255688,2)), 'Динамо М|Динамо Мн|СКА|Локомотив|Спартак|Северсталь|ЦСКА|Торпедо|Куньлунь Ред Стар|ХК Сочи|Витязь|Металлург Мг|Авангард|Салават Юлаев|Ак Барс|Автомобилист|Трактор|Лада|Амур|Нефтехимик|Сибирь|Адмирал|Барыс'.split('|')))
FIELDS='id season observedLeague stage team role gp goals assists plusMinus pim shots draws drawsWon ppGoals shGoals seconds hits blocks takeaways intercepts saves shutouts source partial novel'.split()
TRACK='id season stage team metric value unit n source url event_date published extracted kind confidence context'.split()
def read(path,sep=','):
    with open(path,encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f,delimiter=sep))
def stream(pattern):
    for file in sorted(RAW.glob(pattern)):
        with file.open(encoding='utf-8-sig') as f:
            yield from map(json.loads,f)
def save(name,fields,rows):
    with (LOCAL/(name+'.csv')).open('w',encoding='utf-8',newline='') as f:
        w=csv.DictWriter(f,fields,extrasaction='ignore')
        w.writeheader()
        w.writerows(rows)

def clean(s):
    return ' '.join(re.sub(r'\(\d+\)','',s).casefold().replace('ё','е').replace('’',"'").split())

def namepair(s):
    names=clean(s).split()
    return names[0],names[-1]

def birth(s):
    if not s:return None
    if ' ' in s:
        m='января февраля марта апреля мая июня июля августа сентября октября ноября декабря'.split()
        d,month,y=s.split()
        s=f'{d}.{m.index(month)+1}.{y}'
    return datetime.strptime(s,'%d.%m.%Y').date().isoformat()
def sec(x):
    a,b=map(int,x.split(':'))
    assert a>=0 and 0<=b<60
    return 60*a+b
def count(a):
    return int(a) if a and a!='-' else None

def parse(lg,role,year,g):
    a=g.split()
    if lg=='KHL':
        if len(a)!=16 or role=='G':return
        gp=int(a[0])
        if not gp:return
        # The column labelled FO% contains count of draws won (confirmed in REG).
        d=dict(gp=gp,goals=int(a[1]),assists=int(a[2]),plusMinus=int(a[4]),pim=int(a[5]),shots=int(a[6]),
               draws=int(a[8]),drawsWon=int(a[9]),seconds=sec(a[10])*gp)
        if year>=2018:d.update(hits=int(a[11]),blocks=int(a[12]))
        if year>=2022:d['takeaways']=int(a[14])
        if year>=2023:d['intercepts']=int(a[15])
        assert d['goals']+d['assists']==int(a[3])
    else:
        gp=int(a[1])
        if not gp:return
        if role=='G':
            assert len(a)==15 and int(a[5])==int(a[6])+int(a[7])
            d=dict(gp=gp,shots=int(a[5]),saves=int(a[7]),shutouts=int(a[12]),pim=int(a[13]),seconds=sec(a[14]))
        else:
            assert len(a)=={'VHL':23,'MHL':28,'NMHL':27}[lg]
            assert int(a[2])+int(a[3])==int(a[4])
            h=0 if lg=='VHL' else 2
            d=dict(gp=gp,goals=int(a[2]),assists=int(a[3]),plusMinus=int(a[5]),pim=int(a[6+h]),
                   ppGoals=int(a[8+h]),shGoals=int(a[9+h]),shots=int(a[13+h]),draws=int(a[16+h]),
                   drawsWon=int(a[17+h]),seconds=sec(a[19+h])*gp if ':' in a[19+h] else None)
            # NMHL has no consistent physical events feed, including explicit zero columns.
            if (year>=2023 and lg=='VHL') or (year>=2021 and lg=='MHL'):
                d.update(hits=count(a[21+h]),blocks=count(a[22+h]))
            if year>=2022 and lg=='MHL':d['takeaways']=count(a[26])
            if year>=2023 and lg=='MHL':d['intercepts']=count(a[27])
    if d.get('draws',0)<d.get('drawsWon',0): raise ValueError('faceoff')
    if not d['seconds'] or not 0<d['seconds']<=9600*gp:d['seconds']=None
    if role=='G' and not d['seconds']:return
    return d

def index_cards(people,annual):
    names=defaultdict(set)
    byclub=defaultdict(set)
    audit={r['id'][3:]:r['khlId'] or r['id'] for r in read(V3.parents[1]/'VhlAudit.csv',';')}
    for r in read(RAW/'cross.csv'):audit.setdefault(r['official'],r['id'])
    audit.update({'44221':'sim100321','43753':'sim100409','43488':'sim100434',
                  '41595':'sim100364','25702':'sim100415'})
    nm_dob={r['official']:r['dob'] for r in read(RAW/'nmhl_dob.csv')}
    ch_dates={r['url']:r['crawl'] for r in read(RAW/'ch_date.csv')}
    hawk={r['id']:r for r in ru._capture('hawk')}
    for pid,p in people.items():
        if pid not in Q:names[namepair(p['name']),p['birth'],p['position']].add(pid)
    for r in ru._capture('khl24'):
        for t in r['teams']:byclub[2024,CLUBS[t]].add(r['id'])
    for r in read(V3.parents[1]/'GoalieHistory.csv',';'):
        y=int(r['season'][:4])
        if y<=2025:byclub[y,ALIAS.get(r['club'],r['club'])].add(r['id'])
    for r in read(V3.parents[1]/'PlayerRates.csv',';'):
        if r['season']=='2025':byclub[2025,ALIAS.get(r['sourceClub'],r['sourceClub'])].add(r['id'])
    cards=defaultdict(list)
    log=[]
    for lg in ['KHL','VHL','MHL','NMHL']:
        for c in stream(lg+'*.jsonl'):
            if lg=='NMHL' and not c.get('dob'):c['dob']=nm_dob.get(c['id'])
            pid=c['id'] if lg=='KHL' else audit.get(c['id'])
            url=c.get('url') or 'https://'+('mhl.khl.ru' if lg=='MHL' else 'www.vhlru.ru')+'/players/'+c['id']+'/'
            status='ok'
            if pid in Q:status='PAIR_REVIEW'
            elif pid not in people:status='unknown_id'
            elif not c['s']:status='missing_or_no_pre_cutoff_seasons'
            elif lg=='KHL':
                if pid not in hawk or url!=hawk[pid]['source']:status='mismatched_card'
            elif birth(c.get('dob'))!=people[pid]['birth'] or not c.get('dob'):status='DOB_unverified'
            else:
                first,last=namepair(people[pid]['name'])
                if not clean(c['who']).startswith(last+' '+first):status='name_unverified'
            log.append(dict(id=pid,league=lg,url=url,status=status,rows=len(c['s']),crawl=c.get('crawl',''),extracted=DATE))
            if status!='ok':continue
            role=people[pid]['position']
            for y,stage,team,values in c['s']:
                if not 2007<=y<=2025 or stage not in ('REG','PO') or y<int(people[pid]['birth'][:4])+14:continue
                team=ALIAS.get(team,team) if lg=='KHL' else team
                if team=='Шанхайские Драконы' and y<2025:team='Куньлунь Ред Стар'
                try:d=parse(lg,role,y,values)
                except (ValueError,AssertionError,IndexError):
                    log.append(dict(id=pid,league=lg,url=url,status='bad_numeric_or_layout',rows=1,extracted=DATE))
                    continue
                if not d:continue
                if lg=='KHL':byclub[y,team].add(pid)
                # Volatile 2025/26 extracts can be partial before the league closes.
                recent=c.get('crawl','')
                complete=bool(re.match(r'today|yesterday|last (?:week|month)|\d+ (?:day|week|hour)|[1-5] months',recent))
                partial=int((y==2025 and not complete) or (y==2024 and 'year' in recent))
                cards[pid,y,lg,stage].append(dict(id=pid,season=y,observedLeague=lg,stage=stage,team=team,
                                                  role=role,source=url,partial=partial,**d))
    # Reconnect historical team rosters by date, role, number and full identity.
    rosters=defaultdict(set)
    ch=defaultdict(list)
    urls=list(stream('CH*.jsonl'))
    for c in urls:
        lg='MHL' if '/_mhl/' in c['url'] else 'KHL'
        log.append(dict(id='',league=lg,url=c['url'],status='roster_table' if c['s'] else 'unavailable_table',rows=len(c['s']),extracted=DATE))
        if not c.get('season') or not c['url'].endswith('/players/'):continue
        y=int(c['season'][:4])
        if y>2025:continue
        for num,who,pos,dob in c['s']:
            role={'защитник':'D','нападающий':'F','вратарь':'G'}[pos]
            candidates=names[namepair(who),birth(dob),role]
            if len(candidates)!=1:continue
            pid=next(iter(candidates))
            if lg=='KHL':byclub[y,ALIAS.get(c['team'],c['team'])].add(pid)
            rosters[c['url'],num,namepair(who)].add(pid)
    for c in urls:
        if not c.get('season') or not c['url'].endswith('/pstat/'):continue
        y=int(c['season'][:4])
        if y>2025:continue
        lg='MHL' if '/_mhl/' in c['url'] else 'KHL'
        if y==2025 and not re.match(r'today|yesterday|last (?:week|month)|\d+ (?:day|week|hour)|[1-5] months',ch_dates.get(c['url'],'')):continue
        for a in c['s']:
            if not int(a[2]) or int(a[2])>72:continue
            candidates=rosters[c['url'].replace('/pstat/','/players/'),a[0],namepair(a[1])]
            if len(candidates)!=1:continue
            pid=next(iter(candidates))
            role=people[pid]['position']
            # Championat goalie GP includes unused backup appearances (e.g. 68 dressed).
            if role=='G':continue
            d=dict(id=pid,season=y,observedLeague=lg,stage=c['stage'],team=ALIAS.get(c['team'],c['team']),
                   role=role,source=c['url'],gp=int(a[2]),partial=0)
            if len(a)==9 and role!='G':
                if a[4] or int(a[3] or 0)+int(a[5] or 0)!=int(a[6] or 0):continue
                d.update(goals=count(a[3]),assists=count(a[5]),pim=count(a[7]),plusMinus=count(a[8]))
                # Derive a missing zero only from explicit arithmetic.
                if a[6]:
                    if not a[3] and a[5]==a[6]:d['goals']=0
                    if not a[5] and a[3]==a[6]:d['assists']=0
            ch[pid,y,lg,c['stage']].append(d)
    for key,rows in ch.items():
        if not cards[key]:cards[key]=rows
        elif len(rows)==len(cards[key]) and sum(d['gp'] for d in rows)==sum(d['gp'] for d in cards[key]):
            for d in cards[key]:d['partial']=0
    results=[]
    for key,rows in cards.items():
        pid,y,lg,stage=key
        if len(rows)>1:rows=list({(d['source'],d['team'],d['gp'],d.get('seconds')):d for d in rows}.values())
        if not rows or len({d['team'] for d in rows})!=len(rows):continue
        prev=annual.get(key[:3]) if stage=='REG' else None
        gp=sum(d['gp'] for d in rows)
        if prev and prev['gp']!=gp:
            log.append(dict(id=pid,league=lg,url=rows[0]['source'],status=f'v3_conflict_{y}: {gp} vs {prev["gp"]}',rows=len(rows),extracted=DATE))
            continue
        if any(d['partial'] for d in rows) and not prev:continue
        for d in rows:
            d['partial']=0
            d['novel']=int(not prev)
            results.append(d)
    return results,byclub,log

def tracking(people,clubs):
    # One annual maximum per stat, one latest observation for cumulative windows.
    units={**khl.UNITS,'advancing_pass_m':'m'}
    known={(x['id'],x['season'],x['metric']) for x in khl.extra()}
    out={}
    log=[]
    for row in stream('track.jsonl'):
        url=row['url']
        pub='-'.join(url.split('/')[4:7])
        y=int(pub[:4])-int(int(pub[5:7])<8)
        assert pub<'2026-08-01'
        metric=row['metric']
        team=ALIAS.get(row['team'],row['team'])
        raw=clean(row['name'])
        cand=set()
        for pid in clubs[y,team]:
            if pid not in people or pid in Q:continue
            p=people[pid]
            first,last=namepair(p['name'])
            if raw in (last,last+' '+first,first+' '+last,clean(p['name'])[len(first)+1:]):
                if metric in ('speed_kmh','shot_kmh','xg','screens') and p['position']=='G':continue
                if metric=='gsax' and p['position']!='G':continue
                cand.add(pid)
        pid=next(iter(cand)) if len(cand)==1 else ''
        key=pid,y,metric
        status='missing_or_ambiguous_club_identity' if not pid else ('already_in_v3' if key in known else 'matched')
        log.append(dict(id=pid,league='KHL',url=url,status=status,rows=1,extracted=DATE,
                        name=row['name'],team=team,metric=metric))
        if status!='matched':continue
        d=dict(id=pid,season=y,stage='REG+PO' if row['i']==2 else 'REG',team=team,metric=metric,value=row['value'],
               unit=units[metric],n=row['n'],source='KHL Telemetry',url=url,event_date='',published=pub,
               extracted=DATE,kind='derived' if metric in ('xg','gsax','pass_pct') else 'measured',confidence='high',
               context='period ending by publication, team or league leaders only; numerator without full-season exposure')
        if key in out:
            if metric in ('speed_kmh','shot_kmh'):
                if out[key]['value']>=d['value']:continue
            elif out[key]['published']>=pub:continue
        out[key]=d
    return list(out.values()),log

def main():
    people,ss,_=ru.load()
    people={r['id']:r for r in people}
    assert {k for k,p in people.items() if p['identityStatus'].startswith('PAIR_REVIEW')}==Q
    annual={(d['id'],d['season'],d['observedLeague']):d for d in ss}
    rows,clubs,log=index_cards(people,annual)
    extra,journal=tracking(people,clubs)
    for r in stream('search.jsonl'):
        log.append(dict(id=r['id'],league=people[r['id']]['league'],url=' | '.join(r['links']),
                        status='identity_search_only',rows=0,name=r['q'],extracted=DATE))
    assert not Q.intersection(r['id'] for r in rows+extra)
    assert all(r['season']<=2025 for r in rows+extra)
    assert all(r['role']!='G' or (r.get('seconds') and 'championat.com' not in r['source']) for r in rows)
    assert all(not r.get('saves') or r['shots']>=r['saves'] for r in rows)
    assert all(r['gp']>0 and (r.get('seconds') is None or r['seconds']>0) for r in rows)
    assert len({tuple(d[k] for k in FIELDS[:5]) for d in rows})==len(rows)
    save('RuSeasons',FIELDS,sorted(rows,key=lambda d:tuple(d[k] for k in FIELDS[:5])))
    save('RuExtra',TRACK,sorted(extra,key=lambda d:(d['id'],d['season'],d['metric'])))
    save('RuQueries','id league url status rows crawl extracted name team metric'.split(),log+journal)
    save('RuInputHashes',['file','sha256'],[dict(file=f.name,sha256=hashlib.sha256(f.read_bytes()).hexdigest()) for f in sorted(RAW.glob('*'))])
    print('Observations',len(extra),Counter(d['metric'] for d in extra))
    print('Coverage',Counter((people[d['id']]['league'],d['metric']) for d in extra if d['metric']=='speed_kmh'))
    print('Log',Counter(d['status'].split('_20')[0] for d in log+journal))
    for lg in ['KHL','VHL','MHL','NMHL']:
        s=[d for d in rows if d['novel'] and d['observedLeague']==lg]
        prior={r['id'] for r in ss}
        print(lg,len(s),len({d['id'] for d in s}),len({d['id'] for d in s}-prior),Counter((d['season'],d['stage']) for d in s if d['season']>=2021))
if __name__=='__main__':main()
