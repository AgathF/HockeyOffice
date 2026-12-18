"""Focused checks for the G8.1.2 biography overlay, without the simulation or network."""
import csv
import hashlib
import io
import sys
from collections import Counter
from difflib import SequenceMatcher
from pathlib import Path
import re

from build import HEAD, HERE, anthropometry, index, read


def norm(name):
    return re.sub('[^а-я]', '', name.lower().replace('ё', 'е'))


def check(src, output, legacy=None):
    before = index(read(src / 'Players.csv'), 'nhl_id')
    now = index(read(output / 'Players.csv'), 'nhl_id')
    bridge = index(read(output / 'PlayerIdentities.csv'), 'nhl_id')
    pos = index(read(output / 'PlayerPositions.csv'), 'nhl_id', 'position')
    obs = read(output / 'BioEvidence.csv')
    evidence = index(obs, 'nhl_id', 'field')
    assert set(before) == set(now) == set(bridge) and len(now) == 2328
    assert len(index(list(now.values()), 'person_id')) == len(now)
    assert len(pos) == 6 * len(now)
    rebuilt = io.StringIO(newline='')
    writer = csv.DictWriter(rebuilt, fieldnames=HEAD, delimiter=';', lineterminator='\n', extrasaction='ignore')
    writer.writeheader()
    writer.writerows(obs)
    assert hashlib.sha256(rebuilt.getvalue().encode()).hexdigest() == (HERE / 'evidence.sha256').read_text().split()[0]
    for (i,), p in now.items():
        prev, linked = before[i,], bridge[i,]
        assert all(p[k] == prev[k] for k in ('nhl_id', 'person_id', 'birth_date', 'shoots_catches', 'identity_status'))
        assert linked['name_ru'] == p['name_ru'] and linked['name_method'] == p['name_method']
        assert p['name_ru'].strip() and p['height_cm'] and p['weight_kg']
        if prev['height_cm']:
            assert (p['height_cm'], p['weight_kg']) == (prev['height_cm'], prev['weight_kg'])
        else:
            e = evidence[i, 'height_weight']
            assert anthropometry(e['reported']) == (p['height_cm'], p['weight_kg'], e['unit'])
            assert p['measurement_url'] == e['source_url']
        if prev['position'] == 'F':
            assert p['position'] in ('L', 'R', 'C')
            target = {'L': 'LW', 'C': 'C', 'R': 'RW'}[p['position']]
            assert int(pos[i, target]['fit']) > 0
        if p['name_method'] in ('draft_ru', 'verified_ru'):
            assert evidence[i, 'russian_name']['reported'] == p['name_ru']
        if p['draft_year']:
            assert all(p[k] for k in ('draft_club', 'draft_round', 'draft_pick'))
        if p['citizenship']:
            assert evidence[i, 'citizenship']['basis'] in ('khl_registered_citizenship', 'interview')
    assert now['8471215',]['citizenship'] == 'RUS|USA'
    assert now['8480791',]['position'] == 'C'
    assert sum(p['name_ru'] == 'Элиас Петтерссон' for p in now.values()) == 2
    assert Counter(o['kind'] for o in obs) == {'undated': 83, 'projected': 37, 'observed': 4710}
    assert anthropometry('71.75/185') == ('182', '84', 'in/lb')
    if legacy:
        with legacy.open(encoding='utf-8-sig', newline='') as f:
            game = list(csv.DictReader(f))
        ids = {x['player_id']: x for x in game}
        ambiguous = []
        by_birth = {}
        for x in game:
            by_birth.setdefault('-'.join(reversed(x['birth_source_raw'].split('.'))), []).append(x)
        for p in now.values():
            if p['identity_status'] == 'matched':
                x = ids[p['person_id']]
                assert x['name'] == p['name_ru'] and x in by_birth[p['birth_date']]
                continue
            for x in by_birth.get(p['birth_date'], ()):
                if SequenceMatcher(None, norm(x['name']), norm(p['name_ru'])).ratio() >= .75:
                    ambiguous.append((p['nhl_id'], x['player_id']))
        assert not ambiguous, ambiguous
        print('G3 source profiles', len(game), 'new strong unresolved candidates', len(ambiguous))
    print('OK', len(now), 'identities,', len(obs), 'audited bio changes')


if __name__ == '__main__':
    check(*map(Path, sys.argv[1:]))
