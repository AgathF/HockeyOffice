"""Build the separate host-only overlay. No inferred moves from statistics, names or snapshots."""
import argparse, csv, hashlib, json
from datetime import date
from pathlib import Path

def build(source, decisions, dest):
    rows = [json.loads(s) for s in source.read_text(encoding="utf-8-sig").splitlines()]
    with decisions.open(encoding="utf-8-sig", newline="") as stream:
        entries = list(csv.DictReader(stream, delimiter=";"))
    moves = {r["id"]: r for r in entries}
    assert len(entries) == len(moves)
    assert len(rows) == len({x["id"] for x in rows}) == len({x["rating_id"] for x in rows}) == 2428
    assert sum(r["id"] != r["rating_id"] for r in rows) == 15
    output = ["RC8|2026-08-01"]
    for row in sorted(rows, key=lambda x: x["id"]):
        k, rid = row["id"], row["rating_id"]
        dob = date.fromisoformat(row["birth_checked"])
        assert 2026 - dob.year - ((dob.month, dob.day) > (8, 1)) == row["age_checked"]
        born = "" if "Риск дубля" in row["evidence"] else dob.isoformat()
        old = new = 0
        owner = -1
        if k in moves:
            m = moves.pop(k)
            assert born and row["league"] == "VHL" and rid == m["rating_id"]
            assert m["url"].startswith("https://") and date.fromisoformat(m["known_by"]) < date(2026, 8, 1)
            old, new, owner = map(int, (m["old"], m["new"], m["parent"]))
            assert 77 <= old <= 106 and 77 <= new <= 106 and -1 <= owner < 22
        output.append(f"{k}|{rid}|{born}|{old}|{new}|{owner}")
    assert not moves
    data = ("\n".join(output) + "\n").encode()
    dest.write_bytes(data)
    print(hashlib.sha256(data).hexdigest(), len(entries), "decisions")

if __name__ == "__main__":
    cli = argparse.ArgumentParser()
    for arg in ("source", "decisions", "dest"):
        cli.add_argument(arg, type=Path)
    build(**vars(cli.parse_args()))