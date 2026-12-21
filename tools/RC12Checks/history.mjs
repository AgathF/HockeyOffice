// Read-only exercise on already collected observations. Never import an old world.
import fs from 'node:fs';
import { join } from 'node:path';
import assert from 'node:assert/strict';
import { read, write, plans, august, date } from './store.mjs';

export const sum = xs=>xs.reduce((a,b)=>a+b,0);
export const median = xs=>{
  const a=xs.slice().sort((x,y)=>x-y),i=Math.floor(a.length/2);
  return a.length?(a[i]+a[a.length-1-i])/2:null;
};
export const p95 = xs=>xs.slice().sort((x,y)=>x-y)[Math.ceil(xs.length*.95)-1]??null;
export function coverage(y,days) {
  const keys=new Set(days),first=august(y)+1,last=august(y+1);
  const missing=[];
  for(let d=first;d<=last;d++)if(!keys.has(d))missing.push(d);
  return {count:keys.size,missing:missing.length,firstGap:missing[0],duplicates:days.length-keys.size,
    complete:days.length===keys.size && !missing.length && keys.size===last-first+1};
}
export function csv(dir,name,header,rows) {
  const escape=x=>'"'+String(x??'').replaceAll('"','""')+'"';
  const lines=[header.split(' '),...rows].map(r=>r.map(escape).join(','));
  fs.writeFileSync(join(dir,name+'.csv'),'\uFEFF'+lines.join('\r\n')+'\r\n',{flag:'wx'});
}
const lines=p=>fs.existsSync(p)?read(p).split(/\r?\n/).filter(Boolean):[];
function finance11(root) {
  const month=lines(join(root,'Comparison-RC11.csv')).slice(1).map(s=>s.split(','));
  const commerce=lines(join(root,'Commerce-RC11.csv')).slice(1).map(s=>s.split(','));
  const seen=new Set(),last=new Map();
  for(const [fixture,t,unit,period,mode,...v] of month) {
    const k=[fixture,t,mode].join('/'),id=k+'/'+period;
    assert(!seen.has(id),'Duplicate RC11 '+id);
    seen.add(id);
    assert(['RUB','USD'].includes(unit));
    const scale=unit==='USD'?10000000:1000000;
    const [opening,old,due,paid,cash,debt,net,aid]=v.slice(0,8).map(x=>Math.round(Number(x)*scale));
    assert.equal(old+due-paid,debt,id);
    assert.equal(cash-opening-debt+old-aid,net,id);
    if(last.has(k)){
      const prev=last.get(k);
      assert(prev.cash===opening && prev.debt===old && prev.next===period,'RC11 gap '+id);
    }
    const next=new Date(Date.UTC(+period.slice(0,4),+period.slice(5),1)).toISOString().slice(0,7);
    last.set(k,{cash,debt,next});
  }
  assert.equal(month.length,222);
  assert.equal(commerce.length,18);
  const controls=commerce.filter(x=>x[0]==='1');
  for(const [mode,dt,contracts,ticket,partner,stock,merch,,,arrears] of commerce) {
    const key=mode+'/'+dt;
    assert(!seen.has(key),'Duplicate RC11 commerce');
    seen.add(key);
    assert.equal(+arrears,0);
    if(mode==='0')assert([contracts,partner,stock,merch].every(x=>+x===0));
    else {
      assert(+contracts===4 && +ticket===1650 && +stock>0 && +merch>0);
      assert.deepEqual(commerce.find(x=>x[0]==='2' && x[1]===dt).slice(1),
        controls.find(x=>x[1]===dt).slice(1));
    }
  }
  return {months:month.length,commerce:commerce.length,series:last.size};
}
export function history(dir,old,finance) {
  const rows=[],interrupted=[],seen=new Set(),daily=[],years=[],keys=new Map();
  for(const batch of fs.readdirSync(old).filter(n=>/^run[A-Z]$/.test(n)).sort())for(const p of plans){
    const base=join(old,batch,p.id),args=lines(join(base,'config.txt'));
    if(!args.length)continue;
    assert(+args[1]===p.seed && args[2]===p.club && +args[3]===p.dynamic,'Wrong RC9 config '+base);
    const intervention=args[6] || 'none',days=new Map();
    for(const line of lines(join(base,'daily.csv'))){
      const [y,d,ms]=line.split(';').map(Number);
      assert(Number.isFinite(ms) && ms>0);
      if(!days.has(y))days.set(y,[]);
      days.get(y).push(d);
    }
    const t=lines(join(base,'timing.csv')).map(s=>s.split(';').map(Number));
    for(const [y,to,n,sec,med,tail95,edge,wr,rd,size,rss,peak] of t) {
      assert(to===august(y+1) && n>0 && n<=to-august(y));
      const key=p.id+'/'+y;
      const duplicate=seen.has(key);
      const measured=days.get(y)?.length?coverage(y,days.get(y)):
        coverage(y,Array.from({length:n},(_,i)=>to-n+1+i));
      const full=measured.complete && n===to-august(y);
      if(duplicate)keys.get(key).ambiguous=true;
      const value={y,n,sec,wr,rd,size,peak,full,intervention,ambiguous:duplicate};
      if(!duplicate)keys.set(key,value);
      rows.push([batch,p.id,y,intervention,duplicate,full,n,measured.missing,measured.duplicates,sec,med,tail95,edge,wr,rd,size,rss,peak]);
      seen.add(key);
    }
    for(const [y,ds] of days) {
      const m=coverage(y,ds);
      daily.push([batch,p.id,y,intervention,m.count,m.missing,m.duplicates,m.complete]);
    }
    const progress=lines(join(base,'progress.log'));
    const issue=progress.find(x=>x.includes(' registration '));
    const tail=progress.filter(x=>x.includes('Z ')).at(-1) || '';
    if(issue || !tail.includes(' validated '))
      interrupted.push([batch,p.id,intervention,(issue||tail).split('Z ')[1]?.slice(0,10),issue?'registration':'unsealed end',
        (issue||'').split(' registration ')[1]||'']);
  }
  const reliable=[...keys.values()].filter(x=>x.full && !x.ambiguous && x.intervention==='none');
  for(const y of [...new Set(reliable.map(x=>x.y))].sort()) {
    const a=reliable.filter(x=>x.y===y);
    years.push([y,a.length,...['sec','wr','rd','size','peak'].map(k=>median(a.map(x=>x[k])))]);
  }
  const series=Array.from({length:365},(_,i)=>i+1);
  const damaged=coverage(2026,[...series.slice(0,11),11,...series.slice(12)]);
  assert(damaged.duplicates===1 && damaged.missing===1 && damaged.firstGap===12 && !damaged.complete);
  assert(coverage(2026,series).complete);
  assert(rows.some(r=>r[1]==='N3' && r[2]===2027 && !r[5] && r[6]===110 && r[7]===256));
  assert(rows.some(r=>r[1]==='N2' && r[4]));
  assert(interrupted.some(r=>r[1]==='N2' && r[3]==='2030-09-28' && r[4]==='registration'));
  assert(interrupted.some(r=>r[1]==='N2' && r[2]==='summer'));
  const summary={source:'RC9 and RC11 fixtures only',timings:rows.length,unique:seen.size,
    duplicateRows:rows.length-seen.size,partial:rows.filter(x=>!x[5]).length,
    comparableCoverage:reliable.length,interrupted:interrupted.length,
    gapAndDuplicateRejected:true,rc11:finance11(finance)};
  fs.mkdirSync(dir);
  csv(dir,'timing','batch run season intervention duplicate full days missing repeated advance_s median_ms p95_ms boundary_ms write_s read_s bytes rss peak',rows);
  csv(dir,'daily','batch run season intervention days missing repeated full',daily);
  csv(dir,'interruptions','batch run intervention date type reason',interrupted);
  csv(dir,'medians','season runs advance_s write_s read_s bytes peak',years);
  write(join(dir,'summary.json'),summary);
  console.log(summary);
  console.table(years);
  return summary;
}
