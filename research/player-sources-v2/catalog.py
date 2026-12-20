"""Reconcile local v1 indices, prior uses and skills. Read-only inputs, no network."""
from __future__ import annotations

import csv
import json
import re
from collections import Counter, defaultdict
from functools import lru_cache
from hashlib import sha256
from pathlib import Path
from urllib.parse import urlsplit

from openpyxl import load_workbook

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
V1 = ROOT / 'Research-PlayerSources-v1/research/player-sources'
COMM = ROOT / 'Research/CommunitySources-v1'
OUT = HERE / 'local/tables'
V1BOOK = V1 / 'outputs/player-sources-v1/HockeyOffice-PlayerSources-v1.xlsx'
CBOOK = COMM / 'HockeyOffice-CommunitySources-v1.xlsx'
CCSV = CBOOK.with_suffix('.csv')
EVIDENCE = ROOT / 'Research-PlayerSkills-v5/research/skills5/local/Evidence.jsonl'
PINS = {
    EVIDENCE: 'd15a002a18fcedad61d9a9e85ebb6ccd0b25e8823ff9087ea833a177e0a308ee',
    V1BOOK: '529179a6dc786f93a8801bbe60be6993f84195ce3d86b6d6359b71fb28dea8a6',
    CBOOK: '3cc1c731896687a8105d8357d0c966de9bd5c5542da555a6a184b6df0dca9475',
    CCSV: '4453ac622152ac8dc9cff51fc072c377b400552d86a9444ba63e1746b0db5139',
    V1 / 'inputs.json': '68e7fa48783bb4f2ec0489ee8cfa6da55ce73109ef69d1de423af74f646f43b7',
    V1 / 'local/register.json': '0937ac563d4d5e1b360264f7f291b414909defa25d2b4753045bdf2e95638e30',
    V1 / 'usage.csv': '9269531ba5913e254350ce47415a57d8b846b11b5edd25f5b3a2def67336b109',
}

# Labels describe the source, not a claim that the full dataset was downloaded.
# A question mark denotes an unverified upstream or unit. Preserve the raw unit.
META = """
K1|КХЛ / СТМ|поставщик|по договору
K2 K3|КХЛ|словарь протокола|период, с, смены, события, ts/dt/as требуют сверки
K4|КХЛ / СТМ|описание|скорость, дистанция
K5 K20|ХК Авангард / КХЛ|клубный протокол|км, мин:с
K6|КХЛ|агрегат|мин:с, матчи
K7|КХЛ|агрегат|матчи, броски, сейвы, %
K8|КХЛ / СТМ|официальная сводка|км/ч, м, рывки, %, события, xG
K9|КХЛ / СТМ|официальная сводка|точные / попытки, %
K10|КХЛ / СТМ|официальная сводка|м по диапазонам км/ч
K11|КХЛ|протокол|мин:с, смены, события
K12|КХЛ|официальная сводка|матчи, мин:с, события
K13 K21|КХЛ / СТМ|методика|по словарю СТМ
K14|КХЛ|карта событий|броски, координаты
K15 W08|КХЛ, МХЛ / xGoals|модель|xG, сезонные показатели
K16|ХК Северсталь|клубный профиль|матчи, клуб, сезон
K17|ХК Спартак|клубный профиль|личность, клуб
K18|КХЛ / Спорт-Экспресс|агрегат|матчи, сезонные итоги
K19|Чемпионат / протоколы|репортаж|эпизоды
K22|КХЛ|видео|эпизоды, время
K23|КХЛ / вещатель|видео|периоды, время
V1 V2|ВХЛ|протокол|мин:с, смены, события
V3|МХЛ|протокол|время, события
V4|ВХЛ / МХЛ|словарь протокола|по полям
D1 D2|DEL|официальная сводка|точные / попытки, %, матчи
D3|DEL|модель|xGA, голы
D4|DEL|официальная сводка|м, км/ч, ускорения
D5|DEL|официальная сводка|пасы, %, дистанция
D6|DEL|официальная сводка|время, скорость, дистанция
D7|DEL|официальная сводка|км/ч, броски, %
D8|DEL|модель|xG, голы
D9|DEL|официальная сводка|мин:с, смены
D10|DEL|официальная сводка|единоборства, %, блоки
D11|DEL|карточка|матчи, клуб, сезон
N1 N5|NHL EDGE|трекинг|мили/ч, рывки, дистанция
N2 N6|NHL EDGE|перепечатка|мили/ч, рывки
N3|NHL / MoneyPuck|модель|броски, xG, вероятность, угол
N4|Carolina Hurricanes|клубный отчёт|матчи, клуб
N7 A04|NHL / Justin J. Lee|архив протоколов|матчи, события, координаты
N8|АХЛ|официальная сводка|матчи, события
N9|NHL Combine|тесты|по упражнению
L1|Liiga|официальная сводка|дистанция, км/ч
L2|SHL / Elite Prospects|справка|матчи, клуб
L3|IIHF|протокол|матчи, время, события
M1|Hudl Instat|поставщик|по договору
M2|Hudl Instat|методика|коды событий
M3 W16|Big Data Cup|учебная выборка|координаты, время
G01|КХЛ / Webcaster|архив протоколов|topSpeed (предп. км/ч), distanceTravelled (предп. км), мин → с, смены, точные / попытки
G02|КХЛ / Шепелев|сезонный агрегат|игры, мин:с, события, %
G03|КХЛ / Timofeev37|события + модель|x, y, угол, расстояние, p гола
G04|КХЛ / Webcaster|архив событий|период, с, штрафные минуты
G05|КХЛ|архив событий|время, события
G06|Elite Prospects|архив профилей|клуб, сезон, хват, роль
G07|Liiga|архив событий|координаты, события, время
G08|DEL|архив протоколов|минуты, смены, события
G09|NHL / Rento Saijo|модель|эпизоды голов, минуты
G10|КХЛ / Timofeev37|модель|сейвы, %, GSAx
G11|КХЛ / Webcaster|архив событий|период, с, события
G12|КХЛ|тестовые данные|состав, поля с ошибками
G13|КХЛ|тестовые данные|период, события
G14|Prospect Scraper|код|примеры профилей
G15 G16 G23|КХЛ|код|по схеме клиента
G17|КХЛ / МХЛ|код|по схеме клиента
G18|Elite Prospects|код|профили
G19|hrashid13|экспертная оценка|заметки
G20|NHL / Шепелев|модель|время, доля потолка, WAR, xG
G21 G22|КХЛ|вне среза|матчи, сочетания
W01|Smaht Scouting|разметка|матчи, сейвы, доли
W02|Will Scouch|экспертная оценка|эпизоды
W03|Аланен / Браун|разбор разметки|участия, пасы
W04|Tout sur le Hockey|экспертная оценка|эпизоды
W05|DobberProspects|экспертная оценка|описание роли
W06|Селекционный отдел|обзоры и перепечатки|по публикации
W07|КХЛ / IceForecast|модель|координаты, время, xG
W09|Хоккей и цифры|агрегат|результативность / мин
W10|КХЛ / блог|расчёт|Corsi
W11|КХЛ|перепечатка|по публикации
W12|Corey Sznajder|разметка|эпизоды, передачи
W13|NHL / Justin J. Lee|зеркало|матчи, события
W14|NHL / Puck Nightly|архив протоколов|броски, буллиты, зоны
W15|darkhobbit, первичный источник не проверен|каталог|неизвестны
W17|Thibaud Chatel|методика|коды действий
W18|протоколы / HokStat|агрегат|игры, события
W19|Prospect ID|скаутинг|разборы
W20|Hockey Prospecting|модель|аналоги карьеры
W21|BeaverStats|обзор|матчи, календарь
W22|NHL Central Scouting|официальные профили|матчи, профиль
W23|Аланен / Браун|описание разметки|эпизоды
A01|SeanBoyd13|профили и модель|клуб, сезон
A02 A03 A08|NHL EDGE|архив трекинга|скорость, нагрузка, рывки
A05 A06|NHL / профили|архив профилей|рост, вес, амплуа
A07|NHL / профили|архив профилей|сезоны, амплуа
A09|АХЛ|агрегат|матчи, сезонные итоги
A10|OHL|агрегат|матчи, сезонные итоги
A11|NHL|архив трекинга|с, м, км/ч
"""
DETAIL = {k: (provider, kind, units) for row in META.strip().splitlines()
          for codes, provider, kind, units in [row.split('|')] for k in codes.split()}
WINDOW = {
    **dict.fromkeys('K5 K6 K8 K10 K11 K18 K20 K22'.split(), '2025/26'),
    'K4': '2019, сообщение', 'K7': '2024/25, пример', 'K9': '2024/25',
    'K23': '2026, сообщение', 'N2': '2023/24', 'N4': '2023/24', 'N5': '2024/25',
    'N9': '2025', 'L1': '2024/25, пример', 'M3': '2025', 'M2': 'v1.00',
    **{f'D{i}': '2025/26' for i in range(1, 12)},
}
STAGE = {
    **dict.fromkeys('K5 K8 K9 K10 K11 K18 K20 K22 N2 N5 L1 D1 D3 D4 D5 D6 D7 D8 D9 D10 G01 G04 G11'.split(), 'REG'),
    'K6': 'PO', 'D2': 'PO', 'D11': 'REG, PO', 'G02': 'REG, см. проверку G02',
    'G03': 'REG по описи, см. проверку G03', 'N9': 'тесты', 'W22': 'драфт',
}
FAMILY = {'K20': 'K5', 'A04': 'N7', 'W13': 'N7', 'W08': 'K15'}
RELATIONS = [
    ('K1 K13 K21 K4 K8 K9 K10', 'СТМ и публикации КХЛ. Сопоставлять границы интервалов.'),
    ('K2 K3 K11 K12 G01 G02 G03 G04 G05 G11 G12 G13 G15 G16 G23', 'Схемы и протоколы КХЛ. Матчи и агрегаты могут пересекаться.'),
    ('K5 K20', 'Один матч-центр, разные протоколы.'),
    ('K6 K14', 'Форчек. Время и карты бросков относятся к разным разделам.'),
    ('K15 W08', 'Публикация и весь блог xGoals.'),
    ('K22 K23', 'Пересечение видеотрансляций и подборок.'),
    ('V1 V2 V4', 'Протоколы и трансляции ВХЛ, словарь.'),
    ('V3 V4 G17', 'Протоколы МХЛ и схемы полей.'),
    ('D1 D2 D11 G08', 'Передачи DEL сверять с первичной таблицей своей стадии.'),
    ('N1 N2 N5 N6 A02 A03 A08', 'NHL EDGE, повторные витрины и снимки разных окон.'),
    ('N7 A04 W13', 'NHL-Analytics. Архив A04 и копия W13 могут дублировать события.'),
    ('N3 N7 W14', 'Один бросок может иметь несколько оценок xG.'),
    ('M1 M2', 'Instat. Словарь без лицензии на выгрузку.'),
    ('W03 W23', 'Вероятное пересечение авторской разметки.'),
    ('G01 G04 G11 G16', 'Webcaster. Игроки, голы, штрафы и текст одного матча.'),
    ('G03 G10', 'Один проект, у G10 не установлено окно.'),
    ('G06 G18', 'Elite Prospects, пересечение профилей.'),
    ('G07 G08 G12', 'Один проект, раздельные лиги.'),
    ('G09 A11', 'Повторы голов могут содержать одни и те же фрагменты.'),
]
CODE_LICENSE = dict(G15='MIT', A01='Apache-2.0', A04='MIT', N7='MIT',
                    A05='GPL-3.0', A07='MIT', A09='MIT', A11='MIT')
TERMS = 'https://www.khl.ru/upload/documents/terms_of_use_ru.pdf'


def stream(path, sep=','):
    with path.open(encoding='utf-8-sig', newline='') as f:
        if path.suffix == '.jsonl':
            yield from map(json.loads, f)
        else:
            yield from csv.DictReader(f, delimiter=sep)


def put(name, rows):
    dest = OUT / f'Catalog{name}.jsonl'
    tmp = dest.with_suffix('.tmp')
    with tmp.open('w', encoding='utf-8', newline='\n') as f:
        names = None
        n = 0
        for r in rows:
            if names is None:
                names = tuple(r)
            assert tuple(r) == names and all(v is None or isinstance(v, (int, float, str)) for v in r.values())
            print(json.dumps(r, ensure_ascii=False, allow_nan=False, separators=(',', ':')), file=f)
            n += 1
    assert n
    tmp.replace(dest)
    print(dest.stem, n)


def book(path):
    wb = load_workbook(path, read_only=True, data_only=True)
    try:
        return {ws.title: list(ws.values)[4:] for ws in wb}
    finally:
        wb.close()


@lru_cache(maxsize=8192)
def site(url):
    parts = urlsplit(url)
    if not parts.netloc:
        return 'Файл ' + url[:55] if url else 'Без URL'
    host = parts.netloc.removeprefix('www.')
    return host + ('/' + '/'.join(parts.path.split('/')[1:3]) if host == 'github.com' else '')


def stable(prefix, *fields):
    return prefix + '-' + sha256(json.dumps(fields, ensure_ascii=False).encode()).hexdigest()[:20]


def flatten(items):
    return ' '.join(sorted(set(items)))


def license_meta(code, url, repo, sha):
    if code in CODE_LICENSE:
        file = 'DESCRIPTION' if code == 'A11' else 'LICENSE'
        return CODE_LICENSE[code] + ' для проекта. Права на данные отдельно', f'https://github.com/{repo}/blob/{sha}/{file}'
    if code in {'W13', 'W14'}:
        return ('MIT' if code == 'W13' else 'CC BY 4.0') + ' по карточке набора', url
    if code == 'N3':
        return 'Условия MoneyPuck. Некоммерческое использование с указанием источника, иное уточнять', url
    if repo and sha:
        return 'Лицензия на данные не установлена', f'https://github.com/{repo}/tree/{sha}'
    if urlsplit(url).netloc.endswith('khl.ru'):
        return 'Условия КХЛ. Автоматический сбор требует разрешения', TERMS
    return 'Права на выгрузку не проверены', url


def check_inputs():
    def verify(path, expected):
        if sha256(path.read_bytes()).hexdigest() != expected:
            raise ValueError(f'Input changed: {path.name}. Review snapshot before changing the lock.')

    for path, digest in PINS.items():
        verify(path, digest)
    paths = {}
    manifest = dict(PINS)
    for rel, digest in json.loads((V1 / 'inputs.json').read_text(encoding='utf8')).items():
        path = (V1 if rel.startswith('local/') or '/' not in rel else ROOT) / rel
        verify(path, digest)
        manifest[path] = digest
        key = ('prior-' if path.stem in ('History', 'sources') and path.suffix == '.csv' else '') + path.stem
        assert key not in paths
        paths[key] = path
    assert len(paths) == 36
    put('Inputs', (dict(source_path=path.relative_to(ROOT).as_posix(), sha256=digest, size=path.stat().st_size)
                   for path, digest in manifest.items()))
    return paths


def reconcile(paths):
    base = book(V1BOOK)
    other = book(CBOOK)
    v1 = json.loads((V1 / 'local/register.json').read_text(encoding='utf8'))
    sources = list(stream(paths['sources'], '\t'))
    cards = list(stream(CCSV, ';'))
    archive = {row[0]: row for row in other['Уже брали']}
    # A01..A11 are present at the end of the CSV, not in the 46-row XLSX index.
    assert len(sources) == len(base['Источники']) == len(v1['catalog']) == 53
    assert len(cards) == 57 and len(other['Каталог']) == 46 and len(archive) == 11
    by_code = {r[0]: r for r in base['Источники']}
    for r in sources:
        assert r['URL'] == by_code[r['Код']][-1]
        assert list(r.values()) in v1['catalog']
    for i, card in enumerate(cards):
        if card['Код'].startswith('A'):
            rep, use, _, _, mx, fn, _, sha, url = archive[card['Репозиторий']]
            assert [use, fn, sha, url] == [card[k] for k in ('Содержание', 'Формат', 'Коммит', 'Ссылка')]
            assert max(row[4] for row in v1['usage'] if row[2] == 'github.com/' + rep) == mx
        else:
            assert list(card.values()) == [str(x) if x is not None else '' for x in other['Каталог'][i]]
    assert len(other['Сезоны']) == 9
    assert [sum(r[2] for r in other['Сезоны'] if r[0] == k) for k in ('G02', 'G03')] == [4498, 72798]
    reg = {r['rating_id']: r for r in stream(paths['Registry554'])}
    assert set(reg) == {r[12] for r in base['Игроки']} == {r[11] for r in other['Игроки']}
    assert len(reg) == len(base['Игроки']) == len(other['Игроки']) == 554
    assert all(reg[r[12]]['id'] == r[13] for r in base['Игроки'])
    assert all(reg[r[11]]['name'] == r[0] for r in other['Игроки'])
    assert sum(r[11] != reg[r[11]]['id'] for r in other['Игроки']) == 15
    assert len(base['Ссылки КХЛ']) == len(v1['refs']) == 872
    assert len(base['Матчи']) == len(v1['trials']) == 62
    assert len(base['Архив НХЛ']) == len(v1['nhlist']) == 30
    assert len(base['Примеры']) == len(v1['sample']) == len(list(stream(paths['pilot'], '\t'))) == 13
    report = []
    for sheet, key in [('Матчи', 'G01'), ('Сезоны', None)]:
        for index, row in enumerate(other[sheet], 5):
            if not row or not str(row[0]).startswith(('G02', 'G03', '202')):
                continue
            report.append(dict(code=key or row[0], sheet=sheet, row=index,
                               season=row[0] if key else row[1], group=row[1] if key else row[4],
                               rows=row[4] if key else row[2], unique_count=row[3],
                               games=row[2] if key else None, played=row[5] if key else None,
                               speed=row[6] if key else None, distance=row[7] if key else None,
                               pass_attempt=row[8] if key else None, pass_complete=row[9] if key else None,
                               max_games=None if key else row[5], first_line=None if key else row[6],
                               url=row[-1], status='Ориентир CommunitySources v1'))
    assert len(report) == 13
    put('Checks', report)
    # Retain workbook joins as leads. No alternate name becomes a confirmed identity here.
    put('Leads', (dict(row=i, rating_id=r[11], profile_id=reg[r[11]]['id'], name=r[0],
                       group=r[2], sample=r[3], games25=r[4], games24=r[5], games=r[6],
                       identity_hint=r[7], shared_times=r[8], teams=r[9], khl_id=r[10],
                       toi_games=r[12], pass_games=r[13], distance_games=r[14], line=r[15],
                       url=r[16], name_review=r[17], review_code=r[18], review_url=r[19],
                       club_unconfirmed=r[20], status='Подсказка CommunitySources v1')
                    for i, r in enumerate(other['Игроки'], 5)))
    return sources, cards, v1, base, other


def build_skills(paths, v1, base, other):
    guide = {r['skill']: r for r in stream(paths['skills'], '\t')}
    leads = {r[7]: r for r in other['Навыки']}
    grades = defaultdict(Counter)
    for r in stream(paths['Evidence51']):
        grades[r['skill']][r['grade']] += 1
    assert len(guide) == len(leads) == len(grades) == len(base['Навыки']) == 48
    result = []
    links = []
    for i, row in enumerate(v1['skills']):
        role, label, E, total, codes, measure, caution, features, key, A, B, C, D, link = row
        lead = leads[key]
        assert (role, label, E, total) == lead[:4]
        assert [x or '' for x in row] == [x or '' for x in base['Навыки'][i]]
        assert codes.replace(',', '') == guide[key]['sources']
        assert guide[key]['measure'] == measure and guide[key]['caution'] == caution
        assert [grades[key][g] for g in 'ABCDE'] == [A, B, C, D, E]
        assert total == sum(grades[key].values()) == (56 if key.startswith('g_') else 498)
        result.append(dict(skill=key, label=label, role=role, total=total,
                           A=A, B=B, C=C, D=D, E=E, features=features, sources=guide[key]['sources'],
                           community=lead[4], measure=measure, caution=caution,
                           evidence_type=lead[5], recommendation=lead[6], url=link,
                           community_url=lead[8], direct_v51=A, grade_scope='КХЛ, v5.1'))
        for batch, aliases, detail in [('PlayerSources v1', guide[key]['sources'], measure),
                                      ('CommunitySources v1', lead[4], lead[6])]:
            for code in aliases.split():
                assert code in DETAIL
                links.append(dict(skill=key, code=code, source_id='PS-' + code,
                                  dataset_id='DS-' + FAMILY.get(code, code), mapping=batch,
                                  scope='Кандидат для проверки', detail=detail))
    assert sum(r['E'] for r in result) == 6657
    assert sum(r['role'] == 'Вратарь' for r in result) == 20
    assert len(links) == len({(r['code'], r['skill']) for r in links})
    put('Skills', result)
    put('SkillLinks', links)
    return links


def scan_history(paths, v1, base):
    """Recover every usage counter and pinpoint demonstrable row reuse where possible."""
    records = list(stream(V1 / 'usage.csv'))
    assert len(records) == len(v1['usage']) == len(base['Уже брали']) == 318
    index = {}
    for i, (row, old) in enumerate(zip(records, v1['usage'])):
        assert list(row.values()) == list(map(str, old[:-1]))
        assert [v or '' for v in old] == [v or '' for v in base['Уже брали'][i]]
        index[tuple(old[:3])] = stable('USE', *old[:3])
    assert len(set(index.values())) == 318
    hosts = {'github.com/' + row['Репозиторий']: row for row in stream(CCSV, ';') if row['Код'][0] == 'A'}
    aliases = {r['id']: r['rating_id'] for r in stream(paths['HistoryAliases'])}
    places = defaultdict(Counter)
    info = {}
    players = defaultdict(set)
    found = defaultdict(set)
    repeats = []
    proofs = {}
    matches = {}
    track = defaultdict(list)
    totals = Counter()
    units = defaultdict(set)
    unassigned = Counter()
    derived = []
    g31 = {'archive-proof': 'Архив позиций', 'strict-proof': 'Строгая сверка',
           'observations': 'Матчи и серии', 'goalie-history': 'История вратарей'}
    for path in paths.values():
        stem = path.stem
        if stem in g31:
            version, table = 'G3.1', g31[stem]
        elif 'Research-PlayerSkills-' in str(path) and stem != 'HistoryAliases':
            version = {'v3': 'v3', 'v4': 'v4', 'v5': 'v5.1'}[path.relative_to(ROOT).parts[0][-2:]]
            table = stem
        elif stem in ('Facts', 'Games', 'History', 'SeasonDetails') and path.suffix == '.csv':
            version, table = 'KHL v1', stem
        else:
            continue
        first = 2 if path.suffix == '.csv' else 1
        rel = path.relative_to(ROOT).as_posix()
        for line, item in enumerate(stream(path), first):
            if stem == 'Facts':
                table = item['status']
                if table not in {'prior', 'recovered', 'web', 'repeat'}:
                    unassigned[table] += 1
                    assert table == 'derived'
                    derived.append(dict(fact_id=item['fact_id'], event_group=item['event_group'],
                                        rating_id=item['rating_id'], line=line, parent=item['overlap'],
                                        metric=item['metric'], unit=item['unit'], url=item['url'],
                                        stage=item['stage'], season=item['season'], status='derived'))
                    continue
            src = (item.get('url') or item.get('source') or item.get('source_url') or item.get('reference') or '').split('|')[0].strip()
            host = site(src)
            key = index[version, table, host]
            if host in hosts:
                assert '/' + hosts[host]['Коммит'] + '/' in src, (host, src)
            val = item.get('rating_id') or item.get('id') or item.get('player_id')
            if not val and item.get('nhl_id'):
                val = 'nhl' + str(item['nhl_id'])
            rating = aliases.get(val, val)
            if rating:
                players[key].add(rating)
            is_url = src.startswith(('https://', 'http://'))
            if is_url:
                found[key].add(src)
            totals[key] += 1
            places[src][key] += 1
            info.setdefault((src, key), (version, table, host, rel, line))
            if item.get('unit'):
                units[host].add(item['unit'])
            if stem in g31 and stem.endswith('-proof'):
                sig = tuple(item.items())
                if stem == 'archive-proof':
                    proofs[sig] = key, line
                elif sig in proofs:
                    old_key, old_line = proofs[sig]
                    repeats.append((old_key, old_line, key, line, rating, src, item.get('field'), 'совпадает вся строка'))
            if stem in ('PlayerGameStats', 'Games') and item.get('observedLeague') == 'KHL':
                sig = (item['id'], str(item['game']), item['date'], src, str(item.get('seconds') or ''))
                if stem == 'PlayerGameStats':
                    assert sig not in matches
                    matches[sig] = key, line
                else:
                    track[sig].append((key, line, rating, src))
            if stem == 'Facts' and item['status'] in {'prior', 'repeat', 'recovered'}:
                repeats.append((None, None, key, line, rating, src, item['metric'], item['status']))
    for sig, items in track.items():
        if sig in matches:
            old_key, old_line = matches[sig]
            for key, line, rating, src in items:
                repeats.append((old_key, old_line, key, line, rating, src, 'seconds', 'тот же выход, стадия могла измениться'))
    assert len(places) >= 4558 and sum(s.startswith(('http://', 'https://')) for s in places) == 4558
    for v, t, h, n, ids, urls, *_ in v1['usage']:
        key = index[v, t, h]
        assert (totals[key], len(players[key]), len(found[key])) == (n, ids, urls), (v, t, h)
    assert sum(totals.values()) == 273052
    assert len(derived) == 2549
    put('Derived', derived)
    put('Reuse', (dict(old_usage=orig, old_line=old_line, usage_id=key, line=line,
                       rating_id=rating, reference_id=stable('REF', src), metric=m, basis=basis)
                  for orig, old_line, key, line, rating, src, m, basis in repeats))
    print('Reuse', Counter(z[-1] for z in repeats), 'Excluded by v1', unassigned)
    return index, places, info, found, units



def catalog(sources, cards, links, v1, scan):
    index, places, info, found, units = scan
    exact = defaultdict(set)
    by_host = defaultdict(set)
    repos = defaultdict(set)
    used = defaultdict(set)
    rows = {}
    linked = defaultdict(set)
    for r in links:
        linked[r['code']].add(r['skill'])
    snapshots = {r['Репозиторий']: r['Коммит'] for r in cards if r['Коммит']}
    for item in sources + cards:
        code = item['Код']
        url = item.get('URL') or item['Ссылка']
        url2 = item.get('Дополнение') or ''
        assert url.startswith('https://')
        # A GitHub project page and a pinned file are related only by their repository.
        repo = item.get('Репозиторий') or (site(url).removeprefix('github.com/') if site(url).startswith('github.com/') else '')
        sha = item.get('Коммит') or snapshots.get(repo, '')
        if sha:
            assert re.fullmatch('[a-f0-9]{40}', sha)
            repos['github.com/' + repo].add(code)
        for ref in (url, url2):
            if ref:
                exact[ref.split('#')[0]].add(code)
                by_host[site(ref)].add(code)
        name = item.get('Ресурс') or item['Автор или проект']
        owner = (repo.split('/')[0] if repo else name.split(' · ')[0])
        if code[0] == 'D':
            owner = 'DEL'
        if code in ('K4', 'K8', 'K9', 'K10', 'K11', 'K12', 'K22', 'K23'):
            owner = 'КХЛ'
        if code in ('K1', 'K13', 'K21'):
            owner = 'СТМ'
        if code in ('N1', 'N5', 'N9', 'W22'):
            owner = 'НХЛ'
        if code in ('V1', 'V2', 'V3'):
            owner = item['Лиги']
        if code[0] == 'G' and ' · ' in name:
            owner = name.split(' · ')[0]
        if code in ('W03', 'W23'):
            owner = 'Ласси Аланен и Митчелл Браун'
        if code == 'W08' or code == 'K15':
            owner = 'xGoals'
        provider, kind, unit = DETAIL[code]
        license_name, license_url = license_meta(code, url, repo, sha)
        archive = [r for r in v1['usage'] if repo and 'github.com/' + repo == r[2]]
        league = item.get('Лиги') or item.get('Лига')
        if not league:
            league = {'A01': 'Разные лиги', 'A09': 'АХЛ', 'A10': 'OHL'}.get(code, 'НХЛ')
        period = item.get('Период') or WINDOW.get(code)
        stage = STAGE.get(code)
        if archive:
            yr = sorted({int(y) for r in archive for y in re.findall(r'\d{4}', r[6])})
            if yr:
                period = (str(yr[0]) + '–' if yr[0] != yr[-1] else '') + str(yr[-1]) + ', годы начала в архиве'
            stage = ', '.join(sorted({s for r in archive for s in r[7].split(', ') if s}))
        quality = item.get('Проверка') or item['Состояние']
        if code in {'G10', 'W15'}:
            quality = 'Исключён до проверки периода или данных'
        if code in {'G12', 'G13'}:
            quality = 'Тест, исключён из частот'
        if code in {'G21', 'G22'}:
            quality = 'Исключён по дате'
        if code in {'G01', 'G02', 'G03', 'G04', 'G11'}:
            quality = 'Архив. См. сверку v2'
        if code in {'K1', 'K21', 'K23', 'M1', 'W12', 'W19', 'W23'}:
            access = 'По запросу или подписке. Только описание'
        elif sha:
            access = 'GitHub, фиксированный коммит'
        elif code in ('K11', 'K12', 'K22', 'V3'):
            access = 'Ручная проверка, без автосбора'
        else:
            access = 'По ссылке, см. ограничения'
        related = set()
        for group, _ in RELATIONS:
            if code in group.split():
                related.update(group.split())
        related.discard(code)
        rows[code] = dict(
            code=code, source_id='PS-' + code, dataset_id='DS-' + FAMILY.get(code, code),
            provider=provider, kind=kind, name=name, author=owner, league=league,
            period=period or 'По документу, охват не установлен',
            stage=stage or ('Вне турнира' if kind in {'методика', 'код', 'словарь протокола', 'описание', 'поставщик'}
                            else 'Не установлена или зависит от строки'),
            units=unit, quality=quality, availability=access,
            access=item.get('Формат') or item.get('Что это') or 'см. ссылку',
            license=license_name, publication='В Git только ссылка и описание, без базы',
            version=sha or 'Реестр v1 от 2026-12-20, версия страницы не закреплена',
            url=url, url2=url2, repository=repo,
            content=item.get('Содержание') or item['Что можно добавить'],
            caution=item.get('Ограничения') or item['Доступ и ограничения'],
            usage=item.get('Уже использовали') or (item['Применение'] if code[0] == 'A' else 'Найдено в CommunitySources v1'),
            related=flatten(related), skills=flatten(linked[code]),
            license_url=license_url, planned_use=item.get('Применение') or item.get('Что можно добавить'),
            status_v1=item.get('Состояние') or item.get('Проверка'),
            prior_versions='', usage_count=0, prior_basis='Нет точной связи с usage.csv')
    assert set(rows) == set(DETAIL) and len(rows) == 110
    assert len({r['source_id'] for r in rows.values()}) == 110
    assert len({r['dataset_id'] for r in rows.values()}) == 106
    put('Relations', (dict(group_id=stable('REL', group), code=k, source_id='PS-' + k,
                           related=flatten(set(group.split()) - {k}), reason=note)
                      for group, note in RELATIONS for k in group.split()))
    history = []
    matches = defaultdict(set)
    details = []
    coverage = defaultdict(Counter)
    for src, counts in sorted(places.items()):
        direct = exact.get(src.split('#')[0], set())
        repo_codes = {c for c in repos.get(site(src), set()) if '/' + rows[c]['version'] + '/' in src}
        aliases = direct | repo_codes
        for key, n in sorted(counts.items()):
            v, t, host, path, first = info[src, key]
            for c in aliases:
                used[c].add((v, key))
                matches[key].add(c)
            method = ('URL' if direct else 'Репозиторий и SHA' if repo_codes else
                      'Та же площадка' if host in by_host else 'Локальный файл' if host.startswith('Файл ') else 'Только usage.csv')
            coverage[key][method] += 1
            details.append(dict(reference_id=stable('REF', src), usage_id=key, reference=src,
                                rows=n, usages=len(counts), codes=flatten(aliases), match=method,
                                source_path=path, first_line=first, version=v, table=t, host=host,
                                feed_id=stable('FEED', host)))
    assert sum(r['rows'] for r in details) == 273052
    assert len({(r['reference_id'], r['usage_id']) for r in details}) == len(details)
    put('References', details)
    for code, refs in used.items():
        rows[code].update(prior_versions=' · '.join(sorted({t[0] for t in refs})), usage_count=len(refs),
                          prior_basis='Репозиторий и SHA' if rows[code]['repository'] else 'URL без якоря')
    for batch, table, host, n, ids, urls, period, stage, league, description, metrics, types, example in v1['usage']:
        key = index[batch, table, host]
        ctr = coverage[key]
        basis = ', '.join(f'{name} × {count}' for name, count in sorted(ctr.items()))
        remark = {
            'prior': 'Ранее учтено', 'repeat': 'Повтор, исключён',
            'recovered': 'Новые поля известного протокола',
            'web': 'Новые в Evidence v1', 'Games': 'Повтор выходов v3, уточнение стадии',
            'SeasonDetails': 'Частично пересекается с History',
            'Строгая сверка': 'Пересечение с архивом позиций',
            'ExternalReview': 'Контроль, без начисления',
            'NewSources': 'Дополнения v5.1',
            'NhlMaps': 'Вычислено по событиям',
            'NhlPeaks': 'Содержит повторы максимума',
        }.get(table, 'Отдельное использование. Не суммировать по версиям')
        history.append(dict(usage_id=key, version=batch, table=table, host=host, rows=n, ids=ids, urls=urls,
                            years=period, stage=stage, league=league, description=description, metrics=metrics,
                            types=types, example=example, codes=flatten(matches[key]), match=basis, reuse=remark,
                            host_candidates=flatten(by_host.get(host, set()) - matches[key]),
                            shared_refs=sum(len(places[s]) > 1 for s in found[key]), feed_id=stable('FEED', host)))
    assert len({r['host'] for r in history}) == 127
    assert len({r['host'] for r in history if r['host'].startswith('github.com/')}) == 11
    print('Usage with a mapped code', sum(bool(r['codes']) for r in history))
    print('Aliases with history', len(used))
    print('Shared URLs', sum(s.startswith(('http://', 'https://')) and len(u) > 1 for s, u in places.items()))
    put('Usage', history)
    put('', list(rows.values()))
    feeds = []
    for host in sorted({r['host'] for r in history}):
        used_rows = [r for r in history if r['host'] == host]
        references = [r for r in details if r['host'] == host]
        archive = next((rows[c] for c in sorted(repos.get(host, ())) if c.startswith('A')), None)
        local = host.startswith('Файл ')
        leagues = sorted({s for row in used_rows for s in row['league'].split(', ') if s})
        stages = sorted({s for row in used_rows for s in row['stage'].split(', ') if s})
        yr = sorted({y for r in used_rows for y in re.findall(r'\d{4}', r['years'])})
        scope = sorted({r['version'] for r in used_rows})
        candidates = flatten(by_host.get(host, set()))
        feeds.append(dict(feed_id=stable('FEED', host), host=host, usage_count=len(used_rows),
                          references=len({r['reference_id'] for r in references}),
                          versions=' · '.join(scope), example=references[0]['reference'],
                          author=archive['author'] if archive else 'Не указан' if local else host,
                          period='–'.join(dict.fromkeys([yr[0], yr[-1]])) if yr else 'Не установлен',
                          stage=', '.join(stages) or 'Не установлена',
                          league=', '.join(leagues) or 'Не указана',
                          units=', '.join(sorted(units[host])) or 'См. столбцы исходной таблицы',
                          access='Снимки в CatalogInputs, строки в CatalogReferences',
                          quality='Архив. Использование зависит от таблицы',
                          license=archive['license'] if archive else 'Права на выгрузку не проверены',
                          publication='Только ссылка и описание',
                          sha=archive['version'] if archive else None,
                          candidates=candidates))
    put('Feeds', feeds)


def extra51(paths, index):
    """Unpack compound v5.1 references. Baseline features may not carry an extra URL."""
    cells = {}
    source_refs = []
    linked = set()
    for line, r in enumerate(stream(EVIDENCE), 1):
        cell = r['rating_id'], r['skill']
        ref = set(s.strip() for s in (r['ref'] or '').split('|') if s.strip())
        if cell in cells:
            assert cells[cell][0:2] == (ref, r['grade51'])
        cells.setdefault(cell, (ref, r['grade51'], line))
    for line, r in enumerate(stream(paths['NewSources']), 1):
        cell = r['rating_id'], r['skill']
        refs, grade, evidence_row = cells[cell]
        used = r['source'] in refs
        if used:
            linked.add((*cell, r['source']))
        assert used == (r['quality'] != 'STYLE_ONLY')
        assert r['date'] < '2026-08-01'
        source_refs.append(dict(usage_id=index['v5.1', 'NewSources', site(r['source'])],
                                reference_id=stable('REF', r['source']), url=r['source'],
                                rating_id=cell[0], skill=cell[1], grade=grade,
                                source_row=line, evidence_row=evidence_row, period=r['period'],
                                date=r['date'], unit=r['unit'], value=r['value'], episodes=r['episodes'],
                                successful=r['successful'], quality=r['quality'], linked=int(used),
                                references_in_cell=len(refs)))
    assert linked == {(rid, skill, ref) for (rid, skill), (refs, _, _) in cells.items() for ref in refs}
    assert len(source_refs) == 52 and len(linked) == 50 and sum(bool(row[0]) for row in cells.values()) == 46
    put('V51', source_refs)


def main():
    if not __debug__:
        raise RuntimeError('Assertions required for validation')
    OUT.mkdir(exist_ok=True, parents=True)
    inputs = check_inputs()
    sources, cards, v1, base, other = reconcile(inputs)
    links = build_skills(inputs, v1, base, other)
    historical = scan_history(inputs, v1, base)
    extra51(inputs, historical[0])
    catalog(sources, cards, links, v1, historical)


if __name__ == '__main__':
    main()
