"""NHL EDGE short peaks and observed last games, not reconstructed skating paths."""
from collections import defaultdict
from itertools import combinations
import statistics
import json
import math
import numpy as np
from nhl4_scope import source_file, prior, write


def compare(rows):
    # Within each game compare best listed peaks. These are selected extrema, never races.
    peaks=defaultdict(dict)
    for r in rows:
        a=peaks[r["game"]]
        if r["id"] not in a or r["speed_kmh"]>a[r["id"]]["speed_kmh"]:
            a[r["id"]]=r
    pairs=[]
    for gid,athletes in peaks.items():
        for a,b in combinations(sorted(athletes.values(),key=lambda x:x["id"]),2):
            if a["position"]!=b["position"] or a["club"]==b["club"]:
                continue
            delta=a["speed_kmh"]-b["speed_kmh"]
            pairs.append(dict(game=gid, date=a["date"], a=a["id"], b=b["id"], team_a=a["club"],
                team_b=b["club"],position=a["position"],kmh_a=a["speed_kmh"],kmh_b=b["speed_kmh"],
                result=0.5 if abs(delta)<.1 else float(delta>0),context="selected game peaks, not simultaneous",
                metric="peak_speed", confidence="conditional",holdout=int(a["date"]>="2026-03-01"),
                source=a["source"]))
    write("NhlPeakPairs",pairs)
    test_pairs(pairs,"NhlPair")
    # Opponents seen at the same reported second. Keep all matches separate.
    by_clock=defaultdict(list)
    for r in rows:
        by_clock[r["game"],r["period"],r["clock"]].append(r)
    matched=[]
    for (gid,period,clock),events in by_clock.items():
        for a,b in combinations(sorted(events,key=lambda x:x["id"]),2):
            if a["club"]==b["club"]:
                continue
            delta=a["speed_kmh"]-b["speed_kmh"]
            matched.append(dict(game=gid, date=a["date"],period=period,clock=clock,
                a=a["id"],b=b["id"], team_a=a["club"],team_b=b["club"],
                position_a=a["position"],position_b=b["position"],kmh_a=a["speed_kmh"],kmh_b=b["speed_kmh"],
                result=0.5 if abs(delta)<.1 else float(delta>0),context="Same reported second. No trajectory or possession.",
                metric="coincident_peak",confidence="conditional",holdout=1,source=a["source"]))
    write("NhlCoincident",matched)
    unseen={x["game"] for x in matched}
    train=[dict(x,holdout=0) for x in pairs if x["game"] not in unseen]
    comparable=[x for x in matched if x["position_a"]==x["position_b"]]
    test_pairs(train+comparable,"NhlSimultaneous")
    print("Opposing peaks in same second",len(matched),"same role",len(comparable))


def test_pairs(pairs,prefix):
    nodes=sorted({i for r in pairs for i in [r["a"],r["b"]]})
    byid={i:k for k,i in enumerate(nodes)}
    a,b,y=[np.array([byid[r[k]] if k!="result" else r[k] for r in pairs if not r["holdout"]]) for k in ("a","b","result")]
    n=len(nodes)
    def count(idx,w=None):
        return np.bincount(idx,weights=w,minlength=n)
    outcomes=count(a,y)+count(b,1-y)
    games=count(a)+count(b)
    simple=(outcomes+1)/(games+2)
    beta=np.zeros(n)
    # L2-shrunken Bradley-Terry scale. Learn within connected components only.
    for _ in range(160):
        p=1/(1+np.exp(beta[b]-beta[a]))
        beta+=(outcomes-count(a,p)-count(b,1-p)-beta)/(1+games*.5)
    neighbors=defaultdict(set)
    for x,z in zip(a,b):
        neighbors[x].add(z)
        neighbors[z].add(x)
    components={}
    for i in range(n):
        if i not in components:
            stack=[i]
            while stack:
                k=stack.pop()
                if k not in components:
                    components[k]=i
                    stack.extend(neighbors[k])
    scores=[]
    for r in pairs:
        if not r["holdout"]:
            continue
        x,z=byid[r["a"]],byid[r["b"]]
        if components[x]!=components[z] or min(games[x],games[z])<3:
            continue
        p=1/(1+math.exp(beta[z]-beta[x]))
        q=simple[x]*(1-simple[z])/(simple[x]*(1-simple[z])+simple[z]*(1-simple[x]))
        scores.append(dict(a=r["a"],b=r["b"],game=r["game"],result=r["result"],
            p_simple=round(q,5),p_bt=round(p,5),simple=(q-r["result"])**2,bradley_terry=(p-r["result"])**2))
    write(prefix+"Test",scores)
    write(prefix+"Summary",[dict(train_pairs=len(y),holdout_pairs=len(pairs)-len(y),comparable=len(scores),
        simple_brier=round(statistics.mean(s["simple"] for s in scores),6),
        bt_brier=round(statistics.mean(s["bradley_terry"] for s in scores),6),
        disposition="validation_only_selection_bias")])
    print("Pairs",len(pairs),"held",len(scores))


def motion(add):
    path,url=source_file("edge_snapshot_20252026.json")
    data=json.loads(path.read_text(encoding="utf-8-sig"))
    assert data["season"]=="20252026" and data["gameType"]==2
    games={(r["id"],r["date"]):r for r in prior("PlayerGameStats") if r["season"]==2025 and r["stage"]=="RS"}
    players={r["id"]:r for r in prior("PlayerIdentity")}
    reference={r["id"]:r for r in prior("PlayerTracking") if r["season"]==2025 and r["metric"]=="speed_kmh"}
    peaks=[]
    loads=[]
    seen_people={}
    for p in data["players"]:
        i="nhl"+str(p["id"])
        if i in seen_people:
            assert all(p[k]==seen_people[i][k] for k in ["dob","top","last10","vmax_mph"])
            continue
        seen_people[i]=p
        t=players[i]
        assert p["dob"]==t["birth"] and abs(reference[i]["value"]-p["vmax_mph"]*1.609344)<.05
        clubs=set()
        by_game={}
        seen=set()
        for rank,(date,mph,period,clock) in enumerate(p["top"],1):
            game=games[i,date]
            kmh=mph*1.609344
            if clock.endswith(":60") or (date,period,clock) in seen or not 1<=period<=4 or not 5<=kmh<=44:
                continue
            seen.add((date,period,clock))
            assert "2025-09"<=date<"2026-05" and 0<=int(clock[:2])<=20 and 0<=int(clock[3:])<60
            peaks.append(dict(id=i,game=game["game_id"],club=game["club"],date=date,period=period,clock=clock,
                position=t["position"],rank=rank,raw_mph=mph,speed_kmh=round(kmh,5),kind="provider_peak",source=url,
                duplicate_maximum=int(rank==1),start_time=None,end_time=None,x_m=None,y_m=None,
                path_m=None,uncertainty="sensor unknown, display resolution 0.01 mph"))
            clubs.add(game["club"])
            if rank>1:
                by_game[date]=max(kmh,by_game.get(date,0))
        if len(by_game)>=4 and len(p["top"])==10:
            add(i,2025,"RS","|".join(sorted(clubs)),"edge_repeated_speed",
                statistics.median(by_game.values()),"km/h",len(by_game),"NHL-EDGE-top10",url,
                "2025/26 RS","","derived","high","Median of per-game bests among ranks 2-10. Selected peaks, not acceleration.")
        for date,opp,home,km,sec,es,pp,pk in p["last10"]:
            g=games[i,date]
            if g["opponent"]!=opp or g["home"]!=home or abs(g["seconds"]-sec)>2 or not sec or not km:
                continue
            intensity=3600*km/sec
            if not 0<intensity<35:
                continue
            loads.append(dict(id=i,game=g["game_id"],date=date,team=g["club"],source=url,
                              total_km=km,seconds=sec,km_per_60=round(intensity,5),kind="game_intensity"))
    write("NhlPeaks",peaks)
    write("NhlLoads",loads)
    print("Timed top peaks",len(peaks),"loads",len(loads))
    compare(peaks)
