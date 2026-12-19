"""Plot measured shot locations and compare the same trained estimator with maps disabled."""
import collections as C
import csv
from html import escape
from itertools import combinations
import os
from pathlib import Path
import subprocess
from nhl4_scope import write,out


def table(name):
    with (out/(name+".csv")).open(encoding="utf-8-sig",newline="") as stream:
        yield from csv.DictReader(stream)


def pairs():
    players={r["id"]:r for r in table("Profiles") if r["league"]=="NHL" and r["scope"]=="1"}
    low={r["id"] for r in table("Cohorts") if r["league"]=="NHL" and r["bottom"]=="1"}
    control={r.get("id") or r["rating_id"]:r for r in table("WithoutMaps")}
    data=[r for r in table("NhlMaps") if r["stage"]=="RS" and r["attempts"] and r["id"] in players]
    stints=C.Counter(r["id"] for r in data)
    sample=[]
    for r in data:
        i=r["id"]
        if stints[i]!=1 or int(r["attempts"])<30 or int(r["goals"])<1:
            continue
        p=players[i]
        q=control.get(i) or control[p["rating_id"]]
        sample.append(dict(id=i,player=p["name"],position=p["position"],team_rs=r["team"],club=p["club"],
            games=int(r["gp"]),minutes=round(int(r["seconds"])/60,2),ovr=int(p["overall"]),bottom=int(i in low),
            attempts=int(r["attempts"]),sog=int(r["on_target"]),goals=int(r["goals"]),
            conditional_xg=float(r["expected_goals"]),close=int(r["near"]),far=int(r["point"]),
            close60=round(int(r["near"])*3600/int(r["seconds"]),3),far60=round(int(r["point"])*3600/int(r["seconds"]),3),
            net_front_no_map=int(q["net_front"]),net_front=int(p["net_front"]),
            long_shot_no_map=int(q["long_shot"]),long_shot=int(p["long_shot"]),source=r["source"]))
    for s in sample:
        peers=[x for x in sample if x["position"]==s["position"] and abs(x["ovr"]-s["ovr"])<=2 and x["id"]!=s["id"]]
        s["peer_count"]=len(peers)
        for k in ("close60","far60"):
            s["delta_"+k]=round(s[k]-sum(r[k] for r in peers)/len(peers),3) if peers else None
    write("NhlZoneRates",sample)
    chosen=[]
    for pair,(pos,bottom,min_attempts) in enumerate([("F",1,35),("F",0,110),("D",1,30)],1):
        pool=[s for s in sample if s["position"]==pos and (not bottom or s["bottom"]) and s["attempts"]>=min_attempts]
        options=[]
        for a,b in combinations(pool,2):
            if a["goals"]!=b["goals"] or abs(a["ovr"]-b["ovr"])>2:
                continue
            if (a["close60"]-a["far60"])<(b["close60"]-b["far60"]):
                a,b=b,a
            separation=(a["close60"]-b["close60"])+(b["far60"]-a["far60"])
            if a["net_front"]<=b["net_front"] or a["long_shot"]>=b["long_shot"]:
                separation-=4
            options.append((separation,a,b))
        _,near,deep=max(options,key=lambda e:e[0])
        chosen.extend([dict(pair=pair,**near),dict(pair=pair,**deep)])
    write("NhlMapPairs",chosen)
    return chosen


def panel(index,players,events):
    # NHL rink is 200 × 85 ft, centres of goals 89 ft from centre ice.
    navy="#102D46"; muted="#496078"; red="#D54421"; teal="#007B85"
    parts=['<svg xmlns="http://www.w3.org/2000/svg" width="1472" height="810" viewBox="0 0 1472 810">',
           '<rect width="1472" height="810" fill="#F2F6F9"/>']
    def caption(x,y,s,size=21,ink=navy,bold=0,anchor="start"):
        parts.append(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-family="Arial" font-weight="{700 if bold else 400}" font-size="{size}" fill="{ink}">{escape(str(s))}</text>')
    def dot(x,y,r,ink,opacity=1,stroke="none",width=1):
        parts.append(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{ink}" opacity="{opacity}" stroke="{stroke}" stroke-width="{width}"/>')
    def line(x,y,x2,y2,ink,width=1):
        parts.append(f'<path d="M{x} {y} L{x2} {y2}" stroke="{ink}" stroke-width="{width}"/>')
    caption(36,43,"НХЛ   /   2025–26   /   РЕГУЛЯРНЫЙ ЧЕМПИОНАТ",19,teal,1)
    group="Нападающие" if players[0]["position"]=="F" else "Защитники"
    caption(36,93,group+(" из нижней трети v3" if index!=2 else "")+" с равным числом голов на карте",34,navy,1)
    for x,label,col in [(1005,"Мимо","#9CABB9"),(1135,"В створ",teal),(1296,"Гол",red)]:
        dot(x,38,7,col)
        caption(x+15,45,label,20)
    for k,p in enumerate(players):
        x=35+k*716
        parts.append(f'<rect x="{x}" y="119" width="686" height="557" rx="18" fill="white"/>')
        caption(x+24,163,p["player"],27,navy,1)
        caption(x+662,161,"OVR "+str(p["ovr"]),22,teal,1,"end")
        caption(x+24,193,f'{p["team_rs"]} в сезоне    /    {p["games"]} игр    /    {p["attempts"]} попыток    /    {p["goals"]} гол.',20,muted)
        left=x+24
        top=216
        scale=4.72
        cx=left+42.5*scale
        parts.append(f'<g transform="translate({left} {top}) scale({scale})">')
        parts.append('<path d="M0 75 V28 Q0 0 28 0 H57 Q85 0 85 28 V75 Z" fill="#F2F7FC" stroke="#9CB7CE" stroke-width=".45"/>')
        parts.append('<path d="M14 11 H71 M39.5 11 V8 H45.5 V11" fill="none" stroke="#C77672" stroke-width=".6"/>')
        parts.append('<path d="M36.5 11 A6 6 0 0 0 48.5 11" fill="#BED9F2"/>')
        for q in (20.5,64.5):
            dot(q,31,15,"none",1,"#DEC8CB",.42)
            dot(q,31,.7,"#E1B4BB")
        line(0,75,85,75,"#6986B8",.85)
        parts.append('<path d="M27.5 11 A15 15 0 0 0 57.5 11 M0 55 H85" stroke="#7C99AF" fill="none" stroke-width=".42" stroke-dasharray="1.2 1"/>')
        parts.append("</g>")
        shots=events[p["id"]]
        assert len(shots)==p["attempts"] and sum(int(t["goal"]) for t in shots)==p["goals"]
        for t in sorted(shots,key=lambda r:(r["goal"],r["on_target"])):
            sx=cx+float(t["y_ft"])*scale
            sy=top+(100-float(t["x_ft"]))*scale
            if t["goal"]=="1":dot(sx,sy,7,red,1,"white",1.3)
            elif t["on_target"]=="1":dot(sx,sy,4.4,teal,.68)
            else:dot(sx,sy,3.8,"#9CABB9",.68)
        bx=x+449
        for j,(label,key) in enumerate([("До 15 футов","close60"),("У синей линии","far60")]):
            y=242+130*j
            caption(bx,y,label,20,muted)
            caption(bx,y+41,("%.2f"%p[key]).replace(".",","),34,navy,1)
            caption(bx,y+68,"попыток за 60 мин",17,muted)
            caption(bx,y+94,("%+.2f"%p["delta_"+key]).replace(".",",")+" к группе",17,teal,1)
        caption(bx,512,"В створ",20,muted)
        caption(bx,551,str(p["sog"])+" из "+str(p["attempts"]),26,navy,1)
        line(x+24,592,x+662,592,"#C1D3E2")
        for j,(label,key) in enumerate([("Пятак","net_front"),("Дальний бросок","long_shot")]):
            x1=x+24+j*296
            caption(x1,638,label,20,muted)
            caption(x1+75+j*101,640,f'{p[key+"_no_map"]} → {p[key]}',23,navy,1)
    caption(36,715,"Оценки под картой показаны без пространственных признаков и с ними. Группа сравнения — то же амплуа и OVR ±2.",19,navy)
    caption(36,746,"Все игровые составы. Учитываются неблокированные броски из зоны атаки при вратаре в воротах. Дальняя зона начинается в 44 футах от ворот.",18,muted)
    caption(36,778,"Источник  •  NHL-Analytics, протоколы 2025/26, ревизия 284cd9b. Направление атаки нормализовано. Линии площадки схематичны.",18,muted)
    parts.append("</svg>")
    path=out/f"NhlMap{index}.svg"
    path.write_text("".join(parts),encoding="utf-8")
    env=os.environ.copy()
    command="require('sharp')(process.argv[1]).png().toFile(process.argv[2]).catch(e=>{console.error(e);process.exit(1)})"
    subprocess.run(["node","-e",command,str(path),str(path.with_suffix(".png"))],env=env,check=True)


if __name__=="__main__":
    selected=pairs()
    events={x["id"]:[] for x in selected}
    for r in table("NhlShotEvents"):
        if r["id"] in events and r["stage"]=="RS":
            events[r["id"]].append(r)
    for k in (1,2,3):
        panel(k,[x for x in selected if x["pair"]==k],events)
