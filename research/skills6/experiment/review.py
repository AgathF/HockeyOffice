"""Audit the sealed evaluation. No fitting and no second evaluation against test labels."""
from prepare import *
from itertools import combinations
from statistics import median

KEYS = 'task league pos metric mask'
BRIER = {'pass', 'draw', 'freeze', 'repeat'}
OBS = {'speed':'speed peak', 'shot_block':'blocks', 'passing':'pass',
       'faceoff':'draw', 'g_puck_freeze':'freeze', 'g_rebound_control':'repeat'}


def load_json(p):
    return json.loads(p.read_text(encoding='utf-8-sig'))


def verify(inputs, designs, examples):
    plan = load_json(H/'preregistration.json')
    train, final = (load_json(WORK/p) for p in ('trained.json','evaluated.json'))
    assert pinned() == plan['package'] == train['package'] == final['before'] == final['after']
    assert sha(WORK/'LockedPredictions.jsonl') == train['predictions'] == final['locked']
    assert sha(H/'models.py') == train['models'] and sha(H/'fit.py') == train['fit']
    assert plan['files'] == load_json(WORK/'lock.json')
    for f, digest in plan['files'].items():
        assert sha(H/f) == digest, f  # opaque bytes, including held-out file
    split = idx(read('Split',DATA))
    assert len(split) == 2428
    aliases = {}
    for r, z in split.items():
        for key in (r, z['id']):
            assert aliases.setdefault(key,r) == r
    assert len(aliases) == 2443
    groups = defaultdict(set)
    rows = set()
    for z in inputs:
        k, part, rid = canonical(z), z['part'], z['r']
        assert z['row'] not in rows
        rows.add(z['row'])
        fields = designs[k]['fields'].split()
        assert len(fields) == len(z['x']) and np.isfinite(z['x']).all()
        assert not set(fields).intersection({'id','name','salary','rating_id','overall','role','price','potential'})
        if k[0] == 'A':
            assert split[rid]['part'] == part and z['past_y'] is None
            assert not set(fields).intersection({'past_rate','past_n','speed','peak','kmh','median','wins','complete','freeze','repeat'})
            assert k[3] != 'draw' or 'draws60' not in fields
            assert k[3] != 'blocks' or 'blocks60' not in fields
        else:
            assert z['past_n'] > 0
            assert (z['period'] in ('2024→2025','late','2025-10..12 -> 2026-01..04')) == (part=='test')
        groups[k,part].add(rid)
    assert len(examples) == final['test_rows'] and len(designs) == final['comparisons']
    for k,d in designs.items():
        for p in ('train','val','test'):
            assert len(groups[k,p]) == d[p]
        assert set(examples[k,r]['rating_id'] for r in groups[k,'test']) == groups[k,'test']
    return train, final


def difference(a,b,w,samples):
    diff = a-b
    vals = np.average(diff[samples],axis=1,weights=w[samples])
    return [float(np.average(diff,weights=w)),*map(float,np.quantile(vals,[.025,.975]))]


def audit_scores(designs, examples, metrics, comparisons):
    details = []
    for k,d in sorted(designs.items()):
        comp = comparisons[k]
        rows = [r for (j,_),r in examples.items() if j==k]
        y = np.array([r['actual'] for r in rows])
        n = np.array([r['opportunities'] for r in rows])
        prob = k[3] in BRIER
        w = n if prob else np.ones(len(rows))
        assert n.sum() == comp['exposure'] and len(rows) == d['test']
        def values(rr,m):
            p = np.array([r['p_'+m] for r in rr])
            if prob:
                assert np.all((0<=p)&(p<=1))
                return (p-y)**2+y*(1-y)
            return np.abs(p-y)
        losses = {m:values(rows,m) for j,m in metrics if j==k}
        for m,v in losses.items():
            assert abs(np.average(v,weights=w)-metrics[k,m]['loss'])<1e-12
        assert abs(min(metrics[k,m]['loss'] for m in losses if metrics[k,m]['control_method'])-comp['best_control_loss'])<1e-12
        ref = comp['best_control_test']
        samples = np.random.default_rng(12026).integers(0,len(rows),(2000,len(rows)))
        base = [examples[k[:-1]+('base',),r['rating_id']] for r in rows]
        assert all((a['actual'],a['opportunities'])==(b['actual'],b['opportunities']) for a,b in zip(rows,base))
        for m in ('linear','mlp','catboost'):
            if m not in losses:
                continue
            t = metrics[k,m]
            effect = {**pick(d,KEYS), 'method':m,'players':len(rows),'loss_type':'Brier' if prob else 'MAE',
                      'selected':int(comp['selected']==m),'best_simple':ref,'candidate':t['repeat_candidate'],
                      'shortlist':int(t['repeat_candidate'] and t['gain_vs_best_test']>0 and comp['selected']==m)}
            for name,v in [('vs_best',losses[ref]), ('vs_linear',losses['linear']), ('vs_base',values(base,m))]:
                delta,lo,hi = difference(v,losses[m],w,samples)
                effect.update({name:delta,name+'_lo':lo,name+'_hi':hi})
            assert abs(t['gain_vs_best_test']-effect['vs_best'])<1e-12
            assert abs(t['gain_over_base_mask']-effect['vs_base'])<1e-12
            details.append(effect)
    return details


def separation(examples, hist):
    # Diagnostic only. One measured outcome per comparison, in its original units.
    # Same league/position, <=2 overall points apart in v5.1. No cross-unit score.
    buckets = defaultdict(list)
    for (k,r), z in examples.items():
        buckets[k].append(z)
    out = []
    for k, ls in sorted(buckets.items()):
        eligible = [(a,b) for a,b in combinations(ls,2)
                    if abs(hist[a['rating_id']]['before100'] - hist[b['rating_id']]['before100'])<=200
                    and all(hist[v['rating_id']]['league']==k[1] for v in (a,b))]
        if not eligible:
            continue
        def gaps(field):
            scale = 100 if k[3] in BRIER else 1
            return np.array([a[field]-b[field] for a,b in eligible])*scale
        y = gaps('actual')
        for field in ('control','p_linear','p_mlp','p_catboost'):
            if field not in ls[0]:
                continue
            p = gaps(field)
            out.append({**pick(ls[0],KEYS), 'method':field, 'pairs':len(y),
                        'players':len({v['rating_id'] for ab in eligible for v in ab}),
                        'gap_actual':float(np.mean(abs(y))), 'gap_predicted':float(np.mean(abs(p))),
                        'ties':int(sum(p==0)), 'reversed':int(sum(p*y<0)),
                        'narrower':int(sum(abs(y)>abs(p)))})
    return out


def main():
    des = {canonical(z):z for z in read('Design',DATA) if z['eligible']}
    comp = {canonical(z):z for z in read('Comparison',DATA)}
    metrics = {(canonical(z),z['method']):z for z in read('Metrics',DATA)}
    ex = {(canonical(z),z['rating_id']):z for z in read('Examples',DATA)}
    tr, final = verify(read('Inputs',WORK),des,ex)
    assert len(metrics) == final['trials']
    effects = audit_scores(des,ex,metrics,comp)
    hist = idx(read('ProfileComparison'))
    pairs = separation(ex,hist)
    runs = list(read('Runs',DATA))
    skills = []
    for g in read('Guide6',T):
        skill = g['skill']
        fields = OBS.get(skill,'').split()
        matches = [k for k in des if k[3] in fields]
        status = 'Событие, без проверки шкалы' if matches else 'Нет независимой цели в опыте'
        if skill in ('shootout','g_shootout'):
            status = 'Нет 20 попыток в каждом из двух окон'
        skills.append({**pick(g,'skill label need'), 'status':status, 'targets':' '.join(fields),
                       'leagues':' '.join(sorted(set(k[1] for k in matches))), 'cells':len(matches)})
    assert len(skills)==41 and sum(x['cells'] for x in skills)==len(des)
    coverage = []
    for name in ['A','B','B_half','union']:
        ids = {r for (k,r) in ex if k[0]==name or name=='union'}
        coverage.append(dict(task=name, players=len(ids), specialists=sum(hist[r]['specialist'] for r in ids),
                             lower=sum(hist[r]['usage']=='lower' and hist[r]['position']!='G' for r in ids),
                             leaders=sum(hist[r]['leader'] for r in ids)))
    for name,data in [('Effects',effects),('PairGaps',pairs),('Coverage',coverage),('Targets',skills)]:
        save(name,data,DATA)
    csvout(H/'effects.csv',effects)
    csvout(H/'targets.csv',skills)
    evidence = {**final,'parent':load_json(H/'preregistration.json')['parent'],
                'players':coverage,'runs':len(runs),'shortlist':sum(t['shortlist'] for t in effects),
                'files':{p.name:sha(p) for p in sorted(DATA.glob('*.jsonl')) if p.name!='Runs.jsonl'}}
    dst = H/'audit.json'
    if dst.exists():
        assert evidence == load_json(dst), 'Output differs from the original audit'
    else:
        dst.write_text(json.dumps(evidence,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
    print(len(metrics),'losses reconciled.',len(effects),'effects.',len(pairs),'pair groups.',evidence['shortlist'],'shortlisted.')
    print(enc(coverage))
    for z in effects:
        if z['mask']=='rich' and z['task']=='A' and z['metric']=='blocks' and z['pos']=='F' and z['method']=='mlp':
            print(z['league'],[round(z[j],5) for j in ('vs_linear','vs_linear_lo','vs_linear_hi','vs_base','vs_base_lo','vs_base_hi')])
    for z in pairs:
        if z['mask']=='rich' and z['task']=='A' and z['metric']=='blocks' and z['pos']=='F' and z['method']=='p_mlp':
            print(enc(z))

if __name__ == '__main__':
    main()
