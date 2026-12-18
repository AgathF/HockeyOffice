"""Run from research/skills3: python -m vhl.checks"""
from collections import Counter, defaultdict
from datetime import date
from . import (SNAPSHOT, _partners, _read, _tables, announcements,
               extra, games)
from .future import ALLOWED, load


def audit():
    history = extra()
    index = {(r['id'], r['season']): r for r in history}
    assert len(index) == len(history)
    assert all(2022 <= r['season'] <= 2025 for r in history)
    assert all('hits' not in r and 'blocks' not in r for r in history if r['season'] == 2022)
    assert all('partnerP60' in r and 'partnerCount' in r for r in history if r['season'] == 2025)
    assert all((r['partnerP60'] > 0) == (r['partnerCount'] > 0)
               for r in history if 'partnerP60' in r)
    player = index['vhl22196', 2025]
    assert [player[k] for k in ('gp', 'goals', 'assists', 'shots', 'hits', 'blocks',
                               'seconds', 'ppGoals', 'pim')] == [55, 11, 12, 127, 24, 25, 51260, 3, 42]
    g31 = _read(SNAPSHOT / 'observations.csv')
    prior = {int(r['event'][1:]) for r in g31 if r['league'] == 'VHL' and r['feed'] == 'protocol'}
    fields = ('games', 'shots', 'saves', 'seconds', 'goals', 'assists', 'blocks', 'hits', 'draws', 'wins')
    aliases = {'games': 'gp', 'wins': 'drawsWon'}
    matches = 0
    for o in g31:
        if o['feed'] == 'S25' and o['player_id']:
            p = index[o['player_id'], 2025]
            assert all(p[aliases.get(k, k)] == int(o[k]) for k in fields if o[k])
            matches += 1
    assert matches == 843
    events = games()
    other = {r['game'] for r in events}
    assert not (prior & other)
    assert (prior | other) == set(range(898240, 899232))
    assert len(events) == len({(r['game'], r['id']) for r in events})
    assert all(r['date'] < '2026-08-01' and (r['id'], 2025) in index for r in events)
    sums = defaultdict(Counter)
    for o in g31:
        if o['league'] == 'VHL' and o['feed'] == 'protocol' and o['player_id']:
            sums[o['player_id']].update({aliases.get(k, k): int(o[k]) for k in fields if o[k]})
    for r in events:
        sums[r['id']].update({aliases.get(k, k): r[aliases.get(k, k)]
                              for k in fields if aliases.get(k, k) in r})
    exceptions = set()
    for pid, counts in sums.items():
        total = index[pid, 2025]
        for k, n in counts.items():
            tolerance = total['gp'] if k == 'seconds' and total['role'] != 'G' else 0
            if n > total[k] + tolerance:
                exceptions.add((pid, k))
    assert exceptions <= {('vhl40180', 'gp'), ('vhl40180', 'seconds'), ('vhl37753', 'assists')}, exceptions
    dated = announcements()
    assert all(date.fromisoformat(r['published']) < date(2026, 8, 1) for r in dated)
    peers = [dict(team='A', seconds=900, role='D', goals=1, assists=0),
             dict(team='A', seconds=1800, role='F', goals=0, assists=1),
             dict(team='A', seconds=300, role='G')]
    _partners(peers)
    assert peers[0]['partnerP60'] == 2 and peers[1]['partnerP60'] == 4
    assert peers[2]['partnerCount'] == 2
    later = load()
    assert all(set(r) == set(ALLOWED) and r['season'] == 2026 for r in later)
    assert len({r['id'] for r in later}) == len(later)
    print('VHL seasons', Counter(y for y, row in _tables()), 'linked', Counter(r['season'] for r in history))
    print('VHL protocols', len(other), '+', len(prior), 'new linked', len(events),
          'combined players', len(sums), 'excess counts', sorted(exceptions))
    print('VHL dated', len(dated), 'future skaters', len(later),
          'captains', len({r['id'] for r in events if r.get('captain')}))


if __name__ == '__main__':
    audit()
