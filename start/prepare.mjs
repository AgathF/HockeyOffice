// Use only the original read-only inputs. No game code or saves.
import {root,join,cut,season,L,modes,fields,posCols,key,row,csv,write,text,put,sorted,pick,idx,sha,digest,base,gameBase,checkDate} from './util.mjs';
import {DatabaseSync} from 'node:sqlite';
import fs from 'node:fs';
import assert from 'node:assert/strict';
const top=process.env.G31_ROOT||join(root,'..'),game=join(top,'Work-G2'),g3=join(top,'Research-G3'),ad=join(top,'G3-Addendum/package');
export const dir=join(root,'private/frozen'), out=(f,a,cols)=>write(join(dir,f+'.csv'),a,cols);
const hashes=[];
function input(d,f){let p=join(d,f),rel=(d===game?'Work-G2':d===g3?'Research-G3':'G3-Addendum/package')+'/'+f;
 if(!hashes.some(x=>x.path===rel))hashes.push({path:rel,sha256:sha(p)});return p}
const G=f=>csv(input(g3,f+'.csv')), A=f=>csv(input(ad,f+'.csv'));
export const nameKeys=JSON.parse(text(input(g3,'inputs/ep-KHL.json'))).flatMap(t=>t.players);
export const W=f=>csv(input(game,f+'.csv'),';');
assert.equal(text(input(game,'VERSION')).trim(),'0.41.4');
const db=new DatabaseSync(input(g3,'HockeyOffice-G3.sqlite'),{readOnly:true});
assert.equal(db.prepare('pragma integrity_check').get().integrity_check,'ok');assert.deepEqual(db.prepare('pragma foreign_key_check').all(),[]);
for(let r of G('baseline-sha256').filter(r=>r.path.endsWith('.csv')))assert.equal(sha(input(game,r.path)),r.sha256,r.path);
const ps=G('players'), players=idx(ps), legacy=G('legacy'), old=idx(legacy,p=>p.id);
assert.equal(ps.length,2496);assert.equal(legacy.length,2517);
for(let p of db.prepare('select player_id,league,club,game_position,start_day from player').all()){
 let q=players.get(p.player_id);for(let k in p)assert.equal(String(p[k]),q[k])
}
const codes={Вратарь:'G',Защитник:'D',Нападающий:'F'}, links=G('legacy-src/exclusions'), known=new Map(),skip=idx(W('ForeignPlayers').filter(x=>x.aliasOf),x=>x.id);
const rosterKey=p=>p.name.toLowerCase().replaceAll('ё','е').split(/[ -]/).filter(Boolean).sort().join(' ')+'#'+p.birth;
const byName=idx(legacy,rosterKey), decisions=[];
function add(r,tab,lg,club,day='0'){
 let p=players.get(r.id),z=old.get(r.id);
 assert(p&&z&&!known.has(r.id),r.id);assert.equal(p.league,lg);assert.equal(p.club_id,String(club),r.id);assert.equal(p.start_day,day);
 assert.equal(p.game_position,codes[z.position]);assert.equal(p.name,z.name);assert.equal(p.birth_year_game,z.birth);
 if(tab==='VhlReserve'||tab==='YouthFull'){assert.equal(codes[r.position],p.game_position);assert.equal(r.birth,z.birth)}
 if(tab==='AgentPool')assert.equal(r.position,p.game_position);
 known.set(r.id,tab)
}
function record(origin,id,target,action){assert(players.has(target));decisions.push({origin,id,target,action})}
for(let r of W('LeaguePlayers')){
 if(skip.has(r.id))record('LeaguePlayers',r.id,skip.get(r.id).aliasOf,'ForeignPlayers.aliasOf');
 else if(['sim100464','sim100465','sim100467'].includes(r.id)){record('LeaguePlayers',r.id,r.id,'Deals41.start_on_farm');add(r,'LeaguePlayers','VHL',93)}
 else add(r,'LeaguePlayers','KHL',r.club)
}
for(let r of W('VhlReserve'))add(r,'VhlReserve','VHL',r.vhl);
for(let r of W('VhlAudit'))if(r.khlId)record('VhlAudit',r.id,r.khlId,'VhlAudit.khlId');else assert.equal(known.get(r.id),'VhlReserve');
for(let r of W('YouthFull'))if(!players.has(r.id))record('YouthFull',r.id,byName.get(rosterKey(r)).id,'Academy41.name_year_only');else add(r,'YouthFull','MHL',r.mhl);
for(let r of W('AgentPool'))add(r,'AgentPool','FA',-1,r.day);
assert.deepEqual(decisions,links.map(r=>({origin:r.source_table,id:r.source_id,target:r.game_id,action:r.reason})));
assert.equal(known.size,2496);assert.deepEqual(L.map(l=>ps.filter(p=>p.league===l).length),[554,878,1044,20]);
const gens=legacy.filter(x=>x.id.startsWith('academy-'));assert.equal(gens.length,21);assert(gens.every(x=>!known.has(x.id)));
out('generated',gens.map(x=>({excluded_id:x.id,reason:'simulation_only'})));out('loader-decisions',decisions);
const idents=A('identity-review'),cases=A('conflicts'),pairs=idents.filter(x=>x.status==='same_person');assert.equal(pairs.length,8);
const pairMap=idx(pairs);
for(let r of pairs){let b=pairMap.get(r.other_player_id);assert(b.other_player_id===r.player_id&&b.official_id===r.official_id&&b.case_id===r.case_id)}
const rights=['no_term_evidence','conflicting_terms','three_year_announcement_only','two_teams_mentioned_only'];
out('identity',pairs.map(r=>({case_id:r.case_id,player_id:r.player_id,other_id:r.other_player_id,official_id:r.official_id,identity:'same_person_REVIEW',rights:rights[+r.case_id[1]-1],registration_at_cut:'unresolved',merge:'forbidden',dates:r.day_dates,reference:r.day_urls})));
const docs=A('case-evidence').filter(x=>cases.some(r=>r.case_id===x.case_id)&&['day','season'].includes(x.precision));
// A club album and the corresponding published lineup locate #47. Neither proves which hand is lower.
for (const [evidence_id,date_basis,url] of [
 ['B31-1','lineup_47_38_seconds','https://www.sports.ru/hockey/match/1874217/lineups/'],
 ['B31-2','album_no_verified_grip','https://dynamo.ru/photo/1151']
])docs.push({evidence_id,case_id:'B',precision:'day',observed_on:'2025-11-18',source_season:'2025/26',date_basis,reported_value:'',url,confidence:'low'});
out('case-refs',docs.map(x=>pick(x,['evidence_id','case_id','precision','observed_on','source_season','date_basis','reported_value','url','confidence'])));
out('conflicts',cases.map(x=>({...pick(x,['case_id','player_ids','action']),status:x.status+'_REVIEW',evidence_ids:docs.filter(q=>q.case_id===x.case_id).map(q=>q.evidence_id).join(' | ')})));
const rev=Object.groupBy(G('review'),x=>x.player_id);
export const ids=sorted(ps.map(p=>{
 const id=p.player_id,[d,m,y]=p.birth_source_raw.split('.'),dob=y+'-'+m+'-'+d;
 assert.equal(new Date(dob).toISOString().slice(0,10),dob);
 const action=p.import_status==='HOLD'?'HOLD':+p.start_day?'DEFER':pairMap.has(id)?'PAIR_REVIEW':'REVIEW';
 const reason=cases.find(x=>x.player_ids.split(' | ').includes(id))?.case_id||'';
 const flags=[...new Set((rev[id]||[]).filter(r=>['name_collision','year_difference','same_name_dob','date_conflict','quarantine'].includes(r.reason)).map(r=>r.reason))].sort();
 return {player_id:id,league:p.league,club_id:p.club_id,game_position:p.game_position,origin:known.get(id),start_day:p.start_day,action,case_id:reason,age_ref:2026-(+y)-(m+'-'+d>'08-01'?1:0),age_status:y!==p.birth_year_game?'year_conflict':id==='vhl15802'?'date_conflict':'identity_only',birth_reference:p.birth_url,flags:flags.join('|')}
}),'player_id');
assert.equal(ids.filter(p=>p.action==='DEFER').length,13);assert.deepEqual(ids.filter(p=>p.action==='HOLD').map(p=>p.player_id),['mhl1073868196']);
out('id-map',ids);
const dict=['skaters','goalies'].flatMap((f,i)=>G(f).map(p=>({key:p.key,class:i?'G':'S',name:p.name,observable:p.observable})));
assert.deepEqual(dict.map(x=>x.key),G('skill-parameters').map(x=>x.key));assert.equal(dict.filter(x=>x.class==='S').length,34);assert.equal(idx(dict,x=>x.key).size,58);
out('dictionary',dict);
const opening=G('opening/position-evidence'),ev=Object.groupBy(opening,r=>r.player_id);
const changes=idx(A('changes'),r=>key(r)+'|'+r.field);
const doc=idx(['goalie-evidence','defender-prior','defender-slots'].flatMap(A),r=>r.evidence_id);
const baseline=[];
for(let mode of modes){
 let strict=mode==='strict', name=strict?'dated-only':'position-fit', pos=G('opening/'+name),map=idx(pos,key);
 assert.equal(map.size,2496);
 const proof=[];
 function addProof(p,field,origin,q,confidence,basis){
  const z={player_id:p.player_id,field,value:p[field],origin,source_season:q.source_season,observed_on:q.observed_on,precision:q.precision||'day',reference:q.url,dated_by:q.date_url||'',confidence,basis};
  checkDate(z,mode);assert.match(z.reference,/^https?:/);proof.push(z)
 }
 const sql=db.prepare('select * from '+(strict?'opening_dated':'opening_fit')).all();assert.equal(sql.length,2496);
 for(let b of sql){let p=map.get(key(b));for(let f of fields)assert.equal(p[f],String(b[f]??''))}
 for(let p of pos){
  for(let f of fields)if(p[f]){
   let list=ev[p.player_id].filter(q=>!strict||q.precision==='day'),q=list.find(q=>q.field===f&&q.value===p[f]);assert(q);
   let refs=q.precision==='day'&&q.value==='1'?list.filter(x=>x.field==='historic_slot'&&x.value===f):[];
   if(q.precision==='season')refs=list.filter(x=>f==='shoots'?x.field==='archive_shoots'&&x.value===p[f]:x.field==='profile'&&x.value.split('/').includes(f));
   for(let z of refs.length>=2?refs:[q])addProof(p,f,'opening',z,q.confidence,q.basis)
  }
 }
 let count=0;
 const delta=idx(A(strict?'dated-delta':'reconstructed-delta'),key);
 for(let [k,d] of delta){
  let p=map.get(k);assert(p);
  for(let f of fields)if(d[f]){
    assert.equal(p[f],'');p[f]=d[f];count++;
    let c=changes.get(k+'|'+f);assert(c&&c.after===d[f]&&c.before===''&&(!strict||c.dated_only==='1'));
    for(let ref of c.evidence_ids.split(' | ')){let q=doc.get(ref);assert(q&&q.player_id===p.player_id&&q.id_check!=='review');addProof(p,f,'addendum',q,c.confidence,c.basis)}
  }
 }
 for(let p of ids){let z=map.get(key(row(p.player_id)));assert(z);if(p.action!=='REVIEW')assert(fields.every(f=>!z[f]))}
 const has=p=>fields.slice(0,6).some(k=>p[k]),nums=[pos.filter(has).length,pos.filter(p=>has(p)&&players.get(p.player_id).league==='KHL').length,pos.filter(p=>p.shoots).length,pos.filter(p=>p.catches).length];
 assert.deepEqual(nums,strict?[145,97,0,45]:[1076,373,1595,52]);assert.equal(count,strict?127:134);
 baseline.push({mode,roles:nums[0],khl_roles:nums[1],shoots:nums[2],catches:nums[3],delta_fields:count});
 out(mode+'-positions',sorted(pos,'player_id'),posCols);out(mode+'-proof',sorted(proof,'player_id','field','reference','observed_on'))
}
db.close();out('baseline',baseline);console.log('PASS read-only, exact keys, 21 generated, 13 deferred, 8 pair IDs, 1 HOLD',baseline);
export const finish=()=>{out('input-hashes',sorted(hashes,'path'));put(join(dir,'versions.json'),JSON.stringify({package:'G31-start-v1',schema:1,model:'G31.1',base,game:'0.41.4',gameBase,cutoff:'2026-08-01T00:00:00+03:00',checked_on:'2026-12-13'},null,2)+'\n')};
export {G,A,players,old};
finish()
