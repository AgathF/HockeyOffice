"""Frozen, local NHL-Opening imports. No current-season observations enter this module."""
from pathlib import Path
import csv
import hashlib
import json
import os

from .events import box, numeric, spatial
from .official import additional

HERE=Path(__file__).resolve().parent
ROOT=Path(os.environ.get('HO_DATA_ROOT', HERE.parents[3]))
V1=ROOT/'Research-NHL-v1/research/nhl/local'
V2=ROOT/'Research-NHL-v2/research/nhl/local'
O1=V1/'NHL-Opening-v1/exports/csv'
O2=V2/'NHL-Opening-v2/exports/csv'
CUTOFF='2026-08-01'
YEAR='20262027'
CACHE=HERE/'local/snapshot'


def frozen(path):
    """Prefer a local, immutable fallback when parallel NHL builds replace files."""
    if path.is_relative_to(ROOT) and not path.is_relative_to(HERE):
        shadow=CACHE/path.relative_to(ROOT)
        if shadow.is_file():
            return shadow
    return path


def read(path):
    with frozen(path).open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f,delimiter=';'))


def digest(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def unique(rows,key):
    result={key(r):r for r in rows}
    if len(result)!=len(rows):
        raise ValueError(f'Non-unique key in {list(rows[0])}')
    return result


def season(r):
    y=int(r['season'][:4])
    if not (2021<=y<=2025 and r['season']==f'{y}{y+1}'):
        raise ValueError('Not a completed NHL season')
    return y


def season_key(r):
    return 'nhl'+r['nhl_id'],season(r)


def source_paths():
    return [O1/(n+'.csv') for n in ('InputFiles','SeasonStats','AdvancedStats','GoalieStats')]+[
        O2/(n+'.csv') for n in ('Players','Roster','Contracts','PlayerIdentities','TrackingStats',
                                 'SkillEvents','Version','SkillCoverage','V2Inputs')]+[
        V1/'box24g.csv',V2/'skills/box25.csv',V2/'skills/pbp25.csv']


def pinned():
    expected=json.loads((HERE/'hashes.json').read_text(encoding='utf-8'))
    actual={p.relative_to(ROOT).as_posix():digest(frozen(p)) for p in source_paths()}
    if expected!=actual:
        raise ValueError('NHL snapshot drift, review before changing hashes: '+
                         repr(sorted(set(actual.items())-set(expected.items()))))


def people():
    rr,cc,ii,pp=[unique(read(O2/(k+'.csv')),lambda r:r['nhl_id']) for k in
                 ('Roster','Contracts','PlayerIdentities','Players')]
    players={}
    for raw_id,p in pp.items():
        key='nhl'+raw_id
        r,c,i=rr[raw_id],cc.get(raw_id,{}),ii[raw_id]
        if p['as_of']!=CUTOFF or r['as_of']!=CUTOFF or p['last_game_date']>CUTOFF:
            raise ValueError('Roster cutoff mismatch')
        valid=c and c['status']=='reported' and r['active_contract']=='1' and r['roster_status']=='contract'
        contract_date=next((c[k] for k in ('published_at','report_date_secondary','term_published_at','signed_date')
                            if c.get(k)),None)
        if valid and (c['season']!=YEAR or c['event_date']>CUTOFF or c['signed_date']>CUTOFF or
                      (contract_date or '')>CUTOFF or c['club']!=r['organization']):
            raise ValueError('Contract cutoff or club conflict')
        # Measurements need evidence from the historical season or an earlier dated listing.
        bio=p['bio_source']
        period=bio[:9] if bio[:4].isdigit() and bio[4]=='-' and bio[5:9]<='2026' else ''
        m=p['measurement_source']
        measurement_ok=bool(period or (p['measurement_published_at'] and p['measurement_published_at']<=CUTOFF)
                            or m in ('central_measured','central_listed','championat_dob_position_name'))
        if valid and not contract_date:
            valid=False
        source=p['bio_source_url'] or p['measurement_url'] or i['source_url'] or 'NHL-Opening-v2/Players.csv'
        players[key]=dict(id=key,league='NHL',nhl_id=raw_id, person_id=p['person_id'],
            existing_id=i['existing_id'] if i['status']=='matched' else None,
            name=p['name_ru'] or p['first_name']+' '+p['last_name'], name_en=p['first_name']+' '+p['last_name'],
            position=p['position'] if p['position'] in ('D','G') else 'F',position_raw=p['position'],
            birth=p['birth_date'],height=int(p['height_cm']) if measurement_ok else None,
            weight=int(p['weight_kg']) if measurement_ok else None, hand=p['shoots_catches'],
            physical_basis=(period or m) if measurement_ok else 'undated_withheld',
            physicalSource=(p['measurement_url'] or source) if measurement_ok else None,
            club=r['organization'] if valid else None, roster_status=r['roster_status'] if valid or
                r['roster_status']!='contract' else 'unresolved', registration='review',
            contract_source=c['source_url'] if valid else None, contract_published=contract_date if valid else None,
            contract_end=c['end_season'] or None if valid else None,
            contract_cash_usd=numeric(c['cash_usd']) if valid and c['cash_usd'] else None,
            contract_aav_usd=numeric(c['aav_usd']) if valid and c['aav_usd'] else None,
            contract_cap_usd=numeric(c['cap_hit_usd']) if valid and c['cap_hit_usd'] else None,
            contract_review=c['flags'] if valid else None,source=source,
            observed=period or CUTOFF,published=p['bio_published_at'] or p['measurement_published_at'] or None,
            retrieved=p['bio_retrieved_at'] or '2026-12-18',snapshot='NHL-Opening-v2')
    if len({p['person_id'] for p in players.values()})!=len(players):
        raise ValueError('Duplicated NHL person')
    return players


def seasons(people,manifest):
    def regular(folder,name):
        return unique([r for r in read(folder/(name+'.csv')) if r['game_type']=='2'],season_key)
    base=regular(O1,'SeasonStats')
    extra=regular(O1,'AdvancedStats')
    goalies=regular(O1,'GoalieStats')
    events=regular(O2,'SkillEvents')
    if extra.keys() & goalies.keys() or base.keys() != (extra.keys()|goalies.keys()) or not events.keys()<=base.keys():
        raise ValueError('Season table mismatch')
    rename=dict(toi_seconds='seconds',faceoff_wins='drawsWon',faceoffs='draws',minor_penalties='minor',
                pp_goals='ppGoals',plus_minus='plusMinus',shots_against='shots',
                powerPlay_sa='pk_sa',powerPlay_saves='pk_saves')
    out={}
    for key,r in base.items():
        p,year=key
        keeper=people[p]['position']=='G'
        x=goalies[key] if keeper else extra[key]
        if r['league']!='NHL' or r['gp']!=x['gp']:
            raise ValueError(f'Invalid historical record {key}')
        files=list(dict.fromkeys([r['source']]+[s for s in r['extra_sources'].split('|') if s]))
        urls=[manifest[f]['source_url'] if f in manifest else
              'https://github.com/AgathF/HockeyOffice/blob/35c07dbffa9025de267ef373a40b00ef92c0f3c0/research/nhl/'+f
              for f in files]
        a=dict(id=p,season=year,observedLeague='NHL',stage='RS',clubs=r['clubs'],source='|'.join(urls),
               observed=f'{year}/{year+1} RS',published=r['published_at'] or None,retrieved=r['retrieved_at'],
               xg_source=x['xg_source'],xg_family=x['xg_family'])
        def transfer(row,fields):
            for k in fields.split():
                if row.get(k):
                    a[rename.get(k,k)]=numeric(row[k])
        transfer(r,'gp goals assists pim toi_seconds')
        if keeper:
            transfer(x,'shots_against saves shutouts starts high_danger_saves high_danger_shots_against '
                       'rebound_attempts_against rush_attempts_against xg_against gsax goals_against '
                       'evenStrength_sa evenStrength_saves powerPlay_sa powerPlay_saves shorthanded_sa shorthanded_saves')
            a['sa_balance']=a['saves']+a['goals_against']-a['shots']
            if a['saves']>a['shots'] or a['sa_balance']!=int(x['sa_balance']):
                raise ValueError('Inconsistent goalie shots')
            if a['sa_balance']:
                # Retain the discrepancy for review; do not make a synthetic save or goal.
                a['gsax_reported']=a.pop('gsax')
        else:
            transfer(r,'shots hits blocks faceoffs faceoff_wins shifts pp_goals plus_minus takeaways giveaways '
                       'primary_assists minor_penalties penalties_drawn hits_taken sh_goals pp_points')
            transfer(x,'ixg xgf_pct xga60 offensive_start_pct high_danger_chances rush_attempts rebounds_created')
        if key in events:
            ev=events[key]
            a['event_source']=ev['source_url']
            a['box_match']=int(ev['box_match'])
            transfer(ev,'so_attempts so_goals so_faced so_sa so_saves')
            if keeper:
                if a['box_match']:
                    transfer(ev,'freezes repeat_sa repeat_saves repeat_expected_saves heavy_sa heavy_saves '
                                'heavy_expected_saves tip_sa tip_saves tip_expected_saves idle_sa idle_saves idle_expected_saves')
            else:
                transfer(ev,'long_attempts long_target tip_attempts tip_target near_first_assists repeated_sog')
                if a['box_match']:
                    transfer(ev,'expected_draw_wins opponent_draw_adjustment')
        out[key]=a
    return out


def tracking(stats):
    conversions={'max_speed':('speed_kmh',1.609344,'km/h'),'max_shot':('shot_kmh',1.609344,'km/h'),
                 'distance_mi':('distance_m',1609.344,'m')}
    rows=[]
    for r in read(O2/'TrackingStats.csv'):
        if r['game_type']!='2':
            continue
        p,y=season_key(r)
        if r['event_date']>CUTOFF:
            raise ValueError('Tracking after cutoff')
        name,scale,unit=conversions.get(r['metric'],(r['metric'],1,r['unit']))
        n=stats[p,y]['gp']
        rows.append(dict(id=p,season=y,metric=name,value=round(numeric(r['value'])*scale,5),
                    unit=unit,source=r['source_url'],observed=r['event_date'] or f'{y}/{y+1} RS',
                    published=r['published_at'] or None,retrieved=r['retrieved_at'],n=n,stage='RS'))
    rows.extend(additional())
    unique(rows,lambda r:(r['id'],r['season'],r['metric']))
    return rows


def load():
    pinned()
    players=people()
    manifest=unique(read(O1/'InputFiles.csv'),lambda r:r['file'])
    by_season=seasons(players,manifest)
    rows=tracking(by_season)
    if any(r['id'] not in players for r in rows):
        raise ValueError('Unlinked NHL tracking')
    games=box(frozen(V1/'box24g.csv'),2024,manifest['box24g.csv'],players,by_season)
    games+=box(frozen(V2/'skills/box25.csv'),2025,manifest['box25.csv'],players,by_season)
    audit=spatial(frozen(V2/'skills/pbp25.csv'),by_season)
    if audit['brier']>=audit['brier_mean']:
        raise ValueError('Leave-one-goalie-out Brier score did not improve vs mean')
    opt=os.environ.get('HO_NHL_V3','auto')
    if opt!='0':
        from .opening3 import apply, DEFAULT
        folder=DEFAULT if opt=='auto' else Path(opt)
        if opt!='auto' or frozen(folder/'OpeningRosterAugust.csv').is_file():
            audit.update(apply(folder,players,by_season))
    load.audit=audit
    return list(players.values()),list(by_season.values()),rows,games
