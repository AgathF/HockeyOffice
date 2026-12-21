"""Audit one RC8 in-memory export without editing either ratings pack."""
import argparse, csv, json
from pathlib import Path
from base64 import b64decode
from collections import Counter, defaultdict
from decimal import Decimal

root = Path(__file__).resolve().parents[1]
cli = argparse.ArgumentParser()
cli.add_argument("work", type=Path)
cli.add_argument("--v6", type=Path, default=root.parent/"Research-PlayerSkills-v6/research/skills6/local/tables")
cli.add_argument("--potential", type=Path, default=root.parent/"Research-PlayerSkills-v5/research/skills5/local/Potential51.jsonl")
cli.add_argument("--growth", type=Path, default=root.parent/"Research-PlayerSources-v3/research/sources3/local/tables/GrowthGrowth.jsonl")
cli.add_argument("--rc7", type=Path, default=root.parent/"Work-042-RC7-Skills/artifacts/check/loaded.tsv")
args = cli.parse_args()
def read(path):
    return path.read_text(encoding="utf-8-sig").splitlines()
def objects(path):
    return map(json.loads, read(path))
def keyed(name):
    return {r["rating_id"]:r for r in objects(args.v6/(name+".jsonl"))}
def require(cond, k):
    if not cond:
        raise ValueError(k)
pot = {r["rating_id"]:r for r in objects(args.potential) if r["id"]==r["rating_id"]}
dates = {r["id"]:r for r in objects(args.growth)}
old = {r[1]:r for r in (line.split("\t") for line in read(args.rc7))}
ratings, profiles = keyed("Ratings6"), keyed("Profiles6")
weights = {x["role"]:{k:int(v*2) for k,v in json.loads(x["new"]).items()}
           for x in objects(args.v6/"Weights6.jsonl") if x["role"] in ("F","D","G")}
moves = {r["id"]:r for r in csv.DictReader(read(args.work.parent/"Decisions8.csv"),delimiter=";")}
rows = list(csv.DictReader(read(args.work/"players.csv"),delimiter=";"))
require(len(rows)==len(ratings)==2428 and {r["rating"] for r in rows}==set(ratings),"identity")
report = defaultdict(Counter)
checked = set()
out = []
for p in rows:
    k, identity = p["rating"], p["source"]
    r, a, g, v, prev = ratings[k], profiles[k], dates[identity], pot[k], old[k]
    require(r["id"]==a["id"]==identity==prev[2] and p["id"]==prev[0] and g["rating_id"]==k, k)
    require(p["marks"]==prev[7] and list(b64decode(p["marks"]))==list(r.values())[10:], k)
    require(p["wage"]==prev[23] and p["term"]==prev[24] and p["spent"]==p["lost"]=="0",k)
    if identity in moves:
        d = moves[identity]
        expected = int(d["parent"])
        require((int(p["owner"]),int(p["loan"]))==((expected,int(d["new"])) if expected>=0 else (int(d["new"])-55,0)),k)
        checked.add(identity)
    else:
        require(p["owner"]==prev[4] and (prev[3]=="farm")==bool(int(p["loan"])),k)
    base, adj, weight, level, room, cost, eligible, shown, peak = (
        int(p[t]) for t in "base adjusted weight opening room price eligible overall peak".split())
    require([base,adj,weight]==[round(Decimal(str(v[t]))*scale) for t,scale in
        (("base",1000),("adjusted",1000),("weight",100000))]==list(map(int,prev[9:12])),k)
    require(int(p["development"])==int(p["age"])==g["age_checked"] and peak==v["peak"] and
            peak=={"F":25,"D":26,"G":27}[r["position"]],k)
    prior = round(a["overall51"]*100)
    before = max(0,adj-10*prior)
    require(room==max(0,adj-10*level) and level==r["overall100"] and shown==r["overall"],k)
    w = weights[r["position"]]
    total = sum(w.values())
    s = sum(r[t]*n for t,n in w.items())
    prices = {t:10*((200*(s+n)+total)//(2*total)-level) for t,n in w.items() if r[t]<99 and n>0}
    require(cost==min(prices.values()) and (not eligible or prices[p["step"]]==eligible),k)
    affordable = 0<cost<=room
    ready = 0<eligible<=room
    alternative = min(before,room)
    first = (level+eligible//10+50)//100 if ready else shown
    upper = (level+room//10+50)//100
    group = ("открылся" if room else "нулевой") if not before else (
        "закрылся" if not room else "увеличился" if room>before else "уменьшился" if room<before else "сохранился")
    pred = None if v["age"] is None or v["reason"]=="DOB_UNKNOWN" else v["expected3"]
    for key in ("итого",group):
        report[key].update(n=1, old=before, new=room, capped=alternative, changed=room-before,
            affordable=int(affordable), eligible=int(ready), first=int(first>shown), possible=int(upper>shown),
            capped_eligible=int(0<eligible<=alternative),base=int(base<level*10),below=int(adj<level*10),
            equal=int(adj==level*10),aliases=int(identity!=k), prediction=int(pred is not None and
            Decimal(str(pred))*1000>room),missing=int(pred is None),corrected=int(weight!=0),
            dob=int(int(prev[27])!=int(g["birth_checked"][:4])))
    out.append([identity,k,g["name"],r["league"],r["position"],g["birth_checked"],p["age"],p["development"],
        peak,prior,level,base,adj,weight,before,room,room-before,alternative,cost,eligible,p["step"],int(ready),
        shown,first,upper,group,"" if pred is None else pred,g["evidence"]])
require(checked==set(moves),"moves")
for k,values in report.items():
    print(k,dict(values))
require([report["итого"][k] for k in ("aliases","base","below","equal","prediction","missing")]==[15,458,455,14,411,1],"controls")
require((report["открылся"]["n"],report["открылся"]["new"],report["закрылся"]["n"],report["закрылся"]["old"])==
        (106,9550,15,2599),"room")
with (args.work/"HockeyOffice-RC8-Growth.csv").open("w",encoding="utf-8-sig",newline="") as stream:
    writer=csv.writer(stream,delimiter=";")
    writer.writerow("id rating_id имя лига роль дата возраст развитие пик v51_100 v6_100 база_1000 потолок_1000 вес_100000 старый_1000 остаток_1000 разница_1000 минимум_остатков_1000 цена_1000 допустимая_цена_1000 навык доступен рейтинг после_шага верхняя_граница группа исследование_3г дата_основание".split())
    writer.writerows(sorted(out))