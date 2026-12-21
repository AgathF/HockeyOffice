"""Infer a common missing-game mask for personal blocks without club or date priors.
Reads only local, private inputs. Never writes to a release, game or baseline.
"""
from pathlib import Path
from collections import deque
import hashlib

import numpy as np
import pandas as pd

BASE = Path(__file__).resolve().parents[1]
OUT = BASE / "local/origin"
PS = BASE.parents[2] / "Research-NHL-v3/research/nhl/local/NHL-Opening-v3/raw/v1"
V3 = BASE.parents[2] / "Research-PlayerSources-v3/research/sources3/local/validation"
YRS = (2021, 2022)
PRE = {2021: "8f29ab15ea59013e0b47a74a413e57a72509cc99",
       2022: "54571fc3db0b03bc82deab1f239e6faa1aa0cbd9"}
CLUB_CODES = {"L.A": "LAK", "N.J": "NJD", "S.J": "SJS", "T.B": "TBL"}
BLOBS = {
    2021: ("4f77033d831dfe3a28319f35566c8f05ebc1f768", "f68435df556b956a10c0dd81f87f8f762d1c8e49"),
    2022: ("3b423a169af0d1a4955a93540204e14994ac655c", "1b62a7fb9c578be17e7a4be653da9bd813116a56"),
    2023: ("def63efa5298406f5038cd7fe352cd3cea0194c0", "da2c8c7522d17407317c9ea22b696a1fefa59d8a"),
}
FIELDS = {"Hits": "hits", "Shots": "sog", "Goals": "goals", "Total Assists": "assists",
          "Giveaways": "giveaways", "Takeaways": "takeaways", "Shots Blocked": "blockedShots"}


def infer(matrix, deficit):
    """Prove uniqueness under one exceptional row per season. No fitted weights, no club prior.

    For skater i, the sum of his blocks in omitted games must equal his deficit.
    An unsatisfied equation yields a contradiction certificate (a set of skaters).
    Removing a skater outside that set cannot resolve the contradiction.
    Check each removal inside the set. Abort if any solution is ambiguous.
    """
    assert np.issubdtype(matrix.dtype, np.integer) and matrix.min() >= 0
    assert np.issubdtype(deficit.dtype, np.integer)
    rows = [list(zip(np.flatnonzero(row).tolist(), row[row > 0].tolist())) for row in matrix]
    cols = [[] for _ in range(matrix.shape[1])]
    for i, row in enumerate(rows):
        for j, w in row:
            cols[j].append((i, w))
    total = matrix.sum(axis=1).tolist()

    def propagate(omit=-1):
        need, cap = deficit.tolist(), total.copy()
        flag, reason = [-1] * len(cols), [0] * len(cols)
        queue = deque(range(len(rows)))
        while queue:
            i = queue.popleft()
            if i == omit:
                continue
            if need[i] < 0 or need[i] > cap[i]:
                proof = 1 << i
                for j, _ in rows[i]:
                    if flag[j] != -1:
                        proof |= reason[j]
                return proof, None
            if cap[i] == 0:
                continue
            for j, w in rows[i]:
                if flag[j] != -1:
                    continue
                # If omitted, this game alone would exceed remaining deficit.
                # If retained, remaining capacity would be insufficient.
                x = 0 if w > need[i] else 1 if w > cap[i] - need[i] else -1
                if x != -1:
                    proof = 1 << i
                    for k, _ in rows[i]:
                        if flag[k] == 1 - x:
                            proof |= reason[k]
                    flag[j], reason[j] = x, proof
                    for other, wj in cols[j]:
                        need[other] -= wj * x
                        cap[other] -= wj
                        queue.append(other)
        return 0, np.array(flag, dtype=int)

    conflict, _ = propagate()
    assert conflict, "Reassess the error model: no contradiction with all rows."
    candidates = []
    for i in range(len(rows)):
        if conflict & (1 << i):
            proof, mask = propagate(i)
            if not proof:
                assert min(mask) >= 0, "Inconclusive. Some games not forced."
                residuals = deficit - matrix @ mask
                assert np.count_nonzero(residuals) == 1 and abs(residuals[i]) == 1
                candidates.append(mask)
    assert len(candidates) == 1, "Unique mask not established."
    return candidates[0], conflict.bit_count()


def read_archive(path, sha):
    b = path.read_bytes()
    assert hashlib.sha1(f"blob {len(b)}\0".encode() + b).hexdigest() == sha, path
    return pd.read_csv(path, encoding="utf-8-sig")


def indexed(frame, key):
    assert frame[key].is_unique and frame[key].notna().all()
    return frame.set_index(key)


def history(y):
    f = f"{y}-{y + 1}_skater_data.csv"
    old = indexed(read_archive(OUT / f"old{y}.csv", BLOBS[y][0]), "PlayerID")
    raw = read_archive(PS / f, BLOBS[y][1])
    direct = raw.dropna(subset=["PlayerID", "Shots Blocked"]).copy()
    direct["PlayerID"] = direct.PlayerID.astype(int)
    direct = indexed(direct, "PlayerID")
    assert not len(direct.index.difference(old.index))
    gaps = raw.loc[raw["PlayerID"].notna() & raw["Shots Blocked"].isna()]
    orphans = raw.loc[raw["PlayerID"].isna() & raw["Shots Blocked"].notna()]
    assert len(orphans) == len(gaps) == len(raw) - len(old)
    aliases = []
    for person in gaps.itertuples():
        i = int(person.PlayerID)
        before = old.loc[i]
        hits = orphans[orphans.playerStripped == before.playerStripped]
        assert len(hits) == 1
        check = hits.iloc[0]
        assert before.GP == check.GP and abs(before.TOI - check.TOI) < 1e-5
        assert before["Shots Blocked"] == check["Shots Blocked"]
        aliases.append(dict(season=y, playerId=i, alias2024=before.playerStripped,
                            alias2025=person.playerStripped, gp=int(check.GP),
                            old_blocks=int(check["Shots Blocked"]),
                            action="history_only_no_new_sample"))
    hist = dict(season=y, old_rows=len(old), new_rows=len(raw), direct=len(direct), split=len(gaps),
                old_blob=BLOBS[y][0], new_blob=BLOBS[y][1])
    for key in ["GP", "TOI", *FIELDS]:
        d = (old.loc[direct.index, key] - direct[key]).abs()
        assert d.notna().all()
        hist["delta_" + key.lower().replace(" ", "_")] = int((d > 1e-5).sum())
    if y in YRS:
        assert all(not v for k, v in hist.items() if k.startswith("delta_"))
        # Before the ID join, rows were combined by player across all clubs.
        # The key below identifies archival records only, never a game player.
        # It excludes blocks, the numeric ID, names, team and position.
        pre = read_archive(OUT / f"pre{y}.csv", PRE[y])
        keys = ["GP", "TOI", "Goals", "Total Assists", "Shots", "ixG", "iCF", "iFF",
                "Giveaways", "Takeaways", "Hits", "Hits Taken"]
        linked = pre.round({"TOI": 5}).merge(old.reset_index().round({"TOI": 5}),
                                                 on=keys, validate="1:1", suffixes=("_pre", "_id"))
        assert len(linked) == len(pre) == len(old)
        assert (linked["Shots Blocked_pre"] == linked["Shots Blocked_id"]).all()
        single = linked.loc[~linked.Team_pre.str.contains(",")]
        pairs = single[["Team_pre", "Team_id"]].drop_duplicates()
        assert len(pairs) == 32
        assert {k: v for k, v in pairs.to_numpy() if k != v} == CLUB_CODES
        linked = indexed(linked, "PlayerID")
        old["original_clubs"] = linked.Team_pre.map(
            lambda v: "|".join(sorted(CLUB_CODES.get(k, k) for k in v.split(", "))))
        hist.update(pre_blob=PRE[y], before_id=len(linked), multiple=len(linked) - len(single),
                    own_attempts_blocked=int((pre.iCF - pre.iFF).sum()))
    return direct, old, hist, aliases


def diagnosis(y, box, direct, old, risk):
    sk = box.loc[box.season == y].copy()
    assert not sk.duplicated(["gameid", "playerId"]).any()
    assert (sk.position != "G").all() and (sk.gameid // 10000 == y * 100 + 2).all()
    assert sk.gameid.nunique() == 1312 and (sk.groupby("gameid").abbrev.nunique() == 2).all()
    assert sk.blockedShots.notna().all() and (sk.blockedShots >= 0).all()
    assert sk.loc[sk.seconds == 0, ["shifts", "blockedShots"]].to_numpy().sum() == 0
    assert set(sk.playerId) == set(old.index)
    grouped = sk.groupby("playerId")
    games_played = grouped.size()
    positive = sk.loc[sk.seconds > 0].groupby("playerId").size()
    assert (positive.loc[old.index] == old.GP).all()
    teams = sk.loc[sk.seconds > 0].groupby("playerId").abbrev.agg(lambda v: "|".join(sorted(set(v))))
    assert (teams.loc[old.index] == old.original_clubs).all()
    mat = sk.pivot(index="playerId", columns="gameid", values="blockedShots").fillna(0)
    # Only nonappearances are now 0. No missing observations in the input.
    assert (mat == mat.astype(int)).all().all()
    ids = direct.index.sort_values()
    a = mat.loc[ids].to_numpy(dtype=int)
    b = a.sum(axis=1) - direct.loc[ids, "Shots Blocked"].to_numpy(dtype=int)
    mask, nproof = infer(a, b)
    # Neither control case, neither unmatched name, no ambiguous GP used in this independent rerun.
    subset = (games_played.loc[ids].to_numpy() == direct.loc[ids, "GP"].to_numpy())
    subset &= ~ids.isin([8474563, 8478399])
    check, _ = infer(a[subset], b[subset])
    assert np.array_equal(mask, check)

    games = sk.drop_duplicates("gameid").set_index("gameid").loc[mat.columns, ["season", "gameDate", "home", "away"]].copy()
    games["drop"] = mask
    meta = indexed(pd.read_csv(BASE / f"local/games_{y}{y+1}.csv"), "game_id").loc[games.index]
    assert (games.home == meta.home).all() and (games.away == meta.away).all() and (games.gameDate == meta.date).all()
    games["venue"] = meta.venue
    assert games.venue.notna().all()
    sk["drop"] = sk.gameid.map(games["drop"])
    clubs = set(CLUB_CODES.values())
    affected = games.home.isin(clubs) | games.away.isin(clubs)
    assert not games.loc[~affected, "drop"].any()

    pf = old[["GP", "Shots Blocked"]].rename(columns={"GP": "gp_ice", "Shots Blocked": "ice"}).copy()
    pf["season"] = y
    pf["direct"] = pf.index.isin(direct.index).astype(int)
    pf["gp_in_box"] = games_played
    pf["gp_positive"] = positive
    pf["pre_id_clubs"] = old.original_clubs
    pf["own_attempts_blocked"] = old.iCF - old.iFF
    pf["blocks_box"] = grouped.blockedShots.sum()
    pf["missing_games"] = grouped["drop"].sum()
    pf["missing_with_blocks"] = sk.loc[(sk["drop"] == 1) & (sk.blockedShots > 0)].groupby("playerId").size().reindex(pf.index, fill_value=0)
    pf["missing_blocks"] = mat.loc[pf.index].to_numpy(dtype=int) @ mask
    pf["expected_ice"] = pf.blocks_box - pf.missing_blocks
    pf["unexplained"] = pf.expected_ice - pf.ice
    assert pf.unexplained.abs().sum() == 1 and not pf.loc[pf.direct == 0, "unexplained"].any()
    pf.index.name = "playerId"
    rp = indexed(risk[risk.season == y], "playerId")
    assert (pf.loc[rp.index, "ice"] == rp.blocks_ice).all()
    pf["risk909"] = pf.index.isin(rp.index).astype(int)
    pf["mp909"] = rp.blocks_mp.astype("Int64")
    pf["mp_relation"] = np.where(pf.risk909 == 0, "outside", np.where(
        (pf.mp909.fillna(-1) == pf.blocks_box) & (pf.unexplained == 0), "match", "review"))
    review = pf.loc[pf.mp_relation == "review"].copy()
    lost = games.loc[games["drop"] == 1]
    sub = sk[sk["drop"] == 1]
    normal = sk.loc[sk["drop"] == 0].groupby("playerId")
    controls = []
    for field, column in FIELDS.items():
        whole = grouped[column].sum().loc[ids]
        partial = normal[column].sum().reindex(ids, fill_value=0)
        ref = direct.loc[ids, field]
        valid = (whole != partial) & (games_played.loc[ids] == direct.loc[ids, "GP"])
        controls.append(dict(season=y, field=field, compared=int(valid.sum()),
                             full_equal=int(((whole == ref) & valid).sum()),
                             partial_equal=int(((partial == ref) & valid).sum()),
                             full_abs=int((whole - ref).abs()[valid].sum()),
                             partial_abs=int((partial - ref).abs()[valid].sum())))
    summary = dict(season=y, games=len(games), direct=len(ids), proof_rows=nproof, holdout_fit=int(subset.sum()),
                   omitted=len(lost), group_games=int(affected.sum()), other_omitted=int(games.loc[~affected, "drop"].sum()),
                   dates=lost.gameDate.nunique(), first_date=lost.gameDate.min(), last_date=lost.gameDate.max(),
                   min_gameid=lost.index.min(), max_gameid=lost.index.max(), venue_labels=lost.venue.nunique(),
                   home_missing=int(sub.loc[sub.teamloc == "home", "blockedShots"].sum()),
                   away_missing=int(sub.loc[sub.teamloc == "away", "blockedShots"].sum()),
                   all_box=int(pf.blocks_box.sum()), all_ice=int(pf.ice.sum()), blocks_lost=int(pf.missing_blocks.sum()),
                   residual=int(pf.unexplained.sum()), zero_toi=len(sk[sk.seconds == 0]), risk=len(rp),
                   risk_missing=int(pf.loc[rp.index, "missing_blocks"].sum()), risk_exact=len(rp) - len(review))
    calendar = games.assign(month=games.gameDate.str[:7], affected=affected.astype(int))
    cal = calendar.groupby(["season", "month"], as_index=False).agg(
        games=("drop", "size"), group_games=("affected", "sum"), omitted=("drop", "sum"))
    venues = calendar.groupby(["season", "venue"], as_index=False).agg(
        games=("drop", "size"), group_games=("affected", "sum"), omitted=("drop", "sum"))
    multi = pf.loc[pf.pre_id_clubs.str.contains("|", regex=False)]
    transfers = (sk.loc[sk.playerId.isin(multi.index) & (sk.seconds > 0)]
                 .assign(omitted_blocks=lambda f: f.blockedShots * f["drop"])
                 .groupby(["season", "playerId", "abbrev"], as_index=False)
                 .agg(first_date=("gameDate", "min"), last_date=("gameDate", "max"),
                      gp_club=("gameid", "size"), blocks_club=("blockedShots", "sum"),
                      omitted_games=("drop", "sum"), omitted_blocks=("omitted_blocks", "sum"))
                 .sort_values(["playerId", "first_date"]))
    transfers["pre_id_clubs"] = transfers.playerId.map(multi.pre_id_clubs)
    transfers["archive_label"] = transfers.playerId.map(direct.Team)
    transfers["direct"] = transfers.playerId.map(multi.direct)
    transfers["gp_season"] = transfers.playerId.map(multi.gp_ice)
    transfers["blocks_season"] = transfers.playerId.map(multi.blocks_box)
    assert (transfers.groupby("playerId").gp_club.sum().loc[multi.index] == multi.gp_ice).all()
    assert (transfers.groupby("playerId").blocks_club.sum().loc[multi.index] == multi.blocks_box).all()
    return {"games": games.reset_index()[["season", "gameid", "drop", "gameDate", "home", "away", "venue"]],
            "players": pf.reset_index(), "isolation": pd.DataFrame(controls), "summary": pd.DataFrame([summary]),
            "transfers": transfers,
            "venues": venues, "calendar": cal, "conflicts": review.reset_index()}


def main():
    box = pd.read_csv(BASE / "local/events/box.csv")
    comparison = pd.read_csv(V3 / "comparison.csv")
    risk = comparison.query("season in [2021, 2022] and gp_match == 1 and count_ok == 0").copy()
    risk["playerId"] = risk.rating_id.str.removeprefix("nhl").astype(int)
    assert len(risk) == 909 and risk.playerId.nunique() == 536
    archive = {y: history(y) for y in (*YRS, 2023)}
    tables = [diagnosis(y, box, *archive[y][:2], risk) for y in YRS]
    frames = {name: pd.concat([t[name] for t in tables], ignore_index=True) for name in tables[0]}
    frames["history"] = pd.DataFrame([t[2] for t in archive.values()])
    frames["aliases"] = pd.DataFrame([row for t in archive.values() for row in t[3]])
    assert frames["summary"].omitted.tolist() == [178, 260]
    assert frames["summary"].risk_exact.sum() == 905
    assert frames["summary"].risk_missing.sum() == 9175
    for name, frame in frames.items():
        path = OUT / (name + ".csv")
        content = frame.to_csv(index=False, lineterminator="\n").encode("utf-8")
        if path.exists() and path.read_bytes() == content:
            continue
        if name == "games" and path.exists():
            pd.testing.assert_frame_equal(pd.read_csv(path), frame)
        path.write_bytes(content)
    print(frames["summary"].to_string(index=False))
    print(frames["conflicts"].to_string(index=False))


if __name__ == "__main__":
    main()
