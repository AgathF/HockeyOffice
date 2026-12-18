"""G8.1.2. Estimate coach parameters without game writes or network access."""
from __future__ import annotations

import csv
import hashlib
import math
import sys
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from statistics import mean, median, pstdev

HERE = Path(__file__).resolve().parent
LIMIT = "2026-08-01"
SEASONS = ("20232024", "20242025", "20252026")
PREV = dict(zip(SEASONS, ("20222023", *SEASONS[:-1])))
METRICS = ("control", "transition", "forecheck", "neutralZone", "adaptability",
           "communication", "dialogue", "youth", "veterans", "stars")
GROUPS = METRICS[7:]
BASELINE = 75
HISTORY_HASH = "7dc18ce765c12c2a3ac304598bfe9381854a0010759a28411a45def4b8c5d9ae"


def require(ok, label):
    if not ok:
        raise ValueError(f"staff: {label}")


def read(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter=";"))


def write(folder, name, rows):
    with (folder / f"{name}.csv").open("w", encoding="utf-8", newline="") as stream:
        out = csv.DictWriter(stream, fieldnames=rows[0], delimiter=";", lineterminator="\n")
        out.writeheader()
        out.writerows(rows)


def special_teams(src):
    # Unpublished third-party observations stay outside Git.
    local = HERE.parents[1] / "local" / "staff" / "history.csv"
    if local.is_file():
        require(hashlib.sha256(local.read_bytes()).hexdigest() == HISTORY_HASH, "history.csv SHA256")
        rows = read(local)
    else:
        # The v2 CSV export can itself regenerate the normalized input.
        archive = src / "StaffTeamContext.csv"
        if not archive.is_file():
            archive = HERE.parents[1] / "local/NHL-Opening-v2/exports/csv/StaffTeamContext.csv"
        if not archive.is_file():
            raise FileNotFoundError("Place history.csv in research/nhl/local/staff or add "
                                    "the archived StaffTeamContext.csv to the source directory.")
        rows = read(archive)
    require(len(rows) == 96, "PP and PK coverage")
    return {(r["club"], r["season"]): r for r in rows}


def regular(src, name):
    return [r for r in read(src / f"{name}.csv") if r["game_type"] == "2"
            and r["league"] == "NHL" and r["season"] in ("20222023", *SEASONS)]


def numbers(row, *keys):
    return (float(row[k]) for k in keys)


def clip(z, lo=-2, hi=2):
    return min(hi, max(lo, z))


def center(values, value):
    scale = pstdev(values)
    return clip((value - median(values)) / scale) if scale > 1e-8 else 0.


def regress(training, row):
    """Leave-one-club-out ridge within a season. No fitted model is imported."""
    keys = ("prior_xgf_pct", "prior_gsax60", "pp_pct", "pk_pct")
    n = len(keys)
    means = [mean(r[k] for r in training) for k in keys]
    stds = [pstdev(r[k] for r in training) or 1. for k in keys]
    def features(r):
        return [(r[k]-mu)/sd for k, mu, sd in zip(keys, means, stds)]
    x = [features(r) for r in training]
    mu = mean(r["points_pct"] for r in training)
    y = [r["points_pct"] - mu for r in training]
    # Normal equations, diagonal penalty lambda=8, unpenalized intercept.
    a = [[sum(z[i]*z[j] for z in x) + (8 if i == j else 0) for j in range(n)]
         + [sum(z[i]*v for z, v in zip(x, y))] for i in range(n)]
    for i in range(n):
        diag = a[i][i]
        a[i] = [v/diag for v in a[i]]
        for j in range(n):
            if j != i:
                a[j] = [v-a[j][i]*u for v, u in zip(a[j], a[i])]
    contributions = [v*b[-1] for v, b in zip(features(row), a)]
    return mu, sum(contributions[:2]), sum(contributions[2:])


def context(src, full, stats, keepers):
    rates = special_teams(src)
    results = {(r["club"], r["season"]): r for r in read(src / "Results.csv") if r["season"] in SEASONS}
    require(rates.keys() == results.keys() and len(rates) == 96, "32 clubs x 3 seasons")
    units = defaultdict(list)
    for r in read(src / "StaffSpecialists.csv"):
        if r["specialty"].startswith(("PP","PK")) and r["season"] in SEASONS:
            units[r["club"], r["season"]].append(r["specialty"] + "=" + r["staff_id"])
    parts = defaultdict(list)
    for r in regular(src, "PlayerHistory"):
        if r["season"] in SEASONS:
            parts[r["club"], r["season"]].append((r["nhl_id"], float(r["toi_seconds"])))
    defending = defaultdict(lambda: [0., 0.])
    for (_, season), r in keepers.items():
        if season in SEASONS and r["rush_attempts_against"] and len(r["clubs"]) == 3:
            pair = defending[r["clubs"], season]
            pair[0] += float(r["rush_attempts_against"])
            pair[1] += float(r["toi_seconds"])
    out = []
    for key in sorted(rates, key=lambda x: (x[1], x[0])):
        club, season = key
        pp, pk = numbers(rates[key], "pp_pct", "pk_pct")
        require(0 < pp < 50 and 55 < pk < 100 and results[key]["gp"] == "82", key)
        sk_toi = g_toi = tracked_sk = tracked_g = quality = saved = 0.
        retained = 0.
        for pid, toi in parts[key]:
            last = (pid, PREV[season])
            if (pid, season) in keepers:
                g_toi += toi
                p = keepers.get(last)
                if p and p["xg_family"] == "IceAnalytics" and p["gsax"]:
                    tracked_g += toi
                    saved += toi * float(p["gsax"]) * 3600 / (float(p["toi_seconds"]) + 108000)
            else:
                sk_toi += toi
                p = stats.get(last)
                if p:
                    previous = "ARI" if key == ("UTA", "20242025") else club
                    if p["clubs"] == previous:
                        retained += toi
                    if p["xg_family"] == "IceAnalytics" and p["xgf_pct"]:
                        tracked_sk += toi
                        q, pt = numbers(p, "xgf_pct", "toi_seconds")
                        quality += toi * (q - 50) * pt / (pt + 36000)
        require(sk_toi > 0 and g_toi > 0, f"missing history {key}")
        rush, rt = defending[key]
        coverage = rt / g_toi
        require(coverage <= 1.03, f"goalie TOI {key} {coverage}")
        out.append(dict(club=club, season=season, staff_id=full.get(key),
                        attribution="full_term" if key in full else "team_only",
                        points_pct=int(results[key]["points"])/164,
                        prior_xgf_pct=50 + quality/sk_toi, prior_gsax60=saved/g_toi,
                        skater_prior_coverage=tracked_sk/sk_toi, goalie_prior_coverage=tracked_g/g_toi,
                        same_single_club_share=retained/sk_toi, pp_pct=pp, pk_pct=pk,
                        specialist_roles="|".join(sorted(units[key])),
                        rush_coverage=coverage, opponent_rush60=3600*rush/rt if coverage >= .70 else None,
                        source_url=rates[key]["source_url"], event_date=results[key]["event_date"],
                        retrieved_at="2026-12-18", model="club_loo_ridge_8"))
    for r in out:
        others = [p for p in out if p["season"] == r["season"] and p["club"] != r["club"]]
        base, roster, units = regress(others, r)
        r.update(loo_mean=base, roster_component=roster, units_component=units,
                 residual=r["points_pct"]-base-roster-units)
        comparables = [p["opponent_rush60"] for p in others if p["opponent_rush60"] is not None]
        r["rush_suppression_z"] = (-center(comparables, r["opponent_rush60"])
                                   if r["opponent_rush60"] is not None and len(comparables) >= 16 else None)
    for r in out:
        ref = [p for p in out if p["season"] == r["season"] and p["club"] != r["club"]]
        r["residual_z"] = center([p["residual"] for p in ref], r["residual"])
    return [{k: round(v, 7) if isinstance(v, float) else v for k, v in r.items()} for r in out]


def observations(src, season_stats, advanced):
    players = {r["nhl_id"]: r for r in read(src / "Players.csv")}
    data = {}
    groups = defaultdict(list)
    for key, r in advanced.items():
        pid, season = key
        reg = season_stats[key]
        if len(r["clubs"]) != 3 or not (r["cf_pct"] and r["ixg_60"] and r["xgf_pct"]):
            continue
        gp, toi = numbers(r, "gp", "toi_seconds")
        if gp < 20 or toi < 12000 or r["xg_family"] != "IceAnalytics":
            continue
        bio = players[pid]
        birth = date.fromisoformat(bio["birth_date"])
        age = int(season[:4])-birth.year-((birth.month, birth.day) > (8, 1))
        role = "D" if bio["position"] == "D" else "F"
        rate = 3600 * float(reg["points"]) / toi
        if gp >= 40:
            groups[season, role].append(rate)
        data[key] = dict(club=r["clubs"], age=age, role=role, gp=gp, toi=toi, rate=rate,
                         minutes=toi/(60*gp), ixg=float(r["ixg_60"]), xgf=float(r["xgf_pct"]),
                         possession=float(r["cf_pct"]), rush=3600*float(r["rush_attempts"])/toi
                         if r["rush_attempts"] else None,
                         takeaways=3600*float(reg["takeaways"])/toi if reg["takeaways"] else None,
                         hits=3600*float(reg["hits"])/toi if reg["hits"] else None)
    cut = {k: sorted(v)[math.ceil(.9*len(v))-1] for k, v in groups.items()}
    return data, cut


def paired(data, cut, full):
    # Changes for the same skater relative to other clubs in the same year, role and cohort.
    pairs = defaultdict(list)
    for (pid, season), p in data.items():
        if season not in SEASONS:
            continue
        q = data.get((pid, PREV[season]))
        if not q or p["role"] != q["role"]:
            continue
        metrics = {"control": {"possession": 1.}, "transition": {"rush": 1.}}
        if p["role"] == "F":
            metrics["forecheck"] = {"takeaways": .6, "hits": .4}
        for name, ok in (("youth", p["age"] <= 22), ("veterans", p["age"] >= 32),
                         ("stars", q["gp"] >= 40 and q["rate"] >= cut[PREV[season], q["role"]])):
            if ok:
                metrics[name] = {"minutes": .4, "ixg": .3, "xgf": .3}
        for metric, factors in metrics.items():
            if any(p[k] is None or q[k] is None for k in factors):
                continue
            delta = [(w, p[k]-q[k]) for k, w in factors.items()]
            pairs[season,p["role"],metric].append((p["club"],pid,delta,min(p["toi"],q["toi"],54000)/54000))
    effects = defaultdict(list)
    for (season, _, metric), obs in pairs.items():
        for club in sorted({s[0] for s in obs}):
            coach = full.get((club, season))
            if not coach:
                continue
            ref = [x[2] for x in obs if x[0] != club]
            if len(ref) < 12:
                continue
            cols = [[d[1] for d in col] for col in zip(*ref)]
            constants = [(median(col), pstdev(col)) for col in cols]
            if any(not sd for _, sd in constants):
                continue
            for team,pid,delta,w in obs:
                if team == club:
                    z = sum(a*clip((d-m)/s) for (a,d),(m,s) in zip(delta,constants))
                    effects[coach,metric].append((pid, season, team, z, w))
    return effects



def deployment(data, cut, full):
    """Secondary evidence of ice-time allocation only, including first NHL seasons."""
    groups = defaultdict(list)
    for (pid, season), p in data.items():
        if season not in SEASONS:
            continue
        q = data.get((pid, PREV[season]))
        for metric, ok in (("youth", p["age"] <= 22), ("veterans", p["age"] >= 32),
                           ("stars", q and q["gp"] >= 40 and q["rate"] >= cut[PREV[season], q["role"]])):
            if ok:
                groups[season, metric, p["role"]].append((p["club"], pid, p["minutes"], min(p["gp"]/60,1.)))
    bycoach = defaultdict(list)
    for (season, metric, role), observations in groups.items():
        for club in sorted({s[0] for s in observations}):
            coach = full.get((club, season))
            ref = [s[2] for s in observations if s[0] != club]
            if not coach or len(ref) < 12:
                continue
            for team, pid, minutes, weight in observations:
                if team == club:
                    bycoach[coach,metric].append((pid, season, team, center(ref, minutes), weight))
    return bycoach


def summarize(metric, pairs, usage=False):
    weights = Counter()
    for pid, _, _, _, w in pairs:
        weights[pid] += w
    sw = sum(weights.values())
    if not sw:
        return None, 0, None, None
    n = sw**2 / sum(w*w for w in weights.values())
    z = sum(row[3]*row[4] for row in pairs) / sw
    group = metric in GROUPS
    if usage and (sw < 1.5 or len(weights) < 2):
        return None, n, z, None
    if len(weights) < (2 if group else 8) or n < (1.5 if group else 6):
        return None, n, z, None
    k = 12 if usage else 6 if group else 24 if metric == "forecheck" else 16
    shrink = n/(n+k)
    return round(clip(12*z*shrink, -8, 8)), n, z, shrink


def report_delta(refs):
    # Reports document an emphasis, not the quality of relationships. A stated preference alone
    # never adds more than one point. No penalty for a lack of press coverage.
    if not refs:
        return None
    def emphasis(r):
        direct = r["evidence_type"] in ("player", "colleague")
        recent = r["event_date"] >= "2023-08-01"
        return 2 if direct and recent else 1
    return max(map(emphasis, refs))


def team_signal(metric, rows, nhl_gp):
    if metric == "neutralZone":
        use = [r for r in rows if r["rush_suppression_z"] is not None]
        field, k = "rush_suppression_z", 3
    elif metric == "adaptability":
        use = [r for r in rows if r["same_single_club_share"] <= .75
               and r["skater_prior_coverage"] >= .80 and r["goalie_prior_coverage"] >= .60]
        field, k = "residual_z", 6
    else:
        return None, [], None, None
    if not use:
        return None, [], None, None
    z = mean(r[field] for r in use)
    shrink = len(use)/(len(use)+k) * (.8 + .2*min(1, nhl_gp/410))
    return round(clip(6*z*shrink, -4, 4)), use, z, shrink


def render(src, career, effects, contexts, notes, usage):
    refs = defaultdict(list)
    for r in notes:
        for metric in r["topics"].split("|"):
            refs[r["staff_id"], metric].append(r)
    old = {(r["staff_id"], r["metric"]): r for r in read(src/"StaffProfileEvidence.csv")}
    profiles, evidence = [], []
    for coach, c in sorted(career.items()):
        history = [r for r in contexts if r["staff_id"] == coach]
        gp = int(c["nhl_gp"])
        require(0 <= len(history)*82 <= gp, coach)
        profile = dict(staff_id=coach, as_of=LIMIT, assessment_type="research_estimate_v2",
                       confidence="low")
        methods = Counter()
        for metric in (*METRICS, "player_interaction"):
            samples = effects[coach, metric]
            delta, n, z, shrink = summarize(metric, samples)
            used_deployment = False
            if delta is None and metric in GROUPS:
                extra = usage[coach, metric]
                fallback = summarize(metric, extra, usage=True)
                if fallback[0] is not None:
                    delta, n, z, shrink = fallback
                    samples = extra
                    used_deployment = True
            terms = sorted({f"{t}-{s}" for _, s, t, _, _ in samples})
            reports = refs[coach, metric]
            emph = report_delta(reports)
            sources = []
            team = []
            conf = "low"
            if delta is not None:
                method = ("deployment_only" if used_deployment else "paired_development" if metric in GROUPS else
                          "paired_pressure" if metric == "forecheck" else "paired_style")
                sources += ["StaffTerms", "Players", "SeasonStats", "AdvancedStats"]
                if method == "paired_style" and n >= 18 and len(terms) >= 2:
                    conf = "medium_proxy"
            else:
                d, team, team_z, team_shrink = team_signal(metric, history, gp)
                if d is not None:
                    method = "rush_suppression" if metric == "neutralZone" else "roster_change_residual"
                    terms = [f"{r['club']}-{r['season']}" for r in team]
                    delta, z, shrink = d, team_z, team_shrink
                    sources += ["StaffTeamContext", "StaffCareer"]
                elif emph is not None:
                    method, delta = "reported_emphasis", emph
                    conf = "low_report"
                elif metric != "player_interaction":
                    method, delta, conf = "neutral_prior", 0, "none"
                    sources += ["CoachCard.Baseline"]
                else:
                    method, conf = "no_estimate", "none"
            if emph is not None:
                sources += ["StaffObservations"]
                if method != "reported_emphasis":
                    # Preference and team proxies are correlated. Never add their points.
                    delta = round(.7*delta + .3*emph)
                    method += "_with_report"
            value = None if delta is None else BASELINE + delta
            profile[metric] = value
            if metric in METRICS:
                methods[method] += 1
            base = old[coach, metric]
            previous = base.get("v1_score", base["score"])
            previous_method = base.get("v1_method", base["method"])
            evidence.append(dict(staff_id=coach, metric=metric, score=value, method=method,
                                 players=len({x[0] for x in samples}), player_pairs=0 if used_deployment else len(samples),
                                 terms="|".join(terms), effective_n=round(n,4),
                                 adjusted_z=None if z is None else round(z,5),
                                 shrinkage_weight=None if shrink is None else round(shrink,5),
                                 reports=len(reports), as_of=LIMIT, reliability=conf,
                                 source_tables="|".join(sources), team_seasons=len(team),
                                 deployment_samples=len(samples) if used_deployment else 0,
                                 v1_score=previous, v1_method=previous_method,
                                 input_class="reported" if method == "reported_emphasis" else
                                   "prior" if method == "neutral_prior" else "missing" if value is None
                                   else "team_proxy" if team else "usage_proxy" if used_deployment else "paired_proxy",
                                 observation_urls="|".join(sorted({r["source_url"] for r in reports}))))
        styles = [profile[k] for k in METRICS[:4]]
        overall = round(.45*max(styles) + .25*mean(styles) + .15*profile["communication"]
                        + .15*mean(profile[k] for k in GROUPS))
        supported = {e["metric"] for e in evidence[-11:] if e["input_class"] != "prior"}
        profile.update(estimated_keys=10, evidence_keys=10-methods["neutral_prior"],
                       baseline_keys=methods["neutral_prior"], overall_estimate=overall,
                       top_styles="|".join(k for k in METRICS[:4] if profile[k] == max(styles)
                                          and k in supported),
                       nhl_career_gp=gp, full_nhl_seasons_in_model=len(history),
                       career_points_pct=float(c["points_pct"]) if gp else None,
                       playoff_record=f"{c['playoff_w']}-{c['playoff_l']}" if gp else None,
                       residual_mean=round(mean(r["residual"] for r in history),6) if history else None,
                       import_review=1)
        profiles.append(profile)
    # Keep the historical AHL post separate for coaches with no NHL games as head coach.
    ahl = read(src/"StaffAhlHead.csv")
    for profile in profiles:
        rows = [r for r in ahl if r["staff_id"] == profile["staff_id"]]
        profile["ahl_sample_gp"] = sum(int(r["gp"]) for r in rows) if rows else None
        profile["ahl_sample_pts_pct"] = (round(sum(int(r["points"]) for r in rows)/
                                                (2*profile["ahl_sample_gp"]),6) if rows else None)
    return profiles, evidence


def validate(profiles, evidence, contexts, notes, full):
    ids = {x["staff_id"] for x in profiles}
    require(len(profiles) == len(ids) == 39, "staff identities")
    require(len(evidence) == 429 and len({(e["staff_id"],e["metric"]) for e in evidence}) == 429,
            "evidence uniqueness")
    audit = {(e["staff_id"],e["metric"]): e for e in evidence}
    for p in profiles:
        key = p["staff_id"]
        require(p["estimated_keys"] == p["evidence_keys"]+p["baseline_keys"] == 10, key)
        for k in METRICS:
            e = audit[key, k]
            require(p[k] == e["score"] and 67 <= p[k] <= 83 and e["reliability"], (key,k))
            if e["input_class"] == "prior":
                require(e["score"] == 75 and e["reports"] == 0 and e["reliability"] == "none", e)
            if k in ("dialogue","communication"):
                require(e["input_class"] in ("prior","reported"), e)
            if k == "dialogue" and e["reports"]:
                require(any(n["staff_id"] == key and "dialogue" in n["topics"].split("|") for n in notes), e)
        require(67 <= p["overall_estimate"] <= 83, key)
    require(len(contexts)==96 and sum(x["staff_id"] is not None for x in contexts)==70, "team seasons")
    for x in contexts:
        require(x["event_date"] <= LIMIT and x["staff_id"] == full.get((x["club"],x["season"])), x)
        require(abs(x["points_pct"]-sum(x[k] for k in
                    ("loo_mean","roster_component","units_component","residual"))) < 1e-6, "decomposition")
        require(all(0 <= x[k] <= 1 for k in ("goalie_prior_coverage","skater_prior_coverage",
                                             "same_single_club_share")), x)
        require(x["source_url"].startswith("https://"), x)
    for r in notes:
        require(r["staff_id"] in ids and r["event_date"] <= LIMIT and r["published_at"] <= LIMIT
                and r["source_url"].startswith("https://"), r)


def build(src, dst):
    require(src.resolve() != dst.resolve(), "use a different output directory")
    dst.mkdir(parents=True, exist_ok=True)
    full={(r["club"],r["season"]): r["staff_id"] for r in read(src/"StaffTerms.csv") if r["gp"]=="82"}
    career={r["staff_id"]: r for r in read(src/"StaffCareer.csv")}
    require(set(career) == {r["staff_id"] for r in read(src/"Coaches.csv")}, "coach keys")
    def bykey(name):
        rows = regular(src, name)
        index = {(r["nhl_id"],r["season"]):r for r in rows}
        require(len(index) == len(rows), f"duplicate observation in {name}")
        return index
    advanced, season_stats, goalies = [bykey(n) for n in ("AdvancedStats","SeasonStats","GoalieStats")]
    contexts = context(src, full, advanced, goalies)
    data, cut = observations(src, season_stats, advanced)
    effects = paired(data, cut, full)
    notes = read(src/"StaffObservations.csv")
    extra = read(HERE/"observations.csv")
    notes.extend(r for r in extra if r not in notes)
    profiles, evidence = render(src, career, effects, contexts, notes, deployment(data, cut, full))
    validate(profiles, evidence, contexts, notes, full)
    for name, rows in (("CoachSkills",profiles),("StaffProfileEvidence",evidence),
                       ("StaffObservations",notes),("StaffTeamContext",contexts)):
        write(dst, name, rows)
    checks = [e for e in evidence if e["metric"] in METRICS]
    print("G8.1.2 coach estimates", len(checks), "skater seasons", len(data),
          "reports",len(notes),"context",len(contexts))
    print("Evidence:", dict(Counter(r["input_class"] for r in checks)))
    print("Coverage by metric:",dict(Counter(r["metric"] for r in checks if r["input_class"]!="prior")))
    print("Confidence:", dict(Counter(r["reliability"] for r in checks)))
    print("V1 present:",sum(bool(r["v1_score"]) for r in checks),
          "new with evidence:",sum(not r["v1_score"] and r["input_class"]!="prior" for r in checks),
          "all ten with evidence:",sum(p["evidence_keys"] == 10 for p in profiles))
    for component in ("loo_mean","roster_component","units_component"):
        cols = ("loo_mean","roster_component","units_component")
        err = [abs(c["points_pct"] - sum(c[v] for v in cols[:cols.index(component)+1])) for c in contexts]
        print("Descriptive mean absolute error through",component,round(mean(err),5))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: python build.py <v1_csv> <output_csv>")
    build(Path(sys.argv[1]), Path(sys.argv[2]))
