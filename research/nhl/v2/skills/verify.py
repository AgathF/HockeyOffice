"""Focused verification of new v2 data. No simulation or scan of unrelated legacy tables."""
from collections import Counter, defaultdict
from statistics import median, mean
from pathlib import Path
import sys
import math

sys.path.insert(0,str(Path(__file__).resolve().parents[2]))
from edge import load, require, LAST
from model.ratings import KEYS, ROLES, _points
from model2 import PERSONAL, WINDOW


def holdout(tracking, regular, profiles):
    """Previous 2 seasons vs 2025/26 with advanced and event-derived corrections withheld."""
    for name in ("max_speed", "max_shot", "bursts_20plus", "distance_mi", "high_sog", "long_sog"):
        values = {}
        reference = defaultdict(list)
        for (pid, year), t in tracking.items():
            r = regular.get((pid, year))
            if not r or year not in WINDOW or name not in t:
                continue
            if int(float(r["gp"])) < 20:
                continue
            minutes = float(r["toi_seconds"]) / 60
            if not minutes:
                continue
            family = "both" if name == "max_speed" else profiles[pid]["role"]
            v = t[name]
            if name == "max_shot" and (v < 55 or int(float(r["shots"])) < 10):
                continue
            if name not in ("max_speed","max_shot"):
                v *= 60/minutes
            if name == "distance_mi":
                v *= 1.609344
            if name == "bursts_20plus":
                v = math.log1p(v)
            values[pid,year] = (v, minutes, family)
            if year != LAST:
                reference[family].append(v)
        ref = {k:median(v) for k,v in reference.items()}
        errors = defaultdict(list)
        for (pid, year), (x, _, family) in values.items():
            if year != LAST:
                continue
            sample, numerator = 0., 0.
            for prev in ("20232024","20242025"):
                if (pid,prev) in values:
                    score, minutes, _ = values[pid,prev]
                    w = WINDOW[prev]*(min(minutes,900) if name in ("max_shot","max_speed") else minutes)
                    sample += w
                    numerator += w*score
            if not sample:
                continue
            anchor = ref[family]
            prior = 220 if name == "max_speed" else 480
            for key, guess in [("group",anchor),("player",numerator/sample),
                               ("shrunk",(numerator+prior*anchor)/(sample+prior))]:
                errors[key].append(abs(x-guess))
        require(len(errors["group"]) >= 500, "insufficient holdout")
        print(name,len(errors["group"]),*(round(mean(errors[metric]),4) for metric in ("group","player","shrunk")))


def check(src, out):
    profiles = {r["nhl_id"]:r for r in load(out/"PlayerPotential.csv")}
    require(len(profiles)==2328, "roster count")
    tracking, seen = defaultdict(dict), set()
    for r in load(out/"TrackingStats.csv"):
        key = (r["nhl_id"],r["season"],r["game_type"],r["metric"])
        require(key not in seen and key[0] in profiles and key[1]<=LAST and key[2] in ("2","3"),key)
        require(not r["event_date"] or r["event_date"] <= "2026-08-01",key)
        require(r["source_url"].startswith("https://") and math.isfinite(float(r["value"])),key)
        seen.add(key)
        if key[2] == "2":
            tracking[key[:2]][key[3]] = float(r["value"])
    regular = {(r["nhl_id"],r["season"]):r for r in load(src/"SeasonStats.csv") if r["game_type"]=="2"}
    for (pid,season), reg in regular.items():
        if season != LAST:
            continue
        t = tracking[pid,season]
        if profiles[pid]["role"] == "G":
            require("g_near_sa" in t and "max_speed" not in t,pid)
        else:
            require(15<=t["max_speed"]<=26 and t["bursts_20plus"]>=t["bursts_22plus"], pid)
    # Independent NHL benchmarks in v2/skills/README.md.
    for pid,key,expected in [("8479359","max_speed",24.94),("8477492","max_speed",24.78),
                             ("8478402","max_speed",24.61),("8478402","bursts_20plus",681),
                             ("8478402","bursts_22plus",151),("8482095","max_shot",103.51)]:
        require(abs(tracking[pid,LAST][key]-expected)<.0051,(pid,key))
    event_rows = load(out/"SkillEvents.csv")
    require(len(event_rows)==len({r["nhl_id"] for r in event_rows})==1038,"event identities")
    require(sum(int(x["so_attempts"] or 0) for x in event_rows)==797,"shootout count")
    require(sum(int(x["so_goals"] or 0) for x in event_rows)==264,"shootout goals")
    skills, distribution = defaultdict(dict), defaultdict(Counter)
    for name in ("PlayerSkills","GoalieSkills"):
        for r in load(out/(name+".csv")):
            pid,k = r["nhl_id"],r["skill"]
            require(pid in profiles and k not in skills[pid] and 1<=int(r["value"])<=99,(pid,k))
            skills[pid][k] = int(r["value"])
            distribution[k][r["evidence"]] += 1
            prior = bool(int(profiles[pid]["prior_mask"]) & (1 << int(r["skill_index"])))
            require(prior==(r["evidence"] not in PERSONAL)==(not r["signal"]),(pid,k,"evidence"))
            if k in ("speed","acceleration"):
                require(r["signal"] in ("","max_speed","bursts_20plus+toi_seconds"),(pid,k,"wrong proxy"))
                if not prior:
                    require(any("max_speed" in tracking.get((pid,y),{}) for y in WINDOW),(pid,k,"missing observation"))
    for pid, p in profiles.items():
        role = p["role"]
        require(set(skills[pid])==set(KEYS["G" if role=="G" else "S"]),pid)
        for key,weights in ROLES.items():
            if p["role_"+key]:
                actual = sum(skills[pid][k]*w for k,w in weights.items())/100
                require(actual==float(p["role_"+key]),(pid,key))
        require(_points(float(p["role_"+role]))==int(p["overall"])<=int(p["potential"])<=99,pid)
    for r in load(out/"SkillCoverage.csv"):
        require(all(int(r[k])==distribution[r["skill"]][k] for k in ("direct","proxy","age","group")),r["skill"])
    for r in load(out/"PlayerPositions.csv"):
        if r["grade_basis"]:
            require(float(r["projected_grade"])==float(profiles[r["nhl_id"]]["role_"+r["grade_basis"]]),r["nhl_id"])
    for r in load(out/"PlayerStyle.csv"):
        pid = r["nhl_id"]
        if not r["special_teams_basis"]:
            continue
        mins = sum(float(r[k+"_minutes_est_202526"] or 0) for k in ("pp","pk"))
        require(mins <= float(regular[pid,LAST]["toi_seconds"])/60 + .26, pid)
        if r["pk_sa_202526"]:
            require(0 <= float(r["pk_save_fraction_202526"]) <= 1, pid)
        if r["pp_goals60_est_202526"]:
            require(float(r["pp_minutes_est_202526"]) >= 30, pid)
    require(len(distribution) == 58, "incomplete skill coverage")
    print("Validated tracking, events, skill evidence and role scores",len(profiles),len(seen))
    holdout(tracking, regular, profiles)


if __name__ == "__main__":
    check(Path(sys.argv[1]), Path(sys.argv[2]))
