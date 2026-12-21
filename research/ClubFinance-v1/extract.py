"""Optional local audit and aggregate import. No player or save data in the export."""
import csv, re, json, zipfile, hashlib, collections
from pathlib import Path
from xml.etree import ElementTree as ET
from urllib.parse import urlparse
here=Path(__file__).resolve().parent
repo=here.parents[1]
home=repo.parent
nhl=home/'Research-NHL-v3/research/nhl'
pack=nhl/'local/NHL-Opening-v3'
pay=home/'Research-G4-Pay'
old=home/'Research-PlayerSources-v3/research/sources3/outputs'
evid=home/'Research-KHL-Evidence-v1/research/khl-evidence/local'
comm=home/'Research/CommunitySources-v1'
def read(p,sep=';'):
    with open(p,encoding='utf-8-sig',newline='') as f: return list(csv.DictReader(f,delimiter=sep))
def save(name,items):
    with open(here/'inputs'/name,'w',encoding='utf-8',newline='') as f:
        out=csv.DictWriter(f,fieldnames=items[0],lineterminator='\n')
        out.writeheader();out.writerows(items)
def game():
    C=[]
    def add(cid,key,name,city,arena,seats,price,demand,media,rank,founder,region,rent,operator,parent='',limit=0,partner='',rights=2,travel=100):
        C.append(dict(club_id=cid,registry_key=int(key),office_slot=len(C),league={'K':'KHL','V':'VHL','N':'NHL'}[cid[0]],
          name=name,city=city,arena=arena,capacity=int(seats),price_rc9=price,demand_rc9=round(float(demand),4),media=media,
          rank=rank,owner_rc9=founder,region_rc9=region,rent_rc9=rent,operator_rc9=operator,link_rc9=parent,
          limit_rc9=limit,reference_rc9=partner,rights_rc9=rights,travel=travel))
    K,A,P,R=[read(repo/(x+'.csv')) for x in ('LeagueClubs','Arenas','ClubProfiles','Partners')]
    for i,(k,a,p,r) in enumerate(zip(K,A,P,R,strict=True)):
        assert i==int(a['club'])==int(p['team'])==int(r['club'])
        add(f'K{i:02}',i,k['club'],a['city'],a['arena'],a['seats'],a['ticketRub'],a['demand'],p['media'],p['targetRank'],
            p['founderMillions'],p['regionMillions'],float(p['rentThousands'])/1000,p['operatorPercent'],
            partner=r['reference'],rights=p['rights'],travel=p['airPercent'])
    V={a['id']:a for a in read(repo/'VhlClubs.csv')}
    for r in sorted(read(repo/'Regions7.csv'),key=lambda a:int(a['vhl'])):
        key=r['vhl'];v=V[key];k=int(v['khl'])
        add('V'+key,key,v['name'],r['city'],'',r['seats'],790,int(r['potential'])/100,r['potential'],18,int(r['backing'])-100,100,
            .76,20,f'K{k:02}' if k>=0 else '',v['limit'])
    for i,row in enumerate(re.findall(r'"([A-Z]{3}\|[^"\n]+)"',(repo/'NhlData82.cs').read_text('utf-8-sig'))):
        n=row.split('|')
        add('N'+n[0],201+i,n[1],n[3],n[4],n[8],125,int(n[10])/100,n[10],n[11],int(n[9])/10,0,.105,18,rights=1)
    assert len(C)==len(set(c['club_id'] for c in C))==84
    save('game.csv',C)
def previous():
    # Keep old salary experiment for comparison only. Its future-marked rows do not feed the model.
    items=[]
    for r in read(pay/'club-bridge.csv',','):
        items.append(dict(club_id=f"K{int(r['team']):02}",cash=float(r['annual_wages_rub'])/1e6,cap=float(r['game_cap_rub'])/1e6,
                          floor_base='',active=r['main'],reserve_cash='',retained_cash='',cash_proxies='',review=r['late'],scope='G4 comparison'))
    rows=read(pack/'exports/csv/ContractObligations.csv')
    cap=read(pack/'exports/csv/RegularSeasonCap.csv')
    total=collections.defaultdict(collections.Counter)
    seen=set()
    for r in rows:
        k=r['club']; assert r['as_of']=='2026-08-01' and r['nhl_id'] not in seen;seen.add(r['nhl_id'])
        if r['duty']=='external_review':
            total[k]['review']+=1; continue
        def num(key):return float(r[key] or 0)
        loan=r['duty']=='loan_scenario'
        amount=num('planning_cash_usd')
        if loan and r['one_way']=='0':
            amount=max(num('guaranteed_min_usd'),num('minor_salary_usd')+num('signing_bonus_usd'))
            if not amount:amount=85000;total[k]['proxy']+=1
        if not r['nhl_cash_usd']:total[k]['proxy']+=1
        retained=amount*num('retained_pct')/100
        if retained:
            other=r['retaining_club'];assert other!=k and len(other)==3
            total[other]['retained']+=retained
        total[k]['reserve' if loan else 'active']+=amount-retained
        total[k]['count']+=not loan
    for r in cap:
        k=r['club'];t=total[k]
        items.append(dict(club_id='N'+k,cash=round((t['active']+t['reserve']+t['retained'])/1e6,6),cap=int(r['projected_usd'])/1e6,
                  floor_base=int(r['floor_basis_usd'])/1e6,active=t['count'],reserve_cash=round(t['reserve']/1e6,6),retained_cash=round(t['retained']/1e6,6),
                  cash_proxies=t['proxy'],review=t['review'],scope='NHL Opening v3 projection'))
    assert len(items)==54
    save('prior_pay.csv',items)
def audit():
    manifest=[];links=collections.defaultdict(set)
    def auditfile(p,reason):
        raw=p.read_bytes()
        label=p.relative_to(repo).as_posix() if p.is_relative_to(repo) else p.relative_to(home).as_posix()
        typ=p.suffix; desc=''
        if typ=='.xlsx':
            with zipfile.ZipFile(p) as z:
                s=ET.fromstring(z.read('xl/workbook.xml')).findall('.//{*}sheet')
                desc=' | '.join(k.get('name') for k in s if re.search('cap|fund|pay|salary|клуб|арен|источ|реестр|зарп|club|source|contract',k.get('name'),re.I)) or f'{len(s)} листов'
        elif typ=='.parquet':
            assert raw[:4]==raw[-4:]==b'PAR1';desc='PAR1'
        else:
            body=raw.decode('utf-8-sig')
            desc=str(len(body.splitlines()))
            if typ=='.json':
                obj=json.loads(body);desc=str(list(obj)[:6])[:150] if isinstance(obj,dict) else str(len(obj))
            for u in re.findall(r'https?://[^\s\)\]\"|<>;,]+',body):
                try:d=urlparse(u).hostname
                except ValueError: continue
                if d and '.' in d and 'chatgpt.' not in d and d not in ('localhost','127.0.0.1'):
                    links[d,label].add(u)
        manifest.append(dict(file=label,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest(),detail=desc,use=reason))
    for pat in ['Arenas.csv','Partners.csv','ClubProfiles.csv','Regions7.csv','LeagueClubs.csv','VhlClubs.csv','LeaguePay.csv',
       'LeaguePlayers.csv','VhlAudit.csv','SalaryYears41.csv','Contracts41.csv','KHL_2026-08-01_research.json','docs/pay-research.csv',
       'docs/G*Research.md','docs/RC*-Sources.md','docs/RC*-Finance.md','docs/NhlFinance82.md','docs/Economy-0.30.md',
       'G6.md','Commerce6.cs','Sponsors6.cs','FinanceG41.cs','HockeyOffice/Career.cs','NhlData82.cs','ClubMoney86.cs','NhlWorld82.cs','LeagueRegistry7.cs']:
        for p in repo.glob(pat):auditfile(p,'RC9 • структура и сравнение')
    for p in [pay/'sources.csv',pay/'salaries.csv',pay/'club-bridge.csv',pay/'coverage.csv',pay/'G4-Pay.md',nhl/'sources.csv',
              nhl/'clubs/owners.csv',nhl/'clubs/attendance.csv',nhl/'clubs/arenas.csv',pack/'exports/NHL-Opening-v3.xlsx',
              old/'HockeyOffice-Registry-v3.csv',old/'HockeyOffice-PlayerSources-v3.xlsx',evid/'tables/Sources.jsonl',evid/'parquet/Sources.parquet',
              comm/'HockeyOffice-CommunitySources-v1.csv',comm/'HockeyOffice-CommunitySources-v1.xlsx',
              home/'Research-VHL-Opening-v2/research/vhl-opening-v2/summary.json']:
        auditfile(p,'Аудит ранее собранных данных')
    for name in ['RegularSeasonCap','ContractObligations']:
        for p in [pack/f'exports/csv/{name}.csv',pack/f'game_ready_v3/{name}.parquet']:auditfile(p,'NHL • расчёт плановых обязательств')
    save('inventory.csv',manifest)
    save('prior_links.csv',[dict(domain=d,registry=r,unique_urls=len(v)) for (d,r),v in sorted(links.items())])
if __name__=='__main__':game();previous();audit()
