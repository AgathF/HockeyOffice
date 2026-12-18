"""Convert identified in-person measurements from The Hockey Writers to local metric records."""
from collections import Counter
import csv
from datetime import date
from pathlib import Path
import re
import statistics
import unicodedata


ROOT = Path(__file__).resolve().parent


def read(path):
    with (ROOT / path).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def canon(name):
    name = name.lower().replace("ø", "o").replace("ł", "l")
    return re.sub("[^a-z]", "", unicodedata.normalize("NFKD", name))


picks = read("../draft/picks.csv") + read("../draft/archive.csv")
result = []
source_records = read("cache/combine.csv")
# The request to credit The Hockey Writers and link each source applies to every export.
aliases = {
    (2023, "Cameron Allen"): "Cam Allen",
    (2023, "Michael Hrabel"): "Michael Hrabal",
    (2023, "Gabriel Perreault"): "Gabe Perreault",
    (2023, "William Smith"): "Will Smith",
    (2024, "Oliver Josephson"): "Ollie Josephson",
    (2024, "Anthony AJ Spellacy"): "Anthony Spellacy",
    (2024, "Eric EJ Emery"): "EJ Emery",
    (2024, "Trevor Connolly"): "Trevor Connelly",
    (2025, "Viktor Eklund"): "Victor Eklund",
    (2025, "Simon (Haoxi) Wang"): "Haoxi Wang",
    (2025, "Benjamin Kindel"): "Ben Kindel",
    (2026, "Casey Murtyn"): "Casey Mutryn",
    (2026, "Ilya Morozov"): "Ilia Morozov",
    (2026, "Jeffrey (JP) Hurlbert"): "JP Hurlbert",
    (2026, "Thomas Bleyl"): "Tommy Bleyl",
    (2026, "Benjamin Macbeath"): "Ben Macbeath",
}
for r in source_records:
    y = int(r["year"])
    name = aliases.get((y, r["name"]), r["name"])
    match = [p for p in picks if int(p["year"]) == y and canon(p["first_name"] + p["last_name"]) == canon(name)]
    if not match:
        # Undrafted invitees, different selection year, unresolved spelling.
        continue
    assert len(match) == 1, (name, y)
    p = match[0]
    assert date.fromisoformat(r["published_at"]) < date.fromisoformat(p["event_date"]) <= date(2026, 8, 1)
    assert r["source_url"].startswith(f"https://thehockeywriters.com/{y}-nhl-combine-")
    assert p["nhl_id"] in p["player_url"]
    cm = round((int(r["feet"]) * 12 + float(r["inches"])) * 2.54)
    kg = round(float(r["lbs"]) * .45359237)
    assert 155 <= cm <= 215 and 55 <= kg <= 125
    result.append(dict(nhl_id=p["nhl_id"], height_cm=cm, weight_kg=kg,
                       published_at=r["published_at"], retrieved_at="2026-12-18", source_url=r["source_url"]))

assert len(result) == len({r["nhl_id"] for r in result})
with (ROOT / "../local/draft_measurements.csv").open("w", encoding="utf-8", newline="") as stream:
    writer = csv.DictWriter(stream, fieldnames=result[0], lineterminator="\n")
    writer.writeheader()
    writer.writerows(sorted(result, key=lambda r: r["nhl_id"]))
print("The Hockey Writers", len(result), dict(Counter(r["published_at"] for r in result)))

def quantiles(data, field):
    ordered = sorted(row[field] for row in data)
    if not ordered:
        return {f"{field}_{key}": "" for key in ("p10", "p50", "p90")}
    values = {}
    for k in (10, 50, 90):
        i, fraction = divmod((len(ordered) - 1) * k, 100)
        delta = ordered[i + 1] - ordered[i] if fraction else 0
        values[f"{field}_p{k}"] = round(ordered[i] + delta * fraction / 100, 1)
    return values


measurements = {r["nhl_id"]: r for r in result}
for p in picks:
    p["role"] = p["position"] if p["position"] in ("D", "G") else "F"
    p["sample"] = "all"
aggregates = []
for field in ("sample", "year", "role", "round"):
    for key in sorted({p[field] for p in picks}):
        pool = [p for p in picks if p[field] == key]
        sample = [measurements[p["nhl_id"]] for p in pool if p["nhl_id"] in measurements]
        source_links = sorted({v["source_url"] for v in sample})
        coef = statistics.correlation([r["height_cm"] for r in sample],
                                      [r["weight_kg"] for r in sample]) if len(sample) >= 10 else None
        aggregates.append(dict(dimension=field, bucket=key, selected=len(pool), measured=len(sample),
                               coverage=round(len(sample) / len(pool), 5),
                               **quantiles(sample, "height_cm"), **quantiles(sample, "weight_kg"),
                               height_weight_corr=round(coef, 5) if coef is not None else "",
                               attribution="The Hockey Writers, Mark Scheig", source_links="|".join(source_links)))
with (ROOT / "combine.csv").open("w", encoding="utf-8", newline="") as stream:
    writer = csv.DictWriter(stream, fieldnames=aggregates[0], lineterminator="\n")
    writer.writeheader()
    writer.writerows(aggregates)
