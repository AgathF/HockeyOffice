"""RC9 post-processing only. Use one validated terminal audit per series and the accepted Timing.csv segments."""
import csv
import datetime
from collections import Counter, defaultdict
from pathlib import Path
import sys

def rows(path):
    with path.open(encoding='utf-8-sig',newline='') as f:
        yield from csv.reader(f,delimiter=';')

def main(summary,review,audit):
    ice=defaultdict(dict)
    for r in list(rows(summary/'Timing.csv'))[1:]:
        year=2025+int(r[3])
        if year in ice[r[2]]:raise ValueError('duplicate career/year')
        seconds=Counter()
        for player,league,stage,age,gp,sec,*_ in rows(review/r[5]/r[0]/('year-%s'%year)/'ice.csv'):
            if league=='НХЛ' and stage=='1':seconds[player]+=int(sec)
        ice[r[2]][year]=seconds
    transfers=defaultdict(list)
    cases=Counter()
    for r in rows(audit):
        if r[0]=='SKA':cases[r[1]]+=1
        if r[0]!='INT':continue
        _,seed,day,player,league,age,pos,fee,wage=r
        dt=datetime.date(2026,8,1)+datetime.timedelta(days=int(day))
        year=dt.year+(dt.month>=8)
        next_season=ice[seed].get(year)
        transfers[league].append((int(age or 99),pos,None if next_season is None else next_season[player]))
    if set(cases)!=set(ice) or any(v!=1 for v in cases.values()):raise ValueError('one terminal save per seed')
    print("league | moves | age <=22 | goalies | observed | played | 300+ min | 600+ min")
    for league,moves in sorted(transfers.items()):
        observed=[s for _,_,s in moves if s is not None]
        print(league,len(moves),sum(a<=22 for a,p,s in moves),sum(p=='Вратарь' for a,p,s in moves),
              len(observed),sum(s>0 for s in observed),sum(s>=18000 for s in observed),sum(s>=36000 for s in observed))

if __name__=='__main__':
    main(*map(Path,sys.argv[1:]))
