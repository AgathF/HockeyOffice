"""Only external evidence predating the opening snapshot. Never used to train ratings."""
from collections import defaultdict, Counter
from datetime import date
import os
from pathlib import Path
import hashlib
from inputs4 import L, ROOT, Q, people, load, csvout, old

PAY=Path(os.environ.get('HO_CONTRACT_AUDIT',L/'contracts'))
NHL=Path(os.environ.get('HO_NHL_TABLES',L/'NHL'))
SRC=L/'price4input'
DATE='2026-08-01'
BASIS={'KHL':950000000,'NHL':104000000}
BALLOTS={
    'KHLG':('2026-05-29','https://www.sports.ru/hockey/1117225997-serebryakov-nabral.html'),
    'KHLM':('2026-05-29','https://www.championat.com/hockey/news-6486926-sharipzyanov-operedil-enasa-na-dva-balla-v-golosovanii-za-zolotuyu-klyushku.html'),
    'PHWA':('2026-06-12','https://www.nhl.com/news/topic/nhl-awards/2025-26-nhl-all-star-teams-announced'),
    'VHL':('2026-06-08','https://www.vhlru.ru/lenta/603984/')}
NHLPO='https://github.com/justinjjlee/NHL-Analytics/blob/284cd9b7beace4c5a2a9ad4c6231d06f4bac2fad/latest/box/2025_box_player.csv'

def pre(s):
    return bool(s and date.fromisoformat(s)<date.fromisoformat(DATE))

def age(birth,at):
    if not birth or len(birth)!=10 or not at:return None
    d,b=date.fromisoformat(at),date.fromisoformat(birth)
    return d.year-b.year-int((d.month,d.day)<(b.month,b.day))

def integer(s):
    return int(s) if s else None

def nhl(name):
    return load(NHL/(name+'.csv'),';')

def unique(rows,k):
    out={}
    for x in rows:
        assert x[k] not in out
        out[x[k]]=x
    return out

def russian():
    contracts=unique(load(PAY/'contracts.csv'),'player_id')
    sums=unique(load(PAY/'salaries.csv'),'player_id')
    candidates=unique(load(PAY/'dated-candidates.csv'),'player_id')
    links=defaultdict(list)
    for x in load(PAY/'id-map.csv'):
        if x['reason'] in ('khlId','aliasOf'):links[x['player_id']].append(x['source_id'])
    other=unique(load(SRC/'khl.tsv.prices','\t'),'id')
    out={}
    for i,p in people.items():
        league=p['league']
        if league=='NHL':continue
        s,c=sums[i],contracts.get(i,{})
        assert s['league']==league and s['as_of']==DATE and s['season']=='2026/27' and s['currency']=='RUB'
        if c: assert c['league']==league and c['as_of']==DATE and c['season']=='2026/27' and s['name']==c['name']
        timely=s['dated_before_start']=='True' and pre(s['base_published_on']) and (not s['ad_rub'] or pre(s['ad_published_on']))
        term=pre(c.get('published_on')) and c['confidence']=='official' and c['verified_end']
        ok=timely and term and s['confidence'] in ('medium','high') and s['status']=='published' and s['evidence_timing']=='dated' and i not in Q
        assert bool(ok)==(i in candidates),(i,s)
        a=dict(status='media' if ok else 'estimate' if timely and s['status']=='estimated' else 'excluded',
               reason='accepted_press' if ok else 'missing' if not s['base_rub'] else 'undated_or_post_cutoff' if not timely else 'contract_or_reliability',
               date_claim=s['base_published_on'] if timely else None,source=s['base_source'] if timely else None,
               contract_date=c['published_on'] if pre(c.get('published_on')) else None,
               contract_url=c['source'] if pre(c.get('published_on')) else None,club=c['club'] if term else None,
               end_year=integer(c['verified_end']) if term else None,
               kind=c['verified_kind'] if term else None,quality=s['confidence'] if timely else None,
               value=integer(s['base_rub']) if ok else None,ad_rub=integer(s['ad_rub']) if ok else None,
               press_estimate_rub=integer(s['base_rub']) if timely and s['status']=='estimated' else None,
               confirmed=0,alias_links='|'.join(links[i]),cutoff_flag=int(timely))
        if i in other:
            x=other[i]
            assert not ok and i not in Q and pre(x['date_claim']) and pre(x['contract_date'])
            assert p['birth'][:4]==x['birth_year'] and s['league']=='KHL'
            a.update(status='media',reason='new_dated_report',date_claim=x['date_claim'],
                     source=x['source'],contract_url=x['contract_url'],contract_date=x['contract_date'],
                     club=x['club'],end_year=int(x['end_year']),quality='medium',value=int(x['base_rub']),cutoff_flag=1)
        if a['value']:
            assert pre(a['date_claim']) and pre(a['contract_date']) and a['end_year']>=2027
            a['age_at_announcement']=age(p['birth'],a['contract_date'])
        out[i]=a
    return out

def american():
    # The five sets have different coverage. Never use a value from the simulation ledger.
    byid=lambda name:unique((r for r in nhl(name) if r['season']=='20262027'),'nhl_id')
    c,y,e,o=map(byid,['Contracts','ContractYears','SalaryEstimates','ContractObligations'])
    direct=unique(load(SRC/'club.tsv','\t'),'nhl_id')
    audit=defaultdict(list)
    for x in nhl('ContractAudit'):
        if x['season']=='20262027':audit[x['nhl_id']].append(x)
    injuries={x['nhl_id'] for x in nhl('Injuries') if pre(x['published_at']) and pre(x['event_date'])}
    assert set(c)==set(y)==set(e) and set(c)<=set(o) and set(direct)<=set(o)
    out={}
    for i,p in people.items():
        if p['league']!='NHL': continue
        j=p['nhl_id']
        assert i=='nhl'+j
        if j not in o:
            out[i]=dict(status='excluded',reason='no_opening_obligation',confirmed=0)
            continue
        a,b,d=o[j],c.get(j,{}),y.get(j,{})
        assert a['as_of']==DATE and a['person_id'] in ('nhl:'+j,p['rating_id'],p.get('existing_id'))
        club=direct.get(j)
        amount=integer(club['cap_hit_usd'] if club else a['cap_hit_usd'])
        stamp=club['published'] if club else a['cap_published_at']
        url=club['url'] if club else a['cap_source_url']
        same=lambda k:all(not row.get(k) or integer(row[k])==amount for row in (a,b,d))
        cross=not a['cap_conflict'] and not a['crosscheck_hold'] and b.get('financial_status')!='disputed' and same('cap_hit_usd')
        term=a['start_season'] and a['end_season'] and a['start_season']<='20262027'<=a['end_season']
        known=pre(stamp) and url and amount and (club or a['cap_method'] in ('phr_checked','individual_report'))
        review=bool(a['medical_source_url'] and pre(a['medical_published_at'])) or j in injuries
        reason=next((msg for fail,msg in [
            (not b or not term,'term_review'),(a['contract_type']=='ELC','entry_level'),
            (review,'medical'),(a['retaining_club'],'retained'),
            (not cross,'conflict'),(not known,'no_dated_cap_report'),
            (not club and a['confidence']=='low','low_confidence'),
            (not club and a['cap_source_url']!=b.get('cap_source_url'),'source_mismatch'),
            (not club and a['cap_published_at']!=b.get('cap_published_at'),'date_mismatch')
        ]if fail), 'accepted_club' if club else 'accepted_press')
        ok=reason.startswith('accepted')
        sign=a['signed_date'] if pre(a['signed_date']) else None
        out[i]=dict(status=('club' if club else 'media') if ok else 'excluded',reason=reason,
                    date_claim=stamp if pre(stamp) else None,source=url if pre(stamp) else None,
                    contract_date=sign,contract_url=a['source_url'] if pre(a['published_at']) else None,
                    club=a['club'],end_year=int(a['end_season'][-4:]) if term else None,kind=a['contract_type'],
                    quality='high' if club else a['confidence'] if known else None,
                    value=amount if ok else None,confirmed=int(bool(club and ok)),cutoff_flag=int(pre(stamp)),
                    rights=b.get('expiry_status'),rights_estimate=b.get('expiry_status_estimate'),
                    age_at_signing=age(p['birth'],sign),medical_hold=int(review),one_way=a['one_way'],
                    term_audit='|'.join(sorted(set(x['resolution'] for x in audit[j] if x['field']=='span'))),
                    money_audit='|'.join(sorted(set(x['resolution'] for x in audit[j] if x['field'] in ('cap_hit_usd','aav_usd','cash_usd','base_usd')))),
                    model_available=int(j in e),same_cap_three_tables=int(bool(b and amount and b['cap_hit_usd'] and d['cap_hit_usd'] and a['cap_hit_usd'] and same('cap_hit_usd'))),
                    base_source=b.get('salary_basis'),cap_method=a['cap_method'])
    return out

def trust():
    signals={}
    records=defaultdict(list)
    for r in load(L/'PricePlayoffs.csv'):
        i=r['id']
        if people[i]['league']!=r['league']:continue
        gp=int(r['gp'])
        signals[i]=dict(playoff_gp=gp,playoff_source=r['source'])
        if r['position']!='G' and gp>=4 and r['seconds']:
            signals[i]['playoff_seconds_per_game']=round(int(r['seconds'])/gp,3)
    seasons=lambda tab,phase:{'nhl'+x['nhl_id']:x for x in nhl(tab) if x['season']=='20252026' and x['game_type']==phase}
    po,rs,gs=seasons('SeasonStats','3'),seasons('SeasonStats','2'),seasons('GoalieStats','3')
    starts=Counter()
    for x in gs.values():starts[x['clubs']]+=int(x['starts'])
    matches=defaultdict(set)
    for row in old('PlayerGameStats'):
        if row['stage']=='PO' and row['season']==2025 and row['observedLeague']=='NHL':
            matches[row['club']].add(row['game_id'])
    assert len(starts)==len(matches)==16 and all(starts[club]==len(games) for club,games in matches.items())
    for i,x in po.items():
        if i not in people:continue
        assert x['source']=='box25.csv'
        gp=int(x['gp']);signals[i]=dict(playoff_gp=gp,playoff_source=NHLPO)
        if i in gs:
            g=gs[i];n=starts[g['clubs']]
            assert n>=4
            signals[i].update(playoff_starts=int(g['starts']),team_playoff_games=n,
                              playoff_start_share=round(int(g['starts'])/n,6))
        elif gp>=4 and x['toi_seconds']:
            signals[i]['playoff_seconds_per_game']=round(int(x['toi_seconds'])/gp,3)
    for x in load(os.environ['HO_SEASON_EVENTS']):
        if x['feed'] in ('K25','S25') and x['source_season']=='2025/26':
            records[x['player_id']].append((x['league'],x['team'],x['role']))
    for x in load(SRC/'votes.tsv','\t'):
        i=x['id'];p=people[i]
        if x['series']=='PHWA':
            assert x['team'] in rs[i]['clubs'].split('|')
            assert p['position']=={'DEFENSE':'D','GOALTENDER':'G'}.get(x['category'],'F')
        else:assert (p['league'],x['team'],p['position']) in records[i]
        a=signals.setdefault(i,{})
        pts=integer(x['points'])
        if a.get('votes',-1)>=(pts or 0):continue
        published,url=BALLOTS[x['series']]
        a.update(series=x['series'],nomination=x['category'],votes=pts,votes_club=x['team'],
                 votes_published=published,votes_url=url)
    return signals

def build():
    pay={**russian(),**american()}
    signals=trust()
    assert set(pay)==set(people)
    season={x['id']:x for x in old('PlayerSeasons') if x['season']==2025 and x['stage']=='RS' and people[x['id']]['league']==x['observedLeague']}
    out=[]
    for i,p in people.items():
        s=season.get(i,{})
        gp=s.get('gp')
        league=p['league'];amount=pay[i].get('value')
        fold=int(hashlib.sha256(p['rating_id'].encode()).hexdigest(),16)%3
        a=dict(id=i,rating_id=p['rating_id'],league=league,position=p['position'],name=p['name'],age=age(p.get('birth'),DATE),
               role=p.get('position_raw'),group='holdout' if not fold else 'audit',regular_gp=gp,
               rs_seconds_per_game=round(s['seconds']/gp,3)if gp and s.get('seconds') else None,
               draws_per_game=round(s['draws']/gp,4) if gp and s.get('draws') is not None and p['position']=='F' else None,
               snapshot=DATE,currency='USD' if league=='NHL' else 'RUB',metric='cap_hit' if league=='NHL' else 'base',
               amount_pct_limit=round(100*amount/BASIS[league],4)if amount and league in BASIS else None,
               **pay[i],**signals.get(i,{}))
        if amount: assert a['cutoff_flag']==1 and pre(a['date_claim']) and a['source']
        out.append(a)
    csvout('PriceEvidence',out,list(dict.fromkeys(k for r in out for k in r)))
    print('Money:',Counter((a['league'],a['status']) for a in out))
    print('Exclusions:',Counter((a['league'],a['reason']) for a in out))
    print('Signals:',Counter(a['league'] for a in out if a.get('series') or a.get('playoff_seconds_per_game') or a.get('playoff_start_share') is not None))

if __name__=='__main__':build()
