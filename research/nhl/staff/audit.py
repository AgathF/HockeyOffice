"""G8.1 staff crosswalk and checks. Requires Python 3.10+ and the pinned HockeyOffice tree."""
import csv
from collections import Counter
from datetime import date
import io
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
AS_OF = date(2026, 8, 1)
FIELDS = ("control", "transition", "forecheck", "neutralZone", "adaptability",
          "communication", "dialogue", "youth", "veterans", "stars")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(path, separator=","):
    with path.open(encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(f, delimiter=separator))
    require(rows and all(None not in row and None not in row.values() for row in rows), path)
    return rows


def inspect_staff():
    staff = read(HERE / "staff.csv")
    clubs = {r["club"] for r in read(HERE.parent / "clubs" / "clubs.csv")}
    require(len(clubs) == 32, "club codes")
    for role in ("head_coach", "general_manager"):
        require(Counter(r["club"] for r in staff if r["role"] == role)
                == Counter(clubs), f"non-unique or missing {role}")
    people = set()
    for r in staff:
        role, club, sid = r["role"], r["club"], r["staff_id"]
        require(club in clubs and r["source_url"].startswith("https://"), r)
        require(r["confidence"] in ("high", "medium"), r)
        require(date.fromisoformat(r["event_date"]) <= AS_OF, r)
        if role in ("head_coach", "general_manager"):
            require(r["source_url"] != r["check_url"] and
                    r["check_url"].startswith("https://www.nhl.com/") and
                    date.fromisoformat(r["check_published_at"]) <= AS_OF, r)
        if r["published_at"]:
            require(date.fromisoformat(r["published_at"]) <= date.fromisoformat(r["retrieved_at"]), r)
        if r["confidence"] == "medium":
            require(r["check_url"].startswith("https://"), r)
        if club == "DET" and role == "general_manager":
            require(r["status"] == "vacant" and not any((sid, r["name_en"], r["name_ru"])), r)
            continue
        require(r["status"] == ("acting" if role == "general_manager" and club == "COL" else "active"), r)
        require(sid.startswith("staff:nhl:") and sid not in people and r["name_ru"] and r["name_en"], r)
        people.add(sid)
    prizes = read(HERE / "honours.csv")
    unique = set()
    for r in prizes:
        key = (r["award"], r["season"])
        require(key not in unique and r["staff_id"] in people and r["club"] in clubs, r)
        unique.add(key)
        require(r["source_url"].startswith("https://") and
                date.fromisoformat(r["published_at"]) <= date.fromisoformat(r["retrieved_at"]), r)
        require(int(r["season"][4:]) == int(r["season"][:4])+1 <= AS_OF.year, r)
        require(not r["event_date"] or date.fromisoformat(r["event_date"]) <= AS_OF, r)
    return staff, prizes


def inspect_reserve():
    rows = read(HERE / "reserve.csv")
    require(len(rows) == len({r["nhl_id"] for r in rows}), "duplicate NHL ID")
    ahl = [r["ahl_id"] for r in rows if r["ahl_id"]]
    require(len(ahl) == len(set(ahl)), "duplicate AHL ID")
    for r in rows:
        require(0 < int(r["nhl_id"]) < 8484000, r)
        require(r["source_url"].startswith("https://") and r["id_source_url"].startswith("https://"), r)
        require(r["first_name"] and r["last_name"] and r["position"] in ("C", "L", "R", "D", "G"), r)
        require(r["shoots_catches"] in ("R", "L"), r)
        require(date.fromisoformat(r["birth_date"]) < AS_OF and r["birth_date"] == r["event_date"], r)
        if r["check_published_at"] and date.fromisoformat(r["check_published_at"]) > AS_OF:
            require(r["review_note"] == "converted_D_to_wing_2025_26", r)
        if r["height_cm"] or r["weight_kg"]:
            require(150 <= int(r["height_cm"]) <= 230 and 55 <= int(r["weight_kg"]) <= 140, r)
            require(r["measurement_url"].startswith("https://") and r["measurement_period"], r)
            require(r["measurement_period"] <= AS_OF.strftime("%Y%m%d"), r)
    return rows


def audit():
    staff, prizes = inspect_staff()
    heads = {r["legacy_club_ru"]: r for r in staff if r["role"] == "head_coach"}
    game = read(REPO / "OutsideCoaches.csv", ";")
    evidence = read(REPO / "CoachEvidence.csv", ";")
    require(tuple(evidence[0].keys())[1:11] == FIELDS, "CoachCard column order changed")
    names = [r["name"] for r in game + evidence]
    require(len(set(names)) == len(names), "duplicate game coach dictionary key")
    sources = {r["source_url"]: r for r in read(HERE / "legacy_sources.csv")}
    output = []
    for row in game:
        if row["league"] not in ("НХЛ", "NHL"):
            continue
        ref = heads[row["club"]]
        require(row["name"] == ref["name_ru"], (row["name"], ref["staff_id"]))
        skills = [int(x) for x in row["ratings"].split()]
        require(len(skills) == 10 and all(0 <= x <= 100 for x in skills), row)
        require(int(row["baseSalary"]) > 0 and row["experience"], row["name"])
        # HockeyOffice/CoachCard.cs. The first maximum wins a style tie.
        styles = skills[:4]
        score = round(0.45 * max(styles) + 0.25 * (sum(styles) / 4) +
                      0.15 * skills[5] + 0.15 * sum(skills[7:]) / 3)
        seen = [sources[url] for url in row["sources"].split("|")]
        require(any(s["reliable_for"] == "club_head_coach" for s in seen), row["name"])
        awards = Counter(p["award"] for p in prizes if p["staff_id"] == ref["staff_id"])
        output.append(dict(
            staff_id=ref["staff_id"], club=ref["club"], legacy_name=row["name"],
            legacy_club=row["club"], legacy_pair_match=1, legacy_source_count=len(seen),
            readable_source_count=sum(s["check_state"] == "readable" for s in seen),
            cup_wins_as_head=awards["Stanley_Cup"], jack_adams=awards["Jack_Adams"],
            assessment_type="legacy_game_only", assessment_confidence="low",
            legacy_base_salary=int(row["baseSalary"]), legacy_overall=score,
            primary_style=FIELDS[styles.index(max(styles))], style_tie=int(styles.count(max(styles)) > 1),
            **dict(zip(FIELDS, skills))
        ))
    require(len(output) == len(heads) == len(set(r["staff_id"] for r in output)) == 32, "missing coach")
    return sorted(output, key=lambda x: x["club"])


if __name__ == "__main__":
    data = audit()
    reserve = inspect_reserve()
    output = io.StringIO(newline="")
    writer = csv.DictWriter(output, fieldnames=data[0].keys(), lineterminator="\n")
    writer.writeheader()
    writer.writerows(data)
    path = HERE / "audit.csv"
    if "--write" in sys.argv:
        path.write_bytes(output.getvalue().encode("utf-8"))
    require(path.read_text(encoding="utf-8-sig") == output.getvalue(), "audit.csv drift")
    print("G8.1 staff OK,", len(data), "head coaches,", len(reserve), "reserve players")
    for key in ("legacy_overall", "dialogue", "communication", "youth", "stars", "veterans", "style_tie"):
        print(key, dict(Counter(r[key] for r in data)))
