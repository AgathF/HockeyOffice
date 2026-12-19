"""Read the exported workbook independently using ZIP/XML. No Office or network required."""
from pathlib import Path
import csv
import hashlib
import json
import re
from collections import Counter
from xml.etree import ElementTree as ET
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parent / "local"
BOOK = ROOT / "outputs/g342/HockeyOffice-G342-Ratings.xlsx"
NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"


def csv_rows(name):
    with (ROOT / (name + ".csv")).open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def json_rows(name):
    with (ROOT / (name + ".jsonl")).open(encoding="utf-8-sig") as stream:
        for line in stream:
            yield json.loads(line)


def column(ref):
    n = 0
    for char in re.match("[A-Z]+", ref).group():
        n = n * 26 + ord(char) - 64
    return n - 1


def rows(archive, path, strings):
    with archive.open(path) as stream:
        for _, row in ET.iterparse(stream):
            if row.tag != NS + "row":
                continue
            values = {}
            for cell in row.findall(NS + "c"):
                t, ref = cell.get("t"), cell.get("r")
                v = cell.findtext(NS + "v")
                assert t != "e", (path, ref, v)
                if cell.find(NS + "f") is not None:
                    assert v is not None, (path, ref)
                if t == "s":
                    v = strings[int(v)]
                elif t == "inlineStr":
                    v = "".join(cell.itertext())
                elif t in (None, "n") and v is not None:
                    v = float(v)
                values[column(ref)] = v
            yield int(row.get("r")), values
            row.clear()


def verify():
    profiles = {r["id"]: r for r in csv_rows("Profiles")}
    rules = list(json_rows("SkillRules"))
    price = {r["id"]: r for r in csv_rows("PriceAudit")}
    search = {r["id"]: r for r in csv_rows("SearchIndex")}
    roster = {r["id"]: r for r in csv_rows("Roster")}
    assert len(roster) == len(profiles)
    assert all(r["game_club"] for r in roster.values() if r["league"] != "NHL")
    assert sum(r["league"] == "NHL" and r["bottom_clubs"] != "" for r in roster.values()) == 996
    assert sum(r["league"] == "NHL" and r["bottom_clubs"] == "1" for r in roster.values()) == 332
    coverage = csv_rows("Coverage")
    price_summary = csv_rows("PriceSummary")
    assert len(profiles) == 3760 and len(rules) == 48
    expected = {"Полевые": 3330, "Вратари": 430, "Версии": len(profiles), "Клубы": len(roster),
                "Пары": 2 * len(csv_rows("Pairs")), "Разбор пар": len(csv_rows("PriceCorrections")),
                "Суммы": len(price), "Цена и рейтинг": len(csv_rows("PriceSummary")),
                "Пробелы": len(profiles), "Основания П": 3330, "Основания В": 430,
                "Шкала": len(csv_rows("Comparison")), "Охват": len(csv_rows("Coverage")),
                "По навыкам": len(csv_rows("PerSkill")), "Веса": len(rules)}
    checks = Counter()
    seen = set()
    with ZipFile(BOOK) as z:
        assert not z.testzip()
        tables = [ET.fromstring(z.read(k)) for k in z.namelist() if re.fullmatch(r"xl/tables/table\d+\.xml", k)]
        for t in tables:
            assert t.find(NS + "autoFilter").get("ref") == t.get("ref")
        maps = {hashlib.sha256(z.read(k)).digest() for k in z.namelist() if k.startswith("xl/media/")}
        assert maps == {hashlib.sha256((ROOT / f"NhlMap{j}.png").read_bytes()).digest() for j in (1, 2, 3)}
        strings = ["".join(s.itertext()) for s in ET.fromstring(z.read("xl/sharedStrings.xml"))]
        names = [s.get("name") for s in ET.fromstring(z.read("xl/workbook.xml")).find(NS + "sheets")]
        assert set(names) == set(expected) | {"Источники", "Обзор", "Карты"}
        assert len(tables) == len(names) - 2
        for index, name in enumerate(names, 1):
            path = f"xl/worksheets/sheet{index}.xml"
            if name not in ("Обзор", "Карты"):
                with z.open(path) as stream:
                    view = stream.read(1024)
                    assert b'state="frozen"' in view and b'ySplit="5"' in view
            count = 0
            for number, v in rows(z, path, strings):
                if number == 5:
                    header = {text: k for k, text in v.items()}
                if number < 6 or not v:
                    continue
                count += 1
                if "Клуб в игре" in header:
                    source = roster[v[header["ID профиля"]]]
                    assert v.get(header["Клуб в игре"]) == (source["game_club"] or None)
                    if "Фарм" in header:
                        assert v.get(header["Фарм"]) == (source["farm_club"] or None)
                    if "Нижняя треть v3" in header:
                        flag = {"0": "Нет", "1": "Да", "": "Вне состава"}[source["bottom_clubs"]]
                        assert v[header["Нижняя треть v3"]] == flag
                if name in ("Полевые", "Вратари", "Основания П", "Основания В"):
                    key = v[header["ID профиля"]]
                    p = profiles[key]
                    assert v[1] == p["name"] and v[header["Рейтинг"]] == int(p["overall"]), (name, number, key)
                    assert v[header["С новым источником"]] == int(search[key]["new_inputs"])
                    assert v.get(header["Клуб в профиле"]) == (p["club"] or None)
                    assert v[header["ID игрока"]] == p["rating_id"]
                    origin = name.startswith("Основания")
                    assert (origin, key) not in seen
                    seen.add((origin, key))
                    for j, r in enumerate(rules[28:] if p["position"] == "G" else rules[:28]):
                        value = v[header[r["label"]]]
                        if origin:
                            assert value[0] == p["grades"][j]
                            checks["origins"] += 1
                        else:
                            assert value == int(p[r["key"]])
                            checks["skills"] += 1
                elif name == "Клубы":
                    assert v.get(header["Клуб по публикации"]) == (source["dated_club"] or None)
                    assert v.get(header["В составе"]) == (source["playing_club"] or None)
                    assert v.get(header["Публикация"]) == (source["source"] or None)
                    assert (v[header["Сверка"]] == "Расхождение") == (source["mismatch"] == "1")
                    checks["clubs"] += 1
                elif name == "Суммы":
                    source = price[v[header["ID профиля"]]]
                    assert v.get(5) == (float(source["value"]) if source["value"] else None)
                    checks["contracts"] += 1
                elif name == "Версии":
                    assert abs(v[8] - (v[7] - v[6])) < 1e-6 and abs(v[10] - (v[7] - v[9])) < 1e-6
                    checks["comparisons"] += 1
                elif name == "Источники":
                    assert v[header["ID профиля"]] in profiles and v[5] and v[8]
                    checks["providers"] += 1
                elif name == "Обзор" and 6 <= number <= 8:
                    c = coverage[number - 6]
                    assert v[1] == int(c["people"]) and v[2] == int(c["gained_person"])
                    assert v[3] == int(c["new_source_players"]) and v[4] == int(c["after_none"])
                    assert v[7] == int(c["new_speed"]) and v[8] == int(c["measured"])
                    checks["coverage"] += 1
                elif name == "Обзор" and 11 <= number <= 13:
                    league = coverage[number - 11]["league"]
                    selected = {r["group"]: r for r in price_summary
                                if r["league"] == league and r["position"] == r["split"] == "all"}
                    assert v[5] == int(selected["all"]["n"]) and v[6] == int(selected["all"]["before_inversion"])
                    assert v[7] == int(selected["all"]["after_inversion"])
                    assert v[8] == int(selected["aligned"]["n"]) and v[9] == int(selected["aligned"]["after_inversion"])
                    checks["pricing"] += 1
            if name in expected:
                assert count == expected[name], (name, count, expected[name])
    assert len(seen) == 2 * len(profiles)
    assert checks["pricing"] == checks["coverage"] == 3
    assert checks["skills"] == checks["origins"] == 3330 * 28 + 430 * 20
    print("PASS", len(names), "sheets,", len(tables), "filtered tables,", len(maps), "maps,", dict(checks))
    print(BOOK, hashlib.sha256(BOOK.read_bytes()).hexdigest())


if __name__ == "__main__":
    verify()
