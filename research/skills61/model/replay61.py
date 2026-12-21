"""Replay the three PlayerSkills 6.1 arms. All writes below skills61/local/model."""
from __future__ import annotations

import argparse
import csv
import hashlib
import importlib.util
import json
import math
import random
import sys
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np

HERE = Path(__file__).resolve().parents[1]
OUT = HERE / 'local/model'
ROOT = HERE.parents[2]
FOUR = ROOT / 'Research-PlayerSkills-v4/research/skills4'
FIVE = ROOT / 'Research-PlayerSkills-v5/research/skills5/local'
SIX = ROOT / 'Research-PlayerSkills-v6/research/skills6'
RAW = ROOT / 'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/raw/v1'
RC7 = ROOT / 'Work-042-RC7-Skills'
TABLES = SIX / 'local/tables'
V21 = ROOT / 'Research-PlayerSources-v21/research/player-sources-v21'
YEARS = (2021, 2022)
STAGES = ('base', 'fixed', 'full')
DEPENDENT = ('shot_block', 'positioning', 'stick_check')
if not __debug__:
    raise RuntimeError('Do not disable assertions')
sys.dont_write_bytecode = True
for folder in [FOUR/'local', SIX/'local/tables', SIX/'outputs/skills6', RAW, V21]:
    assert folder.is_dir(), folder
sys.path[:0] = [str(FOUR), str(SIX), str(V21)]
import model4 as m
import ratings as v6
from compare.raw51 import raw51

# Only read definitions from the release packer. Do not execute its CLI or build any game assets.
spec = importlib.util.spec_from_file_location('packer', RC7 / 'tools/Pack-RC7.py')
packer = importlib.util.module_from_spec(spec)
spec.loader.exec_module(packer)


def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def read(path):
    with path.open(encoding='utf-8-sig') as f:
        yield from map(json.loads, f)


def frozen(name):
    return read(TABLES / f'{name}.jsonl')


def save_csv(name, rows):
    rows = list(rows)
    with (OUT / f'{name}.csv').open('w', encoding='utf-8-sig', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0]), lineterminator='\n')
        w.writeheader()
        w.writerows(rows)


def save_jsonl(folder, name, rows):
    path = folder / f'{name}.jsonl'
    with path.open('w', encoding='utf8', newline='\n') as f:
        for row in rows:
            f.write(v6.enc(row) + '\n')
    digest = sha(path)
    if folder.name == 'base':
        assert digest == packer.FROZEN[name], (name, digest)
    return digest


def integer(x):
    v = float(x)
    assert v.is_integer() and v >= 0
    return int(v)


def inputs(path):
    """Use PS-A05 player ID to select the observation, never a row number or a club."""
    orig = {}
    manifest = json.loads((RAW.parents[3] / 'sources.json').read_text('utf-8-sig'))
    for year in YEARS:
        file = RAW / f'{year}-{year+1}_skater_data.csv'
        assert sha(file) == next(t['sha256'] for t in manifest if t['file'] == file.name)
        with file.open(encoding='utf-8-sig') as f:
            for x in csv.DictReader(f):
                if not x['PlayerID']:
                    continue
                key = 'nhl'+x['PlayerID'], year
                assert key not in orig
                orig[key] = x
    selected, seen = {}, set()
    if path:
        with path.open(encoding='utf-8-sig', newline='') as f:
            delim = ';' if ';' in f.readline() else ','
            f.seek(0)
            for x in csv.DictReader(f, delimiter=delim):
                key = x['rating_id'], int(x['season'])
                assert key[1] in YEARS and x['confirmed'] in ('0','1'), key
                if x['confirmed'] == '0':
                    if key in orig:
                        assert key not in seen, key
                        seen.add(key)
                    continue
                assert key in orig and key not in seen, key
                seen.add(key)
                old, new = integer(x['old_blocks']), integer(x['new_blocks'])
                assert old == integer(orig[key]['Shots Blocked']), key
                if 'event_blocks' in x:
                    assert new == integer(x['box_blocks']) == integer(x['event_blocks']), key
                    assert integer(x['gp_ice']) == integer(x['gp_box']), key
                    assert integer(x['checked_games']) == integer(x['gp_box']) + integer(x['gp_zero']), key
                    if x['sec_sample']:
                        assert abs(float(x['sec_sample'])-integer(x['sec_box'])) <= max(30,integer(x['gp_box'])), key
                    if x['model_id']:
                        assert x['model_id']==m.rid(key[0]), key
                if old != new:
                    selected[key] = new
    return orig, selected


def make_bins(observations):
    bins = defaultdict(list)
    for (rid, year), x in observations.items():
        if x['n'] >= .48 * 145:
            bins[year, m.people[rid]['position']].append(x['rate'])
    assert len(bins) == 4 and all(len(b) >= 18 for b in bins.values())
    return {k: (float(np.median(b)), max(.32*1.5, float(np.std(np.clip(b, *np.percentile(b, [3,97]))))))
            for k, b in bins.items()}


def model_inputs(orig, selected, active):
    # Rebuild unrounded rates before computing medians. FeatureSamples keeps only six decimals.
    raw, _, seasons = m.collect(True)
    ctx = defaultdict(list)
    for (rid, _, _), s in seasons.items():
        ctx[rid].append(s)
    old = m.aggregate(raw)
    all_samples = {(i,s['lg'],s['year']):s for i, record in old.items()
                   for s in record.get('blocks60',(None,None,[]))[2]}
    expected = {(q['rating_id'],q['lg'],q['year']):{k:v for k,v in q.items() if k not in ('metric','rating_id')}
                for q in read(FOUR/'local/FeatureSamples.jsonl') if q['metric']=='blocks60'}
    assert expected == all_samples
    old_obs, new_obs, link, updated = {}, {}, {}, []
    for rid, year, lg, metric, value, n, ref, fresh, quality in raw:
        if metric != 'blocks60':
            continue
        if lg == 'NHL' and year in YEARS:
            source_id = ref.split('/')[0]
            key = source_id, year
            assert key not in link and (rid,year) not in old_obs and quality==1.
            assert m.rid(source_id) == rid
            link[key] = rid
            cnt = integer(orig[key]['Shots Blocked'])
            sec = round(n*60)
            assert cnt*3600/sec == value and n == sec/60
            new = selected.get(key, cnt)
            old_obs[rid,year] = dict(n=n,rate=value,blocks=cnt,source_id=source_id)
            value = new*3600/sec
            new_obs[rid,year] = dict(n=n,rate=value,blocks=new,source_id=source_id)
        updated.append((rid, year, lg, metric, value, n, ref, fresh, quality))
    assert len(link)==1625 and sum(r in active for r in link.values())==1208
    norms, revised = map(make_bins,(old_obs,new_obs))
    records = []
    for year, pos in sorted(norms):
        ids = [r for (r,y),x in old_obs.items() if y==year and m.people[r]['position']==pos]
        eligible = [r for r in ids if old_obs[r,year]['n'] >= .48*145]
        mu, sd = norms[year,pos]
        m1, s1 = revised[year,pos]
        records.append(dict(season=year,position=pos,total=len(ids),eligible=len(eligible),
                            external=sum(r not in active for r in eligible),
                            corrected=sum(old_obs[r,year]['blocks'] != new_obs[r,year]['blocks'] for r in eligible),
                            mu_old=mu,sd_old=sd,mu_new=m1,sd_new=s1))
    save_csv('norms',records)
    full_blocks = m.aggregate(updated)
    fixed, full = dict(old), dict(old)
    cohort = set(link.values())
    for rid in cohort:
        obs = old[rid]['blocks60'][2]
        new_samples = []
        for source in obs:
            year = source['year']
            if source['lg'] != 'NHL' or year not in YEARS:
                new_samples.append(source)
                continue
            mu, sd = norms[year,m.people[rid]['position']]
            old_rate = old_obs[rid,year]['rate']
            assert round(mu,5)==source['mu'] and round(sd,5)==source['sd']
            assert round(m.clamp((old_rate-mu)/sd),5)==source['z']
            assert round(min(source['n'],435)*.78**(2025-year),5)==source['eff']
            rate = new_obs[rid,year]['rate']
            new_samples.append(dict(source,value=round(rate,6),z=round(m.clamp((rate-mu)/sd),5)))
        den = sum(q['eff'] for q in new_samples)
        avg = sum(q['eff']*q['z'] for q in new_samples) / den
        fixed[rid] = dict(old[rid],blocks60=(avg,den/(den+145),new_samples))
        full[rid] = dict(old[rid],blocks60=full_blocks[rid]['blocks60'])
    arms = dict(base=old,fixed=fixed,full=full)
    index = {stage:{(r,s['year']):s for r in cohort for s in arm[r]['blocks60'][2]
                    if s['lg']=='NHL' and s['year'] in YEARS} for stage,arm in arms.items()}
    coverage = []
    for (sid,y), row in sorted(orig.items()):
        r = link.get((sid,y))
        match = r is not None
        sample = old_obs.get((r,y),{})
        stage = ('club' if r in active else 'outside_clubs') if match else 'not_in_model'
        coverage.append(dict(source_id=sid,season=y,rating_id=r,scope=stage,
                             position=m.people[r]['position'] if match else None,
                             eligible=int(match and sample['n']>=.48*145),original=row['Shots Blocked'],
                             revised=selected.get((sid,y),row['Shots Blocked']),direct=int((sid,y) in selected),
                             sec_archive=round(float(row['TOI'])*60) if row['TOI'] not in ('','-') else None,
                             sec_sample=round(sample['n']*60) if match else None,
                             eff=index['base'][r,y]['eff'] if match else None,
                             **{a+'_z':index[a][r,y]['z'] if match else None for a in STAGES}))
    save_csv('coverage',coverage)
    print('PS-A05', len(orig), 'eligible input rows',len(link),'fixed and used',len(set(link)&set(selected)))
    return arms, ctx, old_obs, new_obs, len(expected)


def recover(arms, ctx, cohort):
    checks = {(x['rating_id'],x['skill']):x['raw'] for x in read(FOUR/'local/SkillTrace.jsonl')}
    historical = raw51()
    assert len(historical) == 65960
    assert not set(DEPENDENT).intersection(x['skill'] for x in read(FIVE/'Changes.jsonl'))
    results = {}
    for branch in STAGES:
        rng = random.Random(34228)
        reproduced = 0
        y = {}
        for rid in sorted(set(map(m.rid,m.people))):
            metrics = arms[branch].get(rid,{})
            _, trace = m.estimate(rid,metrics,ctx[rid],rng)
            for k, (_,value,*_) in trace.items():
                if branch=='base' or rid not in cohort or k not in DEPENDENT:
                    assert checks[rid,k] == value, (rid,k)
                if rid in cohort and (rid,k) in historical and k in DEPENDENT:
                    raw = min(99.,max(1.,value))
                    if branch=='base':
                        assert raw == historical[rid,k], (rid,k)
                    y[rid,k] = value
                    if k=='stick_check':
                        assert trace[k][0]!='E' and value == checks[rid,k]
                reproduced += 1
        assert reproduced == len(checks)
        results[branch] = y
    print('v4 continuous values replayed',len(checks),'v5.1',len(historical))
    return historical, results, len(checks)


def nhl_step(q, cell, bounded):
    # v2.1: flag only a proposal that survives clipping and integer rounding.
    applied = min(99., max(1., bounded+(cell.get('proposal') or 0)))
    previous = math.floor(applied+.5) - math.floor(bounded+.5)
    assert previous in (-1,0,1)
    sign = previous
    for part in ('home','away','prior'):
        if (q[part+'_seconds'] or 0)<10800 or (q[part+'_rate']-q[part+'_median'])*sign<=0:
            sign = 0
    return previous, sign


def materialize(stage, historical, recalc, profiles, trace, metrics):
    rules = v6.rules()
    weight_rows = [dict(t, old=v6.enc(t['old']),new=v6.enc(t['new'])) for t in rules.values()]
    before = v6.idx(x for x in read(FIVE/'Profiles51.jsonl') if x['scope']=='1' and x['status']!='dated_UFA')
    hidden = v6.idx(frozen('Physiology6'))
    people = v6.idx(frozen('Ratings6'))
    base_cells = defaultdict(dict)
    for x in frozen('Skills6'):
        base_cells[x['rating_id']][x['skill']] = x
    old_cells = defaultdict(dict)
    for x in v6.read('Cells20'):
        old_cells[x['rating_id']][x['skill']] = x
    decisions = {v6.key(x):x for x in v6.read('Decisions')}
    nhl, ru = v6.idx(frozen('NHLContext')),v6.idx(frozen('RuPlayers'))
    data = defaultdict(list)
    data['Weights6'] = weight_rows
    caps = {p['rating_id']:round(p['base']*1000) for p in read(FIVE/'Potential51.jsonl') if p['rating_id']==p['id']}
    assert len(people)==2428 and set(people)==set(before)==set(profiles)==set(hidden)
    assert sum(r!=q['id'] for r,q in people.items())==15
    signs, changes = 0, Counter()
    for rid, profile in profiles.items():
        p, old = people[rid], before[rid]
        pos, league = p['position'], p['league']
        assert old['id']==profile['id']==p['id'] and p['position']==old['position']==profile['position']
        assert p['league']==old['league']==profile['league']
        initial = old_cells[rid]
        values = {k:historical[rid,k] for k in initial}
        marks = {k:int(old[k]) for k in initial}
        assert all(v6.rnd(values[k]) == marks[k] for k in initial)
        w0, weights = rules[pos]['old'], rules[pos]['new']
        assert v6.rnd(100*v6.score(marks,w0))==int(old['overall100'])
        rows, raw_reduced, reduced, new_values, new = [], {}, {}, {}, {}
        for skill in v6.kept(initial):
            baseline = base_cells[rid][skill]
            a, b = v6.origins(skill)[0], v6.origins(skill)[-1]
            dec = decisions[rid,a]
            share, reason = v6.blend(skill,pos,w0,initial)
            fr = (1-share)*values[a]+share*values[b]
            adjust, note = v6.convert(dec,ru,nhl)
            raw_reduced[skill], reduced[skill] = fr, v6.rnd(fr)
            value = recalc.get((rid,skill),fr)
            bounded = min(99., max(1.,value))
            if (rid,skill) in recalc:
                assert a==b==skill and share==0
            if league=='NHL' and skill=='shot_block' and rid in nhl:
                previous, sign = nhl_step(nhl[rid],dec,bounded)
                if stage=='base':
                    assert previous==nhl[rid]['previous_delta'] and sign==adjust
                if sign!=adjust:
                    signs += 1
                    # Re-evaluate the v2.1 cap gate before applying the same evidence checks.
                    note = 'Изменилось прохождение ограничителя v2.1 при пересчёте личных блоков.'
                adjust = sign
            new_values[skill] = min(99,max(1,bounded+adjust))
            new[skill] = v6.rnd(new_values[skill])
            delta = new[skill]-reduced[skill]
            row = dict(baseline, before=marks[a], secondary=marks[b] if a!=b else None,
                       raw51=values[a],secondary_raw=values[b] if a!=b else None,
                       secondary_share=share,raw_reduced=fr,reduced=reduced[skill],
                       raw6=new_values[skill],v6=new[skill],merge=int(skill in v6.MERGE),
                       merge_delta=reduced[skill]-marks[a],delta=delta,
                       weight=weights.get(skill,0)/sum(weights.values()),
                       impact=round(delta*weights.get(skill,0)/sum(weights.values()),6),
                       grade=initial[a]['grade'],base_rule=reason)
            if note and league=='NHL' and skill=='shot_block' and rid in nhl and adjust!=nhl[rid]['shot_block_sign']:
                row['note']=note
                row['source_id']='PS-N7 PS-A05' if adjust else dec.get('source_id')
                row['url2']=nhl[rid]['prior_url'] if adjust else dec.get('url2')
                row['confidence']='низкое' if adjust or row['gap'] or row['grade']=='D' else 'v5.1 '+row['grade']
            if new[skill]!=p[skill]:
                assert skill in ('shot_block','positioning') and rid in trace and pos!='G'
                if stage=='fixed':
                    assert trace[rid]['direct']
                changes[skill]+=1
            if rid in trace and skill=='shot_block':
                trace[rid][stage+'_signal']=math.prod(metrics[rid]['blocks60'][:2])
                trace[rid][stage+'_raw']=value
                trace[rid][stage+'_cap']=bounded
                trace[rid][stage+'_step']=adjust
                trace[rid][stage+'_raw6']=new_values[skill]
            rows.append(row)
        assert list(new)==(packer.GOALIES if pos=='G' else packer.SKATERS)
        assert all(1<=n<=99 for n in new.values())
        data['Skills6'].extend(rows)
        rec='g_recovery' if pos=='G' else 'recovery'
        data['Physiology6'].append(dict(rating_id=rid,key=rec,value=marks[rec],grade=initial[rec]['grade']))
        roles=[]
        for role,rule in rules.items():
            if pos not in rule['positions']:
                continue
            ww=rule['new']
            points = {rec:marks[rec],**new}
            a=v6.score(marks,rule['old'])
            b=v6.score({rec:marks[rec],**reduced},ww)
            c=v6.score(points,ww)
            assert v6.rnd(100*c)==packer.score(points,{k:int(2*v) for k,v in ww.items()})
            roles.append(dict(rating_id=rid,role=role,label=rule['label'],kind=rule['kind'],score51=round(a,4),
                              reduced=round(b,4),v6=round(c,4),score100=v6.rnd(100*c),display=v6.rnd(c)))
        data['Roles6'].extend(roles)
        mid=v6.rnd(100*v6.score(reduced,weights))
        overall100=v6.rnd(100*v6.score(new,weights))
        overall=(overall100+50)//100
        assert next(x['score100'] for x in roles if x['role']==pos)==overall100
        tactic=max((x for x in roles if x['kind']=='tactic'),key=lambda x:x['v6'])['label']
        diff=[u for u in rows if u['delta']]
        strengths=sorted(new,key=lambda k:-new[k])
        lows=strengths[-3:]
        desc=' · '.join(f"{u['label']} {u['reduced']}→{u['v6']}" for u in diff)
        loss=' '.join(k for k in profile['special_skills'].split() if k not in new or new[k]<marks[k])
        data['Profiles6'].append(dict(profile,tactic6=tactic,lost_special=loss,
            overall51=int(old['overall100'])/100,reduced=mid/100,exact6=overall100/100,
            overall=overall,overall100=overall100,display_reduced=(mid+50)//100,raw_overall51=v6.score(values,w0),
            raw_reduced=v6.score(raw_reduced,weights),raw6=v6.score(new_values,weights),
            rounding6=overall100/100-v6.score(new_values,weights),edits=len(diff),changes=desc,
            strengths=' · '.join(base_cells[rid][k]['label'] for k in strengths[:3]),
            lows=' · '.join(base_cells[rid][k]['label'] for k in lows[:3])))
        data['Ratings6'].append(dict(p,overall100=overall100,overall=overall,**new))
        data['MigrationFlags'].append(dict(rating_id=rid,conflict51=int(int(old['overall100'])*10>caps[rid]),
                                          conflict6=int(overall100*10>caps[rid])))
        if rid in trace:
            for field, v in [('block',new['shot_block']),('positioning',new['positioning']),
                             ('stick_check',new['stick_check']),('overall100',overall100),
                             ('overall',overall),('tactic',tactic)]:
                trace[rid][stage+'_'+field]=v
    assert len(data['Skills6'])==56501 and len(data['Roles6'])==38263
    folder=OUT/stage
    folder.mkdir(exist_ok=True)
    digests={name:save_jsonl(folder,name,data[name]) for name in packer.FROZEN}
    assert all(digests[name]==packer.FROZEN[name] for name in ('Physiology6','Weights6'))
    print(stage, 'changes',dict(changes),'changed signs',signs)
    return dict(hashes=digests,changed=dict(changes),changed_signs=signs)


def stage_of(row, stage):
    def same(k):
        return row['base_'+k]==row[stage+'_'+k]
    if same('signal'):
        return 'Нет прямой поправки' if not row['direct'] and stage=='fixed' else 'Сигнал совпал после нормировки и ограничения z'
    if same('raw'):
        return 'До округления навык совпал'
    if same('cap'):
        return 'Граница 1–99 до поправки v6'
    if same('raw6'):
        return 'Поправка v6 и граница 1–99'
    if same('block'):
        return 'Округление навыка'
    if same('overall100'):
        return 'Сила в сотых совпала'
    if same('overall'):
        return 'Округление силы'
    return 'Изменился рейтинг'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('corrections',type=Path,help='CSV rating_id,season,old_blocks,new_blocks,confirmed')
    args=parser.parse_args()
    OUT.mkdir(exist_ok=True,parents=True)
    for name,digest in packer.FROZEN.items():
        assert sha(TABLES/(name+'.jsonl'))==digest, name
    profiles=v6.idx(frozen('Profiles6'))
    orig, selected=inputs(args.corrections)
    arms, ctx, old, updated, n_samples=model_inputs(orig,selected,profiles)
    ids=sorted({rid for rid,year in old if rid in profiles})
    assert len(ids)==654
    historical, results, replayed=recover(arms,ctx,{r for r,y in old})
    trace={}
    for rid in ids:
        p=profiles[rid]
        sid,={x['source_id'] for (r,y),x in old.items() if r==rid}
        change=[updated[rid,y]['blocks']-old[rid,y]['blocks'] if (rid,y) in old else 0 for y in YEARS]
        trace[rid]=dict(rating_id=rid,source_id=sid,id=p['id'],name=p['name'],league=p['league'],
                        position=p['position'],direct=int(any(change)),changes21=change[0],changes22=change[1])
    summary=dict(loaded=len(orig),corrections=len(selected),samples=n_samples,replayed=replayed,
                 players=len(ids),direct=sum(x['direct'] for x in trace.values()),sha256=sha(args.corrections))
    for branch in STAGES:
        summary[branch]=materialize(branch,historical,results[branch],profiles,trace,arms[branch])
    for event in trace.values():
        for branch in ['fixed','full']:
            event[branch+'_stage']=stage_of(event,branch)
    save_csv('trace',trace.values())
    (OUT/'checks.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    print('Trace',len(ids),'direct',summary['direct'])


if __name__=='__main__':
    main()
