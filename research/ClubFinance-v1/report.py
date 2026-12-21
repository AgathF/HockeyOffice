"""Build one offline report. Every external link is a reference, never a dependency."""
from pathlib import Path
import json, os
os.chdir(Path(__file__).resolve().parent)
def get(k):
    return json.loads(Path('local',k+'.json').read_text(encoding='utf8'))
def pick(r,names):
    return {k:r.get(k) for k in names.split()}
P={r['club_id']:pick(r,'name league grade reason crowd core opening_reserve emergency_limit cap_limit hist_points capacity') for r in get('financial_parameters')}
for r in get('coverage'):
    P[r['club_id']].update(pick(r,'observations dated_pre estimates'))
for r in get('thresholds'):
    P[r['club_id']].update(pick(r,'core_break_even minimum_reserve'))
for p in P.values():
    p.update(cases={},facts=[],rc=[])
for r in get('scenarios'):
    p=P[r['club_id']]
    p['cases'][r['scenario']]=dict(**pick(r,'caption net attendance revenue outflow peak_arrears emergency cap_check closing_cash trust operating_before_backing'),months=[])
for r in get('monthly'):
    P[r['club_id']]['cases'][r['scenario']]['months'].append([round(r[k],4) for k in 'cash arrears inflows wages_due operating_other capex_debt emergency'.split()])
for r in get('comparison'):
    P[r['club_id']]['rc'].append(pick(r,'mode years missed late_end rc9_net'))
S={r['source_id']:[r['title'],r['url'],r['published']] for r in get('sources')}
for r in sorted(get('financial_history'),key=lambda a:(a['eligible'],a['published'] or '',a['season']),reverse=True):
    P[r['club_id']]['facts'].append([r[k] for k in 'season metric value amount currency unit source_id status eligible notes'.split()])
raw=json.dumps([P,S],ensure_ascii=False,allow_nan=False,separators=(',',':')).replace('<','\\u003c')
template=Path('report.html').read_text(encoding='utf8')
assert template.count('/*DATA*/')==1
Path('outputs/clubfinance-v1/ClubFinance-v1.html').write_text(template.replace('/*DATA*/',raw),encoding='utf8')
