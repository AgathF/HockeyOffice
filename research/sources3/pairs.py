"""Paired attribution with a frozen control and a separate current selection."""
from base import *
from itertools import combinations
def match(a,b):
    # As in skills6/pairs, give a shared raw metric at most one axis.
    graph=[sorted(x&y) for x,y in zip(a,b)]
    used={}
    def add(i,seen):
        for m in graph[i]:
            if m in seen:continue
            seen.add(m)
            if m not in used or add(used[m],seen):
                used[m]=i
                return True
    for i in range(len(a)):add(i,set())
    return sorted(used.values())
def fields(x):
    if x['grade']=='E':return set()
    a={m for m in x['features51'].split(',') if m not in ('','mass','build','reach') and not m.startswith('expert_')}
    k=x.get('extra51')
    if k in ('MAX','COUNT','PASS','PCT_ONLY'):a.add({'MAX':'speed','COUNT':'accel_count'}.get(k,'goalie_pass_pct'))
    return a
def run():
    p=compact('Profiles6');r=compact('Ratings6');pr=compact('Profiles51');pp=compact('PairsPlayers')
    s=idx(rows('Skills6'),key);c=idx(rows('Cells20',U),key)
    assert p.keys()==r.keys()==pr.keys() and len(p)==2428 and len(s)==56501
    assert sum(x['id']!=k for k,x in p.items())==15
    for k,x in p.items():
        assert all(x[f]==r[k][f] for f in ('id','overall100','league','position'))
        assert r[k]['id']==pr[k]['id']
    for (i,k),x in s.items():assert x['v6']==r[i][k]
    control={}
    for x in rows('PairsAll'):
        z=tuple(sorted((x['rating_id_A'],x['rating_id_B'])))
        assert z not in control
        control[z]=x['v6']
    assert len(control)==115945 and [sum(d<h for d in control.values()) for h in (2,2.5)]==[43,275]
    steps=[];detail=[];groups=defaultdict(list);counts=Counter()
    for i,x in p.items():groups[x['league'],x['position']].append(i)
    for (lg,pos),ids in sorted(groups.items()):
        ids.sort()
        ks=[k for k,v in r[ids[0]].items() if (ids[0],k) in s]
        oldkeys=[k for k,v in pr[ids[0]].items() if (ids[0],k) in c]
        assert len(ks)==(17 if pos=='G' else 24) and len(oldkeys)==(20 if pos=='G' else 28)
        a,b=np.triu_indices(len(ids),1)
        now=np.array([p[i]['overall100'] for i in ids]);old=np.array([int(pr[i]['overall100']) for i in ids])
        fix=abs(old[a]-old[b])<=200
        cur=abs(now[a]-now[b])<=200
        m=np.array([[r[i][k] for k in ks] for i in ids])
        def d(mat):return dist(mat[a]-mat[b])
        values=dict(old=d(np.array([[int(pr[i][k]) for k in oldkeys] for i in ids])),
            main=d(np.array([[s[i,k]['before'] for k in ks] for i in ids])),
            reduced=d(np.array([[s[i,k]['reduced'] for k in ks] for i in ids])),
            raw=d(np.array([[s[i,k]['raw6'] for k in ks] for i in ids])),v6=d(m))
        for t in np.where(fix)[0]:
            assert abs(control[ids[a[t]],ids[b[t]]]-values['v6'][t])<1e-7
        for label,mask in [('v5.1',fix),('v6',cur)]:
            for threshold in [2,2.5]:
                z={k:v<threshold for k,v in values.items()}
                out=dict(selection=label,league=lg,position=pos,threshold=threshold,pairs=int(mask.sum()))
                out.update({k:int((v&mask).sum()) for k,v in z.items()})
                for k,j in [('old','main'),('main','reduced'),('old','reduced'),('reduced','v6'),('raw','v6')]:
                    out[k+'_'+j+'_in']=int((mask&~z[k]&z[j]).sum())
                    out[k+'_'+j+'_out']=int((mask&z[k]&~z[j]).sum())
                steps.append(out)
        role=np.array([p[i]['role'] for i in ids]);tactic=np.array([p[i]['tactic6'] for i in ids])
        games=np.array([p[i]['games'] or 0 for i in ids]);q=np.array([pp[i]['prior_mix4'] or 0 for i in ids])
        for h in np.where(cur)[0]:
            u,v=a[h],b[h]
            def band(i):return 0 if games[i]==0 else 1 if games[i]<10 else 2 if games[i]<30 else 3
            bandpair='-'.join(map(str,sorted((band(u),band(v)))))
            same=int(role[u]==role[v]);same_t=int(tactic[u]==tactic[v])
            counts[lg,pos,bandpair,same,same_t,'n']+=1
            if values['v6'][h]>=2.5:continue
            for cut in (2,2.5):counts[lg,pos,bandpair,same,same_t,str(cut)]+=int(values['v6'][h]<cut)
            i,j=ids[u],ids[v]
            diff=m[u]-m[v]
            a1,b1=p[i],p[j]
            mask=match(*([fields(c[x,s[x,k]['main']]) for k in ks] for x in [i,j]))
            supported=float(dist(diff[mask])) if len(mask)>=3 else None
            gap=lambda x,k:bool(s[x,k]['gap'] and s[x,k]['no_external6'])
            tied=[k for n,k in enumerate(ks) if not diff[n]]
            chosen=sorted(range(len(ks)),key=lambda t:-abs(diff[t]))[:3]
            example=' · '.join(f"{s[i,ks[n]]['label']} {m[u,n]}/{m[v,n]}" for n in chosen)
            strict=int(values['v6'][h]<2);limit=2 if strict else 2.5
            text=('Вошли при округлении' if values['raw'][h]>=limit else 'Вошли после пересчёта данных' if values['reduced'][h]>=limit else 'Сблизила схема' if values['old'][h]>=limit else 'Близки уже в v5.1')
            note=('Мало общих признаков' if supported is None else 'По общим признакам дальше порога' if supported>=limit else 'Близки и по общим признакам')
            detail.append(dict(league=lg,position=pos,strict=strict,control=int(fix[h]),rating_id_A=i,rating_id_B=j,
              **{k+suffix:x[k] for x,suffix in [(a1,'_A'),(b1,'_B')] for k in ['name','club','games','age','overall','exact6','role','tactic6','unconfirmed_E']},
              **{k:round(float(vv[h]),8) for k,vv in values.items()},same_role=same,same_tactic=same_t,
              same_integer=int(a1['overall']==b1['overall']),different=int(np.count_nonzero(diff)),axes=len(ks),
              same_both_E=sum(gap(i,k) and gap(j,k) for k in tied),common_axes=len(mask),
              common_d=round(supported,5) if supported is not None else None,weight_A=round(q[u],4),weight_B=round(q[v],4),
              examples=example,explanation=text,common_note=note))
    detail.sort(key=lambda x:x['v6'])
    assert len(detail)==276 and sum(x['strict'] for x in detail)==44
    assert sum(x['pairs'] for x in steps if x['selection']=='v6' and x['threshold']==2)==113963
    manual=H/'Notes/HockeyOffice-v6-276-pairs.csv'
    if manual.exists():
        orig={tuple(sorted((x['rating_id А'],x['rating_id Б']))):float(list(x.values())[2].replace(',','.')) for x in csvin(manual,';')}
        assert len(orig)==276
        for x in detail:assert abs(orig[x['rating_id_A'],x['rating_id_B']]-x['v6'])<.000006
    strat=[]
    for lg,pos,bands,same,t,field in sorted(counts):
        if field=='n':
            n,strict,all25=(counts[lg,pos,bands,same,t,f] for f in ('n','2','2.5'))
            strat.append(dict(league=lg,position=pos,games=bands,same_role=same,same_tactic=t,n=n,lt2=strict,lt25=all25))
    assert sum(x['n'] for x in strat)==113963
    save('Pairs276',detail);save('Steps',steps);save('RoleStrata',strat)
    for cut in [2,2.5]:
        a=[x for x in detail if x['v6']<cut]
        print(cut,len(a),Counter(x['explanation'] for x in a),Counter(x['common_note'] for x in a),[sum(x[k] for x in a) for k in ['same_role','same_tactic','same_integer']])
        print({k:sum(x[k] for x in steps if x['selection']=='v6' and x['threshold']==cut) for k in steps[0] if k not in ['selection','league','position','threshold']})
if __name__=='__main__':run()
