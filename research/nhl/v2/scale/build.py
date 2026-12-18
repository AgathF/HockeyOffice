"""Day-zero comparison of league evidence. No game/roster writes. Python >= 3.10."""
import csv
import hashlib
import json
import os
import sys
from collections import Counter, defaultdict
from pathlib import Path
from statistics import median, mean

NHL = Path(__file__).resolve().parents[2]
ROOT = NHL.parents[1]
G31 = Path(os.getenv("G31_PRIVATE", ROOT.parent / "Data-G31-v2/private"))
LOCAL = Path(os.getenv("SCALE_INPUT", NHL / "local/scale/input"))
STRICT = G31 / "verified/strict"
BASE = G31 / "baseline/snapshot"
SOURCES = {
    "max_kmh": "https://www.khl.ru/news/2025/12/10/554592.html",
    "bursts32": "https://www.khl.ru/news/2026/03/22/559842.html",
    "accelerations2": "https://www.khl.ru/news/2026/03/12/559356.html",
}
RATES = ("shots", "hits", "blocks")
VERSION = "G8.1.2-scale.1"


def read(path, sep=";"):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter=sep))


def locked(path, sha, sep=","):
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    if digest != sha:
        raise ValueError(f"{path.name}: expected {sha}, got {digest}")
    return read(path, sep)


def save(out, name, rows):
    fields = dict.fromkeys(k for row in rows for k in row)
    with (out / ("Scale" + name + ".csv")).open("w", encoding="utf-8", newline="") as stream:
        w = csv.DictWriter(stream, fieldnames=[*fields, "model", "as_of"],
                           delimiter=";", lineterminator="\n")
        w.writeheader()
        for row in rows:
            w.writerow(dict({k: round(v, 6) if isinstance(v, float) else v for k,v in row.items()},
                            model=VERSION, as_of="2026-08-01"))
    print("Scale" + name, len(rows))


def index(rows, col):
    mapped = {r[col]: r for r in rows}
    if len(rows) != len(mapped):
        raise ValueError(f"duplicate key: {col}")
    return mapped


def band(age):
    return "U18" if age < 18 else "18-22" if age < 23 else "23-26" if age < 27 else "27-30" if age < 31 else "31+"


def clamp(x, a, b):
    return max(a, min(x, b))


def quantile(xs, p):
    s = sorted(xs)
    x = p * (len(s)-1)
    j = int(x)
    return s[j] + (x-j) * (s[min(j+1,len(s)-1)] - s[j])


def stats(xs):
    return dict(observations=len(xs), mean=mean(xs), p10=quantile(xs,.10),
                p50=median(xs), p90=quantile(xs,.90), small_sample=int(len(xs)<10))


def per60(value, minutes):
    return float(value) * 60 / minutes if minutes and value not in ("",None) else None


def number(x):
    return float(x) if x not in ("", None) else None


def diff(x, y):
    return x-y if x is not None and y is not None else None


def historical_measurements():
    """Only join the archived KHL snapshot after the G3 identity and date checks."""
    folder = Path(os.getenv("G3_RESEARCH", ROOT.parent/"Research-G3"))
    proof = locked(folder/"opening/position-evidence.csv",
                   "103f397a5724ba64c79d3356ad943bfb715a26c941676e5cc86b56063c75a39a")
    data = (folder/"inputs/history-KHL.json").read_bytes()
    if hashlib.sha256(data).hexdigest()!="df614586848aaa2bdace17c8a508a5eb73b70daa938dfb15cbeafc81ae7c7950":
        raise ValueError("unrecognized historical roster")
    by_observation = defaultdict(set)
    for t in json.loads(data):
        assert t["season"]=="2025-2026"
        for name,pos,birth,h,w,*_ in t["players"]:
            if "'" in h:
                ft,inch = h.rstrip('"').split("'")
                cm = round((int(ft)*12+int(inch))*2.54)
                kg = round(float(w)*.45359237)
            else:
                cm,kg = int(h),int(w)
            if 150<=cm<=225 and 50<=kg<=155:
                obs = f"{name} · {birth} · {cm} см · KHL · {pos}"
                by_observation[t["url"],obs].add((cm,kg))
    matches = defaultdict(dict)
    for x in proof:
        if x["field"]=="profile" and x["source_season"]=="2025/26" and x["as_of"]=="2026-08-01":
            for pair in by_observation[x["url"],x["observation"]]:
                matches[x["player_id"]][pair] = x["url"]
    return {i:(*pair,records[pair]) for i,records in matches.items() if len(records)==1 for pair in records}


K25_SHA = "a95995f33ccf895eba950c6ee53fedc54d15ddf00a86a337a9638205a9166d59"


def freeze(directory):
    """Project only the research fields required by this comparison, never private application state."""
    ids = index(locked(STRICT/"id-map.csv", "c0a2413a3f14747285bde449bcac34613adf45dccac26112c389073224bfb743"),"player_id")
    slots = index(locked(BASE/"archive-positions.csv", "4e119e6a2d2e5d1d2221b01c278fe4694c1919fc79ff648907c44072e35f19e6"),"player_id")
    obs = locked(BASE/"observations.csv", "6fdb3e298417ebbe3e12120a9c35934c2a0b491ec1785302da85e0c3270de95e")
    body = historical_measurements()
    names = index(locked(ROOT/"LeaguePlayers.csv", "af89870ea59d10dde190a6ffb957d80cc3fb85470c3f00897831de06b2235d03", ";"), "id")
    khl = index([x for x in obs if x["feed"]=="K25" and x["source_season"]=="2025/26"],"player_id")
    review = index(locked(BASE/"version-review.csv", "bdc12224830e78abb7613b12333c9528ee821f90a07f658f8d3012f398f9e2ae"),"player_id")
    skills = defaultdict(dict)
    for x in locked(STRICT/"skills-start.csv", "0364b88a7c3eda69bc0b2c70ebb77f37e5081707edf552a4c268ce3f83f602d9"):
        assert x["as_of"]=="2026-08-01"
        skills["KHL",x["player_id"]][x["key"]] = int(x["value"])
    rows = []
    for i,x in khl.items():
        info = ids[i]
        assert info["game_position"]==x["role"] and info["start_day"]=="0" and info["action"]=="REVIEW"
        assert slots[i]["as_of"]=="2026-08-01"
        cm,kg,url = body.get(i,(None,None,None))
        row = {k:x[k] for k in ("player_id","rec_id","team","role","games","seconds","goals",
                               "assists","shots","saves","hits","blocks","reference")}
        row.update(age_ref=info["age_ref"],name=names[i]["name"],height_cm=cm,weight_kg=kg,measurement_url=url,
                   alternate=review[i]["alternate"],alternate_ref=review[i]["alternate_ref"])
        for k in ("LW","C","RW","LD","RD","G","shoots"):
            row[k] = slots[i][k]
        for k in ("aggression","shot_block","passing","discipline","stick_check"):
            row["skill_"+k] = skills["KHL",i].get(k)
        rows.append(row)
    directory.mkdir(exist_ok=True,parents=True)
    file = directory/"K25.csv"
    with file.open("w",encoding="utf-8",newline="") as stream:
        writer = csv.DictWriter(stream,fieldnames=list(rows[0]),delimiter=";",lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)
    print("K25",len(rows),hashlib.sha256(file.read_bytes()).hexdigest())


def assemble(inp):
    people = index(inp("Players"), "nhl_id")
    potentials = index(inp("PlayerPotential"), "nhl_id")
    links = index([x for x in inp("PlayerIdentities") if x["status"]=="matched"], "existing_id")
    frozen = locked(LOCAL/"K25.csv", K25_SHA, ";")
    khl = index(frozen,"player_id")
    skills = defaultdict(dict)
    for i,x in khl.items():
        skills["KHL",i] = {k.removeprefix("skill_"):int(v) for k,v in x.items() if k.startswith("skill_") and v}
    for x in inp("PlayerSkills")+inp("GoalieSkills"):
        if (x["evidence"] in {"direct","proxy"} if "evidence" in x else
            x["method"]=="stat_proxy" and x["skill"] not in {"speed","acceleration"}):
            skills["NHL",x["nhl_id"]][x["skill"]] = int(x["value"])
    tracking = defaultdict(dict)
    telemetry = locked(LOCAL/"telemetry.csv", "11b9cd517072ca071ce1e971afbe22134d11b2aac2d0ae8367f909c22b849de9", ";")
    for x in telemetry:
        i = x["existing_id"]
        if not i:
            continue
        assert x["club"]==khl[i]["team"] and khl[i]["name"].endswith(x["name"])
        k = x["metric"]
        tracking["KHL",i][k] = float(x["value"])
        tracking["KHL",i][k+"_source"] = SOURCES[k]
    for x in inp("TrackingStats"):
        if x["season"]!="20252026" or x["game_type"]!="2":
            continue
        if x["metric"]=="max_speed" and x["unit"]=="mph":
            k,v = "max_kmh", float(x["value"])*1.609344
        elif x["metric"]=="bursts_20plus" and x["unit"]=="count":
            k,v = "bursts20mph", float(x["value"])
        else:
            continue
        t = tracking["NHL",x["nhl_id"]]
        if k not in t or v >= t[k]:
            t[k] = v
            t[k+"_source"] = x["source_url"]

    nhl = {(x["nhl_id"], int(x["season"][:4])):x for x in inp("SeasonStats") if x["game_type"]=="2" and x["league"]=="NHL"}
    goal = index([x for x in inp("GoalieStats") if x["game_type"]=="2" and x["season"]=="20252026"],"nhl_id")
    players = []
    for (i,y),x in nhl.items():
        if y != 2025:
            continue
        p = people[i]
        role = potentials[i]["role"]
        pos = {"L":"LW","R":"RW"}.get(p["position"],p["position"])
        if role=="G":
            sv = float(goal[i]["save_pct"]) if goal[i]["save_pct"] else None
        else:
            sv = None
        players.append(dict(league="NHL", season="20252026", person_id=p["person_id"],
                            nhl_id=i, player_key=i, player_name=p["first_name"]+" "+p["last_name"],
                            clubs=x["clubs"], position=role, slot=pos, slot_basis="player_register",
                            shoots=p["shoots_catches"] if role!="G" else None,
                            height_cm=number(p["height_cm"]),weight_kg=number(p["weight_kg"]),
                            measurement_url=p.get("measurement_url") or p.get("bio_source_url"),
                            age=int(p["age"]), games=int(x["gp"]), minutes=float(x["toi_seconds"])/60,
                            goals=number(x["goals"]) if role!="G" else None,
                            assists=number(x["assists"]) if role!="G" else None,
                            save_fraction=sv, source="SeasonStats/"+x["source"],
                            source_key=i, **{k:number(x[k]) for k in RATES}))
    for i,x in khl.items():
        pos = next((k for k in ("LW","C","RW","LD","RD","G") if x[k]=="3"),x["role"])
        nhl_id = links.get(i,{}).get("nhl_id")
        if nhl_id:
            assert people[nhl_id]["person_id"]==i
        goalie = x["role"]=="G"
        sv = float(x["saves"])/float(x["shots"]) if goalie and float(x["shots"]) else None
        players.append(dict(league="KHL", season="20252026", person_id=i, nhl_id=nhl_id,
                            player_key=i, player_name=x["name"], clubs=x["team"],
                            position=x["role"], slot=pos, slot_basis="archive_2025_26" if pos!=x["role"] else "class",
                            shoots=x["shoots"] if not goalie else None,
                            height_cm=number(x["height_cm"]),weight_kg=number(x["weight_kg"]),measurement_url=x["measurement_url"],
                            comparison_note=x["alternate"],comparison_url=x["alternate_ref"],
                            age=int(x["age_ref"]), games=int(x["games"]), minutes=float(x["seconds"])/60,
                            goals=number(x["goals"]), assists=number(x["assists"]),
                            save_fraction=sv, source=x["reference"],source_key=x["rec_id"],
                            **{k:number(x[k]) if not goalie else None for k in RATES}))
    assert len({(p["league"],p["person_id"]) for p in players})==len(players)
    return players, skills, tracking, nhl, telemetry


def reconcile(players):
    """Use a consistent third-source regular-season line for disputed points only."""
    lines = defaultdict(list)
    for x in locked(LOCAL/"scoring.csv", "a71785039b70c222848dc91e6b24600646aae7d0f6ca5f1a4da514666c272734", ";"):
        lines[x["player"].replace("ё","е")].append(x)
    for p in players:
        if p["league"]!="KHL" or p["position"]=="G":
            continue
        conflicts = {k:tuple(map(int,v.split("/"))) for part in p["comparison_note"].split("|")
                     if "=" in part for k,v in [part.split("=")]}
        if "goals" not in conflicts and "assists" not in conflicts:
            continue
        matches = lines.pop(p["player_name"].replace("ё","е"))
        assert len({x["source_url"] for x in matches})==1
        assert (len(matches)>1 and p["clubs"]=="Все команды" or
                len(matches)==1 and matches[0]["club"]==p["clubs"].replace("Шанхай Дрэгонс","Драконы"))
        count = {k:sum(int(x[k]) for x in matches) for k in ("games","goals","assists",*RATES)}
        for k in ("goals","assists"):
            assert count[k] in conflicts.get(k,(p[k],))
        if count["games"] not in conflicts.get("games",(p["games"],)):
            p["additional_check"] = {
                "Александр Яремчук": "https://www.sports.ru/hockey/person/alexander-yaremchuk/career/",
                "Максим Белоусов": "https://www.sports.ru/tags/161161900/"
            }[p["player_name"]]
        seconds = 0
        for z in matches:
            m,s = map(int,z["atoi"].split(":"))
            seconds += int(z["games"])*(60*m+s)
        p.update(count, minutes=seconds/60, crosscheck_url=matches[0]["source_url"],
                 crosscheck_teams="|".join(z["club"] for z in matches))
    assert not lines


def score(players, skills, tracking, inp):
    factors = {(x["group"],x["league"]): x for x in inp("EqFactors")}
    ref = index(inp("EqReference"),"position")
    totals = defaultdict(Counter)
    for p in players:
        p["points"] = p["goals"]+p["assists"] if p["assists"] is not None and p["goals"] is not None else None
        p["points_basis"] = ("club_match_centre" if p.get("crosscheck_url") else
                             "as_reported" if p["points"] is not None else None)
        if p["points"] is not None:
            v = dict(games=p["games"], points=p["points"], n=1)
            totals[p["league"],p["clubs"]].update(v)
            totals[p["league"],None].update(v)
    for p in players:
        league,i,pos = p["league"],p["player_key"],p["position"]
        goalie = pos=="G"
        gp, minutes = p["games"],p["minutes"]
        p["avg_minutes"] = minutes/gp
        p["age_band"] = band(p["age"])
        p["season_games_fraction"] = gp/(82 if league=="NHL" else 68)
        p["usage"] = ("reserve" if (minutes<1200 if goalie else
                      p["season_games_fraction"]<.5 or p["avg_minutes"]<(12 if pos=="F" else 16)) else "regular")
        p["peer_ratio"] = None
        t,all_t = totals[league,p["clubs"]],totals[league,None]
        if p["points"] is not None and (league=="KHL" and p["clubs"]!="Все команды" or
                                       league=="NHL" and len(p["clubs"])==3):
            if t["n"]>=11 and t["games"]-gp>=250:
                others = (t["points"]-p["points"])/(t["games"]-gp)
                p["peer_ratio"] = clamp(others/(all_t["points"]/all_t["games"]),.75,1.25)
        for k in (*RATES,"goals","assists","points"):
            p[k+"_per60"] = per60(p[k],minutes)
        p.update(tracking[league,i])
        for k in ("aggression","shot_block","passing","finishing","discipline","stick_check","speed","g_reaction"):
            p["skill_"+k] = skills[league,i].get(k)
        p["signal"] = "workload_adjusted_sv" if goalie else "context_adjusted_points"
        p["status"] = ("short_sample" if gp < (10 if goalie else 15) or minutes<=0 else
                       "missing_input" if (p["save_fraction"] if goalie else p["points"]) is None else "estimated")
        p["indicator_confidence"] = (None if p["status"]!="estimated" else
            "low" if (goalie and (league=="KHL" or minutes<1500)) or
            (not goalie and (gp<40 or p["peer_ratio"] is None)) else "medium")
        p["equivalent"] = p["indicator"] = p["low"] = p["high"] = None
        if p["status"]!="estimated":
            continue
        f = factors["G" if goalie else "S",league]
        mu,sd = float(ref[pos]["mean"]),float(ref[pos]["sd"])
        def translate(coef):
            if goalie:
                return .896+(p["save_fraction"]+coef/100-.896)*minutes/(minutes+1500)
            prior, m = (.45,15) if pos=="F" else (.27,19)
            opportunity = clamp(p["avg_minutes"]/m,.6,1.4)**.5
            return coef*(p["points"]+6*prior)/(gp+6)/opportunity/(p["peer_ratio"] or 1)**.25
        for key,dest in (("estimate","indicator"),("bootstrap_p05","low"),("bootstrap_p95","high")):
            value = translate(float(f[key]))
            if key=="estimate":
                p["equivalent"] = value
            p[dest] = clamp(75+8*(value-mu)/sd,1,99)
        assert p["low"]<=p["indicator"]<=p["high"]


def groups(p):
    groups = [p["position"]]
    if p["slot"] != p["position"]:
        groups.append(p["slot"])
    if p["position"]=="D" and p["shoots"] in ("L","R"):
        groups.append("D_shoots_"+p["shoots"])
    return groups


def reports(players,telemetry):
    distributions = defaultdict(list)
    selection = defaultdict(list)
    metrics = ["age","height_cm","weight_kg","avg_minutes","peer_ratio","games","indicator","shots_per60","hits_per60",
               "blocks_per60","goals_per60","assists_per60","points_per60","save_fraction",
               "max_kmh","bursts20mph","bursts32","accelerations2"]
    metrics += [k for k in players[0] if k.startswith("skill_")]
    for p in players:
        if p["status"]=="short_sample":
            continue
        for pos in groups(p):
            if p["indicator"] is not None:
                selection[p["league"],pos].append(p)
            for k in metrics:
                if p.get(k) is None:
                    continue
                for a in ("all",p["age_band"]):
                    distributions[p["league"],pos,a,k,"eligible"].append(p[k])
    for t in telemetry:
        distributions["KHL","S","all",t["metric"],"published_leaders"].append(float(t["value"]))
    for k in ("max_kmh","bursts20mph"):
        best = {}
        for p in players:
            if p["league"]=="NHL" and p.get(k) is not None and len(p["clubs"])==3:
                best[p["clubs"]] = max(p[k],best.get(p["clubs"],0))
        if best:
            distributions["NHL","S","all",k,"single_team_leaders"].extend(best.values())
    output = [dict(league=l,position=pos,age_band=a,metric=k,sample=sample,**stats(vals))
              for (l,pos,a,k,sample),vals in sorted(distributions.items())]
    examples = []
    for (l,pos), ps in sorted(selection.items()):
        reg = [p for p in ps if p["usage"]=="regular"]
        med = median(p["indicator"] for p in reg) if reg else None
        for group, rows in (("leaders",reg), ("median",reg),
                            ("reserves",[p for p in ps if p["usage"]=="reserve"]),
                            ("young",[p for p in ps if p["age"]<=22])):
            def sortkey(p):
                return (abs(p["indicator"]-med) if group=="median" else -p["equivalent"],-p["minutes"],p["player_key"])
            for rank,p in enumerate(sorted(rows,key=sortkey)[:5],1):
                examples.append(dict(league=l,position=pos,cohort=group,rank=rank,pool=len(rows),
                    **{k:p[k] for k in ("person_id","nhl_id","player_name","clubs","slot","shoots","age","games","usage",
                        "avg_minutes","peer_ratio","signal","equivalent","indicator","indicator_confidence","low","high","points_per60","save_fraction",
                        "blocks_per60","hits_per60")}))
    return output, examples

def club_context(inp):
    """Season scoring environment. No shift-level or causal interpretation."""
    entries = defaultdict(list)
    for x in locked(LOCAL/"context.csv", "9ff0fb9987d4fd101c1785596a0c9b95f96d7cc8c2d047f6d8f2a8073067d7d0", ";"):
        y = int(x["year"])
        assert int(x["club_gp"])==68 and y<=2025
        url = f"https://en.wikipedia.org/wiki/{y}%E2%80%93{str(y+1)[-2:]}_KHL_season"
        ratio = float(x["club_gf"])*int(x["league_teams"])/int(x["league_gf"])
        entries[x["nhl_id"],"KHL",y].append((int(x["games"]),ratio,x["club"],url))
    results = {(x["club"],x["season"]):x for x in inp("Results")}
    sums = defaultdict(Counter)
    for x in results.values():
        sums[x["season"]].update(gp=int(x["gp"]),gf=int(x["goals_for"]))
    for x in inp("PlayerHistory"):
        y = int(x["season"][:4])
        if x["game_type"]!="2" or x["league"]!="NHL" or not 2023<=y<=2025:
            continue
        row = results.get((x["club"],x["season"]))
        if row:
            total = sums[x["season"]]
            ratio = float(row["goals_for"])/int(row["gp"])/(total["gf"]/total["gp"])
            entries[x["nhl_id"],"NHL",y].append((int(x["gp"]),ratio,x["club"],row["source_url"]))
    makeup = {}
    for key,rows in entries.items():
        gp = sum(x[0] for x in rows)
        if gp:
            makeup[key] = (gp,sum(g*r for g,r,c,u in rows)/gp,
                           "|".join(c for g,r,c,u in rows),"|".join(sorted({u for g,r,c,u in rows})))
    return makeup


def transitions(inp, players, nhl):
    added = defaultdict(list)
    for x in locked(LOCAL/"deployment.csv", "c78529314ea5ba2775818b1c8b03c73523988083be5ffadd014a170b26d90a31", ";"):
        added[x["nhl_id"],int(x["year"])].append(x)
    khl = {p["nhl_id"]:p for p in players if p["league"]=="KHL" and p["nhl_id"]}
    people = index(inp("Players"),"nhl_id")
    old = {(x["nhl_id"],int(x["year"])):x for x in inp("EqMinutes")}
    context = club_context(inp)
    pairs = []
    used = set()
    for x in inp("EqPairs"):
        i,pos,age = x["nhl_id"],x["position"],int(x["age_at_transition"])
        dst,src = x["league_to"],x["league_from"]
        direct = {src,dst}=={"NHL","KHL"}
        row = dict(nhl_id=i,person_id=people[i]["person_id"],position=pos,age_at_transition=age,age_band=band(age),
                   league_from=src,league_to=dst,year_from=int(x["year_from"]),year_to=int(x["year_to"]),
                   direct_khl_nhl=int(direct),original_both_toi=int(bool(x["toi_from"] and x["toi_to"])))
        assert row["year_from"]+1==row["year_to"]<=2025
        for side,league in (("from",src),("to",dst)):
            y = int(x["year_"+side])
            gp = int(x["gp_"+side])
            toi = number(x["toi_"+side])
            sample,source = {},None
            if league=="KHL" and (i,y) in added:
                parts = added[i,y]
                assert sum(int(z["gp"]) for z in parts)==gp
                def seconds(z):
                    m,s = map(int,z["mean_toi"].split(":"))
                    return int(z["gp"])*(m*60+s)
                new_toi = sum(map(seconds,parts))/gp/60
                if toi is not None:
                    assert abs(new_toi-toi)<0.02
                toi = new_toi
                sample = {k:sum(int(z[k]) for z in parts) for k in RATES}
                source = parts[0]["source_url"]
                used.add((i,y))
            elif league=="KHL" and (i,y) in old:
                source = old[i,y]["source_url"]
            elif league=="KHL" and y==2025 and i in khl and gp==khl[i]["games"]:
                sample = khl[i]
                source = sample["source"]
                toi = sample["avg_minutes"]
            elif league=="NHL" and (i,y) in nhl and gp==int(nhl[i,y]["gp"]):
                sample = nhl[i,y]
                source = "SeasonStats/"+sample["source"]
            c = context.get((i,league,y))
            if c and gp!=c[0]:
                c = None
            row["context_ratio_"+side] = c[1] if c else None
            row["context_clubs_"+side] = c[2] if c else None
            row["context_url_"+side] = c[3] if c else None
            row["detail_source_"+side] = source or "EqPairs/"+x["source_"+side]
            row["gp_"+side] = gp
            row["toi_"+side] = toi
            row["peer_ratio_"+side] = number(x["peer_ratio_"+side])
            minutes = gp*toi if toi else None
            if pos=="G":
                row["sv_pct_"+side] = 100*float(x["sv_"+side])
                row["workload_minutes_"+side] = minutes
            else:
                g,a = int(x["goals_"+side]),int(x["assists_"+side])
                row["points_per_game_"+side] = (g+a)/gp
                for k,v in (("points",g+a),("goals",g),("assists",a),*((k,sample.get(k)) for k in RATES)):
                    row[k+"_per60_"+side] = per60(v,minutes)
        keys = (["toi","workload_minutes","sv_pct"] if pos=="G" else
                ["toi","points_per_game","points_per60","goals_per60","assists_per60",
                 "shots_per60","blocks_per60","hits_per60","context_ratio"])
        for k in keys:
            row["delta_"+k] = diff(row[k+"_to"],row[k+"_from"])
        row["both_toi"] = int(row["delta_toi"] is not None)
        if pos!="G" and row["both_toi"]:
            d = row["delta_toi"]
            row["role_shift"] = "more" if d>=2 else "less" if d<=-2 else "similar"
            # Exact decomposition of the change in points/game with symmetric minutes and scoring rates.
            row["usage_ppg"] = d*(row["points_per60_to"]+row["points_per60_from"])/120
            row["rate_ppg"] = row["delta_points_per60"]*(row["toi_to"]+row["toi_from"])/120
            assert abs(row["usage_ppg"]+row["rate_ppg"]-row["delta_points_per_game"])<1e-8
        else:
            row["role_shift"] = None
        pairs.append(row)
    assert used==set(added)
    assert len({(x["nhl_id"],x["year_from"]) for x in pairs})==len(pairs)==611
    assert len({x["nhl_id"] for x in pairs})==315
    return pairs


def effects(pairs):
    """All transitions retain their chronological direction. Direct rows align NHL minus KHL."""
    bins = defaultdict(list)
    for x in pairs:
        pos = x["position"]
        if x["direct_khl_nhl"]:
            orientation = 1 if x["league_to"]=="NHL" else -1
            scopes = [("direct","all",orientation),
                      ("by_age",x["age_band"],orientation),
                      ("by_direction",x["league_from"]+"_to_"+x["league_to"],orientation)]
            if pos!="G" and x["both_toi"]:
                scopes.append(("known_toi","all",orientation))
                delta = orientation*x["delta_toi"]
                scopes.append(("by_usage","more_NHL" if delta>=2 else "less_NHL" if delta<=-2 else "similar",orientation))
            if pos!="G" and x.get("delta_context_ratio") is not None:
                d = x["delta_context_ratio"]*orientation
                scopes.append(("by_team_scoring","higher_NHL" if d>=.05 else "lower_NHL" if d<=-.05 else "similar",orientation))
        else:
            scopes = []
        scopes.append(("chronological",x["league_from"]+"_to_"+x["league_to"],1))
        for scope,part,orientation in scopes:
            for role in ([pos,"S"] if pos!="G" and scope!="chronological" else [pos]):
                for k,v in x.items():
                    if v is not None and (k.startswith("delta_") or k in {"usage_ppg","rate_ppg"}):
                        bins[scope,part,role,k].append((x["nhl_id"],orientation*v))
    results = []
    for (scope,part,pos,metric),samples in sorted(bins.items()):
        players = defaultdict(list)
        for i,v in samples:
            players[i].append(v)
        unique = [mean(xs) for xs in players.values()]
        results.append(dict(scope=scope,subgroup=part,position=pos,metric=metric,
                            direction="to_minus_from" if scope=="chronological" else "NHL_minus_KHL",
                            transitions=len(samples),positive_players=sum(x>0 for x in unique),**stats(unique)))
    return results


def ranks(rows, key):
    """Tie-aware percentile within league and broad playing position."""
    out = {}
    ordered = sorted(rows,key=lambda x:x[key])
    j=0
    while j<len(ordered):
        k=j+1
        while k<len(ordered) and ordered[k][key]==ordered[j][key]:
            k+=1
        for p in ordered[j:k]:
            out[p["player_key"]] = 50*(k+j)/len(ordered)
        j=k
    return out


def audit(players):
    flags = []
    tests = [("passing","assists_per60"),("shot_block","blocks_per60"),("aggression","hits_per60"),
             ("finishing","goals_per60"),("g_reaction","save_fraction"),("speed","max_kmh")]
    for league in ("NHL","KHL"):
        for pos in ("F","D","G"):
            rows = [p for p in players if p["league"]==league and p["position"]==pos and
                    p["minutes"]>=(1200 if pos=="G" else 600) and p["games"]>=30]
            for skill,metric in tests:
                field = "skill_"+skill
                comparable = [p for p in rows if p[field] is not None and p.get(metric) is not None]
                if len(comparable)<25:
                    continue
                model = ranks(comparable,field)
                observed = ranks(comparable,metric)
                for p in comparable:
                    i = p["player_key"]
                    gap = model[i]-observed[i]
                    if abs(gap)>=50:
                        flags.append(dict(league=league,position=pos,person_id=p["person_id"],nhl_id=p["nhl_id"],
                            player_name=p["player_name"],skill=skill,model_value=p[field],metric=metric,
                            measured_value=p[metric],minutes=p["minutes"],compared_players=len(comparable),
                            model_percentile=model[i],metric_percentile=observed[i],difference_pp=gap,
                            review="possible_overestimate" if gap>0 else "possible_underestimate",
                            apply_automatically=0))
    return sorted(flags,key=lambda x:-abs(x["difference_pp"]))


def build(source, out):
    out.mkdir(exist_ok=True,parents=True)
    def inp(name):
        return read(source/(name+".csv"))
    players,skills,tracking,nhl,telemetry = assemble(inp)
    reconcile(players)
    score(players,skills,tracking,inp)
    dist,examples = reports(players,telemetry)
    pairs = transitions(inp,players,nhl)
    delta = effects(pairs)
    flagged = audit(players)
    assert all(1<=x["indicator"]<=99 for x in examples)
    assert all(r["games"]>0 for r in players)
    assert all(p.get("skill_speed") is None for p in players if p["league"]=="KHL")
    for table,rows in (("Profiles",players),("Distribution",dist),("Examples",examples),
                       ("Transitions",pairs),("Effects",delta),("Review",flagged)):
        save(out,table,rows)
    print("Direct KHL / NHL skater transitions with bilateral ATOI:",
          sum(x["both_toi"] for x in pairs if x["direct_khl_nhl"] and x["position"]!="G"))


if __name__=="__main__":
    if sys.argv[1]=="--freeze":
        freeze(Path(sys.argv[2]))
    else:
        build(Path(sys.argv[1]), Path(sys.argv[2]))
