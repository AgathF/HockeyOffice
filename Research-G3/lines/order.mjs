// Read rank within complete, linked trios and pairs, never convert rank to a real slot.
import { readFileSync, writeFileSync } from 'node:fs';
import { strict as assert } from 'node:assert';
const root=new URL('./',import.meta.url);
const {people,matches}=JSON.parse(readFileSync(new URL('match-input.json',root),'utf8'));
const pp=new Map(people.map(([id,n,latin,no,club])=>[id,{club,no:Number(no)}]));
const profile=readFileSync(new URL('profile-input.csv',root),'utf8').trim().split(/\r?\n/).slice(1);
for(const line of profile) {let [id,kind,role]=line.split(',');Object.assign(pp.get(id),{kind,role})}
let groups=[];
for(const [date,url,h,a,events] of matches)for(const club of [h,a])for(const line of [1,2,3,4]) {
  const block=events.filter(([id,l])=>pp.get(id).club===club&&l===line);
  for(const kind of ['D','F']){
    const unit=block.filter(([id])=>pp.get(id).kind===kind);
    if(unit.length!==(kind==='D'?2:3))continue;
    groups.push({club,side:club===h?'home':'away',kind,date,unit:unit.map(([id,,fo])=>({...pp.get(id),fo,id}))});
  }
}
let records=[];
for(const scope of ['all','home','away',...new Set(groups.map(g=>g.club))]){
 const part=groups.filter(g=>scope==='all'||scope===g.side||scope===g.club);
 let row={scope};
 for(const k of ['D','F']){
  const us=part.filter(g=>g.kind===k).map(g=>g.unit);
  row[k+'_n']=us.length;
  row[k+'_ascending']=us.filter(u=>u.every((p,i)=>!i||u[i-1].no<p.no)).length;
  if(k!=='F')continue;
  for(const role of ['LW','C','RW','FO7'])for(let i=0;i<3;i++){
    row[role+'_'+(i+1)]=us.filter(u=>role==='FO7'?u[i].fo>=7&&u.every((p,j)=>j===i||p.fo<7):u[i].role===role).length;
  }
 }
 records.push(row);
}
const write=(file,rows)=>writeFileSync(new URL(file,root),[Object.keys(rows[0]),...rows.map(r=>Object.values(r))].map(x=>x.join(',')).join('\r\n')+'\r\n');
write('order.csv',records);
const clubs=records.slice(3);
let tests=[['center_middle',r=>2*r.C_2-r.C_1-r.C_3],['draw_taker_middle',r=>2*r.FO7_2-r.FO7_1-r.FO7_3],['wings_oriented',r=>r.LW_1-r.LW_3+r.RW_3-r.RW_1]];
let results=[];
for(let [name,fn] of tests){
 const v=clubs.map(fn);let score=Math.abs(v.reduce((l,r)=>l+r));
 let sums=[0];
 for(const x of v)sums=sums.concat(sums.map(y=>y-2*x)).map(y=>y+x);
 assert.equal(sums.length,2**clubs.length);
 const p=sums.filter(x=>Math.abs(x)>=score).length/sums.length;
 results.push({test:name,clubs:v.length,signed_stat:v.reduce((l,r)=>l+r),p_two_sided:p.toFixed(5),bonferroni:Math.min(1,3*p).toFixed(5)});
}
write('order-tests.csv',results);
console.log(records.slice(0,3));console.log(results);
let sensitivity=[];
for(const kind of ['D','F'])for(const sorted of [true,false]){
 const units=groups.filter(g=>g.kind===kind&&g.unit.every((p,i,u)=>!i||u[i-1].no<p.no)===sorted).map(g=>g.unit);
 const x={kind,ascending:sorted?1:0,n:units.length};
 const left=u=>u[0],right=u=>u[2];
 if(kind==='F'){
  x.expected=units.filter(u=>left(u).role==='LW').length+units.filter(u=>right(u).role==='RW').length;
  x.reverse=units.filter(u=>left(u).role==='RW').length+units.filter(u=>right(u).role==='LW').length;
  x.fo7=units.filter(u=>u.filter(p=>p.fo>=7).length===1).length;
  x.middle=units.filter(u=>u[1].fo>=7&&u[0].fo<7&&u[2].fo<7).length;
 }else Object.assign(x,{expected:'',reverse:'',fo7:'',middle:''});
 sensitivity.push(x);
}
write('order-by-number.csv',sensitivity);
