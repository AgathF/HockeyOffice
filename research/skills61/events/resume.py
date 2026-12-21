"""Report missing line ranges before resuming the private, pinned GitHub snapshots."""
from pathlib import Path
import hashlib
from protocol import HASHES, LOCAL, REV

# Number of CSV lines including the header. Each file ends in LF.
SOURCES = {
    ("b", 2021): (56021, "da6ee786148cdc67da9809761b9db8dbc477446f4034720130962d9b2ed38caf"),
    ("b", 2022): (55981, "1fc6162e23ce1008a31c87917e72d3ef902d8459d23fdee1c48f2746547c87e7"),
    ("p", 2021): (436796, "b9708cf616181081bfff0d38f3c2f76fcd0798d2db8319f55625f3196b47fab0"),
    ("p", 2022): (440787, "63efcba676ee7bb2d3bbcbfc7c3d6d2e37c8a81b6e0ac9d43dc48bac0261bdb6"),
}


def check(key, year):
    lines, target = SOURCES[key, year]
    part = 5001 if key == "b" else 18000
    src = f"box/{year}_box_player.csv" if key == "b" else f"play/{year}_playbyplay.csv"
    print(f"https://github.com/justinjjlee/NHL-Analytics/blob/{REV}/latest/{src}")
    whole = LOCAL / Path(src).name
    digest = hashlib.sha256()
    missing = 0
    if whole.is_file():
        digest.update(whole.read_bytes())
    else:
        for i in range(1, lines+1, part):
            f = LOCAL / f"{key}{year%100}-{i:06}.csv"
            end = min(i+part-1, lines)
            if not f.exists():
                print("fetch", f.name, "lines", i, end, "inclusive", HASHES[key,year])
                missing += 1
                continue
            content = f.read_bytes()
            if content.count(b"\n") != end-i+1 or not content.endswith(b"\n"):
                raise ValueError(f"{f.name} invalid line count or terminator")
            digest.update(content)
    if not missing:
        if digest.hexdigest() != target:
            raise ValueError(f"{src} SHA-256 mismatch")
        print("verified", lines, target)
    return missing


if __name__ == "__main__":
    if sum(check(*item) for item in SOURCES):
        raise SystemExit("Some private GitHub line ranges are missing.")
