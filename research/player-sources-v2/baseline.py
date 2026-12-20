from core import *
def main():
    allp=list(read('Profiles51',v5))
    p=profiles()
    assert len({x['id'] for x in allp})==len(allp)==3760
    assert len(p)==2428 and Counter(x['league'] for x in p.values())=={'KHL':554,'VHL':878,'NHL':996}
    aliases=defaultdict(list)
    for r in allp:aliases[r['rating_id']].append(r['id'])
    save('Identities',(dict(id=x['id'],rating_id=x['rating_id'],league=x['league'],name=x['name'],status=x['status'],in_sample=int(x['id']==p.get(x['rating_id'],{}).get('id')),aliases='|'.join(aliases[x['rating_id']])) for x in allp))
    by={}
    for i,x in enumerate(read('Evidence',v5),1):
        key=x['rating_id'],x['skill']
        if key in by:
            assert all(x[k]==by[key][k] for k in ('v51','grade51','features','ref','extra'))
        if key not in by or x['id']==p.get(key[0],{}).get('id'):by[key]=dict(x,row=i)
    assert len(by)==98148
    prior={x['rating_id']:x for t in ['Registry554','OtherLeagues'] for x in evidence(t)}
    assert set(p)==set(prior)
    cells=[]
    for (rid,skill),x in by.items():
        if rid not in p:continue
        r=p[rid]
        assert int(r[skill])==x['v51'] and x['id']==r['id']
        assert (skill in r['missing'].split('|'))==(x['grade51']=='E')
        cells.append(dict(league=r['league'],rating_id=rid,id=r['id'],skill=skill,label=x['label'],grade=x['grade51'],features=x['features'],extra=x['extra'],ref=x['ref'],row=x['row']))
    assert len(cells)==2428*28-(56+98+99)*8
    save('Baseline',cells)
    result=[]
    for lg in ['KHL','VHL','NHL']:
        for s in sorted({x['skill'] for x in cells}):
            z=[x for x in cells if x['skill']==s and x['league']==lg]
            counts=Counter(x['grade'] for x in z)
            if s=='speed':assert counts['A']==dict(KHL=73,VHL=11,NHL=875)[lg]
            result.append(dict(league=lg,skill=s,label=z[0]['label'],profiles=len(z),**{k:counts[k] for k in 'ABCDE'}))
            if s in ['speed','g_stick','g_behind_net']:print(result[-1])
    save('BaseCoverage',result)
    save('Start',(dict(**{k:r[k] for k in ['id','rating_id','name','league','club','position','status','gp25','toi25','missing']},aliases='|'.join(aliases[rid]),**{k:prior[rid][k] for k in ['speed','g_stick','g_behind_net','speed_window','latest_peak','peak_period','peak_url','stick_pass_windows','clubs25']}) for rid,r in p.items()))
    print('All / unique / club / club unique / with aliases',len(allp),len(aliases),len(p),len(set(p)),sum(len(aliases[k])>1 for k in p))
if __name__=='__main__':main()
