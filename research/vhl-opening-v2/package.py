"""Assemble the private, offline review and public aggregate. Reuse a completed projection."""
from baseline import *
from impact import build
from patch import OPS
private=json.loads(pin(work/"review-cards.json"))
for k,h in private["inputs"].items():
    require(sha((root/k).read_bytes())==h,"outdated reviewed file "+k)
inputs.update(private["inputs"])
selected=idx(read(work/"approved.tsv","\t"),"rating_id")
players,identity_rows,evidence_rows,departures,labels,proofs=(private[key] for key in
    ("players","identity_rows","evidence_rows","departures","labels","proofs"))
require(set(q)==set(idx(players,"rating_id"))==set(idx(identity_rows,"rating_id"))==set(proofs),"coverage")
date0=CUTOFF[:10]
kids=group(youth,lambda r:norm(r["name"]))
allprofiles=group(identities,lambda r:norm(r["name"]))
def join(arr):return " · ".join(dict.fromkeys(r for r in arr if r))
def canon(s):return s.replace("https://www.","https://").rstrip("/")
cache=work/"calculated.json"
if not cache.exists():
    spec,operations,impact,parentreport,checks=build(proofs)
    cache.write_bytes(content(dict(spec=spec,operations=operations,impact=impact,parentreport=parentreport,checks=checks)))
calc=json.loads(cache.read_bytes())
require(calc["spec"]==selected,"refresh projection on changed decisions")
require(all(inputs[k]==val for k,val in json.loads((work/"baseline.lock.json").read_bytes()).items()),"baseline lock")
manifest=json.loads((out/"manifest.json").read_bytes())
for t,f in zip(["rc8","proposal","forward","reverse"],["RC8.json","proposal.json","forward.csv","reverse.csv"]):
    require(sha((out/f).read_bytes())==manifest[t],"delivery "+t)
require(content(base)==(out/"RC8.json").read_bytes() and
        table(calc["operations"],OPS)==(out/"forward.csv").read_bytes(),"cache")
def csvops(file):
    return [{k:int(val) if k.startswith(("old_","new_")) else val for k,val in r.items()}
            for r in csv.DictReader((out/file).read_text(encoding="utf-8-sig").splitlines(),delimiter=";")]
forward,reverse=csvops("forward.csv"),csvops("reverse.csv")
facts=idx(players,"rating_id")
ops=[]
for x in forward:
    k=x["rating_id"];p=facts[k]; orig=check8[k]
    require(p["Действие"]=="Пакет" and p["Установлено"]==names[x["new_club"]-55] and
        p["Плательщик после"]==names[x["new_owner"]] and p["Направлен после"]==bool(x["new_loan"]) and
        any(z["url"]==x["source"] and z["date"]==x["publication"] and z["confidence"]=="высокая"
        and z["type"] in ("confirm","change") for z in proofs[k]),"changed evidence")
    ops.append({"Игрок":p["Игрок"],"Команда до":p["RC8"],"После":p["Установлено"],"Платил":p["Плательщик RC8"],
        "Платит по модели":p["Плательщик после"],"Код направления до":x["old_loan"],"Код направления после":x["new_loan"],
        "Оклад, млн ₽":int(orig["wage"]),"Год в RC8":int(orig["term"]),"Обоснование":x["reason"],
        "Права и договор":p["Права и договор"],"rating_id":k,"id":p["id"],"Источник":x["source"],"Дата":x["publication"]})
def order(items,s):
    keys=s.split("|")
    return [{k:r[k] for k in keys+[c for c in r if c not in keys]} for r in items]
club=order(calc["impact"],"Клуб|Правки|Было|Стало|В заявке|Вратари до|После G|Полевые до|После D+F|Защ. до|Защ. после|Нап. до|Нап. после|Своих до|После / 32|Команд. до|Команд. после|Предел от родителя|Родитель|До, млн ₽|После, млн ₽|Лимит, млн ₽|Запас, млн ₽|25+ до|25+ из 17|29+ до|29+ из 7|Дубли ID|Примечание")
club.sort(key=lambda x:(x["Правки"]!="да",x["Клуб"]))
parents_out=order(calc["parentreport"],"Родитель|Слот|Основных|В фарме до|В фарме после|Основные, млн ₽|Фарм до, млн ₽|Фарм после, млн ₽|Все до, млн ₽|Все после, млн ₽|База 21+, млн ₽|Сценарий, млн ₽|Лимит, млн ₽|Запас, млн ₽|Основание|Сценарий")
for r in club:
    pool=[p for p in players if p["RC8"]==r["Клуб"]]
    r.update({"Проверено":len(pool),"Установлено":sum(bool(x["Установлено"]) for x in pool),
        "Осталось":sum(not x["Установлено"] for x in pool),"МХЛ · имя и год":sum("МХЛ" in x["Идентификация"] for x in pool),
        "Свободно до 42":42-r["Стало"],"До 32 своих":32-r["После / 32"],
        "Запас G к 2":r["После G"]-2,"Запас D к 6":r["Защ. после"]-6,"Запас F к 12":r["Нап. после"]-12})
leads=[r for r in flow if r["тип"]=="поступление" and r["проверка"].startswith("нет соот")]
early=idx(read(work/"newcomers.tsv","\t"),"key")
late=idx(read(work/"late.tsv","\t"),"key")
require(len(leads)==43 and set(early)|set(late)=={x["ключ поиска"] for x in leads} and not set(early)&set(late),"leads")
newcomers=[]
def prospect(name,c,role,date,url,verdict,detail,locator,source,key=""):
    nm=norm(name)
    youthnames=join([f"{r['id']} / {r['birth']}" for r in kids.get(nm,[])])
    hits=join([r["rating_id"]+" / "+str(r["birth"]) for r in allprofiles.get(nm,[]) if r["rating_id"] in check8])
    newcomers.append({"Игрок":name,"Клуб указателя":c,"Амплуа":role,"Результат":verdict,"Сверка":detail,
        "Совпадение RC8":hits,"МХЛ · имя":youthnames,"Блок":source,"Дата материала":date,"Источник":url,
        "Локатор":locator,"Запрос":key,"Создание":"нет"})
for l in leads:
    key=l["ключ поиска"];z=(early|late)[key]
    if key in late:
        date,url,verdict,loc=z["date"],z["url"],"после среза","Поздний указатель · "+z["name"]
        require(date>=date0,"date")
    elif z["news"]:
        n=z["news"];date,f,i,title=news[n]
        url,loc,verdict="https://www.vhlru.ru/lenta/"+n+"/",f+" · "+str(i)+" · "+title,z["class"]
        require(date and date<date0,"date")
    else:
        date,url,verdict,loc=l["публикация"],l["указатель"],z["class"],"Сводка · "+key
    prospect(z["name"],l["клуб"],l["амплуа"],date,url,verdict,z["note"],loc,"Сводка ВХЛ",key)
for item in private["additional"]:
    prospect(*(item[key] for key in ["Игрок","Клуб указателя","Амплуа","Дата материала","Источник",
                                     "Результат","Сверка","Локатор","Блок","Запрос"]))
for r in players:
    k=r["rating_id"];p=check8[k];orig=v[k]
    r.update({"Оклад RC8, млн ₽":int(p["wage"]),"Год окончания RC8":int(p["term"]),
        "Слот до":int(p["owner"]),"Слот после":next((op["new_owner"] for op in forward if op["rating_id"]==k),int(p["owner"])),
        "Режим прав":"Модельное направление" if k in selected and r["Направлен после"] else
            "Прямой договор ВХЛ в модели" if k in selected else "Оставить как в RC8 до отдельной проверки",
        "Сборы или проба":join([x["club"]+" · "+(x["date"] or "день неизвестен") for x in proofs[k] if x["type"]=="camp"]),
        "Поздние события":sum(x["date"]>=date0 for x in proofs[k]),"Прочие указатели":orig["оговорка"]})
    if not r["Установлено"] and not r['Публикация']:r["Временная граница"]="Не датировано. Перенос исключён."
approved=[x for x in players if x["Установлено"]]
open_cases=[x for x in players if not x["Установлено"]]
departures.sort(key=lambda r:r["Направление"]!="не установлено")
assert len(players)==len(approved)+len(open_cases)==402 and len(newcomers)==46
def count(pool):
    return {k:sum(r["Итог"]==k for r in pool) for k in labels}
summary_out={"version":"VHL Opening v2","base":BASE,"cutoff_exclusive":CUTOFF,
    "baseline":{"reviewed_before":394,"changed_before":82,"pending":402,"excluded_links":34,"clubs":30},
    "results":count(players),"queues":{str(i):count([r for r in players if r["Очередь"]==i]) for i in [1,2,3]},
    "confidence":Counter(r["Доверие к назначению"] for r in approved),
    "team_changes":sum(r["old_club"]!=r["new_club"] for r in forward),
    "status_only":sum(r["old_club"]==r["new_club"] for r in forward),
    "not_in_vhl":sum(r["Действие"].startswith("Нет") for r in players),
    "manual":sum(r["Действие"]=="Вручную" for r in players),
    "youth_review":sum(r["Действие"].startswith("МХЛ") for r in players),
    "newcomers":Counter(x["Результат"] for x in newcomers),"departure_no_destination":sum(x["Направление"]=="не установлено" for x in departures),
    "sources":len(evidence_rows),"distinct_urls":len({canon(x["Источник"]) for x in evidence_rows}),
    "control":{k:v for k,v in calc["checks"].items() if k not in ["rejections","digest","restored"]},
    "failed_as_expected":len(calc["checks"]["rejections"]),"loans_before":46,
    "payroll_vhl_delta_m":sum(r["После, млн ₽"]-r["До, млн ₽"] for r in club),
    "duplicate_candidates_mhl":sum(bool(r["Молодёжь · имя и год"]) for r in identity_rows)}
(here/"summary.json").write_bytes(content(summary_out))
tables={"HockeyOffice-VHL-Opening-v2":players,"decisions":approved,"unresolved":open_cases,"changes":ops,
    "clubs":club,"parents":parents_out,"departures":departures,"newcomers":newcomers,"sources":evidence_rows,
    "identity":identity_rows,"forward":forward,"reverse":reverse}
for name,tab in tables.items():
    require(all(list(z)==list(tab[0]) for z in tab),name)
    if name not in ("forward","reverse"):(out/(name+".csv")).write_bytes(table(tab))
(work/"tables.json").write_text(json.dumps(tables,ensure_ascii=False),encoding="utf-8")
(out/"input-hashes.json").write_bytes(content(inputs))
for f in ["summary.json","patch.py"]:shutil.copyfile(here/f,out/f)
print("rows",[(k,len(v)) for k,v in tables.items()])
print("incoming",[(z["Игрок"],z["Совпадение RC8"]) for z in newcomers if z["Совпадение RC8"]])
print("youth names",sum(bool(z["МХЛ · имя"]) for z in newcomers))
