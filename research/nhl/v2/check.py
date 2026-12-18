"""Integration checks on the August decision and the import views."""
from common import *
from PIL import Image

def audit():
    p=index('Players'); r=index('Roster'); d=index('Contracts')
    a=index('OrganizationReview'); f=index('ImportProfiles')
    e=index('OpeningPlayers'); lines=index('OpeningLines'); c=index('OpeningClubs','club')
    assert set(p)==set(r)==set(f)==set(a)==set(index('PlayerIdentities'))==set(index('Players',src=BASE/'exports/csv'))
    assert len(p)==len(index('Players','person_id'))==2328
    assert len(c)==len(index('Clubs','org_id'))==len(read('Arenas'))==32
    assert {x['club'] for x in read('Coaches') if x['status']=='active'}==set(c)
    assert len(index('CoachSkills','staff_id'))==39
    assert not set(index('OutsideCohort')).intersection(p)
    assert all(x['event_date']<=DAY for t in ('Transactions','PlayerRights','Injuries','Loans') for x in read(t))
    assert all(x['prior_game']<=DAY and x['latest_move']<=DAY for x in a.values())
    assert all(x['automatic_assignment']=='0' for x in read('OpeningProspects'))
    eligible={i for i,x in f.items() if x['profile_ready']=='1'}
    reported={i for i,x in d.items() if x['organization_status']=='reported'}
    assert reported=={i for i,x in r.items() if x['organization']}
    assert set(lines)<=set(e)==eligible<=reported
    assert all(x['currency']=='USD' and x['season']==YEAR and x['signed_date']<=DAY and
      x['event_date']<=DAY and x['published_at']<=DAY and x['start_season']<=YEAR and
      (not x['end_season'] or x['end_season']>=YEAR) for x in d.values())
    for i,x in r.items():
        org=x['organization']
        assert x['auto_import']==f[i]['auto_import']==f[i]['confirmed_registration']=='0'
        assert org==x['contract_owner']==a[i]['organization']==f[i]['organization']
        assert not org or (org==x['rights_club']==d[i]['club'] and org in c and not x['free_agent_status'] and a[i]['document'])
        if x['outside_contract']=='1':
            assert x['actual_team'] and x['availability_publication']<=DAY and not org and i not in eligible
        if x['availability_evidence']=='late_only':assert not x['actual_team'] and x['availability_publication']>DAY
        if i in eligible:
            z=e[i]
            assert z['state']=='contract' and z['availability']=='projected_only' and not x['assignment']
            assert cash(z['direct'])+cash(z['proxy'])>0 and z['position'] in ('L','C','R','D','G')
            assert sum(cash(z[k]) for k in ('direct','proxy','prior'))==(24 if z['position']=='G' else 34)
            assert cash(z['game_salary_usd'])>0 and cash(z['game_net_cap_usd'])>0
            assert p[i]['person_id']==z['person_id']
            if z['document_ready']=='1':
                assert z['measurement_ok']=='1' and z['term_review']=='0' and z['cash_usd'] and z['cap_hit_usd'] and z['aav_usd']
        if x['free_agent_status']=='RFA':assert x['rights_club'] in c and not org
        if x['free_agent_status']=='UFA':assert not x['rights_club'] and not org
    for i,x in index('PlayerRights').items():
        if x['status']=='reported':
            assert not r[i]['organization'] and r[i]['free_agent_status']==x['rights_status']
            assert x['rights_club']==r[i]['rights_club']
    for team,z in c.items():
        matches=[x for x in lines.values() if x['club']==team]
        sk=Counter(x['slot'] for x in matches)
        assert sk==Counter(LW=4,C=4,RW=4,LD=3,RD=3,G=2,BENCH=cash(z['bench'])),(team,sk)
        assert len({(x['line'],x['slot'])for x in matches})==len(matches)
        assert all(x['club']==r[x['nhl_id']]['organization'] and x['fit']!='0' for x in matches)
        assert 0<=sk['BENCH']<=3 and cash(z['reserve'])>0
        assert cash(z['organization'])==len(matches)+cash(z['reserve'])+cash(z['unavailable'])
        assert sum(cash(x['game_net_cap_usd'])for x in matches)==cash(z['lineup_net_cap_usd'])
        assert sum(cash(z[k]) for k in ('lineup_net_cap_usd','other_cap_usd','retained_usd','reserve_cap_usd','injured_cap_usd','projected_space_usd'))==cash(z['planning_limit_usd'])
    for x in read('BudgetOptions'):
        assert x['apply_automatically']=='0' and x['out_id'] in lines and x['in_id'] not in lines
        assert x['club']==e[x['out_id']]['organization']==e[x['in_id']]['organization']
        assert cash(x['space_after_usd'])==cash(c[x['club']]['projected_space_usd'])+cash(x['saving_usd'])>=0
    photos=[x for x in index('Portraits','asset_id').values() if x['file_path']]
    staff={x['staff_id'] for x in read('Coaches')+read('Staff')}
    assert len(photos)==len({x['sha256'] for x in photos})==len(list((OUTPUT/'media/webp').glob('*')))
    for x in photos:
        file=OUTPUT/x['file_path']
        assert sha(file)==x['sha256'] and (x['nhl_id'] in p or (x['staff_id'] and x['staff_id'] in staff))
        assert all(x[k] for k in ('author','source_url','license','license_url','conditions','event_date','changes'))
        assert x['event_date']<=DAY
        with Image.open(file) as im:
            assert im.format=='WEBP' and min(im.size)>0
            im.verify()
    return dict(cutoff=DAY,clubs=len(c),unique_people=len(p),contract_owners=len(reported),
      eligible=len(e),document_ready=sum(int(x['document_ready']) for x in e.values()),lineup=len(lines),
      full_twenty=sum(int(x['complete_20']) for x in c.values()),bench=len(lines)-640,images=len(photos),
      registered=0,automatic_import=False,game_launched=False)

if __name__=='__main__':print(audit())
