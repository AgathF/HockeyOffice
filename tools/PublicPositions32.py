"""Create the optional host reference for HockeyOffice 0.41.5 P1. Python 3, no downloads."""
import csv
import hashlib
import sqlite3
import sys
from pathlib import Path
from collections import Counter

root = Path(__file__).resolve().parents[1]
database, reference = (Path(arg).resolve() for arg in sys.argv[1:])
for path, digest in [
    (database, '8624b9bcce1a3ce0567b5b53775013987a32f770f79e9e518e23ba63c9048555'),
    (reference, '42832aecf42d04ef7f8b18bcfb562ba3e4f4eabddf7c7552e94dfabe596c948b')
]:
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise ValueError('Check input version: ' + path.name)

db = sqlite3.connect(database.as_uri() + '?mode=ro', uri=True)
db.row_factory = sqlite3.Row
with reference.open(encoding='utf-8-sig', newline='') as src:
    current = {r['player_id']: r for r in csv.DictReader(src)}
ids = list(db.execute('select * from id_map order by player_id'))
assert len(ids) == len(current) == 2496
held = {r[0] for r in db.execute('select distinct player_id from field_holds')}
views = {mode: {r['player_id']: r for r in db.execute(
    'select * from trial_positions where mode=?', (mode,))} for mode in ('strict', 'archive')}
assert all(len(data) == 2474 for data in views.values())
lines = []
counts = Counter()
for row in ids:
    player = row['player_id']
    kind = row['game_position']
    key = 'catches' if kind == 'G' else 'shoots'
    league = row['league']
    fields = [player,kind]
    eligible = row['action'] == 'REVIEW' and row['start_day'] == 0
    sides = {current[player][key]}
    for mode, data in views.items():
        v = data.get(player)
        assert bool(v) == eligible
        if not v:
            fields.append('???????')
            continue
        assert (v['season'],v['as_of']) == ('2026/27','2026-08-01')
        slots = ''.join('?' if v[k] is None else str(v[k]) for k in ('LW','C','RW','LD','RD','G'))
        sides.add(v[key])
        fields.append(slots + (v[key] or '?'))
    sides -= {None, ''}
    assert sides <= {'L','R'}
    # The later directory supplies only the public stick/glove side, never play or skills.
    if player in held or len(sides)>1 or not eligible:
        fields[2:] = [s[:6] + '?' for s in fields[2:]]
        fields.append('!')
    else:
        fields.append(next(iter(sides), '?'))
    for mode, val in [('directory',current[player][key]),('ordinary',fields[-1]),
                      ('strict',fields[2][6]),('archive',fields[3][6])]:
        counts[mode,league,key,'total'] += 1
        counts[mode,league,key,'missing'] += int(val not in ('L','R'))
    lines.append('|'.join(fields))
db.close()
out = root / 'PublicPositions32.csv'
out.write_bytes(('\n'.join(lines)+'\n').encode('utf-8'))
print(hashlib.sha256(out.read_bytes()).hexdigest().upper())
for mode in ('directory','ordinary','strict','archive'):
    for league in ('KHL','VHL','MHL','FA'):
        print(mode,league,*[f"{k} missing {counts[mode,league,k,'missing']}/{counts[mode,league,k,'total']}" for k in ('shoots','catches')])
