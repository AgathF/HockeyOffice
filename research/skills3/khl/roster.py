"""Date-limited manual links. No lookup by current club or by future performance."""
from datetime import date
from pathlib import Path
import csv

# Individual links from the official extension marker (through May 31 only).
# No live membership, post-cutoff newcomers, offers, or tryouts inferred from this page.
EXTENDED = {
    'Авангард': '026 027 028 029 036',
    'Автомобилист': '091 095 083',
    'Адмирал': '302 303 309 301',
    'Ак Барс': 'khl41680 khl22244 khl39096 khl40252',
    'Амур': '250 251 252 254 255 256 257 258',
    'Барыс': '269 271 273 275 279',
    'Динамо Москва': '170 171 172 173',
    'Динамо Минск': '045 050 056',
    'Лада': '324 326 329',
    'Локомотив': 'khl25404 khl30198 khl42531',
    'Металлург': '403',
    'Нефтехимик': '205 212 213 214 215',
    'СКА': 'pedan dish',
    'Салават Юлаев': '100 101 102 103 104 107 108 111 113 388 114 116 099',
    'Северсталь': 'greg abrosimov veryaev ivantsov kazulaev kvochko okunev korolev skotnikov',
    'Сибирь': '228 229 230 231 233 427 235 397 225 226',
    'Спартак': '183 184 186',
    'Торпедо': '129 131 133 135 136',
    'Трактор': '352 152 358',
    'Сочи': '343 340',
    'ЦСКА': '063 064 067 075',
}
# Dated reports of completed arrivals only. Excludes offers, rights alone and trials.
ARRIVED = {
    'Металлург':'001 002',
    'Авангард':'022 023',
    'Динамо Минск':'040',
    'ЦСКА':'057 058 447',
    'Автомобилист':'077 078 081 082',
    'Салават Юлаев':'097',
    'Торпедо':'120 121 123 125',
    'Северсталь':'artamonov tankov yan',
    'СКА':'maklyukov semin chebykin',
    'Трактор':'350 143',
    'Динамо Москва':'156 157 158 159 160',
    'Спартак':'451 176',
    'Нефтехимик':'196 197 198 199',
    'Сибирь':'219 220 222 224',
    'Амур':'238 239 240 242 244 245 247',
    'Барыс':'261 262',
    'Шанхайские Драконы':'281 283 284 285 286 419 287:2027 290',
    'Адмирал':'293 294 295 441 298 300',
    'Лада':'315 316 317 318 320',
    'Сочи':'454 331 332 333 334 335 456 337 462 338 339',
}
NEWS = [
    ('06/01/562951', {'Локомотив': 'khl20955:2028 khl15416:2028 khl15995:2028 khl22050:2028 khl22681:2028 khl17954:2027 khl22607:2027 khl17609:2027 khl21886:2027',
                      'ЦСКА':'059:2028', 'Торпедо':'122:2028 124', 'Спартак':'174:2028 193:2029',
                      'Сибирь':'218:2028', 'Сочи':'461:2027 336:2027', 'Авангард':'021:2029',
                      'Металлург':'007:2028 019:2028', 'Адмирал':'296:2027 299:2027', 'Амур':'246:2027',
                      'Автомобилист':'076', 'СКА':'ata'}),
    ('06/07/563081', {'Амур':'408', 'Сочи':'458:2028'}),
    ('06/10/563127', {'Сибирь':'221', 'Амур':'243 241', 'Барыс':'277:2027'}),
    ('07/28/563884', {'Амур':'galenyuk', 'Шанхайские Драконы':'289:2027'}),
    ('07/02/563555', {'Спартак':'378:2028', 'Шанхайские Драконы':'288:2027',
                      'Салават Юлаев':'096:2028', 'Северсталь':'gusev graf', 'Динамо Минск':'039:2028'}),
    ('07/08/563640', {'Спартак':'181:2029', 'Лада':'319:2027', 'Ак Барс':'khl17664:2028', 'Автомобилист':'080:2028'}),
    ('07/14/563700', {'Автомобилист':'089:2027', 'Лада':'369:2027', 'Шанхайские Драконы':'291:2027'}),
    ('07/29/563899', {'Трактор':'142:2028', 'Авангард':'348:2027'}),
]
LIVE = [
    (4, {'СКА':'weiss'}),
    (8, {'Лада':'374'}),
    (12, {'Динамо Москва':'155:2028 161:2027'}),
    (16, {'Авангард':'020:2027', 'Лада':'313'}),
    (29, {'Спартак':'175', 'Шанхайские Драконы':'282',
          'Барыс':'260', 'Трактор':'355:2027', 'Ак Барс':'khl39453'}),
]


def load():
    root = Path(__file__).resolve().parents[3]
    records = {}
    with (root / 'LeaguePlayers.csv').open(encoding='utf-8-sig') as f:
        ids = {x['id'] for x in csv.DictReader(f, delimiter=';')}
    with (root / 'LeagueClubs.csv').open(encoding='utf-8-sig') as f:
        clubs = {x['club'] for x in csv.DictReader(f, delimiter=';')}

    def collect(mapping, published, source):
        assert date.fromisoformat(published) < date(2026, 8, 1)
        for club, keys in mapping.items():
            assert club in clubs
            for key in keys.split():
                pid, _, year = key.partition(':')
                if pid.isdigit():
                    pid = 'sim100' + pid
                assert pid in ids and pid not in records, pid
                records[pid] = dict(id=pid, club=club, source=source, published=published,
                                    contractThrough=int(year) if year else None)
    collect(EXTENDED, '2026-06-01', 'https://www.khl.ru/news/2026/06/01/561886.html')
    collect(ARRIVED, '2026-07-29', 'https://sport.business-gazeta.ru/article/317084')
    for key, mapping in NEWS:
        collect(mapping, '2026-' + key[:5].replace('/', '-'), 'https://www.khl.ru/news/2026/' + key + '.html')
    for day, mapping in LIVE:
        collect(mapping, f'2026-07-{day:02d}', 'https://www.sports.ru/hockey/blogs/3411419.html')
    return [records[k] for k in sorted(records)]


if __name__ == '__main__':
    data = load()
    base = Path(__file__).resolve().parents[4]
    with (base / 'Research-G4-Pay/contracts.csv').open(encoding='utf-8-sig') as f:
        official = {row['player_id'] for row in csv.DictReader(f)
                    if row['confidence'] == 'official' and row['cutoff'] == 'dated'
                    and row['league'] == 'KHL' and '1900' < row['published_on'] < '2026-08-01'}
    by_id = {row['id']: row for row in data}
    assert len(official) == 22 and not official.intersection(by_id)
    assert len(by_id) == len(data) == 237
    assert len({row['club'] for row in data}) == 22
    assert by_id['galenyuk']['club'] == 'Амур'
    assert not {'sim100360', 'sim100439', 'sim100448', 'glotov'}.intersection(by_id)
    assert sum(bool(row['contractThrough']) for row in data) == 43
    print('237 additional links, 43 terms, 22 clubs and no G4 duplication')
