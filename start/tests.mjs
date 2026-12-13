// Public, synthetic negative controls, independent of any hockey player catalogue.
import assert from 'node:assert/strict';
import {DatabaseSync} from 'node:sqlite';
import {root,join,idx,checkDate,row,text,key} from './util.mjs';
import {validPosition,validSkill} from './validate.mjs';
import {normalize,validateInput,model,extend} from './model.mjs';
let n=0;
function reject(fn){assert.throws(fn);n++}
const people=idx(['F','G','D','H','P','X'].map((player_id,i)=>({player_id,game_position:['F','G','D','G','F','F'][i],action:['REVIEW','REVIEW','REVIEW','HOLD','PAIR_REVIEW','DEFER'][i]})));
const player={...row('F'),C:'0',LW:'',RW:'2',LD:'',RD:'',G:'',shoots:'L',catches:''};
const dict=new Map([['faceoff',{class:'S'}],['g_shootout',{class:'G'}]]);
const skill={...row('F'),key:'faceoff',method:'estimated',confidence:'low',value:'77',source_id:'a'},refs=new Set(['a']);
validPosition(player,people);validSkill(skill,people,dict,refs);
for(let x of [{player_id:'f'},{player_id:'X'},{player_id:'P'},{player_id:'H'},{C:'4'},{RW:'-1'},{shoots:'B'},{catches:'R'},{G:'3'},{as_of:'2026-08-02'},{season:'2025/26'}])reject(()=>validPosition({...player,...x},people));
for(let x of [{player_id:'P'},{player_id:'H'},{player_id:'X'},{player_id:'G'},{player_id:'f'},{key:'unknown'},{key:'g_shootout'},{value:'0'},{value:'100'},{value:'3.4'},{value:''},{confidence:'probably'},{method:'unverified'},{source_id:'absent'}])reject(()=>validSkill({...skill,...x},people,dict,refs));
reject(()=>idx([player,player],key));reject(()=>idx([skill,skill],r=>key(r)+'|'+r.key));
const source={precision:'day',source_season:'2025/26',observed_on:'2026-07-31'};
checkDate(source,'strict');checkDate({...source,observed_on:'',precision:'season'},'archive');
for(let x of [{observed_on:'2026-08-01'},{observed_on:'2026-12-13'},{observed_on:'2026-02-29'},{source_season:'2027/28'},{observed_on:''},{precision:'season',observed_on:''}])reject(()=>checkDate({...source,...x},'strict'));
reject(()=>checkDate({...source,source_season:'2026/27',observed_on:'',precision:'season'},'archive'));
reject(()=>checkDate({...source,source_season:'2026/27'},'strict'));
assert.equal(normalize(40,80,0.5,'draws',1).value,75);
assert(normalize(80,100,0.5,'draws',1).value>normalize(8,10,0.5,'draws',1).value);
assert(normalize(4,5,0.2,'games',-1).value<75);
reject(()=>normalize(0,0,0.5,'draws',1));
const testRows=Array.from({length:42},(_,i)=>({rec_id:'i'+i,...source,observed_on:'2025-11-03',league:'KHL',role:'F',
 feed:'protocol',player_id:i===0?'F':'',games:'1',seconds:'1000',wins:i===0?'10':'5',draws:'10',
 assists:'',hits:'',blocks:'',penalized:'',takeaways:'',intercepts:'',successful:'',attempts:''}));
const first=model(testRows,'strict').calculations;assert.equal(first.length,1);assert.equal(first[0].mean,.5);
const series=Array.from({length:42},(_,i)=>({...testRows[i],role:'G',player_id:i<4?'G':'',feed:'series',
 attempts:'1',successful:i===0?'0':'1',misses:i===1?'1':'0'}));
const goalie=model([...series,{...series[0],feed:'career',misses:'',attempts:'50',successful:'32'}],'strict').calculations;
assert.equal(goalie.length,1);assert.equal(goalie[0].key,'g_shootout');
assert.equal(goalie[0].n,3);assert.equal(goalie[0].y,2);assert.equal(goalie[0].reference_n,38);
assert.equal(model(series.filter(x=>x.misses==='1'),'strict').calculations.length,0);
const junior=testRows.map((r,i)=>({...r,league:'MHL',assists:'1',player_id:i===0?'F':''}));
let partial={...junior[0],precision:'season',observed_on:'',feed:'SM',games:'24',assists:'14'};
let final={...partial,feed:'M25',games:'20',assists:'8'};
const head=model([...junior,partial,final],'archive').calculations.find(r=>r.key==='passing');
assert.equal(head.feed,'M25');assert.equal(head.y,8);assert.equal(head.n,20);
assert.equal(model([...junior,partial,final],'strict').calculations.some(r=>r.key==='passing'),false);
assert.deepEqual(first,model([...testRows].reverse(),'strict').calculations);
assert.deepEqual(first,model([...testRows,{...testRows[0],feed:'K25',wins:'0',precision:'season',observed_on:''}],'strict').calculations);
reject(()=>model([{...testRows[0],observed_on:'2026-09-02'}],'strict'));
const db=new DatabaseSync(':memory:');db.exec(text(join(root,'start/schema.sql')));
db.exec("INSERT INTO id_map(player_id,league,game_position,origin,start_day,action) VALUES('F','KHL','F','test',0,'REVIEW'); INSERT INTO dictionary(key,class) VALUES('g_shootout','G'); INSERT INTO positions(mode,player_id,season,as_of) VALUES ('strict','F','2026/27','2026-08-01');");
reject(()=>db.exec("INSERT INTO sources VALUES('strict','s','2025/26',NULL,'season','u','test')"));
reject(()=>db.exec("INSERT INTO positions(mode,player_id,season,as_of) VALUES ('strict','orphan','2026/27','2026-08-01')"));
db.exec("INSERT INTO sources VALUES('strict','s','2025/26','2026-04-04','day','u','test')");
reject(()=>db.exec("INSERT INTO skills VALUES ('strict','F','2026/27','2026-08-01','g_shootout',80,'estimated','low','s')"));
db.exec("UPDATE positions SET shoots='R'; INSERT INTO field_holds VALUES ('strict','F','shoots','test','test','R','skip_field')");
assert.equal(db.prepare('SELECT shoots FROM trial_positions').get().shoots,null);
assert.equal(db.prepare('SELECT shoots FROM positions').get().shoots,'R');
reject(()=>db.exec("INSERT INTO field_holds VALUES ('strict','F','shoots','test','test','R','skip_field')"));
reject(()=>db.exec("INSERT INTO field_holds VALUES ('strict','F','catches','test','test','L','import')"));
reject(()=>db.exec("INSERT INTO field_holds VALUES ('strict','missing','shoots','test','test','R','skip_field')"));
db.close();console.log('PASS',n,'negative controls, shrinkage, leave-one-out, order, archive isolation, field holds and SQL gates')
