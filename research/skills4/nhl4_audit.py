"""Audit only local, date-bounded artifacts. No downloads, network or game simulation."""
import csv
import collections as C
from nhl4_scope import write,out,sha


def audit():
    def rows(name):
        with (out/(name+".csv")).open(encoding="utf-8-sig",newline="") as f:
            yield from csv.DictReader(f)

    roster={r["id"]:r for r in rows("NhlSearch")}
    extras=list(rows("NhlExtra"))
    assert len(extras)==len({tuple(r.values()) for r in extras})==10407
    assert len(roster)==2328 and sum(int(r["scope"]) for r in roster.values())==1010
    assert all(r["published"]<"2026-08-01" and r["event_date"]<"2026-08-01" and int(r["season"])<=2025
               and not int(roster[r["id"]]["quarantine"]) for r in extras)
    target={i for i,r in roster.items() if r["scope"]=="1" and r["position"]!="G" and r["speed_v3"]=="0"}
    searched={r["id"] for r in rows("NhlQueries")}
    assert target==searched and len(target)==35
    misses=sorted(i for i in target if roster[i]["new_speed_measured"]==roster[i]["new_speed_opinion"]=="0")
    assert len(misses)==8
    write("NhlSpeedGaps",(dict(id=i,name=roster[i]["name_en"],club=roster[i]["club"],
        reason="conflicting scouting" if i=="nhl8481576" else "no attributable historical skating speed",
        followup="dated EDGE export by NHL ID or tagged AHL shift review") for i in misses))
    counts=C.defaultdict(C.Counter)
    for r in extras:
        if r["source"]=="EP_AHL_partial":
            k="ahl_snapshot"
        elif r["kind"]=="expert":
            k="reports"
        elif r["source"]=="NHL-EDGE-extra":
            k="edge_new"
        elif r["source"]=="NHL-EDGE-top10":
            k="edge_new_periods"
        elif r["source"]=="Draft Combine":
            k="combine"
        elif r["metric"].startswith("map_"):
            k="shot_splits"
        else:
            k="recovered_league"
        counts[r["id"]][k]+=1
    parties=[]
    for group in ("registry","G82","clubs","reserve"):
        ids={i for i,r in roster.items() if group=="registry" or group=="G82" and int(r["scope"]) or
            group=="clubs" and r["status"] in ("regular","bench","reserve") or group=="reserve" and r["status"]=="reserve"}
        for k in ("ahl_snapshot","reports","edge_new","new_feed_union","edge_new_periods","combine","shot_splits","recovered_league"):
            def count(i):
                if k=="new_feed_union":
                    return sum(counts[i][f] for f in ("ahl_snapshot","reports","edge_new"))
                return counts[i][k]
            parties.append(dict(group=group,denominator=len(ids),kind=k,profiles=sum(count(i)>0 for i in ids),
                values=sum(count(i) for i in ids)))
    write("NhlSourceGain",parties)
    for p in (out/"nhl4_ahl.csv",out/"nhl4_reports.csv",out/"NhlEdgeNew.csv",out/"nhl4_frames.b64"):
        print(p.name,sha(p))
    assert len({(r["game"],r["event"]) for r in rows("NhlShotEvents")})==112656
    assert len({(r["game"],r["period"],r["clock"],r["id"]) for r in rows("NhlPeaks")})==6085
    assert len(list(rows("NhlMovement")))==264
    assert len(list(rows("NhlCoincident")))==149
    assert len(list(rows("NhlSimultaneousTest")))==40
    print([x for x in parties if x["kind"]=="new_feed_union"])


if __name__=="__main__":
    audit()
