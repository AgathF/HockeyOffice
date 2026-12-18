"""Conservative identity bridge. No I/O beyond the research and game files."""
import csv
import re
import unicodedata
from collections import defaultdict
from datetime import date
from difflib import SequenceMatcher
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[2]
SOURCES = {"KHL": "LeaguePlayers", "VHL": "VhlReserve", "MHL": "YouthFull", "FA": "AgentPool"}
FIRST = {}
LAST = {}


def _latin(value):
    clean = unicodedata.normalize("NFKD", str(value or "").casefold().translate(str.maketrans("øłðđæ", "oldde")))
    return re.sub("[^a-z]", "", clean)


with (HERE / "spellings.csv").open(encoding="utf-8-sig", newline="") as f:
    for r in csv.DictReader(f):
        names = FIRST if r["part"] == "first" else LAST
        for key in r["original"].split("|"):
            names[_latin(key)] = r["preferred_ru"]


# This is a display fallback. An estimated spelling never authorizes a merge.
_RULES = """shch щ
sch ш
tch ч
dge дж
igh ай
tion шн
kh х
ch ч
sh ш
zh ж
ph ф
th т
ts ц
yu ю
ya я
yo ё
ye е
iy ий
ey ей
ay эй
ck к
ee и
oo у
ow оу
ou у
au о
ai ай
ei ей
ie и
wh у
qu кв
ew ью"""
_LETTERS = "а б к д е ф г х и дж к л м н о п к р с т у в у кс й з".split()
_TRANSLIT = dict([r.split() for r in _RULES.splitlines()] +
                 list(zip("abcdefghijklmnopqrstuvwxyz", _LETTERS)))
_PATTERN = re.compile("|".join(_TRANSLIT))


def _spell(word, book):
    if re.search("[А-Яа-яЁё]", word):
        return word
    token = _latin(word)
    if token in book:
        return book[token]
    if "-" in word or " " in word:
        return "".join(w if w in (" ", "-") else _spell(w, book) for w in re.split("([ -])", word))
    if not token:
        return ""
    if token.startswith("mc") and len(token) > 3:
        return "Мак" + _spell(token[2:], book).lower()
    if token.endswith(("sky", "ski", "skyi")):
        token = re.sub("sk(yi|y|i)$", "ski", token)
    if token.endswith(("skiy", "skij", "skii")):
        return _PATTERN.sub(lambda m: _TRANSLIT[m.group()], token[:-4]).capitalize() + "ский"
    token = re.sub("y$", "i", token)
    base = _PATTERN.sub(lambda m: _TRANSLIT[m.group()], token)
    return base.capitalize()


def russian_display(first, last):
    if (_latin(first), _latin(last)) == ("alex", "ovechkin"):
        return "Александр Овечкин"
    if (_latin(first), _latin(last)) == ("max", "shabanov"):
        return "Максим Шабанов"
    return " ".join(filter(None, (_spell(first or "", FIRST), _spell(last or "", LAST))))


def rows(file, sep=","):
    with file.open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f, delimiter=sep))


def local_people():
    """Read each game pool. Never import current teams, salaries or career results."""
    aliases = {r["alias_id"] for r in rows(HERE / "aliases.csv")}
    known = {}
    for pool, file in SOURCES.items():
        for r in rows(REPO / (file + ".csv"), ";"):
            i = r["id"]
            if i in known:
                raise ValueError(f"duplicate roster ID {i}")
            if i not in aliases:
                known[i] = dict(name=r["name"], year=r.get("birth", ""), pool=pool)
    return known


def _simple(text):
    return re.sub("[^а-я]", "", text.lower().replace("ё", "е"))


def _match_key(value):
    # Approximate Russian rendering only generates candidates for review.
    return (_simple(value).replace("ий", "и").replace("ый", "и")
            .replace("ь", "").replace("ъ", "").replace("э", "е").replace("й", "и"))


def _position(value):
    if not value:
        return ""
    value = value.upper()
    if value in ("C", "F", "L", "R", "LW", "RW", "W"):
        return "F"
    if value in ("LD", "RD"):
        return "D"
    return value


def _aliases(value):
    key = _latin(value)
    for group in (("max", "maxim", "maxime", "maksim"), ("vasili", "vasiliy", "vasily"),
                  ("alexander", "sasha", "alex", "aleksandr"), ("egor", "yegor"),
                  ("dmitri", "dmitry", "dmitriy"), ("grigori", "grigory", "grigorii"),
                  ("cam", "cameron"), ("josh", "joshua"), ("nikolay", "nikolai"),
                  ("vitaly", "vitali"), ("zachary", "zach"), ("evgeny", "evgeni", "evgenii"),
                  ("artyom", "artem"), ("joey", "joseph")):
        if key in group:
            return group[0]
    return key


def _key(p):
    return _aliases(p.get("first_name")), _latin(p.get("last_name"))


def _potential(known, p, russian):
    """No automatic name match, including identical surnames and birthdays."""
    if not russian or not p.get("last_name"):
        return set()
    parts = russian.split()
    last, first = _match_key(parts[-1]), _match_key(parts[0])
    year = str(p.get("birth_date") or "")[:4]
    candidates = set()
    for ident, k in known.items():
        if k["year"] and year and k["year"] != year:
            continue
        if not (k["first"] == first or not p.get("first_name")):
            continue
        surname = k["last"]
        if surname == last or (min(len(last), len(surname)) >= 5 and surname[:1] == last[:1]
                                and SequenceMatcher(None, surname, last).ratio() >= 0.79):
            candidates.add(ident)
    return candidates


def build(players):
    """Return one bridge per unique NHL ID. A review is an integration hold."""
    known = local_people()
    for k in known.values():
        parts = re.sub(r"\s*\(\d{4}\)$", "", k["name"]).split()
        k.update(first=_match_key(parts[0]), last=_match_key(parts[-1]))
    links = {}
    by_name = defaultdict(set)
    used = set()
    for r in rows(HERE / "crosswalk.csv"):
        k, i = r["existing_id"], r["nhl_id"]
        if i in links or k in used or known[k]["name"] != r["name_ru"]:
            raise ValueError(f"invalid or ambiguous crosswalk {i} {k}")
        links[i] = r
        used.add(k)
        by_name[_key(r)].add(k)
    output = []
    observed = set()
    for p in players:
        nhl_id = str(p["nhl_id"])
        if not re.fullmatch(r"\d+", nhl_id) or nhl_id in observed:
            raise ValueError(f"missing or duplicate NHL ID {nhl_id!r}")
        observed.add(nhl_id)
        display = russian_display(p.get("first_name"), p.get("last_name"))
        r = links.get(nhl_id)
        birthday = str(p.get("birth_date") or "")
        if birthday and date.fromisoformat(birthday) > date(2026, 8, 1):
            raise ValueError(f"future birthday {nhl_id}")
        candidates = set(by_name[_key(p)])
        linked, reason, status, url = "", "no_candidate", "unlinked", ""
        if r:
            candidates.add(r["existing_id"])
            url = r["source_url"]
            position = _position(p.get("position"))
            if birthday and birthday != r["birth_date"]:
                reason = "birth_conflict"
            elif _key(p) != _key(r):
                reason = "name_conflict"
            elif position and position != r["position"]:
                reason = "position_conflict"
            elif not birthday and (not position or r["evidence"] not in ("dob_equal", "draft_dob_equal")):
                reason = "birth_unconfirmed"
            elif len(candidates) != 1:
                reason = "ambiguous"
            else:
                linked, display = r["existing_id"], r["name_ru"]
                reason = "id_name_dob" if birthday else "id_name_source_dob_position"
                status = "matched"
        else:
            candidates.update(_potential(known, p, display))
            if candidates:
                reason = "candidate_only"
            elif not _key(p)[0] or not _key(p)[1]:
                reason = "incomplete_name"
        if not linked and (candidates or reason == "incomplete_name"):
            status = "review"
        output.append(dict(nhl_id=p["nhl_id"], existing_id=linked, name_ru=display, status=status,
                           name_method="existing" if linked else "estimated",
                           candidate_ids="|".join(sorted(candidates)) if not linked else "",
                           match_reason=reason, source_url=url))
    return output
