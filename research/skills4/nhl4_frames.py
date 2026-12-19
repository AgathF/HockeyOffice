"""Audit one actual open, dated 10 Hz sequence. Not used to fit player ability."""
import base64
import csv
import gzip
import json
import hashlib
from collections import defaultdict
import numpy as np
from nhl4_scope import out,write,prior

URL="https://github.com/ethanrawson/bluelineR/blob/84833f3a8542b2a576e1449e5619a09b17de8668/inst/extdata/goal-2025020534-777.json.gz"


def analyse():
    data=base64.b64decode((out/"nhl4_frames.b64").read_bytes())
    assert hashlib.sha256(data).hexdigest()=="564775b28556feb16459e5e2a622ba108d197cb0ae373ab9b631b4a1dd30ee87"
    frames=json.loads(gzip.decompress(data))
    assert len(frames)==140 and all(r["timeStamp"]==frames[0]["timeStamp"]+j for j,r in enumerate(frames))
    with (out/"NhlShotEvents.csv").open(encoding="utf-8-sig",newline="") as f:
        event=next(r for r in csv.DictReader(f) if (r["game"],r["event"])==("2025020534","777"))
    assert event["goal"]=="1" and event["id"]=="nhl8478402" and event["date"]=="2025-12-18"
    assert event["keeper"]=="nhl8480280" and event["period"]=="3" and event["clock"]=="01:41"
    players={r["id"]:r for r in prior("PlayerGameStats") if r["game_id"]==event["game"]}
    def xy(o):
        return ((o["x"]-1200)*.0254,(510-o["y"])*.0254)
    puck=np.array([xy(f["onIce"]["1"]) for f in frames])
    net=(puck[:,0]<-89*.3048)&(puck[:,0]>-92.6*.3048)&(np.abs(puck[:,1])<3.2*.3048)
    goal=int(np.flatnonzero(net[:-1]&net[1:])[0])
    assert goal==98
    roster=set(frames[0]["onIce"])-{"1"}
    assert len(roster)==11 and all((set(r["onIce"])-{"1"})==roster for r in frames[:goal+1])
    segments=[]
    summary=[]
    for entity in sorted(roster):
        objects=[f["onIce"][entity] for f in frames[:goal+1]]
        ids={"nhl"+str(o["playerId"]) for o in objects}
        assert len(ids)==1
        i=ids.pop()
        assert all(players[i]["club"]==o["teamAbbrev"] for o in objects)
        kind="goalie" if players[i]["position"]=="G" else "skater"
        coords=np.array([xy(o) for o in objects])
        assert np.all(np.abs(coords)<=np.array([30.6,13.1]))
        step=np.linalg.norm(np.diff(coords,axis=0),axis=1)
        assert np.max(step)*36<45
        means=[]
        # Non-overlapping windows, every tenth of a second contributes to path length.
        # Last 0.2 s not used because they would not form a complete 0.4 s window.
        for j in range(0,goal-3,4):
            path=float(sum(step[j:j+4]))
            sparse=float(np.linalg.norm(coords[j+2]-coords[j])+np.linalg.norm(coords[j+4]-coords[j+2]))
            straight=float(np.linalg.norm(coords[j+4]-coords[j]))
            assert path+1e-8>=sparse>=straight-1e-8
            speed=3.6*path/.4
            delta=(speed-means[-1])/3.6/.4 if means else None
            means.append(speed)
            segments.append(dict(id=i,game=event["game"],event=event["event"],date=event["date"],
                period=3,goal_clock="01:41",team=players[i]["club"],kind=kind,start_rel_s=(j-goal)/10,
                end_rel_s=(j+4-goal)/10,x0_m=round(coords[j,0],4),y0_m=round(coords[j,1],4),
                x1_m=round(coords[j+4,0],4),y1_m=round(coords[j+4,1],4),
                path_m=round(path,5),straight_m=round(straight,5),kmh=round(speed,5),
                speed_change_ms2=round(delta,4) if delta is not None else None,
                sensitivity_5hz_kmh=round((path-sparse)*9,5),sensor_error=None,source=URL))
        summary.append(dict(id=i,team=players[i]["club"],kind=kind,seconds=goal/10,
            path_m=round(float(sum(step)),3),mean_kmh=round(3.6*float(sum(step))/(goal/10),3),
            peak_400ms_kmh=round(max(means),3),start_x_m=round(coords[0,0],3),start_y_m=round(coords[0,1],3),
            end_x_m=round(coords[-1,0],3),end_y_m=round(coords[-1,1],3),usage="diagnostic_only",source=URL))
    assert len(segments)==264 and len(summary)==11
    write("NhlMovement",segments)
    write("NhlMovementSummary",summary)
    print(max(summary,key=lambda r:r["peak_400ms_kmh"]))


if __name__=="__main__":
    analyse()
