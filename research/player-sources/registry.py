"""Source inventory. Read existing dated evidence without accessing any provider."""
from pathlib import Path
from collections import defaultdict, Counter
from urllib.parse import urlsplit
import hashlib, csv, json, re

here=Path(__file__).resolve().parent
root=here.parents[2]
local=here/'local'
ev=root/'Research-KHL-Evidence-v1/research/khl-evidence/local/csv'
g=root/'Data-G31-v2/private/baseline/snapshot'
v3=root/'Research-PlayerSkills-v3/research/skills3/local/stage'
v4=root/'Research-PlayerSkills-v4/research/skills4/local/stage4'
v5=root/'Research-PlayerSkills-v5/research/skills5/local'
nh=root/'Research-NHL-v3/research/nhl'
inputs={}
lock=here/'inputs.json'
known=json.loads(lock.read_text(encoding='utf8')) if lock.exists() else {}
def get(f):
    k=f.relative_to(here).as_posix() if f.is_relative_to(here) else f.relative_to(root).as_posix()
    if k not in inputs:
        inputs[k]=hashlib.sha256(f.read_bytes()).hexdigest()
        if known:assert inputs[k]==known[k],k
    with f.open(encoding='utf-8-sig',newline='') as h:
        if f.suffix=='.jsonl':yield from map(json.loads,h)
        else:yield from csv.DictReader(h,delimiter='\t' if f.suffix=='.tsv' else ',')
def save(f,header,rows):
    with f.open('w',encoding='utf-8-sig',newline='') as h:
        out=csv.writer(h,lineterminator='\n')
        out.writerow(header)
        out.writerows(rows)
def enc(data):return json.dumps(data,ensure_ascii=False,sort_keys=True,allow_nan=False)
def seq(st):return ', '.join(sorted(st))
def span(st):
    if not st:return ''
    return str(min(st)) if len(st)==1 else str(min(st))+'–'+str(max(st))
def label(y):
    return str(y)+'/'+str(int(y)+1)[-2:]
def site(u):
    v=urlsplit(u)
    if not v.netloc:return 'Файл '+u[:55] if u else 'Без URL'
    return v.netloc.removeprefix('www.')+('/'+('/'.join(v.path.split('/')[1:3])) if v.netloc=='github.com' else '')
def source(x):
    return x.get('url') or x.get('source') or x.get('source_url') or x.get('reference') or ''
def norm(x):return str(x).replace('Регулярка','REG').replace('Плей-офф','PO').replace('RS','REG')
def who(x):
    k=x.get('rating_id') or x.get('id') or x.get('player_id') or ('nhl'+str(x['nhl_id']) if x.get('nhl_id') else '')
    return aliases.get(k,k)
catalog=[list(x.values()) for x in get(here/'sources.tsv')]
urls={x[0]:x[-1] for x in catalog}
assert len(catalog)==len(urls) and all(x.startswith('https://') for x in urls.values())
aliases={x['id']:x['rating_id'] for x in get(v4/'HistoryAliases.jsonl')}
reg={z['rating_id']:z for z in get(ev/'Registry554.csv')}
assert len(reg)==554
empty={i for i,z in reg.items() if z['speed']=='E' and not z['latest_peak']}
assert len(empty)==373
facts=list(get(ev/'Facts.csv'))
games=list(get(ev/'Games.csv'))
evlist=list(get(ev/'Sources.csv'))
events={x['reference']:x for x in get(g/'events.csv') if x['league']=='KHL'}
observed=[z for z in facts if z['status'] in {'prior','recovered','web'}]
old=defaultdict(list)
for z in observed:old[z['rating_id']].append(z)
regurls={z['url']:z for z in evlist}
assert len(regurls)==len(evlist)==872 and all(z['url'] in regurls for z in observed)
stats=defaultdict(lambda:defaultdict(set))
cnt=Counter()
fdesc={}
all_players=defaultdict(set)
occurrences=defaultdict(Counter)
# Keep versions as separate observations of provenance. Never add row counts across tables.
def consider(batch,table,desc,rows):
    fdesc[batch,table]=desc
    for z in rows:
        key=who(z)
        u=source(z).split('|')[0].strip()
        host=site(u)
        a=(batch,table,host)
        s=stats[a]
        cnt[a]+=1
        if key:s['players'].add(key)
        if u.startswith(('https://','http://')):
            s['urls'].add(u)
            occurrences[u][batch]+=1
            if key in reg:all_players[key].add(host)
        yr=z.get('season') or z.get('source_season') or z.get('event_year')
        day=z.get('date') or z.get('event_date') or z.get('observed_on') or ''
        if table=='NhlMaps':yr=2025
        if table=='NewSources':yr=None
        if yr and re.match('^(19|20)[0-9]{2}',str(yr)):s['years'].add(int(str(yr)[:4]))
        elif day and re.match('^20[0-9]{2}-[0-9]{2}-[0-9]{2}',day):s['years'].add(int(day[:4])-int(int(day[5:7])<8))
        st=norm(z['stage']) if z.get('stage') else ''
        if st:s['stages'].add(st)
        for k in ('metric','field','skill','measurement'):
            if z.get(k):s['m'].add(str(z[k]))
        lg=z.get('observedLeague') or z.get('observed_league') or z.get('league')
        if lg:s['lg'].add(str(lg))
        if z.get('kind'):s['kinds'].add(z['kind'])
for f,t,desc in [
 ('observations','Матчи и серии','Матчи, секунды, броски, сейвы, борьба и вбрасывания. Набор полей зависит от лиги'),
 ('archive-proof','Архив позиций','Сторона, позиции, хват и ловушка. Включены архивные свидетельства'),
 ('strict-proof','Строгая сверка','Позиция и сторона по датированным документам. Пересекается с архивом'),
 ('goalie-history','История вратарей','Матчи, броски, сейвы и секунды по клубу и этапу')]:
    consider('G3.1',t,desc,get(g/(f+'.csv')))
series=[
 (v3,'v3',{'PlayerTracking':'Трекинг и отдельные факты','PlayerPhysical':'Рост и вес по карточке','PlayerPositions':'Позиции и сторона. Строка может содержать пропуски','PlayerSeasons':'Годовые ряды, матчи, голы, передачи и отдельные выборки','PlayerGameStats':'Протоколы. У КХЛ исходная стадия v3 уточнена в Games'}),
 (v4,'v4',{'History':'История по лиге, клубу и стадии','HistoryExtra':'Дополнения к истории за пределами КХЛ','JuniorRecords':'Молодёжные матчи и события','RuSeasons':'Сезонные разрезы и игровые минуты','RuExtra':'Отдельные показатели телематики','RuBelarus':'Белорусская лига','RuSchool':'Юниорские соревнования и школа','NhlExtra':'Замеры, отзывы, тесты и расчёты','NhlPeaks':'Пиковые скорости и эпизоды, включая повторы','NhlMovement':'Короткие траектории у голов. Не полный матч','NhlMaps':'Сводки по броскам и вратарям на базе событий','NhlOffIce':'Физические тесты. Год теста'}),
 (v5,'v5.1',{'NewSources':'Дополнительные свидетельства. Год приведён по дате публикации с границей сезона в августе','ExternalReview':'Сверка сезонных итогов без нового начисления'})]
for folder,batch,items in series:
    for t,desc in items.items():consider(batch,t,desc,get(folder/(t+'.jsonl')))
for status,meaning in [('prior','Ранее учтено, повторы исключены'),('web','Добавлено из публикаций и протоколов'),('recovered','Восстановлено из знакомого протокола'),('repeat','Повтор, исключён из охвата')]:
    consider('KHL v1',status,meaning,[z for z in facts if z['status']==status])
consider('KHL v1','Games','Уточнённые стадии игр КХЛ. Включены и отдельные буллиты',games)
for t,desc in [('History','Клубные отрезки КХЛ'),('SeasonDetails','Сезонные показатели КХЛ, пересекаются с History')]:
    consider('KHL v1',t,desc,get(ev/(t+'.csv')))
usage=[]
for (batch,table,host),s in sorted(stats.items(),key=lambda z:(z[0][0]!='KHL v1',z[0][0],z[0][1],-cnt[z[0]],z[0][2])):
    usage.append([batch,table,host,cnt[batch,table,host],len(s['players']),len(s['urls']),span(s['years']),
            seq(s['stages']),seq(s['lg']),fdesc[batch,table],seq(s['m']),seq(s['kinds']),min(s['urls'],key=lambda x:(len(x),x)) if s['urls'] else ''])
header=['Версия','Таблица','Источник','Строк','ID','URL','Годы начала','Стадии','Лиги','Что в таблице','Коды показателей','Типы','Пример ссылки']
public=[row[:12] for row in usage]
save(here/'usage.csv',header[:12],public)
# URL registry for KHL v1. A page may occur as an earlier review only.
refs=[]
for u,x in regurls.items():
    c=Counter(z['status'] for z in facts if z['url']==u)
    refs.append([x['host'],x['feeds'],x['years'],x['stages'],int(x['people']),c['prior'],c['web'],c['recovered'],c['repeat'],x['metrics'],u])
refs.sort(key=lambda z:(-z[6],-z[7],-z[5],z[0],z[-1]))
assert sum(z[6] for z in refs)==959
# Reachability is calculated only for real appearances with recorded ice time.
dated=[z for z in games if int(z['seconds'] or 0)>0 and z['segment']!='shootout_only' and z['rating_id'] in reg and reg[z['rating_id']]['position']!='G']
assert all(events[z['source']]['observed_on']==z['date']<'2026-08-01' for z in dated)
group=defaultdict(set)
meta={}
for z in dated:
    u=z['source']
    group[u].add(z['rating_id'])
    meta[u]=[z['date'],z['stage'],events[u]['fixture'].split('|')[-2:]]
distance={z['url'] for z in observed if z['metric']=='game_distance_m'}
assert len(distance)==16 and distance<=set(group)
allgames=defaultdict(list)
for u,ids in group.items():
    for k in ids:allgames[k].append(u)
def rank(roster,targets):
    remaining=set(targets)
    result=[]
    while roster:
        u=min(roster,key=lambda u:(-len(group[u]&remaining),-len(group[u]&targets),u))
        plus=group[u]&remaining
        if not plus:break
        remaining-=plus
        result.append((u,len(plus),len(targets)-len(remaining)))
        roster.remove(u)
    return result
pools={'КХЛ':[u for u in group if 'text.khl.ru' in u],
       'Клуб':[u for u in group if 'hawk.ru' in u and u not in distance]}
plans={k:rank(list(pool),empty) for k,pool in pools.items()}
trials=[]
for k,plan in plans.items():
    for i,(u,n,total) in enumerate(plan,1):
        day,stage,clubs=meta[u]
        trials.append([k,i,day,stage,' — '.join(clubs),len(group[u]&empty),n,total,u])
def pilots_for(key,k):
    return next((i for i,(u,*rest) in enumerate(plans[key],1) if k in group[u]),None)
edges=defaultdict(list)
history=defaultdict(list)
for z in get(v4/'History.jsonl'):
    k=z['rating_id']
    if k not in reg:continue
    history[k].append(z)
    if z['league']=='НХЛ' and z['season']>=2021 and z['stage']=='Регулярка' and z['gp'] and k in empty:
        edges[k].append(z['season'])
sample=[]
for z in get(local/'pilot.tsv'):
    k=z['id']
    person=reg[k]
    assert z['name']==person['name']
    typ=z['type']
    y=int(z['season'])
    gp=int(z['gp'])
    stage=z['stage']
    raw=float(z['x'])
    denom=int(z['y']) if z['y'] else None
    h=[r for r in history[k] if r['season']==y and norm(r['stage'])==stage]
    secondary=''
    if typ=='mph':
        h=[r for r in h if r['league']=='НХЛ']
        assert len(h)==1 and h[0]['gp']==gp and k in empty and y in edges[k] and 0<raw<30
        league='НХЛ'
        club=h[0]['team']
        item,unit,converted,final='Максимум скорости','мили/ч',round(raw*1.609344,2),'км/ч'
        note='Число игр совпало с History. Клуб взят из History. Нужна проверка первичного пика.'
        if k=='sim100035':
            secondary=urls['N4']
            note='В сводке PIT. Два матча за CAR подтверждены клубом. Не брать текущую команду из витрины.'
    elif typ=='pass':
        assert person['g_stick']=='E' and not any(r['metric']=='g_stick_pass_pct' for r in old[k])
        league='DEL'
        club='Straubing Tigers'
        assert (gp==39 and any(r['league']=='DEL' and r['gp']==gp for r in h)) or (gp==6 and stage=='PO')
        assert 0<raw<=denom
        item,unit,converted,final='Точные передачи','из попыток',round(100*raw/denom,2),'%'
        note='Матчи и клуб сверены с карточкой DEL. Все передачи. Отдельно первый пас или выход не выделены.'
        secondary=urls['D11']
    elif typ=='km':
        assert any(z1['source']==urls['K5'] and z1['rating_id']==k and int(z1['seconds'])==denom and z1['date']=='2026-03-18' for z1 in dated)
        assert urls['K5'] not in distance
        league,club='КХЛ','Салават Юлаев'
        item,unit,converted,final='Дистанция 18.03.26','км за время, с',round(60000*raw/denom,2),'м/мин'
        note='Секунды и матч уже есть. Добавляется DC. Одна игра не доказывает максимальную скорость.'
    else:
        assert typ=='even' and any(r['league']=='КХЛ' and r['seconds']==denom*gp and r['gp']==gp for r in h)
        league,club='КХЛ','СКА'
        item,unit,converted,final='В равных за матч','с из всех с',round(100*raw/denom,2),'%'
        note='На Форчеке 21:04 в равных из 22:50 за матч. Суммарное время совпало с History. Это признак роли.'
    sample.append([z['name'],k,league,label(y),stage,club,gp,item,raw,denom,unit,converted,final,note,urls[z['group']],secondary])
assert len({r[1] for r in sample if r[2]=='НХЛ'})==9 and len(sample)==13
per=[]
for k,x in reg.items():
    links=allgames.get(k,[])
    n=sum('text.khl.ru' in u for u in links)
    avail=sum('hawk.ru' in u and u not in distance for u in links)
    direct=[z for z in old[k] if z['status']=='web' and z['metric']=='speed_max']
    speed='Вратарь' if x['position']=='G' else ('Уже A' if x['speed']=='A' else x['speed_window'] or 'Нет замера')
    line=next((z for z in sample if z[1]==k),None)
    per.append([x['name'],x['position'],x['club'],x['clubs25'],k,speed,n or None,avail or None,
                pilots_for('КХЛ',k) if k in empty else None,pilots_for('Клуб',k) if k in empty else None,
                ', '.join(label(y) for y in sorted(set(edges.get(k,[])))),line[7] if line else '',
                x['g_stick'],x['g_behind_net'],int(x['missing_n']),seq(all_players[k]),
                seq({site(z['url']) for z in old[k] if z['status']=='web'}),x['id'],len(links) or None])
per.sort(key=lambda z:(not bool(z[11]),z[5]!='Нет замера',z[0]))
seen=set(allgames)&empty
def reach(q):return set().union(*(group[u]&empty for u in q))
top=reach(pools['КХЛ'])
second=reach(pools['Клуб'])
counts=dict(with_game=len(seen),no_game=len(empty-seen),official=len(top),club=len(second),
            official_games=len(pools['КХЛ']),club_games=len(pools['Клуб']),edge=len(edges),edge_outside=len(set(edges)-seen),
            n_plays=len([z for z in dated if z['rating_id'] in empty]),n_dist=len(distance),
            official_plan=len(plans['КХЛ']),club_plan=len(plans['Клуб']),sources=len(catalog),
            top5=plans['КХЛ'][4][2],top10=plans['КХЛ'][9][2],sec5=plans['Клуб'][4][2],sec10=plans['Клуб'][9][2])
assert len(seen)==306 and len(edges)==20 and len(top)==303 and len(second)==282
assert len({events[u]['fixture'] for u in group})==len(group)
assert len({row[4] for row in per})==554
assert sum(row[6] or 0 for row in per)==2250
# Original NHL register describes discovery in NHL-Opening, not later adoption in PlayerSkills.
nhlist=[[x[f] for f in ('name','access','fields','usage','redistribution','source_url')] for x in get(nh/'sources.csv')]
guide=list(get(here/'skills.tsv'))
skills=[]
grades=defaultdict(Counter)
names={}
signals=defaultdict(set)
for x in get(ev/'Evidence51.csv'):
    s=x['skill']
    names[s]=x['label']
    grades[s][x['grade']]+=1
    signals[s].update(v.strip() for v in x['features'].split(',') if v.strip())
assert len(guide)==len(names)==48 and set(names)=={z['skill'] for z in guide}
for z in guide:
    s=z['skill']
    n=grades[s]
    pos='Вратарь' if s.startswith('g_') else 'Полевой'
    assert sum(n.values())==(56 if s.startswith('g_') else 498)
    codes=z['sources'].split()
    assert set(codes)<=set(urls)
    skills.append([pos,names[s],n['E'],sum(n.values()),', '.join(codes),z['measure'],z['caution'],seq(signals[s]),s,n['A'],n['B'],n['C'],n['D'],urls[codes[0]]])
assert sum(z[2] for z in skills)==6657
if known:assert known==inputs
(local/'inputs.json').write_text(json.dumps(inputs,ensure_ascii=False,indent=2,sort_keys=True)+'\n',encoding='utf8')
out=dict(skills=skills,catalog=catalog,usage=usage,refs=refs,sample=sample,per=per,trials=trials,counts=counts,nhlist=nhlist)
(local/'register.json').write_text(enc(out),encoding='utf8')
print(counts)
print('Rows',[(k,len(v)) for k,v in out.items()])
print('Input files',len(inputs),'links',len(occurrences),'URL groups',len(set(x[2] for x in usage)))
print('Plans',trials[0],trials[len(plans['КХЛ'])])
