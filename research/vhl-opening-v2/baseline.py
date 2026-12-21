"""Read the pinned RC8 owner export and historical identity registers, without opening any saves."""
import csv, json, os, re, shutil
from collections import Counter, defaultdict
from pathlib import Path
from patch import BASE, CUTOFF, check, content, require, sha, table

here=Path(__file__).resolve().parent
root=Path(os.environ.get("HO_ROOT",here.parents[2]))
rc=root/"Work-042-RC8-Pretest"
stage=root/"Research-PlayerSkills-v3/research/skills3/local/stage"
hist=root/"Data-G31-v2/Research-G3/inputs"
a=rc/"artifacts"
work=here.parents[1]/"artifacts/vhl2"
out=work/"package"
out.mkdir(exist_ok=True,parents=True)
inputs={}
def pin(f):
    b=f.read_bytes()
    inputs[str(f.relative_to(root)).replace("\\","/")]=sha(b)
    return b.decode("utf-8-sig")

def read(f,sep=";"):
    return list(csv.DictReader(pin(f).splitlines(), delimiter=sep))
def idx(rows,field="id"):
    result={r[field]:r for r in rows}
    require(len(result)==len(rows) and "" not in result, "invalid unique key "+field)
    return result
def norm(s):
    return " ".join(re.sub(r"\(\d{4}\)|\b[а-яё]\.","",s.lower().replace("ё","е")).split())
def group(rows,key):
    d=defaultdict(list)
    for r in rows:d[key(r)].append(r)
    return d

q=idx(read(root/"Notes/HockeyOffice-RC8-VHL-402.csv"),"rating_id")
v=idx(read(a/"HockeyOffice-RC8-VHL.csv"),"rating_id")
prev=idx(read(a/"Decisions8.csv"),"rating_id")
unresolved=idx(read(a/"Unresolved8.csv"))
cross=idx(read(a/"VHL-Crosslinks.csv"))
press=read(a/"VHL-PressIndex.csv")
flow=read(a/"VHL-FlowIndex.csv")
news={}
for f in ("news.tsv","extra.tsv"):
    for n,line in enumerate(pin(a/f).splitlines(),1):
        item=line.split("\t")
        if len(item)>=3:news[item[0]]=(item[1],f,n,item[2])
check8=idx(read(a/"check8/players.csv"),"rating")
clubs=idx(read(a/"check8/clubs.csv"),"club")
summary=idx(read(a/"RC8-VHL.csv"),"клуб")
vc=idx(read(rc/"VhlClubs.csv"),"name")
names={i:r["club"] for i,r in enumerate(read(rc/"LeagueClubs.csv")[:22])}
slot={k:int(r["id"])-55 for k,r in vc.items()}
names.update({t:k for k,t in slot.items()})
parents={r["id"]:int(r["khl"]) for r in vc.values()}
audit=idx(read(rc/"VhlAudit.csv"))
seed=idx(read(rc/"VhlReserve.csv"))
lp=idx(read(rc/"LeaguePlayers.csv"))
youth=read(rc/"YouthFull.csv")
foreign=idx(read(rc/"ForeignPlayers.csv"))
raw=pin(a/"OpeningRC8.dat")
require(inputs["Work-042-RC8-Pretest/artifacts/OpeningRC8.dat"]=="97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b","wrong RC8 dat")
opening={s.split("|")[0]:s.split("|") for s in raw.splitlines()[1:]}
identities=[json.loads(l) for l in pin(stage/"PlayerIdentity.jsonl").splitlines()]
vid=idx([r for r in identities if r["league"]=="VHL"],"rating_id")
seasons=defaultdict(set)
for l in pin(stage/"PlayerSeasons.jsonl").splitlines():
    r=json.loads(l)
    if r.get("id") in q and r["season"]<=2025:seasons[r["id"]].add(str(r["season"]))
archives={k:json.loads(pin(hist/(k+"-VHL.json"))) for k in ("ep","history","rosters","mapping","dob")}
history={c["url"] for c in archives["history"]}
rosters={(p[2],p[3]) for c in archives["rosters"] for p in c["players"]}
require(len(check8)==len(opening)==2428 and len(vc)==len(summary)==30 and len(v)==878,"scope")
require(len(seed)==875 and len(cross)==34 and not set(cross)&set(v),"crosslinks")
require(set(v)-set(seed)=={"sim100464","sim100465","sim100467"} and set(v)-set(seed)<=set(lp),"Deals41")
require(len(prev)==82 and not set(q)&set(prev) and len(q)==402,"RC8 moves")
require(set(q)=={k for k,r in v.items() if r["исход"] in ("конфликт","недостаточно данных")} and
        {v[k]["id"] for k in q}==set(unresolved) and sum(r["исход"]=="подтверждено" for r in v.values())==394,"queue")
require(Counter(x["Очередь"] for x in q.values())=={"1":27,"2":120,"3":255},"priority")
require([sum(x["Амплуа"]=="G" for x in q.values()),sum(int(v[k]["командировка RC8"]) for k in q),
         sum(int(x["Рейтинг RC8"])>=75 for x in q.values())]==[53,25,48],"priority intersections")
rows=[]
for k,r in v.items():
    i=r["id"]
    p=check8[k]
    t=slot[r["команда RC8"]]+55
    require(p["source"]==i and opening[i][1]==k and p["role"]==r["позиция"],"key "+k)
    require(int(p["owner"])==int(r["плательщик RC8 слот"]) and int(p["loan"])==int(r["командировка RC8"])*t,"payer "+k)
    if k in prev:
        require(int(prev[k]["new"])==int(opening[i][4])==t,"unapplied RC8 change")
    if k in q:
        z=q[k]
        require(z["id"]==i and z["Игрок"]==r["игрок"] and z["Дата рождения"]==r["рождение"] and
                z["Амплуа"]==p["role"] and z["Команда RC8"]==r["команда RC8"] and z["Рейтинг RC8"]==p["overall"],"queue "+k)
        prio=1 if r["исход"]=="конфликт" else 2 if int(p["overall"])>=75 or int(p["loan"]) or p["role"]=="G" else 3
        require(int(z["Очередь"])==prio and not int(opening[i][4]),"priority "+k)
        require(vid[k]["birth"]==r["рождение"] and norm(vid[k]["name"])==norm(r["игрок"]),"identity "+k)
        if i in seed:
            require(seed[i]["name"]==r["игрок"] and seed[i]["birth"]==r["рождение"][:4]
                and seed[i]["position"][0]==dict(G="В",D="З",F="Н")[r["позиция"]],"seed "+k)
            require("-".join(audit[i]["birth"].split(".")[::-1])==r["рождение"],"audit "+k)
        else:
            require(lp[i]["club"]=="4" and lp[i]["name"]==r["игрок"],"dual "+i)
    rows.append(dict(id=i,rating_id=k,club=t,role=p["role"],**{x:int(p[x]) for x in ("owner","loan","wage","term","yearAge")}))
check(rows,parents)
require(sum(bool(x["loan"]) for x in rows)==46 and len({x["id"] for x in rows})==878,"loans")
for c,t in slot.items():
    require(sum(r["club"]==t+55 for r in rows)==int(summary[c]["строк RC8"]),"club "+c)
base=dict(base=BASE,cutoff=CUTOFF,stage="rc8",scope="new-career-only",rows=rows)
if __name__=="__main__":
    (work/"baseline.lock.json").write_bytes(content(inputs))
    (work/"RC8.json").write_bytes(content(base))
    print("878 = 394 + 82 + 402. Queues 27 / 120 / 255. Loans 46, disputed 25. 34 crosslinks excluded.")
    print("Profiles",len(vid),"sources",len(inputs),"press",len(press),"transfers",len(flow),"news",len(news))
    print("rows with issues in opening dates",[k for k in q if opening[v[k]["id"]][2]!=v[k]["рождение"]])
    print("projection",sha(content(base)))
