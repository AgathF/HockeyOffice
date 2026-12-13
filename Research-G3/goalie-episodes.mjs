// Isolated G3.2 probability checks. No external dependencies or game state.
// All input probabilities and skills here are synthetic, deliberately uncalibrated.
import fs from 'node:fs';
import assert from 'node:assert/strict';
const csv=fs.readFileSync(new URL('./goalies.csv',import.meta.url),'utf8').replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/);
const parse=line=>[...line.matchAll(/(?:^|,)(?:"((?:[^"]|"")*)"|([^,"]*))/g)].map(m=>m[1]?.replaceAll('""','"')??m[2]);
const fields=parse(csv.shift());
const skills=new Map(csv.map(row=>{const cells=parse(row);assert.equal(cells.length,fields.length);const obj=Object.fromEntries(fields.map((f,i)=>[f,cells[i]]));return [obj.key,obj]}));
assert.equal(skills.size,24);
const probability=p=>{assert(Number.isFinite(p)&&p>=0&&p<=1);return p;};
const close=(a,b)=>assert(Math.abs(a-b)<1e-12,[a,b].join(' != '));
function shift(base,key,deltaPoints=0){
  probability(base);
  if(!key||base===0||base===1)return base;
  const {beta,direction}=skills.get(key);
  const od=base/(1-base)*Math.exp(+beta*+direction*deltaPoints/10);
  return od/(1+od);
}
// Left and right here are relative to the facing goalie, not to the shooter.
// Target classified BEFORE looking at whether a save occurred.
function branch(event){
  const valid=['upper_left','upper_right','pads_left','pads_right','five_hole','post_left','post_right','body'];
  assert(valid.includes(event.target));
  if(event.format==='shootout')return 'g_shootout';
  if(event.target.startsWith('post_'))return 'g_post';
  if(event.target.startsWith('pads_'))return 'g_pads';
  if(event.target==='five_hole')return 'g_five_hole';
  if(event.target==='body')return null;
  return (event.target==='upper_left')===(event.catches==='L')?'g_glove':'g_blocker';
}
function evaluate(e,delta={}){
  assert(['R','L',''].includes(e.catches));
  const q=probability(e.q);
  if(e.format==='empty')return [q,0,0,0,0,1-q];
  if(e.catches===''){
    const left=evaluate({...e,catches:'L'},delta),right=evaluate({...e,catches:'R'},delta);
    return left.map((p,i)=>(p+right[i])/2);
  }
  const key=branch(e);
  const save=shift(1-q,key,delta[key]);
  if(e.format==='shootout')return [1-save,0,0,0,save,0];
  assert.equal(e.format,'ordinary');
  const f=probability(e.tryFreeze)*shift(e.hold,'g_puck_freeze',delta.g_puck_freeze);
  const safe=shift(e.safe,'g_rebound_control',delta.g_rebound_control);
  return [1-save,save*f,save*(1-f)*safe,save*(1-f)*(1-safe),0,0];
}
function cost([g,f,s,d]){return g+f*0.04+s*0.02+d*0.24;}
const e={target:'upper_left',catches:'L',format:'ordinary',q:.10,tryFreeze:1,hold:.40,safe:.60};
const rows=[['scenario','target_goalie_view','catches','format','p_goal','p_frozen','p_safe','p_danger','p_shootout_stop','p_empty_miss','expected_goal_to_exit']];
function test(label,changes={},delta={}){
  const evt={...e,...changes};const result=evaluate(evt,delta);
  rows.push([label,evt.target,evt.catches||'',evt.format,...result.map(x=>x.toFixed(7)),evt.format==='ordinary'?cost(result).toFixed(7):'']);
  return result;
}
const base=test('base');
[.10,.36,.324,.216,0,0].forEach((x,i)=>close(x,base[i]));
const rebound=test('rebound_plus_10',{}, {g_rebound_control:10});
close(base[0],rebound[0]);close(base[1],rebound[1]);assert(rebound[3]<base[3]);assert(cost(rebound)<cost(base));
const freeze=test('freeze_plus_10',{}, {g_puck_freeze:10});
close(base[0],freeze[0]);assert(freeze[1]>base[1]);close(base[2]/base[3],freeze[2]/freeze[3]);
const glove=test('glove_plus_10',{}, {g_glove:10});
assert(glove[0]<base[0]);
assert.deepEqual(glove,test('glove_plus_10_mirror',{target:'upper_right',catches:'R'}, {g_glove:10}));
assert.deepEqual(base,test('glove_plus_10_switch_hand_only',{catches:'R'}, {g_glove:10}));
const unknown=test('glove_plus_10_unknown',{catches:''}, {g_glove:10});
unknown.forEach((v,i)=>close(v,(base[i]+glove[i])/2));
for(const [target,key] of [['upper_right','g_blocker'],['post_left','g_post'],['pads_left','g_pads'],['five_hole','g_five_hole']]){
  assert(test(key+'_plus_10',{target},{[key]:10})[0]<base[0]);
  assert.deepEqual(evaluate({...e,target},{g_glove:10}),base);
}
assert.deepEqual(base,test('shootout_skill_ordinary',{}, {g_shootout:10}));
const shoot=test('shootout_only',{format:'shootout',q:.32},{g_shootout:10});
assert(shoot[0]<.32&&shoot[4]>.68&&shoot[1]+shoot[2]+shoot[3]===0);
assert.deepEqual(test('empty',{format:'empty',q:.71},{g_glove:10}),[.71,0,0,0,0,1-.71]);
assert.equal(test('no_freeze_option',{tryFreeze:0},{g_puck_freeze:10})[1],0);
assert.equal(test('certain_freeze',{hold:1},{g_rebound_control:10})[3],0);
let checked=0;
for(const target of ['upper_left','upper_right','post_left','post_right','pads_left','pads_right','five_hole','body'])
for(const catches of ['L','R',''])
for(const format of ['ordinary','empty','shootout'])
for(const q of [0,.001,.1,.999,1])
for(const tryFreeze of [0,.45,1])
for(const hold of [0,.4,1])
for(const safe of [0,.6,1]){
  const evt={target,catches,format,q,tryFreeze,hold,safe};
  const mirrored={...evt,target:target.replace(/(left|right)$/,s=>s==='left'?'right':'left'),catches:({L:'R',R:'L','':''})[catches]};
  const delta={g_glove:10,g_blocker:-10,g_pads:7,g_five_hole:3,g_post:-5,g_puck_freeze:10,g_rebound_control:-10,g_shootout:5};
  const values=evaluate(evt,delta);
  close(values.map(probability).reduce((a,b)=>a+b),1);
  assert.deepEqual(values,evaluate(mirrored,delta));checked++;
}
assert.throws(()=>evaluate({...e,q:-.001}));
assert.throws(()=>evaluate({...e,hold:1.001}));
assert.throws(()=>evaluate({...e,catches:'X'}));
assert.throws(()=>evaluate({...e,target:'invalid'}));
fs.writeFileSync(new URL('./goalie-episodes.csv',import.meta.url),rows.map(r=>r.join(',')).join('\r\n')+'\r\n','utf8');
console.log('PASS',checked,'mirror and probability cases,',rows.length-1,'named examples, 4 rejected invalid inputs');
