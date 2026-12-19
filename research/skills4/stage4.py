"""Materialize typed, nullable input for the ZSTD writer. All working data stays in local/."""
from inputs4 import *
import math

def migration():
    path=(GAME/'ProfileMigration342.cs').read_text(encoding='utf-8-sig')
    train=dict(re.findall(r'case "(\w+)": return "(\w+)";',path))
    derived={'skating':'speed|acceleration|agility','natural_fitness':'endurance|recovery',
             'aggression':'contact','decisiveness':'decisiveness','g_communication':'communication'}
    out=[]
    for group in ('S','G'):
        oldkeys=''.join(re.findall('"([^"]+)"',path.split('const string Old'+group+'=')[1].split(';')[0])).split()
        assert len(oldkeys)==(34 if group=='S' else 24)
        for j,k in enumerate(oldkeys):
            field=derived.get(k,train.get(k,k))
            action=('summary' if '|' in field else 'non_numeric_skill' if k in derived else
                    'mean' if field in {v for z,v in train.items() if z not in derived} else 'keep')
            out.append(dict(kind=group,old_index=j,old_skill=k,transform=action,target=field,training=train.get(k,k)))
    csvout('Migration',out)

def value(key,v):
    if v=='':return None
    if key.lower().endswith(('id','key','url','sha256','digest','reference','code','name','link','club','team','source','season_label')):return v
    if re.fullmatch(r'-?(0|[1-9]\d*)(\.\d+)?([Ee][-+]?\d+)?',v):
        if not ('.' in v or 'e' in v.lower()):
            return int(v) if abs(int(v))<=2**53-1 else v
        if math.isfinite(float(v)):return float(v)
    return v

def materialize():
    stage=L/'stage4'
    stage.mkdir(exist_ok=True)
    # Store every underlying measurement as a separate typed row, with the
    # source link resolved via Sources4. Keep ActionMetrics for exact replay.
    def samples():
        with (L/'ActionMetrics.jsonl').open(encoding='utf8') as src:
            for a in map(json.loads,src):
                for row in json.loads(a['samples']):
                    yield dict(rating_id=a['rating_id'],metric=a['metric'],**row)
    dump('FeatureSamples',samples())
    tables={p.stem:p.name for p in sorted(L.glob('*.jsonl'))}
    for path in sorted(L.glob('*.csv')):
        if path.stem in tables:continue
        name=path.stem
        # The input extracts are case-insensitive under Windows.
        if name in ('ru4school','ru4belarus','nhl4_ahl','nhl4_reports'):name='Source_'+name
        target=stage/(name+'.jsonl')
        with target.open('w',encoding='utf8',newline='\n') as f:
            for a in load(path):
                assert None not in a and None not in a.values(),(path,a)
                f.write(js({k:value(k,v) for k,v in a.items()})+'\n')
        assert target.stat().st_size>0,path
        tables[name]='stage4/'+target.name
    assert len({k.lower()for k in tables})==len(tables)
    (L/'tables4.json').write_text(js(tables),encoding='utf8')
    print(len(tables),'tables')

if __name__=='__main__':
    migration()
    materialize()
