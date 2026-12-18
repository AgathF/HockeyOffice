"""NHL Opening v2. Merge the reviewed bio observations into a CSV projection of v1."""
import csv
import hashlib
import re
import sys
from collections import Counter
from decimal import Decimal, ROUND_HALF_UP
from pathlib import Path
from urllib.parse import urlparse

HERE = Path(__file__).resolve().parent
HEAD = 'nhl_id birth_date person_id field reported basis source_url confidence period source_key published_at credit kind'.split()
RETRIEVED = '2026-12-18'
COUNTRY = {'SUI': 'CHE', 'GER': 'DEU', 'DEN': 'DNK', 'LAT': 'LVA'}
# Last-resort phonetic exceptions for names not yet observed in Russian. No identity joins.
FALLBACK = {
    '8481163': 'Чейз Уотерс', '8481422': 'Джейк Луччини', '8482154': 'Алекс Джеффрис',
    '8482458': 'Филипп Дауст', '8482749': 'Жошуа Руа', '8483709': 'Абрам Уиб',
    '8483736': 'Тайлер Музелик', '8483769': 'Самуэль Юнссон', '8483833': 'Этли Калверт',
    '8484534': 'Джибриль Туре', '8485163': 'Томаш Цибулка', '8485166': 'Коннор Майлимок',
    '8485554': 'Диллон Буше', '8486009': 'Райден Эверс', '8486095': 'Кайл Шоветт',
    '8486130': 'Дилан Грицковян', '8486166': 'Викинг Густафссон Нюберг',
    '8486174': 'Кристиан Фицджеральд', '8486212': 'Эскиль Бакке Ольсен'
}


def read(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f, delimiter=';'))


def write(folder, name, rows):
    with (folder / (name + '.csv')).open('w', encoding='utf-8', newline='') as f:
        table = csv.DictWriter(f, fieldnames=rows[0], delimiter=';', lineterminator='\n')
        table.writeheader()
        table.writerows(rows)


def index(rows, *keys):
    result = {}
    for row in rows:
        k = tuple(row[key] for key in keys)
        if k in result or not all(k):
            raise ValueError(f'empty or repeated identifier {k}')
        result[k] = row
    return result


def anthropometry(reported):
    h, w = map(Decimal, reported.split('/'))
    unit = 'cm/kg'
    if h < 100:
        h, w, unit = h * Decimal('2.54'), w * Decimal('0.45359237'), 'in/lb'
    if not (150 <= h <= 225 and 45 <= w <= 150):
        raise ValueError(f'impossible measurement pair {reported}')
    return str(h.quantize(1, ROUND_HALF_UP)), str(w.quantize(1, ROUND_HALF_UP)), unit


def merge(src, dest, evidence):
    payload = evidence.read_bytes()
    if hashlib.sha256(payload).hexdigest() != (HERE / 'evidence.sha256').read_text(encoding='ascii').split()[0]:
        raise ValueError('Bio source changed. Review evidence before refreshing the digest.')
    facts = read(evidence)
    if list(facts[0]) != HEAD:
        raise ValueError('unexpected bio observation schema')
    index(facts, 'nhl_id', 'field')
    rows, aliases, positions, bridge = (read(src / (f + '.csv')) for f in (
        'Players', 'PlayerIdentities', 'PlayerPositions', 'IdentityEvidence'))
    people, identity = index(rows, 'nhl_id'), index(aliases, 'nhl_id')
    index(rows, 'person_id')
    pos = index(positions, 'nhl_id', 'position')
    index(bridge, 'existing_id')
    for b in bridge:
        i = b['nhl_id']
        p, a = people[i,], identity[i,]
        if (p['birth_date'] != b['birth_date'] or p['name_ru'] != b['name_ru']
                or p['person_id'] != b['existing_id'] or a['existing_id'] != b['existing_id']):
            raise ValueError(f'cross-league identity conflict for {i}')
    if Counter(q['pool'] for q in bridge) != {'KHL': 117, 'VHL': 20, 'MHL': 18, 'FA': 18}:
        raise ValueError('Unexpected legacy pool coverage')
    for f in facts:
        i, field, value, basis = (f[k] for k in ('nhl_id', 'field', 'reported', 'basis'))
        p, a = people[i,], identity[i,]
        if (p['birth_date'] != f['birth_date'] or p['person_id'] != f['person_id']
                or not value or value == '-' or not urlparse(f['source_url']).hostname
                or f['kind'] not in {'observed', 'projected', 'undated'}
                or f['confidence'] not in {'high', 'medium', 'low'}
                or (f['period'] and f['period'] > '2026-08-01')):
            raise ValueError(f'recheck {i} {field}')
        f.update(retrieved_at=RETRIEVED, unit='')
        if field == 'height_weight':
            if p['height_cm'] or p['weight_kg']:
                raise ValueError(f'not a missing pair for {i}')
            h, w, f['unit'] = anthropometry(value)
            p.update(height_cm=h, weight_kg=w, measurement_source=basis, measurement_url=f['source_url'],
                     measurement_credit=f['credit'], measurement_published_at=f['published_at'])
        elif field == 'russian_name':
            if p['name_method'] != 'estimated' or not re.fullmatch(r"[а-яА-ЯёЁ .’'-]+", value):
                raise ValueError(f'invalid or already established spelling {i} {value}')
            method = 'draft_ru' if basis == 'draft_pick_bilingual' else 'verified_ru'
            for row in (p, a):
                row.update(name_ru=value, name_method=method)
            if not a['source_url']:
                a['source_url'] = f['source_url']
        elif field == 'forward_class' or field.startswith('other_'):
            primary = field == 'forward_class'
            if p['position'] not in ('F', 'C', 'R', 'L') or (primary and p['position'] != 'F'):
                raise ValueError(f'position conflict {i}')
            target = {'R': 'RW', 'L': 'LW'}.get(value, value)
            if target not in ('RW', 'LW', 'C'):
                raise ValueError(f'unsupported position {target}')
            if primary:
                p['position'] = value
            elif f['kind'] == 'observed' and not p['alternate_position_observed'] and value[:1] != p['position']:
                p['alternate_position_observed'] = value[:1]
            slot = pos[i, target]
            if int(slot['fit']) < 0:
                slot.update(fit='3' if primary else '1',
                            confidence=f['confidence'] if primary else 'low', basis=basis)
        elif field == 'name_alias':
            continue  # historical alias only, never replace the NHL spelling
        elif field in ('birth_city', 'birth_region', 'birth_country', 'nationality_reported', 'citizenship',
                       'jersey_last', 'draft_year', 'draft_round', 'draft_pick', 'draft_club'):
            if p[field]:
                raise ValueError(f'attempted overwrite {i} {field}')
            p[field] = value
            if field == 'nationality_reported':
                p['nationality_source'] = f['source_url']
            if field.startswith('draft_') and not p['draft_source']:
                p['draft_source'] = f['source_url']
        else:
            raise ValueError(field)

    for p in rows:
        i = p['nhl_id']
        if i in FALLBACK and p['name_method'] == 'estimated':
            p['name_ru'] = identity[i,]['name_ru'] = FALLBACK[i]
        if p['birth_country']:
            key = p['birth_country'].upper()
            p['birth_country'] = COUNTRY.get(key, key)
        if (not p['height_cm'] or not p['weight_kg'] or p['position'] not in ('C', 'L', 'R', 'G', 'D')
                or p['shoots_catches'] not in ('L', 'R') or p['name_ru'] != identity[i,]['name_ru']):
            raise ValueError(f'profile check failed for {i}')
    dest.mkdir(exist_ok=True, parents=True)
    for name, result in [('Players', rows), ('PlayerIdentities', aliases),
                         ('PlayerPositions', positions), ('BioEvidence', facts)]:
        write(dest, name, result)
    print('BioEvidence', len(facts), 'name methods', dict(Counter(x['name_method'] for x in rows)))
    print('Measurements', dict(Counter(x['basis'] for x in facts if x['field'] == 'height_weight')))
    print('Coverage', {k: sum(bool(x[k]) for x in rows) for k in (
        'height_cm', 'weight_kg', 'birth_city', 'birth_country', 'jersey_last',
        'nationality_reported', 'citizenship', 'draft_year', 'draft_club', 'alternate_position_observed')})


if __name__ == '__main__':
    source = Path(sys.argv[1])
    target = Path(sys.argv[2])
    inputs = (Path(sys.argv[3]) if len(sys.argv) > 3 else HERE.parents[1] / 'local' / 'bios' / 'evidence.csv')
    merge(source, target, inputs)
