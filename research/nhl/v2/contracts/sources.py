"""Recreate the reviewed local research inputs. Do not copy upstream pages into Git."""
from pathlib import Path
import csv
import hashlib
import io
import re
import sys
import urllib.request

PIN = "fb795a5ec66def0b7703cfcaabd27f884bcdc48d"
UPSTREAM = "https://github.com/HockeySkytte/nhl_contracts"
LOCAL = Path(__file__).resolve().parents[2] / "local" / "contracts"
SEASONS = "historical_player_seasons_2010_2027"
EXPECTED = {
    "all_cap_penalties": "729bdacdab792c9936f59996f48b0a4318e2bf824e76f6bad147143fc1c8ff06",
    "all_contracts": "a27f944a4f87bcac70487bb6178b0ac041cae82014dd43e82814ab04a9a4b197",
    SEASONS: "a64e577da3d7e9fca51a78955152bc44841bc933b532f47c6308f2a7c750548d",
    "observed": "fed8a691fab1e0b3558140f1852a38d11796ff0f228c37093d3137cda9f8dc1a",
    "previous": "f272c8cfab6cd3801dd4dd0520a8c167824dae00669a00e65f15bd89d7b7fbaf",
    "trade_assets_2015_2027": "9b88ea578f9436dac7e2f25d84a1cbee79ab87e0f909dc238cfb9325941084dd",
}
BLOBS = {
    "all_cap_penalties": "09e2247eb542d5e3ebe16e4e122913dc5ee15c25",
    "all_contracts": "16280cf9c159145c68a1b516af0e3d6abcc1200b",
    SEASONS: "2366b131b71f5f1cd97f8330e9db23ce603827db",
    "trade_assets_2015_2027": "a61f49010e397d7330ae652d6ebfe07f1306601e",
}


def check(name, data):
    if hashlib.sha256(data).hexdigest() != EXPECTED[name]:
        raise ValueError(f"{name}: input signature mismatch")


def read(name):
    data = (LOCAL / f"{name}.csv").read_bytes()
    check(name, data)
    return list(csv.DictReader(io.StringIO(data.decode("utf-8-sig"))))


def reduce(name, source):
    # These are exact projections of a specific commit, not a generic CSV parser.
    rows = source.decode("utf-8").replace("\r\n", "\n").split("\n")
    h, records = rows[0], rows[1:]
    if name == "all_contracts":
        h = h.split(",yearly_compensation_json")[0]
        records = [line.split(',"{""')[0] for line in records]
    if name in (SEASONS, "previous"):
        prefix = "2026-27," if name == SEASONS else "2025-26,"
        records = [line for line in records if line.startswith(prefix)]
    if name == "observed":
        h = "season,player_id,aav_usd,total_salary_usd,base_salary_usd,signing_bonus_usd,minor_league_salary_usd,two_way"
        eligible = {line.split(",")[1] for line in records if line.startswith("2026-27,")}
        records = [",".join(row[:2] + row[5:11]) for row in map(lambda x: x.split(","), records)
                   if len(row) == 12 and "2019" <= row[0][:4] < "2026" and row[1] in eligible]
    if name.startswith("trade_"):
        records = [line for line in records if re.match("^202[56]", line)
                   and ",draft_pick," not in line and ",future_considerations," not in line]
    return ("\n".join([h] + records).rstrip() + "\n").encode()


def fetch():
    LOCAL.mkdir(parents=True, exist_ok=True)
    for name, blob in BLOBS.items():
        dest = [name, "observed", "previous"] if name == SEASONS else [name]
        if all((LOCAL / (n + ".csv")).exists() and
               hashlib.sha256((LOCAL / (n + ".csv")).read_bytes()).hexdigest() == EXPECTED[n] for n in dest):
            continue
        if len(sys.argv) > 1:
            raw = (Path(sys.argv[1]) / (name + ".csv")).read_bytes()
        else:
            url = f"https://raw.githubusercontent.com/HockeySkytte/nhl_contracts/{PIN}/data/{name}.csv"
            with urllib.request.urlopen(url, timeout=60) as response:
                raw = response.read()
        if hashlib.sha1(f"blob {len(raw)}\0".encode() + raw).hexdigest() != blob:
            raise ValueError(f"Unverified Git object: {name}")
        for n in dest:
            data = reduce(n, raw)
            check(n, data)
            (LOCAL / f"{n}.csv").write_bytes(data)


if __name__ == "__main__":
    fetch()
    for name in EXPECTED:
        print(name, len(read(name)))
