"""Paired, fixed-cohort audit. Never writes to the estimator, archive or game."""
import argparse
from collections import Counter, defaultdict
from itertools import product
import json
import numpy as np
from raw51 import HOME, V4, V5, baseline, raw51, read

OUT = HOME / 'local/compare'
VERS = ('raw51','raw21','skills51','skills21')
ROLES = {'F': ['C','finisher','forecheck','transition','wing'],
         'D': ['shutdown','point','transition'], 'G': ['G_load','G_PK','G_solo']}
LEAGUES = ('KHL','VHL','NHL')
TIER = ('lower','middle','upper')
SHEETS = defaultdict(list)


def rounded(x):
    return round(float(x), 6)


def dump(name, rows, dest):
    assert rows and all(list(row) == list(rows[0]) for row in rows), name
    path = dest / (name+'.jsonl')
    with path.with_suffix('.tmp').open('w', encoding='utf8', newline='\n') as f:
        for x in rows:
            f.write(json.dumps(x, ensure_ascii=False, allow_nan=False, separators=(',',':'))+'\n')
    path.with_suffix('.tmp').replace(path)
    print(name,len(rows))


def as_index(rows, key='rating_id'):
    result = {}
    for x in rows:
        assert x[key] not in result, x[key]
        result[x[key]] = x
    return result


def matched(alpha, beta):
    # Maximum cardinality matching. Multiple derived skills cannot each use the
    # very same feature as their only support in the second sensitivity test.
    graph = [sorted(a & b) for a,b in zip(alpha,beta)]
    used = {}
    def place(k, visited):
        for metric in graph[k]:
            if metric in visited:
                continue
            visited.add(metric)
            if metric not in used or place(used[metric], visited):
                used[metric] = k
                return True
        return False
    for k,g in enumerate(graph):
        if g:
            place(k,set())
    return sorted(used.values())


def measures(v, i, j, mask=None):
    if mask is None:
        mask = np.ones((len(i),v.shape[1]), dtype=bool)
    n = mask.sum(axis=1)
    diff = np.where(mask,v[i]-v[j],0.)
    dist = np.sqrt(np.maximum(0,(diff**2).sum(axis=1)/n-(diff.sum(axis=1)/n)**2))
    return dict(dist=dist,exact=(diff==0).all(axis=1),cross=(diff.max(axis=1)>=5)&(diff.min(axis=1)<=-5))


def groups(g):
    yield 'all','all',np.ones(len(g),dtype=bool)
    for field in ('usage','tier','role','leader','specialist'):
        options = sorted({x[field] for x in g})
        for opt in options:
            if opt == 0:
                continue
            yield field,str(opt), np.array([x[field]==opt for x in g])


def similarity(lg,pos,g,v,inputs,scores,keys,labels):
    ref = np.array([x['before100'] for x in g])
    a,b = np.where(np.triu(abs(ref[:,None]-ref[None,:])<=200,k=1))
    full = {k: measures(m,a,b) for k,m in v.items()}
    unique = {k:sum(n*(n-1)//2 for n in Counter(map(tuple,m)).values()) for k,m in v.items()}
    # Full matrix is kept only in memory. Persist diagnostic pairs at either end.
    near = np.logical_or.reduce([x['dist'] < 2 for x in full.values()])
    for t in np.flatnonzero(near):
        i,j = a[t], b[t]
        row = dict(league=lg,position=pos,first=g[i]['rating_id'],second=g[j]['rating_id'],
                   name1=g[i]['name'],name2=g[j]['name'],before1=g[i]['before'],before2=g[j]['before'],
                   after1=g[i]['after'],after2=g[j]['after'],changes1=g[i]['changes'],changes2=g[j]['changes'])
        for k,r in full.items():
            row[k] = rounded(r['dist'][t])
            row[k+'_near'] = int(r['dist'][t]<2)
        SHEETS['NearPairs'].append(row)
    for field,opt,members in groups(g):
        pick = members[a]&members[b]
        for k,r in full.items():
            distances = r['dist'][pick]
            SHEETS['PairSimilarity'].append(pairrow(lg,pos,field,opt,k,'full',len(keys),int(members.sum()),
                int(pick.sum()),distances,int(r['exact'][pick].sum()),int(r['cross'][pick].sum()),unique[k] if field=='all' else None))
    # Fix the common v5.1 support BEFORE looking at the candidate scores.
    supported = np.zeros((len(a),len(keys)),dtype=bool)
    for t,(i,j) in enumerate(zip(a,b)):
        supported[t,matched(inputs[i],inputs[j])] = True
    good = supported.sum(axis=1)>=3
    common = {k: measures(m, a[good], b[good], supported[good]) for k,m in v.items()}
    for k,r in common.items():
        for opt,pick in [('all',np.ones(len(g),dtype=bool)),('lower',np.array([x['usage']=='lower' for x in g]))]:
            chosen = pick[a]&pick[b]
            keep = chosen[good]
            dim = np.median(supported[chosen&good].sum(axis=1)) if np.any(chosen&good) else None
            SHEETS['PairSimilarity'].append(pairrow(lg,pos,'all' if opt=='all' else 'usage',opt,k,'common',
                rounded(dim) if dim is not None else None, int(pick.sum()),int(chosen.sum()),r['dist'][keep],
                int(r['exact'][keep].sum()),int(r['cross'][keep].sum()),None))
    # Secondary mask only. Store both entries and exits even when the totals
    # cancel. A change of category is attributable to the listed axes only.
    for stage in ('raw','skills'):
        left,right = [common[stage+v] for v in ('51','21')]
        hit = ((left['dist'] < 2)!=(right['dist'] < 2)) | (left['exact']!=right['exact'])
        for u in np.flatnonzero(hit):
            t = np.flatnonzero(good)[u]
            i,j = a[t],b[t]
            support = np.flatnonzero(supported[t])
            axes = []
            for h in support:
                for m in (i,j):
                    x,y = v[stage+'51'][m,h],v[stage+'21'][m,h]
                    if abs(x-y)>1e-8:
                        axes.append(f"{g[m]['rating_id']}/{keys[h]} {x:.4f}→{y:.4f}")
            SHEETS['CommonTransitions'].append(dict(league=lg,position=pos,stage=stage,
                first=g[i]['rating_id'],second=g[j]['rating_id'],name1=g[i]['name'],name2=g[j]['name'],
                distance51=rounded(left['dist'][u]),distance21=rounded(right['dist'][u]),
                near51=int(left['dist'][u]<2),near21=int(right['dist'][u]<2),
                exact51=int(left['exact'][u]),exact21=int(right['exact'][u]),
                keys=' '.join(keys[h] for h in support),changes=' | '.join(axes)))
    # Select counterexamples using previously supported differences on both sides.
    delta = v['skills21'][a]-v['skills21'][b]
    # Skills with a non-E basis on both sides are distinguished from exact feature overlap.
    non_e = np.array([[x!='E' for x in p['grades51']] for p in g])
    signs = non_e[a]&non_e[b]
    priorities = ['lower','upper','all']
    seen = set()
    for target in priorities:
        eligible = np.array([x['usage']==target or target=='all' for x in g])
        keep = eligible[a]&eligible[b]&(abs(scores['skills21'][a]-scores['skills21'][b])<=2+1e-8)
        winners = []
        for t in np.flatnonzero(keep):
            i,j = a[t],b[t]
            if i in seen or j in seen:
                continue
            u = np.where(signs[t],delta[t],0)
            hi,lo = u.argmax(),u.argmin()
            if min(u[hi],-u[lo])<3:
                continue
            changed = int(g[i]['changed_skills']+g[j]['changed_skills']>0)
            rank = (int(min(u[hi],-u[lo])>=5),changed,int(abs(ref[i]-ref[j])<=100),
                    int(g[i]['usage']==g[j]['usage']), min(u[hi],-u[lo]),u[hi]-u[lo],-abs(ref[i]-ref[j]))
            winners.append((rank,t,hi,lo))
        if not winners:
            continue
        _,t,hi,lo = max(winners)
        i,j = a[t],b[t]
        seen.update((i,j))
        row = dict(league=lg,position=pos,usage=target,first=g[i]['rating_id'],second=g[j]['rating_id'],
            name1=g[i]['name'],name2=g[j]['name'],before1=g[i]['before'],after1=g[i]['after'],
            before2=g[j]['before'],after2=g[j]['after'],role1=g[i]['role'],role2=g[j]['role'],
            games1=g[i]['games'],games2=g[j]['games'],toi1=g[i]['toi'],toi2=g[j]['toi'],
            distance51=rounded(full['skills51']['dist'][t]),distance21=rounded(full['skills21']['dist'][t]))
        for n,c in enumerate((hi,lo),1):
            row['skill'+str(n)] = keys[c]
            row['label'+str(n)] = labels[keys[c]]
            for person,x in enumerate((i,j),1):
                suffix = str(n)+'_'+str(person)
                row['old'+suffix] = int(v['skills51'][x,c])
                row['new'+suffix] = int(v['skills21'][x,c])
                row['grade'+suffix] = g[x]['grades51'][c]
        SHEETS['ProfileExamples'].append(row)


def pairrow(lg,pos,field,opt,k,support,axes,n,total,dist,exact,cross,unrestricted):
    return dict(league=lg,position=pos,group=field,category=opt,version=k,support=support,axes=axes,
          players=n,candidate_pairs=total,pairs=len(dist),exact=exact,unrestricted_exact=unrestricted,
          near15=int((dist<1.5).sum()),near=int((dist<2).sum()),near25=int((dist<2.5).sum()),
          near_share=rounded(np.mean(dist<2)) if len(dist) else None,
          median_distance=rounded(np.median(dist)) if len(dist) else None,cross5=cross)


def quantiles(x):
    p1,med,p90,p99=np.percentile(x,[1,50,90,99])
    return dict(p1=rounded(p1),median=rounded(med),p90=rounded(p90),p99=rounded(p99),
                maximum=rounded(np.max(x)),sd=rounded(np.std(x)))


def analyse(lg,pos,old,new,raw,ev,rules,labels):
    ids = sorted(i for i,x in old.items() if x['league']==lg and x['position']==pos)
    keys = [k for k in rules if k.startswith('g_')==(pos=='G')]
    weights = np.array([rules[k].get(pos,0) for k in keys])
    assert weights.sum()==100 and len(keys)==(20 if pos=='G' else 28)
    actual = [[ev[i,k] for k in keys] for i in ids]
    for i,rs in zip(ids,actual):
        assert ''.join(x['grade51'] for x in rs)==old[i]['grades']
        assert all(x['weight']==w and x['v51']==int(old[i][x['skill']]) for x,w in zip(rs,weights))
    inputs = []
    for rs in actual:
        fields = []
        for x in rs:
            y = {f for f in x['features'].split(',') if f not in ('','mass','build','reach') and not f.startswith('expert_')}
            if x['extra'] in ('MAX','COUNT','PASS','PCT_ONLY'):
                y.add({'MAX':'speed','COUNT':'accel_count'}.get(x['extra'],'goalie_pass_pct'))
            fields.append(y if x['grade51']!='E' else set())
        inputs.append(fields)
    v = dict(raw51=np.array([[raw[i,k] for k in keys] for i in ids]),
             raw21=np.array([[float(new[i]['raw_'+k]) for k in keys] for i in ids]),
             skills51=np.array([[int(old[i][k]) for k in keys] for i in ids]),
             skills21=np.array([[int(new[i][k]) for k in keys] for i in ids]))
    for version,src in (('51',old),('21',new)):
        x = v['raw'+version]
        assert np.isfinite(x).all()
        v['raw'+version] = x.clip(1,99)
        assert np.array_equal(np.floor(v['raw'+version]+.5),v['skills'+version]), (lg,pos,version)
        s = v['skills'+version] @ weights
        assert np.array_equal(s,[int(src[i]['overall100']) for i in ids])
        assert np.array_equal((s+50)//100,[int(src[i]['overall']) for i in ids])
    scores = {k: x @ weights/100 for k,x in v.items()}
    scores.update(display51=np.floor(scores['skills51']+.5),display21=np.floor(scores['skills21']+.5))
    cut = np.quantile(scores['skills51'],[1/3,2/3])
    top = np.percentile(scores['skills51'],95)
    spec = np.percentile(v['skills51'],95,axis=0)
    def workload(x):
        gp,toi = int(x['gp25']),float(x['toi25'] or 0)
        if gp<(1 if pos=='G' else 10) or not toi:
            return None
        return gp*toi if pos=='G' else toi
    minutes = [workload(old[i]) for i in ids]
    bounds = np.quantile([x for x in minutes if x is not None],[1/3,2/3])
    roles = ROLES[pos]
    w = np.array([[rules[k].get(role,0) for role in roles] for k in keys])
    assert (w.sum(axis=0)==100).all()
    tactical = v['skills51'] @ w
    g = []
    for idx,i in enumerate(ids):
        x,y = old[i],new[i]
        assert all(x[k]==y[k] for k in ('id','rating_id','league','position'))
        before = int(x['overall100'])/100
        after = int(y['overall100'])/100
        diffs = v['skills21'][idx]-v['skills51'][idx]
        changed = np.flatnonzero(diffs)
        best = [j for j,k in enumerate(keys) if x['grades'][j]!='E' and int(x[k])>=max(spec[j],before+10)]
        lost = [j for j in best if diffs[j]<0]
        leader = int(before>=top)
        usage = TIER[np.searchsorted(bounds,minutes[idx])] if minutes[idx] is not None else ('short' if int(x['gp25']) else 'missing')
        role = int(tactical[idx].argmax())
        g.append(dict(league=lg,position=pos,rating_id=i,name=x['name'],usage=usage,role=roles[role],
            role_support_pct=int(sum(w[j,role] for j,z in enumerate(x['grades']) if z!='E')),
            tier=TIER[np.searchsorted(cut,before)],games=int(x['gp25']),toi=float(x['toi25']) if x['toi25'] else None,
            load_value=rounded(minutes[idx]) if minutes[idx] is not None else None,
            load_low=rounded(bounds[0]),load_high=rounded(bounds[1]),leader=leader,
            specialist=int(bool(best)),special_skills=' '.join(keys[j] for j in best),
            lost_skills=' '.join(keys[j] for j in lost),grades51=x['grades'],
            raw_before=rounded(scores['raw51'][idx]),raw_after=rounded(scores['raw21'][idx]),
            before100=int(x['overall100']),before=before,after=after,delta=rounded(after-before),
            display51=int(x['overall']),display21=int(y['overall']),changed_skills=len(changed),
            leader_alert=int(leader and (after-before<=-.5 or int(x['overall'])>int(y['overall']))),
            changes=' | '.join(f"{labels[keys[j]]} {x[keys[j]]}→{y[keys[j]]} ({diffs[j]*weights[j]/100:+.2f})" for j in changed)))
    SHEETS['ProfileComparison'].extend(g)
    similarity(lg,pos,g,v,inputs,scores,keys,labels)
    for field,opt,mask in groups(g):
        for version,o in scores.items():
            dims = v[version.replace('display','skills')][mask]
            SHEETS['ProfileGroups'].append(dict(league=lg,position=pos,group=field,category=opt,version=version,
                n=int(mask.sum()),mean_skill_sd=rounded(dims.std(axis=0).mean()),**quantiles(o[mask])))
    for version,m in v.items():
        for j,k in enumerate(keys):
            SHEETS['SkillGroups'].append(dict(league=lg,position=pos,skill=k,label=labels[k],version=version,
                n=len(ids),weight=int(weights[j]),**quantiles(m[:,j])))

def prices(old,new):
    uid = {x['id']:i for i,x in old.items()}
    prices = as_index(read(V5/'PriceFacts.jsonl'),'id')
    assert all(r['date_claim']<'2026-08-01' and r['id'] in uid for r in prices.values())
    checked = Counter()
    for r in read(V5/'PriceCheck.jsonl'):
        lg = r['league']
        checked[lg] += 1
        if r['money']!='agrees':
            continue
        i,j = uid[r['first']],uid[r['second']]
        assert prices[r['first']]['metric']==prices[r['second']]['metric']==r['metric']
        assert old[i]['league']==old[j]['league']==lg and r['amount1']*10 >= r['amount2']*11
        prev = int(old[i]['overall'])-int(old[j]['overall'])
        now = int(new[i]['overall'])-int(new[j]['overall'])
        assert prev==r['gap']
        SHEETS['PriceAudit'].append(dict(league=lg,position=r['position'],first=i,second=j,
           name1=r['name1'],name2=r['name2'],role1=r['role1'],role2=r['role2'],
           age1=int(r['age1']),age2=int(r['age2']),end1=r['end_year1'],end2=r['end_year2'],
           metric=r['metric'],currency=r['currency'],amount1=r['amount1'],amount2=r['amount2'],
           signal=r['signal'],signal1=r['signal1'],signal2=r['signal2'],role_warning=int(r['role_warning']),
           source1=r['source1'],source2=r['source2'],performance1=r['votes_url1'] or r['playoff_source1'],
           performance2=r['votes_url2'] or r['playoff_source2'],before=prev,after=now,
           exact51=(int(old[i]['overall100'])-int(old[j]['overall100']))/100,
           exact21=(int(new[i]['overall100'])-int(new[j]['overall100']))/100,
           review51=int(prev<=-3),review21=int(now<=-3)))
    for lg in LEAGUES:
        rows = [r for r in SHEETS['PriceAudit'] if r['league']==lg]
        SHEETS['PriceSummary21'].append(dict(league=lg,amounts=sum(x['league']==lg for x in prices.values()),
             candidates=checked[lg],n=len(rows),inversions51=sum(x['before']<0 for x in rows),
             inversions21=sum(x['after']<0 for x in rows),review51=sum(x['review51'] for x in rows),
             review21=sum(x['review21'] for x in rows)))


def league_stats():
    for lg in LEAGUES:
        g = [x for x in SHEETS['ProfileComparison'] if x['league']==lg]
        for version,key in zip((*VERS,'display51','display21'),('raw_before','raw_after','before','after','display51','display21')):
            SHEETS['ProfileGroups'].append(dict(league=lg,position='all',group='all',category='all',version=version,
               n=len(g),mean_skill_sd=None,**quantiles(np.array([x[key] for x in g]))))


def execute(control):
    before = as_index(baseline())
    assert len(before)==2428
    raw = raw51()
    if control:
        after = {i:x.copy() for i,x in before.items()}
        for (i,k),z in raw.items():
            after[i]['raw_'+k] = z
    else:
        after = as_index(read(HOME/'local/tables/Profiles21.jsonl'))
    assert before.keys()==after.keys()
    ev = {(x['rating_id'],x['skill']):x for x in read(V5/'Evidence.jsonl')
          if x['rating_id'] in before and before[x['rating_id']]['id']==x['id']}
    assert ev.keys()==raw.keys()
    rules = {x['key']:json.loads(x['weights']) for x in read(V4/'SkillRules.jsonl')}
    labels = {x['skill']:x['label'] for x in ev.values()}
    for lg,pos in product(LEAGUES,'FDG'):
        analyse(lg,pos,before,after,raw,ev,rules,labels)
    league_stats()
    prices(before,after)
    for k in VERS:
        selected = [x for x in SHEETS['PairSimilarity'] if x['group']=='all' and x['support']=='full' and x['version']==k]
        values = [sum(x[key] for x in selected) for key in ('pairs','unrestricted_exact','near','cross5')]
        print(k,values)
        if k.endswith('51') or control:
            assert values[1:3]==[0,19 if k.startswith('raw') else 17]
    if control:
        assert all(not x['changed_skills'] for x in SHEETS['ProfileComparison'])
    dest = OUT / 'control' if control else OUT
    dest.mkdir(parents=True,exist_ok=True)
    if 'CommonTransitions' not in SHEETS:
        (dest / 'CommonTransitions.jsonl').unlink(missing_ok=True)
    for n,rows in SHEETS.items():
        dump(n,rows,dest)
    return dest


if __name__ == '__main__':
    from report import report
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--control', action='store_true', help='Compare two copies of the baseline in local/compare/control')
    opt = parser.parse_args()
    target = execute(opt.control)
    report(SHEETS,target,opt.control)
