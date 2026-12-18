"""NHL Central Scouting pre-draft observations. No ranks used in the model."""
import csv
import hashlib
import re
import unicodedata
from collections import defaultdict
from datetime import datetime
from pathlib import Path

from . import ROOT

DATA = ROOT / "Research-NHL-v2/research/nhl/local/NHL-Opening-v2/exports/csv"
LOCAL = Path(__file__).parent / "local"
FACTS = LOCAL / "prospects.csv"
EXPECTED = "c74b16de82e5d66e6e4c26b55cb8a9e254ce0cd72d6641785f28541e43dfffaf"
INPUTS = {
    "Draft": "1266333832fb0c9209a01b3a85305822093c91af4e58b5498aedab3c504d934c",
    "Prospects": "ae243a91fa4ef826717c1d4f93bbb23ba43b39d7247e216eea25e9921e863d9e",
}
PUBLICATIONS = {2023: (16970, 18), 2024: (17924, 16), 2025: (18876, 15), 2026: (19700, 16)}
REPORTS = {}
for year, (key, day) in PUBLICATIONS.items():
    for region in ("NA", "ITL"):
        for role, suffix in (("Skaters", ""), ("Goalies", "G")):
            url = (f"https://media.nhl.com/site/vasset/public/attachments/{year}/04/{key}/"
                   f"{year}%20NHL%20CS%20Final%20Rankings%20-%20{region}%20{role}.pdf")
            REPORTS[f"{year}{region}{suffix}"] = url, f"{year}-04-{day:02d}"

NAMES = {
    "SWEDEN": "SHL", "SWEDEN-2": "HockeyAllsvenskan", "FINLAND": "Liiga",
    "RUSSIA": "KHL", "RUSSIA-2": "VHL", "RUSSIA-JR.": "MHL",
    "BIG10": "NCAA", "H-EAST": "NCAA", "ECAC": "NCAA", "CCHA": "NCAA", "NCHC": "NCAA",
}
# Specific spelling variants in the same report. The birth date, hand and role must still match.
SPELLING = {
    "8484476": ("SUSUYEV", "NIKITA"), "8484140": ("ALLEN", "CAMERON"),
    "8484987": ("SILAYEV", "ANTON"), "8484842": ("ZELLERS", "WILLIAM"),
    "8485564": ("KOBLAR", "TINUS"), "8485438": ("KUCHARCIK", "MATOUS"),
    "8485588": ("KLYVO", "MADS"), "8485354": ("WANG", "SIMON"),
    "8485650": ("LANE", "AIDAN"), "8486049": ("HURLBERT", "JEFFREY"),
    "8486026": ("BLEYL", "THOMAS"), "8486064": ("MACBEATH", "BENJAMIN"),
    "8486240": ("BOURQUE", "LOUIS"), "8486326": ("TAAMU", "ALOFA"),
    "8484848": ("EMERY", "ERIC"), "8484789": ("JOSEPHSON", "OLIVER"),
    "8485573": ("GONCHAR", "ARTEM"), "8485684": ("SHARPE", "WILL"),
}
COLUMNS = ["id", "report", "league", "gp", "goals", "assists", "pim",
           "minutes", "gaa", "shutouts", "savePct"]


def norm(name):
    return re.sub("[^A-Z]", "", unicodedata.normalize("NFKD", name.upper()))


def group(pos):
    return pos if pos in {"G", "D"} else "F"


def candidates():
    def read(name):
        path = DATA / (name + ".csv")
        if hashlib.sha256(path.read_bytes()).hexdigest() != INPUTS[name]:
            raise ValueError(f"{name} version mismatch")
        with path.open(encoding="utf-8-sig", newline="") as stream:
            return list(csv.DictReader(stream, delimiter=";"))
    # Presence of a prior NHL performance is tested only at the August 2026 cutoff.
    ids = {x["nhl_id"] for x in read("Prospects")
           if x["as_of"] == "2026-08-01" and x["nhl_regular_gp_observed"] == "0"}
    return {d["nhl_id"]: d for d in read("Draft") if d["nhl_id"] in ids
            and d["event_date"] and d["event_date"] <= "2026-08-01"}


def parse_pdf(file):
    """Optional offline reconstruction from local official reports. Read visual table lines."""
    import pdfplumber
    name = r"^\s*\d+\s+([A-ZÀ-Ž. '-]+),\s+([A-ZÀ-Ž.'-]+)\s+[^,]+?\s+([^,\s]+)\s+"
    dob = r"(\d{1,2}-[A-Za-z]{3}-\d{4})\s+[^,]*?lbs\s*\*?\s*"
    stats = r"([LR])\s+(\d+)\s+(\d+)\s+([\d.]+)\s+(\d+)\s+(\.\d{3})" if file.stem.endswith("G") else (
        r"([A-Z/]+)\s+([LR])\s+(\d+)\s+(\d+)\s+(\d+)\s+(\d+)\s+(\d+)")
    with pdfplumber.open(file) as document:
        for page in document.pages:
            for line in page.extract_text().splitlines():
                match = re.match(name + dob + stats, line.replace("’", "'"))
                if match:
                    row = list(match.groups())
                    if file.stem.endswith("G"):
                        row.insert(4, "G")
                    yield row


def inputs(folder, code):
    path = folder / (code + ".txt")
    if path.exists():
        with path.open(encoding="utf-8-sig", newline="") as stream:
            yield from csv.reader(stream, delimiter=";")
    else:
        yield from parse_pdf(folder / (code + ".pdf"))


def extract(folder):
    index = defaultdict(list)
    for code in REPORTS:
        for ln, fn, lg, dob, pos, hand, gp, a, b, c, d in inputs(folder, code):
            date = datetime.strptime(dob, "%d-%b-%Y").date().isoformat()
            if int(gp) < 1:
                continue
            if pos == "G":
                if int(a) <= 0 or int(c) > int(gp):
                    continue
                facts = dict(minutes=int(a), gaa=float(b) or None,
                             shutouts=int(c), savePct=float(d) or None)
            else:
                if int(a) + int(b) != int(c):
                    continue
                facts = dict(goals=int(a), assists=int(b), pim=int(d))
            key = code[:4], date, norm(ln), norm(fn), group(pos), hand
            index[key].append(dict(report=code, league=lg, gp=int(gp), **facts))
    for pid, row in sorted(candidates().items()):
        ln, fn = SPELLING.get(pid, (norm(row["last_name"]), norm(row["first_name"])))
        key = row["year"], row["birth_date"], ln, fn, group(row["position"]), row["shoots_catches"]
        matches = index.get(key, [])
        if len(matches) == 1:
            yield dict(id="nhl"+pid, **matches[0])


def rebuild(folder):
    data = list(extract(Path(folder)))
    if not data:
        raise ValueError("No matching prospects")
    LOCAL.mkdir(exist_ok=True)
    file = LOCAL / "prospects.review.csv"
    with file.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=COLUMNS, delimiter=";", lineterminator="\n")
        writer.writeheader()
        writer.writerows(data)
    print(file.name, len(data), hashlib.sha256(file.read_bytes()).hexdigest())


def load():
    if hashlib.sha256(FACTS.read_bytes()).hexdigest() != EXPECTED:
        raise ValueError("prospect observation version mismatch")
    seen, people, result = set(), candidates(), []
    with FACTS.open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream, delimiter=";"):
            key = row["id"]
            code = row["report"]
            url, published = REPORTS[code]
            p = people[key.removeprefix("nhl")]
            if key in seen or int(code[:4]) != int(p["year"]) or published > "2026-08-01":
                raise ValueError(f"duplicate or invalid prospect {key}")
            seen.add(key)
            goalie = p["position"] == "G"
            if goalie != code.endswith("G") or int(row["gp"]) <= 0:
                raise ValueError(f"bad observation {key}")
            item = dict(id=key, season=int(p["year"])-1, gp=int(row["gp"]), source=url,
                        observedLeague=NAMES.get(row["league"], row["league"]),
                        published=published, retrieved="2026-12-18", stage="draft_snapshot")
            if goalie:
                item.update(seconds=60 * int(row["minutes"]), shutouts=int(row["shutouts"]))
                for field in ("savePct", "gaa"):
                    if row[field]:
                        item[field] = float(row[field])
            else:
                item.update({k: int(row[k]) for k in ("goals", "assists", "pim")})
            result.append(item)
    return result


if __name__ == "__main__":
    import sys
    rebuild(sys.argv[1] if len(sys.argv) > 1 else LOCAL / "input")
