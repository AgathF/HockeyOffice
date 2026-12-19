"""Host-only pack. Carry through only frozen terms, physical/identity fields and latent potential."""
from model4 import *
def write():
    profiles=index(load(L/'Profiles.csv'))
    rows=gzip.decompress((PREV/'Skills341.gz').read_bytes())
    assert hashlib.sha256(rows).hexdigest()=='f8e2de128f22d1db3f2cb6f95e2b2c769574a877f9f15c046b14622db667ce8b'
    lines=['PlayerSkills-v4/28-20/2|2026-08-01|3760|3623','|'.join(SK),'|'.join(GK)]
    canon={};n=0;later=set()
    for line in rows.decode().splitlines()[3:]:
        r=line.split('|');i=r[0];p=profiles[i];ks=GK if r[3]=='G' else SK
        assert r[2]==rid(i) and r[3]==p['position'] and r[1]==p['league']
        assert i not in Q or p['synthetic']=='1'
        assert (r[12]==r[13] if int(r[14])==0 else 10000<=int(r[14])<=15000 and int(r[13])>int(r[12]))
        if int(r[14]):later.add(rid(i))
        points={k:int(p[k]) for k in ks}
        assert all(1<=x<=99 for x in points.values()) and len(p['grades'])==len(ks)
        v=score(points,p['position'])
        assert v==int(p['overall100']) and (v+50)//100==int(p['overall'])
        r[11]=r[16]=str(v);r[10]=p['grades'];r[21]='v4'
        r[15]=base64.b64encode(bytes(points.values())).decode()
        r.extend([p['contact'],p['decisiveness']])
        fp=r[10:17]+r[23:25]
        assert canon.setdefault(r[2],fp)==fp
        lines.append('|'.join(r));n+=len(ks)
    assert len(canon)==3623 and len(lines)==3763 and len(later)==25
    data=('\n'.join(lines)+'\n').encode()
    assert len(data)<1024**2
    path=GAME/'artifacts/Skills342.gz';path.parent.mkdir(exist_ok=True)
    path.write_bytes(gzip.compress(data,compresslevel=9,mtime=0))
    digest=hashlib.sha256(data).hexdigest()
    print('profiles',len(lines)-3,'skills',n,'people',len(canon),'digest',digest)
    if '--pin' in sys.argv:
        file=GAME/'SkillPack341.cs'
        src=file.read_text(encoding='utf8')
        changed,n=re.subn(r'internal const string Digest = "[^"]+";',f'internal const string Digest = "{digest}";',src)
        assert n==1
        file.write_text(changed,encoding='utf8',newline='\n')
    else:assert digest in (GAME/'SkillPack341.cs').read_text(encoding='utf8')
if __name__=='__main__':write()
