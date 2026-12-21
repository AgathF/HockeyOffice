"""Offline checks for disposable RC12 test folders. No changes to reference slots."""
import argparse
import csv
from pathlib import Path
import xml.etree.ElementTree as ET
import zipfile


def require(ok, label):
    if not ok:
        raise ValueError(label)


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as src:
        return list(csv.DictReader(src, delimiter=";"))


def slot(path):
    with zipfile.ZipFile(path) as z:
        return ET.fromstring(z.read("career.xml"))


def damaged(work):
    # Repack the container with a valid ZIP CRC. The game must reject the payload itself.
    cases = {
        "skills": ("RC12", b'SkillsHash341="8', b'SkillsHash341="9'),
        "opening": ("RC12", b'OpeningHash11="0', b'OpeningHash11="9'),
        "stamp": ("RC12", b'DataStamp11="f', b'DataStamp11="1'),
        "profile": ("RC12", b'ProfileSchema31="3"', b'ProfileSchema31="2"'),
        "format5": ("RC12", b'Format84="5"', b'Format84="4"'),
        "format4": ("Data", b'Format84="4"', b'Format84="5"'),
        "paid": ("Finance", b'Value="126000000" Paid="126000000"', b'Value="126000000" Paid="0"'),
    }
    for key, (src, before, after) in cases.items():
        with zipfile.ZipFile(work / (src+".slot")) as z, zipfile.ZipFile(
                work / ("reject-"+key+".slot"), "w", zipfile.ZIP_DEFLATED, compresslevel=1) as out:
            for name in z.namelist():
                body = z.read(name)
                if name == "career.xml":
                    require(before in body, "wrong fixture "+src)
                    body = body.replace(before, after, 1)
                out.writestr(name, body)


def verify_roundtrips(work):
    # Check first read against original XML, including fields that a migration could reset.
    def state(x):
        data = {}
        for p in x.findall(".//Player"):
            prof = p.find("Profile31")
            if prof is None:
                continue
            key = p.findtext("Id")
            require(key not in data, "duplicate "+key)
            data[key] = (tuple(p.findtext(k) for k in (
                "Team", "AffiliateId", "ContractEnd41", "Wage", "TwoWay", "Years", "PracticeProgress", "MinutesCredit")),
                ET.tostring(prof))
        accounts = []
        for a in x.find("Accounts"):
            accounts.append((tuple(a.findtext(k) for k in ("LastCash", "Remainder", "Accrued", "Unpaid73",
                "Paid73", "Debt", "Accrued73")), ET.tostring(a.find("Retail6")) if a.find("Retail6") is not None else None))
        ledger = x.find("Finance65")
        return data, accounts, ET.tostring(x.find("SeasonPay41")), None if ledger is None else ET.tostring(ledger)

    for name in ("RC10", "Finance", "Data", "RC12", "Partial", "Aid"):
        a = state(slot(work / (name+".slot")))
        b = state(slot(work / (name+"-unchanged.xml")))
        for key, old, new in zip(("profiles", "accounts", "pay", "books"), a, b):
            require(old == new, name+" changed "+key+" on first read")
        print("PASS", name, len(a[0]), "profiles, contracts, finances, paid terms")


def compare(work, check, review):
    require(slot(work / "RC12.slot").findtext("BargainingSeed") == "4204", "ZIP seed")
    for name in ("Skills.csv", "Players.csv", "VHL.csv", "Payroll.csv"):
        src = work if name == "Payroll.csv" else check / "audit"
        require(rows(src / name) == rows(review / name), "RC11 mismatch "+name)
    skills = rows(check / "audit/Skills.csv")
    require(len(skills) == 444 and len({r["id"] for r in skills}) == 396, "skills")
    players = rows(check / "audit/Players.csv")
    require(sum(p["overall_full"] != p["overall_v6"] for p in players) == 31, "ratings")
    print("PASS RC11 Skills, Players, VHL and Payroll from ZIP")

    # Before any market decisions, all 885 charged contracts agree with the separate Data build.
    before, after = [slot(work / (n+".slot")) for n in ("Data", "RC12")]
    ids = {x["id"] for x in rows(review / "Payroll.csv")}
    require(len(ids) == 885, "payroll size")
    def pay(x):
        lines = [p for p in x.find("SeasonPay41") if p.get("Player") in ids]
        require(len(lines) == len(ids), "duplicate pay line")
        return {p.get("Player"): p.attrib for p in lines}

    require(pay(before) == pay(after) and set(pay(after)) == ids, "initial VHL lines")
    require(len(after.find("Finance65")) == 84, "finance registry")
    planned = [b for b in after.findall("Finance65/Ledger65/Bills/Bill65") if b.get("Source") == "farm"]
    require(len(planned) == 56 and len({p.get("Contract") for p in planned}) == 7, "parent transfers")
    for b in planned:
        peers = [p for p in planned if (p.get("Due"),p.get("Contract")) == (b.get("Due"),b.get("Contract"))]
        require(len(peers) == 2 and sum(int(p.get("Value")) for p in peers) == 0, "peer")
    with (work / "Compare-RC12.csv").open("w", encoding="utf-8-sig", newline="") as dst:
        out = csv.writer(dst, delimiter=";")
        out.writerow(["Версия", "День от 01.08.2026", "Клуб", "Касса", "Начислено", "Выплачено", "Накоплено", "Просрочка",
                      "Получено помощи", "Поручение по партнёрам", "Поручение по ценам", "Автозаказ", "Оплаченных сроков"])
        for src in ("RC10","Finance","Data","RC12","Partial","Aid"):
            for suffix in (".slot", "-saved.xml"):
                x = slot(work / (src+suffix))
                terms = x.find("Finance65")
                for t, a in enumerate(x.find("Accounts")):
                    s = a.find("Retail6")
                    b = terms[t] if terms is not None else None
                    out.writerow([src, x.findtext("Day"), after.find("Finance65")[t].get("Club"),
                        int(a.findtext("LastCash"))*1000000+int(a.findtext("Remainder")),
                        *[a.findtext(k) for k in ("Accrued73","Paid73","Accrued","Unpaid73")],
                        0 if b is None else b.get("Drawn"), *[s.get(k) for k in ("DelegateDeals","DelegatePrices","AutoStock")],
                        0 if b is None else sum(int(p.get("Paid")) != 0 for p in b.find("Bills"))])
    verify_roundtrips(work)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("work", type=Path)
    cli.add_argument("--check", type=Path)
    cli.add_argument("--review", type=Path)
    cli.add_argument("--damage", action="store_true")
    args = cli.parse_args()
    if args.damage:
        damaged(args.work)
    else:
        compare(args.work, args.check, args.review)
