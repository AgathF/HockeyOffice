from core import *
def verify():
    p=idx(read('Profiles6',T));ratings=idx(read('Ratings6',T));r0=idx(read('Profiles51'));comp=idx(read('ProfileComparison'))
    assert p.keys()==r0.keys()==ratings.keys() and len(p)==2428
    assert sum(x['specialist'] for x in p.values())==702
    assert sum(x['usage']=='lower' and x['position']!='G' for x in p.values())==576
    skills=defaultdict(list);roles=defaultdict(list);seen=set();g=idx(read('SkillGuide'),'skill')
    for s in read('Skills6',T):
        r=s['rating_id'];k=s['skill'];assert key(s) not in seen;seen.add(key(s))
        assert s['v6']==ratings[r][k] and s['v6']==rnd(s['raw6']) and s['reduced']==rnd(s['raw_reduced'])
        assert not s['delta'] or (s['source_id'] and s['url'] and s['denominator'] and s['note'] and abs(s['delta'])==1)
        skills[r].append(s)
    for x in read('Roles6',T):
        r=x['rating_id']
        if x['role']==p[r]['position']:
            assert x['score100']==p[r]['overall100'] and x['display']==p[r]['overall']
        roles[r].append(x)
    cards=[];flags=idx(read('MigrationFlags',T))
    for r,x in sorted(p.items(),key=lambda z:z[1]['name'].split()[-1]):
        sk=skills[r];assert len(sk)==(17 if x['position']=='G' else 24)
        assert abs(sum(s['weight'] for s in sk)-1)<1e-10
        assert rnd(sum(s['v6']*s['weight'] for s in sk)*100)==x['overall100']
        assert sum(bool(s['delta']) for s in sk)==x['edits']
        assert not any(k in ratings[r] for k in DROP|{'g_glove','potential','leadership'})
        assert all(r0[r][k]==x[k] for k in ('id','rating_id','league','name','position','club'))
        c=[[u['label'],str(u['before'])+((' + '+str(u['secondary'])) if u['merge'] else ''),u['reduced'],u['v6'],u['grade']] for u in sk]
        rr=[[u['label'],u['score51'],u['reduced'],u['v6'],'тактика' if u['kind']=='tactic' else 'роль'] for u in roles[r] if u['kind']!='physiology']
        cards.append([r,x['name'],x['league'],x['club'],x['position'],x['overall51'],x['reduced'],x['exact6'],x['overall'],x['gaps'],c,rr,x['changes']])
    (O/'HockeyOffice-Cards-v6.html').write_text((HERE/'cards.html').read_text('utf8').replace('__DATA__',enc(cards).replace('<',r'\u003c')),encoding='utf8')
    summaries=[]
    for lg in ['KHL','VHL','NHL','ALL']:
        ls=[x for x in p.values() if lg=='ALL' or x['league']==lg]
        summaries.append(dict(league=lg,players=len(ls),**{k:sum(x[k] for x in ls) for k in ['merges','merge_changes','edits','gaps51','gaps','unconfirmed_E']},
          edited_players=sum(x['edits']>0 for x in ls),card_change_stats=sum(x['display_reduced']!=x['overall'] for x in ls),card_change_total=sum(x['display51']!=x['overall'] for x in ls),
          exact_change_total=sum(x['overall51']!=x['exact6'] for x in ls),lost_special=sum(bool(x['lost_special']) for x in ls),
          past_conflicts=sum(flags[x['rating_id']]['conflict51'] for x in ls),new_total_conflicts=sum(flags[x['rating_id']]['conflict6'] for x in ls)))
    save('Audit6',summaries);csvout(HERE/'checks.csv',summaries)
    out=[]
    for lg in ['KHL','VHL','NHL']:
        for pos in 'FDG':
            ids=[r for r,z in p.items() if z['position']==pos and z['league']==lg]
            for stage in ['51','raw51','raw_reduced','reduced','raw6','v6']:
                q=defaultdict(list)
                for r in ids:
                    if stage in ['51','raw51']:
                        for k in g:
                            if r0[r][k]!='':q[k].append(int(r0[r][k]) if stage=='51' else raw[r,k])
                    else:
                        for a in skills[r]:q[a['skill']].append(a[stage])
                for k,v in q.items():out.append(dict(league=lg,position=pos,stage=stage,skill=k,n=len(v),sd=float(np.std(v)),**{f'p{a}':float(np.percentile(v,a)) for a in (1,10,50,90,99)}))
    save('Percentiles6',out)
    leader=[]
    for r,x in p.items():
        if x['leader'] or x['specialist'] or any(n in x['name'] for n in ('Миллер','Шарипзянов','Голдобин','Энэс','Лимож')):
            leader.append({**x,'merge_detail':', '.join(z['label']+' '+str(z['before'])+'→'+str(z['reduced']) for z in skills[r] if z['merge_delta']),'weight_effect':round(x['raw_reduced']-x['raw_overall51'],4),'rounding_change':round(x['rounding6']-x['overall51']+x['raw_overall51'],4)})
    save('Review6',leader)
    print(enc(summaries))
    checkpoint('integrity')
if __name__=='__main__':
    raw={key(x):x['raw51'] for x in read('Decisions')}
    verify()
