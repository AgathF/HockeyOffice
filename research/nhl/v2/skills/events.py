"""Aggregate period-aware NHL events. Do not mix shootouts with game goals."""
from collections import Counter, defaultdict
import csv
from math import hypot

from edge import CACHE, LAST, SOURCES, require
from model2 import clip, rating_center
from model.ratings import _points

SPEC = {
    "shootout": "shootout goals / attempts including misses",
    "g_shootout": "shootout saves / on-target shots",
    "g_puck_freeze": "goalie stoppages within 3s / saves",
    "g_recovery": "repeat shots within 3s, distance adjusted",
    "g_concentration": "shots after 120s without on-target attempt, distance adjusted",
    "g_endurance": "shots from number 26, distance adjusted",
    "coordination": "on-target tips, deflections and bats / unblocked attempts",
    "faceoff": "zone mix and opponent-adjusted draws, 2025-26",
    "passing": "first assists on goals within 29ft per60",
    "creativity": "first assists on goals within 29ft per60",
    "puck_battle": "recorded hits and hits taken per60",
    "net_front": "repeated on-target attempts within 3s per60",
    "long_shot": "point and long shots on target / unblocked attempts",
    "g_shot_read": "saves against deflections and tips",
}
PROJECT = "pbp25.csv"
ZONES = ("O","D","N")
STRATA = ("near","mid","far")
SPLITS = ("repeat","idle","heavy","tip")
FOREIGN = {"O":"D", "D":"O", "N":"N"}


def parse(profiles, regular):
    counts = defaultdict(Counter)
    old = None
    clock, volume = {}, Counter()
    seen = set()
    audit = Counter()
    events = set()
    draws = []
    with (CACHE / PROJECT).open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.reader(stream)
        header = next(rows)
        require(header[24] == "details.scoringPlayerId" and header[9] == "typeDescKey", "event schema drift")
        for r in rows:
            game, season, phase, day, seq, elapsed, _, period, kind, event = r[:10]
            if phase != "2":
                continue
            require(season == LAST and "2025-10-01" <= day <= "2026-04-30", (game, day))
            require((game,seq) not in events, (game,seq))
            events.add((game,seq))
            seen.add(game)
            m,s = map(int,elapsed.split(":"))
            sec = 60*m + s
            team, zone = r[11], r[14]
            goal = event == "goal"
            save = event == "shot-on-goal"
            miss = event == "missed-shot"
            pid = r[24 if goal else 21].split(".")[0]
            keeper = r[23].split(".")[0]
            if kind == "SO":
                if goal or save or miss:
                    if not (pid and keeper):
                        audit["incomplete_shootout"] += 1
                        continue
                    counts[pid]["so_attempts"] += 1
                    counts[pid]["so_goals"] += int(goal)
                    counts[keeper]["so_faced"] += 1
                    counts[keeper]["so_sa"] += int(save or goal)
                    counts[keeper]["so_saves"] += int(save)
                    audit["shootout_attempts"] += 1
                old = None
                continue
            if event == "faceoff":
                loser, winner = (v.split(".")[0] for v in r[16:18])
                if zone in ZONES and winner and loser and team in regular[winner]["clubs"].split("|"):
                    counts[winner]["fo_"+zone] += 1
                    counts[winner]["won_"+zone] += 1
                    counts[loser]["fo_"+FOREIGN[zone]] += 1
                    draws.append((winner, loser))
                else:
                    audit["unresolved_draw"] += 1
            immediate = bool(old and old[:2] == (game,period) and 0 <= sec-old[2] <= 3)
            if event == "stoppage" and immediate and r[10] == "goalie-stopped-after-sog":
                counts[old[3]]["freezes"] += 1
            if goal or save or miss:
                tip = r[18] in ("tip-in","deflected","bat")
                loc = None
                if r[12] and r[13] and zone == "O":
                    distance = hypot(89-abs(float(r[12])), float(r[13]))
                    loc = "near" if distance < 29 else "mid" if distance < 43 else "far"
                if pid:
                    if tip:
                        counts[pid]["tip_attempts"] += 1
                        counts[pid]["tip_target"] += int(not miss)
                    if loc == "far":
                        counts[pid]["long_attempts"] += 1
                        counts[pid]["long_target"] += int(not miss)
                    if goal and loc == "near" and r[25] and keeper:
                        counts[r[25].split(".")[0]]["near_first_assists"] += 1
                if keeper and not miss:
                    b = counts[keeper]
                    b["sa"] += 1
                    b["saves"] += int(save)
                    volume[game,keeper] += 1
                    prior = clock.get((game,period,keeper))
                    clock[game,period,keeper] = sec
                    repeat = immediate and keeper == old[3]
                    if repeat and pid:
                        counts[pid]["repeated_sog"] += 1
                    if loc:
                        for label, satisfied in [("all",True), ("repeat",repeat),
                          ("idle",prior is not None and sec-prior >= 120),
                          ("heavy",volume[game,keeper] >= 26), ("tip",tip)]:
                            if satisfied:
                                b[label+"_"+loc+"_sa"] += 1
                                b[label+"_"+loc+"_sv"] += int(save)
            old = (game,period,sec,keeper) if save and keeper else None
    require(len(seen)==1312, f"expected 1312 games, got {len(seen)}")
    require(set(counts) <= set(regular), ("unlinked event IDs",set(counts)-set(regular)))
    require(sum(c["so_attempts"] for c in counts.values()) == sum(c["so_faced"] for c in counts.values()),
            "shootout attempt mismatch")
    require(sum(c["so_goals"] for c in counts.values()) == sum(c["so_sa"]-c["so_saves"] for c in counts.values()),
            "shootout goal mismatch")
    totals = sum_counters(counts.values())
    # Estimate opponent strength from their other draws. A player should not look stronger
    # just because he lost the faceoff we are currently adjusting.
    quality = Counter()
    for winner, loser in draws:
        for opponent, subject, won in ((winner,loser,1), (loser,winner,0)):
            other = counts[opponent]
            n = sum(other["fo_"+z] for z in ZONES) - 1
            successes = sum(other["won_"+z] for z in ZONES) - won
            quality[subject] += (successes-.5*n)/(n+80)
    zone_pct = {z:totals["won_"+z]/totals["fo_"+z] for z in ZONES}
    goal_sv = {z:totals["all_"+z+"_sv"]/totals["all_"+z+"_sa"] for z in STRATA}
    rows = []
    data = {}
    for pid, row in sorted(regular.items()):
        r = counts[pid]
        family = profiles[pid]["role"]
        current = dict(nhl_id=pid, season=LAST, game_type=2, role=family, source_file=PROJECT,
                       source_url=SOURCES[PROJECT]["source_url"])
        if family == "G":
            fields = ["so_faced","so_sa","so_saves","freezes","sa","saves"]
            for field in fields:
                current[field] = r[field]
            for label in SPLITS:
                n = sum(r[label+"_"+z+"_sa"] for z in STRATA)
                v = sum(r[label+"_"+z+"_sv"] for z in STRATA)
                expected = sum(goal_sv[z]*r[label+"_"+z+"_sa"] for z in STRATA)
                current.update({label+"_sa":n,label+"_saves":v,label+"_expected_saves":round(expected,4)})
            require(r["freezes"] <= r["saves"] <= r["sa"], (pid, "goalie"))
            if r["sa"] != float(row["shots_against"]) or r["saves"] != float(row["saves"]):
                audit["different_goalie_totals"] += 1
                current["box_match"] = 0
            else:
                current["box_match"] = 1
        else:
            for field in ("tip_attempts","tip_target","long_attempts","long_target","near_first_assists",
                          "repeated_sog","so_attempts","so_goals"):
                current[field] = r[field]
            for z in ZONES:
                current["fo_"+z] = r["fo_"+z]
                current["won_"+z] = r["won_"+z]
            current["expected_draw_wins"] = round(sum(zone_pct[z]*r["fo_"+z] for z in ZONES),4)
            current["opponent_draw_adjustment"] = round(quality[pid],4)
            current["draws"] = sum(r["fo_"+z] for z in ZONES)
            current["won"] = sum(r["won_"+z] for z in ZONES)
            current["box_match"] = int(current["draws"] == float(row["faceoffs"] or 0) and
                                       current["won"] == float(row["faceoff_wins"] or 0))
            audit["different_draw_totals"] += 1-current["box_match"]
        rows.append(current)
        data[pid] = current
    print("events",len(events),len(seen),dict(audit),zone_pct)
    return rows, data, totals


def sum_counters(items):
    result = Counter()
    for c in items:
        result.update(c)
    return result


def refine(s, p, e, r, totals):
    center = rating_center(p)
    def rate(key, delta, signal):
        skill = s[key]
        old = float(skill["value"]) if skill["signal"] else center
        skill.update(value=_points(old+clip(delta,9)), method="stat_proxy", confidence="low",
                     signal=(skill["signal"]+"+"+signal).strip("+"))
    def ratio(key, num, den, k, mult, minimum):
        n = e[den]
        if n >= minimum:
            rate(key,mult*(e[num] - n*totals[num]/totals[den])/(n+k),num+"+"+den)
    if p["role"] == "G":
        ratio("g_shootout","so_saves","so_sa",20,65,1)
        if not e["box_match"]:
            return
        ratio("g_puck_freeze","freezes","saves",360,135,40)
        for label,key,k,mult,minimum in [
            ("repeat","g_recovery",100,125,8),("idle","g_concentration",250,170,25),
            ("heavy","g_endurance",260,195,30),("tip","g_shot_read",230,100,15)]:
            n = e[label+"_sa"]
            if n >= minimum:
                rate(key, mult*(e[label+"_saves"]-e[label+"_expected_saves"])/(n+k), label+"_sv_by_distance")
    else:
        ratio("shootout","so_goals","so_attempts",20,65,1)
        ratio("coordination","tip_target","tip_attempts",28,45,5)
        ratio("long_shot","long_target","long_attempts",40,24,5)
        if e["box_match"] and e["draws"] >= 20:
            confidence = s["faceoff"]["confidence"]
            adjustment = .5*e["draws"]-e["expected_draw_wins"]+e["opponent_draw_adjustment"]
            rate("faceoff",115*adjustment/(e["draws"]+80),"fo_zone_mix+fo_opponents")
            s["faceoff"]["confidence"] = confidence
        mins = float(r["toi_seconds"])/60
        if mins > 0:
            fwd = p["role"] == "F"
            contrast = (60*e["near_first_assists"] - mins*(.485 if fwd else .265))/(mins+550)
            rate("passing",3*contrast,"near_first_assists")
            rate("creativity",6*contrast,"near_first_assists")
            rate("net_front",2*(60*e["repeated_sog"]-mins*(.521 if fwd else .091))/(mins+400),"repeated_sog")
            if r["hits_taken"]:
                rate("puck_battle",.6*(60*float(r["hits_taken"])-mins*(3.653 if fwd else 4.851))/(mins+480),"hits_taken")
