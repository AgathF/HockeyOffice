"""Opt-in/auto NHL-Opening-v3 adapter. Only audited inputs, never its ratings or projections."""
from . import ROOT, CUTOFF, YEAR, unique, read, digest, frozen, season_key, numeric

DEFAULT=ROOT/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/exports/csv'
PIN='06c871b786b65c8ac5dadfc105bc81d32d4f920e'
TABLES={
    'OpeningRosterAugust':'065336b8f9fc53a7ae5d75e63d91753639045252cad1ab433569e7a4e95a5562',
    'AugustTermReviews':'303728d24384398c1923434db98994312c420e4f0776fdd36b31ef01ce738431',
    'SkaterFiveOnFive':'481b25edc2a355573ea2548480e1ed432ce45bc238b51ac17e082f9517590a4e',
    'HistoricalStatistics':'d6f686eb43e81b23eaef6736e6ca085eb30d73d8bb1ebbec39ab9347f260d357',
}


def apply(folder,players,seasons):
    def checked(name):
        f=folder/(name+'.csv')
        if digest(frozen(f))!=TABLES[name]:
            raise ValueError(f'Unreviewed NHL-Opening-v3 snapshot: {name}. Set HO_NHL_V3=0 for v2 only.')
        rows=read(f)
        if any(r['as_of']!=CUTOFF for r in rows):
            raise ValueError('NHL-Opening-v3 date mismatch')
        return rows
    clubs=unique(checked('OpeningRosterAugust'),lambda r:'nhl'+r['nhl_id'])
    deals=unique(checked('AugustTermReviews'),lambda r:'nhl'+r['nhl_id'])
    new=0
    terms=0
    for key,r in clubs.items():
        p=players[key]
        if r['person_id']!=p['person_id'] or r['birth_date']!=p['birth']:
            raise ValueError(f'Identity conflict for {key}')
        if r['state']!='contract':
            continue
        if max(r['last_move_date'],r['organization_published_at'],r['signed_date'])>CUTOFF:
            raise ValueError('After-cutoff club evidence')
        if p.get('club') and p['club']!=r['club']:
            raise ValueError(f'Organization conflict for {key}')
        if not p.get('club') and r['organization_published_at'] and r['organization_url']:
            p.update(club=r['club'],contract_source=r['organization_url'],
                     contract_published=r['organization_published_at'],roster_status='contract',
                     contract_end=r['end_season'] or None)
            new+=1
        p['organization_snapshot']='NHL-Opening-v3/OpeningRosterAugust'
        d=deals.get(key)
        if d and d['usable']=='1' and p['club']:
            if not (d['club']==p['club'] and d['season']==YEAR and d['person_id']==p['person_id']
                    and d['source_url'] and d['signed_date'] and d['event_date']
                    and max(d['signed_date'],d['event_date'],d['published_at'])<=CUTOFF):
                raise ValueError('Unverified v3 schedule')
            # Only fill documented gaps; no projected replacements or future-looking term assumptions.
            if d['review_flags']:
                continue
            for src,dst in [('cap_hit_usd','contract_cap_usd'),('aav_usd','contract_aav_usd'),
                            ('cash_usd','contract_cash_usd'),('end_season','contract_end')]:
                if p.get(dst) is None and d.get(src):
                    p[dst]=d[src] if src=='end_season' else numeric(d[src])
                    p['schedule_source']=d['source_url']
                    p['schedule_observed']=d['event_date']
                    terms+=1
    even=unique(checked('SkaterFiveOnFive'),season_key)
    for k,r in even.items():
        a=seasons[k]
        if not (r['game_type']=='2' and r['league']=='NHL' and r['situation']=='5v5'
                and r['unit']=='fraction' and int(r['gp'])==a['gp'] and 0<int(r['toi_seconds'])<=a['seconds']):
            raise ValueError(f'Incompatible 5v5 split {k}')
        for field in ('cf_pct','xgf_pct','ozs_pct'):
            x=float(r[field])
            if not 0<=x<=1:
                raise ValueError('5v5 share out of bounds')
            a[field+'5v5']=x
        a.update(seconds5v5=int(r['toi_seconds']),fiveSource=r['source_url'],fiveFamily=r['xg_family'],
                 fivePublished=r['published_at'] or None,fiveRetrieved=r['retrieved_at'])
    split=unique([r for r in checked('HistoricalStatistics') if r['game_type']=='2' and r['league']=='NHL'],season_key)
    if split.keys()!=seasons.keys():
        raise ValueError('v3 NHL regular-season population drift')
    extra=0
    for k,r in split.items():
        a=seasons[k]
        if int(r['gp'])!=a['gp']:
            raise ValueError('NHL regular-season exposure mismatch')
        if r['provider_sog_diff']!='0':
            continue
        for field in ('md_sa','md_saves','ld_sa','ld_saves','scoring_chances'):
            if r.get(field):
                a[field]=numeric(r[field])
                a['splitSource']=r['xg_url']
                a['splitPublished']=r['xg_published_at'] or None
        if 'splitSource' in a:
            extra+=1
    return dict(v3_organizations_added=new,v3_5v5=len(even),v3_splits=extra,v3_term_fields=terms)
