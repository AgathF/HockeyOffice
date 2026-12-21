"""Read-only checks on materialized outputs. Does not run project() or the game."""
from baseline import *
from patch import KEYS
s=json.loads((here/"summary.json").read_bytes())
data=json.loads((work/"tables.json").read_bytes())
before=idx(json.loads((out/"RC8.json").read_bytes())["rows"],"rating_id")
after=idx(json.loads((out/"proposal.json").read_bytes())["rows"],"rating_id")
op=idx(data["forward"],"rating_id")
undo=idx(data["reverse"],"rating_id")
cards=idx(data["HockeyOffice-VHL-Opening-v2"],"rating_id")
journal=group(data["sources"],lambda r:r["rating_id"])
require(set(journal)==set(cards)==set(q),"queue")
require(len({r["id"] for r in check8.values()})==len({r["source"] for r in check8.values()})==2428,"RC8 aliases")
require(set(before)==set(after)==set(v),"roster")
require(set(op)==set(undo)=={k for k in after if after[k]!=before[k]} and not set(prev)&set(op),"unexpected keys")
for k,card in cards.items():
    require(card["Ссылка решения"] and card["Место"] and card["Основание"] and card["Решение или пробел"]
        and card["Права и договор"] and card["id"]==before[k]["id"],"coverage "+k)
    docs=[r for r in journal[k] if r["Учёт"]=="Основание"]
    require(bool(docs)==bool(card["Установлено"]),"documents "+k)
    for d in docs:
        require(d["Клуб в документе"]==card["Установлено"] and
                (d["Публикация"] and d["Публикация"]<CUTOFF[:10] or
                 not d["Публикация"] and d["Если дата скрыта"]),"chronology "+k)
    if k not in op:continue
    for key in before[k]:
        if key in KEYS:
            require(before[k][key]==op[k]["old_"+key]==undo[k]["new_"+key],"old")
            require(after[k][key]==op[k]["new_"+key]==undo[k]["old_"+key],"new")
        else:require(before[k][key]==after[k][key],"other field")
    require(op[k]["id"]==undo[k]["id"]==before[k]["id"] and
            any(r["Источник"]==op[k]["source"] and r["Публикация"]==op[k]["publication"] and
                r["Оценка факта"]=="высокая" for r in docs),"reason")
for r in data["clubs"]:
    require(r["В заявке"]==r["После G"]+r["После D+F"] and
            r["Стало"]==r["После / 32"]+r["Команд. после"],"pool "+r["Клуб"])
    if r["Правки"]=="да":
        require(r["Стало"]==r["В заявке"] and min(r["Запас G к 2"],r["Запас D к 6"],r["Запас F к 12"],
            r["До 32 своих"],r["Свободно до 42"],r["Запас, млн ₽"])>=0,"depth "+r["Клуб"])
require(len(data["clubs"])==30 and sum(r["Проверено"] for r in data["clubs"])==402,"clubs")
require(len(data["unresolved"])+len(data["decisions"])==402 and
        len(data["changes"])==len(op)==s["control"]["operations"],"counts")
files=json.loads((out/"parquet.json").read_bytes())
require(len(files)==len(data),"parquet count")
for f in files:
    require(f["rows"]==len(data[f["table"]]) and sha((out/(f["table"]+".parquet")).read_bytes())==f["sha256"],"parquet")
for rel,h in json.loads((out/"input-hashes.json").read_bytes()).items():
    require(sha((root/rel).read_bytes())==h,"input changed "+rel)
print("All queue, ownership, dates, depth, hashes and inverse fields checked read-only.")
