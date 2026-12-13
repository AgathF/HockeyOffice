"""Проверка локальных ключей. Только чтение зависимостей. Запись одной таблицы в дополнение."""
from pathlib import Path
import csv, hashlib, json
from decimal import Decimal
D = Path(__file__).resolve().parent
R = D.parents[1]
G = R.parent / 'HockeyOffice-Rolling'
def table(f, delim=','):
    with f.open(encoding='utf-8-sig',newline='') as h:
        return list(csv.DictReader(h,delimiter=delim))
def rub(v):
    if v=='': return ''
    n = Decimal(v)*1000000
    assert n==int(n)
    return int(n)
def hashed():
    rows=table(R/'input-hashes.csv')
    assert sum(r['path'].endswith(r'HockeyOffice-Rolling\LeagueClubs.csv') for r in rows)==1
    for m in rows:
        path=R/m['path'].replace('\\','/')
        data=path.read_bytes()
        assert len(data)==int(m['bytes']) and hashlib.sha256(data).hexdigest()==m['sha256'],path
    return len(rows)
def run():
    assert hashed()==45
    people=json.loads((D/'evidence.json').read_text(encoding='utf-8-sig'))['rows']
    ids={p['player_id'] for p in people}
    assert len(people)==len(ids)==142
    def indexed(name,year=False):
        inp=table(G/name,';')
        scope=[r for r in inp if r['id'] in ids and (not year or r['throughYear']=='2027')]
        assert len(scope)==len({r['id'] for r in scope})==142,name
        return {r['id']:r for r in scope}
    clubs=table(G/'LeagueClubs.csv',';')
    pay=indexed('LeaguePay.csv')
    yr=indexed('SalaryYears41.csv',True)
    players=indexed('LeaguePlayers.csv')
    end=indexed('Contracts41.csv')
    cal=indexed('docs/Calibration41.csv')
    assert len(clubs)==22 and len(set(c['club'] for c in clubs))==22
    out=[]
    for p in people:
        i=p['player_id']
        a,y,c,q=pay[i],yr[i],cal[i],players[i]
        ci=a['openingClub']
        assert ci==q['club']==c['club']
        assert p['club']==c['clubName']==clubs[int(ci)]['club'],i
        assert p['name']==c['name']==q['name'] and p['position']==c['position']==q['position'],i
        assert p['old_base']==rub(a['baseMillions'])==rub(c['baseMillions']),i
        assert p['old_ad']==rub(a['commercialMillions'])==rub(c['commercialMillions']),i
        out.append(dict(player_id=i,club_id=ci,club=c['clubName'],name=q['name'],position=q['position'],
            leaguepay_rub=rub(a['baseMillions']),leaguepay_ad_rub=rub(a['commercialMillions']),
            years_through=y['throughYear'],years_rub=rub(y['baseMillions']),years_ad_rub=rub(y['commercialMillions']),
            contracts41_end=end[i]['throughYear'],leaguepay_source=a['source'],years_source=y['source'],
            contracts41_source=end[i]['source'],game_exempt_flag=a['capExemptAtSnapshot']))
    assert hashed()==45
    with (D/'inputs-142.csv').open('w',encoding='utf-8-sig',newline='') as h:
        w=csv.DictWriter(h,fieldnames=out[0])
        w.writeheader()
        w.writerows(out)
    print('142 matches. SHA-256 verified before and after for all 45 inputs.')
if __name__=='__main__': run()
