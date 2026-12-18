"""Convert locally saved text tables. Never initiates network requests.

Inputs are the complete rendered, UTF-8 web pages with table cells separated
by | and headings marked ## or #####. No login, third party SDK or paid API.
"""
import argparse
import csv
from datetime import date
import json
from pathlib import Path
import re

ROLES = {'Вратари': 'G', 'Защитники': 'D', 'Нападающие': 'F'}
MONTHS = 'Январь Февраль Март Апрель Май Июнь Июль Август Сентябрь Октябрь Ноябрь Декабрь'.split()
SEASONS = (1166, 1230, 1306, 1374)


def lines(file):
    for line in file.read_text(encoding='utf-8-sig').splitlines():
        line = re.sub(r'^L\d+:\s*', '', line)
        line = re.sub(r'【\d+†([^】]+)】', r'\1', line)
        yield line.strip()


def totals(file):
    role = None
    for line in lines(file):
        if line.startswith('## '):
            role = ROLES.get(line[3:])
        if not role or '|' not in line:
            continue
        r = re.split(r'\s*\|\s*', line)
        if len(r) == (17 if role == 'G' else 27) and r[3].isdigit() and int(r[3]) > 0:
            if r[16 if role == 'G' else 23] != '-':
                yield [role, *r]


def profile(file):
    """Only birth identity and historical regular GP for missing links, no roster."""
    number, name, dob, year, counts = file.stem, '', '', 0, {}
    for line in lines(file):
        if m := re.search(r'Игроки : (.+?) \(', line):
            name = m[1]
        if m := re.search(r'Дата рождения:\s*(\d\d\.\d\d\.\d{4})', line):
            dob = m[1]
        if m := re.match(r'^(\d\d)/\d\d\s*\|\s*Регулярный чемпионат', line):
            year = int(m[1]) + 2000
            continue
        if '|' not in line or line.startswith('Сезон') or re.match(r'^\d\d/\d\d', line):
            year = 0
        if year not in range(2022, 2026):
            continue
        fields = re.split(r'\s*\|\s*', line)
        if len(fields) in (16, 24) and fields[2].isdigit() and int(fields[2]) > 0:
            counts[year] = counts.get(year, 0) + int(fields[2])
    if not name or not dob:
        raise ValueError(f'Cannot verify identity in {file}')
    return [number, name, dob, counts]


def match(file):
    number = int(file.stem)
    role = previous = team = ''
    event_date = None
    rows = []
    data = list(lines(file))
    if not {'Сезон 2025/2026', 'Регулярный чемпионат', f'№{number - 898239}',
            '##### В неравных составах'}.issubset(data):
        raise ValueError(f'Incomplete or mismatching protocol {number}')
    for line in data:
        if m := re.match(r'^(\d+) (\S+) (202[56]),', line):
            event_date = date(int(m[3]), MONTHS.index(m[2]) + 1, int(m[1])).isoformat()
        if line.startswith('##### '):
            role = ROLES.get(line[6:])
            if role == 'G':
                team = previous
        if role and re.match(r'^\d+\s+', line):
            if '|' in line:
                r = re.split(r'\s*\|\s*', line)
            elif m := re.match(r'^(\d+)\s+(.+?)\s+([01]\s+.*)$', line):
                r = [m[1], m[2], *m[3].split()]
            else:
                r = []
            if len(r) == (15 if role == 'G' else 23) and r[2] == '1' and r[14 if role == 'G' else 19] != '-':
                rows.append([role, team, *r])
        if line:
            previous = line
    if not event_date or len(rows) < 30 or len({r[1] for r in rows}) != 2:
        raise ValueError(f'Review game {number}')
    return [number, event_date, rows]


def write_jsonl(file, data):
    text = ''.join(json.dumps(item, ensure_ascii=False, separators=(',', ':')) + '\n' for item in data)
    file.write_text(text, encoding='utf-8')


def write_table(file, rows):
    rows = sorted(set(map(tuple, rows)))
    if not rows:
        raise ValueError(f'Empty table {file}')
    with file.open('w', encoding='utf-8', newline='') as stream:
        csv.writer(stream, delimiter='\t').writerows(rows)


def run():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('destination', type=Path)
    parser.add_argument('--potential-only', action='store_true')
    args = parser.parse_args()
    src, dst = args.source, args.destination
    if args.potential_only:
        folder = dst / 'potential'
        folder.mkdir(parents=True, exist_ok=True)
        rows = ([r[i] for i in [0, 1, 3, 4, 5, 6, 13, 18, 21, 24]]
                for r in totals(src / '2026.txt') if r[0] != 'G')
        write_table(folder / '2026.tsv', rows)
        return
    dst.mkdir(parents=True, exist_ok=True)
    for code in SEASONS:
        write_table(dst / f'{code}.tsv', totals(src / f'{code}.txt'))
    for folder, processor, output in [('players', profile, 'cards'), ('games', match, 'proto')]:
        files = sorted((src / folder).glob('*.txt'))
        if files:
            write_jsonl(dst / f'{output}.jsonl', map(processor, files))


if __name__ == '__main__':
    run()
