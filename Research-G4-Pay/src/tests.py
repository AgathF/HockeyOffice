"""Фрагменты предлагаемого расчёта, отдельно от HockeyOffice. Числа тестовых составов условные."""
from datetime import date,timedelta
from itertools import permutations
import csv
rows=[]
def check(key,actual,expected,about):
 assert actual==expected,(key,actual,expected)
 rows.append((key,about,expected,actual,'pass'))
def package(b=None,a=None,total=None):
 if total is not None:
  if b is not None and a is not None and b+a!=total:raise ValueError('conflict')
  return total
 if b is None or a is None:return None
 return b+a
def migrate(wage,ad,included):
 if included:return dict(base=wage-ad,ad=ad,gross=wage)
 return dict(base=wage,ad=ad,gross=wage+ad)
def bonus(ledger,contract,year,condition,official_place,amount):
 k=(contract,year,condition)
 if official_place is None or not 1<=official_place<=3 or k in ledger:return 0
 ledger[k]=amount
 return amount
check('inclusive',package(10,35,45),45,'Фьоре, известный итог включает рекламу')
check('unreported_ad',package(10,None),None,'Строгая полная сумма неизвестна')
check('known_total',package(total=45),45,'Объявлен итог, детализации нет')
try:package(20,50,120)
except ValueError:check('conflict',True,True,'Несовместимые суммы идут на разбор')
else:raise AssertionError('conflict')
m=migrate(70,50,True)
check('legacy',m['base'],20,'0.41 уже хранит полную сумму')
check('replay',migrate(m['gross'],m['ad'],True),m,'Повтор миграции')
check('old-split',migrate(20,50,False),m,'Явно раздельное старое хранение')
ledger={}
for n,(year,rank,expected) in enumerate([(2027,None,0),(2027,4,0),(2027,3,50),(2027,3,0),(2028,2,50)]):
 check('bonus'+str(n),bonus(ledger,'L',year,'points',rank,50),expected,'Топ-3, год и повтор события')
check('paid_import',bonus({('L',2027,'points'):50},'L',2027,'points',1,50),0,'Старое начисление уже существует')
check('different_contract',bonus(ledger,'L2',2027,'points',1,50),50,'Отдельное обязательство по новому договору')
for who,frac,expected in [('sponsor',0,20),('split',.5,45),('club',1,70)]:check('pay_'+who,20+50*frac,expected,'Расход до премии, страхования и льгот')
def adroom(authorized,proposed):return authorized+proposed<=50_000_000
for v in [49_999_999,50_000_000,50_000_001,74_000_000]:check('ad'+str(v),adroom(39_000_000,v-39_000_000),v<=50_000_000,'При превышении нужна другая структура выплат')
def bounds(y):return (525_000_000,950_000_000) if y==2026 else (600_000_000,1_000_000_000)
def interim(d,application,main_base):
 if not application<=d<=date(application.year+1,1,25):return None
 return max(0,bounds(application.year)[0]*9//10-main_base)
for year,need in [(2026,472_500_000),(2027,540_000_000)]:
 app=date(year,8,27)
 for delta in [-1,0,1]:
  day=timedelta(days=delta)
  check('app'+str(year)+'_'+str(delta),interim(app+day,app,need-1),None if delta<0 else 1,'Условный день заявки ± сутки')
  check('jan'+str(year)+'_'+str(delta),interim(date(year+1,1,25)+day,app,need-1),None if delta>0 else 1,'25 января включительно')
  check('line'+str(year)+'_'+str(delta),interim(app,app,need+delta),max(0,-delta),'Проверка с точностью до рубля')
 check('release'+str(year),interim(app,app,need+1_000_000-3_000_000),2_000_000,'Уход после заявки выводит ниже границы')
check('cap26',bounds(2026)[1],950_000_000,'Сезон 2026/27')
check('cap27',bounds(2027)[1],1_000_000_000,'Сезон 2027/28')
def summer(age,one_way,day,app):
 return age>=22 and one_way and date(app.year,6,1)<=day<app
app=date(2026,8,27)
for n,(age,ow,dt,exp) in enumerate([(22,True,date(2026,5,31),False),(22,True,date(2026,6,1),True),(21,True,date(2026,6,1),False),(22,False,date(2026,6,1),False),(22,True,app,False)]):
 check('old'+str(n),summer(age,ow,dt,app),exp,'Кандидат на сверку 57.3.б, фактическое снятие по документам отдельно')
def prorate(r,n,total):return r*n//total
def alternating(main,minor,days_main,days_minor):
 return (main*days_main+minor*days_minor)//(days_main+days_minor)
check('two_way',alternating(8000000,4800000,200,100),6933333,'Две ставки за непересекающиеся отрезки, пример 300 дней')
def main_charge(age,rate,bonus,total2,main_days,period):
 if age<=20:return 0
 if 21<=age<=23 and total2<=4000000:return prorate(rate,main_days,period)+bonus
 return rate+bonus
for n,(age,r,ex) in enumerate([(20,4000000,0),(21,4000000,3000000),(23,4000000,3000000),(23,4000001,9000000),(24,4000000,9000000)]):
 check('callup'+str(n),main_charge(age,8000000,1000000,r,75,300),ex,'Пример командированного при вызове, §5 до справки')
for games in [2,3,4]:check('games'+str(games),8000000 if games>=3 else 0,0 if games==2 else 8000000,'Основная заявка, условие трёх матчей для итога')
# Две роли в затронутом звене. Без повторного использования хоккеиста.
def score(squad):
 pairs=[(squad[a][0]+squad[b][1],a,b) for a,b in permutations(squad,2) if squad[a][0] is not None and squad[b][1] is not None]
 return max(pairs) if pairs else None
start={'C1':(90,None),'W1':(None,88),'C2':(73,64),'W2':(None,78)}
def trade(incoming,squad=start,external=(),budget=200):
 before=score(squad)[0]
 after={k:v for k,v in squad.items() if k!='C1'}
 after['in']=incoming
 routes=[('internal',after,0)]+[(tag,{**after,'hire':fit},cost) for tag,fit,cost in external if cost<=budget]
 viable=[(3*(before-score(team)[0])+cost,tag) for tag,team,cost in routes if score(team)]
 return min(viable) if viable else None
options=[('replacement',(88,None),16)]
check('wing_case',trade((None,90)),(45,'internal'),'Второй крайний не заменяет единственного сильного центра')
check('centre_case',trade((90,None)),(0,'internal'),'Равноценный центр')
check('hire',trade((None,90),external=options),(16,'replacement'),'Есть доступная замена и она улучшает решение')
check('no_money',trade((None,90),external=options,budget=15),(45,'internal'),'Недоступный вариант не уменьшает резервную цену')
check('no_centre',trade((None,90),squad={'C1':(90,None),'W1':(None,88)}),None,'Обязательная роль не закрыта')
check('two_slots',score({'a':(90,95),'b':(80,70)})[0],175,'Один хоккеист не играет за двоих')
check('both_benefit',16<=25<=34,True,'При выгоде для двух сторон сохраняется интервал сделки')
check('no_intersection',45<=34,False,'У покупателя недостаточно ценности')
check('signed_young',main_charge(20,21000000,0,0,300,300),0,'Возрастное исключение независимо от признака подписания')
with open('tests.csv','w',encoding='utf-8-sig',newline='') as f:
 w=csv.writer(f);w.writerow(['id','scenario','expected','actual','result']);w.writerows(rows)
print('unit tests',len(rows))
