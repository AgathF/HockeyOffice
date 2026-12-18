"""Recompute a single versioned patch against frozen cohort centres, without writing the source tables."""
from build import *
from potential import adjust

def one(key,override=None):
    players=read('PlayerIdentity')
    people={p['id']:p for p in players}
    p=people[key]
    linked=[q for q in players if q['canonical_id']==p['canonical_id']]
    ids={q['id'] for q in linked}
    seasons=[r for r in read('PlayerSeasons') if r['id'] in ids]
    track=[r for r in read('PlayerTracking') if r['id'] in ids]
    games=[r for r in read('PlayerGameStats') if r['id'] in ids]
    if override:
        # Whole source row replacement only. Partial edits could leave stale rate denominators.
        r=json.loads(Path(override).read_text(encoding='utf-8-sig'))
        check_dates(r)
        if r['id']!=key or r['stage']!='RS' or r['observedLeague'] not in ('KHL','NHL','VHL'):raise ValueError('Not a historical regular season')
        valid=set('id season observedLeague stage source observed published retrieved gp goals assists shots saves seconds draws drawsWon pim blocks hits minor shifts ppGoals takeaways intercepts starts shutouts'.split())
        if set(r)-valid or r.get('gp',0)<=0 or r.get('seconds',0)<=0:raise ValueError('Unreviewed columns or exposure')
        for a,b in [('saves','shots'),('drawsWon','draws')]:
            if a in r and not 0<=r[a]<=r[b]:raise ValueError('Inconsistent events')
        sig=lambda t:(t['id'],t['season'],t['observedLeague'])
        seasons=[t for t in seasons if sig(t)!=sig(r)]+[r]
    subset,t=prep(linked,seasons,track,games)
    records,_=make_records(subset,seasons,t)
    norm={(r['league'],r['position'],r['season'],r['feature']):(r['center'],r['scale'],r['n']) for r in read('Standards')}
    p=subset[p['rating_id']]
    rr={r['season']:r for r in seasons if r['id']==p['id'] and r['observedLeague']==p['league'] and not r.get('junior')}
    h,roles,skills,scores,sg=profile(p,records[p['canonical_id']],norm)
    b=baseline(p,h['overall'],h['confidence'],rr.get(2025,{}),rr.get(2024,{}))
    h.update(id=key,rating_id=p['id'])
    return dict(header=h,roles=roles,skills=skills,evidence=scores,baseline=dict(b,id=key,rating_id=p['id']),related=sorted(ids),cohorts='frozen',
                status='review_only_recheck_peers_and_overlay')
if __name__=='__main__':
    data=one(*sys.argv[1:])
    (L/'player-patch.json').write_text(js(data),encoding='utf8')
    print(data['header'])
