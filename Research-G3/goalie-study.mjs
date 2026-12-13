// Standalone diagnostic for HockeyOffice 0.41.3. Never imported by the game.
// No 2026 observations are used to predict a 2025 season or to seed a career.
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import assert from 'node:assert/strict';
const here=fileURLToPath(new URL('.',import.meta.url));
const base=process.argv[2]||process.env.G3_BASE||path.join(here,'../HockeyOffice-Rolling');
function read(name) {
  const [header,...lines]=fs.readFileSync(path.join(base,name+'.csv'),'utf8').replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/);
  const fields=header.split(';');
  return lines.map(line=>{
    assert(!line.includes('"'),'unexpected quotes in '+name);
    const cells=line.split(';');
    assert.equal(fields.length,cells.length);
    return Object.fromEntries(fields.map((f,i)=>[f,cells[i]]));
  });
}
function write(name,rows) {
  const keys=Object.keys(rows[0]);
  const escape=v=>/[",\n\r]/.test(String(v??''))?'"'+String(v).replaceAll('"','""')+'"':String(v??'');
  fs.writeFileSync(path.join(here,name+'.csv'),keys.join(',')+'\r\n'+rows.map(row=>keys.map(k=>escape(row[k])).join(',')).join('\r\n')+'\r\n','utf8');
}
const key=(r,year=r.year)=>r.id+'|'+year;
function collect(items,history){
  const out=new Map(), seen=new Set();
  for(const item of items) {
    if(history ? item.stage!=='РЧ' : item.saves==='') continue;
    const r={...item,year:+item.season.slice(0,4)};
    const rowKey=key(r)+(history?'|'+r.club:'');
    assert(!seen.has(rowKey),'duplicate '+rowKey); seen.add(rowKey);
    for(const f of ['games','shots','saves','seconds']){
      assert(r[f]!==''&&Number.isFinite(+r[f])&&+r[f]>=0, f+' '+rowKey);
      r[f]=+r[f];
    }
    assert(r.shots>=r.saves&&r.shots>0);
    const v=out.get(key(r))||{...r,games:0,shots:0,saves:0,seconds:0,urls:[],clubs:[]};
    for(const f of ['games','shots','saves','seconds'])v[f]+=r[f];
    if(history){v.clubs.push(r.club);v.urls.push(r.source);}
    out.set(key(r),v);
  }
  return out;
}
const rates=collect(read('PlayerRates'),false),history=collect(read('GoalieHistory'),true);
const audit=[];
for(const id of [...new Set([...rates.values(),...history.values()].filter(r=>r.year===2025).map(r=>r.id))].sort()){
  const a=rates.get(id+'|2025'),b=history.get(id+'|2025');
  const status=!a?'missing_rates':!b?'missing_history':
    (a.shots!==b.shots||a.saves!==b.saves||a.games!==b.games)?'counts_mismatch':
    a.seconds!==b.seconds?'time_only':'agree';
  audit.push({player_id:id,season:'2025/26',as_of:'2026-12-13',scope:'regular',status,
    rates_source_id:a?.sourcePlayerId,rates_club:a?.sourceClub,rates_gp:a?.games,rates_shots:a?.shots,rates_saves:a?.saves,rates_seconds:a?.seconds,
    history_clubs:b?.clubs.join(' | '),history_gp:b?.games,history_shots:b?.shots,history_saves:b?.saves,history_seconds:b?.seconds,
    history_urls:b?[...new Set(b.urls)].join(' | '):'',history_to_rates_seconds:b&&a?.seconds?(b.seconds/a.seconds).toFixed(3):''});
}
write('goalie-discrepancies',audit);
console.log('cross-source counts',Object.keys(Object.groupBy(audit,r=>r.status)).map(k=>[k,audit.filter(r=>r.status===k).length]));
const sum=(a,f)=>a.reduce((s,x)=>s+f(x),0);
const valid=[];
function evaluate(source,data,first,last,minShots){
  const rows=[...data.values()];
  const pairs=[];
  for(let year=first;year<=last;year++){
    const train=rows.filter(r=>r.year===year);
    const m=sum(train,r=>r.saves)/sum(train,r=>r.shots);
    for(const a of train){
      const b=data.get(key(a,year+1));
      if(!b||a.shots<minShots||b.shots<minShots)continue;
      if(data===rates)assert.equal(a.sourcePlayerId,b.sourcePlayerId,'source identity mismatch '+key(a));
      pairs.push({id:a.id,a,b,m});
    }
  }
  const groups=Object.values(Object.groupBy(pairs,r=>r.id));
  const n=sum(pairs,r=>r.b.shots);
  function pred({a,m},k){return !Number.isFinite(k)?m:(a.saves+k*m)/(a.shots+k);}
  function error(r,k){return Math.abs(pred(r,k)*r.b.shots-r.b.saves);}
  for(const k of [Infinity,0,450,1500]){
    const mae=sum(pairs,r=>error(r,k))/n;
    const baseline=sum(pairs,r=>error(r,Infinity))/n;
    const brier=sum(pairs,r=>{const p=pred(r,k);return r.b.saves*(1-p)**2+(r.b.shots-r.b.saves)*p*p;})/n;
    const diff=groups.map(g=>[sum(g,r=>error(r,k)-error(r,Infinity)),sum(g,r=>r.b.shots)]);
    let state=313131;
    const deltas=[];
    for(let b=0;b<5000;b++){
      let num=0,den=0;
      for(let j=0;j<groups.length;j++){
        state=(Math.imul(state,1664525)+1013904223)>>>0;
        const [u,w]=diff[Math.floor(state*groups.length/4294967296)];
        num+=u;den+=w;
      }
      deltas.push(num/den);
    }
    deltas.sort((a,b)=>a-b);
    const pp=x=>(100*x).toFixed(5);
    valid.push({source,train_first:first,train_last:last,holdout:'next_season',min_shots_each:minShots,method:k===Infinity?'cohort_mean':k===0?'raw_sv':'shrink_'+k,
      ids:groups.length,pairs:pairs.length,test_shots:n,mae_pp:pp(mae),brier:brier.toFixed(7),delta_mae_pp:pp(mae-baseline),ci025_pp:pp(deltas[125]),ci975_pp:pp(deltas[4874])});
  }
}
for(const t of [1,200]) {
  evaluate('GoalieHistory',history,2019,2024,t);
  evaluate('PlayerRates',rates,2025,2025,t);
}
write('goalie-validation',valid);
console.table(valid);
