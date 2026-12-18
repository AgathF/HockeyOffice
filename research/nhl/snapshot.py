"""Assemble the historical identity graph. Only dated evidence can set organizational ties."""
from collections import Counter, defaultdict
from datetime import date
from statistics import mean
from hockey import ROOT, LOCAL, YEARS, CUTOFF, code, newplayer, norm, read, num, rows, jsonlines
from identity import link

def data(path):
    return read(ROOT/path)

def byid(items):
    index={r['nhl_id']:r for r in items}
    if '' in index or len(index)!=len(items):raise ValueError("ambiguous person index")
    return index

def snapshot(people,stats):
    drafts=data('draft/archive.csv')+data('draft/picks.csv')
    deals=byid(data('contracts/deals.csv'))
    loans=byid(data('identity/loans.csv'))
    market=byid(data('identity/market.csv'))
    signed=byid(data('draft/signings.csv'))
    injuries=byid(data('facts/availability.csv'))
    pictures={}
    for y in YEARS:
        path=f"{y}-{y+1}_skater_bios.csv"
        for r in rows(path):
            if r['PlayerID'] and r['Headshot'] and '/'+str(code(y))+'/' in r['Headshot'] and r['Headshot'].endswith('/'+r['PlayerID']+'.png'):
                pictures[r['PlayerID']]=dict(nhl_id=r['PlayerID'],season=code(y),source_url=r['Headshot'],
                                      source=path,rights='reference_only',redistribute=0,downloaded=0)
    notes=[]
    def enrich(r,path,category):
        i=r["nhl_id"]
        if not i or not i.isdigit():raise ValueError((path,r))
        p=people.setdefault(i,newplayer(i))
        p.setdefault('history_evidence',category)
        for k in ('first_name','last_name','position','birth_date','shoots_catches','birth_city','birth_country','height_cm','weight_kg'):
            v=r.get(k)
            if not v: continue
            if k in ('height_cm','weight_kg'):v=num(v)
            if not p.get(k):
                p[k]=v
                if k=='shoots_catches':p['hand_source']=path
            elif k in ('birth_date','shoots_catches') and v!=p[k]:
                notes.append(dict(nhl_id=i,field=k,retained=p[k],alternate=v,comparison=path))
            elif k=='position' and v!=p[k]:
                if p[k]=='F' and v in ('C','L','R'):p[k]=v
                elif v in ('C','L','R') and p[k] in ('C','L','R'):p['alternate_position_observed']=v
                elif v!='F':notes.append(dict(nhl_id=i,field=k,retained=p[k],alternate=v,comparison=path))
        if not p.get('bio_source') and r.get('birth_date'):p['bio_source']=path
        return p
    for r in drafts:
        src='draft/picks.csv' if int(r['year'])==2026 else 'draft/archive.csv'
        p=enrich(r,src,'draft')
        p.update(draft_year=int(r['year']),draft_round=int(r['round']),draft_pick=int(r['overall']),draft_club=r['club'])
    for r in data("identity/crosswalk.csv"):
        enrich(r,'identity/crosswalk.csv','legacy')
    for r in loans.values():
        p=people[r['nhl_id']]
        p.update(draft_year=int(r['draft_year']),draft_round=int(r['draft_round']),draft_pick=int(r['draft_pick']),draft_club=r['club'])
    for i,x in deals.items():
        first,_,last=x['player_name'].partition(' ')
        p=enrich(dict(nhl_id=i,first_name=first,last_name=last),'contracts/deals.csv','contract_evidence')
        if norm(p['last_name'].split()[-1])!=norm(last.split()[-1]):
            notes.append(dict(nhl_id=i,field='contract_name',retained=p['last_name'],alternate=last,comparison='contracts/deals.csv'))
    for src in ('staff/reserve.csv','model/reserve.csv'):
        if (ROOT/src).exists():
            for r in data(src):
                if r['nhl_id'] in people or r['nhl_id']=='8483684':enrich(r,src,'reserve')
    if '8483684' not in people:
        enrich(dict(nhl_id='8483684',first_name='Tyson',last_name='Jugnauth',position='D'),'facts/ahl.csv','reserve')
    for row in data('facts/legacy_hands.csv'):
        p=people[row['nhl_id']]
        if not p['shoots_catches']:
            p.update(shoots_catches=row['shoots_catches'],hand_source='facts/legacy_hands.csv')
        elif row['shoots_catches']!=p['shoots_catches']:
            notes.append(dict(nhl_id=p['nhl_id'],field='hand',retained=p['shoots_catches'],alternate=row['shoots_catches'],comparison='facts/legacy_hands.csv'))
    for row in data('facts/booth.csv'):
        p=enrich(row,'facts/booth.csv','reserve')
        p.update(ahl_id=row['ahl_id'],measurement_source='facts/booth.csv')
    for r in rows('bios.csv'):
        i=r['playerId']
        if i not in people:continue
        p=people[i]
        if not p['birth_date'] and r['birthDate']:p.update(birth_date=r['birthDate'],bio_source='bios.csv')
        if not r['birthDate'] or p['birth_date']!=r['birthDate']:continue
        if not p['nationality_reported'] and r['nationalityCode']:
            p.update(nationality_reported=r['nationalityCode'],nationality_source='bios.csv')
        if not p['draft_pick'] and num(r['draftOverall']) and num(r['draftYear']) and num(r['draftYear'])<=2026:
            p.update(draft_year=num(r['draftYear']),draft_round=num(r['draftRound']),draft_pick=num(r['draftOverall']),draft_source='bios.csv')
    measurement_file=LOCAL/'draft_measurements.csv'
    if measurement_file.exists():
        for r in read(measurement_file):
            if not (r['published_at'] and r['published_at']<=CUTOFF):continue
            p=people[r['nhl_id']]
            if p.get('height_cm') or p.get('weight_kg'):continue
            if r['height_cm'] and r['weight_kg']:
                p.update(height_cm=num(r['height_cm']),weight_kg=num(r['weight_kg']),measurement_source='draft_measurements.csv',measurement_url=r['source_url'],measurement_credit='Mark Scheig / The Hockey Writers',measurement_published_at=r['published_at'])
    for row in data('facts/goalie_draft.csv'):
        p=people[row['nhl_id']]
        p.update(draft_year=int(row['draft_year']),draft_round=int(row['draft_round']),
                 draft_pick=int(row['draft_pick']),draft_club=row['draft_club'],draft_source=row['source_url'])
    if (LOCAL/'legacy_measurements.csv').exists():
        for r in read(LOCAL/'legacy_measurements.csv'):
            p=people[r['nhl_id']]
            if not p.get('height_cm') and not p.get('weight_kg') and r.get('height_cm') and r.get('weight_kg'):
                p.update(height_cm=num(r['height_cm']),weight_kg=num(r['weight_kg']),measurement_source='legacy_measurements.csv',measurement_url=r['source_url'])
    for row in data('staff/reserve.csv'):
        if row.get('ahl_id') and row['nhl_id'] in people:
            people[row['nhl_id']]['ahl_id']=row['ahl_id']
    for i,p in people.items():
        if p.get('birth_date'):
            d=date.fromisoformat(p['birth_date'])
            p['age']=2026-d.year-((d.month,d.day)>(8,1))
        if not p['first_name'] or not p['last_name']:raise ValueError(p)
    # A name alone is not evidence sufficient to merge two people.
    bridges=byid(link.build(list(people.values())))
    for rule in data('facts/distinct.csv'):
        i=rule['nhl_id']
        assert people[i]['birth_date']==rule['birth_date']!=rule['candidate_birth_date']
        b=bridges[i]
        if b['status']=='review' and b['candidate_ids']==rule['candidate_id']:
            b.update(status='unlinked',match_reason='different_birth_dates',source_url=rule['source_url'])
    discrepancies={x['nhl_id'] for x in notes if x['field'] in ('birth_date','contract_name','position')}
    observed=defaultdict(set)
    for i,p in people.items():
        if p['birth_date']:observed[norm(p['last_name']),p['birth_date'],norm(p['first_name'])[:1]].add(i)
    for keys in observed.values():
        if len(keys)>1:
            discrepancies.update(keys)
            for i in keys:notes.append(dict(nhl_id=i,field='duplicate_candidate',alternate='|'.join(sorted(keys-{i})),comparison='surname/birthday/initial'))
    rights=byid(data('contracts/rights.csv'))
    roles=[]
    for i,p in sorted(people.items()):
        x=bridges[i]
        nominee=deals.get(i,{})
        elc=signed.get(i,{})
        assignment=loans.get(i,{})
        team=nominee.get('club') if nominee.get('status')=='reported' else None
        status=nominee.get('status','unknown')
        evidence='contracts/deals.csv' if nominee else None
        if elc:
            if nominee and elc['club']!=nominee['club']:raise ValueError(('ELC organization',i))
            team=elc['club']
            status='signed_ELC'
            evidence='draft/signings.csv'
        if assignment:
            if team and team!=assignment['club']:raise ValueError(('loan organization',i))
            team=assignment['club']
            status='reported'
            evidence='identity/loans.csv'
        right=rights.get(i,{})
        if right.get('status')=='reported':
            if team:raise ValueError(('rights and contracts conflict',i))
            status=right['rights_status']
            evidence='contracts/rights.csv'
        if i in market:
            if team:raise ValueError(('FA conflict',i))
            status='UFA'
            evidence='identity/market.csv'
        hold=x['status']=='review' or i in discrepancies
        if hold:team=None
        p.update(person_id=x['existing_id'] or ('nhl:'+i),name_ru=x['name_ru'],name_method=x['name_method'],
                 identity_status='review' if hold else x['status'],confidence='review' if hold else
                 ('high' if p['birth_date'] and p['position'] and p['history_evidence']=='played' else 'medium' if p['birth_date'] else 'low'))
        roles.append(dict(nhl_id=i,as_of=CUTOFF,organization=team,contract_status=status,
                   evidence=evidence,rights_club=right.get('rights_club') if right.get('status')=='reported' else None,assignment=assignment.get('placement'),actual_team=assignment.get('team') or None,
                   availability='recovery_report' if i in injuries else None,
                   draft_indicates_rights=0,review_required=int(hold or not team or bool(nominee.get('flags'))),
                   auto_import=0))
    if len(set(p['person_id'] for p in people.values()))!=len(people):raise ValueError('duplicate internal key')
    return list(people.values()),list(bridges.values()),roles,notes,list(pictures.values())

def club_model(clubs,players,roles,parts):
    org=defaultdict(list)
    people=byid(players)
    for x in roles:
        if x['organization']:org[x['organization']].append(people[x['nhl_id']])
    outcomes=data('clubs/results.csv')
    result=[]
    for c in clubs:
        club=c['club']
        previous=list({v['nhl_id']:v for v in parts if v['season']==20252026 and v['game_type']==2 and v['club']==club}.values())
        last=sorted((x for x in outcomes if x['club']==club),key=lambda x:x['season'])
        # 0..100 scale uses points percentage and playoff progress, no league simulation.
        weights=[.20,.30,.50][-len(last):]
        points=sum(w*int(x['points'])/(2*int(x['gp'])) for w,x in zip(weights,last))/sum(weights)
        series=sum(w*int(x['playoff_series_won'])/4 for w,x in zip(weights,last))/sum(weights)
        index=round(80*points+20*series,2)
        age=[x['age'] for x in org[club] if x.get('age')]
        prev_age=[people[x['nhl_id']]['age'] for x in previous if people[x['nhl_id']].get('age')]
        plan='contend' if index>=55 else 'compete' if index>=47 else 'retool' if index>=40 else 'rebuild'
        result.append(dict(club=club,as_of=CUTOFF,played_last_season=len(previous),mean_age_last_cohort=round(mean(prev_age),2),
             reported_org=len(org[club]),age_sample=len(age),mean_age_reported_org=round(mean(age),2) if age else None,
             goalies=sum(p['position']=='G' for p in org[club]),defense=sum(p['position']=='D' for p in org[club]),
             forwards=sum(p['position'] in ('F','C','L','R') for p in org[club]),seasons=len(last),
             competitive_index=index,strategy=plan,method='points_playoffs_v1',confidence='low'))
    return result
