"""Independent readback: python test_staff_media.py INPUT OUTPUT [--decode]."""
import sys
import hashlib
from pathlib import Path
from collections import Counter
from staff_media import read, check, LIMIT, METRICS


def verify(src, out, decode=False):
    audit = read(out, "StaffProfileEvidenceV3")
    old = {(e["staff_id"], e["metric"]): e for e in read(src, "StaffProfileEvidence")}
    reports = {r["report_id"]: r for r in read(out, "StaffReportsV3")}
    profiles = {r["staff_id"]: r for r in read(out, "CoachSkillsV3")}
    check(len(profiles) == 39 and len(audit) == len(old) == 429, "profile counts")
    check(len(reports) == 52 and all(r["published_at"] <= LIMIT for r in reports.values()), "reports")
    changes = 0
    outstanding = []
    cited = set()
    for e in audit:
        key = e["staff_id"], e["metric"]
        prior = old.pop(key)
        check(e["score"] == profiles[key[0]][key[1]], key)
        if e["v3_report_ids"]:
            check(prior["input_class"] == "prior" and e["score"] in ("76", "77") and e["reliability"] == "low_report", key)
            for ref in e["v3_report_ids"].split("|"):
                cited.add(ref)
                r = reports[ref]
                check(r["staff_id"] == key[0] and key[1] in r["topics"].split("|"), key)
            changes += 1
        else:
            check(all(prior[k] == e[k] for k in prior), key)
            if e["metric"] in METRICS and e["input_class"] == "prior":
                outstanding.append(key)
    check(not old and changes == 56 and cited == set(reports), "coverage")
    check(outstanding == [("staff:nhl:ryan-craig", "neutralZone")], outstanding)
    assets = read(out, "PortraitsV3")
    check(len(assets) == len({x["sha256"] for x in assets}) == 235, "assets")
    chosen = Counter()
    package = out.parents[1] if (out.name, out.parent.name) == ("csv", "exports") else out
    for p in assets:
        source = (src.parents[1] if p["inherited"] == "1" else package) / p["file_path"]
        check(hashlib.sha256(source.read_bytes()).hexdigest() == p["sha256"], source)
        check(all(p[k] in p["attribution"] for k in ("credit", "title", "source_url", "license_url", "changes")), source)
        chosen[p["staff_id"] or p["nhl_id"]] += int(p["preferred"])
        if decode:
            from PIL import Image
            with Image.open(source) as image:
                image.load()
                check(p["output_size"] == "%dx%d" % image.size and image.format in ("JPEG", "WEBP"), source)
    check(len(chosen) == 229 and set(chosen.values()) == {1}, "one default per subject")
    print("OK: 429 staff rows, 52 reports, 235 verified image files, decode =", decode)


if __name__ == "__main__":
    verify(Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve(), "--decode" in sys.argv)
