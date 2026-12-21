"""Assemble the private Parquet input, selected deltas and diagnostic tables."""
from audit import csvrows, L, ROOT, jsonrows, output, digest, indexed, Counter
import json,re,shutil

def value(k,v):
    if v is None or v=='':return None
    if k.lower() in ('id','rating_id','playerid','shooterid','game_id','gameid','source','version','model_id','source_id','eventid','game_date','html_number'):
        return str(v)
    if re.fullmatch(r'-?(0|[1-9]\d*)',v):return int(v)
    if re.fullmatch(r'-?\d+\.\d+([Ee][+-]?\d+)?',v):return float(v)
    return v
def normalized(items):
    for x in items:yield {k:value(k,v) for k,v in x.items()}
def save(name,items):
    with (T/(name+'.jsonl')).open('w',encoding='utf8',newline='\n') as f:
        for x in items:
            f.write(json.dumps(x,ensure_ascii=False,separators=(',',':'),allow_nan=False)+'\n')
def compare():
    players=list(csvrows(L/'impact/Impact.csv'))
    trace=indexed(csvrows(L/'model/trace.csv'),lambda r:r['rating_id'])
    codes=indexed(csvrows(L/'model/coverage.csv'),lambda r:(r['source_id'],r['season']))
    details=[]
    for r in players:
        rid=r['rating_id']
        t=trace.get(rid,{})
        if not t:continue
        obs=[codes[t['source_id'],str(y)] for y in (2021,2022) if (t['source_id'],str(y)) in codes]
        assert all(q['rating_id']==rid for q in obs)
        b,m,f=[r['block_'+s] for s in ('base','fixed','full')]
        if f==b:
            reason='Вернулся к v6 после смены норм' if m!=b else t['full_stage']
        elif t['direct']=='0':
            reason='Только общая норма'
        elif m==b:
            reason='Свой числитель изменён, балл сдвинулся на шаге нормировки'
        elif m==f:
            reason='Сдвиг при старых нормах сохранился'
        else:
            reason='Оба шага изменили балл'
        details.append(dict(**r,stage=reason,pre_round=t['full_raw6'],model_stage=t['full_stage'],
            history_21=t['changes21'],history_22=t['changes22']))
    assert len(details)==654
    output('pathways',details)
    print(Counter(r['stage'] for r in details))
    output('changed',(r for r in details if int(r['changed'])))
    output('ratings31',(r for r in details if int(r['overall_changed'])))
    output('growth38',(r for r in details if int(r['opened']) or int(r['closed'])))
    output('tactics14',(r for r in details if int(r['tactic_changed'])))
    out=[]
    for a,b in zip(*(jsonrows(L/f'model/{s}/Skills6.jsonl') for s in ('base','full')),strict=True):
        assert (a['rating_id'],a['skill'],a['grade'])==(b['rating_id'],b['skill'],b['grade'])
        if a['v6']==b['v6']:continue
        r=trace[a['rating_id']]
        out.append(dict(id=r['id'],rating_id=r['rating_id'],name=r['name'],skill=b['skill'],grade=b['grade'],
            direct=r['direct'],old=a['v6'],new=b['v6'],delta=b['v6']-a['v6'],old_raw=a['raw6'],new_raw=b['raw6'],
            evidence='NHL BOX + PBP' if int(r['direct']) else 'NHL norm',old_confidence=a['confidence'],new_confidence=b['confidence']))
    assert Counter(r['skill'] for r in out)=={'shot_block':388,'positioning':56}
    output('skill_delta',out)

def tables():
    T.mkdir(exist_ok=True,parents=True)
    compare()
    for f in (L/'model/full').glob('*.jsonl'):shutil.copyfile(f,T/f.name)
    files={'Corrections':'corrections','Exceptions':'exceptions','Orphans':'orphan','Control23':'control23',
           'AtRisk':'risk','Sources':'sources','Pathways':'pathways','Changes':'changed','Ratings31':'ratings31',
           'Tactics14':'tactics14','Growth38':'growth38','SkillDelta':'skill_delta',
           'Events':'events/blocks','Games':'events/grid','NHLSeason':'events/audit','TeamStints':'events/stints','Html':'events/html',
           'Coverage':'model/coverage','Norms':'model/norms','Trace':'model/trace'}
    for f in (L/'impact').glob('*.csv'):files[f.stem]='impact/'+f.stem
    for f in (L/'origin').glob('*.csv'):
        if not f.stem.startswith(('old','pre')):files['Origin'+f.stem.capitalize()]='origin/'+f.stem
    for t,p in files.items():
        items=csvrows(L/(p+'.csv'))
        if t=='AtRisk':
            items=({('mp_comparison_only' if k=='new_blocks' else k):v for k,v in x.items()} for x in items)
        save(t,normalized(items))
    checks=json.loads((L/'model/checks.json').read_text('utf8'))
    assert digest(L/'corrections.csv')==checks['sha256']
    assert all(digest(T/(k+'.jsonl'))==v for k,v in checks['full']['hashes'].items())
    assert len(list(T.glob('*.jsonl')))==len(files)+7
    print(len(files)+7,'private tables')

T=L/'tables'
if __name__=='__main__':tables()
