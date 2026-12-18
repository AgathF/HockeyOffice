"""Restore pinned licensed thumbnails on a fresh machine, respecting server access."""
import base64, hashlib, json, urllib.request, time
from pathlib import Path
from urllib.parse import quote

def fetch():
    folder=Path(__file__).resolve().parents[2]/'local/pictures'
    registry=json.loads((folder/'manifest.json').read_text(encoding='utf8'))
    for entry in registry:
        name=entry['file']
        assert name==Path(name).name and entry['ref']=='d2d81f1b322cc9da29586d01640efea47496ed10'
        path=folder/(name+'.b64')
        if path.exists():
            data=base64.b64decode(path.read_bytes())
        else:
            url='https://raw.githubusercontent.com/Meta-CTO/ducks-offseason-tracker/'+entry['ref']+'/public/headshots/'+quote(name)
            with urllib.request.urlopen(url,timeout=45) as f:data=f.read()
            time.sleep(.5)
        if hashlib.sha1(b'blob '+str(len(data)).encode()+b'\0'+data).hexdigest()!=entry['sha']:
            raise ValueError(name)
        if not path.exists():path.write_bytes(base64.b64encode(data))
    print(len(registry),'photo inputs verified')
if __name__=='__main__':fetch()
