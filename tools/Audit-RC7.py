"""Compare one isolated game export to the loaded RC6 fixture and the frozen research.
All row-level inputs and diagnostics stay in the owner's scratch directory.
"""
from pathlib import Path
from base64 import b64decode
from collections import Counter, defaultdict
from decimal import Decimal
from zipfile import ZipFile
from xml.etree import ElementTree
from argparse import ArgumentParser
import csv
import json
import statistics

here = Path(__file__).resolve().parents[1]
parser = ArgumentParser()
parser.add_argument("work", type=Path)
parser.add_argument("--v6", type=Path, default=here.parent/"Research-PlayerSkills-v6/research/skills6/local/tables")
parser.add_argument("--potential", type=Path, default=here.parent/"Research-PlayerSkills-v5/research/skills5/local/Potential51.jsonl")
parser.add_argument("--pairs", type=Path, default=here.parent/"Notes/HockeyOffice-v6-276-pairs.csv")
args = parser.parse_args()
work = args.work
def rows(name):
    with (args.v6/(name+".jsonl")).open(encoding="utf-8-sig") as src:
        yield from map(json.loads,src)

def keyed(name):
    return {r["rating_id"]:r for r in rows(name)}

def require(ok, message):
    if not ok:
        raise ValueError(message)

def slot(name):
    with ZipFile(work/name) as z:
        with z.open("career.xml") as xml:
            return ElementTree.parse(xml).getroot()

old = slot("rc6.hcoop")
new = slot("opening.hcoop")
def people(root):
    return {p.findtext("Id"):p for name in ("Players","Farm","Reserve82","Youth41","DeferredAgents84","Independent41","Draft84/Unsigned")
            for p in root.findall(name+"/Player")}

before, saved = people(old), people(new)
require(old.get("ProfileSchema31")=="2" and new.get("ProfileSchema31")=="3", "schema")
fields = ("id rating source pool team position model marks grades base adjusted weight opening overall peak room recovery "
          "recoveryGrade history age season tactic roles wage term contact decision birth country map catches shoots").split()
with (work/"loaded.tsv").open(encoding="utf-8-sig") as f:
    data = [dict(zip(fields,line.rstrip("\r\n").split("\t"),strict=True)) for line in f]
by_id={p["id"]:p for p in data}
require(len(by_id)==len(data), "duplicate person")
ratings, profiles, phys, flags = map(keyed, ("Ratings6","Profiles6","Physiology6","MigrationFlags"))
club={p["rating"]:p for p in data if p["rating"] in ratings}
require(len(club)==2428 and set(club)==set(profiles)==set(ratings), "club identities")
with args.potential.open(encoding="utf-8-sig") as f:
    potential={p["rating_id"]:p for p in map(json.loads,f) if p["id"]==p["rating_id"]}
roles=defaultdict(dict)
for x in rows("Roles6"):
    roles[x["rating_id"]][x["role"]]=x["score100"]
skills=defaultdict(dict)
for x in rows("Skills6"):
    skills[x["rating_id"]][x["skill"]]=(x["v6"],x["grade"])
report=defaultdict(Counter)
marks51,marks6,level51,level6={},{},{},{}
groups=defaultdict(list)
require(set(before)==set(saved)==set(by_id)|{"mhl1073868196"},"whole-world identities")
for identity,p in club.items():
    rid=p["id"]
    a=before[rid]
    v=a.find("Profile31")
    o=v.find("Origin341")
    r,pr,ph,pot=ratings[identity],profiles[identity],phys[identity],potential[identity]
    require(o.get("RatingId")==identity and r["id"]==p["source"]==o.get("SourceId"), "id "+rid)
    require(a.findtext("Position")==p["position"] and a.findtext("BirthYear")==p["birth"] and
            a.findtext("Team")==p["team"] and a.get("ContractEnd41")==p["term"] and a.findtext("Wage")==p["wage"],
            "roster or terms "+rid)
    require(v.get("Aggression342")==p["contact"] and v.get("Decisiveness342")==p["decision"] and
            v.get("Map")==p["map"], "traits or map "+rid)
    require((p["shoots"] or "?")==(r["shoots"] or "?") and (p["catches"] or "?")==(r["catches"] or "?"), "hand "+rid)
    marks51[identity]=b64decode(v.get("Points"))
    marks6[identity]=b64decode(p["marks"])
    keys=list(r)[10:]
    require([r[k] for k in keys]==list(marks6[identity]) and
            [(r[k],g) for k,g in zip(keys,p["grades"],strict=True)]==[skills[identity][k] for k in keys],"vector "+rid)
    require(saved[rid].find("Profile31").get("Points")==p["marks"],"stored marks "+rid)
    require((int(p["recovery"]),p["recoveryGrade"])==(ph["value"],ph["grade"]), "recovery "+rid)
    results={k:int(n) for k,n in (s.split("=") for s in p["roles"].split(","))}
    require(results==roles[identity] and p["tactic"]==pr["tactic6"], "roles "+rid)
    level51[identity]=a51=int(o.get("Opening100"))
    level6[identity]=a6=int(p["opening"])
    require(a51==round(pr["overall51"]*100) and int(a.findtext("Overall"))==pr["display51"] and
            a6==r["overall100"]==pr["overall100"]==results[r["position"]] and
            int(p["overall"])==r["overall"]==pr["overall"], "level "+rid)
    base,adj,weight = map(int,(p["base"],p["adjusted"],p["weight"]))
    for key,n,scale,field in (("base",base,1000,"Baseline1000"),("adjusted",adj,1000,"Adjusted1000"),("weight",weight,100000,"Weight100000")):
        require(n==int(o.get(field))==round(Decimal(str(pot[key]))*scale), "potential "+key+" "+rid)
    require(int(p["peak"])==int(a.findtext("PeakAge"))==pot["peak"] and
            int(p["season"])==(pot["age"] if pot["age"] is not None else 36), "age "+rid)
    require((base<10*a6)==bool(flags[identity]["conflict6"]) and
            int(p["room"])==max(0,adj-10*a6), "migration "+rid)
    groups[r["league"],r["position"]].append(identity)
    for label in (r["league"],"All"):
        report[label].update(players=1, skaters=int(r["position"]!="G"), aliases=int(r["id"]!=identity),
            changed=int(r["overall"]!=pr["display51"]), up=int(a6>a51), down=int(a6<a51),
            conflicts=int(base<10*a6), above=int(adj<10*a6), equal=int(adj==10*a6),
            opened=int(10*a51>=adj>10*a6), closed=int(10*a51<adj<=10*a6),
            remaining=int(p["room"]), prior=max(0,adj-10*a51), marks=len(keys), roles=len(results))
    if identity in {"nhl8482661","nhl8482730","vhl15802"}:
        print("control",identity,a51,a6,adj,pot["expected3"],p["age"],p["season"],p["peak"],p["room"])
print("pool",Counter(p["pool"] for p in data))
for k,v in sorted(report.items()):
    ids=[u for u in club if k=="All" or ratings[u]["league"]==k]
    print(k,dict(v))
    for levels in (level51, level6):
        x=[levels[u]/100 for u in ids]
        print("min/avg/max",min(x),round(statistics.mean(x),4),max(x))
require([report["All"][k] for k in "players skaters aliases conflicts above equal opened closed marks roles".split()]
        ==[2428,2175,15,458,455,14,106,15,56501,38263],"totals")
# Gross headroom can be less than the cheapest observable increment.
# This bound excludes age, focus, injuries, practice and playing time.
weights={x["role"]:{k:int(v*2) for k,v in json.loads(x["new"]).items()}
         for x in rows("Weights6") if x["role"] in ("F","D","G")}
changed=[]
for k,p in club.items():
    oldroom=max(0,int(p["adjusted"])-10*level51[k])
    room=int(p["room"])
    if bool(oldroom)==bool(room):
        continue
    r=ratings[k]
    w=weights[r["position"]]
    total=sum(w.values())
    s=sum(r[key]*n for key,n in w.items())
    cost=min(10*((200*(s+n)+total)//(2*total)-level6[k]) for key,n in w.items() if r[key]<99 and n>0)
    changed.append((k,r["league"],r["position"],int(p["age"]),int(p["peak"]),oldroom,room,cost))
opened=[p for p in changed if p[6]>0]
print("opened / closed thousandths",sum(x[6] for x in opened),sum(x[5] for x in changed),
      "at least one affordable step",sum(x[6]>=x[7] for x in opened),
      "before positional peak",sum(x[3]<x[4] for x in opened))
with (work/"scale-only.csv").open("w",encoding="utf-8-sig",newline="") as out:
    table=csv.writer(out,delimiter=";")
    table.writerow("rating_id league position age peak room51_1000 room6_1000 minStep1000".split())
    table.writerows(changed)
free=[p for p in data if p["pool"]=="free"]
require(len(free)==21 and sum(int(p["history"])>0 for p in free)==16 and
        sum(bool(p["rating"]) for p in free)==19,"FA history")
audit={r["id"]:r["snapshot"] for r in csv.DictReader((here/"VhlAudit.csv").open(encoding="utf-8-sig"),delimiter=";")}
print("VHL reference dates",Counter(audit.get(x["id"]) for x in ratings.values() if x["league"]=="VHL"))
for p in free:
    a=before[p["id"]]
    require(p["birth"]==a.findtext("BirthYear") and p["position"]==a.findtext("Position"),"FA identity")
    v=a.find("Profile31")
    if p["rating"]:
        require(v.find("Origin341").get("RatingId")==p["rating"] and p["rating"] not in club,"FA crosswalk")
        continue
    require(p["id"] in {"free-kruch","free-verba"} and v.get("Model")=="generated-2","FA provenance")
    x=list(b64decode(v.get("Points")))
    x[1]=(5*x[1]+x[26]+3)//6
    x[15]=(3*x[15]+x[16]+2)//4
    x[21]=(3*x[21]+x[26]+2)//4
    require(bytes(n for i,n in enumerate(x) if i not in (16,18,25,26))==b64decode(p["marks"])
        and int(p["recovery"])==x[25], "simulated FA "+p["id"])
require(len([p for p in data if p["pool"]=="deferred"])==5,"deferred")
print("FA",len(free),"profiles",sum(bool(p["rating"]) for p in free),"history",sum(int(p["history"])>0 for p in free),
      "history rows",sum(int(p["history"]) for p in free),"above",sum(int(p["opening"])*10>int(p["adjusted"]) for p in free if p["rating"]))
print("mirrored identities",len(set(before)&set(saved)),len(before),len(saved))
def count(levels,marks):
    # n*sum(d²) - sum(d)² == n² * variance. Compare before rounding.
    total,near,identical=0,0,0
    pairs=set()
    for group in groups.values():
        u=sorted(group,key=levels.get)
        for i,k in enumerate(u):
            x=marks[k]
            n=len(x)
            for j in range(i+1,len(u)):
                h=u[j]
                if levels[h]-levels[k]>200:break
                d=[a-b for a,b in zip(x,marks[h],strict=True)]
                q=n*sum(a*a for a in d)-sum(d)**2
                total+=1
                if q<4*n*n:near+=1
                if 4*q<25*n*n:pairs.add(tuple(sorted([k,h])))
                if not any(d):identical+=1
    print("pairs",total,near,len(pairs),identical)
    return (total,near,len(pairs),identical),pairs
for levels,marks,ref in ((level51,marks51,(115945,17,123,0)),(level51,marks6,(115945,43,275,0)),(level6,marks6,(113963,44,276,0))):
    stats,pairs=count(levels,marks)
    require(stats==ref,"distance")
if args.pairs.exists():
    with args.pairs.open(encoding="utf-8-sig") as f:
        provided={tuple(sorted([x["rating_id А"],x["rating_id Б"]])) for x in csv.DictReader(f,delimiter=";")}
    require(pairs==provided,"owner pair selection")
print("PASS RC6 and RC7 loaded profiles, roles, ceilings, roster and pairs")
