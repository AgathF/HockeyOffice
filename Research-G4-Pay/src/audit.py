from pathlib import Path
import pandas as pd,numpy as np,os,sys,collections as co,xml.etree.ElementTree as ET
p=Path('../HockeyOffice-Rolling')
d=Path('../FirstSeason041')
def read(f):return pd.read_csv(p/(f+'.csv'),sep=';',dtype=str,keep_default_na=False)
def tsv(f,**kw): return pd.read_csv(d/(f+'.tsv'),sep='\t',keep_default_na=False,**kw)
live=pd.read_csv('inputs/day0.tsv',sep='\t',dtype=str,keep_default_na=False)
k=live[(live.pool=='Players')&(live.team!='-1')]
cal=read('docs/Calibration41')
pay=read('LeaguePay')
import re,json,zipfile,math,hashlib,datetime
today="2026-12-13"
start='2026-08-01'
season="2026/27"
clubs=read("LeagueClubs").club.to_dict()
clubids={v:str(i) for i,v in clubs.items()}
teammap={"Динамо Мн":"Динамо Минск","Динамо Мн Динамо Мн":"Динамо Минск","Динамо М":"Динамо Москва","Металлург Мг":"Металлург","Шанхай Дрэгонс":"Шанхайские Драконы"}
def norm(x):return ''.join(s for s in x.lower().replace("ё","е").replace('-',' ').split() if '.' not in s)
def key(x):return ' '.join(sorted(x.lower().replace("ё","е").replace("-"," ").split()))
def save(rows,name):
 f=pd.DataFrame(rows); assert f.shape[0]>0,name
 f.to_csv(name+'.csv',index=False,encoding='utf-8-sig',lineterminator='\n',float_format='%.6g' if name.startswith('model-') else None)
def asrub(x):return '' if x is None or x=='' else int(round(float(x)*1e6))
def names(df):return dict(zip(df.id,df.name))
name=names(live)
press=pd.read_csv("inputs/press.tsv",sep='\t',dtype=str)
press['club']=press.team.map(lambda v:teammap.get(v,v))
press['n']=press.name.map(norm)
aliaspress={'Джош Ливо':'Джошуа Ливо','Чэйз Приски':'Чейз Эванс Приски','Джейк Мэсси':'Джейк Масси','Иан Маккошен':'Иэн Маккошен','Закари Фукале':'Зак Фукале','Крис Тирни':'Кристофер Тирни','Сэм Энас':'Сэм Энэс','Джош Брук':'Джошуа Брук','Байрон Фрэз':'Байрон Фрейз','Янни Калдис':'Иоаннис Калдис','Линус Вайссбах':'Линус Вайссбак','Майк Веккионе':'Майкл Веккьоне','Бобби Нарделла':'Роберт Нарделла','Максим Мамин':'Максим В. Мамин','Владимир Ткачев':'Владимир Ткачёв'}
def pressid(z):
 n=norm(aliaspress.get(z['name'],z['name']))
 c=cal[(cal.name.map(norm)==n)&(cal.clubName==z['club'])&(cal.position.str[0].str.lower()==z.pos)]
 return c.id.iloc[0] if len(c)==1 else ''
press["id"]=press.apply(pressid,axis=1)

assert len(live)==live.id.nunique()==2504
assert set(k.id)<=set(cal.id)
refs=json.loads(Path("inputs/refs.json").read_text(encoding="utf-8-sig"))
vc=read('VhlClubs').set_index('id');yc=read('YouthClubs').set_index('id')
va=read('VhlAudit'); vf=read('VhlReserve'); yf=read('YouthFull')
ages={a.id:2026-int(a.birth) for a in live.itertuples()}
def rec(t):return t.set_index('id').to_dict('index')
terms=rec(read('Contracts41')); legacy=rec(pay); roster=rec(live)
years=read('SalaryYears41')
cur=rec(years[years.throughYear=='2027'])
asrc=rec(read('AgentPool'))
generated=set(live[live.id.str.startswith('academy-')].id)
idmap=[]
def mapping(kind,old,person,target,how,link=''):
 idmap.append(dict(table=kind,source_id=old,source_name=person,player_id=target,matched_name=name.get(target,''),reason=how,roster_url=link))
for row in read('ForeignPlayers').itertuples():
 if row.aliasOf:mapping('ForeignPlayers',row.id,row.name,row.aliasOf,'aliasOf')
vref=dict(zip(vf.id,vf.source))
birthconf=[]
for row in va.itertuples():
 a=row.khlId or row.id
 assert a in name,a
 vref[a]=row.profileUrl
 if row.birth[-4:]!=roster[a]['birth']:
  birthconf.append(dict(player_id=a,name=name[a],game_birth_year=roster[a]['birth'],registry_birth=row.birth,VHL=row.profileUrl,second_reference=refs['kor'] if a=='korotky' else '',checked_on=today))
 if row.khlId:mapping('VhlAudit',row.id,row.fullName,a,'khlId',row.profileUrl)
for row in vf.itertuples():
 if row.id not in set(va.id):mapping('VhlReserve',row.id,row.name,row.id if row.id in name else '','outside VhlAudit',row.source)
for row in yf.itertuples():
 if row.id not in name:
  alternatives=[u for u in name if key(name[u])==key(row.name) and roster[u]['birth']==row.birth]
  mapping('YouthFull',row.id,row.name,alternatives[0] if len(alternatives)==1 else '','key + year, review' if len(alternatives)==1 else 'unresolved',row.source)
pairs=co.defaultdict(list)
for i in name:pairs[norm(name[i]),roster[i]['birth']].append(i)
for row in live.itertuples():
 others=[u for u in pairs[norm(row.name),row.birth] if u!=row.id]
 if others:mapping('possible_duplicate',row.id,row.name,'','manual only '+','.join(others))
save(idmap,'id-map')
save(birthconf,'birth-conflicts')
save([dict(player_id=i,name=r['name'],season=season,as_of=start,day_in_game=r['day'],present=i in name,game_demand_rub=asrub(r['ask']),data_type='game request only',salary_status='unknown',source='AgentPool.csv',reviewed_on=today) for i,r in asrc.items()],'free-agents')
print('links',co.Counter(r['reason'].split()[0] for r in idmap))
print('check names',[(i,name.get(i,'')) for i in ['sim100347','sim100167','sim100185','sim100068','sim100314']])
assert len(set(pay.id)-set(k.id))==0
seen={}
verify=[]
for r in press.itertuples():
 i=r.id
 if i:
  assert abs(ages[i]-int(r.age))<=1,(i,ages[i],r.age)
  seen.setdefault(i,[]).append(r)
 verify.append(dict(player_id=i,season=season,press_name=r.name,position=r.pos,age_press=r.age,age_game=ages.get(i,''),club=r.club,base_or_club_share_rub=asrub(r.amount),source_url=r.url,published_on='',checked_on=today,confidence='medium' if i else 'unmatched',decision='different_club_or_name' if not i else 'match' if float(r.amount)==float(legacy[i]['baseMillions']) else 'review_share'))
save(verify,'press-checks')
print('press',len(seen),len(verify))
def pid(i):return ('sim100%03d'%i) if type(i)==int else i
def date(x):return '2026-'+x[:2]+'-'+x[2:] if len(x)==4 else x
def todate(ref):return '-'.join(re.search(r'/(\d{4})/(\d\d)/(\d\d)/',refs[ref]).groups())
def tyear(y):return str(y-1)+'/'+str(y)[-2:]
# Датированные сообщения отделены от справочника без даты.
late={}
def block(ref,ids,dt='',event='new_terms_or_transfer'):
 for i in ids:late[pid(i)]=(ref,date(dt) if dt else todate(ref),event)
for num,ids in [(24,[137,432]),(23,['ivanov']),(22,['glotov',448]),(20,[415]),(19,[164,440]),(17,[396]),(16,[357]),(15,[438]),(14,[395,412,437]),(12,[417,418]),(10,[365]),(7,[356,436])]:
 block('off'+str(num),ids)
block('off13',['sam'],event='new_terms_old_player')
block('extra2',[439]);block('z10',[406,416,362]);block('au35',[366],'0820');block('au30',[421],'0901')
block('b17',[188],'0909');block('w10',['vhl34916'],'0819');block('au21',['free-falk'],'0810');block('extra8',['free-panik'],'1117')
for i in late:assert i in name
official={}
def term(i,ref,until,dt='',kind=''):
 official[pid(i)]=(ref,date(dt) if dt else todate(ref),until,kind)
for i,n,y,kind in [(24,46,2027,''),(263,33,2027,''),(314,36,2028,'two-way'),(400,48,2028,''),('khl19034',29,2028,''),('khl24897',28,2027,''),(162,27,2027,''),(167,27,2027,'two-way'),(132,27,2028,''),(347,26,'','trade'),(402,50,'','trade')]:
 term(i,'off'+str(n),y,kind=kind)
term(185,'n1',2027,'2024-12-17','two-way')
term('vhl40381','b4',2028,'0706')
term('aim','au6','','0702','trade')
term(178,'au29',2027,'0714')
terms_extra={432:(2028,''),137:(2027,''),'ivanov':(2027,''),'glotov':(2031,''),448:(2027,''),164:(2028,''),440:(2027,''),396:(2027,''),438:(2027,''),395:(2027,''),412:(2027,'one-way'),417:(2027,''),418:(2027,''),356:(2027,''),436:(2027,'two-way'),'sam':(2028,''),'vhl34916':(2028,'two-way')}
for i,(y,kind) in terms_extra.items():
 ref,dt,_=late[pid(i)]
 term(i,ref,y,dt,kind)
# Источники суммы. base и ad заданы в миллионах за соответствующий сезон.
fresh={}
def add(i,b,a,r,t,comment='',risk='medium',scope='base',override=''):
 fresh[pid(i)]=(b,a,r,date(t),comment,risk,scope,override)
add(24,20,50,'au1','0609','70 млн гарантированы. До 120 млн с премией за топ-3','high','explicit_split')
add('khl42766',10,35,'au4','0701','В 45 млн входят 35 млн рекламы. Оклад получен вычитанием','medium','total_includes_ad')
add('khl19034',35,25,'b15','0727','35 + 25 в первый год','medium','split')
add('khl24897',40,25,'au8','0728','В 65 млн входят 25 млн рекламы','medium','split')
add(79,100,24,'au10','0716','Гарантированная реклама, второй сезон перепроверить','high','explicit_split')
add(62,30,20,'au13','0601','50 млн в год с рекламой','medium','split')
add(68,30,None,'au12','0513','year-by-year schedule preferred over conflicting 40 + 20','medium')
add(80,10,None,'au19','0709','ad 25 period unclear, BO chart shows 15','medium')
add(162,25,5,'au27','0804','Сумма опубликована после подписания','medium','split')
add(167,10,5,'au27','0804','Ставка КХЛ, ставка ВХЛ не раскрыта','medium','split')
add(132,30,None,'au27','0804','30 и 35 по годам. Подписан 29 июля')
add(263,32,None,'w3','0722','Один сезон')
add(264,35,None,'w8','0701','Гарретт Пилон. Привязка записи Райана Пилона исключена')
add(445,55,None,'w4','0701','55, 60 и 65 млн по годам')
add(185,9,None,'target16','2024-12-19','Ставка основы по двустороннему контракту')
add(402,45,None,'target26','0724','Вторичный источник. Не переносить без проверки','low')
add(314,8,None,'w11','0622','Ставка ВХЛ 4,8 млн, не складывать с КХЛ')
add('khl42070',60,None,'z0','2025-06-25','Сезон назван прямо. Сумма совпадает с СЭ','medium')
add('vhl40381',4.5,None,'n15','0709','Примерная сумма за год. Договор на два сезона','low','approx')
add(137,35,None,'au27','0804','Torpedo annual rate vs 5 and 30 club shares')
add(432,10,10,'au27','0804','10 then 13.2 plus 10 per year','medium','split')
add(448,20,None,'b8','0803','new CSKA deal, 31 is not the new rate')
add(362,40,35,'au2','0812','transfer fee excluded','medium','split')
add(366,15,5,'au35','0820','Один сезон','medium','split')
add(421,5,40,'au3','1206','BO chart 5 vs Sport24 40','low','split')
add(188,8,None,'b17','0909','approximate','low','approx')
add('free-falk',27,15,'au20','0810','late contract','medium','split','Локомотив')
add('free-panik',40,None,'extra8','1117','late contract','medium','base','Локомотив')
add('vhl34916',3,None,'w9','0820','alternate KHL rate 5','medium','base','Спартак')

for i,y in [('khl42766',2028),(445,2029),(264,2027)]:term(i,'offj',y)
term(79,'offbar',2028)
term(62,'offnest',2028,'0601')
term(68,'offgur','','0515','renewal')
term('khl25400','offisa',2028)
term('khl25397','off31',2027)
add('khl25400',80,None,'isa','0205','Два сезона')
add('khl25397',50,None,'den','0724','Отдельно 50 млн за топ-3 бомбардиров')
# Отдельные записи по ставкам, отчёты о сроках и конфликты текущих сумм.
def geo(i):
 r=roster[i]
 parent=clubs.get(int(r['team']),'')
 if r['pool']=='Youth41':return 'MHL',r['mhl'],yc.loc[r['mhl'],'name'],parent
 if i in generated:return 'GEN',r['team'],parent+' (резерв)',parent
 if r['pool']!='Players':return 'VHL',r['aff'],vc.loc[r['aff'],'name'],parent
 if r['team']=='-1':return 'FA','','',''
 return 'KHL',r['team'],parent,''
def anchor(i):
 lg,cid,c,par=geo(i)
 return dict(player_id=i,season=season,as_of=start,name=name[i],league=lg,club_id=cid,club=c,parent_club=par,currency='RUB')
termrows=[]
for i in name:
 if i not in terms and i not in official and i not in late:continue
 r=terms.get(i,{})
 ref,dt,end,kind=official.get(i,('','','',''))
 if i in late and not ref:ref,dt,_=late[i]
 termrows.append(dict(**anchor(i),game_end=roster[i]['end'],legacy_end=r.get('throughYear',''),legacy_link=r.get('source',''),verified_end=end,verified_kind=kind,source=refs.get(ref,''),published_on=dt,checked_on=today,cutoff='late' if i in late else 'dated' if dt else 'unknown',confidence='official' if i in official and ref not in ['b17','extra8','au35','au30'] else 'review',end_mismatch=bool(end and int(roster[i]['end'])!=end)))
save(termrows,'contracts')
dif={i for i in legacy if cur[i]['baseMillions']!=legacy[i]['baseMillions']}
assert len(dif)==17
save([dict(**anchor(i),league_pay_rub=asrub(legacy[i]['baseMillions']),years_rub=asrub(cur[i]['baseMillions']),rechecked_team_rub=asrub(seen[i][0].amount) if i in seen else '',source1=legacy[i]['source'],source2=cur[i]['source'],date_checked=today,confidence='low',published_on='',action='hold_after_cutoff' if i in late else 'review_annual_vs_club_share') for i in sorted(dif)],'base-conflicts')
# Срезы прессы о подписавшихся позже свободных агентах.
for i in ['free-da','free-gusev']:
 v=press[press.name==name[i]].iloc[0]
 refs[i]=v.url
 late[i]=(i,'','later_season_table_not_dated')
 add(i,float(v.amount),None,i,'','undated season table only','low','base',v.club)
adnotes={'sim100178':'13 против 5 + 10','sim100068':'30 + 20 против 40 + 20','aim':'45 + 30 против 40 + 30','sim100080':'15 против 25. Период рекламы неясен','sim100421':'ad 5 vs 40','sim100400':'100 за два года. Разбивка не подтверждена','sim100347':'5 млн за права нельзя учитывать как зарплату'}
yref=dict(zip(yf.id,yf.source))
def observation(i):
 base=legacy.get(i,{});a=base.get('commercialMillions','')
 b=base.get('baseMillions','')
 link=base.get('source','');db='';adlink=refs['graph'] if a else '';da='2026-10-07' if a else ''
 scope='base';club='';comment='';risk='low';origin='unknown'
 if b:
  origin='SE_via_LeaguePay'
  if i in seen and float(seen[i][0].amount)==float(b):
   link=seen[i][0].url
   origin='SE_matched'
   risk='medium' if int(seen[i][0].age)==ages[i] else 'low'
 if i in fresh:
  b,ad,ref,db,comment,risk,scope,club=fresh[i]
  link=refs[ref];origin='dated_media' if db else 'SE_season_only'
  if ad is not None:a=ad;adlink=link;da=db
 if i in dif and i not in fresh:
  comment='Не разделены годовая ставка и доля клуба';risk='low'
 if i in adnotes:comment=adnotes[i];risk='low'
 if a and not da:raise ValueError(i)
 b=asrub(b);a=asrub(a)
 total=b+(a or 0) if b else ''
 strict=bool(b and db and db<start and (not a or da<start) and i not in late)
 decision='after_cutoff' if i in late else 'no_amount' if not b else 'dispute' if i in dif or i in adnotes else 'dated' if strict else 'retrospective'
 status='unknown' if not b else 'estimated' if scope=='approx' else 'published'
 return dict(base_rub=b,ad_rub=a,known_package_rub=total,package_scope=scope if not a or scope!='base' else 'assembled_split',status=status,confidence=risk if b else 'unknown',origin=origin,base_source=link,base_published_on=db,ad_source=adlink,ad_published_on=da,ad_confidence=('low' if i in adnotes else 'medium' if scope!='explicit_split' else 'high') if a else '',evidence_timing=decision,dated_before_start=strict,source_club=club or geo(i)[2],note=comment)
post=[];rows=[]
for i in name:
 x=anchor(i);obs=observation(i)
 if i in late:
  ref,dt,action=late[i]
  post.append(dict(**x,**obs,event_on=dt,event_link=refs[ref],event_type=action,checked_on=today))
  obs={c:'' for c in obs}
  obs.update(status='unknown',confidence='unknown',origin='post-start.csv',evidence_timing='after_cutoff',dated_before_start=False,note='Позднее событие. См. post-start.csv')
 r=roster[i]
 if x['league']=='GEN':obs['note']='Сгенерированный игрок';obs['origin']='generator'
 if x['league']=='FA':obs['note']='Свободный агент на старте'
 source=yref.get(i,vref.get(i,''))
 if x['league']=='KHL':source=terms.get(i,{}).get('source','')
 if i in official and i not in late:source=refs[official[i][0]]
 if i in late:source=refs[late[i][0]]
 rows.append(dict(**x,birth_year=r['birth'],position=r['pos'],pool=r['pool'],**obs,roster_or_contract_url=source,checked_on=today))
save(post,'post-start')
db={a['player_id']:a for a in rows}
assert db['sim100024']['known_package_rub']==70000000
assert db['khl42766']['known_package_rub']==45000000
print('observations',co.Counter(r['evidence_timing'] for r in rows),len(post))
# Альтернативные разбивки и суммы вне оклада.
alts=[]
def alt(i,r,t,amount,part,note,risk='medium'):
 alts.append(dict(**anchor(pid(i)),amount_rub=asrub(amount),component=part,comparison=note,source=refs[r],published_on=date(t),checked_on=today,confidence=risk))
for args in [(24,'au0','0609',70,'package','corroborating, not additive'),('aim','priorAim','0528',75,'previous_club','Severstal, verify after transfer'),('aim','au3','1206',40,'base','alternative to 45'),('aim','target44','0702',65,'fee','plus players, separate from wage'),(68,'au3','1206',40,'base','may refer to year 3'),(421,'graph','1007',5,'ad','competes with 40'),(178,'au28','0714',13,'wage','unclear breakdown'),(80,'au19','0709',25,'ad','unclear period'),(400,'au24','0607',100,'multi_year','2 seasons including possible commercial part'),(362,'au2','0812',105,'fee','rights, not wages'),(362,'au3','1206',100,'fee','alternative to 105'),(347,'au27','0804',5,'fee','not evidence of ad'),('free-falk','au20','0810',42,'package','late Lokomotiv deal')]:alt(*args)
for i,r in legacy.items():
 if r['commercialMillions'] and i not in ['sim100366','sim100421']:
  alt(i,'graph','1007',r['commercialMillions'],'ad','BO chart, not additive')
for i in [30,34,17,'khl41952']:
 alt(i,'top','1106',float(legacy[pid(i)]['baseMillions']),'base','secondary list, may repeat SE')
save(alts,'other-evidence')
# Для каждого года договора и каждой лиги ставка выбирается, а не складывается с другой.
schedule={}
for a in years.itertuples():
 y=int(a.throughYear)
 if y==2027:continue
 schedule[(a.id,y,'KHL')]=(a.baseMillions,a.commercialMillions,a.source,'','low','SalaryYears41 only, check before use')
def rate(i,y,lg,b,a,r,t,note=''):
 schedule[(pid(i),y,lg)]=(b,a,refs[r],date(t),'medium' if i not in [402,'vhl40381'] else 'low',note)
for i,b,a,r,t in [(445,60,None,'w4','0701'),(68,35,None,'au12','0513'),(62,30,20,'au13','0601'),(79,100,None,'au10','0716'),('khl19034',60,None,'b15','0727'),(80,12,None,'au19','0709'),(132,35,None,'au27','0804'),(432,13.2,10,'au27','0804'),(314,9,None,'w11','0622'),(402,50,None,'target26','0724')]:rate(i,2028,'KHL',b,a,r,t,'ad blank if future split not verified')
rate('khl25400',2028,'KHL',80,None,'isa','0205')
rate('khl42766',2028,'KHL',45,None,'au4','0701','total rate, recheck future split')
rate(68,2029,'KHL',40,None,'au12','0513')
rate(445,2029,'KHL',65,None,'w4','0701')
rate(314,2027,'VHL',4.8,None,'w11','0622','alternative to KHL rate 8')
rate(314,2028,'VHL',5.4,None,'w11','0622','alternative to KHL rate 9')
rate('vhl40381',2028,'VHL',4.5,None,'n15','0709','approximate rate')
for y in [2027,2028]:
 rate('vhl34916',y,'KHL',5,None,'w9','0820','Spartak, post-cutoff')
 rate('vhl34916',y,'VHL',3,None,'w9','0820','Spartak, post-cutoff')
others=[]
for (i,y,lg),(b,a,u,dt,risk,why) in sorted(schedule.items()):
 v=anchor(i);v['season']=tyear(y);v['club_at_game_start']=v.pop('club');v['rate_league']=lg
 v.update(rate_rub=asrub(b),ad_rub=asrub(a),source=u,published_on=dt,checked_on=today,confidence=risk,note=why,post_start=i in late,contract_club='Спартак' if i=='vhl34916' else geo(i)[2])
 others.append(v)
save(others,'additional-rates')
save([dict(player_id=x.id,season=tyear(int(x.throughYear)),club=geo(x.id)[2],base_rub=asrub(x.baseMillions),ad_rub=asrub(x.commercialMillions),source=x.source,checked_on=today,published_on='',confidence='low',note='legacy, not approved') for x in years.itertuples() if x.throughYear!='2027'],'future-legacy')
bon=[]
for i,maximum,condition,src,dt,until in [('khl25397',50,'league_regular_points_top3','den','0724',2027),(24,50,'league_regular_points_top3','au1','0609',2027),(68,10,'league_regular_points_top3','au12','0513',2029),(79,50,'league_regular_points_top3','au10','0716',2027),('khl19034',30,'best_goalie_award','b15','0727',2027),(132,10,'points_40_verify_period','au27','0804',2028),(432,4.8,'points_threshold_unknown','au27','0804',2028)]:
 for y in range(2027,until+1):
  a=anchor(pid(i));a['season']=tyear(y)
  bon.append(dict(**a,condition=condition,amount_rub=asrub(maximum),source=refs[src],published_on=date(dt),checked_on=today,confidence='medium',automate=False,late_contract=pid(i) in late,cap_check='57.9.6' if 'top3' in condition else '57.9.7' if 'goalie' in condition else '57.5-6'))
save(bon,'bonuses')

# Зарплатная модель. Проверка клуб за клубом. Не использует новые значения как наблюдения.
def numeric(z):return pd.to_numeric(z,errors='coerce').fillna(0).to_numpy(float)
def fit(X,y):
 I=np.eye(X.shape[1]);I[0,0]=0
 beta=np.zeros(X.shape[1]);w=np.ones(len(y))
 for it in range(90):
  W=X.T*w
  b=np.linalg.solve(W@X+I,W@y)
  if np.max(abs(b-beta))<1e-10:break
  beta=b;w=np.minimum(1,.45/np.maximum(abs(y-X@b),1e-10))
 return b
rates=read('PlayerRates').query("season=='2025'").set_index("id").reindex(cal.id)
cups=read('CupWinners')
C=cal.club.to_numpy()
A=np.clip(numeric(cal.age),18,40);X=(numeric(cal.overall)-79)/5
G=(cal.role=='0').to_numpy(float);D=(cal.role=='1').to_numpy(float)
games=numeric(rates.games);sec=numeric(rates.seconds);shots=numeric(rates.shots);sv=numeric(rates.saves)
titles=cal.id.isin(cups[cups.cupYear.astype(int)<=2026].id).to_numpy(float)
f=dict(constant=np.ones(len(C)),goalie=G,defence=D,ovr5=X,ovr_high5=np.maximum(X,0),age_under26=np.minimum(A-26,0)/5,age26_31=np.clip(A-26,0,5)/5,age_over31=np.maximum(A-31,0)/5,G_ovr=G*X,D_ovr=D*X)
basic=list(f)
chron=[n for n in basic if 'ovr' not in n]
stats=dict(has_prior=(games>0)*1.,games=games/60,skater_minutes=sec*(1-G)/60000,goalie_minutes=sec*G/120000,goals=numeric(rates.goals)*(1-G)/20,assists=numeric(rates.assists)*(1-G)/30,save_surplus=(sv-.915*shots)*G/20,draws=numeric(rates.draws)*(1-G)/800,blocks=numeric(rates.blocks)*(1-G)/100)
f.update(stats);f['cup']=titles
def matrix(cols):return np.array([f[c] for c in cols]).T
Y=numeric(cal.guaranteeMillions)
Y2=np.array([(db[i]['known_package_rub'] or 0)/1e6 for i in cal.id])
train=(Y2>0)&cal.id.map(lambda i:db[i]['evidence_timing']!='dispute' and i!='sim100402').to_numpy()
def metrics(yhat,idx,target):
 delta=yhat[idx]-target[idx]
 return dict(n=int(idx.sum()),median_AE_mln=np.median(abs(delta)),mean_AE_mln=np.mean(abs(delta)),median_APE_pct=100*np.median(abs(delta)/target[idx]),mean_bias_mln=np.mean(delta),p90_AE_mln=np.quantile(abs(delta),.9))
ms=[];coefs=[];preds={};bands={};oof={}
for test,cols,mask,y in [('replicate',basic,Y>0,Y),('current_ovr',basic,train,Y2),('age_position',chron,train,Y2),('prior',chron+list(stats),train,Y2),('prior_cup',chron+list(stats)+['cup'],train,Y2),('combine',list(f),train,Y2)]:
 M=matrix(cols);pred=np.zeros(len(y))
 for clubnum in np.unique(C):
  m=mask&(C!=clubnum);l=C==clubnum
  pred[l]=np.exp(M[l]@fit(M[m],np.log(y[m])))
 b=fit(M[mask],np.log(y[mask]))
 preds[test]=np.exp(M@b);oof[test]=pred
 bands[test]=np.quantile(np.log(y[mask]/pred[mask]),[.10,.90])
 coefs.extend(dict(model=test,feature=n,beta=bb,ratio_per_unit=np.exp(bb)) for n,bb in zip(cols,b))
 for segment,sub in [('all',mask),('G',G==1),('D',D==1),('F',D+G==0),('under23',A<23),('age31plus',A>=31),('low_pay',y<=20),('top_pay',y>=60),('no_prior',games==0),('reported_ads',numeric(cal.commercialMillions)>0),('rechecked',cal.id.isin(seen).to_numpy()),('dated_only',cal.id.map(lambda i:db[i]['dated_before_start']).to_numpy())]:
  if (mask&sub).any():ms.append(dict(model=test,slice=segment,**metrics(pred,mask&sub,y)))
 if test=='replicate':
  print('replicate vs published max',np.max(abs(pred[mask]-numeric(cal.excludedClubEstimate)[mask])))
save(ms,'model-validation');save(coefs,'model-weights')
print(pd.DataFrame(ms).query("slice=='all'").round(3).to_string(index=False))
mode='prior_cup'
print('band',bands[mode])
save([dict(player_id=i,club=cal.clubName[j],season=season,legacy_target_mln=Y[j] or '',revised_target_mln=Y2[j] or '',training=bool(train[j]),games25=games[j],observed_cup=titles[j],**{m:pr[j] for m,pr in oof.items()}) for j,i in enumerate(cal.id) if i in set(k.id)],'model-oof')
for j,i in enumerate(cal.id):
 a=db[i]
 if a['league']!='KHL':continue
 # Дисциплина заполнения. Не имитировать точность при слабой опоре на предшествующий сезон.
 if a['status']=='unknown' and a['evidence_timing']=='no_amount' and games[j]>=15 and A[j]>=22 and sec[j]>0:
  pt=preds[mode][j];l,h=pt*np.exp(bands[mode])
  a.update(model_rub=asrub(round(pt,1)),model_p10_rub=asrub(round(l,1)),model_p90_rub=asrub(round(h,1)),status='estimated',confidence='low',origin='model-weights.csv / prior_cup',note='Оценка рынка. Договор не подтверждён')
for a in rows:
 i=a['player_id']
 a.update(registry_dob=next((v['registry_birth'] for v in birthconf if v['player_id']==i),''),birth_check_url=refs['kor'] if i=='korotky' else '',contract_end_checked=official[i][2] if i in official and i not in late else '',contract_type_checked=official[i][3] if i in official and i not in late and official[i][3] in ('one-way','two-way') else '',contract_reported_on=official[i][1] if i in official and i not in late else '',guarantee_basis=('explicit' if a['package_scope']=='explicit_split' else 'reported_split' if a['ad_rub'] else 'reported_amount' if a['base_rub'] else 'unknown'),contribution_of_club_rub='',cap_official_rub='',benefits_rub='')
 a.update(model_rub=a.get('model_rub',''),model_p10_rub=a.get('model_p10_rub',''),model_p90_rub=a.get('model_p90_rub',''),reviewed_contract=bool(i in official and i not in late),pre_start_candidate_rub=a['known_package_rub'] if (a['dated_before_start'] and a['evidence_timing']=='dated' and a['confidence']!='low' and i in official and official[i][1]<start) else '')
 if a['base_rub']:assert a['base_source'] and a['known_package_rub']==a['base_rub']+(a['ad_rub'] or 0)
 if a['ad_rub']:assert a['ad_source'] and a['ad_published_on']
 if a['model_rub']:assert not a['base_rub'] and a['league']=='KHL' and i not in late and a['model_p10_rub']<=a['model_rub']<=a['model_p90_rub']
 if i in late or a['league'] in ('MHL','GEN','FA'):assert not a['base_rub'] and not a['model_rub']
sal=pd.DataFrame(rows)
assert not sal.duplicated(['player_id','season','as_of']).any()
save(sal,'salaries')
save(sal[sal.pre_start_candidate_rub!=''],'dated-candidates')
summ=[]
for group,subset in list(sal.groupby('league'))+[('ALL',sal)]+[('KHL '+g,s) for g,s in sal[sal.league=='KHL'].groupby('club')]:
 recs=dict(group=group,n=len(subset))
 for state in ['confirmed','published','estimated','unknown']:
  n=sum(subset.status==state);recs[state]=n;recs[state+'_pct']=round(100*n/len(subset),2)
 recs.update(reported_ad=sum(subset.ad_rub!=''),of_estimated_model=sum(subset.model_rub!=''),after_cutoff=sum(subset.evidence_timing=='after_cutoff'),dated_before=sum(subset.dated_before_start),strict_candidates=sum(subset.pre_start_candidate_rub!=''))
 summ.append(recs)
save(summ,'coverage')
print(pd.DataFrame(summ).head(6).to_string(index=False))

# Данные реальной 0.41, никакой симуляции. Складываем сделки в порядке журнала.
pool=tsv('pool')
teams=pd.read_csv('inputs/teams.tsv',sep='\t').set_index('team')
q=pd.read_csv('inputs/quotes.tsv',sep='\t',keep_default_na=False)
good=q[q.valid].copy()
good['cut']=good.bandAccept-good.finalAccept
assert (good.finalAccept==np.minimum(good.bandAccept,good.cashAccept-good.credit)).all()
assert (good.required==np.ceil(np.maximum(good.gap,0)*good.factor)+(~good.same)*good.premium).all()
qstats=[]
for (buyer,same),g in good.groupby(['buyer','same']):
 bids=g.drop_duplicates('wanted')
 qstats.append(dict(buyer=clubs[buyer],same=same,pairs_checked=len(q[(q.buyer==buyer)&(q.same==same)]),pass_structure=len(g),reduced=(g.cut>0).sum(),pct_reduced=round(100*(g.cut>0).mean(),2),median_if_reduced=g[g.cut>0].cut.median(),max_reduction=g.cut.max(),premium_positive=(g.premium>0).sum(),premium_positive_reduced=((g.premium>0)&(g.cut>0)).sum(),unique_targets=len(bids),bid_available=(bids.bidReason=='').sum()))
save(qstats,'quotes-summary')
save(good.sort_values('cut',ascending=False).groupby(['buyer','same']).head(12),'quotes-cases')
print('quotations',len(q),len(good),(good.cut>0).sum(),len(good[good.same&(good.premium>0)]),len(good[good.same]),len(good[(good.cut>0)&(good.premium>0)&(~good.same)]))
print('bids',q.drop_duplicates(['buyer','wanted']).bidReason.value_counts().to_dict())
a=tsv('validation').query("mode=='a1n5d'")
b=tsv('stylecheck').query("mode=='a1n6d'")
pairs=a.merge(b,on='seed',suffixes=('_rec','_light'),validate='1:1')
assert len(pairs)==30 and (pairs.highcap_rec==pairs.highcap_light).all()
for metric in ['gf','ga','points','cup','rank','regl','otl','highcap']:pairs['delta_'+metric]=pairs[metric+'_rec']-pairs[metric+'_light']
save(pairs[['seed']+[m+'_'+tag for m in ['gf','ga','points','cup','rank','regl','otl','highcap'] for tag in ['rec','light']]+['delta_gf','delta_ga','delta_points']],'cska-pairs')
print('seeds',pairs.delta_gf.mean(),pairs.delta_ga.mean(),sum((pairs.delta_gf>0)&(pairs.delta_ga<0)),a.highcap.min(),a.highcap.max())
def archive(path):
 with zipfile.ZipFile(path) as z:return ET.fromstring(z.read('career.xml'))
root=archive(d/'a1n5d-541000-0.xml')
players={x.findtext('Id'):x for x in root.find('Players')}
state=rec(pool)
def members(t):return [r for r in state.values() if r['club']==t]
def payroll(t):
 m=members(t)
 return sum(r['cap'] for r in m)+max(0,sum(r['ad'] for r in m)-50)+int(teams.loc[t,'other'])
def desk(t):
 m=members(t);slots={'В':2,'З':6,'Н':12};short=[];power=0
 for pos,n in slots.items():
  g=sorted([r['ovr'] for r in m if r['pos']==pos],reverse=True)[:n]
  power+=sum(g)+65*(n-len(g))
  if len(g)<n:short.append(pos+str(n-len(g)))
 return dict(cap=payroll(t),wage=sum(r['pay'] for r in m),count=len(m),short=' '.join(short),top20=power,face_max=max((r['faceoff'] for r in m if r['pos']=='Н'),default=0),young80=sum(r['age']<=24 and r['ovr']>=80 for r in m))
for t in range(22):assert payroll(t)==teams.loc[t,'game_cap'],(t,payroll(t))
def fullid(s):return pid(int(s)) if s.isdigit() else s
lines=[l.split('\t') for l in (d/'ad.txt').read_text(encoding="utf-8-sig").split("setup")[0].strip().splitlines() if not l.startswith('staff')]
plan=[l.split() for l in (d/'d.plan').read_text(encoding="utf-8-sig").strip().splitlines() if l.strip()]
assert len(lines)==len(plan)
asks=tsv('swap20',header=None,names='offered wanted round0 round2 start_cap ds db can'.split()).set_index(['offered','wanted'])
trades=[];removals=[];running=193
for line,step in zip(lines,plan):
 method=line[0]
 if method=='loan':
  running+=120;assert running==int(line[-1]);continue
 assert step[0]==('sale' if method=='sell' else method)
 i=fullid(step[1]);o=i if method!='buy' else '';w=fullid(step[2]) if method=='swap' else i if method=='buy' else ''
 assert state[i]['name']==line[1],(i,line)
 t=int(clubids[line[2]])
 before=desk(t);ours=desk(20)
 fee=int(line[4 if method=='swap' else 3])
 delta=fee if method=='sell' else -fee
 running+=delta
 assert running==int(line[-1 if method=='sell' else -2])
 if o:assert state[o]['club']==20
 if w:assert state[w]['club']==t
 if method=='swap':assert state[w]['name']==line[3]
 z=dict(order=len(trades)+1,kind=method,partner=clubs[t],partner_id=t,cska_gives=o,cska_gets=w,cska_cash_flow_mln=delta,cska_balance_mln=running)
 for label,idx in [('out',o),('in',w)]:
  if idx:
   r=state[idx]
   for field in ('name','pos','ovr','age','pay','cap','ad','faceoff','market'):z[label+'_'+field]=r[field]
   z[label+'_term_end_post']=players[idx].get('ContractEnd41')
   z[label+'_after_cutoff']=idx in late
   z[label+'_two_way_post']=players[idx].findtext('TwoWay')
   if (label=='out' or method=='swap') and r['age']>=22 and players[idx].findtext('TwoWay')=='false':
    removals.append(dict(team=clubs[20 if label=='out' else t],player_id=idx,name=r['name'],age=r['age'],former_base_mln=r['pay']-r['ad'],evidence_type='hypothesis_old_one_way',order=z['order'],late=idx in late))
 if method=='swap' and (o,w) in asks.index:
  z.update({'day0_'+f:v for f,v in asks.loc[o,w].to_dict().items()})
 if o:state[o]['club']=t
 if w:
  state[w]['club']=20
  if method=='buy':
   state[w].update(pay=int(line[4]),cap=int(line[4]),ad=0)
   z['new_wage_mln']=int(line[4])
 after=desk(t);ours2=desk(20)
 for prefix,prior,now in [('partner',before,after),('cska',ours,ours2)]:
  for field in prior:
   z[prefix+'_'+field+'_before']=prior[field];z[prefix+'_'+field+'_after']=now[field]
   if field!='short':z[prefix+'_'+field+'_diff']=now[field]-prior[field]
 assert ours2['cap']==int(line[-2 if method=='sell' else -3]),(z['order'],ours2,line)
 if method!='sell':assert after['cap']==int(line[-1]),(z['order'],after,line)
 trades.append(z)
for i,r in state.items():
 if i not in players:continue
 if r['club']>=0:assert int(players[i].findtext('Team'))==r['club'] and int(players[i].findtext('Wage'))==r['pay'],(i,r['pay'],players[i].findtext('Wage'))
assert desk(20)['wage']==853 and payroll(20)==728 and running==49
save(trades,'cska-deals');save(removals,'summer-sensitivity')
dd=pd.DataFrame(trades)
print('deals',dd.groupby('kind').cska_cash_flow_mln.agg(['count','sum']).to_dict(),desk(20))
print('summer',pd.DataFrame(removals).groupby('team').former_base_mln.sum().to_dict())
save([dict(player_id=i,name=r['name'],ovr=r['ovr'],age=r['age'],gross_mln=r['pay'],cap_mln=r['cap'],ad_mln=r['ad'],post_cutoff=i in late,term_end=players[i].get('ContractEnd41'),signed=players[i].findtext('Signed')) for i,r in state.items() if r['club']==20],'cska-roster')

# Переход от модели 0.41.3 к исследовательским суммам. Никаких обновлений используемой игрой таблицы.
rr=[]
for i in k.id:
 row=db[i];g=roster[i]
 rr.append(dict(**anchor(i),game_wage_rub=asrub(g['wage']),game_ad_rub=asrub(g['ad']),game_cap_rub=asrub(g['cap']),game_year_end=g['end'],game_two_way=g['twoWay'],game_bonus_rub=asrub(g['bonus']),research_rub=row['known_package_rub'],delta_rub=(row['known_package_rub']-asrub(g['wage'])) if row['known_package_rub'] else '',research_status=row['status'],timing=row['evidence_timing'],checked_on=today,origin='inputs/day0.tsv + salaries.csv',confidence=row['confidence']))
save(rr,'game-compare')
summary=[]
for index,t in teams.iterrows():
 group=[r for r in rr if r['club_id']==str(index)]
 known=[r for r in group if r['research_rub']]
 gross=sum(r['game_wage_rub'] for r in group)
 ad=sum(r['game_ad_rub'] for r in group)
 basic=gross-ad
 assert t.game_cap*1000000==sum(r['game_cap_rub'] for r in group)+asrub(t.other+t.ad_excess+t.farm+t.signing)
 summary.append(dict(team=index,name=clubs[index],main=len(group),game_wage_rub=gross,ads_rub=ad,game_extra_rub=asrub(t.ad_excess),unassigned_rub=asrub(t.other),game_cap_rub=asrub(t.game_cap),annual_wages_rub=t.game_wages_rub,proxy_all_main_base_rub=basic,proxy_interim_margin_rub=basic-472500000,dated_rub=sum(db[r['player_id']]['pre_start_candidate_rub'] or 0 for r in group),known_rows=len(known),late=sum(r['timing']=='after_cutoff' for r in group)))
save(summary,'club-bridge')
print('bridge',[(x['name'],x['proxy_all_main_base_rub']) for x in summary if x['proxy_all_main_base_rub']<525e6])
# Обзор стоимостных поправок до 0.41.3 и данных в учебном наборе.
pos=pool[pool.club!=-1]
print('actual changes',[(x['name'],x['delta_rub']) for x in rr if x['delta_rub']])
save([dict(key=r,source=u,checked_on=today,kind='regulation' if r.startswith('legal') or r=='sportk' else 'official' if r.startswith('off') else 'link',note='legacy URL only' if r=='au17' else '') for r,u in refs.items() if u and (not re.fullmatch('off[0-9]+',r) or r in [v[0] for v in late.values()]+[v[0] for v in official.values()]+['off25','off20','off4'])],'sources')

cross=[]
for i,j,d1,d2,s,verdict in [('gusev','vhl41665','2006-10-19','2006-04-13','profile3','different'),('sim100094','vhl18993','1995-11-05','1995-06-23','profile4','different'),('vhl41696','vhl42697','2005-05-07','2005-03-10','','different'),('sim100041','mhl207893001','','2006-11-27','profile0','review_pair'),('sim100386','mhl640520038','','2009-03-11','profile1','review_pair')]:
 cross.append(dict(id1=i,id2=j,name1=name[i],name2=name[j],club1=geo(i)[2],club2=geo(j)[2],birth1=d1,birth2=d2,source1=refs.get(s,vref.get(i,'')) if d1 else '',source2=vref.get(j,refs.get(s,'')),verdict=verdict,checked_on=today))
save(cross,'identity-check')
unbound=[]
for r in read('docs/pay-research').itertuples():
 if not r.id:
  unbound.append(dict(name=r.name,season=season,source=r.source,secondary=r.contractSource,checked_on=today,decision='no matching ID, do not import'))
unbound.append(dict(name='Семён Дер-Аргучинцев',season=season,source=refs['der'],secondary=refs['off28'],checked_on=today,decision='no matching ID, do not import'))
save(unbound,'unlinked')
assets=['LeagueClubs','LeaguePlayers','LeaguePay','SalaryYears41','Contracts41','docs/Calibration41','docs/LeaguePay41','docs/pay-research','VhlAudit','VhlReserve','VhlClubs','YouthClubs','YouthFull','AgentPool','ForeignPlayers','PlayerRates','CupWinners']
paths=[p/(a+'.csv') for a in assets]+[p/a for a in ['HockeyOffice/LeagueAssessment.cs','WageCurve41.cs','Age41.csv','HockeyOffice/LeagueData.cs','tests/Season41.cs','VERSION','HockeyOffice/Career.cs','Value41.cs','Deals41.cs','KHL_2026-08-01_research.json','docs/GOAL-STATUS.md','docs/Rolling/decade/seasons.csv','docs/Rolling/decade/clubs.csv','artifacts/windows/HockeyOffice.exe']]+[d/a for a in ['ad.txt','d.plan','pool.tsv','swap20.tsv','validation.tsv','stylecheck.tsv','a1n5d-541000-0.xml']]+[Path('../RollingTests/decade/season.xml'),Path('../HockeyOffice-Goals.md')]+list(Path('inputs').glob('*'))
save([dict(path=str(path),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),bytes=path.stat().st_size) for path in paths if path.is_file()],'input-hashes')
print('missing',list(t for t in paths if not t.is_file()))
