"""Independent case checks, raw owner panels and a short review. Nothing enters training."""
from data5 import *
from history5 import seasons
from itertools import combinations
cases={x['id']:(x['category'],x['note']) for x in saved('ReviewKeys')}
checks=[tuple(x[k] for k in ('id','season','games','shots','saved','points','source')) for x in saved('ReviewSources')]
def review():
    profiles=idx(saved('Profiles51'));f=idx(saved('Potential51'));ss=seasons()
    snaps={(s['rating_id'],s['year']):s for s in saved('Snapshots')}
    ext=[dict(id=i,season=y,games=gp,shots=n,saved=sv,points=pt,source=url,stage='RS',use='review only',checked='2026-12-19') for i,y,gp,n,sv,pt,url in checks]
    dump('ExternalReview',ext)
    seen=idx(saved('Sensitivity'));urls=defaultdict(list)
    for x in saved('NewSources'):urls[x['rating_id']].append(x['source'])
    def basic(i):
        x=f[i];p=profiles[i];j=x['rating_id'];r=snaps.get((j,x['latest']),{})
        return dict(id=i,rating_id=j,name=p['name'],league=x['league'],age=x['age'],position=x['position'],observed=r.get('league'),
            seasons=x['years'],gp=x['history_gp'],last=x['games'],minutes=x['toi'],starts=x['starts'],shots=x['shots'],
            strength=x['level'],before=x['old_adjusted'],ceiling=x['adjusted'],old_room=x['old_room'],room=x['room'],mean3=x['expected3'],
            high=x['p80'],confidence=x['confidence'],code=x['reason'],reconstructed_weight=seen[i]['e_weight'],
            best=', '.join(m.labels[k] for k in p['strengths'].split('|') if k),unknown=p['missing'],
            source=x['reference'],extra=' | '.join(dict.fromkeys(urls[j]+[a['source'] for a in ext if a['id']==i])))
    cases_out=[];ages=[];series=[]
    for i,(tag,note) in cases.items():
        row=basic(i)
        for y in range(2021,2026):
            single=[]
            for (j,year,l),s in ss.items():
                if j!=row['rating_id'] or year!=y:continue
                g=row['position']=='G'
                result=(round(100*s['saves']/s['shots'],2) if s['saves']!=None and s['shots'] else None) if g else (
                    s['goals']+s['assists'] if s['goals']!=None and s['assists']!=None else None)
                single.append(l+' '+str(s['gp'])+' / '+(str(result) if result!=None else '—'))
                series.append(dict(id=i,**s,value=result,unit='sv_pct' if g else 'points'))
            row['rs'+str(y)]=' · '.join(single)
        cases_out.append(dict(**row,category=tag,reason=note))
    dump('Cases',cases_out);dump('CaseHistory',series)
    for i,x in f.items():
        if not active(x['league']):continue
        a=x['age'];d=x['old_room'];r=x['room']
        if not a:tag='Нет даты'
        elif a<23 and d<0:tag='U23'
        elif a in range(23,26) and d<-5:tag='23–25, >5'
        elif a in range(23,26) and d<0==r:tag='23–25, ноль'
        elif a>=34 and r>0:tag='34+, рост'
        else:continue
        b=basic(i);u=x['p80']-x['level']
        reason=('Нет точной даты рождения. Запас не назначен.' if not a else
            ('Атака' if x['position']=='F' else 'Защита' if x['position']=='D' else 'Вратарь')+
            f". {a} лет, {x['years']} сез. Разница верхней оценки с текущей {u:+.2f}. "+
            ('Есть раннее окно роста.' if a<23 else 'Ограничено после пика.' if a>=34 else
             'Сохраняется частичный запас.' if r else 'После поправки на возраст и выборку запас исчерпан.'))
        ages.append(dict(**b,category=tag,reason=reason))
    dump('AgeReview',ages)
    # Pairs within the same league with comparable shot exposure. Start count is used only when known.
    goal=[]
    for lg in ('KHL','VHL','NHL'):
        pool=[x for x in f.values() if x['league']==lg and x['position']=='G' and x['latest']==2025 and
              x['games'] and x['shots'] and x['shots']>=100 and snaps[x['rating_id'],2025]['league']==lg]
        for a,b in combinations(pool,2):
            if max(a['shots'],b['shots'])>1.15*min(a['shots'],b['shots']):continue
            if a['rating_id']==b['rating_id']:continue
            rec=dict(league=lg)
            for k,t in enumerate([a,b],1):
                q=snaps[t['rating_id'],2025]
                rec.update({x+str(k):t[x] for x in ['id','name','games','starts','shots','level','difficulty','reference']})
                rec['sv'+str(k)]=q['event']
                rec['usage'+str(k)]=('unknown' if t['starts']==None else 'primary' if t['starts']>=41 else 'backup' if t['starts']<=25 else 'shared')
            goal.append(rec)
    dump('GoaliePairs',goal)
    # Unequal exposure: control intensity per start, label the total volume explicitly.
    intensity=[]
    nh=[x for x in f.values() if x['league']=='NHL' and x['position']=='G' and x['latest']==2025 and
        (x['starts'] or 0)>=10 and x['shots'] and x['toi'] and snaps[x['rating_id'],2025]['league']=='NHL']
    for a in nh:
        if a['starts']<41:continue
        for b in nh:
            if b['starts']>25 or a['rating_id']==b['rating_id']:continue
            def load(q):return 60*q['shots']/(q['toi']*q['games'])
            if abs(load(a)-load(b))>1:continue
            row={}
            for label,t in [('primary',a),('backup',b)]:
                row.update({label+'_'+k:t[k] for k in ['id','name','games','starts','shots','level','difficulty','reference']})
                row[label+'_sv']=snaps[t['rating_id'],2025]['event']
                row[label+'_sa60']=pct(load(t))
            intensity.append(row)
    dump('GoalieIntensity',intensity)
    blocked=[]
    for h in (1,3):
        for test in ('ids','time','both'):
            for opened in (True,False):
                rs=[x for x in saved('HistoricalTests') if x['horizon']==h and x['test']==test and x['cap_A']==0 and (x['cap_C']>0)==opened]
                n=len(rs);wins=sum(x['gain']>=1 for x in rs)
                blocked.append(dict(horizon=h,test=test,opened=opened,starts=n,individuals=len(set(q['rating_id'] for q in rs)),
                    any_growth=sum(x['gain']>0 for x in rs),at_least_one=wins,share=pct(wins/n),median=pct(np.median([q['change'] for q in rs]))))
    dump('BlockedHistory',blocked)
    print('matched intensity',len(intensity),len(set(x['primary_id'] for x in intensity)),len(set(x['backup_id'] for x in intensity)))
    print('cases/age/goal',len(cases_out),len(ages),len(goal))
    print('matched primary/backup',sum({a['usage1'],a['usage2']}=={'primary','backup'} for a in goal))
if __name__=='__main__':review()
