"""Run with python identity/check.py. Input tables stay immutable."""
from collections import Counter
from urllib.parse import urlparse

from link import HERE, REPO, SOURCES, build, rows

ROOT = HERE.parent


def check_game():
    base = {key: rows(REPO / (file + ".csv"), ";") for key, file in SOURCES.items()}
    keys = [p["id"] for table in base.values() for p in table]
    assert len(set(keys)) == len(keys)
    assert {k: len(v) for k, v in base.items()} == {"KHL":562,"VHL":875,"MHL":1089,"FA":20}
    raw = {p["id"]:p for table in base.values() for p in table}
    aliases = rows(HERE / "aliases.csv")
    assert len({r["alias_id"] for r in aliases}) == len(aliases)
    assert all(r["existing_id"] in raw for r in aliases)
    declared = {r["id"]:r["khlId"] for r in rows(REPO/"VhlAudit.csv",";") if r["khlId"]}
    declared.update({r["id"]:r["aliasOf"] for r in rows(REPO/"ForeignPlayers.csv",";") if r["aliasOf"]})
    assert {r["alias_id"]:r["existing_id"] for r in aliases if r["status"]=="declared_in_game"} == declared
    suppressed = {r["alias_id"] for r in aliases if r["status"]=="game_filter_only"}
    assert len(suppressed) == 45
    assert len(set(keys)-suppressed-set(declared)) == 2496
    refs = rows(REPO/"PortraitSources.csv",";")
    assert len({p["id"] for p in refs}) == len({p["source"] for p in refs}) == len(refs)
    assert all(raw[p["id"]]["name"]==p["name"] and urlparse(p["source"]).hostname for p in refs)
    missing = {p["id"] for p in refs if not (REPO/"Portraits"/(p["id"]+".jpg")).exists()}
    assert missing == {"sim100213"}
    print("Roster IDs", len(keys), "aliases and filters", Counter(r["status"] for r in aliases))
    print("Portrait references", len(refs), "missing", sorted(missing))


def check_bridge():
    c = rows(HERE / "crosswalk.csv")
    ids = {x["nhl_id"]:x for x in c}
    assert len(ids)==len(c)==len({x["existing_id"] for x in c})
    assert not ({x["existing_id"] for x in c} & {x["alias_id"] for x in rows(HERE/"aliases.csv")})
    assert all(p["status"] == "matched" for p in build(c))
    for p in c:
        assert p["birth_date"] == p["event_date"]
        assert p["birth_source_url"] != p["dob_check_url"]
        assert all(urlparse(p[k]).hostname for k in ("birth_source_url", "dob_check_url", "source_url"))
    hist = [r for r in rows(REPO/"PlayerHistory.csv",";") if r["league"] in ("НХЛ", "АХЛ")]
    assert Counter(h["league"] for h in hist) == {"НХЛ":49,"АХЛ":3}
    assert len({h["player"] for h in hist}) == 9
    assert {h["player"] for h in hist} <= {p["existing_id"] for p in c}
    if (ROOT/"local/parts.csv").exists():
        z = next(h for h in hist if h["player"]=="zaitsev" and h["season"]=="2023/2024")
        assert ids["8479458"]["existing_id"] == z["player"]
        stat = next(s for s in rows(ROOT/"local/parts.csv") if s["nhl_id"]=="8479458"
                    and s["season"]=="20232024" and s["club"]=="CHI" and s["game_type"]=="2")
        assert [z[k] for k in ("gp","g","a","pim")] == [stat[k] for k in ("gp","goals","assists","pim")]
    print("All NHL / AHL history references linked", len(hist))
    for src in ("links.csv", "archive_links.csv"):
        for r in rows(ROOT/"draft"/src):
            ref=ids[r["nhl_id"]]
            assert (ref["existing_id"],ref["birth_date"]) == (r["person_id"],r["birth_date"])
    assert ids["8485673"]["existing_id"]=="sim100041"
    assert ids["8486078"]["existing_id"]=="sim100138"
    assert ids["8483738"]["existing_id"]=="ivanov"
    assert ids["8484410"]["existing_id"]=="sim100128"
    for r in rows(HERE/"loans.csv"):
        ref=ids[r["nhl_id"]]
        assert all(r[k]==ref[k] for k in ("existing_id","position","birth_date"))
        assert r["event_date"] <= "2026-08-01"
    test = ids["8479339"]
    for kw in (dict(birth_date="1998-04-20"),dict(last_name="Wrong"),dict(position="G"),
               dict(first_name="Different"),dict(nhl_id="10000001")):
        hold=build([dict(test,**kw)])[0]
        assert hold["status"]=="review" and not hold["existing_id"]
    for bad in ([test,test],[dict(test,nhl_id=None)],[dict(test,birth_date="2027-01-01")]):
        try: build(bad)
        except ValueError: pass
        else: raise AssertionError("invalid input accepted")
    p=build([dict(nhl_id=8478402,first_name="Connor",last_name="McDavid",position="C")])[0]
    assert p["name_ru"]=="Коннор Макдэвид" and p["name_method"]=="estimated"
    print("Unique bridges by pool",Counter(r["pool"]for r in c))


def check_external():
    pics=rows(HERE/"portraits.csv")
    assert len({p["nhl_id"] for p in pics})==len(pics)
    assert all(p["author"] and p["license_url"].startswith("https://creativecommons.org/licenses/")
               and p["event_date"] <= "2026-08-01" and p["asset_status"]=="candidate_only" for p in pics)
    market = rows(HERE/"market.csv")
    assert {r["existing_id"] for r in market} == {p["id"] for p in rows(REPO/"AgentPool.csv",";") if "nhl.com" in p["availability"]}
    assert all(p["published_at"] <= p["event_date"] == "2026-08-01" for p in market)
    if not (ROOT/"local"/"players.csv").exists() or not (ROOT/"local"/"stats.csv").exists():
        print("No private NHL data. Skipped local comparisons.")
        return
    players = {r["nhl_id"]:r for r in rows(ROOT/"local"/"players.csv")}
    stats = {r["nhl_id"]:r for r in rows(ROOT/"local"/"stats.csv")
             if r["game_type"]=="2" and r["season"]=="20252026"}
    for r in pics:
        p=players[r["nhl_id"]]
        assert p["first_name"]+" "+p["last_name"]==r["name"]
    linked = {str(r["nhl_id"]):r["existing_id"] for r in build(players.values()) if r["status"]=="matched"}
    checked=0
    for r in market:
        i=r["nhl_id"]
        assert linked[i]==r["existing_id"]
        for col, expected, decimals in [("gp","reg_gp_20252026",0),("goals","reg_goals",0),("assists","reg_assists",0),
                                        ("save_pct","reg_sv",3),("gaa","reg_gaa",2)]:
            if r[expected]:
                assert round(float(stats[i][col]),decimals)==float(r[expected]), (i,col,stats[i][col],r[expected])
                checked+=1
    print("Local matches",len(linked),"market statistics compared",checked,"photo identities checked",len(pics))


if __name__=="__main__":
    check_game()
    check_bridge()
    check_external()
