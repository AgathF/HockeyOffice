"""G8.1 · player evidence and scenario projections on 2026-08-01. Python 3.12."""
import csv, hashlib, math, os, sys
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from statistics import mean, pstdev
HERE=Path(__file__).resolve().parent
DAY="2026-08-01"
LAST="20252026"
SEASONS=("20212022","20222023","20232024","20242025",LAST)
PERSONAL={"direct","proxy"}
MODEL="nhl-individual-3.1"
COMBINE={
    "2024":("2024-06-08","2024-06-12","https://chl.ca/article/chl-talent-shines-during-2024-nhl-combine/"),
    "2025":("2025-06-07","2025-06-07","https://media.nhl.com/site/vasset/public/attachments/2025/06/19060/2025ScoutingCombine_FitnessTestingResults_060725_FINAL.pdf"),
    "2026":("2026-06-06","2026-06-06","https://media.nhl.com/site/vasset/public/attachments/2026/06/19913/FitnessResults_060626___FINAL.pdf")}
LEADERS=[
    ("Messier", "2026-06-09","https://www.nhl.com/news/topic/playoffs/mark-messier-nhl-leadership-award-winners-complete-list-288172778",
     {"8476455":2026,"8471214":2025,"8476885":2024,"8474564":2023,"8471685":2022,"8473422":2017,"8473604":2015,"8471675":2010}),
    ("4N_C","2025-01-31","https://media.nhl.com/site/vasset/public/attachments/2025/01/18607/MorningSkate013125.pdf",
     dict.fromkeys("8471675 8477493 8475167 8479318".split(),2025)),
    ("4N_A","2025-01-31","https://media.nhl.com/site/vasset/public/attachments/2025/01/18607/MorningSkate013125.pdf",
     dict.fromkeys("8478402 8480069 8478427 8475798 8478420 8475218 8474578 8477939 8479314 8479325".split(),2025))]
NEW_WEAK={"dribbling","teamwork","strength","dexterity","recovery","concentration","composure","leadership","g_lateral","g_balance","g_composure","g_breakaway"}
LIMITS={
 "passing":"Решающие и вторые передачи зависят от реализации партнёров. Вне НХЛ число передач за матч не знает времени владения.",
 "finishing":"В НХЛ учитываются ожидаемые голы одной модели. Голы за матч в других лигах не разделяют объём и реализацию.",
 "off_puck":"Бросок и индивидуальный xG не описывают открывания, которые не закончились передачей.",
 "discipline":"Внешние протоколы иногда различают только штрафные минуты. Драка и малый штраф неравнозначны.",
 "g_reaction":"Разность ожидаемых и фактических голов зависит от качества модели. Процент сейвов вне НХЛ слабо отражает реакцию.",
 "g_shot_read":"Наблюдается исход броска, координаты обзора вратаря неизвестны.",
 "g_rebound_control":"Число повторных попыток зависит от того, успели ли защитники на подбор.",
 "positioning":"Пятёрки и качество соперников известны на уровне игр. Полного состава каждой смены нет.",
 "faceoff":"При оценке учтены соперники и зона. Достоверность ограничена количеством попыток.",
 "endurance":"Нагрузка зависит от роли и тренера. Тест утомления на суше не равен смене на льду.",
 "dribbling":"Заработанные нарушения дают слабое свидетельство давления с шайбой. Владение и число попыток обводки неизвестны.",
 "teamwork":"Соавторство в голах. Состав смены, время в большинстве и реализация партнёров влияют на результат.",
 "composure":"Точность под давлением счёта. Нельзя отделить выбор броска и нервное напряжение.",
 "concentration":"Потери при повышенной нагрузке. Счёт, роли и решения регистраторов могут влиять на число потерь.",
 "strength":"Контакты и масса либо результат теста вне льда. Сила воздействия и скорость столкновения неизвестны.",
 "agility":"Челночный тест на суше. Время поворота на коньках не измерено.",
 "acceleration":"Разгоны выше порога либо косвенная оценка мощности на суше. Первый шаг не измерен.",
 "natural_fitness":"Только аэробный тест. Нет наблюдения долгосрочной устойчивости к травмам.",
 "recovery":"Сохранение интенсивности смен в играх на следующий день. Зависит от расписания и тренера.",
 "dexterity":"Точность броска с неудобной руки. Время перекладки неизвестно.",
 "leadership":"Назначение или награда. Селекция и репутация не измеряют качество указаний.",
 "g_composure":"Следующий бросок после гола в том же периоде. Влияние команды и смены тактики сохраняется.",
 "g_lateral":"Смена стороны на быстром повторном броске. Траектория перемещения вратаря неизвестна.",
 "g_balance":"Повторный бросок с той же стороны. Наблюдается исход, без данных о стойке.",
 "g_breakaway":"Выход с буллита без помех защитника отличается от игры в движении.",
 "g_positioning":"Оценка по зонам бросков. Нет координат коньков в момент выпуска шайбы."}

def check(ok,why):
    if not ok: raise ValueError(why)
def clip(x,cap=3.0):return min(cap,max(-cap,x))
def point(x):return min(99,max(1,math.floor(x+.5)))
def read(folder,name):
    with (folder/(name+".csv")).open(encoding="utf-8-sig",newline="") as f:
        return list(csv.DictReader(f,delimiter=";"))
def write(out,name,rows):
    rows=list(rows)
    check(rows,name)
    with (out/(name+".csv")).open("w",encoding="utf-8-sig",newline="") as f:
        w=csv.DictWriter(f,fieldnames=dict.fromkeys(k for r in rows for k in r),delimiter=";",lineterminator="\n")
        w.writeheader();w.writerows(rows)
def indexed(rows,key="nhl_id"):
    result={r[key]:r for r in rows}
    check(len(result)==len(rows),f"duplicate {key}")
    return result
def seconds(t):
    m,s=map(int,t.split(":"))
    return 60*m+s

def events(path,base,people):
    """Only new contrasts from cached regular season. No off-season history."""
    obs=defaultdict(Counter)
    after_goal,score,totals={},Counter(),Counter()
    games=set()
    prev=None
    shot_bins=defaultdict(Counter)
    game_events=defaultdict(list)
    for r in csv.reader((path/"pbp25.csv").open(encoding="utf-8-sig",newline="")):
        if r[2]!="2" or r[8]=="SO":continue
        game,yr,phase,day,seq,elapsed,_,period,kind,ev=r[:10]
        check(yr==LAST and "2025-10-01"<=day<="2026-04-30",day)
        games.add(game)
        team=r[11]
        sec=seconds(elapsed)
        pid=lambda i:r[i].split(".")[0]
        if ev=="penalty" and r[29] in ("tripping","hooking","holding","holding-the-stick") and r[14] in ("D","N"):
            if pid(32) in base:obs[pid(32)]["obstruction"]+=1
        if ev=="hit":
            a,b=pid(27),pid(28)
            if a in base and b in base and people[b]["weight_kg"] and people[a]["weight_kg"]:
                for who,other,side in [(a,b,"give"),(b,a,"take")]:
                    obs[who][side]+=1
                    obs[who][side+"_kg"]+=float(people[other]["weight_kg"])
        goal=ev=="goal"; save=ev=="shot-on-goal"
        g=pid(23)
        if goal or save or ev=="missed-shot":
            shooter=pid(24 if goal else 21)
            rebound=prev and prev[:3]==(game,period,g) and 0<=sec-prev[3]<=3 and g
            key=(game,period,g)
            next_shot=key in after_goal
            if g and (goal or save):
                after_goal.pop(key,None)
                if goal:after_goal[key]=True
            if r[12] and r[13] and r[14]=="O" and g:
                x,y=89-abs(float(r[12])),float(r[13])
                distance=math.hypot(x,y)
                loc=(sum(distance>k for k in (12,24,38,53)),int(abs(y)>1.25*x),int(bool(rebound)))
                def measure(pid_,family,success):
                    shot_bins[family,loc]["n"]+=1;shot_bins[family,loc]["y"]+=success
                    game_events[pid_].append((family,loc,int(success)))
                if shooter in base and base[shooter]["role"]!="G":
                    if r[18] in ("backhand","between-legs","wrap-around"):
                        measure(shooter,"backhand",save or goal)
                    elif r[18] in ("wrist","snap","slap"):
                        margin=abs(totals[game]-2*score[game,team])
                        pressure=(int(period)==3 and sec>=600 and margin<=1) or kind=="OT"
                        measure(shooter,"late" if pressure else "ordinary",save or goal)
                if (goal or save) and g in base:
                    measure(g,"after" if next_shot else "standard",save)
                    if rebound and abs(prev[4])>=3 and abs(y)>=3:
                        measure(g,"cross" if prev[4]*y<0 else "same",save)
            if goal:
                score[game,team]+=1;totals[game]+=1
        prev=(game,period,g,sec,float(r[13])) if save and r[13] and r[14]=="O" else None
    check(len(games)==1312,"unexpected game coverage")
    for p,items in game_events.items():
        local=defaultdict(Counter)
        for family,z,y in items:
            local[family,z]["y"]+=y;local[family,z]["n"]+=1
        for (f,z),count in local.items():
            n,y=count["n"],count["y"]
            all_=shot_bins[f,z]
            others=all_["n"]-n
            if others<10:continue
            obs[p][f+"_n"]+=n
            obs[p][f+"_y"]+=y
            obs[p][f+"_exp"]+=n*(all_["y"]-y)/others
    shifted=defaultdict(list)
    by_team=defaultdict(list)
    for r in csv.DictReader((path/"box25.csv").open(encoding="utf-8-sig",newline="")):
        if r["seasonIdx"]!="2" or r["position"]=="G" or not r["toi"] or not r["shifts"] or not r["giveaways"]:continue
        day=r["gameDate"]
        check("2025-10-01"<=day<="2026-04-30",day)
        p=r["playerId"]
        t=seconds(r["toi"])
        if t<240 or float(r["shifts"])<5:continue
        game=r["gameid"],r["abbrev"],base[p]["role"]
        shifted[p].append((day,game,t,float(r["shifts"]),float(r["giveaways"])))
        by_team[game].append(t/float(r["shifts"]))
    for p,rows in shifted.items():
        avg=mean(r[2] for r in rows)
        prior=None
        for day,game,t,shifts,losses in sorted(rows):
            load="hard" if t>=1.1*avg else "base"
            obs[p][load+"_giveaways"]+=losses;obs[p][load+"_sec"]+=t
            d=date.fromisoformat(day)
            if prior:
                gap=(d-prior).days
                rest="short" if gap==1 else "rest"
                obs[p][rest+"_pace"]+=t/shifts-mean(by_team[game])
                obs[p][rest+"_games"]+=1
            prior=d
    return obs


def adjust(context,rows,scale=16):
    """Explanatory weighted ridge. Predictors standardised before regularisation."""
    keys=list(rows)
    check(len(keys)>=30,"ridge sample")
    vectors=[context[p] for p in keys]
    n=len(vectors[0])
    x=[]
    for j in range(n):
        col=[v[j] for v in vectors]
        m,s=mean(col),pstdev(col)
        x.append([clip((v-m)/(s or 1),4.0) for v in col])
    y=[rows[p][0] for p in keys];w=[min(1,rows[p][1]/800) for p in keys]
    beta=[0.0]*n
    resid=y.copy()
    for _ in range(35):
        offset=sum(a*b for a,b in zip(w,resid))/sum(w)
        resid=[v-offset for v in resid]
        for j,c in enumerate(x):
            norm=sum(t*t*wt for t,wt in zip(c,w))
            d=(sum(t*z*wt for t,z,wt in zip(c,resid,w))-scale*beta[j])/(norm+scale)
            beta[j]+=d
            resid=[z-d*t for z,t in zip(resid,c)]
    return dict(zip(keys,resid))

def build(src,out):
    check(src!=out,"use separate output")
    out.mkdir(exist_ok=True,parents=True)
    inputs=Path(os.environ.get("NHL_SKILLS_CACHE",src.parents[2]/"skills"))
    hashes=indexed(read(src,"RatingInputs"),"file")
    for path in ["pbp25.csv","box25.csv"]:
        with (inputs/path).open("rb") as f:check(hashlib.file_digest(f,"sha256").hexdigest()==hashes["skills/"+path]["sha256"],path)
    players=indexed(read(src,"Players"));base=indexed(read(src,"PlayerPotential"))
    style=indexed(read(src,"PlayerStyle"));events2=indexed(read(src,"SkillEvents"))
    spec=indexed(read(src,"SkillDictionary"),"skill")
    roster=read(out,"ProjectedSeasonRoster") if (out/"ProjectedSeasonRoster.csv").exists() else read(src,"OpeningPlayers")
    core={r["nhl_id"]:r["organization"] for r in roster if r["projected_group"]=="regular"}
    check(len(base)==len(players)==2328 and len(spec)==58 and len(core)==640,"baseline")
    raw=defaultdict(dict)
    for r in read(src,"PlayerSkills")+read(src,"GoalieSkills"):
        p,k=r["nhl_id"],r["skill"]
        check(k not in raw[p] and spec[k]["skill_index"]==r["skill_index"],(p,k))
        raw[p][k]=r
    ts=defaultdict(dict)
    for r in read(src,"SeasonStats")+read(src,"GoalieStats"):
        if r["game_type"]!="2":continue
        check(r["season"] in SEASONS and r["league"]=="NHL","season")
        ts[r["nhl_id"]].setdefault(r["season"],{}).update(r)
    phys=defaultdict(dict)
    for r in read(src,"TrackingStats"):
        if r["game_type"]=="2":
            check(r["season"] in SEASONS,"tracking season")
            phys[r["nhl_id"],r["season"]][r["metric"]]=float(r["value"])
    obs=events(inputs,base,players)
    clean=single_family(src,base,ts,phys)
    signals=[];updates=defaultdict(list);samples=[];validation=[]
    def add(p,k,label,n,unit,x,expected,k0,delta,source,season=LAST,klass="proxy"):
        if k not in raw[p] or n<=0:raise ValueError((p,k,n))
        weight=n/(n+k0)
        effect=clip(delta*weight,6)
        row=dict(nhl_id=p,skill=k,signal=label,season=season,sample_n=round(n,4),sample_unit=unit,
                 observed=round(x,6),reference=round(expected,6) if expected is not None else None,
                 prior_n=round(k0,4),weight=round(weight,6),change=round(effect,6),evidence=klass,
                 source=source,as_of=DAY,model=MODEL,role=base[p]["role"],host_only=1)
        signals.append(row);updates[p,k].append(row)
    for p,d in obs.items():
        role=base[p]["role"]
        if role=="G" and events2.get(p,{}).get("box_match")!="1":continue
        def residual(field):
            return (d[field+"_y"]-d[field+"_exp"])/d[field+"_n"]
        for family,k,minimum,k0,mult,control in [
            ("after","g_composure",18,180,185,"standard"),
            ("cross","g_lateral",5,40,65,None),
            ("same","g_balance",8,80,95,None),
            ("late","composure",8,45,38,"ordinary"),
            ("backhand","dexterity",5,25,36,None)]:
            n=d[family+"_n"]
            if n<minimum or (control and d[control+"_n"]<35):continue
            ref=d[family+"_exp"]/n
            if control:ref+=residual(control)*d[control+"_n"]/(d[control+"_n"]+80)
            value=d[family+"_y"]/n
            add(p,k,family,n,"attempts",value,ref,k0,mult*(value-ref),"pbp25.csv")
        if role=="G":continue
        if d["short_games"]>=5 and d["rest_games"]>=15:
            n=d["short_games"]
            x=d["short_pace"]/n;ref=d["rest_pace"]/d["rest_games"]
            add(p,"recovery","back_to_back_shift_residual",n,"games",x,ref,16,2.1*(x-ref),"box25.csv")
        if d["hard_sec"]>=7200 and d["base_sec"]>=18000:
            n=d["hard_sec"]/60
            x=d["hard_giveaways"]*60/n;ref=3600*d["base_giveaways"]/d["base_sec"]
            add(p,"concentration","high_load_giveaways60",n,"minutes",x,ref,500,2.5*(ref-x),"box25.csv")
        n=d["give"]+d["take"]
        if n>=30 and d["give"]>=6 and d["take"]>=6:
            # Size and contact direction influence leverage, actual impact force remains unknown.
            target=d["give_kg"]/d["give"]
            mass=float(players[p]["weight_kg"])
            differential=(mass-(92 if role=="D" else 89))*.3+(target-90)*.15+4*(d["give"]/n-.50)
            add(p,"strength","contact_size_mix",n,"contacts",differential,0,85,differential,"pbp25.csv|Players")
    for p,r in events2.items():
        if r["role"]=="G" and int(r["so_sa"])>=4:
            n=int(r["so_sa"]);v=int(r["so_saves"])/n
            mu=sum(int(x["so_saves"]) for x in events2.values() if x["role"]=="G")/sum(int(x["so_sa"]) for x in events2.values() if x["role"]=="G")
            add(p,"g_breakaway","shootout_proxy",n,"shots_on_goal",v,mu,32,28*(v-mu),"SkillEvents")
    # Use a single 5v5 provider, and only the latest window with lineup QoC/QoT.
    five={}
    if (out/"SkaterFiveOnFive.csv").exists():
        five_rows=read(out,"SkaterFiveOnFive")
        check(all(r["season"] in SEASONS and r["as_of"]==DAY for r in five_rows),"5v5 horizon")
        five=indexed([r for r in five_rows if r["season"]==LAST and r["game_type"]=="2" and r["xg_family"]=="MoneyPuck_5v5" and r["xgf_pct"] and r["ozs_pct"]])
    for role in ["F","D"]:
        group={p:y[LAST] for p,y in ts.items() if LAST in y and base[p]["role"]==role and
               style[p]["teammate_overall"] and style[p]["opponent_overall"] and float(y[LAST]["toi_seconds"])>=12000}
        context={};team=defaultdict(list)
        for p,r in group.items():
            club=r["clubs"]
            if "|" not in club:team[club].append(p)
        for p,r in group.items():
            club=r["clubs"]
            team_pp=[float(style[z]["pp_minutes_est_202526"]) for z in team[club] if z!=p and style[z]["pp_minutes_est_202526"]]
            context[p]=[float(style[p][k]) for k in ("teammate_overall","opponent_overall","avg_minutes")]
            context[p]+=[float(style[p]["pp_minutes_est_202526"] or 0),int(not style[p]["pp_minutes_est_202526"]),
                          mean(team_pp) if team_pp else 0,int(not team_pp)]
        for label,k,c,prior in [("assist2","teamwork",8,650),("obstruction","dribbling",5,750),("five_xgf","positioning",45,650)]:
            rows={};cust={}
            for p,r in group.items():
                n=float(r["toi_seconds"])/60
                if label=="five_xgf":
                    if p not in five or float(five[p]["minutes"])<200:continue
                    n=float(five[p]["minutes"]);v=float(five[p]["xgf_pct"])
                    starts=float(five[p]["ozs_pct"])
                    check(0<=v<=1 and 0<=starts<=1,p)
                    neighbors=[float(five[q]["xgf_pct"]) for q in team[r["clubs"]] if q!=p and q in five]
                    cust[p]=context[p]+[starts,mean(neighbors) if neighbors else .5,int(not neighbors)]
                elif label=="assist2":
                    if not r["secondary_assists"] or not r["primary_assists"]:continue
                    v=float(r["secondary_assists"])*60/n
                    cust[p]=context[p]+[float(r["primary_assists"])*60/n]
                else:
                    v=obs[p]["obstruction"]*60/n
                    cust[p]=context[p]+[float(r["shots"])*60/n]
                rows[p]=(v,n)
            if not rows:continue
            resid=adjust(cust,rows)
            for p,(x,n) in rows.items():
                # No opportunity denominator. A low event count under weak proxies
                # does not justify assigning a latent trait to a player.
                if label in ("obstruction","assist2") and (x*n/60<1.999 or n<300):continue
                source={"assist2":"SeasonStats","obstruction":"pbp25.csv|SeasonStats","five_xgf":"SkaterFiveOnFive"}[label]
                add(p,k,label,n,"minutes",x,x-resid[p],prior,c*resid[p],source+"|PlayerStyle")
    holdout_faceoffs(ts,base,validation)
    # Beta prior by position, estimated on regular-season draws with verified counts.
    for role in ("F","D"):
        rows={p:r for p,r in events2.items() if r["role"]==role and int(r["draws"])>=20 and r["box_match"]=="1"}
        if len(rows)<20:continue
        rates=[int(r["won"])/int(r["draws"]) for r in rows.values()]
        mu=mean(rates);iv=mean(1/int(r["draws"]) for r in rows.values())
        var=(pstdev(rates)**2-mu*(1-mu)*iv)/(1-iv)
        prior=max(50,min(1500,mu*(1-mu)/max(var,.00001)-1))
        validation.append(dict(test="faceoff_beta_prior",role=role,n=len(rates),value=round(prior,4),unit="draws"))
        for p,r in rows.items():
            n=int(r["draws"]);x=int(r["won"])/n
            ref=(float(r["expected_draw_wins"])-float(r["opponent_draw_adjustment"]))/n
            old=int(raw[p]["faceoff"]["value"])
            add(p,"faceoff","beta_draws",n,"draws",x,ref,prior,.35*(82+100*(x-ref)-(old)),"SkillEvents",klass="direct")


    # Old NHL seasons supply selected observed rates only where the v2 window was empty.
    for p,r in base.items():
        if r["prior_basis"]!="reserve" or r["role"]=="G":continue
        for year in ("20222023","20212022"):
            if year not in ts[p]:continue
            u=ts[p][year];n=float(u["toi_seconds"])/60
            if n<120:continue
            for field,k,div in [("goals","finishing",5),("assists","passing",4),("hits","aggression",1.3),
                              ("blocks","shot_block",1.8),("takeaways","stick_check",3),("shots","off_puck",1.2)]:
                if not u[field]:continue
                peers=[s[year] for q,s in ts.items() if year in s and base[q]["role"]==r["role"] and s[year][field] and float(s[year]["toi_seconds"])>18000]
                ref=sum(float(a[field]) for a in peers)*3600/sum(float(a["toi_seconds"]) for a in peers)
                rate=float(u[field])*60/n
                add(p,k,"legacy_"+field,n,"minutes",rate,ref,1300,div*(rate-ref),"SeasonStats",year,
                    "direct" if k in {"aggression","shot_block"} else "proxy")
            break
    # Cohort evidence outside the NHL is local to the same league/position.
    external_observations(out,src,base,add,validation,updates)
    for r in read(HERE,"combine_bands"):
        p,y,t=r["nhl_id"],r["year"],r["test"]
        day,pub,url=COMBINE[y]
        check(players[p]["draft_year"]==y and day<=DAY and pub<=DAY,p)
        # One-sided capture. Only positive evidence, no penalty to unlisted athletes.
        key={"agility_l":"agility","agility_r":"agility","sprint":"acceleration","peak":"acceleration",
             "vo2":"natural_fitness","fatigue":"endurance","squat":"strength","bench":"strength",
             "left":"strength","right":"strength"}[t]
        if base[p]["role"]=="G":key={"agility":"g_lateral","natural_fitness":"g_endurance","endurance":"g_endurance"}.get(key)
        if key:
            band=int(r["band"])
            samples.append(dict(nhl_id=p,skill=key,measurement=t,band=band,event_year=y,event_date=None,
                                known_by=day,published_at=pub,retrieved_at="2026-12-18",source_url=url))
    for measurement,publication,url,winners in LEADERS:
        for p,year in winners.items():
            samples.append(dict(nhl_id=p,skill="leadership",measurement=measurement,band=2 if measurement!="4N_A" else 1,
                                event_year=str(year),event_date=None,known_by=publication,published_at=publication,
                                retrieved_at="2026-12-18",source_url=url))
    pool=defaultdict(list)
    for s in samples:
        pool[s["nhl_id"],s["skill"],s["event_year"]].append(s)
    for (p,k,y),items in pool.items():
        x=mean(r["band"] for r in items)
        delta=(4+2*x if k=="leadership" else 2+1.5*x)
        add(p,k,"|".join(s["measurement"] for s in items),len(items),"observations",x,None,
            1+.33*(2026-int(y)),delta,"SkillSamples",y)
    weights=defaultdict(dict)
    for k,m in spec.items():
        for item in m["roles"].split("|"):
            if item:
                role,w=item.split("=")
                weights[role][k]=int(w)
    check(len(weights)==18 and all(sum(d.values())==100 for d in weights.values()),"weights")
    tiers=read(HERE,"roles")
    results=[];profiles=[];numbers=defaultdict(Counter);support=defaultdict(Counter)
    details=defaultdict(set);clubs=defaultdict(Counter);stats=Counter()
    for p,r in base.items():
        role=r["role"];age=int(r["age"]);a=players[p];v=style[p]
        check(r["as_of"]==DAY and a["as_of"]==DAY and int(a["age"])==age,p)
        birth=date.fromisoformat(a["birth_date"])
        check(age==2026-birth.year-int((birth.month,birth.day)>(8,1)),p)
        vals={};evid=Counter();supported=set();mask=0
        check(len(raw[p])==(24 if role=="G" else 34),p)
        for k,b in raw[p].items():
            old=int(b["value"]);kind=b["evidence"]
            contributions=updates.get((p,k),[])
            signal=[s["signal"] for s in contributions]
            replacement=clean.get((p,k))
            group_anchor=role=="G" and b["method"]=="level_prior" and (p,"_goalie_level") in clean
            anchor=clean[p,"_goalie_level"][0] if group_anchor else old if replacement is None else replacement[0]
            change=sum(s["change"] for s in contributions)
            value=point(anchor+clip(change,7))
            vals[k]=value
            if contributions and kind not in PERSONAL:
                kind="direct" if any(s["evidence"]=="direct" for s in contributions) else "proxy"
            context_n,context_unit,years=v2_support(p,k,b,r,events2,phys,ts)
            if replacement:_,context_n,context_unit,years,measure,origin=replacement
            n=contributions[0]["sample_n"] if contributions else context_n
            unit=contributions[0]["sample_unit"] if contributions else context_unit
            if kind in PERSONAL:
                check(n>0,(p,k,n,b))
                supported.add(k)
            else:mask|=1<<int(b["skill_index"])
            evid[kind]+=1
            count=numbers[k]
            count[kind]+=1;count["changed"]+=int(old!=value)
            count["added"]+=int(kind in PERSONAL and b["evidence"] not in PERSONAL)
            count[b["confidence"]]+=1
            if p in core:
                c=clubs[core[p]];c[kind]+=1;c["total"]+=1
                c["v2_individual"]+=int(b["evidence"] in PERSONAL)
                c[role+"_count"]+=1;c[role+"_individual"]+=int(kind in PERSONAL)
            sources=list(dict.fromkeys([s["source"] for s in contributions]))
            if group_anchor:sources.append("GoalieStats")
            if replacement:sources.append(origin)
            elif b["signal"]:sources.append("GoalieSkills" if role=="G" else "PlayerSkills")
            if not sources:sources=["PlayerPotential"]
            if replacement:details[k].add(measure)
            for item in contributions:details[k].add(item["signal"])
            if kind in PERSONAL:support[k][unit]+=n
            results.append(dict(nhl_id=p,skill=k,skill_index=b["skill_index"],role=role,value=value,
                evidence=kind,confidence=b["confidence"],tentative=int(k in NEW_WEAK and kind=="proxy"),sample_n=n,sample_unit=unit,base_n=context_n,
                base_unit=context_unit,base_seasons=years,signal="|".join(([measure] if replacement else [b["signal"]] if b["signal"] else [])+signal),
                anchor_value=round(anchor,5),anchor_method="goalie_level_regular" if group_anchor else "regular_single_family" if replacement else "v2",
                update_n=len(contributions),update_seasons="|".join(dict.fromkeys(s["season"] for s in contributions)),
                source="|".join(sources),v2_value=old,v2_evidence=b["evidence"],base_method=b["method"],
                as_of=DAY,model=MODEL,host_only=1))
        ratings={name:sum(vals[k]*w for k,w in terms.items())/100 for name,terms in weights.items() if set(terms)<=set(vals)}
        overall=point(ratings[role])
        stats["overall_changed"]+=int(overall!=int(r["overall"]))
        stats["max_delta"]=max(stats["max_delta"],abs(overall-int(r["overall"])))
        traits=trajectory(r,ts[p],overall)
        tactical=tactics(tiers,role,vals,supported,overall)
        if p in core:clubs[core[p]]["players"]+=1
        check(not (set(tactical["strengths"].split("|"))-set([""])-supported),p)
        weighted=sum(w for k,w in weights[role].items() if k in supported)
        tentative=sum(w for k,w in weights[role].items() if k in supported and k in NEW_WEAK)
        recent={year:int(float(row["gp"])) for year,row in ts[p].items() if year in SEASONS[-3:]}
        recent_n=sum(recent.values());recent_last=recent.get(LAST,0)
        seasons_n=sum(n>=(10 if role=="G" else 20) for n in recent.values())
        robust=weighted-tentative
        enough=(recent_n>=(50 if role=="G" else 90) and recent_last>=(15 if role=="G" else 25) and seasons_n>=2)
        rating_confidence="medium" if robust>=50 and weighted>=60 and enough else "low" if weighted>=25 and recent_n>=10 else "insufficient"
        profiles.append(dict(nhl_id=p,person_id=a["person_id"],age=age,role=role,overall=overall,**traits,
                    rating_confidence=rating_confidence,rating_support_pct=weighted,tentative_weight_pct=tentative,
                    rating_sample_gp=recent_n,rating_sample_seasons=seasons_n,rating_last_gp=recent_last,
                    **tactical,direct=evid["direct"],proxy=evid["proxy"],prior=evid["age"]+evid["group"],prior_mask=mask,
                    profile_support="prior_only" if not supported else "partial" if len(supported)<len(vals)/2 else "majority",position_main=v["position_main"],position_map=v["position_map"],position_extra=v["position_extra"],
                    deployment=v["deployment"],stability=v["stability"],stability_basis=v["stability_basis"],stability_blocks=v["stability_blocks"],
                    injury_tendency=v["injury_tendency"],injury_basis=v["injury_basis"],injury_confidence=v["injury_confidence"],
                    as_of=DAY,model=MODEL,host_only=1,v2_overall=r["overall"],v2_potential=r["potential"],confidence=r["confidence"],
                    **{"role_"+z:val for z,val in ratings.items()}))
    audit=[]
    for k,r in spec.items():
        c=numbers[k];ind=c["direct"]+c["proxy"]
        limits=LIMITS.get(k,"Только групповой ориентир. Нет достаточно близкого личного наблюдения." if not ind
            else "Точность зависит от роли, выборки и полноты протокола. Рейтинг остаётся расчётным.")
        audit.append(dict(skill=k,kind=r["kind"],skill_index=r["skill_index"],name_ru=r["name_ru"],
              desired_measurement=r["observation_needed"],direct_observation={"speed":"max_speed","faceoff":"faceoff_wins / faceoffs","discipline":"minor_penalties",
              "aggression":"hits","shot_block":"blocks","shootout":"so_goals / so_attempts","g_shootout":"so_saves / so_sa"}.get(k),
              base_model=r["signals"],base_extra=r["v2_signals"],updates="|".join(sorted(details[k])),
              method=("single_family+context" if k in {"g_shot_read","g_reaction","g_rebound_control","positioning","finishing","net_front","off_puck"} else
                      "v2+SkillSignals" if details[k] else "v2" if ind else "prior"),
              direct=c["direct"],proxy=c["proxy"],age=c["age"],group=c["group"],individual=ind,added=c["added"],
              medium=c["medium"],low=c["low"],sample_totals="|".join(f"{u}={x:.2f}" for u,x in sorted(support[k].items())),
              changed=c["changed"],limitations=limits,model=MODEL,as_of=DAY))
    cover=[]
    check(len(clubs)==32,"clubs")
    for club,c in sorted(clubs.items()):
        check(c["players"]==20,club)
        cover.append(dict(club=club,players=c["players"],total=c["total"],direct=c["direct"],proxy=c["proxy"],
                      v2_individual=c["v2_individual"],individual=c["direct"]+c["proxy"],
                      individual_pct=round(100*(c["direct"]+c["proxy"])/c["total"],3),
                      **{k+"_pct":round(100*c[k+"_individual"]/c[k+"_count"],3) for k in ("F","D","G")},as_of=DAY))
    check(len(results)==76392 and len(profiles)==2328,"skill size")
    check(all(1<=r["overall"]<=r["potential"]<=99 for r in profiles),"potential bounds")
    check(len({(r["nhl_id"],r["skill"],r["signal"],r["season"]) for r in signals})==len(signals),"duplicate signals")
    checks=Counter(r["evidence"] for r in results)
    stats.update(checks);stats["types_with_evidence"]=sum(bool(r["individual"]) for r in audit)
    stats["ratings_changed"]=sum(int(x["changed"]) for x in audit)
    stats["core_v2_individual"]=sum(c["v2_individual"] for c in cover)
    stats["five_on_five"]=len(five)
    for level in ("medium","low","insufficient"):stats["support_"+level]=sum(r["rating_confidence"]==level for r in profiles)
    stats["players_with_evidence"]=sum(r["direct"]+r["proxy"]>0 for r in profiles)
    stats["core_individual"]=sum(c["individual"] for c in cover)
    stats["core_total"]=sum(c["total"] for c in cover)
    check(stats["core_total"]==21120,stats)
    for test,value in stats.items():
        total=len(base) if test.startswith("support_") or test in ("players_with_evidence","overall_changed","max_delta","five_on_five") else 58 if test=="types_with_evidence" else stats["core_total"] if test.startswith("core_") else len(results)
        validation.append(dict(test=test,role="all",n=total,value=value,unit="count" if test!="max_delta" else "rating"))
    for name,rows in [("SkillEvidence",results),("SkillAudit",audit),("SkillSamples",samples),("SkillSignals",signals),
                      ("SkillCoverageClub",cover),("PlayerProfileV3",profiles),("SkillValidation",validation)]:
        write(out,name,rows)
    print("G8.1 skills",dict(stats))


def single_family(src,base,ts,metrics):
    """Replace xG-sensitive grades; do not aggregate provider totals or residuals."""
    groups=defaultdict(list);idx=defaultdict(Counter)
    weights=dict(zip(SEASONS[-3:],(.45,.70,1)))
    for table in ("AdvancedStats","GoalieStats"):
        for r in read(src,table):
            p,y=r["nhl_id"],r["season"]
            if r["game_type"]!="2" or r["xg_family"]!="IceAnalytics" or y not in weights:continue
            category=base[p]["role"]
            check((category=="G")==("gsax" in r),"family role")
            b=ts[p][y];m=metrics[p,y]
            fields=("gsax","shots_against","high_danger_shots_against","high_danger_saves","rebound_attempts_against") if category=="G" else ("goals","shots","ixg","high_danger_chances")
            sample={k:float(r[k] if k in r else b[k]) for k in fields}
            sample["minutes"]=float(r["toi_seconds"])/60;sample["gp"]=float(r["gp"])
            if category!="G":
                for key in ("xga60","xgf_pct","cf_pct"):
                    sample[key]=float(r[key])*sample["minutes"]
                if "high_sog" in m:
                    sample["high_sog"]=m["high_sog"];sample["edge_minutes"]=sample["minutes"]
                if "crease_sog" in m and "slot_low_sog" in m:
                    sample["crease_sog"]=m["crease_sog"]+m["slot_low_sog"]
                    sample["slot_minutes"]=sample["minutes"]
            else:
                for zone in ("g_near","g_point"):
                    if zone+"_sa" in m and zone+"_saves" in m:
                        for field in ("_sa","_saves"):sample[zone+field]=m[zone+field]
            groups[p].append((y,sample));idx[category,y].update(sample)
    result={}
    for p,rows in groups.items():
        role=base[p]["role"];combined=Counter();expected=Counter()
        for year,row in sorted(rows):
            league=idx[role,year]
            for k,x in row.items():
                combined[k]+=weights[year]*x
                denom={"high_danger_saves":"high_danger_shots_against","rebound_attempts_against":"shots_against","gsax":"shots_against",
                       "g_near_saves":"g_near_sa","g_point_saves":"g_point_sa","high_sog":"edge_minutes","crease_sog":"slot_minutes"}.get(k,"minutes")
                if league[denom]:expected[k]+=weights[year]*league[k]*row[denom]/league[denom]
        n=combined["gp"]
        center=74+10*n/(n+(8 if role=="G" else 16))
        den="shots_against" if role=="G" else "minutes"
        exposure=round(combined[den],4);years="|".join(sorted(y for y,_ in rows))
        def grade(k,contrast,label):
            table="GoalieStats" if role=="G" else "AdvancedStats|SeasonStats"
            if "edge" in label:table+="|TrackingStats"
            result[p,k]=(center+clip(contrast,15),exposure,"weighted_"+den,years,label,table)
        def delta(k,scale,prior,unit="minutes"):
            return clip((combined[k]-expected[k])*scale/(combined[unit]+prior),16)
        if role=="G":
            # Preserve a common-level prior without carrying pooled playoff xG into
            # unmeasured glove, pad and stick values. No personal credit for it.
            gs=delta("gsax",800,1500,"shots_against")
            hd=delta("high_danger_saves",300,600,"high_danger_shots_against")
            result[p,"_goalie_level"]=(center+.7*gs, None, None, None, "", "GoalieStats")
            grade("g_reaction",.35*gs+.45*hd+.20*delta("g_near_saves",175,500,"g_near_sa"),"gsax_hd_edge_near")
            grade("g_shot_read",.35*gs+.45*hd+.20*delta("g_point_saves",270,350,"g_point_sa"),"gsax_hd_edge_point")
            grade("g_rebound_control",delta("rebound_attempts_against",-180,1200,"shots_against"),"rebound_rate")
        else:
            g=delta("goals",660,360)
            finish=100*(combined["goals"]-combined["ixg"])/(combined["shots"]+100)
            usage=1.75*(combined["minutes"]-(19 if role=="D" else 15)*n)/(n+24)
            grade("finishing",.65*finish+.35*g,"goals_above_ixg")
            grade("off_puck",.30*delta("shots",144,360)+.55*delta("ixg",720,360)+.15*delta("high_sog",240,480,"edge_minutes"),"sog_ixg_edge_high")
            grade("positioning",.55*delta("xgf_pct",.5,720)+.25*delta("cf_pct",.5,720)+.5*usage+delta("xga60",-3.5,850),"territory_xga60_usage")
            grade("net_front",.55*delta("high_danger_chances",240,360)+.45*delta("crease_sog",240,360,"slot_minutes"),"hd_edge_slot")
    check(len(result)==1196*4+132*4,"single-family coverage")
    return result

def holdout_faceoffs(ts,base,validation):
    # Forecast the next observed season without fitting on its outcomes.
    for target in ("20242025",LAST):
        train=SEASONS[SEASONS.index(target)-1]
        rows={}
        for p,years in ts.items():
            r=years.get(train,{})
            if base[p]["role"]!="F" or not r.get("faceoff_wins") or float(r.get("faceoffs") or 0)<20:continue
            rows[p]=(float(r["faceoff_wins"]),float(r["faceoffs"]))
        rates=[x/n for x,n in rows.values()]
        mu=mean(rates);iv=mean(1/n for x,n in rows.values())
        var=(pstdev(rates)**2-mu*(1-mu)*iv)/(1-iv)
        prior=max(50,min(1500,mu*(1-mu)/max(var,.00001)-1))
        errors=defaultdict(list)
        for p,(x,n) in rows.items():
            r=ts[p].get(target,{})
            if not r.get("faceoff_wins") or float(r.get("faceoffs") or 0)<20:continue
            y=float(r["faceoff_wins"])/float(r["faceoffs"])
            for name,pred in (("raw",x/n),("group",mu),("eb",(x+prior*mu)/(n+prior))):
                errors[name].append((y-pred)**2)
        for name,loss in errors.items():
            validation.append(dict(test="draws_"+name+"_"+target,role="F",n=len(loss),
                value=round(math.sqrt(mean(loss)),6),unit="rmse_fraction"))

def trajectory(profile,years,now):
    role=profile["role"];age=int(profile["age"])
    pivot={"F":26.5,"D":27.7,"G":28.6}[role]
    # Adjacent completed regular seasons only. No raw xG pooling across providers.
    obs=[]
    for year,row in sorted(years.items()):
        gp=int(float(row["gp"]));minutes=float(row["toi_seconds"])/60
        if not gp or not minutes:continue
        if role=="G":
            if not row.get("shots_against") or not row.get("saves"):continue
            n=float(row["shots_against"])
            if n<250:continue
            perf=(float(row["saves"])/n-{"20212022":.907,"20222023":.904,"20232024":.903,"20242025":.900,LAST:.896}[year])*100
        else:
            if minutes<250 or not row["points"]:continue
            n=minutes
            perf=(float(row["points"])*60/minutes)*1.3+.33*(minutes/gp)
        obs.append((year,perf,n))
    trend=0;paired=""
    if len(obs)>=2:
        (a,p1,n1),(b,p2,n2)=obs[-2:]
        if int(b[:4])==int(a[:4])+1 and int(b[:4])>=2024:
            n=min(n1,n2)
            trend=clip((p2-p1)*n/(n+(1000 if role=="G" else 600)),1.5)
            paired=a+"|"+b
    prior=profile["prior_basis"]
    # Partially pool draft information with age and role. No selection-number floor.
    room=12*(.30+1.22/(1+math.exp((now-75)/5.7)))/(1+math.exp((age-pivot+3)/2.3))
    if prior=="draft_age":room=.50*room+.50*max(0,int(profile["potential"])-now)
    ceiling=max(now,point(now+room+trend*min(1,room/3)))
    spread=(7 if prior!="nhl_sample" else 5 if int(profile["regular_gp"])<40 else 3)+(role=="G")
    q=dict(potential=ceiling,potential_low=max(now,ceiling-spread),potential_high=min(99,ceiling+spread),
           potential_basis="age_role"+("_draft_prior" if prior=="draft_age" else "")+("_trend" if paired else ""),
           development_trend=round(trend,5) if paired else None,trend_seasons=paired,
           age_stage="prospect" if age<22 else "growth" if age<pivot-2 else "veteran" if age>pivot+3 else "plateau")
    val=now
    for yr in range(1,6):
        a=age+yr-1
        learning=.30+1.22/(1+math.exp((val-75)/5.7))
        gain=2.2*learning/(1+math.exp((a-pivot+1.5)/2.45))
        drift=max(0,a-pivot-2)
        wear=.21*drift*drift/(3+drift)
        val=max(1,min(ceiling,val+gain-wear+trend*.55**yr))
        q["projected_"+str(yr)+"y"]=point(val)
    return q

def tactics(tiers,role,vals,supported,overall):
    rank={};levels={};titles={}
    for entry in tiers:
        if entry["role"]!=role:continue
        key=entry["key"];titles[key]=entry["title"]
        weights=dict(zip(entry["terms"].split(),[26,21,17,12,10,8,6],strict=True))
        score=sum(vals[k]*w for k,w in weights.items())/100
        percent=sum(w for k,w in weights.items() if k in supported)
        levels[key]=percent
        if percent>=25:rank[key]=score
    order=sorted(rank,key=lambda z:(-rank[z],z))
    neutral=len(order)<2 or rank[order[0]]-rank[order[-1]]<.5
    main={"F":"flex","D":"general","G":"balanced"}[role] if neutral else order[0]
    strong=sorted([k for k in supported if vals[k]>=overall+2],key=lambda k:(-vals[k],k))
    weak=sorted([k for k in supported if vals[k]<=overall-2],key=lambda k:(vals[k],k))
    return dict(primary_tactic=main,secondary_tactic=None if neutral else order[1],
        tactic_basis="neutral_prior" if neutral else "supported_projection",style_ru=titles[main],
        primary_evidence_pct=levels[main],strengths="|".join(strong[:3]),weaknesses="|".join(weak[:3]))

def v2_support(p,k,b,r,events,metrics,seasons):
    """Report the observed exposure, not a fictional effective iid sample."""
    if b["evidence"] not in PERSONAL:return None,None,None
    event={"shootout":"so_attempts","g_shootout":"so_sa","coordination":"tip_attempts","g_recovery":"repeat_sa",
           "g_concentration":"idle_sa","g_endurance":"heavy_sa","g_puck_freeze":"saves"}
    if k in event:return int(events[p][event[k]]),event[k],LAST
    if k in ("g_angle","g_post","g_positioning"):
        zones={"g_angle":["mid"],"g_post":["sharp"],"g_positioning":["sharp","mid","near","point"]}[k]
        return int(sum(metrics[p,LAST].get("g_"+z+"_sa",0) for z in zones)),"shots_against",LAST
    if k in ("speed","acceleration","skating"):
        field={"speed":"max_speed","acceleration":"bursts_20plus","skating":"distance_mi"}[k]
        years=[y for y in SEASONS[-3:] if field in metrics[p,y] or (k=="skating" and "distance_km60" in metrics[p,y])]
        return len(years),"tracking_seasons","|".join(years)
    if k=="faceoff":
        n=sum(float(row["faceoffs"]) for y,row in seasons[p].items() if y in SEASONS[-3:] and row["faceoffs"])
        if n>0:return int(n),"regular_draws",r["seasons"]
    # Aggregate context in v2 includes playoffs at 0.35 weight. Preserve raw games in separate profiles.
    return int(r["regular_gp"])+int(r["playoff_gp"]),"games_in_window",r["seasons"]

def external_observations(out,src,base,add,validation,updates):
    other=read(out,"OtherLeagueStats") if (out/"OtherLeagueStats.csv").exists() else []
    conflicts={(r["nhl_id"],r["league"],r["season"]) for r in other if r["review_fields"] and r["game_type"]=="2"}
    rows=[r for r in read(src,"ScaleProfiles") if r["league"]=="KHL" and r["season"]==LAST and
          r["as_of"]==DAY and r["minutes"] and float(r["minutes"])>=120]
    for role in ("F","D"):
        players=[r for r in rows if r["position"]==role]
        for field,key in [("goals_per60","finishing"),("assists_per60","passing"),("shots_per60","off_puck"),
                          ("hits_per60","aggression"),("blocks_per60","shot_block")]:
            rates=[float(r[field]) for r in players if r[field]]
            if len(rates)<30:continue
            mu,sd=mean(rates),pstdev(rates)
            for r in players:
                p=r["nhl_id"]
                if p not in base or base[p]["role"]!=role or not r[field] or base[p]["prior_basis"]=="nhl_sample":continue
                if r["comparison_note"].startswith("games=") or (p,"KHL",LAST) in conflicts:continue
                add(p,key,"KHL_"+field,float(r["minutes"]),"minutes",float(r[field]),mu,650,
                    3*clip((float(r[field])-mu)/sd,2),"ScaleProfiles",LAST,
                    "direct" if key in {"aggression","shot_block"} else "proxy")

    # Compare only within the observed league/role cohort. Selection into the data
    # follows NHL rights or a draft, so a raw PPG cannot act as an NHL-equivalent.
    groups=defaultdict(list)
    for r in other:
        check(r["season"] in SEASONS and r["as_of"]==DAY and r["nhl_id"] in base,"history")
        if (r["season"] not in SEASONS[-3:] or r["review_fields"] or r["game_type"]!="2"
                or r["confidence"] not in {"high","medium"} or not r["gp"] or float(r["gp"])<10):continue
        p=r["nhl_id"]
        if base[p]["role"]!=r["role"]:continue
        groups[r["league"],r["role"]].append(r)
    count=0
    for (league,role),cohort in sorted(groups.items()):
        for field,k,per_game,scale in [("goals","finishing",True,4),("assists","passing",True,4),
                    ("hits","aggression",True,3),("blocks","shot_block",True,3),
                    ("shots","off_puck",True,3),("pim","discipline",True,-2),
                    ("save_pct","g_reaction",False,2.5)]:
            if k.startswith("g_")!=(role=="G"):continue
            entries={};rates={}
            for r in sorted(cohort,key=lambda r:(r["season"],float(r["gp"]))):
                if not r[field]:continue
                p=r["nhl_id"];entries[p]=r
                rates[p]=float(r[field])/(float(r["gp"]) if per_game else 1)
            if len(entries)<10:continue
            for p,r in entries.items():
                if base[p]["prior_basis"]=="nhl_sample" or (p,k) in updates:continue
                same=[x for q,x in rates.items() if q!=p and entries[q]["season"]==r["season"]]
                peers=same if len(same)>=9 else [x for q,x in rates.items() if q!=p]
                mu=mean(peers);sd=pstdev(peers)
                if not sd:continue
                weight=1+.35*(2025-int(r["season"][:4]))
                add(p,k,league+"_"+field+("_gp" if per_game else ""),float(r["gp"]),"games",rates[p],mu,weight*52,
                    scale*clip((rates[p]-mu)/sd,2),"OtherLeagueStats",r["season"],
                    "direct" if k in {"aggression","shot_block"} else "proxy")
                count+=1
    validation.append(dict(test="other_league_signals",role="all",n=len(other),value=count,unit="observations"))

if __name__=="__main__":
    if len(sys.argv)!=3:raise SystemExit("skills.py INPUT OUTPUT")
    build(Path(sys.argv[1]).resolve(),Path(sys.argv[2]).resolve())
