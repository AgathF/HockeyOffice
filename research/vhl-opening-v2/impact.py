"""Construct, verify and account for a new-career-only difference to RC8."""
from collections import Counter
import json
from patch import BASE, KEYS, OPS, content, project, require, sha, table
from baseline import (out,work,read,idx,base,parents,slot,names,rows,v,q,prev,check8,clubs,vc,foreign)

def build(proofs):
    spec=idx(read(work/"approved.tsv","\t"),"rating_id")
    original=idx(rows,"rating_id")
    before=content(base)
    require(before==(work/"RC8.json").read_bytes(),"baseline drift")
    planned=json.loads(before)
    projected=idx(planned["rows"],"rating_id")
    operations=[]
    for k,item in spec.items():
        require(k in q and k not in prev,"not an unresolved RC8 player")
        old=original[k]
        team=slot[item["team"]]
        parent=int(item["parent"])
        require(parent==-1 or parents[str(team+55)]==parent,"parent")
        doc=next(d for d in proofs[k] if item["proof"] in d["url"] and d["club"]==item["team"]
                 and d["type"] in ("confirm","change") and d["confidence"]=="высокая")
        require(bool(doc["date"]) and doc["date"]<"2026-08-01","date")
        new=projected[k]
        new.update(club=team+55,owner=team if parent==-1 else parent,loan=0 if parent==-1 else team+55)
        require(old!=new,"empty op")
        op=dict(id=old["id"],rating_id=k,publication=doc["date"],source=doc["url"],reason=item["reason"])
        for field in KEYS:
            op["old_"+field]=old[field]
            op["new_"+field]=new[field]
        operations.append(op)
    inverse=[]
    for row in reversed(operations):
        x=row.copy()
        for key in KEYS:
            x["old_"+key],x["new_"+key]=x["new_"+key],x["old_"+key]
        x["reason"]="Вернуть состояние RC8. "+row["reason"]
        inverse.append(x)
    planned["stage"]="proposal"
    forward,reverse=table(operations,OPS),table(inverse,OPS)
    manifest=dict(base=BASE,parents=parents,count=len(spec),rc8=sha(before),proposal=sha(content(planned)),
                  forward=sha(forward),reverse=sha(reverse))
    after=project(before,forward,manifest,"forward")
    require(project(after,reverse,manifest,"reverse")==before,"round trip")
    def reject(data,op=forward,direction="forward"):
        try:project(data,op,manifest,direction)
        except ValueError as ex:return str(ex)
        raise AssertionError("invalid input accepted")
    tests={"повтор":reject(after),"версия":reject(content(base|{"base":"other"})),
           "слот":reject(content(base|{"scope":"existing-save"})),"подмена CSV":reject(before,forward+b" "),
           "откат на исходной":reject(before,reverse,"reverse")}
    for field in ["id","rating_id","club","owner","loan","wage"]:
        bad=json.loads(before)
        r=idx(bad["rows"],"rating_id")[next(iter(spec))]
        r[field]="other" if "id" in field else r[field]+1
        tests[field]=reject(content(bad))
    for name,b in (("RC8.json",before),("proposal.json",after),("forward.csv",forward),
                   ("reverse.csv",reverse),("manifest.json",content(manifest))):
        (out/name).write_bytes(b)
    result=json.loads(after)["rows"]
    changed={x["rating_id"] for x,y in zip(rows,result) if x!=y}
    require(changed==set(spec) and not changed.intersection(prev),"unexpected changes")
    impact=[]
    for c,t in sorted(slot.items(),key=lambda z:z[1]):
        def stats(pool):
            rs=[r for r in pool if r["club"]==t+55]
            own=[r for r in rs if not r["loan"]]
            return dict(size=len(rs),own=len(own),loans=len(rs)-len(own),wage=sum(r["wage"] for r in own),
                a25=sum(r["yearAge"]>=25 for r in rs),a29=sum(r["yearAge"]>=29 for r in rs),
                foreign=sum(foreign.get(r["id"],{}).get("foreign")=="1" for r in rs),
                **{k:sum(r["role"]==k for r in rs) for k in "GDF"})
        old,new=stats(rows),stats(result)
        orig=clubs[c]
        school=int(orig["pool"])-old["size"]
        pay=int(orig["payroll"])//1000000
        require(school>=0 and old["wage"]+school*3==pay,"school wage difference "+c)
        changed_here=any(t+55 in (op["old_club"],op["new_club"]) for op in operations)
        def delta(f):
            return new[f]-old[f]
        pay2=pay+delta("wage")
        def value(f):return int(orig[f])+delta(f)
        if changed_here:
            require(int(orig["registered"])==int(orig["pool"]) and new["a25"]<=17 and new["a29"]<=7
                    and new["own"]+school<=32 and new["size"]+school<=42 and new["loans"]<=int(vc[c]["limit"])
                    and pay2<=int(orig["cap"]) and value("G")>=1 and value("D")+value("F")>=2,"roster "+c)
        else: require(new==old,"stray change")
        issues=[]
        if value("G")<2:issues.append("менее 2 вратарей")
        if value("D")<6:issues.append("менее 6 защитников")
        if value("F")<12:issues.append("менее 12 нападающих")
        if int(orig["pool"])!=int(orig["registered"]):issues.append("не все проходят в заявку RC8")
        if school:issues.append("включая школу "+str(school))
        if new["a29"]==7:issues.append("достигнут предел 29+")
        if new["a25"]==17:issues.append("достигнут предел 25+")
        impact.append({"Клуб":c,"Правки":"да" if changed_here else "нет",
            "Было":int(orig["pool"]),"Стало":new["size"]+school,
            "В заявке":int(orig["registered"])+delta("size"),"Вратари до":int(orig["G"]),"После G":value("G"),
            "Полевые до":int(orig["D"])+int(orig["F"]),"После D+F":value("D")+value("F"),
            "Защ. до":int(orig["D"]),"Защ. после":value("D"),"Нап. до":int(orig["F"]),"Нап. после":value("F"),
            "Своих до":old["own"]+school,"После / 32":new["own"]+school,"Команд. до":old["loans"],
            "Команд. после":new["loans"],"Предел от родителя":int(vc[c]["limit"]),
            "Родитель":names.get(int(vc[c]["khl"]),"нет"),"До, млн ₽":pay,"После, млн ₽":pay2,
            "Запас, млн ₽":int(orig["cap"])-pay2,"Лимит, млн ₽":int(orig["cap"]),
            "25+ до":old["a25"],"25+ из 17":new["a25"],"29+ до":old["a29"],"29+ из 7":new["a29"],
            "Дубли ID":0,"Примечание":" · ".join(issues) or "Запас по численности"})
    parentreport=[]
    for t in sorted({op[p+"_owner"] for op in operations for p in ("old","new") if op[p+"_owner"]<22}):
        active=[r for r in check8.values() if int(r["owner"])==t and int(r["loan"])==0]
        def loans(pool):return [r for r in pool if r["owner"]==t]
        x,y=loans(rows),loans(result)
        cap=sum(int(p["wage"]) for p in active if int(p["yearAge"])>20)
        payroll=sum(int(p["wage"]) for p in active)
        nom=lambda arr:sum(r["wage"] for r in arr)
        if names[t] in clubs:require(cap*1000000==int(clubs[names[t]]["payroll"]),"KHL basis")
        require(cap+nom(y)<=950,"KHL scenario")
        parentreport.append({"Родитель":names[t],"Слот":t,"Основных":len(active),"В фарме до":len(x),
            "В фарме после":len(y),"Основные, млн ₽":payroll,"Фарм до, млн ₽":nom(x),"Фарм после, млн ₽":nom(y),
            "Все до, млн ₽":payroll+nom(x),"Все после, млн ₽":payroll+nom(y),
            "База 21+, млн ₽":cap,"Сценарий, млн ₽":cap+nom(y),"Лимит, млн ₽":950,
            "Запас, млн ₽":950-cap-nom(y),"Основание":"RC8 clubs.csv" if names[t] in clubs else "Сумма по players.csv, 21+",
            "Сценарий":"Весь номинал фарма прибавлен к базе 21+. Не расчёт движка."})
    require(sum(r["wage"] for r in rows)==sum(r["wage"] for r in result),"money")
    require(sum(r["После, млн ₽"]-r["До, млн ₽"] for r in impact)+sum(r["Фарм после, млн ₽"]-r["Фарм до, млн ₽"] for r in parentreport)==0,"reconciliation")
    checks={"operations":len(operations),"digest":sha(after),"restored":sha(before),"rejections":tests,
            "loans_after":sum(bool(r["loan"]) for r in result),"duplicates":0,"wage_delta":0,
            "clubs_changed":sum(x["Правки"]=="да" for x in impact)}
    (out/"checks.json").write_bytes(content(checks))
    return spec,operations,impact,parentreport,checks
