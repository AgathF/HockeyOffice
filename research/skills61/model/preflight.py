"""Read-only RC7 compatibility trial. No output pack, no game code changes."""
from base64 import b64decode, b64encode
from collections import defaultdict
from gzip import decompress, GzipFile
from hashlib import sha256
from io import BytesIO
import json

from replay61 import HERE, OUT, RC7, STAGES, FIVE, TABLES, packer, read, sha

OLD_RAW = '8bab020b209b02660f9eef7df434e9a74a1431a1b91f97c389759aebcd96c2a2'
OLD_GZ = 'fceca0420c340a797cb8a92edc937cd2f1d5efe65c0e6b63c9b4957352aa3c51'


def check_trial(branch, digests, header, rows):
    def source(name):
        p = OUT/branch/(name+'.jsonl')
        assert sha(p)==digests[name]
        return read(p)

    assert set(digests)==set(packer.FROZEN)
    ratings, profiles, flags, phys = (packer.indexed(source(name)) for name in
                                     ('Ratings6','Profiles6','MigrationFlags','Physiology6'))
    assert len(ratings)==2428 and ratings.keys()==profiles.keys()==flags.keys()==phys.keys()
    grade = defaultdict(dict)
    for x in source('Skills6'):
        rid, k = x['rating_id'], x['skill']
        assert k not in grade[rid] and ratings[rid][k]==x['v6']
        grade[rid][k]=x['grade']
    assert sum(map(len,grade.values()))==56501
    weights = {}
    for x in source('Weights6'):
        ww = json.loads(x['new'])
        weights[x['role']]={k:int(2*v) for k,v in ww.items()}
        assert sum(weights[x['role']].values())==x['den']*2
    assert [sum(weights[k].values()) for k in 'FDG']==[196,196,198]
    roles=set()
    for x in source('Roles6'):
        rid, role = x['rating_id'], x['role']
        assert (rid,role) not in roles
        roles.add((rid,role))
        h=phys[rid]
        assert packer.score({**ratings[rid],h['key']:h['value']},weights[role])==x['score100']
    assert len(roles)==38263
    by_id={x[0]:x for x in rows}
    assert set(ratings)=={x[2] for x in rows if x[21]=='v6'}
    assert sum(rid!=v['id'] for rid,v in ratings.items())==15
    projection={}
    changed=set()
    changed_rows=0
    base=above=equal=0
    for rid,v in ratings.items():
        src=by_id[v['id']]
        p=profiles[rid]
        assert src[1:4]==[v['league'],rid,v['position']] and p['id']==v['id']
        assert p['overall100']==v['overall100'] and p['overall']==v['overall']==(v['overall100']+50)//100
        assert int(src[29])==round(100*p['overall51']) and (p['age'] or 0)==int(src[25])
        assert phys[rid]['value']==int(src[26]) and phys[rid]['grade']==src[27]
        order=packer.GOALIES if v['position']=='G' else packer.SKATERS
        assert order==list(v)[10:]==list(grade[rid]) and src[10]==''.join(grade[rid].values())
        old=b64decode(src[15],validate=True)
        vector=bytes(v[k] for k in order)
        assert all(1<=n<=99 for n in vector)
        diff={k for k,a,b in zip(order,old,vector,strict=True) if a!=b}
        if diff:
            assert v['league']!='VHL' and v['position']!='G' and diff <= {'shot_block','positioning'}
            changed.add(rid)
        current=packer.score(v,weights[v['position']])
        assert current==v['overall100']
        conflict=int(10*current>int(src[12]))
        assert flags[rid]==dict(rating_id=rid,conflict51=int(10*int(src[29])>int(src[12])),conflict6=conflict)
        base+=conflict
        above+=int(10*current>int(src[13]))
        equal+=int(10*current==int(src[13]))
        projection[rid]=(str(current),b64encode(vector).decode('ascii'),str(conflict))
    lines=list(header)
    for src in rows:
        rec=src.copy()
        if src[21]=='v6':
            rec[11],rec[15],rec[28]=projection[src[2]]
            rec[16]=rec[11]
        assert (src!=rec)==(src[2] in changed)
        changed_rows+=int(src!=rec)
        lines.append('|'.join(rec))
    raw=('\n'.join(lines)+'\n').encode('utf-8')
    buffer=BytesIO()
    with GzipFile(fileobj=buffer,mode='wb',filename='',mtime=0,compresslevel=9) as f:
        f.write(raw)
    compressed=buffer.getvalue()
    assert len(raw)<=1024*1024 and len(compressed)<=1024*1024 and decompress(compressed)==raw
    digest=sha256(raw).hexdigest()
    compressed_digest=sha256(compressed).hexdigest()
    if branch=='base':
        assert [base,above,equal]==[458,455,14] and not changed
        assert digest==OLD_RAW and compressed_digest==OLD_GZ
    return dict(changed_players=len(changed),changed_rows=changed_rows,
                over_base=base,over_adjusted=above,equal_adjusted=equal,
                raw_sha256=digest,gzip_sha256=compressed_digest)


def main():
    checks=json.loads((OUT/'checks.json').read_text('utf8'))
    assert checks['sha256']==sha(HERE/'local/corrections.csv')
    assert checks['base']['hashes']==packer.FROZEN
    for name,digest in packer.FROZEN.items():
        packer.verify(TABLES/(name+'.jsonl'),digest)
    packer.verify(RC7/'artifacts/Skills343.gz',packer.RC6)
    packer.verify(FIVE/'Profiles51.jsonl',packer.BASE)
    packer.verify(FIVE/'Evidence.jsonl',packer.EVIDENCE)
    gz=(RC7/'artifacts/Skills344.gz').read_bytes()
    assert sha256(gz).hexdigest()==OLD_GZ
    raw=decompress(gz)
    assert sha256(raw).hexdigest()==OLD_RAW
    lines=raw.decode('utf-8').splitlines()
    assert lines[:3]==[packer.NEW,'|'.join(packer.SKATERS),'|'.join(packer.GOALIES)]
    rows=[line.split('|') for line in lines[3:]]
    assert len(rows)==len({r[0] for r in rows})==3760 and len({r[2] for r in rows})==3623
    assert len({r[2] for r in rows if int(r[14])!=0})==25
    assert all(len(r)==30 and r[21] in ('v6','bridge') for r in rows)
    trial={branch:check_trial(branch,checks[branch]['hashes'],lines[:3],rows) for branch in STAGES}
    report=dict(method='RC7 table and alias projection only, no game or installation',**trial)
    text=json.dumps(report,indent=2,ensure_ascii=False)
    (OUT/'preflight.json').write_text(text+'\n',encoding='utf-8')
    print(text)


if __name__=='__main__':
    main()
