"""Reconcile PBP events with the skater-game grid. Never infer zero from absent games."""
import pandas as pd
from protocol import LOCAL, SEASONS, GKEY, KEY, GAME, read_source

PERSONS = {"details.blockingPlayerId":"playerId", "details.shootingPlayerId":"shooterId",
           "details.eventOwnerTeam":"owner", "periodDescriptor.number":"period",
           "periodDescriptor.periodType":"period_type"}
CHECKS = [
    # gameid, API eventId, HTML PL sequence number, period, time elapsed, side, blocking player
    (2022020439,161,39,1,"07:39","EV",8474563),
    (2022020439,185,87,1,"15:42","SH",8474563),
    (2022020439,400,249,3,"07:57","EV",8474563),
    (2022020439,609,272,3,"12:39","EV",8474563),
    (2022020382,85,96,1,"19:51","EV",8478399),
    (2022020382,180,117,2,"03:49","EV",8478399),
    (2022020382,808,281,3,"14:58","EV",8478399),
    (2022020382,476,291,3,"17:38","EV",8478399),
    (2022020406,21,37,1,"05:03","SH",8474563),
    (2022020406,36,77,1,"11:44","EV",8474563),
    (2022020406,713,257,3,"08:38","SH",8474563),
    (2022020406,720,277,3,"13:41","EV",8474563),
    (2022020336,153,14,1,"01:26","SH",8478399),
    (2022020336,36,84,1,"19:59","EV",8478399),
    (2022020336,43,93,2,"01:24","EV",8478399),
]


def events(year, box):
    df = read_source("p", year)
    data = df.loc[df.seasonIdx == 2].rename(columns=PERSONS)
    assert data.idx_season.eq(year * 10000 + year + 1).all()
    assert data.gameid.nunique() == 1312
    assert set(zip(data.gameid, data.gameDate)) == set(zip(box.gameid, box.gameDate))
    assert not data.duplicated(["gameid","eventId"]).any()
    assert data[data.typeDescKey.eq("game-end")].gameid.nunique() == 1312
    assert data[data.typeDescKey.eq("period-start")].groupby("gameid").size().ge(3).all()
    assert set(data.period_type) <= {"REG","OT","SO"}
    data = data.loc[data.period_type != "SO"]
    raw = data.loc[data.typeDescKey.eq("blocked-shot"),
                   GAME+["eventId","period","period_type","timeInPeriod","playerId","shooterId","owner"]]
    print(year, "events", len(data), "blocks", len(raw), "missing IDs", raw[["playerId","shooterId"]].isna().sum().to_dict())
    raw = raw.astype({"playerId":"Int64","shooterId":"Int64"})
    all_players = read_source("b", year)
    grid = all_players.loc[all_players.seasonIdx.eq(2),GKEY+["position","abbrev","teamloc"]].copy()
    grid["season"] = year
    grid = grid.merge(box[["gameid","home","away"]].drop_duplicates(),on="gameid",validate="m:1")
    log = raw.merge(grid, how="left", on=GKEY, validate="m:1")
    log = log.merge(grid[GKEY+["abbrev","position"]].rename(columns={"playerId":"shooterId","abbrev":"shooting_team","position":"shooter_position"}),
                    how="left", on=["gameid","shooterId"], validate="m:1")
    # This projection's owner is the shooting team, not the team credited with the block.
    issues = log[log.abbrev.eq(log.owner) | log.abbrev.isna() | log.abbrev.eq(log.shooting_team) | log.shooting_team.isna()]
    print("club or position exceptions", len(issues))
    if len(issues):
        print(issues.head().to_string(index=False))
    assert log.abbrev.notna().all()
    assert log.abbrev.ne(log.owner).all()
    assert log.shooting_team.eq(log.owner).all()
    assert not log.abbrev.eq(log.shooting_team).any()
    log["stage"] = 2
    log["unit"] = "individual_block"
    log["source"] = f"PBP-{year}"
    log["skater_credit"] = log.position.ne("G").astype(int)
    log["venue"] = log.gameid.map(pd.read_csv(LOCAL.parent / f"games_{year}{year+1}.csv").set_index("game_id").venue)
    assert log.venue.notna().all()

    # Build counts only after validating game boundaries, identifiers and attribution.
    target = box.set_index(GKEY).copy()
    target["pbp_blocks"] = log.groupby(GKEY).size().reindex(target.index, fill_value=0)
    target["blocked_attempts"] = log.groupby(["gameid","shooterId"]).size().reindex(target.index, fill_value=0)
    target["equal_blocks"] = target.pbp_blocks.eq(target.blockedShots).astype(int)
    target["pbp_hits"] = data.loc[data.typeDescKey.eq("hit")].groupby(
        ["gameid","details.hittingPlayerId"]).size().reindex(target.index, fill_value=0)
    goal = data.loc[data.typeDescKey.eq("goal")].groupby(["gameid","details.scoringPlayerId"]).size()
    saves = data.loc[data.typeDescKey.eq("shot-on-goal")].groupby(["gameid","shooterId"]).size()
    target["pbp_goals"] = goal.reindex(target.index, fill_value=0)
    target["pbp_sog"] = saves.reindex(target.index, fill_value=0) + target.pbp_goals
    for field in ("hits","sog","goals"):
        target["equal_"+field] = target[field].eq(target["pbp_"+field]).astype(int)
    print("discrepancies", (1-target.filter(regex="^equal_")).sum().to_dict())
    print(target[target.equal_blocks.eq(0)].head(12).to_string())
    return target.reset_index(), log


def main():
    box = pd.read_csv(LOCAL/"box.csv")
    pairs, logs = zip(*(events(y, box.loc[box.season.eq(y)]) for y in SEASONS))
    grid, log = pd.concat(pairs, ignore_index=True), pd.concat(logs, ignore_index=True)
    assert len(grid) == len(box) and not grid.duplicated(GKEY).any()
    log.to_csv(LOCAL/"blocks.csv", index=False)
    grid.to_csv(LOCAL/"grid.csv", index=False)
    panel = grid.groupby(KEY, as_index=False)[["blockedShots","pbp_blocks","blocked_attempts",
                                             "equal_blocks","equal_hits","equal_sog","equal_goals"]].sum()
    out = pd.read_csv(LOCAL/"seasons.csv").merge(panel,on=KEY+["blockedShots"],validate="1:1")
    assert len(out) == 1955
    out.to_csv(LOCAL/"audit.csv", index=False)
    checks = pd.DataFrame(CHECKS, columns=["gameid","eventId","html_number","period","timeInPeriod","situation","playerId"])
    checks = checks.merge(log, how="left", validate="1:1")
    assert checks.source.notna().all()
    checks["url"] = checks.gameid.map(lambda g: f"https://www.nhl.com/scores/htmlreports/20222023/PL{g%1000000:06d}.HTM")
    checks.to_csv(LOCAL/"html.csv", index=False)
    sample = grid.loc[(grid.gameid == 2022020690)&grid.playerId.isin([8474563,8478399])]
    assert len(sample) == 2 and sample.blockedShots.eq(3).all() and sample.blocked_attempts.eq(0).all()
    print(out[out.playerId.isin([8474563,8478399,8479325,8475188])].to_string(index=False))


if __name__ == "__main__":
    main()
