"""G3.4.2 NHL additional facts. Run after nhl4_scope.py. Local outputs only."""
import collections as C
import csv
import re
from nhl4_scope import write, out, scope, prior
from nhl4_motion import motion
from nhl4_archive import archives, tests
from nhl4_maps import maps

EXTRACTED="2026-12-19"


def main():
    dataset=scope()
    extra=[]
    def add(i,year,stage,team,metric,value,unit,n,source,url,event,published,kind,confidence,context):
        assert i in dataset and year<=2025 and "2026/27" not in event and published<"2026-08-01"
        assert n>0 and url.startswith("https://")
        if dataset[i]["quarantine"]:
            return
        if not re.fullmatch(r"\d{4}-\d{2}-\d{2}",event):
            context=event+" | "+context
            event=""
        assert event<"2026-08-01"
        extra.append(dict(id=i,season=year,stage=stage,team=team,metric=metric,value=round(value,6),unit=unit,
            n=n,source=source,url=url,event_date=event,published=published,extracted=EXTRACTED,
            kind=kind,confidence=confidence,context=context))
    archives(add,dataset)
    tests(add,dataset)
    motion(add)
    maps(add)
    seasons={(r["id"],r["season"]):r for r in prior("PlayerSeasons") if r["observedLeague"]=="NHL"}
    with (out/"NhlEdgeNew.csv").open(encoding="utf-8-sig",newline="") as f:
        for r in csv.DictReader(f):
            i=r["id"]
            y=int(r["season"][:4])
            before=seasons[i,y]
            archive={"nhl8478465":("48341",2,0,0),"nhl8481521":("47148",14,0,2)}
            if i in archive:
                page,sog,g,a=archive[i]
                assert r["url"].endswith("/"+page) and (before["shots"],before["goals"],before["assists"])==(sog,g,a)
            else:
                assert i[3:] in r["url"]
            assert not dataset[i]["speed_v3"]
            assert before["gp"]==int(r["gp"]) and before["clubs"]==r["team"]
            for label,metric in (("skate","speed_kmh"),("shot","shot_kmh")):
                date=r[label+"_date"]
                if not r[label+"_mph"]:
                    continue
                if date:
                    assert str(y)+"-09"<date<str(y+1)+"-06"
                mph=float(r[label+"_mph"])
                count=int(r["gp"]) if r["scope"]=="regular" else 1
                add(i,y,"RS",r["team"],metric,mph*1.609344,"km/h",count,"NHL-EDGE-extra",r["url"],
                    date or r["season"]+" RS","","measurement","high",r["scope"]+" Verified club + games. "+str(mph)+" mph")
            if r["bursts"]:
                mins=before["seconds"]/60
                add(i,y,"RS",r["team"],"bursts",int(r["bursts"])*60/mins,"count/60",mins,"NHL-EDGE-extra",
                    r["url"],r["season"]+" RS","","derived","high","20+ mph bursts count="+r["bursts"])
    with (out/"nhl4_reports.csv").open(encoding="utf-8-sig",newline="") as f:
        for r in csv.DictReader(f):
            if not r["accepted"]=="1":
                continue
            for metric in ("speed","acceleration","agility"):
                if r[metric]:
                    add(r["id"],int(r["season"]),"report","","expert_"+metric,int(r[metric]),"ordinal",1,
                        r["author"],r["url"],r["period"],r["published"],"expert","high",r["context"])
    extra.sort(key=lambda r:(r["id"],r["season"],r["stage"],r["team"],r["metric"],r["source"]))
    write("NhlExtra",extra)
    types=C.defaultdict(set)
    sources=C.defaultdict(set)
    for r in extra:
        types[r["id"]].add(r["metric"])
        sources[r["id"]].add(r["source"])
    for i,r in dataset.items():
        r.update(new_metrics="|".join(sorted(types[i])),new_sources="|".join(sorted(sources[i])),
            has_new=int(bool(types[i])),new_speed_opinion=int("expert_speed" in types[i]),
            new_speed_measured=int("speed_kmh" in types[i]),
            new_repeated_peak=int("edge_repeated_speed" in types[i]))
    write("NhlSearch",dataset.values())
    counts=[]
    for group,subset in [("registry",list(dataset.values())),("G82", [r for r in dataset.values() if r["scope"]]),
                         ("clubs",[r for r in dataset.values() if r["status"] in ("regular","bench","reserve")]),
                         ("reserve",[r for r in dataset.values() if r["status"]=="reserve"])]:
        ids={r["id"] for r in subset}
        for m in sorted(set(r["metric"] for r in extra)|{"ANY"}):
            eligible=[r for r in extra if r["id"] in ids and (m=="ANY" or r["metric"]==m)]
            counts.append(dict(group=group,denominator=len(ids),metric=m,rows=len(eligible),
                ids=len({r["id"] for r in eligible})))
    write("NhlExtraCoverage",counts)
    print("New facts",len(extra),C.Counter(r["metric"] for r in extra))
    print([r for r in counts if r["metric"]=="ANY"])


if __name__=="__main__":
    main()
