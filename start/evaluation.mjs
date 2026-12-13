import {sum,sorted,dated,idx} from './util.mjs';
import {model,normalize,scales,rules,supports} from './model.mjs';
import assert from 'node:assert/strict';

export function evaluate(obs,vhl){
 const report=[],pairs=[];
 function score(split,league,key,unit,id,y,n,base,raw,smooth){
  assert(n>0&&[base,raw,smooth].every(Number.isFinite));
  const truth=y/n,scale=unit==='seconds'?3600:unit==='games'?1:100;
  const e=x=>Math.abs(x-truth)*scale;
  pairs.push({split,league,key,unit,id,y,n,base_abs:e(base),raw_abs:e(raw),smooth_abs:e(smooth)})
 }
 const train=obs.filter(r=>r.observed_on&&r.observed_on<'2026-03-01'),test=obs.filter(r=>r.observed_on>='2026-03-01'&&r.observed_on<'2026-07-01');
 const tests=Object.groupBy(test,x=>x.player_id+'|'+x.league);
 for(let a of model(train,'strict').calculations){
  let def=rules.find(d=>d.key===a.key);
  let rows=(tests[a.player_id+'|'+a.league]||[]).filter(r=>supports(r,def)&&r[def.num]!==''&&+r[a.unit]>0);
  let n=sum(rows,r=>+r[a.unit]);if(!n)continue;
  score('day_Mar-Jun_2026',a.league,a.key,a.unit,a.player_id,sum(rows,r=>+r[def.num]),n,a.mean,a.y/a.n,a.rate)
 }
 // Separate sensitivity test on name + position tokens. Not imported as identities or fitted inputs.
 const years=Object.groupBy(vhl,r=>r.year),old=years['2024/25'],now=years['2025/26'];
 assert.equal(old.length+now.length,vhl.length);
 const oldBy=Object.groupBy(old,r=>r.token),nowBy=Object.groupBy(now,r=>r.token);
 for(let def of [...rules.filter(x=>['faceoff','passing','aggression','shot_block'].includes(x.key)),{num:'saves',key:'save_pct_audit'}]){
  let unit=def.num==='wins'?'draws':def.num==='saves'?'shots':'seconds';
  for(let a of old){
   const b=nowBy[a.token]?.[0];if(!b||oldBy[a.token].length!==1||nowBy[a.token].length!==1||a[def.num]===''||b[def.num]==='')continue;
   if(+a[unit]<(unit==='shots'?100:scales[unit][0])||+b[unit]<=0)continue;
   let others=old.filter(r=>r.token!==a.token&&r.pos===a.pos&&+r[unit]>0&&r[def.num]!=='');
   let m=sum(others,r=>+r[def.num])/sum(others,r=>+r[unit]);if(!(m>0))continue;
   let smooth=unit==='shots'?(+a.saves+500*m)/(+a.shots+500):normalize(+a[def.num],+a[unit],m,unit,1).rate;
   score('VHL_24_to_25_name_role', 'VHL',def.key,unit,a.token,+b[def.num],+b[unit],m,+a[def.num]/+a[unit],smooth)
  }
 }
 for(let a of Object.values(Object.groupBy(pairs,r=>[r.split,r.league,r.key].join('|')))){
  const {split,league,key,unit}=a[0],mean=k=>+(sum(a,x=>x[k])/a.length).toFixed(5);
  report.push({split,league,key,n:a.length,unit:unit==='seconds'?'per_60':unit==='games'?'per_appearance':'percentage_points',
   base_mae:mean('base_abs'),raw_mae:mean('raw_abs'),smooth_mae:mean('smooth_abs'),delta_vs_base:+(mean('smooth_abs')-mean('base_abs')).toFixed(5)})
 }
 const withMetric=({key,...r})=>({...r,metric:key,key:key==='save_pct_audit'?'':key});
 return {report:sorted(report,'split','league','key').map(withMetric),pairs:sorted(pairs,'split','league','key','id').map(withMetric)}
}
