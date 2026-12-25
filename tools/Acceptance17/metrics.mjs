import fs from 'node:fs';
import {join,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {digest,json,read} from '../RC12Checks/store.mjs';

const seeds=[42191,71473,99017,183221,284113,375019,74699,186581];
const teams=Array.from({length:21},(_,i)=>i+1);
const kinds=['обмен','переход','свободный агент'];
const count=(a,f)=>a.filter(f).length;
const unique=a=>new Set(a).size;
const avg=a=>a.length?+(a.reduce((s,n)=>s+n,0)/a.length).toFixed(4):'';
const distinct=a=>[...new Set(a)].sort();
const key=(...x)=>x.join('|');
function group(a,fn){
  const res=new Map();
  for(const x of a){const k=fn(x);if(!res.has(k))res.set(k,[]);res.get(k).push(x);}
  return res;
}
function csv(out,name,data){
  if(!data.length)return;
  const cols=Object.keys(data[0]);
  const fmt=x=>'"'+String(x??'').replaceAll('"','""')+'"';
  const lines=[cols.join(','),...data.map(obj=>cols.map(k=>fmt(obj[k])).join(','))];
  fs.writeFileSync(join(out,name+'.csv'),lines.join('\n')+'\n');
}
function load(path,world){
  const lines=read(join(path,'observed.csv')).split(/\r?\n/).map(x=>x.split(';'));
  const all=type=>lines.filter(x=>x[0]===type);
  assert.deepEqual(all('world').map(x=>+x[1]),Array.from({length:22},(_,i)=>i));
  assert(all('world').every(x=>x[2]==='0'&&+x[3]===world&&x.slice(4,7).every(v=>v==='False')));
  const names=Object.fromEntries(all('name').map(x=>[x[2],x[3]]));
  const origin=new Set(all('origin').map(x=>x[2]));
  const extras=group(all('extra'),x=>x[2]);
  const events=all('deal').map(x=>{
    const [,seen,day,id,kind,b,s,main,other,fee,wage,sign,end,label,returnName]=x;
    const buyer=+b,seller=+s;
    const assets=new Map();
    function asset(type,reverse,player,name){
      if(!player)return;
      const to=reverse?seller:buyer,from=reverse?buyer:seller;
      assets.set(key(type,from,to,player),{world,type,to,from,player,name,known:origin.has(player),reverse});
    }
    asset(kind==='права НХЛ'?'права':'игрок',false,main,label);
    asset('игрок',true,other,returnName);
    for(const z of extras.get(id)??[])asset(z[3],z[4]==='True',z[5],z[6]);
    const signature=key(kind,buyer,seller,fee,...[...assets.keys()].sort());
    return {world,day:+day,seen:+seen,id,kind,buyer,seller,main,label,fee:+fee,wage:+wage,sign:+sign,end:+end,
      cashDelta:+x[16]-x[15],payDelta:+x[22]-x[21],forecast:+x[18],signature,assets:[...assets.values()]};
  });
  assert.equal(unique(events.map(x=>x.id)),events.length);
  const narrow=events.filter(d=>teams.includes(d.buyer)&&kinds.includes(d.kind));
  const allDeals=events.filter(d=>kinds.includes(d.kind)&&d.assets.some(a=>teams.includes(a.to)));
  const got=allDeals.flatMap(d=>d.assets.filter(a=>teams.includes(a.to)&&a.type==='игрок'));
  const trace=read(join(path,'local.csv')).split(/\r?\n/).map(x=>x.split(' · '));
  const club=teams.map(t=>{
    const mine=events.filter(d=>d.buyer===t);
    const plan=all('plan').filter(x=>+x[2]===t);
    assert.equal(plan.length,22);
    const final=plan.at(-1), choices=trace.filter(x=>x[1]===names[t]).map(x=>x[2]??'');
    const active=group(all('player').filter(x=>+x[2]===t&&+x[7]<=+x[1]),x=>+x[1]);
    const short=Array.from({length:21},(_,i)=>active.get(i+1)??[]).map(rows=>
      ['Вратарь','Защитник','Нападающий'].map((role,i)=>Math.max(0,[2,6,12][i]-count(rows,p=>p[4]===role))));
    return {world,team:t,club:names[t],course:final[3],changes:count(plan,(x,i)=>i>1&&x[3]!==plan[i-1][3]),
      visits:count(plan,x=>x[1]===x[4]),choices:count(choices,s=>s.startsWith('выбор ')),
      keep:count(choices,s=>s.startsWith('выбор состав')),wait:count(choices,s=>s.startsWith('выбор ждать')),
      bidSeen:unique(all('bid').filter(x=>+x[2]===t).map(x=>x.slice(3).join('|'))),
      cutSignals:count(choices,s=>/^(отказ от |покупка |при проверке условий)/.test(s)),
      trades:count(mine,d=>d.kind===kinds[0]),buys:count(mine,d=>d.kind===kinds[1]),free:count(mine,d=>d.kind===kinds[2]),
      call:count(mine,d=>d.kind==='вызов'),graduate:count(mine,d=>d.kind==='выпуск МХЛ'),
      rights:count(mine,d=>d.kind.includes('права')),extension:count(mine,d=>d.kind==='продление'),
      returns:count(got,a=>a.to===t&&a.reverse),players:unique(got.filter(a=>a.to===t).map(a=>a.player)),
      shortGK:count(short,r=>r[0]>0),shortD:count(short,r=>r[1]>0),shortF:count(short,r=>r[2]>0),
      gm:final[7]};
  });
  return {world,events,narrow,got,club,names,origin};
}
function stats(label,rows){
  const g=group(rows,d=>d.main);
  const top3=[...g.values()].map(a=>a.length).sort((a,b)=>b-a).slice(0,3).reduce((s,n)=>s+n,0);
  return {sample:label,n:rows.length,unique:g.size,top3,share:rows.length?+(top3/rows.length).toFixed(4):'',
    trades:count(rows,d=>d.kind===kinds[0]),buys:count(rows,d=>d.kind===kinds[1]),free:count(rows,d=>d.kind===kinds[2])};
}
function summarize(path,out){
  fs.mkdirSync(out,{recursive:true});
  const binding=json(join(path,'bound.json')),runs=json(join(path,'short.json'));
  assert.deepEqual(runs.map(r=>r.id),seeds.map(String).concat('repeat','reload'));
  assert.equal(runs[8].hash,runs[0].hash);assert.equal(runs[9].hash,runs[0].hash);
  assert.equal(runs[8].log,runs[0].log);
  for(const r of runs){
    assert.equal(digest(join(r.path,'observed.csv')),r.hash);
    assert.equal(digest(join(r.path,'local.csv')),r.log);
  }
  const worlds=seeds.map((s,i)=>load(runs[i].path,s)), names=worlds[0].names;
  const events=worlds.flatMap(w=>w.events),rows=worlds.flatMap(w=>w.narrow),clubs=worlds.flatMap(w=>w.club);
  const full=rows.flatMap(d=>d.assets);
  const incoming=worlds.flatMap(w=>w.got);
  const common=p=>worlds.every(w=>w.origin.has(p));
  const aggregate=(list,scope)=>[...group(list,x=>x.player)].map(([player,a])=>{
    const byClub=[...group(a,x=>x.to)].map(([t,q])=>[names[t]??t,unique(q.map(x=>x.world))]).sort((a,b)=>b[1]-a[1]);
    return {scope,id:player,openingAll:+common(player),rows:a.length,worlds:unique(a.map(x=>x.world)),recipients:byClub.length,
      most:byClub[0][0],maxPair:byClub[0][1],pairs:byClub.map(p=>p.join('=')).join(' | ')};
  }).sort((a,b)=>b.worlds-a.worlds||b.rows-a.rows||a.id.localeCompare(b.id));
  const players=aggregate(rows.map(d=>({player:d.main,to:d.buyer,world:d.world})),'Player');
  const allPlayers=aggregate(full.filter(a=>a.type==='игрок'),'both');
  const combos=[...group(rows.filter(d=>d.kind==='обмен'),x=>x.signature)].map(([k,a])=>
    ({assetsAndFee:k,worlds:unique(a.map(d=>d.world)),rows:a.length})).sort((a,b)=>b.worlds-a.worlds);
  const similarities=teams.map(t=>{
    const sets=worlds.map(w=>new Set(w.got.filter(x=>x.to===t&&common(x.player)).map(x=>x.player)));
    const j=[],both=[];let empty=0;
    for(const [i,s] of sets.entries())for(const other of sets.slice(i+1)){
      const n=new Set([...s,...other]).size;
      if(n===0){empty++;continue;}
      const score=count([...s],p=>other.has(p))/n;
      j.push(score);if(s.size&&other.size)both.push(score);
    }
    const group=clubs.filter(c=>c.team===t);
    return {team:t,club:names[t],courses:distinct(group.map(c=>c.course)).join('|'),managerProfiles:unique(group.map(c=>c.gm)),
      activeWorlds:count(sets,s=>s.size>0),emptyPairs:empty,nonemptyUnion:j.length,jaccard:avg(j),bothActive:both.length,jaccardBoth:avg(both)};
  });
  const result={version:binding.version,game:binding.game,exe:binding.exe,checks:binding.checks,
    ...stats('Player',rows),bothAssets:full.length,bothPlayerIDs:allPlayers.length,allSidesToKHL:incoming.length,
    notCommon:count(full,x=>!common(x.player)),tradesRepeated:count(combos,x=>x.worlds>1),mostTrade:combos[0]?.worlds??0,
    coursesConstant:count(similarities,r=>!r.courses.includes('|')),gmVary:count(similarities,r=>r.managerProfiles>1),
    calls:clubs.reduce((s,c)=>s+c.call,0),graduates:clubs.reduce((s,c)=>s+c.graduate,0),
    noActivity:count(similarities,r=>!r.activeWorlds),preseasonDepthDays:clubs.reduce((s,c)=>s+c.shortGK+c.shortD+c.shortF,0),
    averageAdvanceMs:avg(runs.slice(0,8).map(r=>r.ms/21)),reverse:count(rows,(d,i)=>rows.slice(0,i).some(e=>e.world===d.world&&
      d.assets.some(a=>e.assets.some(b=>a.player===b.player&&a.to===b.from&&a.from===b.to))))};
  if(binding.version==='0.42.0-rc16-integration'){
    assert.deepEqual([result.n,result.unique,result.trades,result.buys,result.free,result.coursesConstant,result.calls,result.graduates],[60,15,40,19,1,21,6,1]);
    for(const p of ['sim100261','sim100141','nhl:8484170'])assert.equal(players.find(x=>x.id===p).worlds,8);
    assert.equal(unique(rows.filter(d=>d.main==='sim100023'&&d.buyer===7).map(d=>d.world)),5);
    assert.equal(similarities[10].courses,'Rebuild');assert.equal(similarities[15].courses,'Stable');
  }
  csv(out,'summary',[result]);
  csv(out,'worlds',worlds.map((w,i)=>({...stats(w.world,w.narrow),hash:runs[i].hash,ms:Math.round(runs[i].ms)})));
  csv(out,'clubs',clubs.map(({gm,...x})=>x));
  csv(out,'players',[...players,...allPlayers]);
  csv(out,'trades',combos);
  csv(out,'similarity',similarities);
  csv(out,'actions',[...group(events.filter(d=>teams.includes(d.buyer)),d=>d.kind)].map(([action,a])=>
    ({action,rows:a.length,worlds:unique(a.map(x=>x.world)),clubs:unique(a.map(x=>x.buyer))})));
  console.log(result);
  return worlds;
}
const [base,out,candidate]=process.argv.slice(2).map(x=>resolve(x));
const a=summarize(base,join(out,'RC16'));
if(candidate){
  const b=summarize(candidate,join(out,'RC17'));
  const paired=worlds=>worlds.flatMap((w,i)=>w.narrow.slice(0,Math.min(a[i].narrow.length,b[i].narrow.length)));
  csv(out,'sameVolume',[stats('RC16',paired(a)),stats('RC17',paired(b))]);
}
