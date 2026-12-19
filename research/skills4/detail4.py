"""Trace controls and two explicit views for the private developer dataset."""
from model4 import *
from review4 import read

def compare_pairs(actions,links,profiles):
    units={'take':'отборов / 60 мин','blocks60':'блоков / 60 мин','hits60':'силовых приёмов / 60 мин',
           'pim60':'штрафных минут / 60 мин','conversion':'доля голов на бросок в створ','fo':'доля выигранных вбрасываний',
           'sv':'доля отражений','shut':'сухих игр на матч','goaltime':'минут на матч','speed':'км/ч',
           'near':'отражения сверх ожидания на ближний бросок','g_so':'доля отражённых буллитов'}
    pairs=[]
    for j,p in enumerate(load(L/'Pairs.csv'),1):
        for side in ('1','2'):
            target=profiles[p['id'+side]]
            opp=profiles[p['id'+('1' if side=='2' else '2')]]
            key=p['metric'+side]
            first=actions[target['rating_id'],key]
            second=actions[opp['rating_id'],key]
            common={(a['year'],a['lg']) for a in first} & {(b['year'],b['lg']) for b in second}
            def best(seq):
                return max(seq,key=lambda x:((x['year'],x['lg']) in common,x['year'] if common else 0,x['eff']))
            a,b=best(first),best(second)
            if common:
                y,lg=max(common,key=lambda t:(t[0],sum(r['eff'] for r in first+second if (r['year'],r['lg'])==t),t[1]))
                a,b=(next(x for x in seq if (x['year'],x['lg'])==(y,lg))for seq in (first,second))
            direction= -1 if key=='pim60' else 1
            r=dict(pair=j,league=p['league'],role=p['position'],task=p['purpose'+side],skill=p['skill'+side],
                   metric=key,unit=units[key],matched=int(bool(common)),supports=int(direction*(a['value']-b['value'])>0),
                   advantage=int(p['mark'+side])-int(p['opponent'+side]))
            for label,person,sample in [('pick',target,a),('peer',opp,b)]:
                for k in ('id','rating_id','name','club','overall'):r[label+'_'+k]=person[k]
                for k in ('year','lg','value','n','eff','ref'):r[label+'_'+k]=sample[k]
                r[label+'_url']=links[sample['ref']]
            pairs.append(r)
    assert len(pairs)==30
    csvout('PairFacts',pairs)
    print('Pair tasks',Counter((a['matched'],a['supports']) for a in pairs))

def audit():
    actions={(a['rating_id'],a['metric']):json.loads(a['samples'])for a in read('ActionMetrics')}
    links={r['record_id']:r['source']for r in read('Sources4')}
    trace=defaultdict(dict)
    for a in read('SkillTrace'):
        i,k=a['rating_id'],a['skill']
        assert i==rid(i) and k not in trace[i]
        assert a['game']==integer(a['raw']) and a['low']<=a['game']<=a['high']
        assert (a['grade']=='E')==(a['observed_only'] is None)==(not a['features'])
        for m in filter(None,a['features'].split(',')):
            for sample in actions[i,m]:
                assert sample['year']<=2025 and links[sample['ref']],(i,m,sample)
        trace[i][k]=a
    profiles=index(read('Profiles'))
    observed=[];changed=[];club_ids={r['id'] for r in load(L/'NhlScope.csv') if r['status'] in {'regular','bench','reserve'}}
    old_scores=index(load(PREV/'expected341.csv',';'))
    original=index(load(L/'FirstProfiles.csv'))
    control=index(load(L/'Control.csv'))
    aliases={}
    for i,p in profiles.items():
        h=trace[rid(i)]
        ks=GK if p['position']=='G' else SK
        assert list(h)==ks and all(h[k]['game']==p[k]for k in ks)
        assert aliases.setdefault(rid(i),tuple(p[k]for k in ks))==tuple(p[k]for k in ks)
        assert p['overall100']==score(p,p['position'])
        assert p['personal']==sum(a['grade']!='E'for a in h.values())
        observed.append(dict(id=i,rating_id=rid(i),league=p['league'],position=p['position'],personal=p['personal'],
                             **{k:a['observed_only'] for k,a in h.items()}))
        changed.append(dict(id=i,rating_id=rid(i),league=p['league'],position=p['position'],clubs=int(p['league']!='NHL' or i in club_ids),
            first=int(original[i]['overall100']),control=int(control[i]['overall100']),final=p['overall100'],
            changed_cells=sum(int(original[i][k])!=p[k]for k in ks),
            effect_extended=sum(int(control[i][k])!=p[k]for k in ks),
            low_personal=int(p['personal']<=3),below_current=int(int(old_scores[i]['adjusted1000'])<p['overall100']*10),
            under23=int(people[i]['birth']>'2003-08-01') if people[i].get('birth') else None))
    assert len(aliases)==len(trace)==3623 and len(observed)==3760
    csvout('ProfilesObserved',observed,['id','rating_id','league','position','personal']+SK+GK)
    csvout('RevisionAudit',changed)
    compare_pairs(actions,links,profiles)
    print('Traced',sum(map(len,trace.values())), 'skills /',len(trace),'players')
    for league in ['KHL','VHL','NHL']:
        g=[r for r in changed if r['league']==league and r['clubs']]
        print(league,len(g),'weak',sum(r['low_personal']for r in g),'growth blocked',sum(r['below_current'] for r in g),
              'u23',sum(r['below_current'] for r in g if r['under23']),'changed',sum(r['first']!=r['final']for r in g))

if __name__=='__main__':audit()
