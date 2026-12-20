"""Private, read-only report of observations that already have a measured answer."""
from review import DATA, WORK, H, HERE, T, KEYS, load_json, read, enc, pick, canonical, pinned, sha, csvout
from collections import defaultdict
from zipfile import ZipFile, ZIP_DEFLATED
import hashlib

OUT = H/'outputs'
TITLE = 'HockeyOffice-Experiment-v6'
CODE = ['fit.py','prepare.py','net.py','models.py','check_models.py','score.py','review.py',
        'deliver.py','reproduce.py','template.html','test_report.cjs']
PUBLIC = ['PLAN.md','METHODS.md','NET.md','README.md','preregistration.json','audit.json',
          'methods.csv','design.csv','selection.csv','metrics.csv','targets.csv','comparison.csv',
          'repeatability.csv','effects.csv']


def build():
    grouped = defaultdict(lambda:defaultdict(list))
    for table,field in [('Metrics','m'),('Effects','e'),('Subgroups','groups'),
                        ('Calibration','cal'),('Runs','runs'),('Examples','x')]:
        for row in read(table,DATA):
            if field=='groups' and row['group'].startswith('role_'):
                continue
            if field=='x':
                item = [row[f] for f in ('name','opportunities','actual','control','p_linear','p_mlp')]
            else:
                item = {k:v for k,v in row.items() if k not in KEYS.split()}
            grouped[canonical(row)][field].append(item)
    comparisons = {canonical(z):z for z in read('Comparison',DATA)}
    repeats = {canonical(z):z for z in read('Repeatability',DATA)}
    cells = []
    for d in read('Design',DATA):
        if not d['eligible']:
            continue
        key = canonical(d)
        fields = grouped[key]
        fields['x'].sort(key=lambda row:row[0].casefold())
        assert len(fields['x']) == d['test'] and len(fields['m'])>=3
        assert all(z[2] is not None for z in fields['x'])
        cells.append(dict(d=d,c=comparisons[key],repeat=repeats.get(key),
                          **{k:fields[k] for k in ('m','e','groups','cal','runs','x')}))
    pairs = [pick(z,'league name_A name_B distance_v51 distance_trial distance_reduced distance_v6 driver')
             for z in read('PairsExamples',T)]
    names = ['Митчелл Миллер','Дамир Шарипзянов','Николай Голдобин','Сэм Энэс','Алекс Лимож']
    persons = {z['name']:z for z in read('Profiles6',T) if z['name'] in names}
    measured = {z['rating_id']:z for z in read('Examples',DATA)
                if z['task']=='B' and z['metric']=='speed' and z['mask']=='rich'}
    players = []
    for name in names:
        z = persons[name]
        r = measured.get(z['rating_id'],{})
        players.append([name,z['overall51'],z['reduced'],z['exact6'],r.get('actual'),r.get('p_linear'),r.get('p_mlp')])
    skills = list(read('Targets',DATA))
    assert len(cells)==125 and len(pairs)>=6 and len(skills)==41
    data = enc(dict(cells=cells,pairs=pairs,players=players,skills=skills)).replace('<','\\u003c')
    template = (H/'template.html').read_text('utf8')
    assert template.count('__DATA__')==1
    return template.replace('__DATA__',data)


def deliver():
    OUT.mkdir(exist_ok=True)
    audit = load_json(H/'audit.json')
    assert pinned() == audit['after']
    dest = OUT/(TITLE+'.html')
    dest.write_text(build(),encoding='utf8',newline='\n')
    parquet = WORK/'parquet'
    manifest = load_json(parquet/'manifest.json')
    assert len(manifest)==16
    private = WORK/'csv'
    private.mkdir(exist_ok=True)
    mapping = {dest.name:dest,'parquet/manifest.json':parquet/'manifest.json'}
    for t in manifest:
        f = t['table']
        p = parquet/(f+'.parquet')
        source = DATA/(f+'.jsonl')
        if f != 'Runs':
            assert sha(source) == audit['files'][source.name]
        assert load_json(parquet/(f+'.verified.json'))['input']==sha(source)
        assert t['codec']=='ZSTD' and sha(p)==t['sha256']
        mapping['parquet/'+p.name]=p
        if f in ('Runs','Calibration','Subgroups','PairGaps','Coverage','Examples'):
            export = private/(f+'.csv')
            csvout(export,read(f,DATA))
            mapping['csv/'+export.name]=export
    for f in PUBLIC:
        mapping[f] = H/f
    for f in CODE:
        mapping['research/skills6/experiment/'+f] = H/f
    for f in ['core.py','release.sha256','parquet.mjs']:
        mapping['research/skills6/'+f] = HERE/f
    for f in ('audit.json','preregistration.json','PLAN.md'):
        mapping['research/skills6/experiment/'+f]=H/f
    archive = OUT/(TITLE+'.zip')
    hashes = {k:sha(p) for k,p in mapping.items()}
    with ZipFile(archive,'w',compression=ZIP_DEFLATED,compresslevel=7) as z:
        for name,path in mapping.items():
            z.write(path,name)
        z.writestr('SHA256SUMS.txt',''.join(f'{v}  {k}\n' for k,v in hashes.items()))
    with ZipFile(archive) as z:
        assert len(z.namelist())==len(mapping)+1
        for path, digest in hashes.items():
            assert hashlib.sha256(z.read(path)).hexdigest()==digest
    assert pinned()==audit['before']
    stamp = ''.join(f'{sha(f)}  {f.name}\n' for f in (archive,dest))
    (OUT/'SHA256-Experiment-v6.txt').write_text(stamp,encoding='utf8',newline='\n')
    print(stamp, len(mapping),'entries checked, plus SHA256SUMS.txt')


if __name__ == '__main__':
    deliver()
