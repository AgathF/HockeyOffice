"""Strict local join to the experiment G8.2 population, separate from player quality."""
import collections as C
import csv
import hashlib
import json
from pathlib import Path
import os

here = Path(__file__).resolve().parent
root = Path(os.environ.get("HO_DATA_ROOT", here.parents[2]))
out = here/"local"
out.mkdir(exist_ok=True)
v3 = root/"Research-PlayerSkills-v3/research/skills3"
stage = v3/"local/stage"
db = root/"Research-NHL-v3/research/nhl/local/NHL-Opening-v3"
raw = root/"Research-NHL-v2/research/nhl/local/skills"
tables = {r["name"]:r for r in json.loads((db/"manifest.json").read_text(encoding="utf-8-sig"))["tables"]}
quarantine = {"sim100041", "sim100254", "sim100386", "vhl44424"}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(name):
    path = db/"exports/csv"/(name+".csv")
    assert sha(path) == tables[name]["csv_sha256"], name
    with path.open(encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(f, delimiter=";"))
    assert len(rows) == tables[name]["rows"]
    return rows


def indexed(name):
    rows = read(name)
    d = {x["nhl_id"]: x for x in rows}
    assert len(d) == len(rows)
    return d


def source_file(name):
    row = next(r for r in read("V2Inputs") if r["file"]=="skills/"+name)
    path = raw/name
    assert sha(path) == row["sha256"]
    return path, row["source"]


def prior(name):
    with (stage/(name+".jsonl")).open(encoding="utf-8-sig") as f:
        for line in f:
            if "nhl" in line:
                r = json.loads(line)
                if r["id"].startswith("nhl"):
                    yield r


def write(name, rows, columns=None):
    rows = iter(rows)
    first = next(rows, None)
    if first is None and not columns:
        raise ValueError(f"No columns in {name}")
    path = out/(name+".csv")
    with path.with_suffix(".tmp").open("w", encoding="utf-8", newline="") as f:
        w = csv.DictWriter(f, fieldnames=columns or list(first), lineterminator="\n")
        w.writeheader()
        if first is not None:
            w.writerow(first)
            w.writerows(rows)
    path.with_suffix(".tmp").replace(path)


def scope():
    people = indexed("PlayerAvailability")
    roster = indexed("ProjectedSeasonRoster")
    rights = indexed("AugustRights")
    opening = indexed("OpeningRosterAugust")
    contracts = indexed("ContractObligations")
    blockers = {r["nhl_id"] for r in read("ImportBlockers") if r["severity"]=="hold"}
    identities = {x["nhl_id"]:x for x in prior("PlayerIdentity")}
    assert len(people) == 2328 and people.keys() == identities.keys()
    years = C.defaultdict(list)
    for r in prior("PlayerSeasons"):
        years[r["id"]].append(str(r["season"])+"_"+r["observedLeague"]+"_"+r["stage"])
    measured = {r["id"] for r in prior("PlayerTracking") if r["metric"]=="speed_kmh"}
    quality = C.defaultdict(C.Counter)
    for r in prior("SkillEvidence"):
        quality[r["id"]][r["category"]] += 1
    result = {}
    for key,p in people.items():
        t = identities[key]
        i = t["id"]
        assert i=="nhl"+key and p["as_of"]==t["as_of"]=="2026-08-01"
        assert p["person_id"]==t["person_id"] and p["birth_date"]==(t["birth"] or "")
        r = roster.get(key)
        a = rights.get(key, {})
        ufa = (p["state"]=="UFA" and not any(p[k] for k in ("club","organization","contract_owner",
                "actual_team","loan_status","rights_owner")) and p["outside_contract"]=="0" and
               key not in blockers and key not in contracts and a.get("rights_basis")=="unrestricted" and
               a["free_agent_status"]=="UFA" and not a["rights_owner"] and a["rights_url"] and
               all("1900-01-01" < a[f] < "2026-08-01" for f in ["rights_event_date","rights_published_at"]))
        if r:
            assert r["club"] == p["club"] == opening[key]["club"] == contracts[key]["club"] == a["rights_owner"]
            assert r["person_id"]==p["person_id"] and key not in blockers and not t["existing_id"]
            assert not p["actual_team"] and not p["loan_status"] and p["outside_contract"]=="0"
            assert p["state"]=="contract" and p["availability"]=="projected_only"
            assert p["camp_status"]=="projected_candidate" and r["confirmed_registration"]=="0"
        status = r["projected_group"] if r else "dated_UFA" if ufa else p["state"]
        result[i] = dict(id=i, rating_id=t["rating_id"], nhl_id=key, name_en=p["name_en"], name=p["name_ru"],
            position=t["position"], club=p["club"], status=status, scope=int(bool(r or ufa)),
            state=p["state"], is_prospect=p["is_prospect"], hold=int(key in blockers),
            quarantine=int(t["rating_id"] in quarantine), rights=p["rights_basis"], evidence=(
                "ProjectedSeasonRoster" if r else "AugustRights" if ufa else "PlayerAvailability"),
            searched="NHL-Opening-v3/person_id+nhl_id", speed_v3=int(i in measured),
            seasons_v3="|".join(sorted(years[i])), skills_v3=json.dumps(quality[i],sort_keys=True))
    assert C.Counter(r["status"] for r in result.values() if r["scope"])==dict(
        regular=640,bench=87,reserve=269,dated_UFA=14)
    return result


def compare():
    old = v3/"nhl/local/snapshot"
    new = db/"exports/csv"
    rows = []
    for name in "TrackingStats ShotEstimates SkillEvents SkillSamples SkillSignals SkillCoverage SkillEvidence HistoricalStatistics OtherLeagueStats PlayerAvailability ProjectedSeasonRoster".split():
        f = list(old.rglob(name+".csv"))
        assert len(f)<=1
        items = read(name)
        digest = sha(new/(name+".csv"))
        rows.append(dict(table=name,rows=len(items),ids=len({i["nhl_id"] for i in items if i.get("nhl_id")}),
            sha256=digest, previous_sha256=sha(f[0]) if f else "",
            relationship=("same_file" if sha(f[0])==digest else "changed") if f else "absent_from_freeze"))
    write("NhlInputAudit",rows)
    return rows


if __name__=="__main__":
    result=scope()
    write("NhlScope", result.values())
    print(C.Counter((x["status"],x["speed_v3"]) for x in result.values() if x["scope"]))
    print([(r["table"],r["relationship"]) for r in compare()])
