"""Independent dated price comparisons. No path from this module into the estimator."""
from data5 import *
from price4 import cost
def audit():
    g4=ROOT/'Research-G4-Pay'
    salaries=idx(read(g4/'salaries.csv'),'player_id')
    contracts=idx(read(g4/'contracts.csv'),'player_id')
    aliases=list(read(g4/'id-map.csv'));refs=list(read(g4/'sources.csv'))
    nh=ROOT/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/exports/csv'
    def nhl(n):
        with open(nh/(n+'.csv'),encoding='utf-8-sig',newline='') as f:
            return {'nhl'+x['nhl_id']:x for x in csv.DictReader(f,delimiter=';') if x['season']=='20262027' and x.get('field','cap_hit_usd')=='cap_hit_usd'}
    ctr,year,rev=map(nhl,['Contracts','ContractYears','ContractAudit'])
    assert len(ctr)==len(year)==1304 and aliases and refs
    price=idx(table('PriceEvidence'));final=idx(saved('Potential51'))
    for a in saved('MoneySources'):
        i=a['id'];p=price[i];s=salaries[i];c=contracts[i]
        assert s['name']==p['name']==c['name'] and s['currency']=='RUB' and int(s['base_rub'])==a['value']
        assert not p['value'] and p['league']=='KHL' and a['date_claim']<'2026-08-01'
        p.update(value=str(a['value']),source=a['source'],date_claim=a['date_claim'],status='media',reason='dated corroboration',end_year=str(a['end_year']))
    nums=Counter()
    for i,p in price.items():
        if not p['value']:continue
        nums[p['league']]+=1
        if p['league']=='NHL':
            if ctr[i]['cap_hit_usd']:
                assert int(ctr[i]['cap_hit_usd'])==int(year[i]['cap_hit_usd'])==int(p['value'])
            else:
                assert p['confirmed']=='1' and not year[i]['cap_hit_usd'] and p['status']=='club'
            if i in rev:assert int(rev[i]['selected'])==int(p['value'])
    out=[];counts=Counter()
    for x in table('PricePairs'):
        a,b=[price[x[k]] for k in ('first','second')]
        i,j=a['id'],b['id']
        assert a['currency']==b['currency'] and a['metric']==b['metric'] and a['league']==b['league']
        q=cost(a,b);lg=x['league'];counts[lg,q]+=1
        if q=='missing':continue
        gap=final[i]['overall']-final[j]['overall']
        row=dict(league=lg,position=x['position'],first=i,second=j,name1=a['name'],name2=b['name'],
                 metric=a['metric'],currency=a['currency'],previous=x['money'],money=q,gap=gap,v4_gap=int(x['after_gap']),
                 signal=x['signal'],signal1=val(x['signal1']),signal2=val(x['signal2']),margin=int(x['sum_margin']),
                 inversion=gap<0,review=gap<=-3,robust=gap<-int(x['sum_margin']),role_warning=x['role_warning']=='1')
        for n,r in enumerate([a,b],1):
            row['amount'+str(n)]=int(r['value'])
            for k in ('age','role','draws_per_game','regular_gp','playoff_gp','end_year','kind','rights','medical_hold','one_way','age_at_signing','date_claim','source','contract_date','contract_url','status','votes_url','playoff_source'):
                row[k+str(n)]=r[k] or None
        out.append(row)
    summary=[]
    for lg in ('KHL','VHL','NHL'):
        r=[x for x in out if x['league']==lg and x['money']=='agrees']
        summary.append(dict(league=lg,amounts=nums[lg],sports=sum(n for (l,k),n in counts.items() if l==lg),
            both=sum(x['league']==lg for x in out),old=sum(x['league']==lg and x['previous']=='agrees' for x in out),
            now=len(r),opposite=counts[lg,'opposite'],inversions=sum(x['inversion'] for x in r),
            review=sum(x['review'] for x in r),robust=sum(x['robust'] for x in r)))
        print(summary[-1],[(a['name1'],a['name2'],a['gap']) for a in r if a['review']])
    dump('PriceSummary',summary);dump('PriceCheck',out)
    dump('PriceFacts',(x for x in price.values() if x['value']))
    print('G4 aliases/registry',len(aliases),len(refs),'NHL audited cap fields',len(rev))
if __name__=='__main__':audit()
