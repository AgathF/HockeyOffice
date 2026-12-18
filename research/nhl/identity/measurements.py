"""Legacy adult measurements, selected only through audited crosswalk entries."""
import csv
from collections import Counter
from datetime import date
from urllib.parse import urlparse

from link import HERE, REPO, rows

LOCAL = HERE.parent / "local"
SOURCES = {
    "KHL": ("PlayerMeasurements.csv", "heightCm", "weightKg", "source"),
    "VHL": ("VhlReserve.csv", "height", "weight", "source"),
    "FA": ("AgentPool.csv", "cm", "kg", "profile"),
}
FIELDS = ("nhl_id", "existing_id", "height_cm", "weight_kg", "source_url", "event_date", "published_at",
          "retrieved_at", "basis", "legacy_file", "legacy_url", "check_url", "season")


def build():
    people = {r["nhl_id"]: r for r in rows(HERE / "crosswalk.csv")}
    evidence = rows(HERE / "measurement_checks.csv")
    if len({r["nhl_id"] for r in evidence}) != len(evidence):
        raise ValueError("Duplicate evidence")
    by_pool = {pool: {r["id"]: r for r in rows(REPO / spec[0], ";")} for pool, spec in SOURCES.items()}
    league = {r["id"]:r["name"] for r in rows(REPO / "LeaguePlayers.csv", ";")}
    for check in evidence:
        i = check["nhl_id"]
        p = people[i]
        ident, pool = p["existing_id"], p["pool"]
        filename, height, weight, url = SOURCES[pool]
        r = by_pool[pool][ident]
        if (p["evidence"] != "dob_equal" or p["birth_date"] != check["birth_date"]
                or p["birth_date"] > "2026-08-01" or ident != check["existing_id"]
                or p["name_ru"] != r["name"] or not urlparse(r[url]).hostname):
            raise ValueError(f"{i}: identity or source mismatch")
        if pool == "KHL":
            if league.get(ident) != r["name"]:
                raise ValueError(f"{i}: league ID mismatch")
        elif r["birth"] != p["birth_date"][:4]:
            raise ValueError(f"{i}: birth year mismatch")
        for field in ("event_date", "published_at"):
            if check[field] and date.fromisoformat(check[field]) > date(2026, 8, 1):
                raise ValueError(f"{i}: future source")
        if check["season"] and check["season"] > "20252026":
            raise ValueError(f"{i}: future season")
        if check["check_url"] and not urlparse(check["check_url"]).hostname:
            raise ValueError(f"{i}: invalid check URL")
        basis = check["basis"]
        source = check["check_url"] or r[url]
        pair = r[height], r[weight]
        if basis == "confirmed_pair":
            if pair != (check["checked_cm"], check["checked_kg"]) or not check["check_url"]:
                raise ValueError(f"{i}: original measurements changed")
        elif basis == "historical_pair":
            if not check["check_url"]:
                raise ValueError(f"{i}: missing historical URL")
            pair = check["checked_cm"], check["checked_kg"]
        elif basis == "unresolved":
            pair = "", ""
        else:
            raise ValueError(basis)
        if basis != "unresolved" and not (150 <= int(pair[0]) <= 225 and 50 <= int(pair[1]) <= 155):
            raise ValueError(f"{i}: unit or range error")
        yield dict(nhl_id=i, existing_id=ident, height_cm=pair[0], weight_kg=pair[1], source_url=source,
                   event_date=check["event_date"], published_at=check["published_at"],
                   retrieved_at=check["retrieved_at"], basis=basis, legacy_file=filename, legacy_url=r[url],
                   check_url=check["check_url"], season=check["season"])


if __name__ == "__main__":
    result = list(build())
    LOCAL.mkdir(exist_ok=True)
    target = LOCAL / "legacy_measurements.csv"
    with target.open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, fieldnames=FIELDS, lineterminator="\n")
        writer.writeheader()
        writer.writerows(result)
    if rows(target) != result:
        raise ValueError("Round-trip error")
    print(len(result), "legacy measurements", dict(Counter(r["basis"] for r in result)))
