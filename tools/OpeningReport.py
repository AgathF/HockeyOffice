"""Summarise verified runs. Only summary/ is suitable for the public repository."""
import csv
import sys
import zipfile
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path
from OpeningV2 import read, indexed, require, FIELDS, MODES


def save(path, header, rows):
    with path.open('w', encoding='utf-8', newline='') as stream:
        writer = csv.writer(stream, lineterminator='\n')
        writer.writerow(header.split(','))
        writer.writerows(rows)


def ordinary(root, summary):
    before, after = [indexed(read(root / mode / 'roster.psv', '|')) for mode in ('base', 'after')]
    ids = indexed(read(root / 'pkg/strict/id-map.csv'))
    direct = indexed(read(root / 'pkg/ordinary.csv'))
    deferred = indexed(read(root / 'pkg/deferred.csv'))
    require(before.keys() == after.keys(), 'ordinary roster')
    changes = []
    for i, b in before.items():
        a = after[i]
        require(a == dict(b, hand=direct[i]['side'] if i in direct else b['hand']), 'unexpected card change ' + i)
        if b['hand'] != a['hand']:
            changes.append((i, 0, 'catches' if b['kind'] == 'G' else 'shoots', b['hand'], a['hand']))
    require(len(changes) == 10, 'direct')
    stats = []
    for league in ['KHL', 'VHL', 'MHL', 'FA']:
        group = [i for i in before if i in ids and ids[i]['league'] == league]
        for field in ('shoots', 'catches'):
            selected = [i for i in group if (before[i]['kind'] == 'G') == (field == 'catches')]
            stats.append((league, 0, field, len(selected), *(sum(pop[i]['hand'] in ('L', 'R') for i in selected)
                                                         for pop in (before, after))))
    left, right = [read(root / mode / 'releases.csv') for mode in ('base', 'after')]
    require(len(left) == len(right) == 91, 'release rows')
    for b, a in zip(left, right):
        i = b['player_id']
        active = int(b['day']) >= int(deferred[i]['start_day'])
        require(b['side'] == ('?' if active else 'absent') and
                a == dict(b, side=deferred[i]['side'] if active else 'absent'), 'release')
        if a['day'] == deferred[i]['start_day']:
            changes.append((i, a['day'], 'catches' if a['kind'] == 'G' else 'shoots', b['side'], a['side']))
    require(len(changes) == 23, 'all display changes')
    for day in (32, 68):
        for field in ('shoots', 'catches'):
            n = sum(r[1] == str(day) and r[2] == field for r in changes)
            stats.append(('FA-new', day, field, n, 0, n))
    save(root / 'ordinary-changes.csv', 'player_id,day,field,before,after', changes)
    save(summary / 'ordinary.csv', 'league,day,field,total,known_before,known_after', stats)
    require((root / 'base/match.csv').read_bytes() == (root / 'after/match.csv').read_bytes(), 'match')
    for name in ('match.csv', 'agents.csv'):
        path = root / ('base' if name == 'match.csv' else 'cards') / name
        (summary / name).write_bytes(path.read_bytes())


def history(root, summary):
    results, deltas, skills = [], [], []
    reference = None
    for mode in MODES:
        folder = root / mode
        # Independently created copies differ only in the generated badge book key.
        # Full in-run rollback hashes still include that key.
        with zipfile.ZipFile(folder / 'trial.xml') as slot:
            career = ET.fromstring(slot.read('career.xml'))
        maps = [x for x in career.iter() if 'Map' in x.attrib]
        require(len(maps) == 2503 and all(p.get('Map') == '??????' and not p.get('Shoots') and
                                         not p.get('Catches') for p in maps), 'restored positions')
        career.find('.//Badges/Key').text = ''
        normalized = ET.tostring(career)
        if reference is not None:
            require(normalized == reference, 'same-seed careers differ')
        reference = normalized
        report = read(folder / 'checks.csv')[0]
        require(report['slot_sha256'] == report['restored_sha256'] and
                report['before_sha256'] == report['injected_rollback_sha256'], 'rollback')
        results.append(report.values())
        pkg = root / 'pkg' / mode
        ids = indexed(read(pkg / 'id-map.csv'))
        refs = defaultdict(list)
        for r in read(pkg / 'position-proof.csv'):
            refs[r['player_id'], r['field']].append(r['source_id'])
        changes = []
        for r in read(pkg / 'position-fit.csv'):
            i = r['player_id']
            for field in FIELDS:
                if r[field]:
                    changes.append((i, ids[i]['league'], field, '?', r[field], '|'.join(refs[i, field])))
        save(folder / 'position-changes.csv', 'player_id,league,field,before,after,sources', changes)
        require((len(changes), len({r[0] for r in changes})) ==
                ((890, 708) if mode == 'strict' else (3238, 1900)), 'applied cells')
        groups = Counter((r[1], r[2]) for r in changes)
        for (league, field), n in sorted(groups.items()):
            deltas.append((mode, league, field, 0, n, 0))
        data = read(folder / 'skill-changes.csv')
        require(sum(int(r['changed']) for r in data) == int(report['changed']), 'skill count')
        for key in sorted({r['key'] for r in data}):
            values = [int(r['proposed']) - int(r['old']) for r in data if r['key'] == key]
            skills.append((mode, key, len(values), sum(x < 0 for x in values), values.count(0),
                           sum(x > 0 for x in values), 0))
    save(summary / 'history.csv', ','.join(report.keys()), results)
    save(summary / 'positions.csv', 'mode,league,field,saved_before,trial,after_rollback', deltas)
    save(summary / 'skills.csv', 'mode,key,compared,lower,same,higher,written', skills)


if __name__ == '__main__':
    root = Path(sys.argv[1])
    summary = root / 'summary'
    summary.mkdir(exist_ok=True)
    ordinary(root, summary)
    history(root, summary)
    print('PASS ordinary, history, skill comparison, packed match and rollback')
