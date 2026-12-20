"""Paired audit. Only reads frozen inputs. The owner's list is checked after distance calculation."""
from collections import Counter, defaultdict
from pathlib import Path
from math import comb
import csv
import json
import sys
import numpy as np

HERE = Path(__file__).resolve().parent
KHL = HERE.parents[3]
OLD = KHL / 'Research-PlayerSources-v21/research/player-sources-v21/local/tables'
REF = KHL / 'Research-PlayerSkills-v4/research/skills4/local'
OUT = HERE.parent / 'local/tables'
NOTES = KHL / 'Notes/HockeyOffice-v6-Pairs.csv'
ALL = 'Все'
STAGES = dict(v51='v5.1', trial='Проба', reduced='Сокращение', v6='v6')
TARGETS = ['khl43519','sim100030','goldobin','sim100056','sim100050']
K = ['name','rating_id','games','role','display51','usage','status','club']
titles = dict(g_hands='Игра руками',g_balance='Баланс')
rules = {}


def read(name, folder=OLD):
    with (folder / (name+'.jsonl')).open(encoding='utf-8-sig') as file:
        for line in file:
            yield json.loads(line)


def dump(name, records):
    with (OUT / ('Pairs'+name+'.jsonl')).open('w', encoding='utf8', newline='\n') as file:
        for row in records:
            file.write(json.dumps(row,ensure_ascii=False,allow_nan=False,separators=(',',':'))+'\n')


def f(x):
    return round(float(x),8)


def trial(z, variant='trial', operations=31):
    """Integer starting marks. Bits 1-8 = four interventions, 16 = rounding."""
    t = z.copy()
    g = 'g_glove' in t
    prefix = 'g_' if g else ''
    blend = lambda a,b: (3*t[a]+t[b])/4
    if operations & 1:
        t.pop(prefix+'recovery')
    if operations & 2 and variant not in ('G18','G17move'):
        a,b = prefix+'concentration',prefix+'composure'
        t[a] = blend(a,b)
        t.pop(b)
    if g:
        if operations & 4:
            t['g_hands'] = (t.pop('g_glove')+t.pop('g_blocker'))/2
        if operations & 8 and variant in ('trial','G16','G17move'):
            t['g_lateral'] = blend('g_lateral','g_balance')
            if variant!='trial':
                t.pop('g_balance')
    else:
        if operations & 4:
            t.pop('leadership')
        if operations & 8 and variant!='S25':
            for key in ('agility','reception'):
                t[key] = blend(key,'coordination')
            t.pop('coordination')
    return {k:np.rint(v) for k,v in t.items()} if operations & 16 else t


def dist(d):
    # For integers this avoids classifying a boundary as a crossing due to subtraction.
    n = d.shape[1]
    return np.sqrt(np.maximum(0,(d*d).sum(axis=1)*n-d.sum(axis=1)**2))/n


def attribution(z, i, j):
    """Average marginal change over all orders of the five trial interventions."""
    names = ['recovery','composure']+(['hands','lateral'] if 'g_glove' in z else ['leadership','coordination'])+['rounding']
    distances = []
    for mask in range(32):
        m = np.stack(list(trial(z,operations=mask).values()), axis=1)
        distances.append(dist(m[i]-m[j]))
    c = {name:sum((distances[r | 1<<b]-distances[r])/(5*comb(4,r.bit_count()))
                  for r in range(32) if not r & 1<<b) for b,name in enumerate(names)}
    assert np.allclose(sum(c.values()),distances[-1]-distances[0],rtol=0,atol=1e-10)
    return c


def matching(features_a, features_b):
    """A raw feature may justify at most one axis. Follow the v2.1 convention."""
    graph = [sorted(a & b) for a,b in zip(features_a,features_b)]
    used = {}
    def place(axis, seen):
        for metric in graph[axis]:
            if metric in seen:
                continue
            seen.add(metric)
            if metric not in used or place(used[metric],seen):
                used[metric] = axis
                return True
        return False
    for axis,choices in enumerate(graph):
        if choices:
            place(axis,set())
    return sorted(used.values())


def features(x):
    if x['grade']=='E':
        return set()
    y = {f for f in x['features51'].split(',') if f not in ('','mass','build','reach') and not f.startswith('expert_')}
    if x['extra51'] in ('MAX','COUNT','PASS','PCT_ONLY'):
        y.add({'MAX':'speed','COUNT':'accel_count'}.get(x['extra51'],'goalie_pass_pct'))
    return y


def control_inputs():
    profiles = {r['rating_id']:r for r in read('Profiles51')}
    meta = {r['rating_id']:r for r in read('ProfileComparison')}
    cells = {(x['rating_id'],x['skill']):x for x in read('Cells20')}
    for row in read('SkillRules', REF):
        rules[row['key']] = json.loads(row['weights'])
        titles.setdefault(row['key'],row['label'])
    for row in read('Decisions'):
        v = cells[row['rating_id'],row['skill']]
        assert v['before']==row['before']
        v['raw51'] = float(np.clip(row['raw51'],1,99))
        v['fields'] = features(v)
    for row in read('SkillTrace',REF):
        k = row['rating_id'],row['skill']
        if k in cells:
            cells[k]['reliability'] = row['reliability']
            cells[k]['base'] = row['base']
    for i,p in profiles.items():
        m = meta[i]
        assert int(p['overall100'])==m['before100']
        assert p['position']==m['position'] and p['league']==m['league']
        assert int(p['gp25'])==m['games']
        for field in ('status','club','id','synthetic'):
            m[field] = p[field]
        assert all(int(p[k])==cells[i,k]['before'] for k in rules if p[k]!='')
    assert len(cells)==65960 and len(meta)==2428 and len(set(x['id'] for x in meta.values()))==2428
    assert sum(i!=v['id'] for i,v in meta.items())==15
    assert sum(x['specialist'] for x in meta.values())==702
    assert sum(x['usage']=='lower' and x['position']!='G' for x in meta.values())==576
    return meta,cells


def cohort_masks(p,a,b):
    # Membership fixed on v5.1, with disjoint membership rules where indicated.
    def both(key):
        v = np.array([key(x) for x in p])
        return v[a] & v[b]
    def either(key):
        v = np.array([key(x) for x in p])
        return v[a] | v[b]
    same = np.array([x['role'] for x in p])
    yield ALL,np.ones(len(a),bool)
    yield 'Хотя бы один 80+',either(lambda x:x['display51']>=80)
    yield 'Оба 80+',both(lambda x:x['display51']>=80)
    yield 'Оба в верхних 5%',both(lambda x:bool(x['leader']))
    yield 'Хотя бы один в верхних 5%',either(lambda x:bool(x['leader']))
    yield 'Оба специалиста',both(lambda x:bool(x['specialist']))
    yield 'Общая роль',same[a]==same[b]
    yield 'Разные роли',same[a]!=same[b]
    yield 'Оба в резерве по заявке',both(lambda x:x['status']=='reserve')
    yield 'Оба с 0–9 матчами',both(lambda x:x['games']<10)
    if p[0]['position']=='G':
        yield 'Вратари',np.ones(len(a),bool)
    else:
        yield 'Нижние звенья',both(lambda x:x['usage']=='lower')
        yield 'Полевые',np.ones(len(a),bool)


def diagnostics(p, a, b, values):
    out = {}
    role = np.array([x['role'] for x in p])
    for key,source in values.items():
        m = np.stack(list(source.values()),axis=1)
        diff = m[a]-m[b]
        data = dict(distance=dist(diff), exact=np.all(diff==0,axis=1), cross=(diff.max(axis=1)>=5)&(diff.min(axis=1)<=-5))
        if key in STAGES:
            data['unrestricted'] = sum(n*(n-1)//2 for n in Counter(map(tuple,m)).values())
            # Compare the same visible, role-relevant skills, without any recovery term.
            rdist = np.full(len(a),np.nan)
            for name in sorted(set(role)):
                keys = [k for k in source if rules.get(k,{}).get(name,0) and k not in ('g_recovery','recovery','coordination','g_composure','composure','leadership','g_blocker','g_glove')]
                hit = (role[a]==name)&(role[b]==name)
                if len(keys)>=2 and hit.any():
                    role_matrix = np.stack([source[k] for k in keys],axis=1)
                    rdist[hit] = dist(role_matrix[a[hit]]-role_matrix[b[hit]])
            data['role_d'] = rdist
        out[key] = data
    return out


def statistics(data, stage, mask):
    d0 = data['v51']['distance'][mask]
    one = data[stage]
    d = one['distance'][mask]
    counts = Counter(pairs=len(d),exact=int(one['exact'][mask].sum()),cross5=int(one['cross'][mask].sum()))
    for suffix,bound in (('15',1.5),('2',2),('25',2.5)):
        before,now = d0<bound,d<bound
        counts.update({'lt'+suffix:int(now.sum()),'added'+suffix:int((now&~before).sum()),
                       'left'+suffix:int((before&~now).sum()),'stayed'+suffix:int((before&now).sum())})
        if 'raw_'+stage in data:
            raw = data['raw_'+stage]['distance'][mask]<bound
            counts.update({'raw_lt'+suffix:int(raw.sum()),'round_in'+suffix:int((now&~raw).sum()),
                           'round_out'+suffix:int((raw&~now).sum())})
    if 'role_d' in one:
        r = one['role_d'][mask]
        counts.update(same_role=int(np.isfinite(r).sum()),role_lt2=int((r<2).sum()),
                      same_role_lt25=int(((d<2.5)&np.isfinite(r)).sum()),
                      close_cross5=int(((d<2.5)&one['cross'][mask]).sum()),
                      close_role_far=int(((d<2.5)&(r>=2.5)).sum()))
    if mask.dtype==bool and mask.all() and 'unrestricted' in one:
        counts['exact_any_level']=one['unrestricted']
    return counts


def ratios(row):
    for suffix in ('15','2','25'):
        row['pct'+suffix] = f(row['lt'+suffix]*100/row['pairs']) if row['pairs'] else None
        row['new_per_10000_'+suffix] = f(row['added'+suffix]*10000/row['pairs']) if row['pairs'] else None
    return row


def compact_support(keys, ids, cells, a, b, values):
    # Both players must have a non-E skill with at least one common indicator, fixed before v6.
    retained = [k for k in keys if k in values['v6']]
    support = [[cells[r,k]['fields'] for k in retained] for r in ids]
    mask = np.zeros((len(a),len(retained)),bool)
    for t,(i,j) in enumerate(zip(a,b)):
        mask[t,matching(support[i],support[j])] = True
    n = mask.sum(axis=1)
    keep = n>=3
    d = {}
    for version in ('v51','reduced','v6'):
        m = np.stack([values[version][k] for k in retained],axis=1)
        z = np.where(mask,m[a]-m[b],0)
        d[version] = np.sqrt(np.maximum(0,(z*z).sum(axis=1)*n-z.sum(axis=1)**2))/np.maximum(n,1)
        d[version][~keep] = np.nan
    return n,d


def band(r):
    strength = (r['display51']//5)*5
    gp = r['games']
    return f'{strength}–{strength+4}',('0' if gp==0 else '1–9' if gp<10 else '10–29' if gp<30 else '30+')


def strata(p,a,b,data):
    bins = [band(x) for x in p]
    groups = defaultdict(list)
    for t,(i,j) in enumerate(zip(a,b)):
        if bins[i]==bins[j]:
            groups[bins[i]].append(t)
    for (level,volume),rows in sorted(groups.items()):
        selected = np.array(rows)
        subset = sorted(set(a[selected])|set(b[selected]))
        roles = np.array([p[i]['status']=='reserve' for i in range(len(p))])
        for stage in STAGES:
            numbers = statistics(data,stage,selected)
            numbers.pop('exact_any_level',None)
            yield ratios(dict(league=p[0]['league'],position=p[0]['position'],rating=level,games=volume,
                              stage=STAGES[stage],players=len(subset),reserve_pairs=int(np.sum(roles[a[selected]]&roles[b[selected]])),
                              **numbers))



def case(x, y, cells, numeric, effects, values, i, j, common, extra):
    row = dict(league=x['league'],position=x['position'])
    for suffix,p in [('A',x),('B',y)]:
        for field in K:
            label = dict(role='role_model',display51='rating_v51',games='games25').get(field,field)
            row[label+'_'+suffix] = p[field]
    a,b = x['rating_id'],y['rating_id']
    v51,tr,red,final = (numeric[k] for k in STAGES)
    row.update(new_lt_2_5=int(tr<2.5<=v51),new_lt_2=int(tr<2<=v51),high=int(max(x['display51'],y['display51'])>=80),
               distance_v51=f(v51),distance_trial=f(tr),distance_reduced=f(red),distance_v6=f(final),
               delta_vs_trial=f(final-tr),delta_stats=f(final-red),raw_v51=f(numeric['raw_v51']),
               raw_reduced=f(numeric['raw_reduced']),raw_v6=f(numeric['raw_v6']),round6=f(final-numeric['raw_v6']),
               reduction_raw=f(numeric['raw_reduced']-numeric['raw_v51']),
               stats_raw=f(numeric['raw_v6']-numeric['raw_reduced']),same_role=int(x['role']==y['role']),
               common_axes=int(common),gap_E_A=x['grades51'].count('E'),gap_E_B=y['grades51'].count('E'))
    labels = dict(recovery='Восстановление',composure='Концентрация и самообладание',hands='Игра руками',
                  lateral='Повтор баланса',leadership='Лидерство',coordination='Координация',rounding='Округление')
    ordered = sorted(effects,key=effects.get)
    if not (row['new_lt_2'] or row['new_lt_2_5']):
        ordered = sorted(effects,key=lambda k:-abs(effects[k]))
    row['driver'] = labels[ordered[0]]
    row['cause'] = '. '.join(f'{labels[k]} {effects[k]:+.3f}' for k in ordered[:2] if abs(effects[k])>.0005 and (effects[k]<0 or not (row['new_lt_2'] or row['new_lt_2_5'])))
    for k in labels:
        row['effect_'+k] = f(effects[k]) if k in effects else None
    d = {k:int(v[i]-v[j]) for k,v in values['v6'].items()}
    axes = [k for k in d if k!='g_hands' and all(cells[p,k]['grade']!='E' for p in (a,b))]
    def describe(sign):
        if not axes:
            return 'нет общих оценок A–D'
        k = max(axes,key=lambda k:sign*d[k])
        if sign*d[k]<=0:
            return 'преимущества нет'
        first,second = (int(values['v6'][k][h]) for h in (i,j))
        return f'{titles[k]} {first}/{second}'
    row['contrast'] = 'А · '+describe(1)+'. Б · '+describe(-1)
    row['stats_axes'] = ', '.join(titles[k] for k,v in values['v6'].items()
                                 if any(v[h]!=values['reduced'][k][h] for h in (i,j)))
    row['stats_changes'] = ' | '.join(f'{ab} {titles[k]} {int(values["reduced"][k][h])}→{int(v[h])}'
                                     for k,v in values['v6'].items() for ab,h in [('А',i),('Б',j)]
                                     if v[h]!=values['reduced'][k][h])
    # This second decomposition has a fixed order. The first is order-independent.
    route = dict(remove_round=numeric['raw_trial']-tr,
                 start_raw=numeric['raw_trial_from_raw']-numeric['raw_trial'],
                 remove_double=numeric['raw_once']-numeric['raw_trial_from_raw'],
                 blend_rules=numeric['raw_reduced']-numeric['raw_once'],end_round=red-numeric['raw_reduced'])
    assert abs(sum(route.values())+tr-red)<1e-10
    for step,delta in route.items():
        row['transition_'+step]=f(delta)
    parts = dict(remove_round='Отмена округления пробы',start_raw='Дробные исходные баллы',
                 remove_double='Отмена повтора баланса',blend_rules='Уточнение весов и источников',
                 end_round='Округление сокращённой базы')
    main=max(route,key=lambda k:abs(route[k]))
    row['transition_main']=f"{parts[main]} {route[main]:+.3f}"
    role = ('Общая роль' if x['role']==y['role'] else 'Разные роли')
    threshold = 2 if row['new_lt_2'] else 2.5
    status = ('Остались ближе ' if final<threshold else 'Вышли за порог ')+str(threshold).replace('.',',')
    if not (row['new_lt_2'] or row['new_lt_2_5']):
        status = 'Дальше порога 2,5 и в пробе, и в v6' if min(final,tr)>=2.5 else 'Дополнительная пара'
    if row['stats_axes']:
        note = 'Правки по данным '+format(final-red,'+.3f')
    elif common<3:
        note = 'Менее трёх сопоставимых осей'
    elif red!=tr:
        note = row['transition_main']
    else:
        note = 'Статистика не изменила дистанцию'
    row['verdict'] = f'{status}. {role}. {note}.'
    row.update(extra)
    return row


def checks(records):
    assert len(records)==178
    assert len({x['rating_id_'+k] for x in records for k in 'AB'})==159
    assert sum(x['new_lt_2'] for x in records)==26
    assert sum(x['new_lt_2_5']*x['new_lt_2'] for x in records)==10
    broad = [x for x in records if x['new_lt_2_5']]
    assert Counter(x['league'] for x in broad)==dict(KHL=11,VHL=22,NHL=129)
    assert Counter(x['league'] for x in broad if x['position']=='G')==dict(KHL=10,VHL=20,NHL=16)
    assert sum(x['high'] for x in broad)==9 and sum(x['high'] for x in records)==10
    assert len({x['rating_id_'+k] for x in broad if x['position']=='G' for k in 'AB'})==70
    small = [x for x in broad if x['league']=='NHL' and x['position']!='G']
    nhl = {x['rating_id_'+k]:x['games25_'+k] for x in small for k in 'AB'}
    assert len(small)==113 and len(nhl)==75 and sum(n==0 for n in nhl.values())==24 and sum(0<n<10 for n in nhl.values())==47
    return set(nhl)


def compare(file_rows, actual):
    if not file_rows:
        return
    assert len(file_rows)==178
    for row in file_rows.values():
        u,v = row['rating_id_A'],row['rating_id_B']
        fresh = actual[tuple(sorted((u,v)))]
        for field in ('distance_v51','distance_trial'):
            assert abs(float(row[field])-fresh[field])<=.00000051,(field,u,v,row[field],fresh[field])
        for field in ('new_lt_2','new_lt_2_5','rating_id_A','rating_id_B','games25_A','games25_B',
                      'rating_v51_A','rating_v51_B','role_model_A','role_model_B'):
            assert str(fresh[field])==str(row[field]),(u,v,field,row[field],fresh[field])


def player_descriptors(meta,cells,risk, pairs178):
    ids178 = {x['rating_id_'+suffix] for x in pairs178 for suffix in 'AB'}
    selected = []
    for r,p in meta.items():
        keys = [k for k in rules if (r,k) in cells]
        vals = [cells[r,k] for k in keys]
        support = [c['reliability'] for c in vals if c['grade']!='E' and not c['extra51']]
        base = cells[r,'g_glove' if p['position']=='G' else 'passing']['base']
        selected.append(dict(rating_id=r,league=p['league'],position=p['position'],name=p['name'],id=p['id'],
                             games=p['games'],toi=p['toi'],status=p['status'],level=p['before'],
                             usage=p['usage'],role=p['role'],nhl_risk=int(r in risk),group178=int(r in ids178),
                             base4=base,whole_reconstruction=int(p['synthetic']),missing=p['grades51'].count('E'),
                             n_fields=len(set.union(*(c['fields'] for c in vals))),
                             prior_mix4=f(np.mean(support)) if support else None,
                             raw_sd=f(np.std([c['raw51'] for c in vals])),
                             merged_inputs=' | '.join(k+'='+cells[r,k]['grade']+' '+cells[r,k]['features51']
                                                      for k in keys if k in ('coordination','composure','recovery','leadership',
                                                          'g_recovery','g_glove','g_blocker','g_composure','g_balance','g_lateral'))))
    for title,keep in [('risk',lambda p:p['nhl_risk']),('full',lambda p:p['league']=='NHL' and p['position']!='G' and p['games']>=30),
                       ('few',lambda p:p['league']=='NHL' and p['position']!='G' and p['games']<10 and not p['nhl_risk'])]:
        g = [x for x in selected if keep(x)]
        print(title,len(g), Counter(x['status'] for x in g), 'Median personal fields, reliability, raw spread, E',
              np.median([[x['n_fields'],x['prior_mix4'] or 0,x['raw_sd'],x['missing']] for x in g],axis=0),
              'All-E',sum(x['whole_reconstruction'] for x in g),'distinct base',len(set(x['base4'] for x in g)))
    return selected


def definitions():
    if not NOTES.exists():
        return {}
    with NOTES.open(encoding='utf-8-sig',newline='') as stream:
        return {tuple(sorted([x['rating_id_A'],x['rating_id_B']])):x for x in csv.DictReader(stream,delimiter=';')}


def inspect(baseline=False):
    meta,cells = control_inputs()
    observations = {} if baseline else {(x['rating_id'],x['skill']):x for x in read('Skills6',OUT)}
    if not baseline:
        assert len(observations)==2175*24+253*17
    expected = definitions()
    samples = {(x['first'],x['second']) for x in read('ProfileExamples')
               if (x['position'],x['usage']) in (('F','lower'),('G','upper'))}
    entries, details = {}, []
    alternate, strata_rows, masks = [], [], []
    total = defaultdict(Counter)
    pairs_all = []
    for lg in ('KHL','VHL','NHL'):
        for pos in ('F','D','G'):
            ids = sorted(r for r,x in meta.items() if x['league']==lg and x['position']==pos)
            p = [meta[r] for r in ids]
            keys = [k for k in rules if k.startswith('g_')==(pos=='G')]
            raw = {k:np.array([cells[r,k]['raw51'] for r in ids]) for k in keys}
            marks = {k:np.array([cells[r,k]['before'] for r in ids],float) for k in keys}
            assert all(np.array_equal(np.floor(v+.5),marks[k]) for k,v in raw.items())
            ref = np.array([x['before100'] for x in p])
            a,b = np.where(np.triu(abs(ref[:,None]-ref[None,:])<=200,k=1))
            candidates = ('G18','G17move','G17','G16') if pos=='G' else ('S25','S24')
            variants = {k:trial(marks,k) for k in candidates}
            assert all(len(v)==int(k[1:3]) for k,v in variants.items())
            values = dict(raw_v51=raw,v51=marks,trial=trial(marks),**variants)
            values['raw_trial'] = trial(marks,operations=15)
            values['raw_trial_from_raw'] = trial(raw,operations=15)
            values['raw_once'] = trial(raw,variant='G17' if pos=='G' else 'S24',operations=15)
            if not baseline:
                for stage in ('reduced','raw_reduced','v6','raw_v6'):
                    values[stage] = {k:np.array([observations[r,k]['raw6' if stage=='raw_v6' else stage] for r in ids],float) for k in values['trial']}
                    assert all(np.isfinite(v).all() and v.min()>=1 and v.max()<=99 for v in values[stage].values())
                for stage in ('reduced','v6'):
                    assert all(np.all(v==np.rint(v)) for v in values[stage].values())
            data = diagnostics(p,a,b,values)
            d = {k:v['distance'] for k,v in data.items()}
            for cohort,mask in cohort_masks(p,a,b):
                if not mask.any():
                    continue
                for stage in (['v51','trial'] if baseline else STAGES):
                    counter = statistics(data,stage,mask)
                    if cohort!=ALL:
                        counter.pop('exact_any_level',None)
                    for league in (lg,ALL):
                        for position in (pos,ALL):
                            total[league,position,cohort,stage].update(counter)
            n = len(a)
            for variant in ('v51','trial',*candidates):
                metrics = statistics(data,variant,np.ones(n,bool))
                alternate.append(ratios(dict(league=lg,position=pos,variant=variant,axes=len(values[variant]),**metrics)))
            if not baseline:
                n_common, common = compact_support(keys,ids,cells,a,b,values)
                strata_rows.extend(strata(p,a,b,data))
                for stage in ('v51','reduced','v6'):
                    valid = n_common>=3
                    masks.append(dict(league=lg,position=pos,stage=STAGES[stage],pairs=n,
                                      comparable=int(valid.sum()),median_axes=f(np.median(n_common[valid])),
                                      lt2=int((common[stage]<2).sum()),lt25=int((common[stage]<2.5).sum())))
            crossings = (d['trial']<2.5)&(d['v51']>=2.5) | (d['trial']<2)&(d['v51']>=2)
            examples = np.zeros(n,bool)
            for source,partner in samples:
                if source in ids:
                    hit = ((a==ids.index(source))&(b==ids.index(partner)))|((a==ids.index(partner))&(b==ids.index(source)))
                    assert hit.sum()==1
                    examples |= hit
            for source in TARGETS:
                if source not in ids:
                    continue
                j = ids.index(source)
                keep = np.flatnonzero((a==j)|(b==j))
                if len(keep):
                    t = min(keep,key=lambda t:(p[a[t]]['role']!=p[b[t]]['role'],abs(ref[a[t]]-ref[b[t]]),d['v51'][t]))
                    examples[t] = True
                else:
                    print('No pair in fixed cohort',source)
            chosen = np.flatnonzero(crossings|examples)
            contributions = attribution(marks,a[chosen],b[chosen])
            for w,t in enumerate(chosen):
                i,j = a[t],b[t]
                r = ids[i],ids[j]
                if r in expected and expected[r]['rating_id_A']!=ids[i]:
                    i,j = j,i
                if r not in expected and ((ids[j],ids[i]) in samples or (not expected and p[j]['display51']>p[i]['display51'])):
                    i,j = j,i
                numeric = {k:v[t] for k,v in d.items()}
                effects = {k:z[w] for k,z in contributions.items()}
                if baseline:
                    x = dict(league=lg,position=pos,new_lt_2_5=int(d['trial'][t]<2.5<=d['v51'][t]),
                             new_lt_2=int(d['trial'][t]<2<=d['v51'][t]),distance_v51=f(d['v51'][t]),distance_trial=f(d['trial'][t]),
                             high=int(max(p[i]['display51'],p[j]['display51'])>=80),driver=min(effects,key=effects.get))
                    for suffix,s in [('A',p[i]),('B',p[j])]:
                        for key,field in [('rating_id','rating_id'),('games25','games'),('rating_v51','display51'),('role_model','role')]:
                            x[key+'_'+suffix] = s[field]
                else:
                    extra = {}
                    for stage in STAGES:
                        rd = data[stage]['role_d'][t]
                        extra['role_distance_'+stage] = f(rd) if np.isfinite(rd) else None
                    for stage,dd in common.items():
                        extra['common_distance_'+stage] = f(dd[t]) if np.isfinite(dd[t]) else None
                    x = case(p[i],p[j],cells,numeric,effects,values,i,j,n_common[t],extra)
                if crossings[t]:
                    entries[r]=x
                if examples[t] or (crossings[t] and (x['high'] or max(p[i]['games'],p[j]['games'])>=10 and lg=='NHL' and pos!='G')):
                    details.append(x)
            if baseline:
                continue
            for t,(i,j) in enumerate(zip(a,b)):
                row = dict(league=lg,position=pos,rating_id_A=ids[i],rating_id_B=ids[j],
                           same_role=int(p[i]['role']==p[j]['role']),common_axes=int(n_common[t]),
                           delta100=abs(p[i]['before100']-p[j]['before100']))
                for k,v in d.items():
                    row[k]=f(v[t])
                for k in STAGES:
                    rd = data[k]['role_d'][t]
                    row['role_'+k] = f(rd) if np.isfinite(rd) else None
                    row['cross5_'+k] = int(data[k]['cross'][t])
                    row['bin_'+k] = int(v_bin(d[k][t]))
                for k,v in common.items():
                    row['supported_'+k] = f(v[t]) if np.isfinite(v[t]) else None
                pairs_all.append(row)
    risk = checks(list(entries.values()))
    compare(expected,entries)
    people = player_descriptors(meta,cells,risk,list(entries.values()))
    print('Trial drivers',Counter(x['driver'] for x in entries.values()))
    print('Control',total[ALL,ALL,ALL,'v51'])
    print('Trial',total[ALL,ALL,ALL,'trial'])
    for lg,n in [(ALL,115945),('KHL',18895),('VHL',38206),('NHL',58844)]:
        assert total[lg,ALL,ALL,'v51']['pairs']==n
    for stage,near in [('v51',17),('trial',42)]:
        row = total[ALL,ALL,ALL,stage]
        assert row['lt2']==near and not row['exact_any_level']
    if baseline:
        return
    assert len(pairs_all)==115945
    summary = []
    for (lg,pos,cohort,stage),counter in total.items():
        if not counter['pairs']:
            continue
        row = ratios(dict(league=lg,position=pos,cohort=cohort,stage=STAGES[stage],**counter))
        for suffix in ('15','2','25'):
            assert row['lt'+suffix]==row['added'+suffix]+row['stayed'+suffix]
            assert total[lg,pos,cohort,'v51']['lt'+suffix]==row['left'+suffix]+row['stayed'+suffix]
        summary.append(row)
    summary.sort(key=lambda r:(r['cohort']!=ALL,r['cohort'],r['league']!=ALL,r['league'],r['position']!=ALL,r['position']))
    rows = [entries[k] for k in expected] if expected else list(entries.values())
    extra_rows = stat_evidence(details+rows,meta)
    dump('178',rows)
    dump('All',pairs_all)
    dump('Summary',summary)
    dump('Sensitivity',alternate)
    dump('Bands',strata_rows)
    dump('Common',masks)
    dump('Examples',details)
    dump('Players',people)
    dump('Evidence',extra_rows)
    public_report(summary,alternate,rows,strata_rows,masks,people,cells,pairs_all)
    print('Reduced',total[ALL,ALL,ALL,'reduced'])
    print('v6',total[ALL,ALL,ALL,'v6'])
    print('Summary rows',len(summary), 'Selected pairs', len(details))



def stat_evidence(details,meta):
    """Attach opportunities to examples. Empty volume stays missing."""
    sample = set(TARGETS)|{x['rating_id_'+k] for x in details for k in 'AB'}
    result = {r:dict(rating_id=r,name=meta[r]['name'],position=meta[r]['position'],league=meta[r]['league'],
                     games_51=meta[r]['games'],toi_51=meta[r]['toi'],source='',comment='') for r in sorted(sample)}
    for table in ('SeasonPanel','SpeedPanel','NHLBlocks'):
        for x in read(table):
            r = x['rating_id']
            if r not in sample or x['stage']!='REG' or x['season']!=2025 or x.get('league')!=meta[r]['league']:
                continue
            t = result[r]
            if table=='SeasonPanel':
                for metric in ('blocks','block_seconds','attempts','complete','draws','wins'):
                    exposure = dict(blocks='block_seconds',complete='attempts',wins='draws').get(metric,metric)
                    if x[exposure]:
                        t[metric]=x[metric]
                t['source'] = x['source_id']
                t['url'] = x['url']
            elif table=='SpeedPanel':
                t['adjusted_p90']=x['adjusted_p90']
                t['speed_games']=x['games']
                t['speed_url']=x['url']
            else:
                for k in ('blocks','block_seconds'):
                    t[k]=t.get(k,0)+x[k]
                t['source']=x['source_id']
                t['url_'+('first' if x['part']=='Oct-Dec' else 'second')]=x['url']
    for table in ('strength','vhl'):
        for x in read(table,HERE.parent/'local/goalies'):
            r = x['rating_id']
            if r not in sample or x['stage']!='REG' or x['season']!=2025 or x['league']!=meta[r]['league']:
                continue
            if table=='strength' and x['situation']!='evenStrength':
                continue
            t = result[r]
            t['situation'] = 'Равные составы' if table=='strength' else 'Матчи с полными данными'
            t['shots']=t.get('shots',0)+x['shots']
            t['goals']=t.get('goals',0)+x['goals']
            t['n_games']=t.get('n_games',0)+1
            t['source']=x['source_id']
            t.setdefault('url',x.get('url') or ('https://api-web.nhle.com/v1/gamecenter/'+x['game']+'/boxscore'))
    for x in read('season',HERE.parent/'local/goalies'):
        r=x['rating_id']
        if r not in sample or x['stage']!='REG' or x['season']!=2025 or x['league']!='KHL' or meta[r]['league']!='KHL':
            continue
        t=result[r]
        t['khl_checked_shots']=t.get('khl_checked_shots',0)+x['shots']
        t['khl_checked_goals']=t.get('khl_checked_goals',0)+x['goals']
        t['khl_shots_source']='PS-G03'
    for x in read('players',HERE.parent/'local/nhlrisk'):
        r=x['rating_id']
        assert r in result and x['verified_gp']==meta[r]['games']
        t=result[r]
        t['verified_nhl_games']=x['verified_gp']
        t['other_leagues_25']=x['other25']
        t['shift_nhl']=x['shifts']
        t['ahl25']=x['ahl_gp25']
    for t in result.values():
        pieces = []
        if 'verified_nhl_games' in t:
            if t['verified_nhl_games']==0:
                pieces.append('НХЛ без выходов в регулярке по протоколам')
                if t['other_leagues_25']:
                    pieces.append(t['other_leagues_25'])
            elif t['shift_nhl']:
                pieces.append(f"Смен в НХЛ {t['shift_nhl']}")
                if t['ahl25']:
                    pieces.append(f"Матчей в АХЛ {t['ahl25']}")
        if t.get('khl_checked_shots'):
            pieces.append(f"Полные матчи с картой. Пропущено {t['khl_checked_goals']} из {t['khl_checked_shots']}")
        if t.get('shots'):
            pieces.append(f"{t['situation']}. Пропущено {t['goals']} из {t['shots']}. Матчей в срезе {t['n_games']}")
        if t.get('block_seconds'):
            pieces.append(f"Блоки {t['blocks']} за {t['block_seconds']/60:.0f} мин")
        if t.get('attempts'):
            pieces.append(f"Пас {t['complete']}/{t['attempts']}")
        if t.get('speed_games'):
            pieces.append(f"P90 {t['adjusted_p90']:.2f} км/ч. Матчей {t['speed_games']}".replace('.',',',1))
        t['comment']='. '.join(pieces) or 'Нет сопоставимого ряда в этом срезе'
    for pair in details:
        for ab in 'AB':
            pair['observation_'+ab]=result[pair['rating_id_'+ab]]['comment']
    return result.values()


def public_report(summary,alternate,rows,strata_rows,masks,people,cells,pairs_all):
    # Only aggregate metrics leave local/. The 178 input IDs and personal examples remain private.
    def by(l=ALL,p=ALL,c=ALL,k='v6'):
        return next(r for r in summary if (r['league'],r['position'],r['cohort'],r['stage'])==(l,p,c,STAGES[k]))
    def counts(k):
        n = Counter()
        for row in alternate:
            if row['variant']==k:
                n.update({key:row[key] for key in ('pairs','lt15','lt2','lt25')})
        return n
    def pct(a,b):
        return f'{a*100/b:.3f}%'.replace('.',',') if b else '—'
    def num(x):
        return f'{x:,}'.replace(',',' ')
    doc = ['# G3.4.4 · Сходство профилей до и после сокращения',
        '',
        'Сравниваются одни и те же 115 945 неупорядоченных пар в пределах стартовой лиги и амплуа. Разница исходной силы не превышает 200 сотых. Расстояние равно стандартному отклонению разностей по всем видимым навыкам с делением на число навыков. Равномерный сдвиг профиля вычитается. Пороги строгие, сравнение выполняется до округления дистанции. Пары с общими участниками зависимы. Доли описывают эту выборку.',
        '',
        '## Что изменило форму карточки',
        '',
        '| Состояние | <1,5 | <2 | <2,5 | Вошли / вышли <2 | Вошли / вышли <2,5 | Полные дубли |',
        '|---|---:|---:|---:|---:|---:|---:|']
    for k in STAGES:
        r = by(k=k)
        doc.append(f"| {r['stage']} | {r['lt15']} | {r['lt2']} | {r['lt25']} | {r['added2']} / {r['left2']} | {r['added25']} / {r['left25']} | {r['exact_any_level']} |")
    doc += ['', 'Входы и выходы считаются относительно v5.1. Дубли проверены дополнительно и без ограничения на силу. Сокращение использует данные v5.1 и окончательные веса v6. Расчёт с обновлёнными наблюдениями меняет только статистическую часть.',
            '',
            '| Состояние | До округления <2 | После <2 | Вошли / вышли при округлении | До округления <2,5 | После <2,5 | Вошли / вышли при округлении |',
            '|---|---:|---:|---:|---:|---:|---:|']
    for k in ('v51','reduced','v6'):
        r=by(k=k)
        doc.append(f"| {r['stage']} | {r['raw_lt2']} | {r['lt2']} | {r['round_in2']} / {r['round_out2']} | {r['raw_lt25']} | {r['lt25']} | {r['round_in25']} / {r['round_out25']} |")
    u = sum(x['v6']>x['reduced'] for x in pairs_all)
    z = sum(x['v6']<x['reduced'] for x in pairs_all)
    doc += ['',f'Сами новые наблюдения увеличили расстояние у {num(u)} пар и уменьшили у {num(z)}. Здесь сравниваются дистанции по целым навыкам с точностью выгрузки до восьми знаков.']
    for b in (1.5,2,2.5):
        h = (1.5,2,2.5).index(b)+1
        entry = sum(x['bin_reduced']>=h>x['bin_v6'] for x in pairs_all)
        exit_ = sum(x['bin_reduced']<h<=x['bin_v6'] for x in pairs_all)
        doc.append(f"При пороге {str(b).replace('.',',')} вошли {entry}, вышли {exit_}.")
    doc += ['','## Доли внутри одинаковых групп','',
            'Все выборки заданы по v5.1. «Нижние звенья» — оба полевых в нижней трети по минутам за игру при десяти и более матчах. Резерв по заявке помечен только в НХЛ. Верхние 5% считаются в лиге и амплуа. Показаны пары ближе 2,5 и итоговая доля таких пар.',
            '', '| Группа | Пар | v5.1 | Проба | Сокращение | v6 | Доля v6 | Вошли / вышли против v5.1 |',
            '|---|---:|---:|---:|---:|---:|---:|---:|']
    for row in summary:
        if row['stage']!='v6':
            continue
        lg,pos,c=row['league'],row['position'],row['cohort']
        if c!=ALL and (lg!=ALL or pos!=ALL):
            continue
        label = c if lg==pos==ALL else ' · '.join(v for v in (lg,pos) if v!=ALL)
        n = ' | '.join(str(by(lg,pos,c,k)['lt25']) for k in STAGES)
        doc.append(f"| {label} | {num(row['pairs'])} | {n} | {pct(row['lt25'],row['pairs'])} | {row['added25']} / {row['left25']} |")
    v=by()
    doc += ['',f"У {v['same_role_lt25']} из {v['lt25']} близких пар v6 совпала ведущая роль по v5.1. У {v['close_role_far']} таких пар расстояние только по навыкам этой роли достигает 2,5. У {v['close_cross5']} близких пар каждый игрок опережает другого хотя бы по одному навыку минимум на пять баллов. Сравнение роли использует одинаковый набор сохранившихся видимых ключей с положительным весом исходной роли. Для вратарской нагрузки остаются два ключа, поэтому малая дистанция по ним сама по себе малоинформативна.",
            '', '### Общие основания у двух игроков',
            '', 'Для проверки берутся оставшиеся ключи с тем же именем и хотя бы одним общим признаком в v5.1. Оценки E, габариты и экспертные ярлыки исключены. Максимальное паросочетание оставляет каждому признаку максимум один голос. Для смешанных навыков используется поддержка ведущего исходного ключа. Выбор осей закреплён до v6. Минимум — три оси. Разные признаки могут происходить из одной игры.','',
            '| Лига и амплуа | Сравнимых пар | Медиана осей | <2,5 в v5.1 | <2,5 при сокращении | <2,5 в v6 |','|---|---:|---:|---:|---:|---:|']
    for r in masks:
        if r['stage']!='v6':
            continue
        lg,pos=r['league'],r['position']
        vals = [str(x['lt25']) for x in masks if x['league']==lg and x['position']==pos]
        doc.append(f"| {lg} · {pos} | {num(r['comparable'])} | {r['median_axes']:g} | "+' | '.join(vals)+' |')
    doc += ['', '## Воспроизведение пробной схемы и альтернативы',
            '',
            'Проба берёт целые v5.1. Концентрация получает 25% самообладания, манёвренность и приём получают по 25% координации. Руки поровну. Из баланса 25% подмешано в боковое перемещение при сохранении самого баланса. Удалены лидерство, восстановление и компоненты, вошедшие в объединения. Применяется numpy.rint с округлением середины к чётному. Столбец raw_trial в PairsAll относится к ещё не округлённым объединениям этих целых. Все альтернативы в следующей таблице используют те же начальные значения и правило округления. Они предназначены для оценки чувствительности.',
            '',
            '| Вариант | Пар | <1,5 | <2 | <2,5 |','|---|---:|---:|---:|---:|']
    for k,name in [('S25','25 · отдельная координация'),('S24','24 · проба'),('G18','18 · отдельные баланс и самообладание'),('G17','17 · отдельный баланс без повтора'),('G17move','17 · баланс в боковом, отдельное самообладание'),('G16','16 · оба объединения')]:
        r=counts(k)
        doc.append(f"| {name} | {num(r['pairs'])} | {r['lt15']} | {r['lt2']} | {r['lt25']} |")
    for k in ('coordination','g_composure','g_balance','g_glove','g_blocker','g_lateral'):
        source = [x for x in cells.values() if x['skill']==k]
        supported = [x for x in source if x['fields']]
        unique = [x for x in supported if x['fields']-set().union(*(cells[x['rating_id'],j]['fields'] for j in rules if j!=k and (x['rating_id'],j) in cells))]
        if k=='coordination':
            assert len(supported)==864 and not unique
        if k=='g_composure':
            assert len(supported)==141 and not unique
        if k in ('g_balance','g_glove','g_blocker'):
            assert not supported
        if k=='g_lateral':
            assert len(supported)==83
    doc += ['', 'Из 2 175 полевых у 864 есть исходные признаки координации. Все они повторяются в других навыках. Чаще всего это прицеливание и подставления (807 игроков). Отдельного теста обработки неудобной передачи нет. У 141 вратаря с признаками самообладания источником служат меньшинство или буллиты, уже учтённые в иных навыках. Сохранение отдельного ключа пока не добавляет измерения.',
            '',
            'Ловушка, блин и баланс у всех 253 вратарей были подстановками E. На стороне броска нельзя основывать вывод о конкретной руке. У 83 есть косвенная опора бокового перемещения. Баланс нужен в роли один на один, где его исходный вес 14 против 8 у бокового перемещения. Склейка переносила бы результат по поперечным угрозам на восстановление стойки. Вариант 24/17 разделяет эти действия. Меньшее число близких пар на 18 осях не подтверждает независимость дополнительного навыка.',
            '',
            '## Почему возникли 178 переходов',
            '',
            'Воспроизведено 162 новых пары по порогу 2,5 и 26 по порогу 2. Совпадают 10, всего 159 разных игроков. В пробе среди новых по порогу 2,5 одна карточка или обе достигают 80 в девяти парах. В восьми из них оба игрока вратари. Десятая пара 80+ добавляется только по более строгому порогу. В Pairs178 сохранены оба флага и дистанции. При наличии исходного перечня проверены все строки.',
            '',
            'Дистанция пересчитана для всех подмножеств пяти операций. Вклад операции равен её среднему предельному эффекту по 120 возможным порядкам. Сумма вкладов воспроизводит переход от v5.1 к пробе. Отрицательный вклад означает сближение. Причины описывают формулу и её размерность, они не дают оценки реального мастерства.',
            '',
            '| Самый большой вклад в сближение | Полевые | Вратари | Все |','|---|---:|---:|---:|']
    for driver,n in Counter(x['driver'] for x in rows).most_common():
        g=sum(x['driver']==driver and x['position']=='G' for x in rows)
        doc.append(f'| {driver} | {n-g} | {g} | {n} |')
    doc += ['', 'Для разбора перехода от пробы к сокращённой базе у каждой пары записан также последовательный расчёт. Вначале отменено округление объединений пробы, возвращены дробные исходные значения, исключено повторное влияние баланса, применены окончательные веса и ограничения происхождения, затем навыки округлены. Вклады transition зависят от указанного порядка. Их сумма равна изменению дистанции до применения дополнительной статистики. Разница после её применения хранится отдельно в delta_stats.',
            '', '## Нагрузка и сходство в НХЛ', '',
            'Среди 75 полевых из 113 новых пар 71 числится в резерве, двое на скамейке и двое в основе. Все 75 имеют индивидуальные данные хотя бы для одного навыка. Нейтральная основа передачи v4 принимает 37 значений. Единственная общая карточка резерва не воспроизводится. Общая формула v4 при малой нагрузке сжимает часть отклонений к ориентиру. В этом сравнении не применялись повторная нормализация и случайные поправки. Проверка 75 ID по протоколам подтвердила число выходов в регулярке НХЛ. У всех 24 с нулём есть практика в других лигах. Отсутствие общей шкалы игрового времени и уровня соперников ограничивает перенос этих показателей.',
            '',
            'В таблице приведены медианы по игрокам. Надёжность — средний по игроку коэффициент из SkillTrace v4 для несинтетических навыков без поздней замены, где малый объём сокращает вклад отклонения. Это внутренний вес, не вероятность правильности оценки. Группа риска выбрана по сходству, сравнение описательное.',
            '', '| Выборка | Игроков | Разных признаков | Вес v4 | Разброс исходных навыков | Подстановки E |','|---|---:|---:|---:|---:|---:|']
    for label,check in [('Все из 113 пар',lambda x:x['nhl_risk']),('Из 113, до 10 игр',lambda x:x['nhl_risk'] and x['games']<10),('Прочие, до 10 игр',lambda x:not x['nhl_risk'] and x['games']<10),('30+ игр',lambda x:x['games']>=30)]:
        g=[x for x in people if x['league']=='NHL' and x['position']!='G' and check(x)]
        a=[np.median([x[k] for x in g if x[k] is not None]) for k in ('n_fields','prior_mix4','raw_sd','missing')]
        doc.append(f'| {label} | {len(g)} | {a[0]:g} | {a[1]:.3f} | {a[2]:.2f} | {a[3]:g} |'.replace('.',','))
    doc += ['', 'Одинаковые интервалы целой силы шириной пять баллов и игр за 2025/26 дополнительно ограничивают сравнение. Ниже только полевые НХЛ. В каждом диапазоне суммируются пары внутри одного амплуа и одного интервала силы. Полная разбивка по силе, позиции и лиге сохранена в PairsBands.',
            '', '| Игр | Пар | <2,5 в v5.1 | В пробе | При сокращении | В v6 | Доля v6 |','|---|---:|---:|---:|---:|---:|---:|']
    for games in ('0','1–9','10–29','30+'):
        sub=[x for x in strata_rows if x['position']!='G' and x['league']=='NHL' and x['games']==games]
        n=sum(x['pairs'] for x in sub if x['stage']=='v6')
        vals=[sum(x['lt25'] for x in sub if x['stage']==k) for k in STAGES.values()]
        doc.append(f'| {games} | {num(n)} | '+' | '.join(map(str,vals))+' | '+pct(vals[-1],n)+' |')
    doc += ['','## Воспроизведение','',
            'После формирования Skills6 выполнить из research/skills6 команду `python -B pairs/run.py`. Параметр `--baseline` проверяет только исходную схему и перечень без записи. Требуются NumPy, локальные таблицы PlayerSources v2.1, SkillRules и SkillTrace из PlayerSkills v4, strength, season и vhl из модуля goalies, локальный players модуля nhlrisk. Если локальный перечень отсутствует, переходы вычисляются заново. Отбор и коэффициенты остаются прежними.',
            '',
            'В PairsAll значения bin равны 0 для расстояний меньше 1,5, далее 1 для диапазона от 1,5 до 2, 2 для диапазона от 2 до 2,5, 3 для остальных. Они сохраняют точные переходы у границ. PairsExamples даёт именные разборы, PairsEvidence — связанные объёмы наблюдений. PairsPlayers показывает исходные признаки и индивидуальные ограничения. У одного лидера КХЛ среди защитников нет второй карточки в пределах двух баллов. Его наблюдения приведены отдельно без расширения порога.']
    (HERE/'README.md').write_text('\n'.join(doc)+'\n',encoding='utf8',newline='\n')

def v_bin(v):
    return 0 if v<1.5 else 1 if v<2 else 2 if v<2.5 else 3


if __name__=='__main__':
    inspect('--baseline' in sys.argv)
