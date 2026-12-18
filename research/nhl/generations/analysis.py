"""Recompute aggregate NHL draft and career tables using only staged research sources."""
from collections import Counter, defaultdict
import csv,math,re,unicodedata
from datetime import date
from pathlib import Path
from statistics import median,mean

ROOT=Path(__file__).resolve().parent

def rows(path):
    with open(ROOT / path,encoding="utf-8-sig",newline="") as src:
        return list(csv.DictReader(src))

def num(x):
    return int(float(x)) if x not in ("-", "", None) else 0

def clean(s):
    return re.sub("[^a-z]","",unicodedata.normalize("NFKD",s.lower()))

def pos(s):
    return s if s in ("D","G") else "F"

def pick(r):
    return num(r["year"]),num(r["overall"])

def age(d,y):
    return date(y+1,1,1).year-d.year-int((d.month,d.day)>(1,1))

cohort={pick(r):r for r in rows("cache/cohorts.csv")}
bio={num(r["playerId"]):r for r in rows("../local/bios.csv")}
names={num(r["id"]):r for r in rows("cache/names.csv")}
live={num(r["nhl_id"]):r for r in rows("../local/players.csv")}
hands={pick(r):r["hand"] for r in rows("cache/gloves.csv")}
sk=rows("cache/ssk.csv")
full=[r for r in rows("../local/stats.csv") if r["game_type"]=="2"]
for r in full:
    b=live[num(r["nhl_id"])]
    if r["season"]=="20252026" and b["position"]!="G":
        sk.append(dict(playerId=r["nhl_id"],positionCode=b["position"],shootsCatches=b["shoots_catches"],
                       season="2025",gamesPlayed=r["gp"],points=r["points"]))
assert sum(num(r["gamesPlayed"])for r in sk if r["season"]=="2025")==47230
gk=rows("cache/gk.csv")


def save(name, table):
    with (ROOT / (name+".csv")).open("w",encoding="utf-8",newline="") as stream:
        writer=csv.DictWriter(stream,fieldnames=table[0],lineterminator="\n")
        writer.writeheader()
        writer.writerows(table)
    print(name,len(table))

def shape(v):
    return round(v,5) if v is not None else ""

def quant(xs,q=.5):
    xs=sorted(xs)
    if not xs: return ""
    t=q*(len(xs)-1)
    lo=math.floor(t)
    return round(xs[lo]+(xs[math.ceil(t)]-xs[lo])*(t-lo),3)

def wilson(success,n):
    p=success/n
    z=1.959964
    m=p+z*z/(2*n)
    w=z*(p*(1-p)/n+z*z/(4*n*n))**.5
    return shape(max(0,(m-w)/(1+z*z/n))),shape(min(1,(m+w)/(1+z*z/n)))

def draft_band(num):
    for start,upper in [(1,5),(6,15),(16,30),(31,60),(61,90),(91,120),(121,150)]:
        if num<=upper:
            return f"{start:03d}-{upper:03d}"
    return "151+"

assert len(cohort)==2546 and len(hands)==128
assert (2009,118) not in cohort and (2011,69) not in cohort
all_gp=defaultdict(dict)
observed={}
undrafted=defaultdict(Counter)
# Hand and DOB are cross-checked against the pick key, never used alone for linkage.
def add(id_,key,year,dob,hand,cm,kg,role,name,gp,points=None,shots=None,saves=None):
    assert 2007<=year<=2025 and 0<gp<=90
    if 2008<=year<=2019:
        status="unknown" if dob in ("-","") else "drafted" if key[0] else "no_draft_record"
        undrafted[year,role][status]+=1
    if key not in cohort: return
    rec=cohort[key]
    assert (role=="G")== (rec["position"]=="G"),(key,name,role)
    if key in observed:
        assert observed[key]["id"]==id_ and observed[key]["dob"]==dob,(key,name)
    else:
        expected={clean(rec["alias"]),clean(re.sub(r"(?:LW|RW|C)/$", "", rec["name"]).strip())}
        aliases={(2012,169):"Vincent Hinostroza",(2019,72):"Ronald Attard",(2015,77):"Sam Montembeault"}
        if key in aliases: expected.add(clean(aliases[key]))
        assert clean(name) in expected,(key,name,expected)
        assert hand in ("L","R") and 140<=cm<=225 and 45<=kg<=150,(name,cm,kg,hand)
        observed[key]=dict(id=id_,dob=dob,hand=hand,cm=cm,kg=kg)
    assert year>=key[0] and year not in all_gp[key],(key,year)
    all_gp[key][year]=(gp,points,shots,saves)

# Earliest regular season per entrant. For the 2025/26 debutants use linked roster bios.
for r in sorted(sk,key=lambda r:r["season"]):
    pid=num(r["playerId"])
    if pid in bio:
        b=bio[pid]
        key=(num(b["draftYear"]),num(b["draftOverall"]))
        dob,cm,kg=b["birthDate"],num(b["height"])*2.54,num(b["weight"])*0.45359237
        name=names.get(pid,{}).get("name","")
    else:
        b=live[pid]
        key=(num(b["draft_year"]),num(b["draft_pick"]))
        dob,cm,kg=b["birth_date"],num(b["height_cm"]),num(b["weight_kg"])
        name=b["first_name"]+" "+b["last_name"]
    add(pid,key,num(r["season"]),dob,r["shootsCatches"],cm,kg,pos(r["positionCode"]),name,
        num(r["gamesPlayed"]),points=num(r["points"]))

# Missing draft metadata verified against the pick ledger and club announcements.
fix={("Justus Annunen","2000-03-11"):(2018,64),("Mads Sogaard","2000-12-13"):(2019,37)}
for r in sorted(gk,key=lambda r:r["season"]):
    if num(r["season"])>=2023: continue
    goalie=(r["name"],r["dob"])
    key=fix.get(goalie,(num(r["year"]),num(r["pick"])))
    add((clean(r["name"].split()[-1]),r["dob"]),key,num(r["season"]),r["dob"],hands.get(key),
        num(r["inches"])*2.54,num(r["lbs"])*.45359237,"G",r["name"],num(r["gp"]),
        shots=num(r["sa"]),saves=num(r["saves"]))

for r in sorted(full,key=lambda r:r["season"]):
    b=live[num(r["nhl_id"])]
    if b["position"]!="G": continue
    name=b["first_name"]+" "+b["last_name"]
    key={8481020:(2018,64),8481544:(2019,37)}.get(num(r["nhl_id"]),(num(b["draft_year"]),num(b["draft_pick"])))
    if key not in hands: continue
    assert b["shoots_catches"]==hands[key],(key,name,b["shoots_catches"],hands[key])
    add((clean(b["last_name"]),b["birth_date"]),key,int(r["season"][:4]),b["birth_date"],hands[key],
        num(b["height_cm"]),num(b["weight_kg"]),"G",name,num(r["gp"]),
        shots=num(r["shots_against"]),saves=num(r["saves"]))
assert len(observed)==len({r["id"]for r in observed.values()})
assert {k for k in observed if cohort[k]["position"]=="G"}==set(hands)
print("matched",len(observed))
records=[]
for k,r in sorted(cohort.items()):
    y,p=k
    role=pos(r["position"])
    data=dict(year=y,overall=p,round=num(r["round"]),pick_band=draft_band(p),role=role,
              country=r["country"].replace("Image","").strip(),position=r["position"])
    seasons=all_gp[k]
    data.update(gp7=sum(s[0] for t,s in seasons.items() if t<=y+6),seasons=seasons)
    if seasons:
        raw=observed[k]
        dob=date.fromisoformat(raw["dob"])
        first=min(seasons)
        data.update(raw,birth=dob,age_draft=(date(y,6,30)-dob).days/365.2425,first=first,
                    last=max(seasons),age_debut=age(dob,first),wait=first-y)
    records.append(data)

def segments():
    yield "all","all",records
    for field in ("year","round","country","position","pick_band","role"):
        for key in sorted({r[field]for r in records}):
            yield field,key,[r for r in records if r[field]==key]
    for role in ("F","D","G"):
        for band in sorted({r["pick_band"]for r in records if r["role"]==role}):
            yield "role_pick_band",role+"_"+band,[r for r in records if r["role"]==role and r["pick_band"]==band]

entry=[]
for field,key,group in segments():
    n=len(group)
    gp=[r["gp7"]for r in group]
    one=sum(g>0 for g in gp)
    low,high=wilson(one,n)
    entry.append(dict(dimension=field,bucket=key,picks=n,reached_by_cutoff=sum(bool(r["seasons"])for r in group),
                      reached_7=one,p_reach_7=shape(one/n),wilson_low=low,wilson_high=high,
                      gp7_mean=shape(mean(gp)),gp7_median=quant(gp),gp7_p90=quant(gp,.9),
                      p50gp_7=shape(sum(g>=50 for g in gp)/n),p100gp_7=shape(sum(g>=100 for g in gp)/n),
                      p200gp_7=shape(sum(g>=200 for g in gp)/n)))
save("entry",entry)

potential=[]
for field,key,group in segments():
    if field not in ("role_pick_band","role"): continue
    role=group[0]["role"]
    a,b=(25,100) if role=="G" else (50,200)
    levels=Counter(int(r["gp7"]>0)+int(r["gp7"]>=a)+int(r["gp7"]>=b)for r in group)
    for i in range(4):
        potential.append(dict(role=role,pick_band=group[0]["pick_band"]if field=="role_pick_band" else "all",
                              level=i,min_gp=[0,1,a,b][i],max_gp=[0,a-1,b-1,""][i],picks=len(group),
                              observations=levels[i],p=shape(levels[i]/len(group))))
save("workload",potential)

# Independent validation sample. Every modern pick has measured DOB and shooting/catching side.
recent=[]
for r in rows("../draft/archive.csv")+rows("../draft/picks.csv"):
    d=date.fromisoformat(r["birth_date"])
    y=num(r["year"])
    recent.append(dict(role=pos(r["position"]),birth=d,hand=r["shoots_catches"],
                       age_draft=(date(y,6,30)-d).days/365.2425,year=y))
traits=[]
histograms=[]
for role in ("F","D","G"):
    entrants=[r for r in records if r["seasons"] and r["role"]==role]
    for population,group in [("debut_by_cutoff_2008_2019",entrants),
                              ("all_picks_2023_2026",[r for r in recent if r["role"]==role])]:
        right=sum(r["hand"]=="R"for r in group)
        n=len(group)
        traits.append(dict(sample=population,role=role,n=n,hand_l=n-right,hand_r=right,
                           p_right=shape(right/n),
                           **{f"birth_q{i+1}":sum((r["birth"].month-1)//3==i for r in group)for i in range(4)},
                           **{f"{attr}_p{int(q*100)}":quant([r[attr] for r in group if attr in r],q)
                              for attr in ("age_draft","age_debut","wait","cm","kg")for q in (.1,.5,.9)}))
        for field in ("age_draft","age_debut","wait","cm","kg"):
            if field not in group[0]: continue
            step=5 if field in ("cm","kg") else 1
            buckets=Counter(math.floor(r[field]/step)*step for r in group)
            for x,count in sorted(buckets.items()):
                histograms.append(dict(sample=population,role=role,field=field,low_inclusive=x,high_exclusive=x+step,
                                       observations=count,denominator=n,p=shape(count/n)))
save("traits",traits)
save("distributions",histograms)

# Empirical time to debut. An opportunity y+0 is the NHL season starting in draft year y.
first_game=[]
for role in ("F","D","G"):
    group=[r for r in records if r["role"]==role]
    n=len(group)
    risk=n
    for wait in range(7):
        entered=sum(r.get("wait")==wait for r in group)
        first_game.append(dict(role=role,seasons_elapsed=wait,still_waiting=risk,first_game=entered,
                               hazard=shape(entered/risk),cumulative=shape((n-risk+entered)/n)))
        risk-=entered
save("debut",first_game)

# Departure = last NHL regular season followed by >= gap seasons away through the cutoff.
# The same administrative date is used for the entire risk set. Later returns erase an exit.
survival=[]
hazard=[]
peaks=[]
peak_summary=[]
for role in ("F","D","G"):
    group=[r for r in records if r["role"]==role and r["seasons"]]
    for gap in (2,3):
        end=2025-gap
        spells=[(min(r["last"],end)-r["first"]+1,r["last"]<=end)
                for r in group if r["first"]<=end]
        survival_prob=1
        for year in range(1,1+max(t for t,_ in spells)):
            risk=sum(t>=year for t,_ in spells)
            exits=sum(t==year and event for t,event in spells)
            cens=sum(t==year and not event for t,event in spells)
            survival_prob*=1-exits/risk
            survival.append(dict(role=role,absence_years=gap,duration=year,at_risk=risk,
                                 exits=exits,censored=cens,hazard=shape(exits/risk),
                                 survival=shape(survival_prob),p_left=shape(1-survival_prob)))
        exposure=defaultdict(list)
        for r in group:
            for y in r["seasons"]:
                if y<=end:
                    exposure[age(r["birth"],y)].append(y==r["last"])
        for a,outcome in sorted(exposure.items()):
            n,count=len(outcome),sum(outcome)
            low,high=wilson(count,n)
            hazard.append(dict(role=role,absence_years=gap,age=a,player_seasons=n,exits=count,
                               hazard=shape(count/n),wilson_low=low,wilson_high=high))
    # Restrict to a common 20-29 age span and three qualifying regular seasons.
    window=[r for r in group if age(r["birth"],2025)>=29 and age(r["birth"],r["year"])<=20]
    measures=("save_pct","gp") if role=="G" else ("points_per_game","gp")
    for metric in measures:
        values=[]
        for r in window:
            scores=[]
            for y,(gp,points,shots,saves) in r["seasons"].items():
                a=age(r["birth"],y)
                if not 20<=a<=29 or gp<20: continue
                if metric=="save_pct" and shots<500: continue
                score=gp if metric=="gp" else saves/shots if metric=="save_pct" else points/gp
                scores.append((score,-a))
            if len(scores)>=3: values.append(-max(scores)[1])
        for a in range(20,30):
            peaks.append(dict(role=role,metric=metric,age=a,n=len(values),peaks=values.count(a),
                              p_peak=shape(values.count(a)/len(values))))
        peak_summary.append(dict(role=role,metric=metric,observed_span=len(window),eligible=len(values),
                                 p25=quant(values,.25),median=quant(values),p75=quant(values,.75),
                                 avg=shape(mean(values))))
save("survival",survival)
save("exit_age",hazard)
save("peaks",peaks)
save("peak_summary",peak_summary)

undraft=[]
for y in [*range(2008,2020),"all"]:
    for role in ("F","D","G","all"):
        count=sum((v for (season,role_name),v in undrafted.items()
                   if (y=="all" or y==season) and (role=="all" or role==role_name)),Counter())
        n=count["drafted"]+count["no_draft_record"]
        undraft.append(dict(season=y,role=role,player_seasons=n+count["unknown"],unknown=count["unknown"],
                            drafted=count["drafted"],no_draft_record=count["no_draft_record"],
                            p_no_record=shape(count["no_draft_record"]/n)))
save("undrafted",undraft)
