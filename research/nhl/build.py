"""Build the local G8.1 research store and typed exchange views. No game or save I/O."""
import csv, json, os, re, sqlite3, sys
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from inputs import ROOT, LOCAL, SOURCES, digest, read, write
from hockey import CUTOFF, compile_stats, rows, jsonlines, code, YEARS, norm
from snapshot import snapshot, club_model, data, byid
from clubs.check import check as clubs_check
from model.ratings import build as estimate
from model.validation import compare
from model.extras import build as context_model
from history import older,goalie_details

NAME='HockeyOffice-NHL-G8.1-v1'
OUT=LOCAL/'export'
DB=LOCAL/(NAME+'.sqlite')
BASE='3ab7ae8fe343ebad6ad515854a901b3bb8772d81'
SINGLE={'players','bridge','profiles','roster_evidence','deals','image_references','loans','free_agents','availability','keeper_evidence'}
PLAYER_TABLES=(SINGLE-{'players'})|{'stats','team_splits','skills','draft','awards','ahl_awards','elc_2026','commons','crosswalk','extended','positions','contracts_rights','contracts_transfers','contracts_years','contracts_payments','draft_archive_signings','legacy_measurements','draft_measurements','draft_prospect_trades'}
UNIQUE={'clubs':'club','arenas':'club','affiliations':'club','owners':'club','club_assessment':'club',
        'stats':'nhl_id,season,game_type','team_splits':'nhl_id,season,game_type,club,club_entry','draft':'year,overall',
        'skills':'nhl_id,skill','results':'club,season','attendance':'club,season',
        'extended':'nhl_id','positions':'nhl_id,position','dictionary':'skill','inputs':'file','club_history':'','sources':'name'}
UNIQUE.update({k:'nhl_id' for k in SINGLE})
CLUB_TABLES={'club_assessment','affiliations','arenas','owners','staff','roster_evidence','deals','availability'}
def require(condition,reason):
    if not condition:raise ValueError(reason)
def ident(name):
    if not name or '"' in name or '\0' in name:raise ValueError(name)
    return '"'+name+'"'
def typed(field,values):
    if field.endswith('_id') and field not in ('nhl_id','nhl_team_id','ahl_id'):return 'TEXT'
    if field in ('nhl_id','nhl_team_id','season','game_type','year','overall','round','skill_index','gp','toi_seconds','draft_pick','age','ahl_id') or field.endswith('_usd'):
        if all(re.fullmatch(r'-?\d+(\.0+)?',str(x)) for x in values):return 'INTEGER'
    if not values:return 'TEXT'
    if all(isinstance(x,(int,float)) for x in values):
        return 'INTEGER' if all(isinstance(x,int) for x in values) else 'REAL'
    if all(re.fullmatch(r'-?(0|[1-9]\d*)',str(x)) for x in values):return 'INTEGER'
    if all(re.fullmatch(r'-?\d+(\.\d+)?',str(x)) for x in values):return 'REAL'
    return 'TEXT'

def table(con,name,a):
    require(a,name+' is empty')
    cols=list(dict.fromkeys(k for r in a for k in r))
    for r in a:
        if r.get('event_date'):
            require(date.fromisoformat(r['event_date'][:10])<=date.fromisoformat(CUTOFF),(name,r['event_date']))
        if r.get('retrieved_at'):
            date.fromisoformat(r['retrieved_at'][:10])
    fields=[]
    pk=UNIQUE.get(name,'')
    for col in cols:
        values=[x[col] for x in a if x.get(col) not in ('',None)]
        decl=ident(col)+' '+typed(col,values)
        if col in pk.split(','): decl+=' NOT NULL'
        if col=='event_date':decl+=" CHECK(event_date <= '2026-08-01')"
        fields.append(decl)
    if pk:fields.append('PRIMARY KEY('+pk+')')
    if name in PLAYER_TABLES:fields.append('FOREIGN KEY(nhl_id) REFERENCES players(nhl_id)')
    if name in CLUB_TABLES:fields.append('FOREIGN KEY('+('organization' if name=='roster_evidence' else 'club')+') REFERENCES clubs(club)')
    if name in ('stats','team_splits'):
        fields.extend(('CHECK(season IN (20212022,20222023,20232024,20242025,20252026))','CHECK(game_type IN (2,3))','CHECK(gp>0)','CHECK(toi_seconds>=0)'))
    if name=='players':fields.extend(('UNIQUE(person_id)',"CHECK(birth_date<='2026-08-01')","CHECK(shoots_catches IN ('L','R'))"))
    if name=='skills':fields.extend(('CHECK(value BETWEEN 1 AND 99)','FOREIGN KEY(skill) REFERENCES dictionary(skill)','UNIQUE(nhl_id,skill_index)'))
    if name=='profiles':fields.append('CHECK(overall BETWEEN 1 AND 99)')
    if name=='deals':fields.extend(("CHECK(status IN ('reported','candidate'))","CHECK(currency='USD')","CHECK(start_season<=20262027 AND end_season>=20262027)"))
    con.execute('CREATE TABLE '+ident(name)+' ('+','.join(fields)+')')
    try:
        con.executemany('INSERT INTO '+ident(name)+' VALUES ('+','.join('?'*len(cols))+')',
                        ([None if r.get(k) in (None,'') else r[k] for k in cols] for r in a))
    except Exception as e:raise ValueError(name) from e

def research():
    clubs_check()
    people,stats,parts,conflicts=compile_stats()
    players,bridge,org,discrepancies,photos=snapshot(people,stats)
    goalie_details(stats)
    profiles,skills=estimate(players,stats)
    checks=compare(players,stats)
    positions,extras=context_model(players,stats,profiles,skills)
    early,early_parts=older(people)
    stats.extend(early)
    parts.extend(early_parts)
    goalie_details(early)
    drafts=data('draft/archive.csv')+data('draft/picks.csv')
    index={str(x['player_id']):x['full_name'] for x in jsonlines('index.jsonl')}
    matched=0
    for r in drafts:
        i=r['nhl_id']
        require(people[i]['person_id']==r['person_id'],('draft link',i,people[i]['person_id'],r['person_id']))
        if i in index:
            require(norm(r['last_name']) in norm(index[i]),('draft vs dictionary',i))
            matched+=1
    sources={x['file']:x for x in SOURCES}
    appearances=Counter()
    for x in parts:
        key=x['nhl_id'],x['season'],x['game_type'],x['club']
        appearances[key]+=1
        x['club_entry']=appearances[key]
    for x in stats+parts:
        x['league']='NHL'
        x['event_period']=str(x['season'])+'-'+str(x['game_type'])
        src=sources[x['source'].split('|')[0]]
        x.update(retrieved_at=src['retrieved_at'],published_at=src['published_at'])
    for p in players:
        p['as_of']=CUTOFF
        if p['bio_source'] in sources:
            ref=sources[p['bio_source']]
            p.update(bio_source_url=ref['source_url'],bio_published_at=ref['published_at'],bio_retrieved_at=ref['retrieved_at'])
    factsets={'clubs':'clubs/clubs','arenas':'clubs/arenas','affiliations':'clubs/affiliations','owners':'clubs/owners',
       'club_history':'clubs/history','results':'clubs/results','attendance':'clubs/attendance',
       'attendance_review':'clubs/attendance_review','attendance_check':'clubs/attendance_check','staff':'staff/staff',
       'coach_audit':'staff/audit','staff_honours':'staff/honours','staff_sources':'staff/legacy_sources',
       'deals':'contracts/deals','elc_2026':'draft/signings','awards':'facts/awards','ahl_awards':'facts/ahl',
       'availability':'facts/availability','arizona':'facts/ari','arizona_early':'facts/ari_archive','legacy_hands':'facts/legacy_hands','booth':'facts/booth','hand_evidence':'facts/hands','keeper_evidence':'model/keepers',
       'free_agents':'identity/market','loans':'identity/loans','crosswalk':'identity/crosswalk','aliases':'identity/aliases',
       'commons':'identity/portraits','reserve_bios':'staff/reserve','reserve_bios_2':'model/reserve','forfeited':'draft/forfeited'}
    tables=dict(clubs=data("clubs/clubs.csv"),players=players,inputs=SOURCES,sources=data('sources.csv'),dictionary=data('model/dictionary.csv'),
         positions=positions,extended=extras,bridge=bridge,roster_evidence=org,profiles=profiles,skills=skills,stats=stats,team_splits=parts,
         rate_validation=checks,draft=drafts,image_references=photos,discrepancies=conflicts+discrepancies)
    for name,file in factsets.items():tables[name]=data(file+'.csv')
    for folder in ('contracts','draft'):
        for f in sorted((ROOT/folder).glob("*.csv")):
            if folder+'/'+f.stem in factsets.values() or f.stem in ('picks','archive','links','archive_links'):continue
            tables[folder+'_'+f.stem]=read(f)
    for name in ('draft_measurements','legacy_measurements'):
        if (LOCAL/(name+'.csv')).exists():tables[name]=rows(name+'.csv')
    for row in tables.get('draft_measurements',[]):row['credit']='Mark Scheig / The Hockey Writers'
    tables['club_assessment']=club_model(tables['clubs'],players,org,parts)
    tables['metadata']=[dict(version='G8.1-v1',base_sha=BASE,cutoff=CUTOFF,start_season=20262027,
           status='research_incomplete',automatic_import=0,draft_id_name_checks=matched)]
    return tables

def verify(con):
    def one(sql):return con.execute(sql).fetchone()[0]
    def zero(sql):require(one(sql)==0,sql)
    require(one('PRAGMA integrity_check')=='ok','integrity')
    require(not con.execute('PRAGMA foreign_key_check').fetchall(),'foreign keys')
    require(one('SELECT count(*) FROM players')==one('SELECT count(*) FROM profiles')==one('SELECT count(*) FROM extended'),'profile count')
    require(one('SELECT count(*) FROM positions')==6*one('SELECT count(*) FROM players'),'slots')
    zero("SELECT count(*) FROM players WHERE birth_date is null or position is null or shoots_catches is null")
    zero("SELECT count(*) FROM players WHERE height_cm NOT BETWEEN 145 AND 220 OR weight_kg NOT BETWEEN 50 AND 160")
    require(one('SELECT count(*) FROM clubs')==32,'clubs')
    require(one("SELECT count(*) FROM staff WHERE role='head_coach'")==32,'coaches')
    require(one("SELECT count(*) FROM staff WHERE role='general_manager'")==32,'GM slots')
    require(one('SELECT count(DISTINCT club) FROM deals')==32,'contract coverage')
    require(one("SELECT count(*) FROM draft WHERE year=2026")==223,'draft 2026')
    require(one('SELECT count(*) FROM draft')==896,'draft years')
    require(one("SELECT count(*) FROM free_agents JOIN bridge USING(nhl_id) WHERE status='matched'")==8,'legacy FA')
    require(one("SELECT count(*) FROM stats WHERE nhl_id=8478402 AND game_type=2 AND season=20252026 AND points=138 AND gp=82")==1,'McDavid')
    require(one("SELECT count(*) FROM stats WHERE nhl_id=8476453 AND game_type=2 AND season=20252026 AND points=130 AND gp=76")==1,'Kucherov')
    require(one('SELECT count(*) FROM rate_validation')==11,'model validation')
    zero("SELECT count(*) FROM team_splits WHERE (season>20232024 AND club='ARI') OR (season=20232024 AND club='UTA')")
    zero("SELECT count(*) FROM players WHERE birth_date>'2026-08-01' OR last_game_date>'2026-08-01'")
    zero("SELECT count(*) FROM stats WHERE goals+assists<>points OR shots<goals OR saves>shots_against")
    zero("""SELECT count(*) FROM stats a LEFT JOIN (SELECT nhl_id,season,game_type,sum(gp) gp,sum(goals) g,
        sum(assists) a,sum(toi_seconds) toi,sum(saves) saves,sum(shots) sog FROM team_splits GROUP BY nhl_id,season,game_type) b
        USING(nhl_id,season,game_type) WHERE b.gp IS NULL OR a.gp<>b.gp OR a.goals<>b.g OR a.assists<>b.a
        OR a.toi_seconds<>b.toi OR a.saves<>b.saves OR a.shots<>b.sog""")
    zero("""SELECT count(*) FROM profiles p LEFT JOIN (SELECT nhl_id,count(*) n FROM skills GROUP BY nhl_id) a USING(nhl_id)
         WHERE n IS NULL OR n<>CASE WHEN role='G' THEN 24 ELSE 34 END""")
    zero("SELECT count(*) FROM roster_evidence WHERE auto_import OR (contract_status IN ('unknown','candidate','UFA') AND organization IS NOT NULL)")
    zero("SELECT count(*) FROM bridge JOIN roster_evidence USING(nhl_id) WHERE status='review' AND organization IS NOT NULL")
    zero("SELECT count(*) FROM deals WHERE published_at>'2026-08-01' OR cash_usd<>base_usd+signing_bonus_usd")
    zero("SELECT count(*) FROM draft d JOIN players p USING(nhl_id) WHERE d.person_id<>p.person_id OR d.birth_date<>p.birth_date")
    zero("SELECT count(*) FROM profiles WHERE regular_gp+playoff_gp=0 AND method='aggregate'")
    require(one('SELECT count(*) FROM (SELECT season,game_type FROM stats GROUP BY season,game_type)')==10,'ten stages')
    require(one('SELECT count(*) FROM (SELECT season,game_type,club FROM team_splits GROUP BY season,game_type,club)')==240,'team coverage')
    return {name:one('SELECT count(*) FROM '+ident(name)) for name, in con.execute("SELECT name FROM sqlite_master WHERE type='table' ORDER BY name")}

def main():
    if not __debug__:raise SystemExit("Run without -O (input assertions enabled)")
    tables=research()
    temp=LOCAL/(NAME+'.tmp')
    if temp.exists():temp.unlink()
    con=sqlite3.connect(temp)
    try:
        con.execute('PRAGMA foreign_keys=ON')
        with con:
            for name,a in tables.items():table(con,name,a)
            con.executescript((ROOT/'views.sql').read_text(encoding="utf-8-sig"))
            info=verify(con)
    finally:con.close()
    os.replace(temp,DB)
    OUT.mkdir(exist_ok=True)
    for name,a in tables.items():write(OUT/(name+'.csv'),a)
    with sqlite3.connect(DB) as con:
        con.row_factory=sqlite3.Row
        for name in ('club_book','player_book','pending','missing_fields'):
            write(OUT/(name+'.csv'),[dict(x) for x in con.execute('SELECT * FROM '+name)])
    (LOCAL/'counts.json').write_text(json.dumps(info,indent=2),encoding='utf8')
    print(json.dumps(info,indent=2))
    print(digest(DB),DB.name)
if __name__=='__main__':main()
