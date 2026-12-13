// Standalone check on the supplied 0.41.3 extract. No game code or saves needed.
// Predict the next snapshot, not the next season in its entirety.
import assert from 'node:assert/strict';
import {game, legacy, by, type, write, as_of} from './io.mjs';
const players=by(legacy), prev=game('PreviousRegular'), previous=by(prev);
const rates=game('PlayerRates').filter(r=>r.saves==='');
const key=r=>r.id+'|'+r.season;
assert.equal(new Set(rates.map(key)).size,rates.length);
assert.equal(Object.keys(previous).length,prev.length);
for(const r of rates){
  assert(['2025','2026'].includes(r.season));
  assert(['F','D'].includes(type(players[r.id])));
  assert(r.sourcePlayerId);
  for(const field of ['games','goals','shots','assists','hits','blocks','draws','drawsWon','minor','seconds']){
    assert(r[field]!=='' && Number.isInteger(+r[field]) && +r[field]>=0, key(r)+' '+field);
    r[field]=+r[field];
  }
  assert(r.drawsWon<=r.draws && r.goals<=r.shots && r.seconds>0 && r.games>0);
}
for(const g of Object.values(Object.groupBy(rates,r=>r.sourcePlayerId)))
  assert.equal(new Set(g.map(r=>r.id)).size,1,'External identity collision');
const train=rates.filter(r=>r.season==='2025'), dataset=by(train);
const holdout=by(rates.filter(r=>r.season==='2026'));
const audit=[];
for(const id of [...new Set([...Object.keys(dataset),...Object.keys(previous)])].sort()){
  const a=dataset[id],b=previous[id];
  const games=a && b && a.games!==+b.games;
  const stats=a && b && (a.goals!==+b.goals || a.assists!==+b.assists);
  const status=!a?'missing_rates':!b?'missing_previous':games&&stats?'games_and_scoring':games?'games_only':stats?'scoring_only':'agree';
  audit.push({player_id:id,season:'2025/26',as_of,status,rates_source_id:a?.sourcePlayerId,
    rates_club:a?.sourceClub,rates_gp:a?.games,rates_goals:a?.goals,rates_assists:a?.assists,
    previous_club:b?.club,previous_gp:b?.games,previous_goals:b?.goals,
    previous_assists:b?.assists,previous_url:b?.source});
}
write('skater-discrepancies.csv',audit);
const agreement=by(audit,'player_id');
console.log('cross-source counts',Object.entries(Object.groupBy(audit,r=>r.status)).map(([k,a])=>[k,a.length]));
const overlap=train.filter(a=>holdout[a.id]).map(a=>{
  const b=holdout[a.id]; assert.equal(a.sourcePlayerId,b.sourcePlayerId);
  return {a,b};
});
console.log('skaters 2025, 2026, overlap',train.length,Object.keys(holdout).length,overlap.length);
const sum=(list,f)=>list.reduce((v,r)=>v+f(r),0);
// Paired player bootstrap. One test row per ID. The 2025 reference population stays fixed.
function interval(rows){
  let state=100971;
  const deltas=[];
  for(let i=0;i<5000;i++){
    let up=0,down=0;
    for(let j=0;j<rows.length;j++){
      state=(Math.imul(state,1664525)+1013904223)>>>0;
      const {d,n}=rows[Math.floor(rows.length*state/4294967296)];
      up+=d; down+=n;
    }
    deltas.push(up/down);
  }
  deltas.sort((a,b)=>a-b);
  return [deltas[125],deltas[4874]];
}
const result=[];
const specs=[
  ['drawsWon','draws',80,100],['goals','shots',65,40],
  ['goals','minutes',360,150],['assists','minutes',360,150],
  ['shots','minutes',360,150],['blocks','minutes',360,150],
  ['hits','minutes',360,150],['minor','minutes',520,150]
];
for(const [field,den,k,minimum] of specs){
  const count=r=>den==='minutes'?r.seconds/60:r[den];
  const scale=den==='minutes'?60:100;
  const means={};
  for(const [role,g] of Object.entries(Object.groupBy(train,r=>type(players[r.id]))))
    means[role]=sum(g,r=>r[field])/sum(g,count);
  // Four draws from defenders do not support a separate prior. Pool the whole cohort on the dot.
  if(den==='draws') means.D=means.F=sum(train,r=>r[field])/sum(train,count);
  const mu=r=>means[type(players[r.id])];
  const pred=(r,w)=>Number.isFinite(w)?(r[field]+w*mu(r))/(count(r)+w):mu(r);
  const abs=({a,b},w)=>Math.abs(pred(a,w)*count(b)-b[field]);
  const fmt=x=>(x*scale).toFixed(5);
  for(const sample of ['all_positive','min_both','agreement_2025']){
    const pairs=overlap.filter(({a,b})=>count(a)>0 && count(b)>0
      && (sample!=='min_both' || Math.min(count(a),count(b))>=minimum)
      && (sample!=='agreement_2025' || agreement[a.id].status==='agree'));
    const exposure=sum(pairs,r=>count(r.b));
    const base=sum(pairs,r=>abs(r,Infinity))/exposure;
    for(const w of [Infinity,0,k,k*2]){
      const err=sum(pairs,r=>abs(r,w))/exposure;
      const [lo,hi]=interval(pairs.map(r=>({d:abs(r,w)-abs(r,Infinity),n:count(r.b)})));
      result.push({source:'PlayerRates',train_season:'2025/26',test_snapshot:'2026/27',as_of,
        event:field,denominator:den,unit:scale===100?'pp':'per_60',sample,
        min_each:sample==='min_both'?minimum:'>0',players:pairs.length,
        exposure_test:Number(exposure.toFixed(3)),events_test:sum(pairs,r=>r.b[field]),
        method:w===Infinity?(den==='draws'?'pooled_mean':'position_mean'):w===0?'raw':'shrink_'+w,
        prior_F:fmt(means.F),prior_D:fmt(means.D),weighted_mae:fmt(err),
        delta_vs_mean:fmt(err-base),ci025:fmt(lo),ci975:fmt(hi)});
    }
  }
}
write('skater-validation.csv', result);
console.table(result.filter(x=>x.sample==='all_positive').map(({event,denominator,players,method,weighted_mae,delta_vs_mean,ci025,ci975})=>({event,denominator,players,method,weighted_mae,delta_vs_mean,ci025,ci975})));
