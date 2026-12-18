"""Offline staff and licensed portrait layer for the fixed 2026-08-01 snapshot."""
from __future__ import annotations

import base64
import csv
import hashlib
import os
import re
import sys
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from statistics import mean
from urllib.parse import unquote

HERE = Path(__file__).resolve().parent
LIMIT = "2026-08-01"
REVIEW = "2026-12-18"
METRICS = ("control", "transition", "forecheck", "neutralZone", "adaptability",
           "communication", "dialogue", "youth", "veterans", "stars")


def check(ok, what):
    if not ok:
        raise ValueError(f"staff_media: {what}")


def read(folder, name):
    with (folder / (name + ".csv")).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter=";"))


def write(folder, name, rows):
    with (folder / (name + ".csv")).open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]), delimiter=";", lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def evidence_delta(note):
    # v2 convention: reported emphasis, not proof of superior performance.
    if note["evidence_type"] in ("player", "colleague") and note["event_date"] >= "2023-08-01":
        return 2
    return 1


def staff(src, dst):
    profiles = read(src, "CoachSkills")
    evidence = read(src, "StaffProfileEvidence")
    observations = read(HERE, "observations")
    ids = {x["staff_id"] for x in read(src, "Coaches")}
    index = {(e["staff_id"], e["metric"]): e for e in evidence}
    check(len(profiles) == len(ids) == 39 and {p["staff_id"] for p in profiles} == ids, "coach identity")
    check(len(index) == len(evidence) == 429, "duplicate evidence")
    check(sum(e["input_class"] == "prior" for e in evidence if e["metric"] in METRICS) == 57, "changed v2 baseline")
    seen_v2 = {(r["staff_id"], r["source_url"]) for r in read(src, "StaffObservations")}
    used = defaultdict(list)
    for r in observations:
        sid, url = r["staff_id"], r["source_url"]
        check(sid in ids and url.startswith("https://") and r["summary_ru"], r)
        date.fromisoformat(r["published_at"])
        check(r["published_at"] <= LIMIT, url)
        r.update(report_id="staff3:" + digest((sid + "|" + url).encode())[:20],
                 event_kind="statement_or_report", event_date=r["published_at"],
                 retrieved_at=REVIEW, as_of=LIMIT, prior_url=int((sid, url) in seen_v2))
        for metric in r["topics"].split("|"):
            key = sid, metric
            check(metric in METRICS and index[key]["input_class"] == "prior", key)
            used[key].append(r)
    check(len({r["report_id"] for r in observations}) == len(observations), "duplicate report")
    for e in evidence:
        key = e["staff_id"], e["metric"]
        check(e["as_of"] == LIMIT, key)
        e.update(v2_method=e["method"], v2_score=e["score"], v3_report_ids="", review_reason="")
        if e["metric"] == "neutralZone" and key[0] == "staff:nhl:ryan-craig":
            e["review_reason"] = "no_attributable_neutral_zone_defence_sample"
        notes = used.get(key)
        if notes:
            check(e["score"] == "75" and e["reliability"] == "none", key)
            e.update(score=str(75 + max(evidence_delta(x) for x in notes)), method="reported_emphasis",
                     reports=str(len(notes)), reliability="low_report", source_tables="StaffReportsV3",
                     input_class="reported", observation_urls="|".join(sorted(x["source_url"] for x in notes)),
                     v3_report_ids="|".join(sorted(x["report_id"] for x in notes)))
    for p in profiles:
        sid = p["staff_id"]
        check(p["as_of"] == LIMIT and p["import_review"] == "1", sid)
        p.update(assessment_type="research_estimate_v3", v2_baseline_keys=p["baseline_keys"],
                 v2_overall_estimate=p["overall_estimate"])
        covered = set()
        for k in METRICS:
            e = index[sid, k]
            check(p[k] == e["v2_score"] and 67 <= int(e["score"]) <= 83, (sid, k))
            p[k] = e["score"]
            if e["input_class"] != "prior":
                covered.add(k)
        styles = [int(p[k]) for k in METRICS[:4]]
        overall = round(.45 * max(styles) + .25 * mean(styles) + .15 * int(p["communication"])
                        + .15 * mean(int(p[k]) for k in METRICS[7:]))
        p.update(evidence_keys=len(covered), baseline_keys=10-len(covered), overall_estimate=overall,
                 top_styles="|".join(k for k in METRICS[:4] if int(p[k]) == max(styles) and k in covered))
    left = sum(p["baseline_keys"] for p in profiles)
    check(left == 57 - len(used), "baseline count")
    write(dst, "CoachSkillsV3", profiles)
    write(dst, "StaffProfileEvidenceV3", evidence)
    write(dst, "StaffReportsV3", observations)
    print("coach priors: 57 ->", left, "new reports", len(observations),
          "fully evidenced", sum(p["baseline_keys"] == 0 for p in profiles))


def media(src, dst):
    # The source release contains the original manifest. The mirror thumbnail cache
    # is intentionally private. No network request or image editing takes place.
    base = src.parents[1]
    incoming = Path(os.environ.get("NHL3_PICTURES", base.parent / "pictures"))
    reviewed = read(HERE, "commons")
    approved = {r["asset_id"]: r for r in reviewed}
    check(len(approved) == len(reviewed), "duplicate review")
    players = {r["nhl_id"] for r in read(src, "Players")}
    personnel = {r["staff_id"] for name in ("Staff", "Coaches") for r in read(src, name) if r["staff_id"]}
    rows = []
    original = list((base / "media/webp").glob("*.webp"))
    target_root = dst.parents[1] if (dst.name, dst.parent.name) == ("csv", "exports") else dst
    newdir = target_root / "media/commons_v3"
    check(not newdir.resolve().is_relative_to(base.resolve()), "writing inside the v2 release")
    newdir.mkdir(parents=True, exist_ok=True)
    for p in read(src, "Portraits"):
        aid = p["asset_id"]
        review = approved.get(aid)
        if review is None and not p["file_path"]:
            continue
        if p["staff_id"]:
            check(p["staff_id"] in personnel and not p["nhl_id"], aid)
        else:
            check(p["kind"] == "player" and p["nhl_id"] in players and not p["staff_id"], aid)
        check(unquote(p["source_url"]).startswith("https://commons.wikimedia.org/wiki/File:"), aid)
        check(p["author"].lower().strip() not in ("unknown", "") and p["credit"] and p["title"] and p["license_url"], aid)
        check(re.fullmatch(r"CC BY(?:-SA)? [234]\.[05](?: at| de)?|CC0|Public domain", p["license"]), aid)
        if review:
            check(not p["file_path"] and all(p[k] == review[k] for k in ("name", "license", "author", "source_url")), aid)
            filename = p["mirror_url"].rsplit("/", 1)[-1]
            check(re.fullmatch(r"[a-z0-9-]+\.jpe?g", filename), filename)
            source = incoming / (filename + ".b64")
            raw = base64.b64decode(source.read_text(encoding="ascii").strip(), validate=True)
            blob = b"blob " + str(len(raw)).encode() + b"\0" + raw
            check(hashlib.sha1(blob).hexdigest() == p["mirror_blob_sha1"] and digest(raw) == p["source_sha256"], aid)
            check(raw.startswith(b"\xff\xd8") and raw.endswith(b"\xff\xd9"), filename)
            target = newdir / filename
            check(not target.exists() or digest(target.read_bytes()) == digest(raw), "conflicting target " + filename)
            target.write_bytes(raw)
            p.update(asset_status="licensed_jpeg", event_date=review["event_date"], published_at=review["published_at"],
                     license_check="commons", review=review["identity_basis"], file_path="media/commons_v3/" + filename,
                     changes="Square thumbnail by Meta-CTO from Wikimedia Commons. No further changes.",
                     sha256=digest(raw), output_size="256x256", source_size="256x256", retrieved_at=REVIEW)
            check(p["event_date"] <= p["published_at"] <= LIMIT, aid)
        else:
            check(p["asset_status"] == "licensed_webp" and re.fullmatch(r"media/webp/[A-Za-z0-9_.-]+\.webp", p["file_path"]), aid)
            target = base / p["file_path"]
            raw = target.read_bytes()
            check(raw[:4] == b"RIFF" and raw[8:12] == b"WEBP" and int.from_bytes(raw[4:8], "little") == len(raw)-8, aid)
        check(digest(target.read_bytes()) == p["sha256"], aid)
        check(date.fromisoformat(p["event_date"]) <= date.fromisoformat(LIMIT), aid)
        check(p["conditions"] and p["changes"], aid)
        if p["license"].startswith("CC BY"):
            parts = p["license"].lower().split()[1:]
            check(p["license_url"].startswith("https://creativecommons.org/licenses/" + "/".join(parts)), aid)
        if p["license"] == "CC0":
            check("creativecommons.org/publicdomain/zero/1.0" in p["license_url"], aid)
        if p["license"] == "Public domain":
            check(p["license_url"] == p["source_url"], aid)
        if review and p["name"] == "Joel Kiviranta":
            p["changes"] = "Commons revision by WikiPedant: framing, levels and colours. " + p["changes"]
        p.update(rights=p["license"], redistribute=1, downloaded=1, checked_at=REVIEW, as_of=LIMIT,
                 inherited=int(review is None), byte_length=len(raw),
                 attribution=" · ".join([p["title"], p["credit"], p["source_url"], p["license"], p["license_url"],
                                         p["changes"], p["conditions"]]))
        rows.append(p)
    check(len(original) == sum(r["inherited"] for r in rows) == 197, "v2 assets")
    check(len(rows) == 197 + len(approved) and len(list(newdir.glob("*"))) == len(approved), "v3 assets")
    for field in ("file_path", "sha256", "asset_id"):
        check(len({r[field] for r in rows}) == len(rows), field)
    # Several historical derivatives can depict the same person. Select only
    # one default per subject without discarding alternative licensed versions.
    by_person = defaultdict(list)
    for p in rows:
        by_person[p["staff_id"] or p["nhl_id"]].append(p)
    for variants in by_person.values():
        latest = max(variants, key=lambda x: (x["event_date"], x["asset_id"]))
        for p in variants:
            p.update(preferred=int(p is latest), variant_count=len(variants))
    write(dst, "PortraitsV3", rows)
    # Use the pinned v2 projected twenty as a comparison cohort, not registration.
    coverage = []
    lineup_rows = read(src, "OpeningLines")
    for club in read(src, "OpeningClubs"):
        code = club["club"]
        lineup = {p["nhl_id"] for p in lineup_rows if p["club"] == code and p["slot"] != "BENCH"}
        check(len(lineup) == 20, code)
        record = dict(club=code, as_of=LIMIT, cohort="OpeningLines_v2", skaters_and_goalies=len(lineup),
                      staff_id=club["coach_id"])
        for version in (2, 3):
            scope = [r for r in rows if version == 3 or r["inherited"]]
            record[f"players_v{version}"] = len(lineup & {p["nhl_id"] for p in scope})
            record[f"coach_v{version}"] = int(club["coach_id"] in {p["staff_id"] for p in scope})
        coverage.append(record)
    check(len(coverage) == 32, "club coverage")
    write(dst, "MediaCoverageV3", coverage)
    print("assets", len(rows), Counter(p["kind"] for p in rows), "distinct players",
          len({p["nhl_id"] for p in rows if p["nhl_id"]}), "projected twenty",
          sum(r["players_v3"] for r in coverage), "active coaches", sum(r["coach_v3"] for r in coverage))


def run(src, dst):
    check(not dst.resolve().is_relative_to(src.parents[1].resolve()), dst)
    dst.mkdir(parents=True, exist_ok=True)
    staff(src, dst)
    media(src, dst)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit("usage: python staff_media.py INPUT OUTPUT")
    run(Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve())
