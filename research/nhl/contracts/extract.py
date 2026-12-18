"""Reproduce the dated source checkpoint from ehlersio/nhl-contracts (CC0 data, MIT parser).
The optional parser is read only from a reviewed local copy at CACHE. No online requests.
"""
import csv
import json
import re
import sys
import types
from pathlib import Path
from collections import Counter
ROOT = Path(__file__).resolve().parent
CACHE = ROOT/'cache'
PIN = 'ee5288f26bf7a31abd9cfcf735024344400383f4'
CUTOFF = '2026-08-01'
SEASON = '2026-27'
sys.path.insert(0,str(CACHE))
offline=types.ModuleType('llm_fallback')
offline.season_rows={}
offline.extract=lambda story: []
sys.modules['nhl_contracts.normalize.llm_fallback']=offline
from nhl_contracts.normalize import contracts, merge, contributed, puckpedia, identity, text
from nhl_contracts.store import Story
from nhl_contracts.config import STATIC_TEAMS
RAW = CACHE/'data'/'raw'
def rows(alias, filename):
    paths = [RAW/(filename+'.jsonl')] if RAW.exists() else sorted(CACHE.glob(alias+'-*.jsonl'),key=lambda p:int(p.stem.split('-')[1]))
    assert paths, alias
    for p in paths:
        with p.open(encoding='utf-8-sig') as file:
            for line in file:
                if line.strip():
                    yield json.loads(line)

def ok(date):
    return date and '1900-01-01'<=date[:10]<=CUTOFF

def wire():
    return [r for r in rows('espn','espn_transactions') if ok(r['date']) and re.search(r'sign|agree|traded|acquired|contract|waivers|qualifying|rights|arbitration|extend|extension|buyout|retire',r['description'],re.I)]

def news():
    for r in rows('forge','forge_stories'):
        if not ok(r['content_date']) or r['content_date']<'2018':
            continue
        if r.get('last_updated') and not ok(r['last_updated']):
            continue
        story = Story.from_json(r)
        if len(story.body)<30000 and re.search(r'sign|extend|extension|contract|agree|arbitration|deal|terms|qualifying', ' '.join((story.headline,story.title,story.summary,story.body[:350])), re.I):
            yield story

def run():
    season_rows = [r for r in rows('seasons','player_seasons') if '2016'<=r['season']<'2026']
    # Lookup identifiers only. No present club, roster classification or 2026/27 games.
    people = identity.PlayerIndex({r['player_id']:(r['full_name'],None) for r in rows('players','players')},season_rows,SEASON)
    espn = wire()
    articles = list(news())
    posts = [r for r in rows('bluesky','bsky_posts') if ok(r['created_at']) and re.search(r'sign|extend|extension|deal|agree|yr |salary|contract|year',r['text'],re.I)]
    print('raw',len(articles),len(espn),len(posts))
    claims, sources, _, seasons = contracts.normalize_all(articles, espn, {**STATIC_TEAMS,68:'UTA'})
    bc, bs, clauses, _ = puckpedia.normalize_posts(posts)
    claims.extend(bc)
    seasons.extend(bs)
    path=CACHE/'data'/'contributed'/'claims.csv' if RAW.exists() else CACHE/'claims.csv'
    supplements,_ = contributed.contributed_rows(path,claims)
    claims.extend(supplements)
    claims = [c for c in claims if ok(c.signed_at) and ok(c.published_at)]
    claims = list({c.claim_id:c for c in claims}.values())
    by_id = {c.claim_id:c for c in claims}
    seasons = [s for s in seasons if s.claim_id in by_id]
    clauses = [s for s in clauses if s.claim_id in by_id]
    direct = {c.claim_id for c in claims if c.player_id}
    merge.assign_player_ids(claims,people)
    deals,keymap = merge.merge_contracts(claims)
    years = merge.merge_seasons(seasons,keymap)
    conditions = merge.merge_clauses(clauses,keymap)
    print('all', len(claims), len(deals), len(years), len(conditions))
    relevant = [d for d in deals if (d['start_season'] or 'X')<=SEASON<=(d['end_season'] or '') and d['contract_type']!='PTO']
    print('26/27', len(relevant), len({d['player_id'] for d in relevant}), Counter(d['team'] for d in relevant))
    print(Counter(d['tiers'] for d in relevant), Counter(d['conflicts'] for d in relevant))
    for d in deals:
        src=[by_id[k] for k in d['claim_ids'].split(';')]
        d['direct'] = any(c.claim_id in direct and c.player_id==d['player_id'] for c in src)
        d['source_urls'] = [c.source_url for c in src]
        d['dates'] = [c.published_at[:10] for c in src]
        d['positions'] = [c.position for c in src if c.position]
        d['cap_reported'] = [c.cap_hit_usd for c in src if c.cap_hit_usd]
        d['names'] = [c.player_name for c in src]
    checkpoint=dict(deals=deals,years=years,conditions=conditions)
    (CACHE/'checkpoint.json').write_text(json.dumps(checkpoint,ensure_ascii=False),encoding='utf-8')
if __name__=='__main__':
    run()
