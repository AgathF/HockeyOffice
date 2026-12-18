"""Small, auditable corrections to v1. Statistical support is never scouting certainty."""
from collections import Counter, defaultdict
from math import log1p
from statistics import median, pstdev

from edge import LAST, number, require
from model.ratings import _points, _potential, ROLES, KEYS
from model.extras import _tactical, _trajectory

WINDOW = {"20232024": .45, "20242025": .70, "20252026": 1.}
SPEC = {
    "speed":"max_speed",
    "acceleration":"bursts_20plus per60 (indirect)",
    "skating":"distance per60, role adjusted (indirect)",
    "long_shot":"long_sog per60, max_shot, long_goals/long_sog",
    "finishing":"high/mid/long goals above location baseline",
    "off_puck":"high_sog per60",
    "net_front":"crease + low slot shots per60",
    "positioning":"oz_time_ev and zone starts, on-ice xGA",
    "endurance":"distance per60 and deployment",
    "hockey_sense":"oz_time_ev with deployment adjustment",
    "g_positioning":"zone-adjusted saves",
    "g_angle":"g_mid_saves / g_mid_sa",
    "g_post":"g_sharp_saves / g_sharp_sa",
    "g_reaction":"g_near_saves / g_near_sa",
    "g_shot_read":"g_point_saves / g_point_sa",
}
DIRECT = {"speed", "aggression", "shot_block", "faceoff", "discipline", "shootout", "g_shootout"}
PERSONAL = {"direct", "proxy"}


def clip(x, ceiling=14):
    return min(ceiling, max(-ceiling, x))


def rating_center(p):
    # Exposure only. Never infer skating speed or acceleration from scoring or rush attempts.
    if p["prior_basis"] != "nhl_sample":
        return int(p["overall"])
    gp = int(p["regular_gp"]) + .35*int(p["playoff_gp"])
    return 74 + 10*gp/(gp + (8 if p["role"] == "G" else 16))


def metric_values(row, metrics):
    mins = float(row["toi_seconds"]) / 60
    if not mins:
        return {}
    values = {}
    if "max_speed" in metrics:
        values["max_speed"] = metrics["max_speed"]
    if "bursts_20plus" in metrics:
        values["bursts_20plus_60"] = log1p(60*metrics["bursts_20plus"]/mins)
    if metrics.get("distance_km60") or metrics.get("distance_mi"):
        values["distance_60"] = metrics.get("distance_km60") or metrics["distance_mi"]*1.609344*60/mins
    if metrics.get("max_shot", 0) >= 55 and int(float(row["shots"])) >= 10:
        values["max_shot"] = metrics["max_shot"]
    for k in ("long_sog", "high_sog"):
        if k in metrics:
            values[k+"_60"] = metrics[k]*60/mins
    if "oz_time_ev" in metrics:
        # Even-strength zone time is on-ice territory, not individual puck possession.
        oz = number(row.get("offensive_start_pct"))
        if oz is not None:
            values["territory"] = metrics["oz_time_ev"] - .06*(oz/100-.50)
    if number(row.get("xga60")) is not None:
        values["defense"] = -float(row["xga60"])
    return values


def standards(records, profiles):
    samples = defaultdict(list)
    for (pid, year), (m, r, values) in records.items():
        if year not in ("20232024", "20242025") or int(float(r["gp"])) < 20:
            continue
        role = profiles[pid]["role"]
        for k, v in values.items():
            samples[("both" if k == "max_speed" else role), k].append(v)
    return {k:(median(v), pstdev(v)) for k, v in samples.items() if len(v) >= 100 and pstdev(v) > 0}


def skater_signals(pid, role, records, norms, zones):
    # z-score relative to a frozen pre-2025/26 distribution. Shrink around zero.
    num, den = Counter(), Counter()
    long_score, long_n, adjusted, attempts = 0., 0., 0., 0.
    for year, w in WINDOW.items():
        if (pid, year) not in records:
            continue
        m, row, values = records[pid, year]
        mins = float(row["toi_seconds"])/60
        for k, x in values.items():
            mu, sd = norms["both" if k == "max_speed" else role, k]
            exposure = min(900, mins)*w if k in ("max_speed", "max_shot") else mins*w
            num[k] += exposure * clip((x - mu)/sd, 3.0)
            den[k] += exposure
        for loc in ("high", "mid", "long"):
            sa = m.get(loc + "_sog")
            if sa:
                surplus = m[loc + "_goals"] - zones[loc]*sa
                adjusted += w * surplus
                attempts += w*sa
                if loc == "long":
                    long_score += w*surplus
                    long_n += w*sa
    z = {k: num[k]/(n + (220 if k == "max_speed" else 480)) for k,n in den.items()}
    if long_n:
        z["long_conversion"] = clip(50*long_score/(long_n+70), 2)
    if attempts:
        z["location_finish"] = clip(45*adjusted/(attempts+120), 2.5)
    return z, den


def zone_rates(metrics, goalies=False):
    totals, outcomes = Counter(), Counter()
    for (pid, year), row in metrics.items():
        if goalies and year == LAST:
            for loc in ("g_sharp", "g_point", "g_mid", "g_near"):
                if loc + "_sa" in row:
                    totals[loc] += row[loc+"_sa"]
                    outcomes[loc] += row[loc+"_saves"]
        elif not goalies and year in ("20232024", "20242025"):
            for loc in ("high", "mid", "long"):
                if loc + "_sog" in row:
                    totals[loc] += row[loc+"_sog"]
                    outcomes[loc] += row[loc+"_goals"]
    return {k: outcomes[k]/n for k,n in totals.items() if n}


def rate_skater(s, p, z, den, m, row):
    center = rating_center(p)
    if p["prior_basis"] == "nhl_sample":
        # Reduce the v1 carry-over from scoring to unmeasured physical traits.
        for k in ("agility", "balance", "strength", "dexterity", "coordination"):
            if s[k]["method"] == "level_prior":
                s[k]["value"] = _points(center + .35*(float(s[k]["value"])-center))
    for skill in ("speed", "acceleration", "skating"):
        if p["prior_basis"] == "nhl_sample":
            s[skill].update(value=_points(center), method="prior", signal="", confidence="low")
    if "max_speed" in z:
        current = m.get("max_speed")
        s["speed"].update(value=_points(center + 7.6*z["max_speed"]), method="tracking",
                          confidence="medium" if current and den["max_speed"] >= 500 else "low",
                          signal="max_speed")
    if "bursts_20plus_60" in z:
        s["acceleration"].update(value=_points(center + 5.1*z["bursts_20plus_60"]),
                                 method="stat_proxy", signal="bursts_20plus+toi_seconds")
    if "distance_60" in z:
        s["skating"].update(value=_points(center+4*z["distance_60"]), method="stat_proxy",
                            signal="edge_distance_per60")
        shift(s, "endurance", z["distance_60"]*2.7, "edge_distance_per60")
    if "long_sog_60" in z:
        score = 4*z["long_sog_60"] + 2.5*z.get("max_shot", 0) + 2*z.get("long_conversion", 0)
        trace = "long_sog+toi_seconds" + ("+max_shot" if "max_shot" in z else "")
        if "long_conversion" in z:
            trace += "+long_goals"
        s["long_shot"].update(value=_points(center+score), signal=trace, method="stat_proxy")
    elif "max_shot" in z:
        shift(s, "long_shot", z["max_shot"]*2, "max_shot")
    if "location_finish" in z:
        old = float(s["finishing"]["value"])
        shift(s, "finishing", .25*(center+5*z["location_finish"]-old), "edge_location_finish")
    if "high_sog_60" in z:
        shift(s, "off_puck", 1.8*z["high_sog_60"], "high_sog+toi_seconds")
    if "territory" in z:
        shift(s, "hockey_sense", 1.1*z["territory"], "oz_time_ev+offensive_start_pct")
        shift(s, "positioning", 1.3*z["territory"], "oz_time_ev+offensive_start_pct")
    if "defense" in z:
        shift(s, "positioning", 2*z["defense"], "xga60")
    if "crease_sog" in m:
        mins = float(row["toi_seconds"])/60
        observed = m["crease_sog"] + m["slot_low_sog"]
        expected = (1.9 if p["role"] == "F" else .23)*mins/60
        shift(s, "net_front", clip((observed-expected)*60*3.5/(mins+360), 6), "crease_sog+slot_low_sog")


def shift(s, key, delta, signal):
    item = s[key]
    item.update(value=_points(int(item["value"])+delta), method="stat_proxy",
                signal=(item["signal"]+"+"+signal).strip("+"), confidence="low")


def rate_goalie(s, p, m, gnorms):
    total_n, total_adj = 0., 0.
    center = rating_center(p)
    for loc, key, k, scale in (("g_mid","g_angle",400,190), ("g_sharp","g_post",120,140),
                               ("g_near","g_reaction",500,175), ("g_point","g_shot_read",350,270)):
        n = m.get(loc + "_sa", 0)
        if not n:
            continue
        residual = m[loc+"_saves"] - n*gnorms[loc]
        total_n += n
        total_adj += residual
        if n < 8:
            continue
        contrast = clip(scale * residual / (n+k), 9)
        signal = loc + "_saves+" + loc + "_sa"
        if key in ("g_reaction", "g_shot_read"):
            old = int(s[key]["value"])
            shift(s, key, .4*(center+contrast-old), signal)
        else:
            s[key].update(value=_points(center+contrast), method="stat_proxy", signal=signal)
    if total_n >= 40:
        s["g_positioning"].update(value=_points(center+clip(340*total_adj/(total_n+850),10)),
                                  method="stat_proxy", signal="edge_sv_adjusted_4_zones")


def projection(pid, p, skills):
    role = p["role"]
    kind = "G" if role == "G" else "S"
    require(set(skills) == set(KEYS[kind]), f"missing skill {pid}")
    mask = 0
    signal = set()
    for k, r in skills.items():
        require(KEYS[kind][int(r["skill_index"])] == k, f"index mismatch {pid}/{k}")
        require(1 <= int(r["value"]) <= 99, f"skill bounds {pid}/{k}")
        if r["method"].endswith("prior"):
            mask |= 1 << int(r["skill_index"])
            evidence = "age" if p["prior_basis"] == "draft_age" and k != "faceoff" else "group"
        else:
            require(r["signal"], f"missing signal {pid}/{k}")
            signal.update(r["signal"].split("+"))
            evidence = "direct" if k in DIRECT and r["method"] != "game_proxy" else "proxy"
        r["evidence"] = evidence
    for name, weights in ROLES.items():
        if (name == "G" or name.startswith("G_")) == (kind == "G"):
            p["role_"+name] = sum(int(skills[k]["value"])*w for k,w in weights.items())/100
    overall = _points(p["role_"+role])
    if p["prior_basis"] != "draft_age":
        p["potential"] = _potential(overall, int(p["age"]), role)
    p.update(overall=overall, prior_mask=mask, model="nhl-edge-v2", signals="|".join(sorted(signal)))


def style(p, r, a, slots, player):
    # The v1 tactical helper classifies supported methods by their suffix.
    projected = {k:dict(u,method="stat_proxy" if u["method"]=="tracking" else u["method"]) for k,u in a.items()}
    r.update(_tactical(p["role"], p, projected))
    r.update(_trajectory(p))
    r.update(model="nhl-context-v2", pp_fit=p.get("role_PP") or None,
             pk_fit=p.get("role_G_PK" if p["role"] == "G" else "role_PK") or None,
             position_main=player["position"])
    roles = ("LW", "C", "RW", "LD", "RD", "G")
    r["position_map"] = "".join("?" if int(slots[k]["fit"]) < 0 else str(slots[k]["fit"]) for k in roles)
    r["position_extra"] = "|".join(k for k in roles if int(slots[k]["fit"]) in (1, 2))
    for u in slots.values():
        if u["grade_basis"]:
            u["projected_grade"] = p["role_" + u["grade_basis"]]


def special_teams(style, stats, metrics):
    """Keep deployment and observed special-team outcomes separate from role projections."""
    if not stats:
        return
    if stats.get("powerPlay_sa"):
        shots = int(float(stats["powerPlay_sa"]))
        saved = int(float(stats["powerPlay_saves"]))
        if shots:
            require(0 <= saved <= shots, "invalid penalty-killing save totals")
            style.update(pk_sa_202526=shots, pk_saves_202526=saved,
                         pk_save_fraction_202526=round(saved/shots,6),
                         special_teams_basis="goalie_shots_reported")
        return
    minutes = {}
    for strength in ("pp","pk"):
        dist = metrics.get("distance_"+strength+"_km")
        pace = metrics.get("distance_"+strength+"_km60")
        if dist and pace:
            estimate = 60*dist/pace
            if estimate >= 1:
                minutes[strength] = estimate
    if not minutes or sum(minutes.values()) > float(stats["toi_seconds"])/60 + .25:
        return
    style["special_teams_basis"] = "edge_distance_divided_by_pace_estimate"
    for strength, value in minutes.items():
        style[strength+"_minutes_est_202526"] = round(value,2)
    if minutes.get("pp",0) >= 30 and number(stats.get("pp_goals")) is not None:
        style["pp_goals60_est_202526"] = round(60*float(stats["pp_goals"])/minutes["pp"], 4)
