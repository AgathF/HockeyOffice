"""Descriptive checks. Never used as inputs to a rating or predictive model."""
from collections import Counter, defaultdict
def describe(readcsv,js,write,root,out,people,allshots):
    hist=[]
    for i,x in enumerate(readcsv(root/'Research-PlayerSkills-v4/research/skills4/local/History.csv'),2):
        if x['rating_id'] not in people or x['partial']!='0' or int(x['season'])>2025:continue
        if x['feed']=='RuSchool':continue # Updated separately, participation can differ from a lineup.
        f={k:int(x[k]) if x[k] else None for k in ('gp','seconds','shots','saves','against')}
        n=f['shots']
        if n and f['saves']!=None and f['against']!=None:
            assert n==f['saves']+f['against']
        hist.append(dict(rating_id=x['rating_id'],league=x['league'],season=int(x['season']),stage=x['stage'],
            club=x['team'] or None,stint=int(x['stint']),feed=x['feed'],**f,source=x['source'],history_row=i))
    write('history',hist)
    print('Historic league coverage (no external ID check)',
          [(a,b,len({r['rating_id'] for r in hist if r['league']=='НХЛ' and a<=r['season']<=b}))
            for a,b in [(2007,2018),(2014,2014)]])
    print('Observed histories including junior tournaments',len(set(r['rating_id'] for r in hist) | set(x['rating_id'] for x in js('development',out))))
    cases=[]
    for p in js('GoalieProposals'):
        if not p['delta']:continue
        rid=p['rating_id']
        for stage in ('REG','PO'):
            q=[x for x in allshots if x['stage']==stage and x['eligible'] and x['rating_id']==rid]
            others=[x for x in allshots if x['stage']==stage and x['eligible'] and x['rating_id']!=rid]
            teams={x['club'] for x in q}
            team=[x for x in others if x['club'] in teams]
            def group(x):return x['zone'],x['type'],x['repeat_in']
            # Raw stratum counts only, weighted to observed shot mix for the retrospective check.
            den=Counter(group(x) for x in others)
            num=Counter(group(x) for x in others if x['freeze'])
            z=[x for x in q if den[group(x)]>=20]
            cases.append(dict(rating_id=rid,stage=stage,season=2025,source_id='PS-N7',eligible=len(q),
                stops=sum(x['freeze'] for x in q) if q else None,
                club_other_n=len(team) if q else None,club_other_stops=sum(x['freeze'] for x in team) if team else None,
                comparable_n=len(z),comparable_stops=sum(x['freeze'] for x in z) if z else None,
                other_rate_percent=round(100*sum(num[group(x)]/den[group(x)] for x in z)/len(z),3) if z else None))
    write('checks',cases)
    print(cases)
