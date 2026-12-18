"""G3.4. Paired, descriptive league contrasts. No player ratings or future feeds."""
import csv
import hashlib
import math
import os
from collections import defaultdict
from pathlib import Path
from statistics import mean

ROOT = Path(os.environ.get("HO_DATA_ROOT", Path(__file__).resolve().parents[4]))
G31 = ROOT / "Data-G31-v2/private/baseline/snapshot"
SCALE = ROOT / "Research-NHL-v2/research/nhl/local/scale/v2"
SHA256 = {
    "observations.csv": "6fdb3e298417ebbe3e12120a9c35934c2a0b491ec1785302da85e0c3270de95e",
    "ScaleProfiles.csv": "a35ded37f2177411ecef8d7a6f18ddf6ef5bb8988f0e43e9e6e05beaf76c6e16",
    "ScaleTransitions.csv": "33531a7a071b95721c8bd20b770d985e78dfc53b5dd7cfd55889ecc85c724bb8",
}
EVENTS = ("goals", "assists", "shots", "hits", "blocks")
PER60 = tuple(x + "_per60" for x in EVENTS) + ("points_per60",)
METRICS = ("toi", "points_per_game") + PER60
NAMES = {
    "adjacent": "NHL-Opening-v2 / ScaleTransitions",
    "same": "G31 observations S25 + NHL-Opening-v2 / ScaleProfiles K25",
}
ORDER = {"NHL": 2, "KHL": 1, "VHL": 0}


def read(path):
    if hashlib.sha256(path.read_bytes()).hexdigest() != SHA256[path.name]:
        raise ValueError(f"{path.name}: unreviewed input version")
    with path.open(encoding="utf-8-sig", newline="") as stream:
        yield from csv.DictReader(stream, delimiter="," if path.name == "observations.csv" else ";")


def num(x):
    return float(x) if x not in ("", None) else None


def clip(x, a, b):
    return min(b, max(a, x))


def adjacent():
    """Only direct moves between requested leagues. Force metric sign to high minus low."""
    seen = set()
    for r in read(SCALE / "ScaleTransitions.csv"):
        y0, y1 = int(r["year_from"]), int(r["year_to"])
        if r["as_of"] != "2026-08-01" or y1 > 2025 or y1 != y0 + 1:
            raise ValueError("unexpected years")
        if not {r["league_from"], r["league_to"]} <= ORDER.keys():
            continue
        key = r["nhl_id"], y0
        if key in seen:
            raise ValueError(f"duplicate transition {key}")
        seen.add(key)
        sides = []
        for side in ["from", "to"]:
            a = {m: num(r[f"{m}_{side}"]) for m in METRICS + ("sv_pct", "gp", "context_ratio")}
            a["league"] = r[f"league_{side}"]
            a["minutes"] = a["gp"] * a["toi"] if a["toi"] else None
            sides.append(a)
        lo, hi = sorted(sides, key=lambda a: ORDER[a["league"]])
        yield r["nhl_id"], y0, y1, int(r["age_at_transition"]), r["position"], lo, hi


def same_season():
    """Link by historical player keys. Ignore club on the career start date."""
    khl, vhl, teams = {}, {}, defaultdict(list)
    for r in read(SCALE / "ScaleProfiles.csv"):
        if r["league"] != "KHL":
            continue
        if r["season"] != "20252026" or r["as_of"] != "2026-08-01":
            raise ValueError("unexpected KHL season")
        pid = r["player_key"]
        if pid in khl or not pid:
            raise ValueError("duplicate or empty KHL key")
        a = {m: num(r[m]) for m in PER60 + ("minutes",)}
        a.update(league="KHL", gp=float(r["games"]), toi=num(r["avg_minutes"]),
                 context_ratio=num(r["peer_ratio"]), position=r["position"], age=int(r["age"]))
        if a["position"] != "G":
            a["points_per_game"] = float(r["points"]) / a["gp"]
        else:
            a["sv_pct"] = 100 * float(r["save_fraction"])
        khl[pid] = a
    for r in read(G31 / "observations.csv"):
        if r["feed"] != "S25":
            continue
        if r["league"] != "VHL" or r["source_season"] != "2025/26" or r["precision"] != "season":
            raise ValueError("unexpected VHL season")
        pid = r["player_id"]
        minutes = float(r["seconds"]) / 60
        games = float(r["games"])
        if minutes <= 0 or games <= 0:
            continue
        a = dict(league="VHL", position=r["role"], gp=games, minutes=minutes,
                 toi=minutes / games, context_ratio=None, team=r["team"])
        if r["role"] == "G":
            if not num(r["shots"]) or num(r["saves"]) is None:
                continue
            a["sv_pct"] = 100 * float(r["saves"]) / float(r["shots"])
        else:
            pts = float(r["goals"]) + float(r["assists"])
            a.update(points_per_game=pts / games, points_per60=pts * 60 / minutes)
            for m in EVENTS:
                a[m + "_per60"] = float(r[m]) * 60 / minutes if r[m] else None
            teams[r["team"]].append((pid, pts, games))
        if pid:
            if pid in vhl:
                raise ValueError("duplicate VHL key")
            vhl[pid] = a
    avg = sum(p for team in teams.values() for _, p, _ in team) / sum(
        gp for team in teams.values() for _, _, gp in team)
    for pid in sorted(khl.keys() & vhl.keys()):
        lo, hi = vhl[pid], khl[pid]
        if lo["position"] != hi["position"]:
            raise ValueError("ambiguous position")
        peers = [(p, gp) for i, p, gp in teams[lo["team"]] if i != pid]
        games = sum(gp for _, gp in peers)
        if games >= 250 and len(peers) >= 10:
            lo["context_ratio"] = clip(sum(p for p, _ in peers) / games / avg, .75, 1.25)
        yield pid, 2025, 2025, hi["age"], hi["position"], lo, hi


def contrasts(pos, lo, hi):
    """The minutes vs rate decomposition is exact for each pair before rounding."""
    if pos == "G":
        if min(lo["minutes"], hi["minutes"]) >= 180:
            yield "sv_pct", hi["sv_pct"] - lo["sv_pct"], min(lo["minutes"], hi["minutes"], 1500) / 1500
        return
    if min(lo["gp"], hi["gp"]) < 5:
        return
    both = lo["minutes"] is not None and hi["minutes"] is not None
    if both and min(lo["minutes"], hi["minutes"]) < 60:
        return
    yield "points_per_game", hi["points_per_game"] - lo["points_per_game"], min(lo["gp"], hi["gp"], 30) / 30
    if not both:
        return
    w = min(lo["minutes"], hi["minutes"], 300) / 300
    for m in ("toi",) + PER60:
        if lo[m] is not None and hi[m] is not None:
            yield m, hi[m] - lo[m], w
    yield "ppg_with_toi", hi["points_per_game"] - lo["points_per_game"], w
    yield "ppg_usage", (hi["toi"] - lo["toi"]) * (hi["points_per60"] + lo["points_per60"]) / 120, w
    yield "ppg_rate", (hi["points_per60"] - lo["points_per60"]) * (hi["toi"] + lo["toi"]) / 120, w
    if lo["context_ratio"] and hi["context_ratio"]:
        def adjust(a):
            return a["points_per60"] / clip(a["context_ratio"], .75, 1.25) ** .25
        yield "points_per60_known_context", hi["points_per60"] - lo["points_per60"], w
        yield "points_per60_adjusted", adjust(hi) - adjust(lo), w


def estimate(samples):
    """Equal treatment of repeat players with reliability capped at one per person."""
    by_player = defaultdict(list)
    for pid, val, w, *_ in samples:
        by_player[pid].append((val, w))
    groups = []
    for group in by_player.values():
        sw = sum(w for _, w in group)
        groups.append((sum(x * w for x, w in group) / sw, max(w for _, w in group)))
    sw = sum(w for _, w in groups)
    center = sum(x*w for x, w in groups) / sw
    n = len(groups)
    eff = sw**2 / sum(w*w for _, w in groups)
    # Clustered sandwich SE, finite number of careers correction. No random resampling.
    se = math.sqrt(n / (n - 1) * sum((w*(x-center))**2 for x, w in groups)) / sw if eff >= 10 else None
    return dict(pairs=len(samples), players=n, effective_n=round(eff, 3),
                min_season=min(s[3] for s in samples), max_season=max(s[4] for s in samples),
                delta=round(center, 6), unweighted=round(mean(x for x, _ in groups), 6),
                lower95=round(center - 1.96 * se, 6) if se is not None else None,
                upper95=round(center + 1.96 * se, 6) if se is not None else None,
                support="limited" if eff < 10 else "descriptive")


def load():
    groups = defaultdict(list)
    for panel, source in [("same", same_season), ("adjacent", adjacent)]:
        for pid, y0, y1, age, pos, lo, hi in source():
            for metric, delta, weight in contrasts(pos, lo, hi):
                subsets = ["G"] if pos == "G" else ["S", pos, "U23" if age <= 22 else "23+"]
                if pos != "G" and lo["toi"] and hi["toi"]:
                    subsets.append("similar_usage" if abs(lo["toi"] - hi["toi"]) <= 2 else "changed_usage")
                for group in subsets:
                    key = (panel, lo["league"], hi["league"], group, metric)
                    groups[key].append((pid, delta, weight, y0, y1))
    output = []
    for (panel, lo, hi, group, metric), samples in sorted(groups.items()):
        stats = estimate(samples)
        if stats["players"] < 3 and group not in ("S", "G"):
            continue
        output.append(dict(panel=panel, reference=lo, comparison=hi, subgroup=group,
                           metric=metric, **stats, source=NAMES[panel], as_of="2026-08-01"))
    return output
