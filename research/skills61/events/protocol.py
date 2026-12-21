"""Rebuild per-player NHL game logs from immutable NHL-Analytics snapshots."""
from pathlib import Path
import io
import hashlib
import pandas as pd

LOCAL = Path(__file__).resolve().parents[1] / "local/events"
LOCAL.mkdir(exist_ok=True, parents=True)
REV = "284cd9b7beace4c5a2a9ad4c6231d06f4bac2fad"
SEASONS = (2021, 2022)
HASHES = {
    ("b", 2021): "dfbbce24784fa24d89221f0aedfc7ed17340c6b8",
    ("b", 2022): "19e182a6018e2675b8452730f283841bd8227628",
    ("p", 2021): "f4899795cc72f2c3cda91c314dcf681f97f539be",
    ("p", 2022): "6da7aa7f2f6bb6b2923cd526d3911e92d12e691d",
}
AUX = ["hits", "sog", "goals", "assists", "takeaways", "giveaways", "shifts"]
GAME = ["gameid", "gameDate"]
KEY = ["season", "playerId"]
GKEY = ["gameid", "playerId"]


def read_source(key, year):
    src = f"box/{year}_box_player.csv" if key == "b" else f"play/{year}_playbyplay.csv"
    # Accept a single local file or contiguous line ranges from the exact same blob.
    whole = LOCAL / Path(src).name
    if whole.is_file():
        buf = whole.read_bytes()
    else:
        pieces = sorted(LOCAL.glob(f"{key}{year%100}-??????.csv"))
        parts, next_line = [], 1
        for file in pieces:
            assert int(file.stem.split("-")[1]) == next_line
            chunk = file.read_bytes()
            assert chunk.endswith(b"\n")
            parts.append(chunk)
            next_line += chunk.count(b"\n")
        buf = b"".join(parts)
    digest = hashlib.sha1(f"blob {len(buf)}\0".encode() + buf).hexdigest()
    assert digest == HASHES[key, year], (src, digest)
    print(src, len(buf), hashlib.sha256(buf).hexdigest())
    return pd.read_csv(io.BytesIO(buf), low_memory=False)


def get_box(year):
    data = read_source("b", year)
    data = data.loc[(data.seasonIdx == 2) & (data.position != "G")].copy()
    assert set(data.gameid) == {year * 1000000 + 20000 + i for i in range(1, 1313)}
    assert not data.duplicated(GKEY).any()
    assert set(data.position) == {"D", "C", "L", "R"}
    assert data.groupby("gameid").gameDate.nunique().eq(1).all()
    assert not data[["toi", "blockedShots", "abbrev", "playerId"] + AUX].isna().any().any()
    assert data.blockedShots.ge(0).all() and (data.blockedShots % 1 == 0).all()
    data["season"] = year
    data["seconds"] = data.toi.map(lambda x: sum(k * int(v) for k,v in zip([60,1], x.split(":"))))
    data = data.astype({x: int for x in ["blockedShots", "playerId"] + AUX})
    teams = data[["gameid", "teamloc", "abbrev"]].drop_duplicates().pivot(
        index="gameid", columns="teamloc", values="abbrev")
    assert teams.notna().all().all() and teams.home.ne(teams.away).all()
    assert teams.stack().value_counts().eq(82).all()
    data = data.join(teams, on="gameid")
    return data[["season"] + GAME + ["playerId", "abbrev", "position", "teamloc", "home",
                                  "away", "seconds", "blockedShots"] + AUX]


def build():
    box = pd.concat([get_box(y) for y in SEASONS], ignore_index=True)
    box = box.sort_values(["gameDate", "gameid", "playerId"])
    home = (box.teamloc == "home").astype(int)
    cols = ["seconds", "blockedShots", "home_gp", "away_gp", "home_blocks", "away_blocks"] + AUX
    box.to_csv(LOCAL / "box.csv", index=False)
    box.assign(home_gp=home, away_gp=1-home, home_blocks=home*box.blockedShots,
               away_blocks=(1-home)*box.blockedShots, gp=1).groupby(
        KEY + ["abbrev"], as_index=False)[["gp"] + cols].sum().to_csv(LOCAL/"stints.csv", index=False)
    group = box.assign(home_gp=home, away_gp=1-home, home_blocks=home*box.blockedShots,
                       away_blocks=(1-home)*box.blockedShots).groupby(KEY)
    season = group[cols].sum()
    season["gp"] = group.size()
    season["clubs"] = group.abbrev.agg(lambda x: "|".join(pd.unique(x)))
    season = season.reset_index()
    season["rating_id"] = "nhl" + season.playerId.astype(str)
    season[KEY + ["rating_id", "clubs", "gp"] + cols].to_csv(LOCAL/"seasons.csv", index=False)
    print(season.groupby("season").agg({"playerId":"size", "gp":"sum", "blockedShots":"sum"}))
    print(season[season.playerId.isin([8474563, 8478399])].to_string(index=False))


if __name__ == "__main__":
    build()
