"""Audit published CSV after readback. Run python check.py INPUT OUTPUT."""
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
import sys
from skills import read, indexed, check, point, DAY, SEASONS, PERSONAL

def verify(src,out):
    inputs=read(src,"SkillDictionary")
    profile=indexed(read(out,"PlayerProfileV3"))
    audit=indexed(read(out,"SkillAudit"),"skill")
    coverage=indexed(read(out,"SkillCoverageClub"),"club")
    roster=read(out,"ProjectedSeasonRoster") if (out/"ProjectedSeasonRoster.csv").exists() else read(src,"OpeningPlayers")
    core={r["nhl_id"]:r["organization"] for r in roster if r["projected_group"]=="regular"}
    weights=defaultdict(dict)
    for row in inputs:
        for term in row["roles"].split("|"):
            role,weight=term.split("=")
            weights[role][row["skill"]]=int(weight)
    check(len(profile)==2328 and len(audit)==58 and len(core)==640 and len(coverage)==32,"coverage")
    check(set(profile)==set(indexed(read(src,"Players"))),"changed id set")
    by_person=defaultdict(dict);by_club=defaultdict(Counter);by_skill=defaultdict(Counter)
    changes=defaultdict(list)
    for row in read(out,"SkillSamples"):
        check(row["nhl_id"] in profile and row["skill"] in audit,"measure key")
        check(row["known_by"]<=DAY and row["published_at"]<=DAY and int(row["event_year"])<=2026,"measure horizon")
        check(row["source_url"].startswith("https://") and int(row["band"]) in (1,2),"measure provenance")
    for row in read(out,"SkillSignals"):
        p,k=row["nhl_id"],row["skill"]
        n,a=float(row["sample_n"]),float(row["prior_n"])
        check(p in profile and k in audit and n>0 and a>=0 and row["as_of"]==DAY,"observation")
        check(row["season"] in SEASONS or (len(row["season"])==4 and int(row["season"])<=2026),"future event")
        check(abs(float(row["weight"])-n/(n+a))<.00001,"weight")
        check(abs(float(row["change"]))<=6,"change")
        changes[p,k].append(float(row["change"]))
    for s in read(out,"SkillEvidence"):
        p,k=s["nhl_id"],s["skill"]
        check(p in profile and k in audit and k not in by_person[p],(p,k))
        check(s["as_of"]==DAY and s["host_only"]=="1","date or privacy")
        check(s["role"]==profile[p]["role"] and audit[k]["skill_index"]==s["skill_index"],(p,k,"role"))
        target=point(float(s["anchor_value"])+max(-7,min(7,sum(changes[p,k]))))
        check(target==int(s["value"]),(p,k,target,s["value"]))
        check(len(changes[p,k])==int(s["update_n"]),(p,k,"missing observation"))
        if s["evidence"] in PERSONAL:
            check(float(s["sample_n"])>0 and s["sample_unit"] and s["signal"] and s["source"],(p,k,"unsupported"))
        else:check(not s["sample_n"] and not s["signal"],(p,k,"prior contamination"))
        by_person[p][k]=s
        by_skill[k][s["evidence"]]+=1
        if p in core:by_club[core[p]][s["evidence"]]+=1
    for p,r in profile.items():
        role=r["role"];rows=by_person[p];total=len(rows)
        check(total==(24 if role=="G" else 34) and r["host_only"]=="1",p)
        count=Counter(x["evidence"] for x in rows.values())
        check(count["direct"]==int(r["direct"]) and count["proxy"]==int(r["proxy"]) and count["age"]+count["group"]==int(r["prior"]),p)
        for key,w in weights.items():
            if key not in ("G","D","F", "wing","C") or not set(w)<=set(rows):continue
            val=sum(int(rows[k]["value"])*i for k,i in w.items())/100
            check(float(r["role_"+key])==val,(p,key))
            if key==role:check(point(val)==int(r["overall"]),(p,key,"grade"))
        weighted=sum(i for k,i in weights[role].items() if rows[k]["evidence"] in PERSONAL)
        check(weighted==int(r["rating_support_pct"]),(p,"weighted"))
        if r["rating_confidence"]=="medium":
            check(weighted>=60 and weighted-int(r["tentative_weight_pct"])>=50 and int(r["rating_sample_seasons"])>=2,p)
        check(1<=int(r["overall"])<=int(r["potential_low"])<=int(r["potential"])<=int(r["potential_high"])<=99,(p,"ceiling"))
        check(all(1<=int(r[f"projected_{n}y"])<=int(r["potential"]) for n in range(1,6)),(p,"forecast"))
        check(all(y in SEASONS for y in r["trend_seasons"].split("|") if y),(p,"forecast origin"))
    for d,groups in ((audit,by_skill),(coverage,by_club)):
        for k,r in d.items():
            for kind in ("direct","proxy"):check(int(r[kind])==groups[k][kind],(k,kind))
            check(int(r["individual"])==groups[k]["direct"]+groups[k]["proxy"],k)
    print("G8.1.3 readback",len(profile),sum(map(len,by_person.values())),len(coverage),"ok")

if __name__=="__main__":
    verify(Path(sys.argv[1]),Path(sys.argv[2]))
