import assert from 'node:assert/strict';
import {csv,join,idx,sorted,checkDate,sum,modes,fields,posCols,skCols,srcCols,season,cut,row,key,sid,base,gameBase,text,checkManifest,sha} from './util.mjs';
import {scales,klass,parameters,normalize,validateInput,model} from './model.mjs';
import {checkDatabase} from './database.mjs';

export function verifyBaseline(data){
 const players=idx(data('id-map')),dictionary=idx(data('dictionary'),r=>r.key);
 assert.equal(players.size,2496);assert.equal(dictionary.size,58);
 assert.deepEqual(['KHL','VHL','MHL','FA'].map(l=>[...players.values()].filter(p=>p.league===l).length),[554,878,1044,20]);
 assert.deepEqual(['REVIEW','PAIR_REVIEW','HOLD','DEFER'].map(l=>[...players.values()].filter(p=>p.action===l).length),[2474,8,1,13]);
 assert.equal(players.get('mhl1073868196').action,'HOLD');
 assert.deepEqual(['32','68'].map(day=>[...players.values()].filter(p=>p.action==='DEFER'&&p.league==='FA'&&p.start_day===day).length),[8,5]);
 const generated=data('generated');assert.equal(idx(generated,x=>x.excluded_id).size,21);for(let r of generated)assert(!players.has(r.excluded_id));
 const pair=idx(data('identity'));assert.equal(pair.size,8);
 for(let [id,r] of pair){assert.equal(players.get(id).action,'PAIR_REVIEW');assert.equal(pair.get(r.other_id).other_id,id);assert.equal(r.merge,'forbidden');assert.equal(r.registration_at_cut,'unresolved')}
 assert.equal([...dictionary.values()].filter(x=>x.class==='S').length,34);assert.equal([...dictionary.values()].filter(x=>x.class==='G').length,24);
 for(let r of parameters){assert(r.available_through<cut&&r.origin==='design_G31.1_no_fit');assert.equal(dictionary.get(r.key).class,r.key.startsWith('g_')?'G':'S')}
 for(let mode of modes){
  let a=data(mode+'-positions'),z=counts(a,players);
  assert.deepEqual([z.roles,z.khl_roles,z.shoots,z.catches],mode==='strict'?[145,97,0,45]:[1076,373,1595,52]);
  assert.equal(new Set(data(mode+'-proof').filter(x=>x.origin==='addendum').map(x=>x.player_id+'|'+x.field)).size,mode==='strict'?127:134)
 }
 return {players,dictionary}
}
export function counts(a,people){
 let has=r=>fields.slice(0,6).some(k=>r[k]!=='');
 return {roles:a.filter(has).length,khl_roles:a.filter(r=>has(r)&&people.get(r.player_id).league==='KHL').length,
  shoots:a.filter(r=>r.shoots).length,catches:a.filter(r=>r.catches).length}
}
export function validPosition(r,people){
 const p=people.get(r.player_id);assert(p,'unknown '+r.player_id);assert.equal(key(r),key(row(p.player_id)));
 for(let f of fields.slice(0,6))assert(/^(?:[0-3])?$/.test(r[f]),f+' '+r[f]);
 for(let f of fields.slice(6))assert(/^[LR]?$/.test(r[f]));
 if(p.game_position==='G')assert([...fields.slice(0,5),'shoots'].every(k=>r[k]===''));else assert(!r.G&&!r.catches);
 if(p.action!=='REVIEW')assert(fields.every(k=>r[k]===''));
 if(['sim100168','vhl39185'].includes(p.player_id))assert.equal(r.shoots,'');
 if(p.player_id==='vhl15802')assert.equal(r.catches,'')
}
export function validSkill(r,people,dictionary,sources){
 let p=people.get(r.player_id);assert(p&&p.action==='REVIEW');assert.equal(key(r),key(row(p.player_id)));
 assert.equal(dictionary.get(r.key)?.class,klass(p));
 assert(/^[1-9]\d?$/.test(r.value));assert(['estimated','prior','observed'].includes(r.method));
 assert(['high','medium','low'].includes(r.confidence));assert(sources.has(r.source_id))
}
export function checkMode(dest,mode,people,dictionary,data,inputs){
 const read=(n,c)=>csv(join(dest,mode,n+'.csv'),',',c);
 const pos=read('position-fit',posCols),skills=read('skills-start',skCols),sources=read('sources',srcCols),
  proof=read('position-proof'),calc=read('calculations'),members=read('cohort-inputs');
 assert.deepEqual(read('id-map'),data('id-map'));
 assert.deepEqual(pos,sorted(pos,'player_id'));assert.deepEqual(skills,sorted(skills,'player_id','key'));
 const grid=idx(pos,key),sk=idx(skills,sid),src=idx(sources,x=>x.source_id),z=idx(calc,x=>x.source_id);
 assert.equal(grid.size,people.size);assert.equal(z.size,sk.size);
 const active=new Set(),orig=idx(data(mode+'-positions')),links=new Set(),changes=idx(read('changes'),x=>x.player_id+'|'+x.field);
 idx(proof,x=>[x.player_id,x.field,x.source_id].join('|'));
 for(let s of sources){checkDate(s,mode);assert(s.basis&&s.reference);assert(!/sessid|access_token|authorization=|ghp_/i.test(s.reference))}
 for(let r of proof){
  const k=r.player_id+'|'+r.field,p=grid.get(key(row(r.player_id)));
  assert(p&&fields.includes(r.field)&&p[r.field]===r.value&&r.value);assert(src.has(r.source_id));
  assert(/^https?:\/\//.test(src.get(r.source_id).reference));links.add(k);active.add(r.source_id)
 }
 for(let r of pos){
  validPosition(r,people);
  for(let f of fields){
   let k=r.player_id+'|'+f,previous=orig.get(r.player_id)[f];
   assert.equal(links.has(k),!!r[f],k);
   if(previous)assert.equal(previous,r[f],k);
   if(previous!==r[f]){assert.equal(changes.get(k)?.after,r[f],k);assert.equal(changes.get(k).before,'');changes.delete(k)}
  }
 }
 assert(!changes.size);
 const held=idx(read('field-holds'),r=>r.player_id+'|'+r.field);
 const required='khl16365 khl22050 sim100066 sim100082 sim100156 sim100166 sim100168 sim100283 vhl15649 vhl15802 vhl39185'.split(' ');
 assert.equal(held.size,required.length);
 for(let id of required){
  const field=id==='vhl15802'?'catches':'shoots',item=held.get(id+'|'+field);
  assert(item&&item.import_action==='skip_field'&&item.detail&&item.reason);
  assert.equal(item.baseline,orig.get(id)[field]);assert.equal(item.baseline,grid.get(key(row(id)))[field]);
 }
 assert.equal([...held.values()].filter(r=>r.baseline).length,mode==='strict'?0:8);
 const groups=idx(read('cohorts'),r=>r.group_id),seen=new Set(),totals=new Map(),sub=new Map();
 const junior=new Set(data('junior-review').map(x=>x.player_id));
 assert.equal(junior.size,186);
 for(let b of members){
  const g=groups.get(b.group_id),o=inputs.get(b.rec_id);
  const expectedFeed=g.feed==='career'?'series':['K25','SM','M25'].includes(g.feed)?'day':g.feed;
  assert.equal(['club','protocol'].includes(o.feed)?'day':o.feed,expectedFeed);
  assert(o&&g&&o.league===g.league&&o[g.num]!==''&&+o[g.unit]>0);
  if(g.key==='g_shootout')assert(o.feed==='series'&&o.role==='G'&&o.misses==='0');
  assert(g.group_id.split('.')[1]===(g.unit==='draws'?'S':g.unit==='attempts'?(o.role==='G'?'G':'S'):o.role));
  checkDate(o,mode);assert(!seen.has(b.group_id+'|'+o.rec_id));seen.add(b.group_id+'|'+o.rec_id);
  const accumulate=(m,k)=>{let r=m.get(k)||{y:0,n:0,rows:0};r.y+=+o[g.num];r.n+=+o[g.unit];r.rows++;m.set(k,r)};
  accumulate(totals,b.group_id);if(o.player_id)accumulate(sub,b.group_id+'|'+o.player_id);
 }
 for(let [k,g] of groups){const t=totals.get(k);assert(t&&t.y===+g.group_y&&t.n===+g.group_n&&t.rows===+g.rows)}
 for(let r of skills){
  validSkill(r,people,dictionary,src);active.add(r.source_id);
  const a=z.get(r.source_id),s=src.get(r.source_id),g=groups.get(a.group_id);
  if(a.feed==='SM')assert(!junior.has(r.player_id));
  if(a.feed==='M25')assert(junior.has(r.player_id));
  assert(s.reference==='calculations.csv#'+r.source_id&&s.observed_on===a.observed_on&&s.precision===a.precision);
  assert(a.player_id===r.player_id&&a.key===r.key&&a.value===r.value&&g.key===r.key&&a.method===r.method&&a.confidence===r.confidence);
  const used=a.records.split(' ').map(k=>inputs.get(k));assert.equal(idx(used,x=>x.rec_id).size,used.length);
  for(let o of used){
   assert(o.player_id===r.player_id&&o.league===g.league&&o[g.num]!==''&&+o[g.unit]>0);
   if(r.key==='g_shootout')assert(o.feed==='series'&&o.role==='G'&&o.misses==='0');
   assert((['protocol','club'].includes(o.feed)?'day':o.feed)===a.feed);
   checkDate(o,mode)
  }
  const last=used.map(x=>x.observed_on).sort().at(-1);assert.equal(last,a.personal_last);
  assert.equal(s.observed_on,last&&g.last_day?[last,g.last_day].sort().at(-1):'');
  assert.equal(sum(used,x=>+x[g.num]),+a.y);assert.equal(sum(used,x=>+x[g.unit]),+a.n);
  const minus=sub.get(g.group_id+'|'+r.player_id)||{y:0,n:0};
  assert.equal(+g.group_y-minus.y,+a.reference_y);assert.equal(+g.group_n-minus.n,+a.reference_n);
  const m=+a.reference_y/+a.reference_n;assert(Math.abs(m-Number(a.mean))<1e-9);
  const p=parameters.find(x=>x.key===g.key&&x.unit===g.unit),q=normalize(+a.y,+a.n,m,g.unit,p.sign);
  assert.equal(p.k,+a.k);assert.equal(q.value,+r.value);
  for(let k of ['score','weight','rate'])assert(Math.abs(q[k]-Number(a[k]))<1e-9);
 }
 assert.equal(active.size,src.size);assert.equal(read('gaps').length,4*58);
 const byID=Object.groupBy(skills,x=>x.player_id),profiles=idx(read('profiles-status'));
 assert.equal(profiles.size,2496);
 for(let player of people.values()){
  const p=profiles.get(player.player_id),n=byID[player.player_id]?.length||0;
  assert.equal(p.action,player.action);assert.equal(p.class,klass(player));assert.equal(p.league,player.league);
  assert.equal(+p.available,n);assert.equal(+p.expected,p.class==='S'?34:24);assert.equal(+p.missing,+p.expected-n);
  assert.equal(p.status,player.action!=='REVIEW'?'blocked':n===+p.expected?'complete':n?'partial':'empty');
 }
 const cov=read('coverage');assert.equal(idx(cov,x=>x.league+'|'+x.class).size,8);
 for(let q of cov){
  const rows=[...profiles.values()].filter(x=>x.league===q.league&&x.class===q.class);
  assert.equal(rows.length,+q.total);assert.equal(sum(rows,x=>+x.available),+q.skills);
  for(let status of ['partial','complete','empty','blocked'])assert.equal(+q[status],rows.filter(r=>r.status===status).length);
  assert.equal(+q.prior,0);assert.equal(+q.estimated,+q.skills);
 }
 assert(skills.every(x=>x.method==='estimated'));
 const gaps=read('gaps');idx(gaps,x=>x.league+'|'+x.key);
 for(let r of gaps){
  const c=cov.find(x=>r.league===x.league&&x.class===r.class);
  assert.equal(dictionary.get(r.key)?.class,r.class);assert.equal(+r.eligible,+c.total-(+c.blocked));
  assert.equal(+r.with_value,skills.filter(s=>s.key===r.key&&people.get(s.player_id).league===r.league).length);
  assert.equal(+r.missing_eligible,+r.eligible-(+r.with_value));
 }
 return {mode,...counts(pos,people),skills:sk.size,with_skills:new Set(skills.map(r=>r.player_id)).size,fields:links.size,sources:src.size}
}
export function verifyPackage(dest){
 const data=f=>csv(join(dest,'snapshot',f+'.csv'));
 checkManifest(join(dest,'snapshot'));
 const v=JSON.parse(text(join(dest,'snapshot/versions.json')));assert.equal(v.base,base);assert.equal(v.gameBase,gameBase);assert.equal(v.model,'G31.1');assert.equal(v.schema,1);
 const {players,dictionary}=verifyBaseline(data),obs=data('observations');validateInput(obs,players);
 const events=idx(data('events'),x=>x.event);
 const main=[...events.values()].filter(r=>r.event===r.canonical);
 assert.equal(idx(main,r=>r.fixture).size,507);
 assert.deepEqual(['KHL','VHL','MHL'].map(l=>main.filter(x=>x.league===l).length),[185,199,123]);
 for(let o of obs.filter(o=>['protocol','club','series'].includes(o.feed))){
  const e=events.get(o.event);assert(e&&e.league===o.league&&e.observed_on===o.observed_on&&e.reference===o.reference);
  assert(e.usage==='single_box'||o.role==='G'&&o.feed==='club');
  assert.equal(e.fixture,events.get(e.canonical).fixture)
 }
 // Remove *all* undated observations and run the entire scorer again. This also covers denominators.
 const only=model(obs.filter(o=>o.precision==='day'),'strict');
 const strings=a=>a.map(x=>Object.fromEntries(Object.entries(x).map(([k,v])=>[k,String(v)])));
 const check=n=>csv(join(dest,'strict',n+'.csv'));
 assert.deepEqual(strings(only.calculations),check('calculations').map(({source_id,...r})=>r));
 assert.deepEqual(strings(only.groups),check('cohorts'));
 assert.deepEqual(only.members,check('cohort-inputs'));
 assert.deepEqual(strings(parameters),csv(join(dest,'parameters.csv')));
 const inputs=idx(obs,x=>x.rec_id);
 const modesChecked=modes.map(mode=>checkMode(dest,mode,players,dictionary,data,inputs));
 const db=checkDatabase(join(dest,'evidence.sqlite'));assert.equal(db.observations,obs.length);
 assert.equal(sum(modesChecked,x=>x.skills),db.skills);
 return {modes:modesChecked,sqlite:db}
}
