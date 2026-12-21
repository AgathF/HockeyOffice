"""Build the owner's private workbook snapshot. No game files are written."""
import csv
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LOCAL = ROOT / 'local'
DEST = LOCAL / 'book'
DEST.mkdir(exist_ok=True)
V6 = ROOT.parents[2] / 'Research-PlayerSkills-v6/research/skills6/local/tables'
V3 = ROOT.parents[2] / 'Research-PlayerSources-v3/research/sources3/local/validation'


def parse(k, value):
    if value is None:
        raise ValueError(f'Missing CSV field {k}')
    v = value.strip()
    if not v:
        return None
    if k in ('rating_id', 'source_id', 'game_id', 'model_id', 'id', 'source', 'version'):
        return v
    if re.fullmatch(r'-?\d+', v):
        return int(v)
    if re.fullmatch(r'-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?', v):
        return float(v)
    return v


def read(name, directory=LOCAL):
    with open(directory / (name + '.csv'), encoding='utf-8-sig', newline='') as f:
        data = list(csv.DictReader(f))
    return [{k: parse(k, v) for k, v in row.items()} for row in data]


def index(rows, *keys):
    m = {tuple(x[k] for k in keys): x for x in rows}
    assert len(m) == len(rows), f'Duplicate key {keys}'
    return m


def flag(x):
    assert x in [0, 1, None, 'True', 'False', 'Да', 'Нет'], x
    return None if x is None else 'Да' if x in (1, 'True', 'Да') else 'Нет'


def season(x):
    return f'{x}/{str(x + 1)[-2:]}'


league = dict(KHL='КХЛ', NHL='НХЛ', VHL='ВХЛ', ALL='Все')
position = dict(F='Нап.', D='Защ.', G='Врат.', ALL='Все')
stage = dict(base='v6', fixed='Старые нормы', full='v6.1')
kind = dict(sport='Спортивная', tactic='Тактическая', physiology='Нагрузка')
skills = {'shot_block': 'Блоки', 'positioning': 'Позиция', 'stick_check': 'Отбор'}
role_names = {r['role']:r['label'] for r in map(json.loads, (V6 / 'Weights6.jsonl').read_text(encoding='utf-8-sig').splitlines())}


def labels(x):
    for k, dic in [('league', league), ('position', position), ('stage', stage), ('kind', kind)]:
        if k in x:
            x[k] = dic.get(x[k], x[k])
    if 'season' in x:
        x['season'] = season(x['season'])
    if 'role' in x:
        x['role_label'] = role_names.get(x['role'], x['role'])
    return x


def extract():
    raw = read('impact/Impact')
    assert len(raw) == 2428
    by_id = index(raw, 'rating_id')
    high = index(read('impact/Impact80'), 'rating_id')
    khl8 = index(read('impact/ImpactKHL'), 'rating_id')
    assert len(khl8) == 8 and high.keys() <= by_id.keys() and khl8.keys() <= by_id.keys()
    trace = read('model/trace')
    history = index(trace, 'rating_id')
    assert history.keys() <= by_id.keys()
    examples = read('review', V3)
    assert len(examples) == 2
    checks = read('corrections')
    season_rows = index(checks, 'rating_id', 'season')
    risk = index(read('risk'), 'rating_id', 'season')
    assert len(risk) == 909 and set(risk) == {k for k, v in season_rows.items() if v['risk'] == 1}
    assert len({k[0] for k in risk}) == 536
    for key, x in risk.items():
        assert x['old_blocks'] == season_rows[key]['old_blocks'] and x['new_blocks'] == season_rows[key]['mp_blocks']
    for case in examples:
        r = season_rows[case['rating_id'], case['season']]
        assert r['old_blocks'] == case['old_blocks'] and r['mp_blocks'] == case['observed_blocks']
    # Preserve the exact comparison cohort even if a player's rating key differs from the NHL ID.
    example_ids = [season_rows[x['rating_id'], x['season']]['model_id'] for x in examples]
    included = [x for x in raw if x['changed'] or x['risk'] or x['direct'] or (x['rating_id'],) in history
                or (x['rating_id'],) in high or (x['rating_id'],) in khl8 or x['block_fixed'] != x['block_base']]
    players = index(included, 'rating_id')
    assert len([x for x in included if x['risk']]) == 536
    assert all((rid,) in players for rid in example_ids)
    assert not any(x['position'] == 'G' for x in included)
    cases = example_ids + [k[0] for k in sorted(khl8, key=lambda k: khl8[k]['name'])]
    assert len(set(cases)) == 10
    for x in included:
        rid = (x['rating_id'],)
        x['high'] = flag(rid in high)
        x['khl8'] = flag(rid in khl8)
        x['method'] = 'Числитель' if x['direct'] else 'Нормы'
        x['block_changed'] = flag(x['block_full'] != x['block_base'])
        x['score_changed'] = flag(x['score_full'] != x['score_base'])
        x['exact_changed'] = flag(x['exact_full'] != x['exact_base'])
        x['market_changed'] = flag(x['market_full'] != x['market_base'])
        x['delta_block'] = x['block_full'] - x['block_base']
        x['delta_exact'] = round(x['exact_full'] - x['exact_base'], 2)
        x['delta_room'] = round(x['room_full'] - x['room_base'], 3)
        x['delta_market'] = round(x['market_full'] - x['market_base'], 6) if None not in [x['market_full'],x['market_base']] else None
        x['room_status'] = ('Открылся' if x['opened'] else 'Обнулился' if x['closed'] else
                            'Вырос' if x['delta_room'] > 0 else 'Сократился' if x['delta_room'] < 0 else 'Без изменений')
        for k in ['risk', 'changed', 'tactic_changed', 'overall_changed', 'room_changed', 'new_conflict',
                  'sport_changed', 'canpay_changed', 'specialist_changed',
                  'canpay_base', 'canpay_full', 'canpay_fixed']:
            x[k] = flag(x[k])
        if x['skills']:
            for key, label in skills.items():
                x['skills'] = str(x['skills']).replace(key, label)
        labels(x)
    included.sort(key=lambda x: (x['changed'] != 'Да', -abs(x['delta_block']), -abs(x['delta_exact']), x['name']))
    for x in trace:
        x['method'] = players[x['rating_id'],]['method']
        labels(x)
    trace.sort(key=lambda x:(-abs(x['full_block'] - x['base_block']), x['name']))
    coverage = index(read('model/coverage'), 'source_id', 'season')
    for x in checks:
        cov = coverage[x['rating_id'], x['season']]
        x['scope'] = {'club':'Клубная база','outside_clubs':'Вне клубов','not_in_model':'Нет в модели'}[cov['scope']]
        x['eligible'] = flag(cov['eligible'])
        for k in ('eff','base_z','fixed_z','full_z'):
            x[k]=cov[k]
        x['team_change'] = flag(x['trade'])
        x['mp_difference'] = flag(x['mp_blocks'] != x['box_blocks']) if x['mp_blocks'] is not None else None
        x['in_risk'] = flag(x['risk'])
        x['applied'] = flag(x['confirmed'])
        if x.get('clubs'):
            x['clubs']=x['clubs'].replace('|', ', ')
        labels(x)
    checks.sort(key=lambda x: (x['in_risk'] != 'Да', x['mp_difference'] != 'Да', x['applied'] != 'Нет', x['season'], x['name'] or x['rating_id']))
    counts = read('impact/PairCounts')
    assert any(x['pairs'] == 113963 and x['lt2'] == 44 and x['lt25'] == 276 and x['stage'] == 'base' for x in counts)
    counts.sort(key=lambda x:(x['league'] != 'ALL', x['position'] != 'ALL', x['selection'] != 'RC7',
                              x['league'], x['position'], list(stage).index(x['stage'])))
    for x in counts:
        x['selection'] = {'current':'По новой силе', 'RC7':'Фиксированные'}.get(x['selection'], x['selection'])
    roles = read('impact/RoleChanges')
    roles.sort(key=lambda x: (-abs(x['delta']), x['name']))
    sources = []
    seen = set()
    for x in read('sources'):
        key = tuple(x.values())
        if key in seen or not any(key):
            continue
        seen.add(key)
        sources.append(x)
    assert sources
    return dict(cases=cases, players=included, trace=trace, corrections=checks,
                pair=list(map(labels, counts)), spread=list(map(labels, read('impact/Spread'))),
                roles=list(map(labels, roles)), norms=list(map(labels, read('model/norms'))), sources=sources,
                summary=read('impact/Summary'))


if __name__ == '__main__':
    data = extract()
    (DEST / 'input.json').write_text(json.dumps(data, ensure_ascii=False, allow_nan=False, separators=(',', ':')), encoding='utf-8')
    print({k:len(v) for k,v in data.items()})
