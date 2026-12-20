"""NHL goalie experiments. Read only the pinned NetShots exposure file.

No estimator, labels from game ratings, priors from the test set or profile writes.
"""
import hashlib
import json
import math
from collections import defaultdict
from pathlib import Path

SHA256 = 'e2f383e06198a39d375a46ded10097d32006b71960c096f9820bc1d21489f471'
START, DEC, JAN, END = '2025-10-01', '2025-12-01', '2026-01-01', '2026-05-01'
METRICS = ('freeze', 'repeat')
MASKS = ('base', 'rich', 'first5')


def _read(tables):
    path = Path(tables) / 'NetShots.jsonl'
    with path.open('rb') as f:
        assert hashlib.file_digest(f, 'sha256').hexdigest() == SHA256, 'NetShots version'
    data = defaultdict(list)
    events = set()
    with path.open(encoding='utf-8-sig') as f:
        for x in map(json.loads, f):
            if (x['league'], x['stage'], x['season']) != ('NHL', 'REG', 2025):
                continue
            assert START <= x['date'] < END
            assert x['source_id'] == 'PS-N7'
            key = (x['game'], x['event'])
            assert key not in events
            events.add(key)
            if x['eligible']:
                assert not x['goal'] and x['zone'] in ('inner', 'middle', 'outer')
                assert x['freeze'] in (0, 1) and x['repeat'] in (0, 1)
            data[x['rating_id']].append(x)
    assert len(data) == 88 and len(events) == 68849
    return data


def _window(rows, start, end):
    return [x for x in rows if start <= x['date'] < end]


def _first5(rows):
    # A game is observed if the verified log contains at least one on-target shot.
    games = sorted({(x['date'], x['game']) for x in rows})
    assert len(games) >= 5
    allowed = set(games[:5])
    return [x for x in rows if (x['date'], x['game']) in allowed]


def _sample(rows):
    return [x for x in rows if x['eligible']]


def _rate(rows, metric):
    return sum(x[metric] for x in rows) / len(rows)


def _features(rows, sample, rich):
    # No extra signal from time gaps, event sequence, a previous save, a subsequent
    # shot, other failure/stop types, or the complementary outcome.
    games = len({x['game'] for x in rows})
    features = {'games':float(games), 'shots_per_game':len(rows) / games}
    if rich:
        n = len(sample)
        features.update(
            inner=sum(x['zone'] == 'inner' for x in sample) / n,
            mean_distance_m=sum(x['distance_m'] for x in sample) / n,
            mean_angle_deg=sum(x['angle_deg'] for x in sample) / n,
            tips=sum(x['type'] in ('tip-in', 'deflected') for x in sample) / n,
            wrist_snap=sum(x['type'] in ('snap', 'wrist') for x in sample) / n,
            home_share=sum(x['club'] == x['home_club'] for x in sample) / n,
        )
    return features


def _rows(rid, part, task, metric, before, answer, period):
    target = _rate(answer, metric)
    for mask in MASKS:
        subset = _first5(before) if mask == 'first5' else before
        past = _sample(subset)
        assert past
        x = _features(subset, past, mask != 'base')
        past_y, past_n = None, 0
        if task == 'B':
            past_y, past_n = _rate(past, metric), len(past)
            x.update(past_rate=past_y, past_n=float(past_n))
        assert all(math.isfinite(v) for v in x.values())
        yield dict(task=task, league='NHL', pos='G', metric=metric, mask=mask,
                   part=part, r=rid, y=target, n=len(answer), x=x, past_y=past_y,
                   past_n=past_n, period=period)


def datasets(split, tables):
    """Emit one grouped binomial observation per goalkeeper, window, outcome and mask."""
    for rid, rows in sorted(_read(tables).items()):
        whole = _sample(rows)
        if len(whole) >= 300:
            assert split[rid] in ('train', 'val', 'test')
            for metric in METRICS:
                yield from _rows(rid, split[rid], 'A', metric, rows, whole,
                                 '2025-10/2026-04')
        for start, cutoff, end, min_past, min_future, label in (
            (START, DEC, JAN, 100, 50, '2025-10..11 -> 2025-12'),
            (START, JAN, END, 150, 100, '2025-10..12 -> 2026-01..04'),
        ):
            before = _window(rows, start, cutoff)
            answer = _sample(_window(rows, cutoff, end))
            if len(_sample(before)) < min_past or len(answer) < min_future:
                continue
            part = 'test' if cutoff == JAN else ('val' if split[rid] == 'val' else 'train')
            assert max(x['date'] for x in before) < min(x['date'] for x in answer)
            assert not ({x['game'] for x in before} & {x['game'] for x in answer})
            for metric in METRICS:
                yield from _rows(rid, part, 'B', metric, before, answer, label)
