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

def archive(path):
 with zipfile.ZipFile(path) as z:return ET.fromstring(z.read('career.xml'))
root=archive('../RollingTests/decade/season.xml')
j=root.find('Accounts')[0].find('Journal')
a=pd.DataFrame([{x.tag:int(x.text) if x.tag!='Description' else x.text for x in e} for e in j])
ins='Founder Region League Events Passes DebtFlow Tickets Food Drinks Merch Parking Partners Other'.split()
outs='Operations Rent Settlement StaffCost Lodging Camp Interest Bonus Insurance Costs Salary Travel Investment'.split()
a['Net']=a[ins].sum(axis=1)-a[outs].sum(axis=1)
a['Date']=pd.Timestamp('2026-08-01')+pd.to_timedelta(a.Day,unit='D')
a['year']=a.Date.dt.year-(a.Date.dt.month<8).astype(int);a['month']=a.Date.dt.strftime('%Y-%m')
print('journal',a.year.value_counts().sort_index().to_dict(),a.Signing.abs().sum())
for field in ('year','month'):
 b=a.groupby(field)[ins+outs+['Net']].sum().reset_index()
 b['Closing']=340000000+b.Net.cumsum()
 b['Opening']=b.Closing-b.Net
 b=b[[field,'Opening','Net','Closing']+ins+outs]
 if field=='year':
  c=read('docs/Rolling/decade/clubs').query("Team=='0'").reset_index()
  print(b[['year','Net','Closing','DebtFlow','Interest','Other']].to_string(index=False))
  print('diff',list(b.Closing.astype(int)-c.CashRUB.astype(int))[:10])
  assert (b.Closing==c.CashRUB.astype(int)).all() and (b.Net==c.NetRUB.astype(int)).all()
  print('5year total',b.iloc[:5][ins+outs].sum().to_dict())
  print(b.iloc[:5][['year','Salary','Insurance','StaffCost','Founder','Partners','Tickets','Bonus']].to_string(index=False))
 else:
  print('low',b[b.Closing<0].iloc[:2,:4].to_dict('records'))
 save(b,'ska-'+field)
z=read('docs/Rolling/decade/seasons')
z=z[['Year','FloorM','MinPayrollM','MaxPayrollM','BelowFloorClubDays']].astype(int)
z['interim_threshold_mln']=z.FloorM*.9
z['official_breaches']='unknown'
z['in_first_five']=z.Year<=2030
assert z.iloc[:5].BelowFloorClubDays.sum()==310
save(z,'floor-audit')
news=root.find('News')
print(ET.tostring(news[0],encoding='unicode')[:300])
print([ET.tostring(x,encoding='unicode')[:250] for x in news if 'пересмотр окладов' in ET.tostring(x,encoding='unicode')][:2])

corr=[]
for x in news:
 msg=x.findtext('Text')
 if 'пересмотр окладов' in msg:
  dt=datetime.date(2026,8,1)+datetime.timedelta(days=int(x.findtext('Day')))
  corr.append(dict(date=dt,day=x.findtext('Day'),team=msg.split(' · ')[0],raise_mln=int(re.search(r'на (\d+) млн',msg).group(1)),game_notice=msg,source='RollingTests/decade/season.xml | News'))
save(corr,'floor-adjustments')
print('corr',len(corr))
