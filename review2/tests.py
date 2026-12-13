"""Public synthetic tests plus optional verification of a private offline build."""
from pathlib import Path
import tempfile, sqlite3, sys, json, zipfile
from collections import Counter
from build import MODES, SLOTS, build, read, query, digest, check, index, verify_tree, valid_stamp, eligible_roles

def entity_index(aliases):
    by_person={}
    for row in aliases:
        check(row['create_career']=='0','active duplicate')
        check(row['player_id'] not in by_person,'alias collision')
        by_person[row['player_id']]=row['person_key']
    check(sorted(Counter(by_person.values()).values())==[2]*4,'pair cardinality')
    return by_person

def proposal(aliases,records):
    """Review only. Duplicate natural keys must match exactly, else abort the whole proposal."""
    refs=entity_index(aliases)
    staged={}
    for player,table,fact,payload in records:
        check(table in ('rights','contract','stat') and fact and player in refs,'unknown alias/fact')
        key=refs[player],table,fact
        check(key not in staged or staged[key]==payload,'conflict '+table)
        staged[key]=payload
    return staged

def reject(f):
    try:f()
    except (ValueError,sqlite3.IntegrityError):return
    raise AssertionError('unsafe input accepted')

def aliases_test(aliases):
    keys=entity_index(aliases)
    facts=[(k,t,'test-event','same') for k in keys for t in ('contract','rights','stat')]
    once=proposal(aliases,facts)
    check(len(once)==12 and once==proposal(aliases,list(reversed(facts))*2),'double count')
    for t in ('contract','rights','stat'):
        reject(lambda:proposal(aliases,facts+[(next(iter(keys)),t,'test-event','changed')]))
    reject(lambda:entity_index(aliases+aliases[:1]))
    reject(lambda:entity_index(aliases[1:]))
    reject(lambda:entity_index([dict(aliases[0],create_career='1')]+aliases[1:]))
    reject(lambda:proposal(aliases,[('other','stat','x','y')]))

def synthetic():
    aliases=[dict(player_id=str(n),person_key=str(n//2),create_career='0') for n in range(8)]
    aliases_test(aliases)
    a=dict(slot='LD',kind='sheet',event='2026-02-02',published='')
    b=dict(a,event='2026-03-05')
    check(eligible_roles([a,b],'strict','D')=={'LD':[a,b]},'two dates')
    for records in [[a,a],[a,dict(b,slot='RD')],[a,dict(b,event='2026-08-01')],[a,dict(b,kind='roster')],[a,dict(b,kind='statement')],[dict(a,kind='profile')]]:
        check(not eligible_roles(records,'archive','D'),'weak flank')
    f=dict(a,slot='RW',kind='profile',event='')
    check(eligible_roles([f],'archive','F') and not eligible_roles([f],'strict','F'),'archive')
    check(not eligible_roles([dict(f,kind='reject')],'archive','F'),'namesake')
    check(not valid_stamp('2026-08-01') and valid_stamp('2026-07-31'),'midnight')
    reject(lambda:valid_stamp('2026-02-29'))
    reject(lambda:index([{'player_id':'A'},{'player_id':'A'}]))
    print('PASS cut, duplicate keys, alternate flanks, namesakes, alias conflicts and idempotence')

def check_private(pkg,run,data):
    db=sqlite3.connect((pkg/'evidence.sqlite').resolve().as_uri()+'?mode=ro',uri=True)
    db.row_factory=sqlite3.Row
    check(db.execute('pragma user_version').fetchone()[0]==2,'version')
    check(not query(db,'pragma foreign_key_check') and db.execute('pragma integrity_check').fetchone()[0]=='ok','sqlite')
    aliases=read(pkg/'aliases.csv')
    aliases_test(aliases)
    check(len({r['official_id'] for r in read(pkg/'pairs.csv')})==4,'external keys')
    check(not query(db,'select * from proposed_alias a join identity i using(player_id) join proposed_people p using(person_key) where p.official_id!=i.official_id or i.case_id!=a.person_key or i.other_id=a.player_id'),'pair map')
    check(not query(db,'select * from proposed_alias join trial_positions using(player_id)'),'quarantine')
    check(not query(db,"select * from role_delta join sources using(mode,source_id) where mode='strict' and (precision!='day' or observed_on is null or observed_on>='2026-08-01')"),'time leak')
    check(not query(db,'select * from sources where observed_on >= ?','2026-08-01'),'future sources')
    check(not query(db,"select * from trial_positions t join field_holds h using(mode,player_id) where (h.field='shoots' and t.shoots is not null) or (h.field='catches' and t.catches is not null)"),'hold leak')
    check(not query(db,"select * from trial_skills s join dictionary d using(key) join id_map i using(player_id) where (i.game_position='G')!=(d.class='G') or i.action!='REVIEW' or s.value not between 1 and 99"),'skill')
    audit=index(read(pkg/'cases-34.csv'))
    check(len(audit)==34 and all(r['links'] and r['reason'] for r in audit.values()),'side evidence')
    check(Counter(r['decision'] for r in audit.values())==dict(ordinary=10,deferred=13,conflict=2,pair_hold=8,class_hold=1),'decisions')
    check(Counter(r['group_code'] for r in audit.values())==dict(SIDE=11,DOB=1,DEFER=13,PAIR=8,CLASS=1),'groups')
    check(len(read(pkg/'side-queue.csv'))==11 and len(read(pkg/'role-queue.csv'))==103,'queues')
    for name,table in [('ordinary','ordinary_overrides'),('deferred','deferred_reference')]:
        check(query(db,'select * from '+table+' order by player_id')==read(pkg/(name+'.csv')),name)
    check(all(r['side']==audit[r['player_id']]['directory'] for r in read(pkg/'ordinary.csv')+read(pkg/'deferred.csv')),'side conflict')
    # Negative SQL tests operate on an in-memory backup only.
    mem=sqlite3.connect(':memory:');db.backup(mem);mem.execute('pragma foreign_keys=on')
    for sql in [
        "insert into proposed_alias values('other','P1',0)",
        "update proposed_alias set create_career=1",
        "update role_review set event='2026-08-01'",
        "update role_review set slot='G'",
        "update side_audit set side='B'",
        "update side_audit set decision='ordinary' where decision='deferred'",
        "insert into side_audit select player_id,'shoots','SIDE','L','ordinary','R','high','test' from id_map where game_position='F' and player_id not in (select player_id from side_audit) limit 1",
        "update proposed_people set permits_merge=1",
        "update sources set observed_on='2026-08-01' where precision='day'",
        "insert into side_audit select player_id,'catches','SIDE','L','ordinary','L','high','test' from id_map where game_position='F' and player_id not in (select player_id from side_audit) limit 1"]:
        reject(lambda:mem.execute(sql))
    mem.close()
    with zipfile.ZipFile(data/'G31-start-v1.zip') as z:
        generated={line.split(',')[0] for line in z.read('snapshot/generated.csv').decode('utf-8-sig').splitlines()[1:]}
    omitted={k for k,r in audit.items() if r['decision'] in ('class_hold','pair_hold')}
    check(len(omitted)==9 and len(generated)==21,'missing baseline')
    checks=index(read(pkg/'roles-152.csv'))
    check(len(checks)==152 and all(r['reason'] and r['checks'] for r in checks.values()),'role audit')
    for mode,scores in zip(MODES,[(277,233,45,8467,8235),(439,1613,52,9043,8780)]):
        pos=index(read(pkg/mode/'position-fit.csv'))
        ids=index(read(pkg/mode/'id-map.csv'))
        check(len(pos)==2474 and set(pos)=={k for k,v in ids.items() if v['action']=='REVIEW' and v['start_day']=='0'},'eligible')
        roles=sum(ids[k]['league']=='KHL' and any(v[s] in ('1','2','3') for s in SLOTS) for k,v in pos.items())
        totals=roles,sum(bool(v['shoots']) for v in pos.values()),sum(bool(v['catches']) for v in pos.values()),len(read(pkg/mode/'skills-start.csv'))
        check(totals==scores[:4],totals)
        for k,r in checks.items():
            check(set(filter(None,r[mode].split(' | ')))=={s for s in SLOTS if pos.get(k,{}).get(s)=='1'},k)
        diffs=[]
        for game in ('game','p1'):
            folder=run/('import-'+game)/mode
            check(not (folder/'errors.txt').read_text('utf-8-sig').strip(),game)
            diff=read(folder/'diff.csv')
            missing=[v['player_id'] for v in diff if v['action']=='missing' and v['field']=='player']
            check(len(missing)==30 and set(missing)==omitted|generated,'unexplained roster change')
            check(sum(r['action']=='proposed' for r in diff)==scores[-1],'skill drift')
            diffs.append(sorted(tuple(r.values()) for r in diff))
        check(diffs[0]==diffs[1],'import comparison')
        print('PASS',mode,totals,'Import31 x2 / 30 expected omissions / changes',scores[-1])
    check(digest(data/'observed.psv')==digest(run/'observed.psv'),'roster')
    fa=index(read(pkg/'deferred.csv'))
    lines=read(run/'release.csv')
    check(len(lines)==234 and Counter(r['start_day'] for r in fa.values())=={'32':8,'68':5},'agent count')
    expected={(str(d),stage,k) for k in fa for d in (0,31,32,33,67,68,69) for stage in (['market','reload','move','move_reload'] if d in (32,68) else ['market','reload'])}
    for r in lines:
        k=r['player_id'];expected.remove((r['day'],r['stage'],k))
        ready=int(r['day'])>=int(fa[k]['start_day'])
        check(r['visible']==(fa[k]['side'] if ready else '?') and r['presence']==('absent' if not ready else 'club' if r['stage'].startswith('move') else 'FA'),r)
    check(not expected,'incomplete release test')
    db.close()
    direct=read(run/'direct.csv')
    check(len(direct)==20 and {(r['stage'],r['player_id'],r['field'],r['visible']) for r in direct}==
        {(s,r['player_id'],r['field'],r['side']) for r in read(pkg/'ordinary.csv') for s in ['start','reload69']},'direct display')
    print('PASS side gates, 20 direct + 234 release rows, role evidence, 10 SQL rejections, alias simulation')

def repeat(pkg,run,data):
    check_private(pkg,run,data)
    with tempfile.TemporaryDirectory(dir=pkg.parent) as tmp:
        other=Path(tmp)/'repeat'
        build(data,other)
        for path in other.rglob('*'):
            if path.is_file():check(digest(path)==digest(pkg/path.relative_to(other)),path)
        print('PASS repeat build incl. SQLite')

if __name__=='__main__':
    synthetic()
    if len(sys.argv)==2:
        pkg=Path(sys.argv[1])
        verify_tree(pkg)
        repeat(pkg,pkg/'validation',pkg/'inputs')
    elif len(sys.argv)>2:
        repeat(*map(Path,sys.argv[1:]))
