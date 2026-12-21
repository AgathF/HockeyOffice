"""Reconcile local, synthetic RC9 test ledgers to mid9e. Export only club aggregates."""
import argparse
from bisect import bisect_left
from collections import Counter, defaultdict
import csv
from datetime import date, timedelta
from decimal import Decimal
from pathlib import Path
import re
from zipfile import ZipFile

NHL = 'ANA BOS BUF CAR CBJ CGY CHI COL DAL DET EDM FLA LAK MIN MTL NJD NSH NYI NYR OTT PHI PIT SEA SJS STL TBL TOR UTA VAN VGK WPG WSH'.split()
START = date(2026, 8, 1)
END = [(date(2026 + i, 8, 1) - START).days for i in range(1, 11)]
IN = 'Founder Region League Tickets Passes Events Food Drinks Merch Parking Partners'.split()
OUT = 'Costs Salary Travel Investment Operations Rent Settlement StaffCost Lodging Camp Interest Bonus Insurance'.split()
DETAIL = 'Rescue73 StockPaid Handling Penalty FoodCost DrinkCost'.split()
EXTRA = 'Other DebtFlow Due73 tenant_revenue event_costs match_costs upkeep board_ads'.split()
FIELDS = IN + OUT + DETAIL + EXTRA
# Restrict the scanner to numerical fields of the RC9 ClubEntry format.
numbers = re.compile(rb'<([A-Za-z0-9]+)>(-?[1-9]\d*)<')
detail = re.compile(rb' (StockPaid|Handling|Penalty|FoodCost|DrinkCost|Lost)="([1-9]\d*)"')
def ledgers(path):
    """Stream just <Accounts>, keep at most a club plus a small read buffer."""
    with ZipFile(path) as z, z.open("career.xml") as s:
        buf, started, n = b'', False, 0
        while n < 84:
            chunk = s.read(4 << 20)
            if not chunk:
                raise ValueError(f"{path}: missing accounts")
            buf += chunk
            if not started:
                if b'<Accounts>' not in buf:
                    buf = buf[-10:]
                    continue
                buf = buf.split(b'<Accounts>', 1)[1]
                started = True
            while b'</ClubAccount>' in buf:
                block, buf = buf.split(b'</ClubAccount>', 1)
                assert block.startswith(b'<ClubAccount>')
                yield n, block
                n += 1
        assert buf.startswith(b'</Accounts>')

def read(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=';'))

def write(path, rows):
    with path.open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=rows[0], lineterminator='\n')
        w.writeheader()
        w.writerows(rows)

def club_id(i):
    return f'K{i:02}' if i < 22 else f'V{i+55}' if i < 52 else 'N'+NHL[i-52]

def field(raw, k):
    return raw.split(b'<'+k+b'>',1)[1].split(b'</',1)[0].decode('utf-8')

def entries(block):
    j=block.partition(b'<Journal>')[2].partition(b'</Journal>')[0]
    return j.split(b'<ClubEntry>')[1:]

def flow(x):
    return sum(x[k] for k in IN) - sum(x[k] for k in OUT) + x['Other'] + x['DebtFlow']

def parse(block, initial):
    rows = entries(block)
    assert rows[:len(initial)]==initial
    annual, daily = defaultdict(Counter), defaultdict(Counter)
    for row in rows[len(initial):]:
        raw = dict(numbers.findall(row))
        raw.update(detail.findall(row))
        day=int(raw.pop(b'Day',0))
        c=Counter({k.decode('ascii'):int(v) for k,v in raw.items()})
        c['games']=int(c['Capacity']>0)
        if not c['games']: c['Price']=0
        if c['games']:
            c['match_costs']=c['Costs']
            c['board_ads']=c['Partners']
        if c['Events']:
            c['event_costs']=c['Costs']
            if 'Аренда • Шанхайские Драконы'.encode() in row:
                c['tenant_revenue']=c['Events']
        if c['Costs'] and 'Аппарат клуба и инфраструктура'.encode() in row:
            c['upkeep']=c['Costs']
        c['payouts']=int(c['Salary']>0)
        c['other_in']=max(c['Other'],0)
        c['other_out']=max(-c['Other'],0)
        c['cash_in']=sum(c[k] for k in IN)+c['other_in']
        c['expense_due']=sum(c[k] for k in OUT)+c['other_out']-c['Salary']+c['Due73']
        c['net']=c['cash_in']-c['expense_due']+c['Due73']-c['Salary']+c['DebtFlow']
        c['delta']=c['Due73']-c['Salary']
        annual[bisect_left(END,day)+1].update(c)
        daily[day].update({k:c[k] for k in ('net','delta','cash_in','expense_due','Founder','League','Due73','Salary')})
    return annual, daily

def compute(root, monthly):
    book=read(root/'mid9e'/'Clubs.csv')
    rows=defaultdict(list)
    for r in book: rows[r['серия']].append(r)
    assert len(book)==4536 and len(rows)==9
    for run, group in sorted(rows.items()):
        n=max(int(r['год']) for r in group)
        year=2025+n
        segment=next(r['сегмент'] for r in group if int(r['год'])==n)
        slot=root/segment/run/f'year-{year}.xml'
        print(run,n,segment,flush=True)
        with (root/'review'/'runA'/run/'opening'/'club.csv').open(encoding='utf-8-sig') as f:
            names={int(r[0]):r[1] for r in csv.reader(f,delimiter=';')}
        summary={(r['клуб'],int(r['год'])):r for r in group}
        assert len(names)==84 and len(summary)==84*n
        opening=dict(ledgers(root/'runA'/run/'opening.xml'))
        for i, block in ledgers(slot):
            cid=club_id(i)
            unit=10 if i>=52 else 1
            base=opening[i]
            first=base.partition(b'<Retail6 ')[2].partition(b'>')[0]
            flags={k:int(k.encode()+b'="true"' in first) for k in ('DelegateDeals','AutoStock','DelegatePrices')}
            flags['start_deals']=base.count(b'<Deal ')
            flags['start_agreement']=int(field(base,b'Agreement'))
            agg, daily=parse(block,entries(base))
            assert all(1<=y<=n for y in agg)
            for y in range(1,n+1):
                r=summary[names[i],y]
                def money(key):
                    v=Decimal(r[key].replace(',','.'))*unit
                    assert v==int(v)
                    return int(v)
                a=agg[y]
                for k,v in [('журнал',flow(a)),('наступило_к_оплате',a['Due73']),
                        ('зарплаты_выплачено',a['Salary']),('помощь',a['Rescue73']),
                        ('поддержка',sum(a[k] for k in ['Founder','Region','League','Partners'])),
                        ('арена',sum(a[k] for k in ['Tickets','Food','Drinks','Merch','Parking']))]:
                    assert money(k)==v,(run,cid,y,k,money(k),v,money(k)-v)
                assert a['net']==money('касса')-money('начало')==flow(a)
                assert int(r['расхождения'])==0 and a['delta']==money('изменение_просрочки')
                cash=money('начало')
                late=money('просрочка')-a['delta']
                days_late=days_red=high=0
                first_late=''
                last=0
                first=END[y-2]+1 if y>1 else 0
                def m(v):return round(v/(unit*1e6),7)
                for d in range(first,END[y-1]+1):
                    mo=min(12,1+((START+timedelta(days=d)).year-2025-y)*12+(START+timedelta(days=d)).month-8)
                    if mo!=last:
                        totals=Counter()
                        start_cash,start_due=cash,late
                        last=mo
                    if d in daily:
                        cash+=daily[d]['net']
                        late+=daily[d]['delta']
                        totals.update(daily[d])
                    assert late>=0
                    if late>0:
                        if not first_late:first_late=(START+timedelta(days=d)).isoformat()
                        days_late+=1
                    if cash<0: days_red+=1
                    high=max(high,late)
                    dt=START+timedelta(days=d)
                    if (cid=='K00' or cid in ('NWPG','NUTA','V99') or r['менеджер']=='1') and (
                           d==END[y-1] or ((dt+timedelta(days=1)).day==1 and d<END[y-1]-1)):
                        monthly.append(dict(club_id=cid,run=run,season=f'{2025+y}/{(26+y):02}',
                            month=(mo+6)%12+1,currency=r['валюта'],opening=m(start_cash),
                            start_arrears=m(start_due),**{k:m(totals[k]) for k in
                            ('cash_in','expense_due','Founder','League','Due73','Salary')},
                            closing=m(cash),arrears=m(late)))
                assert cash==money('касса') and late==money('просрочка')
                yield dict(club_id=cid,club=names[i],league={'КХЛ':'KHL','ВХЛ':'VHL','НХЛ':'NHL'}[r['лига']],
                    currency=r['валюта'],mode='desk' if r['менеджер']=='1' else 'ai',run=run,
                    season=f'{2025+y}/{(26+y):02}',**flags,
                    opening=m(money('начало')),closing=m(cash),arrears=m(late),
                    flow_due=m(a['net']-a['delta']),cash_in=m(a['cash_in']),expense_due=m(a['expense_due']),
                    **{k:m(a[k]) for k in FIELDS+['other_in','other_out']},
                    commercial_net=m(a['Partners']-a['Penalty']+a['Merch']-a['StockPaid']-a['Handling']),
                    home_games=a['games'],crowd_avg=round(a['Crowd']/a['games'],3) if a['games'] else None,
                    offer_price=round(a['Price']/a['games']/unit,2) if a['games'] else None,
                    lost_items=a['Lost'],first_late=first_late,days_late=days_late,days_red=days_red,
                    max_late=m(high),positive_wage_entries=a['payouts'])

def aggregate(rows):
    groups=defaultdict(list)
    for r in rows:
        groups[r['club_id'],r['league'],r['mode']].append(r)
    for key, group in sorted(groups.items()):
        d={k:group[0][k] for k in ['club_id','club','league','currency','mode']}
        d.update(seasons=len(group),overdue_seasons=sum(r['arrears']>0 for r in group),
            peak_arrears=max(r['arrears'] for r in group),any_overdue_seasons=sum(r['days_late']>0 for r in group),
            peak_inyear=max(r['max_late'] for r in group),negative_close=sum(r['closing']<0 for r in group))
        for col in list(group[0])[list(group[0]).index('opening'):]:
            if col in ['first_late','max_late']: continue
            vals=[r[col] for r in group if r[col] is not None]
            d[col]=round(sum(vals)/len(vals),7) if vals else None
        yield d

def verify_public(folder):
    """Run on a fresh checkout. No save files or RC9 binaries required."""
    def public(kind):
        with (folder/f'rc9_{kind}.csv').open(encoding='utf-8-sig',newline='') as f:
            return list(csv.DictReader(f))
    clubs=public('clubs')
    ska=public('ska')
    months=public('months')
    assert len({r['club_id'] for r in clubs})==84 and sum(int(r['seasons']) for r in clubs)==4536
    counts=defaultdict(Counter)
    for r in clubs:
        counts[r['league']].update({k:int(r[k]) for k in ('seasons','any_overdue_seasons','overdue_seasons')})
        assert abs(Decimal(r['cash_in'])-Decimal(r['expense_due'])-Decimal(r['flow_due']))<=Decimal('0.0000002')
    assert {k:tuple(v.values()) for k,v in counts.items()}=={
        'KHL':(1213,301,69),'VHL':(1595,1,0),'NHL':(1728,225,139)}
    by_year=defaultdict(list)
    def key(r):return r['club_id'],r['run'],r['season']
    for r in months:
        by_year[key(r)].append(r)
        delta=Decimal(r['arrears'])-Decimal(r['start_arrears'])
        assert Decimal(r['Due73'])-Decimal(r['Salary'])==delta
        assert Decimal(r['opening'])+Decimal(r['cash_in'])-Decimal(r['expense_due'])+delta==Decimal(r['closing'])
    assert len(by_year)==264
    for values in by_year.values():
        assert [int(r['month']) for r in values]==[8,9,10,11,12,1,2,3,4,5,6,7]
        for u,v in zip(values,values[1:]):
            assert u['closing']==v['opening'] and u['arrears']==v['start_arrears']
    for r in ska+public('desk'):
        values=by_year[key(r)]
        for col in ('cash_in','expense_due','Due73','Salary','Founder','League'):
            assert sum(Decimal(q[col]) for q in values)==Decimal(r[col])
        assert values[-1]['arrears']==r['arrears'] and values[-1]['closing']==r['closing']
    for mode,n in [('desk',5),('ai',40)]:
        group=[r for r in ska if r['season']<'2031' and r['mode']==mode]
        assert len(group)==n
        print('SKA',mode,n,{k:round(sum(float(r[k]) for r in group)/n,3)
              for k in ['cash_in','expense_due','flow_due','commercial_net']})
    print('Public RC9 aggregates OK')

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--root',type=Path,default=Path(r'F:\KHL\Work-042-RC9-Integration\artifacts'))
    p.add_argument('--out',type=Path,default=Path(__file__).parent/'inputs')
    p.add_argument('--check',action='store_true',help='Check public aggregate CSVs without original RC9 slots')
    args=p.parse_args()
    if args.check:
        verify_public(args.out)
        raise SystemExit(0)
    monthly=[]
    rows=list(compute(args.root,monthly))
    assert len(rows)==4536
    assert len(monthly)==(4*54+48)*12
    args.out.mkdir(exist_ok=True,parents=True)
    write(args.out/'rc9_clubs.csv',list(aggregate(rows)))
    write(args.out/'rc9_ska.csv',[r for r in rows if r['club_id']=='K00'])
    write(args.out/'rc9_desk.csv',[r for r in rows if r['mode']=='desk' and r['club_id']!='K00'])
    write(args.out/'rc9_months.csv',monthly)
    print('Reconciled',len(rows))
    verify_public(args.out)
