import {csv,write,by,type,txt} from './io.mjs';
import {registry,skills,weights,rating,migrate,round,clamp} from './model.mjs';
import assert from 'node:assert/strict';
const sigmoid=x=>1/(1+Math.exp(-x)),logit=p=>Math.log(p/(1-p));
const seed=7341,N=50000;
function rng(seed){let state=seed;return ()=>((state=(Math.imul(state,1664525)+1013904223)>>>0)/4294967296)}
function tests(){
 let out=[];
 for(let s of skills){
 let base=({choice:.31,execution:.68,state:.20})[s.stage];
 if(+s.direction<0)base=.14;
 function p(x,active){return sigmoid(logit(base)+Number(active)*s.direction*s.beta*clamp((x-75)/10,-3,3))}
 let r=rng(seed),lo=0,hi=0;
 for(let i=0;i<N;i++){let u=r();lo+=u<p(70,true);hi+=u<p(80,true)}
 assert.ok(s.direction*(hi-lo)>0);assert.equal(p(80,false),p(70,false));assert.ok(p(1,true)>0&&p(99,true)<1);
 out.push({key:s.key,stage:s.stage,context:s.context,metric:s.metric,seed,n:N,p70:round(p(70,true),6),p80:round(p(80,true),6),sim70:lo/N,sim80:hi/N,delta_pp:round(100*(hi-lo)/N,4),unrelated_delta:p(80,false)-p(70,false)})
 }
 write('paired-skills.csv',out)
}
tests();
let old=csv('legacy.csv');
for(let p of old){
 let before=JSON.stringify(p),q=migrate(p),r=migrate(JSON.parse(JSON.stringify(q)));
 assert.deepEqual(r,q);assert.equal(JSON.stringify(p),before);assert.equal(p.id,r.id);assert.equal(p.a0,r.a0)
}
let bad=migrate(old[0]);bad.skills.dribbling=100;assert.throws(()=>migrate(bad));assert.throws(()=>migrate({schema:2}));
const z=x=>clamp((x-75)/10,-3,3);
const event=(k,v)=>+registry[k].beta*z(v);
const sign=(hand,side)=>hand&&side?(hand===side?1:-1):0;
// All lambda effects are experimental. A neutral switch controls the geometry module only.
function trial({side='L',hand='L',fit=3,lambda=0,sourceSide='R',dot='L',target='R',catches='L',glove=85,blocker=70}){
 const board=lambda*sign(hand,side),inside=-board,setup=sourceSide!==side?inside:0;
 const knownFit=fit===''?0:({3:0,2:-.04,1:-.10,0:-.24})[fit];
 const choice=sigmoid(logit(.62)+.08*board+knownFit);
 const reception=sigmoid(logit(.82)+.07*board);
 const exit=sigmoid(logit(.76)+.04*board);
 const pass=sigmoid(logit(.78)+.04*inside);
 const one=sigmoid(logit(.35)+.12*setup+knownFit);
 const accuracy=sigmoid(logit(.56)+.035*setup);
 const pick=sigmoid(logit(.13)+.03*inside);
 const back=sigmoid(logit(.5)+.12*lambda*sign(hand,dot));
 const won=.5,own=won*(.88*back+.69*(1-back))+(1-won)*.12;
 // target expressed in the shooter's frame. Convert to the keeper's frame once.
 const saveTerm=target===catches?event('g_blocker',blocker):event('g_glove',glove);
 const score=sigmoid(logit(.12)-saveTerm);
 return {carry_choice:choice,clean_exit:choice*reception*exit,board_loss:choice*(1-reception),intercept:pick,one_timer:pass*one,on_net:pass*one*accuracy,danger_xg:pass*one*accuracy*.12,goal:pass*one*accuracy*score,faceoff_win:won,control_after_draw:own}
}
let experiments=[];
const flip=x=>x==='L'?'R':'L';
let cases=[
 ['off',{}],['off_swap',{hand:'R'}],['base',{lambda:1}],['hand_only',{lambda:1,hand:'R'}],['flank_only',{lambda:1,side:'R'}],['catch_only',{lambda:1,catches:'R'}],['unfamiliar',{lambda:1,fit:0}],['versatile',{lambda:1,fit:2}],['unknown_role_and_hand',{hand:'',fit:'',lambda:1}],['mirror',{lambda:1,hand:'R',side:'R',dot:'R',sourceSide:'L',target:'L',catches:'R'}]];
for(let [tag,options] of cases){
 let a=trial(options),r=rng(seed),sum=Object.fromEntries(Object.keys(a).map(k=>[k,0]));
 for(let i=0;i<N;i++)for(let k in a)sum[k]+=r()<a[k];
 for(let k in a)experiments.push({scenario:tag,metric:k,seed,n:N,expected:round(a[k],7),sample:sum[k]/N})
}
assert.deepEqual(trial(cases[2][1]),trial(cases.at(-1)[1]));assert.deepEqual(trial({}),trial({hand:'R'}));assert.deepEqual(trial({}),trial(cases[8][1]));
assert.equal(trial({}).danger_xg,trial({catches:'R'}).danger_xg);
assert.notEqual(trial({}).goal,trial({catches:'R'}).goal);
assert.equal(trial({}).faceoff_win,trial({hand:'R',lambda:1}).faceoff_win);
write('paired-geometry.csv',experiments);
const ids=by(csv('players.csv'),'player_id'),f=by(csv('position-fit.csv'),'player_id'),rt=by(csv('ratings.csv'),'player_id');
function permutations(a){return a.length===0?[[]]:a.flatMap((v,i)=>permutations(a.filter((_,j)=>j!==i)).map(rest=>[v,...rest]))}
const slots=['LW','C','RW','LD','RD'];
let five=['ata','aim','plotnikov','sev','zaitsev'];
let styles={EV:['wing','C','wing','D','D'],PP:['finisher','PP','finisher','point','PP'],PK:['PK',null,'PK','shutdown','PK']};
function slotScore(row,slot,role,scenario,lambda,mix){
 let side=slot[0],value=+rt[row.id][role],fam=row[slot];
 let habit=fam===''?0:[-8,-2,-.6,0][+fam];
 let geo=slot==='C'?0:lambda*sign(row.shoots,side)*(scenario==='PP'?-.9:scenario==='PK'?.55:.35);
 return .85*value+.15*(+rt[row.id][mix])+habit+geo
}
let combos=[];
for(let scenario in styles)for(let change of ['base','swap_wings','swap_D','switch_one','two_left','two_right','unfamiliar','versatile','lock_left'])for(let lambda of [0,1]){
 let rows=five.map(id=>({...f[id],id}));if(change==='switch_one')rows[0].shoots=flip(rows[0].shoots);
 if(change==='two_left'||change==='two_right')for(let r of rows.slice(3))r.shoots=change==='two_left'?'L':'R';
 if(change==='unfamiliar')rows[0].LW=0;
 if(change==='versatile')rows[0].LW=rows[0].RW=3;
 let alternatives=[];
 for(let fw of permutations(rows.slice(0,3)))for(let def of permutations(rows.slice(3))){
 let order=[...fw,...def];if(change==='lock_left'&&order[0].id!=='ata')continue;
 let score=0;for(let i=0;i<5;i++)if(styles[scenario][i])score+=slotScore(order[i],slots[i],styles[scenario][i],scenario,lambda,scenario==='PK'?'shutdown':'transition');
 let taker=scenario==='PK'?[order[0],order[2]].sort((a,b)=>+rt[b.id].C-rt[a.id].C)[0]:order[1];
 if(scenario==='PK')score+=.1*(rt[taker.id].C-75);
 let fixed=rows.slice();if(change==='swap_wings')[fixed[0],fixed[2]]=[fixed[2],fixed[0]];
 if(change==='swap_D')[fixed[3],fixed[4]]=[fixed[4],fixed[3]];
 let metrics={};for(let ix of [0,2,3,4]){
 let row=order[ix],side=slots[ix][0],x=trial({side,sourceSide:flip(side),hand:row.shoots,fit:row[slots[ix]],lambda});
 for(let k of ['clean_exit','board_loss','one_timer','danger_xg','control_after_draw'])metrics[k]=(metrics[k]||0)+x[k]/4
 }
 metrics.control_after_draw=trial({hand:taker.shoots,lambda}).control_after_draw;
 alternatives.push({scenario,change,lambda,...Object.fromEntries(slots.map((k,i)=>[k,styles[scenario][i]?order[i].id:''])),draw_taker:taker.id,...Object.fromEntries(Object.entries(metrics).map(([k,v])=>[k,round(v,6)])),score:round(score,4),fixed:Number(order.every((r,i)=>r===fixed[i]))})
 }
 alternatives.sort((a,b)=>b.score-a.score);alternatives.forEach((v,i)=>combos.push({...v,rank:i+1}))
}
write('line-experiments.csv',combos);
assert.ok(combos.filter(x=>x.change==='lock_left').every(x=>x.LW==='ata'));
for(let s in styles)for(let change of ['two_left','two_right'])for(let row of combos.filter(x=>x.scenario===s&&x.change===change&&x.lambda)){
 let swapped=combos.find(x=>x.scenario===s&&x.change===change&&x.lambda&&row.LW===x.LW&&row.RW===x.RW&&row.LD===x.RD);
 let original=combos.find(x=>x.scenario===s&&x.change===change&&!x.lambda&&row.LW===x.LW&&row.RW===x.RW&&row.LD===x.LD);
 let origSwap=combos.find(x=>x.scenario===s&&x.change===change&&!x.lambda&&row.LW===x.LW&&row.RW===x.RW&&row.LD===x.RD);
 assert.ok(Math.abs((swapped.score-row.score)-(origSwap.score-original.score))<.001)
}
let values=[];
for(let r of csv('same-overall.csv'))for(let role of ['PP','PK','shutdown','finisher'])for(let n of [0,6,36]){
 let observed=+r[role],baseline=74,noise=10/Math.sqrt(1+n/4),scout=baseline+(observed-baseline)*n/(n+6),A=28,minutes=800,alternatives=3,contract=1.5;
 let sporting=(scout-72)*minutes/1000,age=clamp(1-.02*(A-27),.75,1.10),scarcity=1+.15/(1+alternatives);
 let bid=(sporting-.25*noise)*age*scarcity-contract;
 values.push({id:r.player_id,role,ovr:r.ovr,observations:n,observed_mean:round(scout),lo:round(clamp(scout-1.64*noise)),hi:round(clamp(scout+1.64*noise)),value_index:round(bid),contract_cost_index:contract})
}
write('scout-value.csv',values);
const a=combos.filter(x=>x.rank===1&&x.change==='base');
console.log(old.length,'migrations,',skills.length,'paired skill checks,',experiments.length,'geometry probes,',combos.length,'line combinations');console.table(a)
