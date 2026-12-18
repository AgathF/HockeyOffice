"""Rehydrate only pinned public Git objects, never poll NHL sites. Stdlib 3.10+."""
import csv, hashlib, io, json, os, re, sys, urllib.parse, urllib.request
from pathlib import Path
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parent
LOCAL = ROOT / "local"
LOCAL.mkdir(exist_ok=True)
SOURCES = json.loads((ROOT / "sources.json").read_text(encoding="utf-8-sig"))
def read(path):
    with open(path, encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))

def write(path, rows):
    rows = list(rows)
    names = list(dict.fromkeys(k for row in rows for k in row))
    temp = path.with_suffix(path.suffix+".tmp")
    with open(temp,"w",newline="",encoding="utf8") as f:
        w = csv.DictWriter(f, fieldnames=names,lineterminator="\n")
        w.writeheader()
        w.writerows(rows)
    os.replace(temp,path)

def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()

def subset(name, text):
    lines=text.replace("\r","").rstrip("\n").split("\n")
    if name=="box24g.csv":
        lines=[lines[0]]+[x for x in lines[1:] if x.split(',')[2]=='G']
    if name in ("past2.csv","pastpo2.csv"):
        lines=[lines[0]]+[x for x in lines[1:] if re.search(",202[12]202[23],",x)]
    if name=="index.jsonl":
        lines=[json.dumps({k:x[k] for k in ("full_name","player_id")},ensure_ascii=False,separators=(",",":")) for x in map(json.loads,lines)]
    if name=="seasons.jsonl":
        lines=[x for x in lines if re.search(r'"season": "202[3-5]-',x)]
    if name in ("past.csv","pastpo.csv"):
        lines=[lines[0]]+[x for x in lines[1:] if re.search(",202[34]202[45],",x)]
    if name=="ids25.csv":
        names={}
        for line in lines:
            cols=line.split(",")
            names[tuple(cols[2:4])]=",".join(cols[2:])
        lines=list(names.values())
    return ("\n".join(lines)+"\n").encode()

def check():
    for src in SOURCES:
        p = LOCAL/src["file"]
        if not p.exists() or digest(p)!=src['sha256']:
            raise ValueError(f"{p.name}: missing or modified, run inputs.py")
    return len(SOURCES)

if __name__=="__main__":
    for src in SOURCES:
        path=LOCAL/src["file"]
        if path.is_file() and digest(path)==src["sha256"]:
            continue
        url="https://raw.githubusercontent.com/{}/{}/{}".format(src["repo"],src["ref"],urllib.parse.quote(src["path"]))
        with urllib.request.urlopen(url,timeout=90) as r:
            raw=r.read()
        if hashlib.sha1(f"blob {len(raw)}\0".encode()+raw).hexdigest()!=src["sha"]:
            raise ValueError(url)
        body=subset(path.name,raw.decode("utf8"))
        if hashlib.sha256(body).hexdigest()!=src["sha256"]:
            raise ValueError(f"{path.name}: normalized data mismatch")
        path.write_bytes(body)
        with (LOCAL/"downloads.jsonl").open("a",encoding="utf8") as f:
            print(json.dumps({"input":path.name,"retrieved_at":datetime.now(timezone.utc).isoformat()}),file=f)
    print(check(),"verified inputs")
