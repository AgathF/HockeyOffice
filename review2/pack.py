"""Assemble the host-only package and verify the actual archive after extraction."""
from pathlib import Path
import tempfile, sys, shutil, zipfile
from build import MODES, HERE, check, digest, verify_tree
from tests import repeat, synthetic

ROOT='aliases.csv case-sources.csv cases-34.csv changes.csv clubs-22.csv deferred.csv evidence.sqlite ordinary.csv pairs.csv role-evidence.csv role-queue.csv roles-152.csv side-queue.csv versions.json year-check.csv'.split()
TABLES='exceptions.csv field-holds.csv id-map.csv position-fit.csv position-proof.csv skills-start.csv sources.csv'.split()
CODE='build.py capture.py tests.py pack.py schema.sql probe.ps1 ProbeV2.cs'.split()
DOCS='README.md REPORT.md INTEGRATION.md'.split()
def files(root):
    return sorted(p for p in root.rglob('*') if p.is_file())
def copy(path,dest):
    dest.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(path,dest)
def pack(data,src,run,dest):
    side=dest.with_suffix('.sha256')
    check(not dest.exists() and not side.exists() and dest.name=='G31-start-v2.zip','choose a new output directory')
    dest.parent.mkdir(parents=True,exist_ok=True)
    verify_tree(data)
    synthetic()
    repeat(src,run,data)
    with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
        base=Path(tmp)
        root=base/'host'
        for name in ROOT+[m+'/'+f for m in MODES for f in TABLES]:copy(src/name,root/name)
        shutil.copytree(data,root/'inputs')
        for name in CODE:copy(HERE/name,root/'review2'/name)
        for name in DOCS:copy((HERE if (HERE/name).exists() else HERE.parent)/name,root/name)
        for name in ['AGENTS.md','start/schema.sql']:
            copy(HERE.parent/name,root/name)
        # Stabilize text when Git on Windows uses automatic line ending conversion.
        for file in [root/'AGENTS.md',root/'start/schema.sql',*files(root/'review2'),*(root/f for f in DOCS)]:
            file.write_bytes(file.read_bytes().replace(b'\r\n',b'\n'))
        for name in ['observed.psv','direct.csv','release.csv']+[
            f'import-{game}/{m}/{f}' for game in ['game','p1'] for m in MODES for f in ['errors.txt','diff.csv']]:
            copy(run/name,root/'validation'/name)
        for name in ['clubs-22.csv','versions.json']:
            if (HERE/name).exists():check(digest(HERE/name)==digest(root/name),name)
        manifest=''.join(f'{digest(f)}  {f.relative_to(root).as_posix()}\n' for f in files(root))
        (root/'SHA256.txt').write_bytes(manifest.encode())
        verify_tree(root)
        candidate=base/'candidate.zip'
        with zipfile.ZipFile(candidate,'x') as out:
            for path in files(root):
                info=zipfile.ZipInfo(path.relative_to(root).as_posix(),(2026,12,13,0,0,0))
                info.create_system=3
                info.external_attr=0o100644<<16
                out.writestr(info,path.read_bytes(),compress_type=zipfile.ZIP_DEFLATED,compresslevel=7)
        with zipfile.ZipFile(candidate) as z:
            check(z.testzip() is None,'ZIP CRC')
            z.extractall(base/'checked')
        verify_tree(base/'checked')
        result=f'{digest(candidate)}  {dest.name}\n'
        candidate.rename(dest)
        side.write_bytes(result.encode())
        print('PASS CRC, manifest,',len(files(root)),'members\n'+result)
if __name__=='__main__':pack(*map(Path,sys.argv[1:]))
