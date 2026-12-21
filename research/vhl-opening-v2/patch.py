"""Offline projection only. Does not read or write game directories or saves."""
import argparse, csv, hashlib, io, json
from pathlib import Path

BASE = "67572eff26f746ef9ee524b743ec29ebf4e03ea1"
CUTOFF = "2026-08-01T00:00:00+03:00"
KEYS = "club owner loan".split()
FIELDS = "id rating_id club owner loan role wage term yearAge".split()
OPS = "id rating_id old_club old_owner old_loan new_club new_owner new_loan publication source reason".split()

def require(ok, message):
    if not ok:
        raise ValueError(message)

def sha(b):
    return hashlib.sha256(b).hexdigest()

def content(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2, sort_keys=True) + "\n").encode()

def table(rows, fields=None):
    f = io.StringIO(newline="")
    out = csv.DictWriter(f, fieldnames=fields or list(rows[0]), delimiter=";", lineterminator="\n")
    out.writeheader()
    out.writerows(rows)
    return f.getvalue().encode("utf-8-sig")

def check(rows, parents):
    require(len(rows) == 878, "expected complete RC8 projection")
    for key in ["id","rating_id"]:
        require(len({x[key] for x in rows if x[key]}) == len(rows), "duplicate or missing " + key)
    for r in rows:
        t, o, l = [int(r[k]) for k in KEYS]
        require(str(t) in parents and (l == 0 and o == t - 55 or
            l == t and 0 <= o < 22 and parents[str(t)] == o), "ownership " + r["id"])

def project(raw, delta, manifest, direction):
    require(direction in ("forward","reverse"), "direction")
    src, dst = ("rc8","proposal") if direction=="forward" else ("proposal","rc8")
    obj = json.loads(raw)
    require(manifest["base"] == obj["base"] == BASE and
            obj["cutoff"] == CUTOFF and obj["scope"] == "new-career-only" and
            obj["stage"] == src, "wrong base, stage or scope")
    require(sha(delta) == manifest[direction], "wrong operation table")
    rows = obj["rows"]
    check(rows, manifest["parents"])
    indexed = {r["id"]:r for r in rows}
    reader = csv.DictReader(io.StringIO(delta.decode("utf-8-sig")), delimiter=";")
    ops = list(reader)
    require(reader.fieldnames == OPS and len(ops)==manifest["count"] and
            len(set(r["id"] for r in ops))==len(ops), "wrong operation list")
    for op in ops:
        k = op["id"]
        require(k in indexed and op["rating_id"]==indexed[k]["rating_id"], "identity " + k)
        require(all(indexed[k][key] == int(op["old_"+key]) for key in KEYS), "old state " + k)
        require(op["publication"] < CUTOFF[:10] and op["publication"] and op["source"].startswith("https://")
                and op["reason"], "undated change")
    require(sha(raw)==manifest[src], "unexpected input digest")
    for op in ops:
        indexed[op["id"]].update({k:int(op["new_"+k]) for k in KEYS})
    check(rows,manifest["parents"])
    obj["stage"]=dst
    out=content(obj)
    require(sha(out)==manifest[dst], "result mismatch")
    return out

if __name__=="__main__":
    cli=argparse.ArgumentParser(description=__doc__)
    cli.add_argument("direction", choices=["forward","reverse"])
    cli.add_argument("input",type=Path)
    cli.add_argument("output",type=Path)
    cli.add_argument("--package",type=Path,default=Path.cwd())
    a=cli.parse_args()
    require(a.output.suffix==".json" and a.input.suffix==".json", "only .json projections")
    manifest=json.loads((a.package/"manifest.json").read_bytes())
    result=project(a.input.read_bytes(),(a.package/(a.direction+".csv")).read_bytes(),manifest,a.direction)
    with a.output.open("xb") as f:
        f.write(result)
    print(a.direction,manifest["count"],sha(result))
