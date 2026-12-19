"""Derived NHL offensive-zone maps, no inference of skating velocity from puck events."""
import csv
import collections as C
from math import hypot, degrees, atan2
from nhl4_scope import prior, source_file, write

def seconds(x):
    m,s = map(int,x.split(":"))
    return m*60+s


def estimate(sample, group):
    # Hold the player out of the empirical baseline, shrink sparse contexts to parent bins.
    total = C.defaultdict(C.Counter)
    own = C.defaultdict(C.Counter)
    for row in sample:
        y = row[group]
        for b in row["bins"]:
            total[b].update(n=1,k=y)
            own[row["actor"],b].update(n=1,k=y)
    baseline = brier = 0.
    for row in sample:
        p = 0.
        for b,k in zip(row["bins"],(0,100,60,35)):
            c=total[b]
            a=own[row["actor"],b]
            p=(c["k"]-a["k"]+p*k)/(c["n"]-a["n"]+k)
            if not b:
                baseline+=(row[group]-p)**2
        row["prediction"] = p
        brier+=(row[group]-p)**2
    return dict(target=group, n=len(sample), players=len({r["actor"] for r in sample}),
                constant=round(baseline/len(sample),7), spatial=round(brier/len(sample),7))


def prepare():
    fpath,url = source_file("pbp25.csv")
    games={(r["game_id"],r["id"]):r for r in prior("PlayerGameStats") if r["season"]==2025}

    roster = C.defaultdict(C.Counter)
    for (gid,i),r in games.items():
        roster[i,r["stage"],r["club"]].update(sec=r["seconds"], gp=1)
    events = []
    observed=set()
    prev=None
    exclusions=C.Counter()
    with fpath.open(encoding="utf-8-sig", newline="") as f:
        reader=csv.reader(f)
        header=next(reader)
        assert [header[k] for k in (3,4,12,13,14,21,23,24,25)]==["gameDate","eventId",
            "details.xCoord","details.yCoord","details.zoneCode","details.shootingPlayerId",
            "details.goalieInNetId","details.scoringPlayerId","details.assist1PlayerId"]
        for r in reader:
            p,prev=prev,None
            if r[9] not in ("goal","shot-on-goal","missed-shot"):
                continue
            gid=r[0]
            assert r[1]=="20252026" and r[2] in ("2","3") and "2025-09"<=r[3]<"2026-07"
            assert (gid,r[4]) not in observed
            observed.add((gid,r[4]))
            if r[8]=="SO" or r[14]!="O" or not r[23] or not r[12] or not r[13]:
                exclusions["SO_outside_no_goalie_no_xy"]+=1
                continue
            i="nhl"+(r[24] or r[21]).split(".")[0]
            net="nhl"+r[23].split(".")[0]
            if (gid,i) not in games or (gid,net) not in games:
                exclusions["game_id_unresolved"]+=1
                continue
            home = games[gid,i]["home"]
            assert home!=games[gid,net]["home"] and games[gid,i]["date"]==r[3]
            assert games[gid,i]["club"]==r[11]
            # Rotate around centre ice. NHL feed assigns each side per period.
            if r[15] not in ("left","right"):
                exclusions["no_side"]+=1
                continue
            sign=1 if (r[15]=="left")==bool(home) else -1
            x,y = sign*float(r[12]),sign*float(r[13])
            if not (0<x<=89 and abs(y)<=42.5):
                exclusions["behind_net_or_bad_xy"]+=1
                continue
            distance=hypot(89-x,y)
            angle=degrees(atan2(abs(y),89-x))
            time=seconds(r[5])
            key=(gid,r[7],net)
            repeat=bool(p and p[0]==key and 0<=time-p[1]<=4)
            ongoal=int(r[9]!="missed-shot")
            goal=int(r[9]=="goal")
            if ongoal and not goal:
                prev=(key,time)
            name=r[18]
            family="tip" if name in ("bat","tip-in","deflected") else "snap" if name in ("wrist","snap") else name or "other"
            d=sum(distance>v for v in (10,20,30,45,60))
            a=int(angle//25)
            bins=((),(d,),(d,a),(d,a,family,repeat))
            assist="nhl"+r[25].split(".")[0] if r[25] else ""
            if assist and (gid,assist) not in games:
                assist=""
            events.append(dict(id=i,game=gid,event=r[4],date=r[3],stage=games[gid,i]["stage"],
                team=r[11],keeper=net,opponent=games[gid,net]["club"],period=r[7],clock=r[5],x_ft=x,y_ft=y,
                distance_ft=round(distance,3),angle_deg=round(angle,3),shot=name,on_target=ongoal,goal=goal,
                rebound=int(repeat),primary=assist,zone="net" if distance<=15 else "point" if x<=45 else "middle",
                strength="all_known_goalie",bins=bins))
    assert len(observed)==120154, len(observed)
    return events,url,roster,exclusions


def maps(add):
    data,url,roster,excluded=prepare()
    tests=[]
    for stage in ("RS","PO"):
        for target,role in (("on_target","id"),("goal","keeper")):
            sample=[dict(actor=r[role],bins=r["bins"],original=r,**{target:r[target]}) for r in data
                if r["stage"]==stage and (target=="on_target" or r["on_target"])]
            tests.append(dict(stage=stage,**estimate(sample,target)))
            for row in sample:
                row["original"]["p_"+target]=round(row["prediction"],6)
    write("NhlMapValidation",tests)
    stats=C.defaultdict(C.Counter)
    for r in data:
        del r["bins"]
        c=stats[r["id"],r["stage"],r["team"]]
        c.update(attempts=1,aim=r["on_target"]-r["p_on_target"],
                 on_target=r["on_target"], goals=r["goal"], near=int(r["zone"]=="net"),
                 far=int(r["zone"]=="point"),rebound=r["rebound"],xg=r.get("p_goal",0.))
        if r["on_target"]:
            stats[r["keeper"],r["stage"],r["opponent"]].update(
                sa=1,goals_against=r["goal"],xga=r["p_goal"])
        if r["primary"]:
            stats[r["primary"],r["stage"],r["team"]].update(assists=1)
        r.setdefault("p_goal",None)
        r["source_id"]="NHL-Analytics/284cd9b/pbp25"
    write("NhlShotEvents",data)
    rows=[]
    for (i,s,t),e in roster.items():
        c=stats[i,s,t]
        a=c["attempts"]
        if not (a or c["sa"]):
            continue
        row=dict(id=i,stage=s,team=t,seconds=e["sec"],gp=e["gp"],attempts=a or None,on_target=c["on_target"] if a else None,
            goals=c["goals"] if a else None,expected_goals=round(c["xg"],4) if a else None,
            near=c["near"] if a else None,point=c["far"] if a else None,rebound=c["rebound"] if a else None,
            primary=c["assists"] if a else None, shots_against=c["sa"] or None,
            against=c["goals_against"] if c["sa"] else None,expected_against=round(c["xga"],4) if c["sa"] else None,
            aim_residual=round(c["aim"],4) if a else None, source=url)
        rows.append(row)
        values=[]
        if a:
            for k,metric in (("near","map_crease60"),("far","map_point60"),
                    ("rebound","map_rebound60"),("assists","map_pass60")):
                values.append((metric,c[k]*3600/e["sec"],"count/60",round(e["sec"]/60,3)))
            values.append(("map_aim",100*c["aim"]/a,"pct_points",a))
        if c["sa"]:
            values.append(("map_sva",100*(c["xga"]-c["goals_against"])/c["sa"],"pct_points",c["sa"]))
        for key,value,unit,n in values:
            add(i,2025,s,t,key,value,unit,n,"NHL-PBP",url,"2025/26 "+s,"","derived","high",
                "Offensive zone with goalie, no SO. Unblocked. Per60 denominator=all minutes. NHL-Analytics 284cd9b")
    write("NhlMaps",rows)
    print("Map events",len(data),"excluded",dict(excluded),"quality",tests)
    return rows
