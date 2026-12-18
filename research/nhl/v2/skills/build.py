"""CLI: python v2/skills/build.py <input CSV folder> <output CSV folder>."""
from collections import defaultdict, Counter
import csv
from pathlib import Path
from statistics import median, mean
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from edge import load, save, require, CACHE, SOURCES, LAST, build_tracking
import model2 as model
import events


def context(profiles, styles):
    # Recalculate weighted teammate and opponent OVR only. The v1 contribution ridge is independent of OVR.
    games = defaultdict(list)
    with (CACHE / "box25.csv").open(encoding="utf-8-sig", newline="") as stream:
        for r in csv.DictReader(stream):
            if r["seasonIdx"] != "2":
                continue
            minutes, seconds = map(int, r["toi"].split(":"))
            sec = minutes*60 + seconds
            if sec:
                games[r["gameid"]].append((r["playerId"], r["teamloc"], sec))
    require(len(games) == 1312, "box score coverage")
    result = defaultdict(lambda: [0.,0.,0.])
    for game, rows in games.items():
        total, seconds = Counter(), Counter()
        for pid, team, sec in rows:
            total[team] += profiles[pid]["overall"]*sec
            seconds[team] += sec
        for pid, team, sec in rows:
            opposite = "away" if team == "home" else "home"
            result[pid][0] += sec*(total[team]-sec*profiles[pid]["overall"])/(seconds[team]-sec)
            result[pid][1] += sec*total[opposite]/seconds[opposite]
            result[pid][2] += sec
    for pid, (own, opp, weight) in result.items():
        styles[pid].update(teammate_overall=round(own/weight, 2), opponent_overall=round(opp/weight, 2))


def distributions(source, prof, skills):
    out = [x for x in source if x["league"] != "NHL"]
    piles = defaultdict(list)
    for pid, p in prof.items():
        if not int(p["regular_gp"]):
            continue
        age = int(p["age"])
        band = "U18" if age<18 else "18-22" if age<23 else "23-26" if age<27 else "27-30" if age<31 else "31+"
        values = {k:int(r["value"]) for k,r in skills[pid].items() if r["evidence"] in model.PERSONAL}
        values.update(overall=p["overall"], potential=int(p["potential"]))
        for key, value in values.items():
            for group in ("all", band):
                piles[p["role"],group,key].append(value)
    for (role, group, key), vals in sorted(piles.items()):
        s = sorted(vals)
        def pct(k):
            i = k*(len(s)-1)
            return round(s[int(i)]+(i-int(i))*(s[min(int(i)+1,len(s)-1)]-s[int(i)]),3)
        out.append(dict(league="NHL", position=role, age_group=group, metric=key,
                        basis="NHL EDGE v2 2023-26", as_of="2026-08-01", players=len(s),
                        avg=round(mean(s),3), p10=pct(.1), p50=median(s), p90=pct(.9), small_sample=int(len(s)<10)))
    return out


def coverage(dictionary, skills, before):
    counts, population = defaultdict(Counter), Counter()
    for pid, group in skills.items():
        for key, row in group.items():
            baseline = before[pid,key]
            population[key] += 1
            counts[key][row["evidence"]] += 1
            counts[key]["v1_individual"] += int(baseline["method"].endswith("proxy"))
            counts[key]["value_changed"] += int(int(row["value"]) != int(baseline["value"]))
            counts[key]["medium"] += int(row["confidence"]=="medium")
    report = []
    for r in dictionary:
        key = r["skill"]
        n = population[key]
        c = counts[key]
        h = dict(kind=r["kind"], skill_index=r["skill_index"], skill=key, name_ru=r["name_ru"],
                 profiles=n, v1_individual=c["v1_individual"], v2_individual=c["direct"]+c["proxy"],
                 medium=c["medium"], value_changed=c["value_changed"])
        for code in ("direct","proxy","age","group"):
            h[code]=c[code]
            h[code+"_pct"]=round(c[code]*100/n,4)
        require(n == sum(h[k] for k in ("direct","proxy","age","group")), key)
        report.append(h)
        r["v2_signals"] = " | ".join(x[key] for x in (model.SPEC, events.SPEC) if key in x)
        if key in ("speed","acceleration","skating"):
            r["signals"] = {"speed":"max_speed", "acceleration":"bursts_20plus", "skating":"edge_distance_per60"}[key]
            r["fallback"] = "prior"
    return report


def main(src, out):
    require(src.resolve()!=out.resolve(), "use a separate output directory to protect v1")
    out.mkdir(parents=True, exist_ok=True)
    def table(name):
        return load(src / (name+".csv"))
    def indexed(name):
        rows = table(name)
        data = {x["nhl_id"]:x for x in rows}
        require(len(data)==len(rows), "duplicate ID in "+name)
        return data
    profiles, players, styles = indexed("PlayerPotential"), indexed("Players"), indexed("PlayerStyle")
    require(set(profiles)==set(players)==set(styles), "player set changed")
    old_ovr = {pid:int(p["overall"]) for pid,p in profiles.items()}
    for p in profiles.values():
        require(p["model"]=="nhl-aggregate-v1", "run using v1 inputs once")
    models = {n:table(n) for n in ("PlayerSkills", "GoalieSkills")}
    skills, pos = defaultdict(dict), defaultdict(dict)
    previous = {}
    for group in models.values():
        for row in group:
            pid,key = row["nhl_id"],row["skill"]
            require((pid,key) not in previous, "duplicate skill")
            previous[pid,key] = row.copy()
            skills[pid][key] = row
    positions = table("PlayerPositions")
    for slot in positions:
        pos[slot["nhl_id"]][slot["position"]] = slot
    regular = {(r["nhl_id"],r["season"]): r for r in table("SeasonStats")
               if r["game_type"]=="2" and r["season"] in model.WINDOW}
    for group in ("AdvancedStats","GoalieStats"):
        for r in table(group):
            key = r["nhl_id"], r["season"]
            if r["game_type"]=="2" and key in regular:
                regular[key].update({k:v for k,v in r.items() if k not in regular[key]})
    current = {pid:r for (pid,year),r in regular.items() if year==LAST}
    metrics = build_tracking(src, out)
    event_rows, context_by_id, totals = events.parse(profiles, current)
    save(out/"SkillEvents.csv", event_rows)
    records = {key:(metrics.get(key,{}), row, model.metric_values(row, metrics.get(key,{})))
               for key,row in regular.items() if profiles[key[0]]["role"] != "G"}
    norms = model.standards(records, profiles)
    zones = model.zone_rates(metrics)
    gzones = model.zone_rates(metrics, goalies=True)
    for pid, p in profiles.items():
        s = skills[pid]
        m = metrics.get((pid,LAST), {})
        if p["role"]=="G":
            model.rate_goalie(s,p,m,gzones)
        else:
            z, den = model.skater_signals(pid, p["role"], records, norms, zones)
            model.rate_skater(s,p,z,den,m,current.get(pid))
        if pid in context_by_id:
            events.refine(s,p,context_by_id[pid],current[pid],totals)
        model.projection(pid,p,s)
        model.style(p,styles[pid],s,pos[pid],players[pid])
        model.special_teams(styles[pid],current.get(pid),m)
    context(profiles, styles)
    dictionary = table("SkillDictionary")
    report = coverage(dictionary,skills,previous)
    require(len(report)==58, "dictionary mismatch")
    inputs = table("RatingInputs")
    inputs.extend(dict(file="skills/"+k,cutoff="2026-08-01",sha256=d["sha256"])
                  for k,d in SOURCES.items())
    exports = dict(models, PlayerPotential=list(profiles.values()), PlayerPositions=positions,
                   PlayerStyle=list(styles.values()), SkillDictionary=dictionary, SkillCoverage=report,
                   RatingDistribution=distributions(table("RatingDistribution"),profiles,skills), RatingInputs=inputs)
    for name, rows in exports.items():
        save(out/(name+".csv"),rows)
    print("evidence", Counter(r["evidence"] for group in models.values() for r in group))
    print("OVR changes", sorted(Counter(p["overall"]-old_ovr[pid] for pid,p in profiles.items()).items()))
    print("individual",sum(x["v1_individual"] for x in report),sum(x["v2_individual"] for x in report))
    print("outputs", {n:len(v) for n,v in exports.items()})


if __name__ == "__main__":
    main(Path(sys.argv[1]), Path(sys.argv[2]))
