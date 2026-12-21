"""Read the isolated RC7 day-zero export. Never start, save or modify the game."""
import csv
import hashlib
import json
import math
import re
from base64 import b64decode
from collections import defaultdict
from decimal import Decimal
from pathlib import Path
from xml.etree import ElementTree
from zipfile import ZipFile

D = Path(__file__).resolve().parents[1]
H = D.parents[2]
L = D / "local"
RC = H / "Work-042-RC7-Skills"
V6 = H / "Research-PlayerSkills-v6/research/skills6/local/tables"
V5 = H / "Research-PlayerSkills-v5/research/skills5/local"
SRC = H / "Research-PlayerSources-v3/research/sources3/local"
FIELDS = ("id rating source pool team position model marks grades base adjusted weight opening overall peak room recovery "
          "recoveryGrade history age season tactic roles wage term contact decision birth country map catches shoots").split()
PREVIOUS = {"F": ("C", "finisher", "forecheck", "transition", "wing"),
            "D": ("shutdown", "point", "transition"), "G": ("G_load", "G_PK", "G_solo")}
INPUTS = set()


def read(path, sep=","):
    INPUTS.add(path)
    with path.open(encoding="utf-8-sig", newline="") as src:
        yield from csv.DictReader(src, delimiter=sep)


def rows(root, name):
    path = root / (name + ".jsonl")
    INPUTS.add(path)
    with path.open(encoding="utf-8-sig") as src:
        yield from map(json.loads, src)


def index(it, field="rating_id"):
    result = {}
    for r in it:
        k = r[field]
        assert k not in result, k
        result[k] = r
    return result


def write(folder, name, data, fields=None):
    folder.mkdir(exist_ok=True, parents=True)
    file = folder / (name + ".csv")
    with file.open("w", newline="", encoding="utf-8-sig") as out:
        writer = csv.DictWriter(out, fieldnames=fields or list(data[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(data)


def seal(folder):
    with (folder / "inputs.sha256").open("w", encoding="utf-8", newline="\n") as out:
        for path in sorted(INPUTS):
            with path.open("rb") as f:
                out.write(hashlib.file_digest(f, "sha256").hexdigest() + "  " + path.relative_to(H).as_posix() + "\n")


# WageCurve41, Value41, Honours42. Public -1 observer at opening, no revealed attributes.
def market(ovr,age,pos,years):
    x = (max(66, min(91, ovr)) - 79) / 5
    y = max(18,min(40, age))
    log = (3.5135226143357614 + 0.4703824593511976 * x
           - 0.1341707208387317 * max(0, x)
           + 0.6582488657843191 * min(0, y - 26) / 5
           + 0.3127176000998170 * min(5, max(0, y - 26)) / 5
           - 0.2511818931007038 * max(0, y - 31) / 5)
    if pos=='G': log-=0.0524175614218179 + 0.2194531408736393 * x
    if pos=='D': log-=0.0676918501033611 + 0.0431402813252209 * x
    if ovr<66: log+=0.0940764918702395 * (ovr-66)
    if ovr>91: log+=0.0233517195277453 * (ovr-91)
    cup=sum(.052*.55**max(0,2026-year) for year in years)
    trophies=min(.2,cup*(1-min(.35, max(0,age-30)*.035)))
    return min(210, max(1, round(max(1,math.exp(log))*950/950*(1+trophies))))


def curves():
    # Match each key with the exact RC7 family. No simulation or age recalibration.
    src = RC / "Development33.cs"
    INPUTS.add(src)
    code = src.read_text(encoding="utf-8-sig").split("internal static Curve33 Curve(")[1].split("default:")[0]
    return {key: family for terms, family in re.findall(r'([^;]+)return Curve33\.(\w+);', code)
            for key in re.findall(r'case "([^"]+)"', terms)}


def can_train(family, f):
    # Growth343.CanPay343, Development33.AgeRate. Only the strict > -.8 gate is needed.
    peak = f["peak"]
    physical = peak + int((f["fitness"] - 72) / 8)
    pivot, speed = {"Burst": (physical, .39), "Motor": (physical + 1, .27), "Power": (physical + 2, .24),
                    "Craft": (peak + 2, .19), "Reading": (peak + 5, .11), "Mind": (peak + 7, .075)}[family]
    delta = f["season"] - pivot
    if delta <= 0:
        return True
    wear = min(1.65, max(.7, 1 - (f["fitness"] - 72) / 95)) if family in ("Burst", "Power", "Motor") else 1
    return speed * delta * delta / (3 + delta) * wear < .8


def load_fixture():
    check = RC / "artifacts/check"
    baseline = index(rows(V6, "Ratings6"))
    phys = index(rows(V6, "Physiology6"))
    potential = index(r for r in rows(V5, "Potential51") if r["id"] == r["rating_id"] and r["rating_id"] in baseline)
    assert len(baseline) == 2428 and baseline.keys() == phys.keys() == potential.keys()
    assert sum(r["id"] != k for k, r in baseline.items()) == 15
    INPUTS.add(check / "loaded.tsv")
    with (check / "loaded.tsv").open(encoding="utf-8-sig") as src:
        loaded = index((dict(zip(FIELDS, line.rstrip("\r\n").split("\t"), strict=True)) for line in src), "id")
    club = index((r for r in loaded.values() if r["rating"] in baseline), "rating")
    assert club.keys() == baseline.keys()
    winners = defaultdict(set)
    for x in read(RC / "CupWinners.csv", ";"):
        winners[x["id"]].add(int(x["cupYear"]))
    clubs = [r["club"] for r in read(RC / "LeagueClubs.csv", ";")]
    vhl = {int(r["id"]): r["name"] for r in read(RC / "VhlClubs.csv", ";")}
    clubs += [vhl[int(x["vhl"])] for x in sorted(read(RC / "Regions7.csv", ";"), key=lambda z: int(z["vhl"]))]
    # Only the existing RC7 verification fixture, not user careers.
    INPUTS.add(check / "opening.hcoop")
    with ZipFile(check / "opening.hcoop") as archive, archive.open("career.xml") as src:
        world = ElementTree.parse(src).getroot()
    assert world.get("ProfileSchema31") == "3" and world.findtext("Day") == "0" and world.findtext("SeasonYear") == "2026"
    assert all(len(world.find(t)) == 0 for t in ("Injuries", "Seasons5", "Series"))
    players = {x.findtext("Id"): x for pool in ("Players", "Farm", "Reserve82", "Youth41", "Independent41")
               for x in world.findall(pool + "/Player")}
    for k, f in club.items():
        r, pot, ph = baseline[k], potential[k], phys[k]
        player = players[f["id"]]
        profile = player.find("Profile31")
        origin = profile.find("Origin341")
        assert origin.get("RatingId") == k and origin.get("SourceId") == f["source"] == r["id"]
        assert profile.get("Points") == f["marks"] and f["model"] == profile.get("Model") == "PlayerSkills-v6/24-17/3"
        assert profile.get("Map") == f["map"] and player.findtext("Team") == f["team"]
        assert player.findtext("Wage") == f["wage"] and player.get("ContractEnd41") == f["term"]
        assert player.findtext("BirthYear") == f["birth"] and player.findtext("Position") == f["position"]
        assert player.get("LastHonour41") == "0" and len(player.find("CareerCups")) == 0
        assert origin.get("Used100343") == origin.get("Lost343") == player.findtext("RecoveryLoss") == "0"
        assert (r["shoots"] or "?") == (f["shoots"] or "?") and (r["catches"] or "?") == (f["catches"] or "?")
        assert (int(f["recovery"]), f["recoveryGrade"]) == (ph["value"], ph["grade"])
        for field in ("opening", "overall", "base", "adjusted", "weight", "peak", "age", "season", "room"):
            f[field] = int(f[field])
        for a, units, source in (("base", 1000, "Baseline1000"), ("adjusted", 1000, "Adjusted1000"),
                                 ("weight", 100000, "Weight100000")):
            assert f[a] == int(origin.get(source)) == round(Decimal(str(pot[a])) * units)
        assert f["peak"] == pot["peak"] and f["season"] == (pot["age"] if pot["age"] is not None else 36)
        assert f["room"] == max(0, f["adjusted"] - 10 * f["opening"])
        assert [r[s] for s in list(r)[10:]] == list(b64decode(f["marks"]))
        f["expected3"] = pot["expected3"] if pot["age"] is not None else None
        f["scores"] = {role: int(value) for role, value in (s.split("=") for s in f["roles"].split(","))}
        f["fitness"] = int(player.findtext("NaturalFitness"))
        f["channels"] = b64decode(profile.get("Original"))
        f["age_market"] = 2026 - int(f["birth"])
        f["cups"] = winners[f["id"]]
        assert f["age_market"] > 0
        f["market"] = market(f["overall"], f["age_market"], r["position"], f["cups"])
        assert f["market"] == int(player.find("Opening").get("MarketWage")), k
        # The contract holder may differ from the VHL affiliate. These labels are never keys.
        f["club"] = r["club"]
        if not f["club"]:
            team = int(f["team"])
            affiliate = int(player.findtext("AffiliateId"))
            f["club"] = vhl[affiliate] if affiliate > 0 and r["league"] == "VHL" else clubs[team]
    before = index(rows(V6, "Profiles6"))
    flags = {k for k, f in club.items() if bool(f["room"]) != (f["adjusted"] > round(before[k]["overall51"] * 100) * 10)}
    growth = index(read(RC / "artifacts/HockeyOffice-RC7-Growth.csv", ";"))
    assert flags == growth.keys() and len(flags) == 121
    for k, item in growth.items():
        assert int(Decimal(item["Остаток RC7"].replace(",", ".")) * 1000) == club[k]["room"]
    return club, baseline, before


def evaluate(folder, club, baseline, profiles, verify=False):
    """Rebuild scores using integer weights (including half-points) and RC7 rounding."""
    skills = defaultdict(dict)
    for x in rows(folder, "Skills6"):
        person = skills[x["rating_id"]]
        assert x["skill"] not in person
        person[x["skill"]] = (x["v6"], x["grade"])
    roles = defaultdict(dict)
    for x in rows(folder, "Roles6"):
        person = roles[x["rating_id"]]
        assert x["role"] not in person
        person[x["role"]] = x
    ratings = index(rows(folder, "Ratings6"))
    current = index(rows(folder, "Profiles6"))
    weights = index(rows(V6, "Weights6"), "role")
    doubled = {k: {s: int(2 * v) for s, v in json.loads(w["new"]).items()} for k, w in weights.items()}
    curves_by_key = curves()
    assert ratings.keys() == current.keys() == roles.keys() == skills.keys() == club.keys()
    assert sum(map(len, skills.values())) == 56501 and sum(map(len, roles.values())) == 38263
    result = {}
    for k, f in club.items():
        r, pr, old = ratings[k], current[k], baseline[k]
        pos, league = r["position"], r["league"]
        assert all(r[h] == old[h] for h in list(old)[:8])
        assert all(pr[h] == r[h] for h in ("id", "position", "league", "overall100", "overall"))
        keys = list(old)[10:]
        assert list(r)[10:] == keys and len(keys) == (17 if pos == "G" else 24)
        assert len(keys) == len(skills[k])
        assert all(1 <= r[s] <= 99 for s in keys)
        assert [skills[k][s] for s in keys] == list(zip([r[s] for s in keys], f["grades"], strict=True)), k
        if verify or pos == "G" or league == "VHL":
            assert r == old, k
        points = {s: r[s] for s in keys}
        points["g_recovery" if pos == "G" else "recovery"] = int(f["recovery"])
        scores, ranks = {}, {}
        for role, spec in weights.items():
            if pos not in spec["positions"]:
                continue
            w = doubled[role]
            total = sum(w.values())
            n = sum(points[s] * v for s, v in w.items())
            scores[role] = (200 * n + total) // (2 * total)
            ranks[role] = (20000 * n + total) // (2 * total)
            assert scores[role] == roles[k][role]["score100"], (k, role)
            assert spec["label"] == roles[k][role]["label"] and spec["kind"] == roles[k][role]["kind"]
            assert ranks[role] == round(roles[k][role]["v6"] * 10000), (k, role)
        assert scores.keys() == roles[k].keys() == f["scores"].keys()
        tactic = max((key for key in ranks if key.startswith("t_")), key=ranks.get)
        assert weights[tactic]["label"] == pr["tactic6"]
        assert scores[pos] == r["overall100"] and (scores[pos] + 50) // 100 == r["overall"]
        if verify:
            assert scores == f["scores"] and f["tactic"] == pr["tactic6"] and f["opening"] == scores[pos]
            assert f["overall"] == r["overall"] and pr["tactic6"] == profiles[k]["tactic6"]
        w = doubled[pos]
        total = sum(w.values())
        n = sum(points[s] * v for s, v in w.items())
        costs = {s: 10 * ((200 * (n + v) + total) // (2 * total) - scores[pos])
                 for s, v in w.items() if points[s] < 99 and v > 0}
        room = max(0, f["adjusted"] - 10 * scores[pos])
        usable = [v for s, v in costs.items() if v > 0 and can_train(curves_by_key[s], f)]
        result[k] = dict(points=tuple(r[s] for s in keys), keys=keys, block=r.get("shot_block"),
                         positioning=r.get("positioning"), stick=r.get("stick_check"),
                         score=scores[profiles[k]["role"]] / 100, scores=scores,
                         sport=weights[max(PREVIOUS[pos], key=ranks.get)]["label"], tactic=pr["tactic6"],
                         exact=scores[pos] / 100, overall=r["overall"], level=scores[pos],
                         market=market(r["overall"], f["age_market"], pos, f["cups"]),
                         room=room / 1000, minstep=min(costs.values()) / 1000 if costs else None,
                         canpay=int(room >= 10 and any(v <= room for v in usable)),
                         eligible_step=min(usable) / 1000 if usable else None)
    return result
