"""Summarize completed RC9 segments from Rc9Decade and Rc9Report. No private player rows in output."""
import argparse, csv
from collections import Counter, defaultdict
from datetime import date,timedelta
from pathlib import Path
from statistics import mean, median, pstdev

arg=argparse.ArgumentParser()
arg.add_argument('--root',type=Path,default=Path('artifacts'))
arg.add_argument('--out',type=Path,required=True)
arg.add_argument('--complete',action='store_true')
args=arg.parse_args()
A=args.root
out=args.out
out.mkdir(parents=True,exist_ok=False)
K,V,N,M='КХЛ','ВХЛ','НХЛ','МХЛ'
leagues=(K,V,N)
opening=date(2026,8,1)
stamp=lambda day: (opening+timedelta(days=int(day))).isoformat()
def read(p):
    if not p.exists():return []
    with p.open(encoding='utf-8-sig',newline='') as f:return [r for r in csv.reader(f,delimiter=';') if r]
def tocsv(name,rows):
    if not rows:return
    keys=list(rows[0])
    def fmt(x):
        if type(x)==float:return str(round(x,5)).replace('.',',')
        if type(x)==bool:return int(x)
        return x
    with (out/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f,delimiter=';')
        w.writerow(keys)
        for row in rows:
            assert list(row)==keys
            w.writerow([fmt(x) for x in row.values()])
def avg(seq):
    a=list(seq)
    return mean(a) if a else None
def sep(a):return min((j-i for i,j in zip(a,a[1:])),default=None)
def pct(n,d):return n*100/d if d else None
def integer(s):return int(s or 0)
timeline=defaultdict(dict)
raw=A/'review'
for d in sorted(raw.glob('*/*/year-*/ready')):
    folder=d.parent
    tag,key,season=folder.parts[-3:]
    if key=='N2' and tag=='runA':continue # old July, superseded by the full replay
    y=int(season[5:])
    assert y not in timeline[key],(key,y)
    timeline[key][y]=tag
records=[];clubs=[];plays=[];control=[];pyramid=[];turns=[];tech=[];events=[];transfers=[];checks=[];author=[];devel=[];rosters=[];archive=[]
with Path('tools/RC9-runs.csv').open(encoding='utf-8-sig') as config:
    grid=list(csv.DictReader(config))
for run in grid:
    key=run['id']
    runs=timeline[key]
    assert sorted(runs)==list(range(2026,2026+len(runs)))
    if args.complete:assert len(runs)==10,(key,len(runs))
    seen=defaultdict(set)
    last=None
    before={}
    budgets={};contacts=set()
    resumed={}
    for y,tag in runs.items():
        path=A/tag/key
        config=(path/'config.txt').read_text(encoding='utf-8-sig').splitlines()
        if len(config)<=5:continue
        parent=Path(config[5])
        if not parent.stem.startswith(('camp-','issue-','cup-')):continue
        initial=read(path/'budget.csv')[0]
        if initial[2]=='resume' and int(initial[1][:4])-int(int(initial[1][5:7])<8)==y:
            assert parent.parent.name==key
            resumed[y]=(parent.parent.parent.name,int(initial[0]))
    def owner(y,day):
        if y in resumed and day<resumed[y][1]:return resumed[y][0]
        return runs.get(y)
    for tag in set(runs.values())|{item[0] for item in resumed.values()}:
        path=A/tag/key
        for line in read(path/'budget.csv'):
            day=int(line[0])
            y=int(line[1][:4])-int(int(line[1][5:7])<8)
            if tag==owner(y,day):
                budgets[day,int(line[3])]=line
        for r in read(path/'mail.csv'):
            day=int(r[0]);dt=opening+timedelta(days=day-1)
            y=dt.year-int(dt.month<8)
            if tag==owner(y,day-1):
                contacts.add(tuple([day]+r[1:]))
    for y in range(2025,2026+len(runs)):
        tag=runs.get(y,'runA')
        slot='opening' if y==2025 else 'year-'+str(y)
        f=raw/tag/key/slot
        if not (f/'ready').exists():
            if args.complete:raise ValueError(f)
            break
        R=lambda name:read(f/(name+'.csv'))
        world=R('world')[0]
        t=int(world[1])
        assert int(world[2])==y+1 and int(world[3])==int(run['seed']) and int(world[0])==(date(y+1,8,1)-opening).days
        book={int(r[0]):r for r in R('club')}
        names={k:r[1] for k,r in book.items()}
        assert len(book)==84
        if y==2025:team=names[t];manager_id=t
        active={r[0]:(int(r[1]),r[2]) for r in R('active')}
        pool={r[0]:r for r in R('pool')}
        assert len(pool)==len(R('pool'))
        period=y-2025
        base=dict(серия=key,старт=team,seed=int(run['seed']),год=period,дата=stamp(world[0]),сегмент=tag)
        pos={}
        for l in leagues:
            ids=[p for p,(_,league) in active.items() if league==l]
            group=[pool[p] for p in ids]
            ages=[int(r[2]) for r in group]
            pos[l]=dict(состав=len(ids),молодые=sum(a<=22 for a in ages),доля_до22_проц=pct(sum(a<=22 for a in ages),len(ids)),
                возраст=avg(ages),рейтинг=avg(int(r[3]) for r in group),сила86=sum(int(r[3])>=86 for r in group),
                сила90=sum(int(r[3])>=90 for r in group),размах_навыков=avg(int(r[8]) for r in group if r[7]))
            for role in ['Вратарь','Защитник','Нападающий']:
                z=[r for r in group if r[1]==role]
                rosters.append(dict(**base,лига=l,амплуа=role,число=len(z),возраст=avg(int(r[2]) for r in z),
                    до22=sum(int(r[2])<=22 for r in z),сила=avg(int(r[3]) for r in z),размах_навыков=avg(int(r[8]) for r in z if r[7]),
                    сила86=sum(int(r[3])>=86 for r in z),сила90=sum(int(r[3])>=90 for r in z)))
            pyramid.append(dict(**base,лига=l,**pos[l]))
        if y==2025:
            last=book;previous=pool;prevActive=active
            continue
        def value(team,index):return int(book[team][index])-int(last[team][index])
        lo=(date(y,8,1)-opening).days;hi=int(world[0])
        times=[r for r in read(A/tag/key/'timing.csv') if int(r[0])==y]
        assert len(times)==1
        z=times[0]
        if y in resumed:
            prev,boundary=resumed[y]
            def daily(tag,lo,hi):
                return [(int(b),float(v)) for year,b,v in read(A/tag/key/'daily.csv') if int(year)==y and lo<int(b)<=hi]
            prefix=daily(prev,lo,boundary)
            assert int(z[2])==hi-boundary
            if prefix:
                samples=prefix+daily(tag,boundary,hi)
                assert [day for day,ms in samples]==list(range(lo+1,hi+1))
                values=sorted(ms for day,ms in samples)
                z[2:6]=[len(values),sum(values)/1000,median(values),values[(95*len(values)+99)//100-1]]
            else:
                assert key=='N3' and y==2027 and boundary==621
        full=int(z[2])==hi-lo
        assert int(z[1])==hi and int(z[14])==int(book[t][3])
        annual=sorted({d for d,j in budgets if lo<=d<hi})
        assert annual and annual[0]==lo
        assert all((d,i) in budgets for d in annual for i in book)
        why=defaultdict(Counter)
        active_case={}
        for d in annual:
            for i in book:
                a=budgets[d,i]
                l=a[5];unit=10 if l==N else 1
                current=date.fromisoformat(a[1]);reason=[]
                if int(a[14]):reason.append('расхождение с журналом')
                if l==N:
                    # CheckRegistration82 takes LTIR, the filing window, waivers and the actual playoff roster into account.
                    if a[15]:reason.append(a[15])
                    if int(a[10])>int(a[11]) and not a[15]:
                        why[i]['nominal']+=1
                else:
                    if int(a[10])>int(a[11]):reason.append('лимит клуба ВХЛ' if l==V else 'потолок КХЛ')
                    if int(a[12])<int(a[13]):reason.append('промежуточный пол КХЛ')
                if not reason:
                    if i in active_case:
                        active_case.pop(i)['следующая_проверка_без_отказа']=stamp(d)
                    continue
                why[i]['dates']+=1
                if int(a[14]):why[i]['diff']+=1
                short=' / '.join(reason)
                why[i][short.split('.')[0].split(' на ')[0].split(' не хватает')[0]]+=1
                # Consecutive observations are not independent infractions.
                # Link each row to the first observation of this run and
                # the first subsequent clear snapshot, if one exists.
                previous_case=active_case.get(i)
                amount=None
                if short.startswith(('До пола','промежуточный пол')):
                    amount=max(0,int(a[13])-int(a[12]))/unit
                elif l!=N and int(a[10])>int(a[11]):
                    amount=(int(a[10])-int(a[11]))/unit
                control.append(dict(**base,проверка=current.isoformat(),лига=l,клуб=names[i],менеджер=int(i==t),
                    валюта='USD' if l==N else 'RUB',зачёт=int(a[10])/unit,лимит=int(a[11])/unit,база_пола=int(a[12])/unit,
                    минимум=int(a[13])/unit,причина=short,недобор_или_превышение=amount,
                    первая_дата_ряда=previous_case['первая_дата_ряда'] if previous_case else stamp(d),
                    подряд=1+previous_case['подряд'] if previous_case else 1,следующая_проверка_без_отказа=''))
                active_case[i]=control[-1]
        clear={}
        for item in reversed(control):
            if item['серия']!=key or item['год']!=period:break
            k=item['клуб'],item['первая_дата_ряда']
            if item['следующая_проверка_без_отказа']:clear[k]=item['следующая_проверка_без_отказа']
            if k in clear:item['следующая_проверка_без_отказа']=clear[k]
        for i,b in book.items():
            l=last[i][2];unit=10 if l==N else 1
            ch=why[i];causes=[k+' ×'+str(v) for k,v in ch.items() if k not in ('nominal','dates','diff')]
            if integer(b[13]):causes.append('дни ниже обязательного пола КХЛ')
            if integer(b[14]):causes.append('дни выше потолка КХЛ')
            if integer(b[16]):causes.append('годовой недобор базы пола КХЛ')
            if int(b[11]) or value(i,3)!=value(i,18):causes.append('расхождение журнала')
            if int(b[5]):causes.append('есть просроченные выплаты')
            if ch['nominal']:causes.append('выше номинала НХЛ без отказа регистратора')
            row=dict(**base,клуб=names[i],лига=l,следующая=book[i][2],менеджер=int(i==t),валюта='USD' if l==N else 'RUB',
                начало=int(last[i][3])/unit,касса=int(b[3])/unit,долг=int(b[4])/unit,чистый_долг=(int(b[4])-int(b[3]))/unit,
                просрочка=int(b[5])/unit,изменение_просрочки=value(i,5)/unit,
                наступило_к_оплате=(value(i,19)+value(i,5))/unit,
                поток_с_изменением_просрочки=(value(i,3)-value(i,5))/unit,поток=value(i,3)/unit,журнал=value(i,18)/unit,зарплаты_выплачено=value(i,19)/unit,
                заимствовано=value(i,21)/unit,долговой_поток=value(i,20)/unit,помощь=value(i,22)/unit,проценты=value(i,25)/unit,
                арена=value(i,26)/unit,поддержка=value(i,27)/unit,премии=value(i,23)/unit,подъёмные=value(i,24)/unit,
                оклады_август=int(b[6])/unit,зачёт_август=int(b[7])/unit,лимит_август=int(b[8])/unit,
                база_август=int(b[9])/unit,база_финал=b[15],взнос_за_пол=b[16],дни_ниже_старого=b[12],дни_ниже_обязательного=b[13],
                дни_выше_потолка=b[14],контрольных_дат=len(annual),дат_с_проблемами=ch['dates'],выше_номинала_НХЛ=ch['nominal'],
                расхождения=ch['diff']+int(int(b[11])!=0)+int(value(i,3)!=value(i,18)),примечания=' / '.join(causes))
            clubs.append(row)
            if i==t:own=row
        # A first appearance means a debut in the observed league since the start of this career.
        ice=R('ice')
        mins=defaultdict(Counter)
        for p,l,phase,age,games,sec,*_ in ice:
            if phase=='1' and int(sec)>0:mins[l][p]+=int(sec)
        for l in (*leagues,M):
            ids=mins[l];debs=set(ids)-seen[l];seen[l].update(ids)
            young={p for p in ids if p in previous and 0<int(previous[p][2])<=22 or
                   p not in previous and p in pool and 0<int(pool[p][2])-1<=22}
            unknown=set(ids)-set(previous)-set(pool)
            seconds=sum(ids.values());us=sum(ids[p] for p in young)
            plays.append(dict(**base,лига=l,играли=len(ids),молодые=len(young),минуты=seconds/60,минуты_до22=us/60,
                доля_минут=pct(us,seconds),возраст_неизвестен=len(unknown),впервые=len(debs) if period>1 else '',
                впервые_до22=len(debs&young) if period>1 else '',меньше_60мин_до22=sum(ids[p]<3600 for p in young),
                от_300мин_до22=sum(ids[p]>=18000 for p in young)))
        d=R('draft')[0]
        allgames=R('game')
        length=len(allgames)
        stat=dict(**base,дней_замер=int(z[2]),сезон_полный=full,секунд=float(z[3]),мс_день=float(z[3])*1000/int(z[2]),
            мс_на_официальный_матч=float(z[3])*1000/length if full else '',медиана_мс=float(z[4]),p95_мс=float(z[5]),
            август_сек=float(z[6])/1000,запись_сек=float(z[7]),чтение_сек=float(z[8]),слот_МБ=int(z[9])/1e6,
            память_МБ=int(z[10])/1e6,пик_МБ=int(z[11])/1e6,повторов=int(z[12]),игр_всего_год=length,игр_вхл_накоплено=int(z[13]))
        turns.append(stat)
        jumps=R('promotion')
        counter=Counter(r[4] for r in pool.values())
        annualmail=sorted(r for r in contacts if lo<r[0]<=hi)
        viol=sum(x['дат_с_проблемами'] for x in clubs[-84:] if not x['менеджер'])
        errors=sum(x['расхождения'] for x in clubs[-84:])
        assert manager_id==t and names[t]==team
        assert viol==sum(not row['менеджер'] for row in control if row['серия']==key and row['год']==period)
        checks.append(dict(**base,клубов=len(book),архив_сезонов=int(world[17]),пиков=int(d[0]),номеров_драфта=int(d[1]),
            игроков_драфта=int(d[2]),чужих_пиков=int(d[3]),выбрано_менеджером=int(d[4]),неподписанных=int(d[5]),
            переходов_вверх=len(jumps),из_зависимых=sum(bool(x[1]) for x in jumps),зависимых_после=sum(x[2]=='True' for x in jumps),
            связей=int(world[15]),повторов_в_составе=len(R('double')),проблем_ИИ_на_датах=viol,расхождений=errors,
            получено_писем=len(annualmail),финансовых=sum(x[1]=='finance' for x in annualmail),резерв_НХЛ=counter['sub'],
            фарм=counter['farm'],академия=counter['youth'],без_клуба=counter['free'],завершили_суммарно=int(world[10]),
            вызовы_суммарно=int(world[6]),вниз_суммарно=int(world[7]),отказы_суммарно=int(world[8]),забраны_суммарно=int(world[9]),
            экстренные_суммарно=int(world[5]),смены_штаба_суммарно=int(world[12]),смены_главного_суммарно=int(world[13])))
        for l in leagues:
            gs=[r for r in allgames if r[0]==l]
            reg=[r for r in gs if r[1]=='1']
            hist=next(r for r in R('history') if r[0]==l)
            official=[int(r[5])+int(r[6]) for r in reg]
            totals=[int(r[5])+int(r[6])-int(r[7]) for r in reg if not int(r[8])]
            teams={r[i] for r in gs for i in [3,4]}
            lastfive=set()
            for club in teams:
                lastfive.update(tuple(r[2:5]) for r in sorted((r for r in gs if club in r[3:5]),key=lambda r:int(r[2]))[-5:])
            actual={tuple(r[2:5]) for r in gs if int(r[-1])}
            difference=len(lastfive^actual) if l!=V else ''
            dup=len(gs)-len(set(tuple(r[2:5]) for r in gs))
            archive.append(dict(**base,лига=l,регулярка=len(reg),план=int(hist[1]),плей_офф=len(gs)-len(reg),записей=int(hist[2]),
                клубов=int(hist[3] or 0),счёт=hist[4],чемпион=hist[7],сверка=bool(hist[5] and hist[6]==hist[5]),
                архив_лет=int(hist[8]),дубли=dup,подробных=len(actual),расхождения_последних_пяти=difference))
            perteam=[sum(int(r[5] if club==r[3] else r[6]) for r in reg if club in r[3:5]) for club in teams]
            for r in gs:
                if int(r[8]):
                    tech.append(dict(**base,матч=stamp(r[2]),лига=l,стадия=r[1],хозяева=names[int(r[3])],гости=names[int(r[4])],
                        счёт=r[5]+'–'+r[6],менеджер_в_матче=int(str(t) in r[3:5]),
                        причина='Нет допущенного вратаря либо двух полевых с учётом сроков вызова и уже сыгранных матчей' if l==V else 'Нет здорового вратаря либо двух разных полевых при допуске'))
            inf=next(r for r in plays[-4:] if r['лига']==l)
            u=pos[l]
            records.append(dict(**base,лига=l,регулярка=len(reg),плей_офф=len(gs)-len(reg),чемпион=hist[7],
                технические=sum(int(r[8]) for r in gs),технические_регулярки=sum(int(r[8]) for r in reg),средний_итог=mean(official),разброс_итога=pstdev(official),
                без_технических_и_решающей_буллита=mean(totals) if l!=V and totals else '',минимум_команды=min(perteam),максимум_команды=max(perteam),
                **u,минуты_до22=inf['минуты_до22'],доля_минут=inf['доля_минут'],впервые_до22=inf['впервые_до22'],
                драфт=int(d[0]) if l==N else '',контроль_ИИ=sum(x['дат_с_проблемами'] for x in clubs[-84:] if x['лига']==l and not x['менеджер']),
                касса_менеджера=own['касса'] if l==own['лига'] else '',валюта=own['валюта'] if l==own['лига'] else '',
                чистый_долг=own['чистый_долг'] if l==own['лига'] else '',просрочка=own['просрочка'] if l==own['лига'] else '',
                время_с=stat['секунд'],дней_замер=stat['дней_замер'],слот_МБ=stat['слот_МБ']))
            for low,high in [(0,22),(23,29),(30,34),(35,100)]:
                group=[p for p,(i,v) in prevActive.items() if v==l and low<=int(previous[p][2])<=high]
                gone=[p for p in group if p not in pool or pool[p][4]=='retired']
                stay=set(group)-set(gone)
                change=[int(pool[p][3])-int(previous[p][3]) for p in stay]
                devel.append(dict(**base,лига=l,возраст_от=low,возраст_до=high,на_старте=len(group),остались_в_игре=len(stay),
                    выбыли=len(gone),в_той_же_лиге=sum(p in active and active[p][1]==l for p in group),
                    в_другой_лиге=sum(p in active and active[p][1]!=l for p in group),
                    не_в_заявке=sum(p not in active for p in stay),изменение_силы=avg(change),выше=sum(x>0 for x in change),
                    ниже=sum(x<0 for x in change),сыграли_в_лиге=sum(p in mins[l] for p in group),
                    играли_в_ВХЛ=sum(p in mins[V] for p in group),играли_в_МХЛ=sum(p in mins[M] for p in group)))
        for kind,buyer,seller,n,fee,sign in R('deals'):
            old=last.get(int(seller));new=last.get(int(buyer))
            where=old[2] if old else '—';to=new[2] if new else '—'
            transfers.append(dict(**base,операция=kind,откуда=where,куда=to,число=int(n)))
        last=book;previous=pool;prevActive=active
    for name in ['все','кроме главного','head','pp','pk','goalie','psych','finance']:
        dates=[r[0] for r in sorted(contacts) if name=='все' or name=='кроме главного' and r[1]!='head' or r[1]==name]
        bound={'все':10,'кроме главного':35,'head':21,'finance':90}.get(name,60)
        author.append(dict(серия=key,автор=name,писем=len(dates),интервал=sep(dates),норма=bound,нарушений=sum(j-i<bound for i,j in zip(dates,dates[1:]))))
    print(key,len(runs),team if last else '')
def group(rows,columns,measure):
    acc=Counter()
    for r in rows:acc[tuple(r[k] for k in columns)]+=r[measure]
    return [dict(zip(columns,k),**{measure:n}) for k,n in sorted(acc.items())]
for label,rows in [('HockeyOffice-RC9-Results',records),('Clubs',clubs),('Registration',control),('Youth',plays),
        ('Rosters',pyramid),('Positions',rosters),('Timing',turns),('Forfeits',tech),('World',checks),('Mail',author),
        ('Deals',group(transfers,['серия','год','операция','откуда','куда'],'число')),('Development',devel),('History',archive)]:
    tocsv(label,rows)
for l in leagues:
    z=[r for r in records if r['лига']==l]
    if z:print(l,'games',sum(r['регулярка']+r['плей_офф'] for r in z),'avg',round(avg(r['средний_итог'] for r in z),3),
               'forfeits',sum(r['технические'] for r in z),'controls',sum(r['контроль_ИИ'] for r in z))
    for k in [0,1,3,5,10]:
        u=[r for r in pyramid if r['год']==k and r['лига']==l]
        if u:print('Y',k,len(u),median(r['молодые'] for r in u),round(median(r['доля_до22_проц'] for r in u),3))
print('seasons',len(checks),'ledger',sum(r['расхождений'] for r in checks),'mail',sum(r['нарушений'] for r in author),
      'archive flags',sum(not r['сверка'] or r['регулярка']!=r['план'] or bool(r['расхождения_последних_пяти']) or bool(r['дубли']) for r in archive))
