"""Validate the pinned, private v2 package and produce separate, minimal inputs.
Run after Import31 on an unmodified 0.41.6 control. No networking or career writes.
"""
import csv
import hashlib
import sys
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = '0076aac71c6adfe16efcb56439671a673ede57c83c21cce10c57f387ed7aceac'
FIELDS = 'LW C RW LD RD G shoots catches'.split()
MODES = {'strict': (277, 233, 45, 8467, 8235), 'archive': (439, 1613, 52, 9043, 8780)}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path, separator=','):
    with path.open(encoding='utf-8-sig', newline='') as stream:
        return list(csv.DictReader(stream, delimiter=separator))


def indexed(rows, key='player_id'):
    result = {r[key]: r for r in rows}
    require(len(result) == len(rows) and '' not in result, 'duplicate or missing ' + key)
    return result


def verify_package(pkg):
    manifest = pkg / 'SHA256.txt'
    require(sha(manifest) == MANIFEST, 'unexpected G31-start-v2 manifest')
    files = {manifest}
    for line in manifest.read_text('utf-8').splitlines():
        digest, name = line.split('  ', 1)
        file = pkg / name
        require(file not in files and sha(file) == digest, name)
        files.add(file)
    require(files == {f for f in pkg.rglob('*') if f.is_file()}, 'package file list')
    inputs = indexed(read(pkg / 'inputs/provenance.csv'), 'source')
    for name in ['PublicPositions32', 'LeaguePlayers', 'VhlReserve', 'YouthFull', 'AgentPool']:
        require(sha(ROOT / (name + '.csv')) == inputs[name + '.csv']['sha256'], name)
    print('PASS manifest', len(files)-1, 'files and 5 game inputs')


def roster(pkg, control):
    actual = indexed(read(control / 'roster.psv', '|'))
    expected = indexed(read(pkg / 'inputs/observed.psv', '|'))
    require(actual.keys() == expected.keys() and len(actual) == 2504, 'control population')
    for i, row in actual.items():
        fields = ['kind', 'league', 'team', 'year', 'name']
        if row['league'] == 'KHL':
            fields += ['staff', 'hand']
            require(row['role'] == expected[i]['p1'], 'P1 role ' + i)
        require(all(row[k] == expected[i][k] for k in fields), 'control ' + i)
    return actual


def check_ids(path, actual):
    ids = indexed(read(path / 'id-map.csv'))
    agents = indexed(read(ROOT / 'AgentPool.csv', ';'), 'id')
    require(len(ids) == 2496, 'id-map')
    for i, row in ids.items():
        if row['action'] == 'DEFER':
            a = agents[i]
            require(i not in actual and row['league'] == 'FA' and row['club_id'] == '-1'
                    and a['day'] == row['start_day'] and a['position'] == row['game_position'], i)
            continue
        p = actual[i]
        # MHL affiliate IDs use a separate namespace (Academy41). Team is the parent.
        club = {'MHL': int(p['affiliate']) - 1000, 'VHL': int(p['affiliate'])}.get(p['league'], int(p['team']))
        require(row['start_day'] == '0' and p['kind'] == row['game_position'] and
                row['league'] == p['league'] and int(row['club_id']) == club, 'club/class ' + i)
    require(Counter(r['action'] for r in ids.values()) ==
            {'REVIEW': 2474, 'DEFER': 13, 'PAIR_REVIEW': 8, 'HOLD': 1}, 'actions')
    return ids


def before_cutoff(row, mode):
    if row['precision'] == 'day':
        return date.fromisoformat(row['observed_on']) < date(2026, 8, 1)
    return (mode == 'archive' and row['precision'] == 'season' and row['observed_on'] == ''
            and int(row['source_season'][:4]) < 2026)


def check_import(pkg, mode, actual, imported):
    path = pkg / mode
    ids = check_ids(path, actual)
    accepted = {i for i, r in ids.items() if r['action'] == 'REVIEW' and r['start_day'] == '0'}
    positions = indexed(read(path / 'position-fit.csv'))
    require(positions.keys() == accepted, 'unapproved position ID')
    require((imported / 'errors.txt').stat().st_size == 0, 'Import31 errors')
    diff = imported / 'diff.csv'
    for ref in ('import-game', 'import-p1'):
        require(sha(diff) == sha(pkg / 'validation' / ref / mode / 'diff.csv'), ref)
    rows = read(diff)
    missing = {r['player_id'] for r in rows if r['action'] == 'missing' and r['field'] == 'player'}
    generated = {i for i in actual if i.startswith('academy-')}
    excluded = {i for i, r in ids.items() if r['action'] in ('HOLD', 'PAIR_REVIEW')}
    require(len(generated) == 21 and len(excluded) == 9 and missing == generated | excluded
            and missing == actual.keys() - accepted, 'missing IDs')
    holds = read(path / 'field-holds.csv')
    blocked = {(r['player_id'], r['field']) for r in holds if r['import_action'] == 'skip_field'}
    require(len(blocked) == len(holds) == 12 and all(not positions[i][k] for i, k in blocked), 'field holds')
    sources = indexed(read(path / 'sources.csv'), 'source_id')
    require(all(before_cutoff(s, mode) and s['reference'] and s['basis'] for s in sources.values()), 'source date')
    values = {(i, k, row[k]) for i, row in positions.items() for k in FIELDS if row[k]}
    proofs = defaultdict(list)
    for r in read(path / 'position-proof.csv'):
        key = (r['player_id'], r['field'], r['value'])
        require(r['source_id'] in sources and r['confidence'] in ('low', 'medium', 'high'), 'proof')
        proofs[key].append(r['source_id'])
    require(proofs.keys() == values, 'source/field coverage')
    allowed = {'G': ('G', 'catches'), 'F': ('LW', 'C', 'RW', 'shoots'), 'D': ('LD', 'RD', 'shoots')}
    for i, k, v in values:
        # The single D/C secondary role is explicitly grandfathered in archive v1.
        require(k in allowed[ids[i]['game_position']] or
                (mode, i, k, v) == ('archive', 'vhl29936', 'C', '2'), 'class ' + i)
    skills = read(path / 'skills-start.csv')
    for r in skills:
        require(r['player_id'] in accepted and (r['player_id'], r['key']) not in blocked
                and r['source_id'] == 'S-' + r['player_id'] + '-' + r['key']
                and r['source_id'] in sources and r['method'] == 'estimated', 'skill/source')
    roles = {i for i, k, v in values if k in FIELDS[:6] and v != '0' and ids[i]['league'] == 'KHL'}
    counts = (len(roles), sum(k == 'shoots' for i, k, v in values), sum(k == 'catches' for i, k, v in values),
              len(skills), sum(r['action'] == 'proposed' for r in rows))
    require(counts == MODES[mode], 'unexpected counts')
    print('PASS', mode, len(accepted), 'IDs, 21+9 missing, 12 holds, sources', len(sources), counts)
    return (['HO31|G31-start-v2|' + mode + '|2026/27|2026-08-01'] +
            sorted(i + '|' + ids[i]['game_position'] + '|' + ''.join(row[k] or '?' for k in FIELDS)
                   for i, row in positions.items()))


def sides(pkg):
    all_cases = indexed(read(pkg / 'cases-34.csv'))
    blocked = {r[0] for r in (line.split('|') for line in (ROOT / 'PublicPositions32.csv').read_text(
        encoding='utf-8-sig').splitlines()) if r[4] == '!'}
    require(blocked == all_cases.keys() and len(blocked) == 34, 'P1 blocks')
    require(Counter(r['decision'] for r in all_cases.values()) ==
            {'conflict': 2, 'class_hold': 1, 'pair_hold': 8, 'ordinary': 10, 'deferred': 13}, 'decisions')
    lines = []
    for group in ('ordinary', 'deferred'):
        data = indexed(read(pkg / (group + '.csv')))
        require(data.keys() == {i for i, r in all_cases.items() if r['decision'] == group}, group)
        for i, row in data.items():
            r = all_cases[i]
            day = row.get('start_day', '0')
            require(row['kind'] == r['game_position'] and row['side'] == r['side'] in ('L', 'R') and
                    r['field'] == row.get('field', r['field']) == ('catches' if row['kind'] == 'G' else 'shoots')
                    and r['start_day'] == day and r['confidence'] == ('medium' if day == '0' else 'high'), i)
            lines.append('|'.join((i, row['kind'], day, row['side'])))
    return sorted(lines)


def main(pkg, control, imported, output):
    verify_package(pkg)
    actual = roster(pkg, control)
    for mode in MODES:
        content = check_import(pkg, mode, actual, imported / mode)
        target = output / mode
        target.mkdir(parents=True, exist_ok=False)
        (target / 'opening.ho31').write_bytes(('\n'.join(content) + '\n').encode())
    data = sides(pkg)
    (output / 'OpeningSides32.dat').write_bytes(('\n'.join(data) + '\n').encode())
    print('PASS 10+13 display grants, 11 unresolved')


if __name__ == '__main__':
    main(*(Path(x).resolve() for x in sys.argv[1:]))
