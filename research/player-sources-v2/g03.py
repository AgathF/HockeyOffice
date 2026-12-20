"""Rebuild G03 after G01 + G02 + G04. No game data or ratings are changed."""
from collections import Counter, defaultdict
from datetime import date
from math import atan, atan2, degrees, hypot, isclose
from statistics import median

from core import get, rows, read, save

REPO = "Timofeev37/Hockey_analytics"
REV = "5ba722857b9bce9a17fcf1c393fa55c4e7f56c57"
FILES = {
    "xg_prediction.csv": ("ed977b5052146722138cb620b24e1177cc586bd7", 62710),
    "xg_prediction25.csv": ("2252570e2e6b583211bd69e76500a99c8c6b0527", 10088),
}
URL = f"https://github.com/{REPO}/blob/{REV}/static/csv/"
MONTH = {"янв":1,"февр":2,"фев":2,"мар":3,"сен":9,"окт":10,"ноя":11,"дек":12}


def club(s, season):
    if s == "Куньлунь РС" or (season == 2024 and s == "Драконы"):
        return "Куньлунь Ред Стар"
    return s


def name(s):
    return " ".join(s.lower().replace("ё", "е").split()[:2])


def decode(raw, fn, line):
    day, month, year, teams = raw["game"].split(" ", 3)
    day = date(int(year), MONTH[month.rstrip(".")], int(day))
    season = day.year - (day.month < 8)
    assert day < date(2026, 8, 1) and raw["stage"] == "regular season"
    home, away = (club(c, season) for c in teams.split("-"))
    team = club(raw["team"], season)
    assert team in (home, away)
    t = int(raw["time"])
    assert 0 <= t < 3900 and (t >= 3600) == (raw["OT"] == "True")
    x, y = int(raw["x"]), int(raw["y"])
    xx, yy = float(raw["x_scaled"]), float(raw["y_scaled"])
    d, a = float(raw["shot_distance"]), float(raw["shot_angle"])
    assert 0 <= x <= 500 and 0 <= y <= 500
    assert isclose(xx, x*.06) and isclose(yy, y*.064)
    assert isclose(d, hypot((x-70)*.06, (abs(y-250)-35)*.064), abs_tol=1e-8)
    assert isclose(a, -90 if x == 66 else degrees(atan(abs(y-250)/(x-66))), abs_tol=1e-8)
    dx, dy = xx-4, yy-16
    p = float(raw["pred_proba"])
    assert 0 <= p <= 1
    pp, pk = raw["format_PP"] == "True", raw["format_PK"] == "True"
    assert not (pp and pk)
    dt = float(raw["time_diff"])
    assert (dt <= 3) == (raw["rebound"] == "True")
    return dict(source="G03", file=fn, row=line, event_id=f"G03:{fn}:{line}",
        season=season, label=raw["season"], label_ok=int(int(raw["season"][:4]) == season+1),
        stage="REG", period=day.isoformat(), home=home, away=away, club=team,
        number=int(raw["player_number"]), player=raw["player_name"],
        position="F" if raw["pos_н"] == "True" else "D",
        seconds=t, segment=t//1200+1, x=x, y=y, source_distance=d, source_angle=a,
        map_depth=round(dx, 4), map_lateral=round(dy, 4), distance=round(hypot(dx, dy), 5),
        angle=round(degrees(atan2(abs(dy), dx)), 5),
        zone="behind" if dx < 0 else "near" if dx <= 4 and abs(dy) <= 3 else
            "far" if hypot(dx, dy) >= 15 else "other",
        raw_diff=dt, raw_repeat=int(dt <= 3), raw_goal=int(raw["goal"] == "True"),
        raw_situation="PP" if pp else "SH" if pk else "EV", pred_proba=p)


def extract():
    all_rows = []
    groups = defaultdict(list)
    for fn, (blob, count) in FILES.items():
        path = get("g03cache", fn, REPO, REV, "static/csv/"+fn, blob)
        assert len(path.read_bytes().splitlines()) == count+1
        before = len(all_rows)
        previous = {}
        for line, raw in enumerate(rows(path), 2):
            r = decode(raw, fn, line)
            assert previous.get(raw["game"], -1) <= r["seconds"]
            previous[raw["game"]] = r["seconds"]
            all_rows.append(r)
            key = tuple(r[k] for k in ("period","home","away","club","player","number","seconds","x","y"))
            groups[key].append(r)
        assert len(all_rows) == before + count
    for group in groups.values():
        keep = max(group, key=lambda x:x["label_ok"])
        assert keep["label_ok"]
        for r in group:
            r["keep"] = int(r is keep)
            r["same_as"] = None if r is keep else keep["event_id"]
            r["cross_file"] = int(keep["file"] != r["file"])
            r["duplicate_conflict"] = int(len({x["raw_goal"] for x in group}) > 1)
    assert len(all_rows) == 72798 and sum(r["cross_file"] for r in all_rows) == 13
    return all_rows


def link(items):
    games = {}
    for g in read("GamesKHL"):
        key = g["date"], club(g["home"],g["season"]), club(g["away"],g["season"])
        assert key not in games
        games[key] = g
    roster, old = defaultdict(list), defaultdict(list)
    for s in read("StatsKHL"):
        roster[s["game"],s["club"],name(s["name"])].append(s)
    for s in read("G02Seasons"):
        if s["season"] == 2023 and s["usable"]:
            n = s["name"].split()
            old[s["club"],name(n[-1]+" "+n[0]),s["jersey"],s["position"]].append(s)
    ids = {x["khl_id"]:x["rating_id"] for x in read("IdentityKHL") if x["confirmed"]}
    start = {x["rating_id"]:x for x in read("Start")}
    goals = {}
    for g in read("EventRows"):
        if g["file"] == "goals.csv" and g["situation"] != "SO":
            key = g["game"], g["seconds"]
            assert key not in goals
            goals[key] = g
    for r in items:
        m = r["period"], r["home"], r["away"]
        g = games.get(m, {})
        assert bool(g) == (r["season"] != 2023)
        r.update(game=g.get("game"), game_id=g.get("game_id"), khl_id=None,
            roster_row=None, jersey_ok=None, position_ok=None, identity=None,
            rating_id=None, current_league=None, goal_row=None, goal=None, situation=None,
            empty_net=None, goal_check=None, situation_check=None, khl_protocol=None,
            g02_row=None, player_shots=None)
        n = name(r["player"])
        if not g:
            candidates = old[r["club"],n,r["number"],r["position"]]
            r["identity"] = "no_game_roster"
            if len(candidates) == 1:
                s = candidates[0]
                r.update(identity="season_only", rating_id=s["rating_id"], khl_id=s["khl_id"],
                    current_league=start[s["rating_id"]]["league"], g02_row=s["source_row"])
            continue
        assert g["stage"] == r["stage"] and g["season"] == r["season"]
        r["khl_protocol"] = f'https://text.khl.ru/clubs/{r["game"]}.html'
        alias = n == "горюнов-рольгизер михаил"
        cand = roster[r["game"],r["club"],"рольгизер михаил" if alias else n]
        r["identity"] = "roster_ambiguous"
        if len(cand) == 1:
            s = cand[0]
            r.update(roster_row=s["row"], jersey_ok=int(s["number"] == r["number"]),
                position_ok=int(s["role"] == {"F":"forward","D":"defensemen"}[r["position"]]),
                player_shots=s["shots"])
            if not r["jersey_ok"]:
                r["identity"] = "number_conflict"
            elif not r["position_ok"] or not s["seconds"] or not (s["shots"] or s["g"]):
                r["identity"] = "roster_conflict"
            else:
                r.update(identity="match_no_profile", khl_id=s["khl_id"])
                rid = ids.get(r["khl_id"])
                if rid and s["identity_ok"] and s["rating_id"] == rid and rid in start:
                    r.update(identity="alias" if alias else "verified", rating_id=rid,
                        current_league=start[rid]["league"])
        goal = goals.get((r["game"],r["seconds"]))
        if goal:
            r["goal_row"] = goal["row"]
            if goal["club"] == r["club"] and goal["khl_id"] == r["khl_id"]:
                r.update(goal=1, situation=goal["situation"], empty_net=goal["empty_net"],
                    goal_check="matched" if r["raw_goal"] else "missed",
                    situation_check=int(goal["situation"] == r["raw_situation"]))
            else:
                r["goal_check"] = "other_or_unknown_scorer"
        else:
            r.update(goal=0, goal_check="unconfirmed" if r["raw_goal"] else "no_goal")
    return goals


def sequences(items):
    games = defaultdict(list)
    counts = Counter(r["roster_row"] for r in items if r["keep"] and r["game"] and r["khl_id"])
    for r in items:
        r.update(prior=None, delta=None, quick_repeat=None, simultaneous=None,
            eligible=0, hold="cross_file" if r["cross_file"] else "duplicate",
            overcount=int(bool(r["game"] and r["khl_id"] and counts[r["roster_row"]] > r["player_shots"])))
        if r["keep"]:
            games[r["period"],r["home"],r["away"]].append(r)
    for game in games.values():
        cnt = Counter(r["seconds"] for r in game)
        prev = None
        for r in sorted(game,key=lambda x:x["seconds"]):
            t = r["seconds"]
            r["simultaneous"] = int(cnt[t] > 1)
            if prev and prev["segment"] == r["segment"] and not (r["simultaneous"] or prev["simultaneous"]):
                r.update(prior=prev["event_id"], delta=t-prev["seconds"])
                if not prev["raw_goal"] and prev["goal_check"] in ("no_goal",None):
                    r["quick_repeat"] = int(r["delta"] in (1,2,3) and prev["club"] == r["club"])
            prev = r
            if r["simultaneous"]: reason = "same_second"
            elif r["duplicate_conflict"]: reason = "duplicate_conflict"
            elif r["identity"] not in ("verified","alias"): reason = r["identity"]
            elif r["overcount"]: reason = "exceeds_roster_shots"
            elif r["goal_check"] not in ("matched","no_goal"): reason = r["goal_check"]
            elif r["empty_net"] or r["situation"] == "PS": reason = "special_goal"
            elif r["zone"] == "behind": reason = "behind_goal"
            else: reason = None
            r.update(eligible=int(reason is None), hold=reason)


def facts(items):
    for r in items:
        if not r["eligible"]:
            continue
        skill = {"near":"net_front","far":"long_shot","other":"finishing"}[r["zone"]]
        yield dict(rating_id=r["rating_id"], skill=skill, league="KHL", club=r["club"],
            period=r["period"], stage=r["stage"], metric="shot_map_distance",
            value=r["distance"], unit="map_m", url=URL+r["file"]+"#L"+str(r["row"]),
            source="G03", row=r["row"], kind="proxy", game=r["game"], game_id=r["game_id"],
            file=r["file"], event_id=r["event_id"], season=r["season"], khl_id=r["khl_id"],
            current_league=r["current_league"], roster_row=r["roster_row"], seconds=r["seconds"],
            segment=r["segment"], zone=r["zone"], angle=r["angle"], quick_repeat=r["quick_repeat"],
            pred_proba=r["pred_proba"], goal=r["goal"], goal_row=r["goal_row"],
            situation=r["situation"], raw_situation=r["raw_situation"], protocol=r["khl_protocol"],
            overlap="shot_subset_G01_goal_G04")


def audit(items, goals):
    for year in sorted({r["season"] for r in items}):
        raw = [r for r in items if r["season"] == year]
        u = [r for r in raw if r["keep"]]
        f = [r for r in u if r["eligible"]]
        g = [r for r in u if r["goal"] == 1]
        dates = [r["period"] for r in u]
        observed = {r["game"] for r in u}
        possible = [ev for (game,t),ev in goals.items() if game in observed]
        summary = dict(season=year, stage="REG", first=min(dates), last=max(dates), rows=len(raw),
            fixtures=len({(r["period"],r["home"],r["away"]) for r in u}),
            unique_rows=len(u), wrong_label=sum(not r["label_ok"] for r in raw),
            cross_file=sum(r["cross_file"] for r in raw),
            duplicates=sum(r["hold"] == "duplicate" for r in raw),
            max_second=max(r["seconds"] for r in u), overtime=sum(r["segment"] == 4 for r in u),
            simultaneous=sum(r["simultaneous"] for r in u),
            source_diff_conflict=sum(r["delta"] is not None and r["delta"] != r["raw_diff"] for r in u),
            source_repeat=sum(r["raw_repeat"] for r in raw),
            repeat_1_3=sum(r["quick_repeat"] or 0 for r in u),
            home_d=median(r["distance"] for r in u if r["club"] == r["home"]),
            away_d=median(r["distance"] for r in u if r["club"] == r["away"]),
            home_goal_d=median(r["distance"] for r in u if r["club"] == r["home"] and r["raw_goal"]),
            away_goal_d=median(r["distance"] for r in u if r["club"] == r["away"] and r["raw_goal"]),
            season_only=sum(r["identity"] == "season_only" for r in u),
            jersey_conflicts=sum(r["identity"] == "number_conflict" for r in u),
            extra_shots=sum(r["overcount"] for r in u),
            source_goals=sum(r["raw_goal"] for r in u),
            g04_goals=len(possible) if possible else None, paired_goals=len(g) if possible else None,
            goal_no_event=sum(r["goal_check"] == "unconfirmed" for r in u) if possible else None,
            source_vs_g04_errors=sum(not r["situation_check"] for r in g if r["situation"] != "PS") if g else None,
            facts=len(f), players=len({r["rating_id"] for r in f}))
        for label in ("EV","PP","SH"):
            summary["raw_"+label] = sum(r["raw_situation"] == label for r in u)
            summary["g04_"+label] = sum(r["situation"] == label for r in g) if g else None
            summary["correct_"+label] = sum(r["situation"] == label == r["raw_situation"] for r in g) if g else None
        print(summary)
        yield summary


def quality(items):
    groups = defaultdict(list)
    for r in items:
        if not r["eligible"]:
            continue
        p = r["pred_proba"]
        band = "<0.05" if p < .05 else "0.05-<0.10" if p < .10 else "0.10-<0.20" if p < .20 else ">=0.20"
        for dimension, key in (("all","all"),("pred_proba",band),("zone",r["zone"]),
                               ("quick_repeat",str(r["quick_repeat"]) if r["quick_repeat"] is not None else "unknown")):
            groups[r["season"],dimension,key].append(r)
    for (year,dim,key), group in sorted(groups.items()):
        n = len(group)
        total_p = sum(r["pred_proba"] for r in group)
        hits = sum(r["goal"] for r in group)
        data = dict(season=year, dimension=dim, category=key, n=n, goals=hits,
            sum_source_p=round(total_p,5), mean_source_p=round(total_p/n,6),
            observed=round(hits/n,6), median_d=median(r["distance"] for r in group),
            median_angle=median(r["angle"] for r in group),
            brier=round(sum((r["pred_proba"]-r["goal"])**2 for r in group)/n,6))
        if dim != "quick_repeat":
            print(data)
        yield data


if __name__ == "__main__":
    items = extract()
    goals = link(items)
    sequences(items)
    save("G03Audit", audit(items, goals))
    save("G03Quality", quality(items))
    save("G03Shots", items)
    save("G03Facts", facts(items))
