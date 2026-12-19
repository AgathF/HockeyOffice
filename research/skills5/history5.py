"""As-of reconstruction. No roster or v4 opening grades are used in a historical fold."""
from data5 import *
import model as oldModel, build as oldBuild, potential as prior
from itertools import groupby
lgmap={'КХЛ':'KHL','ВХЛ':'VHL','НХЛ':'NHL','МХЛ':'MHL','АХЛ':'AHL'}
top=('KHL','VHL','NHL')
class MeanDraw:
    def gauss(self,*a):return 0.
def seasons():
    st=defaultdict(list)
    for x in table('History'):
        if x['stage']!='Регулярка' or x['partial']=='1' or not int(x['gp'] or 0):continue
        lg=lgmap.get(x['league'],x['league'])
        st[x['rating_id'],int(x['season']),lg].append(x)
    out={}
    for (i,y,lg),xs in st.items():
        def total(k):
            if all(x[k] for x in xs):return sum(int(x[k]) for x in xs)
            if 'stage_'+k in xs[0]:
                v={int(x['stage_'+k]) for x in xs if x['stage_'+k]}
                if len(v)==1:return v.pop()
        out[i,y,lg]=dict(season=y,observedLeague=lg,**{k:total(k) for k in ('gp','seconds','starts','shots','saves','assists','goals','plusMinus')},
             source=' | '.join(sorted(set(x['source'] for x in xs))))
    return out

def snapshots():
    hist=seasons()
    by=defaultdict(list)
    for (i,y,lg),x in hist.items():by[i].append(x)
    facts={}
    # Do not reuse normalized z-scores or reference populations from the full sample.
    for a in jl(V/'FeatureSamples.jsonl'):
        i,y,l,k=(a[f] for f in ('rating_id','year','lg','metric'))
        if (i,y,l) not in hist or k.startswith(('dev_','expert_','combine_','map_')) or k in ('mass','build','captain'):continue
        facts[i,y,l,k]=(a['value'],a['n'])
    # Restore history-only seasons and missing ice-time denominators from the archive.
    for (i,y,l),s in hist.items():
        if l not in top or y<2016:continue
        t=s['seconds'];gp=s['gp'];g=m.people[i]['position']=='G'
        def add(k,x,n):facts.setdefault((i,y,l,k),(x,n))
        if t:
            add('goaltime' if g else 'ice',t/60/gp,gp)
            if not g:
                for k,raw in [('g','goals'),('a','assists'),('sog','shots'),('differential','plusMinus')]:
                    if s[raw]!=None:add(k,3600*s[raw]/t,t/60)
        if g and s['shots'] and s['saves']!=None:add('sv',s['saves']/s['shots'],s['shots'])
    raw=[(i,y,l,k,x,n,'season',False,1.) for (i,y,l,k),(x,n) in facts.items() if n>0]
    rows=[]
    for year in range(2020,2026):
        group={};legacy=defaultdict(lambda:defaultdict(dict));norms=[]
        sample=[a for a in raw if year-4<=a[1]<=year]
        metrics=m.aggregate(sample,year,held)
        for i,y,l,k,x,n,*_ in sample:
            if k in oldModel.REF:legacy[i][l,y][k]=(x,n)
        for i,z in legacy.items():
            if i not in held:
                norms.extend(((l,m.people[i]['position'],2025+y-year),v) for (l,y),v in z.items())
        norm=oldModel.standards(norms)
        for i in keys:
            a=age(i,year+1)
            if not a or i in m.Q:continue
            ss=[x for x in by[i] if year-4<=x['season']<=year]
            now=[x for x in ss if x['season']==year and x['observedLeague'] in top]
            if not now:continue
            c=max(now,key=lambda x:(x['seconds'] or x['gp']*720,x['gp'],x['observedLeague']))
            lg=c['observedLeague'];pos=m.people[i]['position'];g=pos=='G'
            p=dict(id=i,position=pos,birth=str(2026-a),league=lg)
            f=metrics[i]
            translated=[dict(x,season=2025+x['season']-year) for x in ss]
            # Avoid current registration fields even for players who switched leagues.
            orig=m.people[i]
            try:
                m.people[i]=p
                v4=m.estimate(i,f,translated,MeanDraw())[0]
            finally:m.people[i]=orig
            rec=[(l,2025+y-year,v,'season') for (l,y),v in legacy[i].items()]
            sg=oldModel.signals(p,rec,norm)
            marks={k:v for k,v,*_ in oldModel.rate(p,sg)}
            role=sum(marks[k]*w for k,w in oldModel.ROLES[pos][1].items())/100
            v3=oldBuild.current(p,{pos:round(role,2)},sg)['overall']
            previous=hist.get((i,year-1,lg),{})
            ceiling=prior.baseline(p,v3,0,c,previous)['original']
            def z(k):return f[k][0]*f[k][1] if k in f else 0
            gp=c['gp'];t=c['seconds'];shots=c['shots']
            quality=['gsax60','g_danger','sv','rebound'] if g else ['sog','take','a','blocks60','differential']
            # Standalone outcomes in natural units, not simulated attributes.
            event=None
            if g and shots and c['saves']!=None:event=100*c['saves']/shots
            if not g and t and shots!=None:event=shots*3600/t
            level=v4['overall100']/100
            rows.append(dict(rating_id=i,year=year,league=lg,position=pos,age=a,age_group=band(a),held=i in held,
                    level=level,v3=v3,cap=ceiling,games=gp,minutes=round(t/60/gp,4) if t else None,shots=shots,
                    starts=c['starts'],event=pct(event) if event!=None else None,event_unit='save_pct' if g else 'shots60',
                    opportunity=pct(z('goaltime' if g else 'ice')),action=pct(sum(z(k) for k in quality)/len(quality)),
                    difficulty=pct(z('g_danger')+z('gsax60')) if g and ('g_danger' in f or 'gsax60' in f) else None,
                    sample=sum(x['gp'] for x in ss),seasons=len(set(x['season'] for x in ss)),
                    junior=sum(x['gp'] for x in ss if x['observedLeague'] not in top),
                    main_gp=sum(x['gp'] for x in ss if x['observedLeague'] in top),
                    starts_known=c['starts']!=None,source=c['source']))
        print('as of',year+1,len(rows),flush=True)
    order={(x['rating_id'],x['year']):x for x in rows}
    for x in rows:
        prev=order.get((x['rating_id'],x['year']-1))
        x['trend']=round(x['level']-prev['level'],3) if prev else None
        x['move']=prev['league']+'>'+x['league'] if prev else None
        x['load_change']=pct(x['opportunity']-prev['opportunity']) if prev and prev['league']==x['league'] else None
    dump('Snapshots',rows)
    missing=[]
    for x in rows:
        if x['year']>=2025:continue
        i=x['rating_id'];y=x['year']+1
        if (i,y) in order:continue
        leagues=sorted(set(a['observedLeague'] for a in by[i] if a['season']==y))
        missing.append(dict(rating_id=i,season=y,previous=x['league'],position=x['position'],age=x['age'],
                 outcome='other_league' if leagues else 'gap' if any(a['season']>y for a in by[i]) else 'unobserved_exit',league='|'.join(leagues)))
    dump('MissingSeasons',missing)
if __name__=='__main__': snapshots()
