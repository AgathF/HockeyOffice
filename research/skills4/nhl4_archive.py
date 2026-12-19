"""Cross-link verified historical samples without duplicating the NHL player-seasons in v3."""
import collections as C
import csv
import hashlib
import statistics
import unicodedata
from nhl4_scope import indexed, prior, read, out, write

AHL_URL="https://github.com/sportsfantasystats/data_punk_media/blob/136f5f907ef8251a59395e2cee31bde65d75fdee/Living_Course_Modules/Module_5_Team_and_Player_Performance/2_Data/ahl_team_stats_04052026.csv"


def normalize(s):
    return "".join(ch for ch in unicodedata.normalize("NFKD",s.lower()) if ch.isalnum())


def supplement(scope, historical):
    path=out/"nhl4_ahl.csv"
    # Equivalent CRLF/LF and terminal newline are immaterial.
    raw=path.read_text(encoding="utf-8-sig").strip()+"\n"
    assert hashlib.sha256(raw.encode()).hexdigest()=="5f90474cce2e4e4e266347379b9e778edab97cb92552420e20cca0e4440883a9"
    sources = list(csv.DictReader(raw.splitlines()))
    affiliates={x["ahl"]:x["club"] for x in read("Affiliates")}
    affiliates["Bridgeport Islanders"]="NYI"
    prior_teams=C.defaultdict(set)
    for r in read("NHLClubStints"):
        if r["season"] in ("20242025","20252026") and int(r["gp"]):
            prior_teams["nhl"+r["nhl_id"]].add(r["club"])
    for k,r in indexed("Players").items():
        if r["draft_club"] and r["draft_year"]>="2020":
            prior_teams["nhl"+k].add(r["draft_club"])
    for k,r in indexed("Contracts").items():
        if r["start_season"] and r["start_season"]<="20252026":
            prior_teams["nhl"+k].add(r["club"])
    index=C.defaultdict(list)
    for i,r in scope.items():
        index[normalize(r["name_en"])].append(i)
    candidates=C.Counter(normalize(r["PLAYER"]) for r in sources)
    links=C.Counter(r["LINK"] for r in sources)
    accepted=[]
    audit=[]
    for r in sources:
        assert r["DATE"]=="04/05/2026" and r["LEAGUE"]=="ahl" and r["SEASON"]=="2025-2026"
        team=r["TEAM"]
        affiliate=affiliates[team]
        gp=int(r["GP"])
        assert 0<=gp<=76 and int(r["PTS"])==int(r["G"])+int(r["A"])
        key=normalize(r["PLAYER"])
        keys=index.get(key,[])
        i=keys[0] if len(keys)==1 else ""
        if not i or not gp or candidates[key]>1 or links[r["LINK"]]>1:
            reason="unmapped_or_ambiguous_or_did_not_play"
        elif affiliate not in prior_teams[i] or scope[i]["position"]=="G" or scope[i]["quarantine"]:
            reason="hold_no_prior_club_or_wrong_position"
        elif (i,"20252026","AHL","2") in historical:
            reason="existing_season"
        else:
            reason="confirmed_name_parent_prior"
            accepted.append(dict(id=i,nhl_id=i[3:],role=scope[i]["position"],clubs=team,league="AHL",
                gp=gp,goals=r["G"],assists=r["A"],points=r["PTS"],season="20252026",game_type="2",
                source_url=AHL_URL, published_at="",source="EP_AHL_partial",link=r["LINK"],
                reviewed_through="2026-04-05",confidence="medium",match_method="unique_name+parent_affiliate",
                save_pct="",review_fields=""))
        audit.append(dict(id=i,team=team,ep_link=r["LINK"],parent=affiliate,result=reason))
    write("NhlAhlLinks",audit)
    write("NhlAhlPartial",accepted)
    return accepted


def archives(add,scope):
    old={(r["id"],str(r["season"])) for r in prior("PlayerSeasons") if r["stage"]=="draft_snapshot"}
    source=read("OtherLeagueStats")
    existing={("nhl"+r["nhl_id"],r["season"],r["league"],r["game_type"]) for r in source}
    added=supplement(scope,existing)
    print("New AHL",len(added))
    groups=C.defaultdict(list)
    rows=[]
    for r in source+added:
        i="nhl"+r["nhl_id"]
        year=r["season"][:4]
        assert "2021"<=year<="2025"
        role=scope[i]["position"]
        status="eligible"
        if scope[i]["quarantine"] or role!=r["role"] or r["review_fields"] or not int(r["gp"] or 0):
            status="review"
        elif r["league"] in ("KHL","VHL") and scope[i]["rating_id"]!=i:
            status="prefer_primary_registry"
        elif (i,year) in old and r["game_type"]=="2" and r["source"].startswith("NHL_Draft"):
            status="overlap_draft_snapshot"
        elif r["game_type"]!="2":
            status="history_only_PO"
        for key in ["goals","assists"] if role!="G" else ["save_pct"]:
            if not r[key]:
                continue
            gp=int(r["gp"])
            value=float(r[key])
            if key=="save_pct":
                if not 0<=value<=1:
                    continue
            else:
                value/=gp
            row=dict(id=i,season=int(year),league=r["league"],stage="RS" if r["game_type"]=="2" else "PO",
                role=role,team=r["clubs"],gp=gp,feature=key,rate=value,z=None,reference_n=0,status=status,source=r["source"],
                url=r["source_url"],published=r["published_at"],confidence=r["confidence"],match=r["match_method"])
            rows.append(row)
            if status=="eligible":
                groups[r["league"],role,year,key].append(row)
    for (league,role,year,key),items in groups.items():
        ref=[r["rate"] for r in items if r["gp"]>=10]
        for r in items:
            r["reference_n"]=len(ref)
            if len(ref)<12 or statistics.pstdev(ref)<1e-6:
                r["status"]="insufficient_reference"
                continue
            if r["gp"]<5:
                r["status"]="short_sample"
                continue
            z=(r["rate"]-statistics.mean(ref))/statistics.pstdev(ref)
            r["z"]=round(max(-2.5,min(z,2.5)),5)
            metric="dev_"+key+("_gp" if key!="save_pct" else "")
            date="through 2026-04-05" if r["source"]=="EP_AHL_partial" else year+"/"+str(int(year)+1)+" RS"
            add(r["id"],int(year),"RS",r["team"],metric,r["z"],"z",r["gp"],r["source"],r["url"],
                date,r["published"],"derived",r["confidence"],f"{league} {role}, n={len(ref)}, {key} rate={r['rate']:.5f}; proxy within sample")
    write("NhlDevelopment",rows)
    print("Development",C.Counter(r["status"] for r in rows))


def tests(add,scope):
    records=read("SkillSamples")
    samples=C.defaultdict(list)
    for r in records:
        i="nhl"+r["nhl_id"]
        if scope[i]["quarantine"]:
            continue
        assert r["known_by"]<"2026-08-01" and r["published_at"]<"2026-08-01" and r["event_year"]<="2026"
        a=r["skill"]
        if a=="leadership":
            continue
        if a=="natural_fitness":
            a="endurance"
        assert a in ("strength","acceleration","agility","endurance","g_endurance","g_lateral")
        samples[i,r["event_year"],a,r["source_url"],r["published_at"]].append(r)
    for (i,y,a,url,pub),s in samples.items():
        add(i,int(y)-1,"combine","","combine_"+a,statistics.mean(int(r["band"]) for r in s),
            "band",len(s),"Draft Combine",url,s[0]["event_date"] or "by "+s[0]["known_by"],
            pub,"proxy","high","Off-ice only. Top performers. "+",".join(r["measurement"]+":"+r["band"] for r in s))
    write("NhlOffIce",records)
    print("Aggregated combine",len(samples))
