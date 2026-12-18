"""VHL 2026/27. Optional overlay for hidden potential ONLY, never an opening input."""
import csv
from collections import Counter
from . import LOCAL, BASE, _anchors, _norm, _partners, _seconds

ALLOWED = ('id', 'season', 'gp', 'shots', 'assists', 'seconds', 'ppGoals',
           'draws', 'partnerCount', 'partnerP60', 'source')


def load():
    path = LOCAL / 'potential' / '2026.tsv'
    if not path.exists():
        return []
    mapping = _anchors()[0]
    rows = []
    with path.open(encoding='utf-8-sig', newline='') as stream:
        for role, name, team, gp, goals, assists, pp, shots, draws, mmss in csv.reader(stream, delimiter='\t'):
            if role not in ('D', 'F') or int(gp) <= 0:
                continue
            seconds = _seconds(mmss) * int(gp)
            if seconds <= 0:
                continue
            rows.append(dict(id=mapping.get((role, _norm(name))), role=role, team=team,
                             gp=int(gp), goals=int(goals), assists=int(assists), ppGoals=int(pp),
                             shots=int(shots), draws=int(draws), seconds=seconds, season=2026,
                             source=f'{BASE}/stats/players/'))
    _partners(rows)
    counts = Counter(r['id'] for r in rows)
    # No team, transfer details, names or target player's future goals cross this boundary.
    return [{k: r[k] for k in ALLOWED} for r in rows
            if r['id'] and counts[r['id']] == 1 and 'partnerP60' in r]
