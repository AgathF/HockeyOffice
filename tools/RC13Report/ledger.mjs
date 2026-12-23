// Independent cash composition from career.xml, by club and fiscal year.
// Usage: node ledger.mjs Matrix13 fresh-output Aggregate/K1 [Aggregate/K2 ...]
import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
import {resolve,join} from 'node:path';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import {books} from './books.mjs';

const [matrix,out,...runs]=process.argv.slice(2).map(p=>resolve(p));
assert(runs.length>0&&runs.length<=9&&!existsSync(out));
const text=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'').trimEnd();
const readJSON=p=>JSON.parse(text(p));
const sha=buf=>createHash('sha256').update(buf).digest('hex');
const cfg=readJSON(join(matrix,'matrix.json'));
assert.equal(cfg.accept,'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe');
assert.equal(cfg.pin.checks,'9248975de479b9c2770b8516b1cb4fff60a39247');
const csv=(dir,file)=>{
  const split=line=>line.slice(1,-1).split('","').map(x=>x.replaceAll('""','"'));
  const [head,...rows]=text(join(dir,file+'.csv')).split(/\r?\n/).map(split);
  return rows.map(a=>{
    assert.equal(a.length,head.length);
    return Object.fromEntries(head.map((k,i)=>[k,a[i]]));
  });
};
const tables={Entries:[],Debt:[]},seen=new Set();
const total=(list,field)=>Math.round(10*list.reduce((v,r)=>v+Number(r[field]),0))/10;
const near=(x,y)=>assert(Math.abs(x-y)<0.001,x+' vs '+y);
const amount=x=>Math.round(x*10)/10;
for(const root of runs){
  const summary=readJSON(join(root,'summary.json')),id=summary.career;
  assert(!seen.has(id)&&cfg.plans.some(p=>p.id===id));seen.add(id);
  assert.equal(summary.game,cfg.accept);assert.equal(summary.checks,cfg.pin.checks);
  assert.equal(summary.kind,'original');assert.equal(summary.mode,'delegated');
  const finance=csv(root,'finance'), points=csv(root,'points');
  const legs=new Map(),cuts=new Map(Array.from({length:84},(_,t)=>[t,new Map()]));
  const opening=readJSON(join(matrix,id,'run.json'));
  assert.equal(opening.kind,'original');
  assert.deepEqual(opening.conf.pin,cfg.pin);
  assert.deepEqual(opening.conf.plan,cfg.plans.find(p=>p.id===id));
  let lastDir,link='root',prev=-1,days=0;
  for(const p of points){
    assert(/^segment-\d{5}$/.test(p.segment)&&/^\d{1,4}$/.test(p.day));
    lastDir=join(matrix,id,p.segment,'day-'+p.day.padStart(5,'0'));
    const bytes=readFileSync(join(lastDir,'seal')),fields=bytes.toString().trimEnd().split(';');
    assert.equal(fields[2],link);assert.equal(+fields[3],prev);
    assert.equal(+fields[4],+p.day);assert.equal(fields[6],p.sha256);
    link=sha(bytes);prev=+p.day;
    const rows=readFileSync(join(lastDir,'rows.csv'));assert.equal(sha(rows),fields[7]);
    for(const line of rows.toString().split(/\r?\n/)){
      if(line.startsWith('cash;')){
        const v=line.split(';');
        const byYear=cuts.get(+v[2]);
        byYear.set(+v[29],+v[30]);days++;
      }else if(line.startsWith('roster;')){
        const [,n,team,lg]=line.split(';',4);
        const dt=new Date(Date.UTC(2026,7,1+(+n)));
        if(dt.getUTCMonth()===7&&dt.getUTCDate()===1)legs.set(team+'/'+dt.getUTCFullYear(),lg);
      }
    }
  }
  assert.equal(prev,summary.days);assert.equal(days,84*(summary.days+1));assert.equal(points.length,summary.points);
  const index=new Map([...cuts].map(([t,map])=>[t,[...map].map(([year,end])=>({year,end}))]));
  const entries=await books(join(lastDir,'slot.xml'),points.at(-1).sha256,index,finance);
  assert.equal(entries.length,finance.length);
  for(const [t] of cuts){
    const fs=finance.filter(f=>+f.slot===t);
    const items=entries.filter(b=>b.slot===t);
    const final=fs.at(-1),club=final.club;
    assert.equal(fs.length,items.length);
    for(const [i,b] of items.entries()){
      const f=fs[i];
      assert.equal(+f.year,b.year);assert.equal(f.club,b.club);
      const lg=legs.get(t+'/'+f.year);assert(lg);
      const nonPayroll=amount(f.expenses-b.Salary-b.Interest);
      const beforeInterest=amount(f.income-nonPayroll-f.due-f.repaid);
      near(beforeInterest-b.Interest,+f.adjusted);
      const inflows=amount(+f.income-b.Founder-b.Region-b.League);
      tables.Entries.push({id,competition:lg,...b,cash:f.cash,opening:f.opening,overdue:f.overdue,
        income:f.income,expenses:f.expenses,otherIncomeInclSales:inflows,costsExWagesInterest:nonPayroll,
        adjustedBeforeInterest:beforeInterest,adjusted:f.adjusted});
    }
    const interest=total(items,'Interest'),due=total(items,'Due73'),paid=total(items,'Salary');
    const net=total(fs,'adjusted'),openingCash=+fs[0].opening;
    near(due-paid,+final.overdue);
    near(openingCash+net+total(fs,'aid')+total(fs,'borrowed'),final.cash-final.overdue);
    const full=fs.filter(f=>f.coverage==='full');
    tables.Debt.push({id,club,currency:final.currency,through:summary.through,full:full.length,
      due,paid,unpaid:final.overdue,yearsWithNoPay:full.filter(f=>+f.due>0&&+f.paid===0).length,
      openingCash,finalCash:final.cash,principal:final.principalDebt,netDebt:final.netDebt,
      regularFounderAndFarm:total(items,'Founder'),region:total(items,'Region'),league:total(items,'League'),
      aid:total(fs,'aid'),borrowed:total(fs,'borrowed'),interest,adjusted:net,
      beforeInterest:amount(net+interest),interestFirst:full.length?items[0].Interest:'',
      interestLast:full.length?items[full.length-1].Interest:'',entries:total(items,'entries')});
  }
  console.log(id,summary.through,entries.length,'club-years incl. partial',total(entries,'entries'),'journal entries checked');
}
mkdirSync(out);
const enc=x=>'"'+String(x).replaceAll('"','""')+'"';
for(const [name,rows] of Object.entries(tables)){
  assert(rows.length>0);
  const cols=Object.keys(rows[0]);
  assert.equal(new Set(cols.map(k=>k.toLowerCase())).size,cols.length);
  const lines=[cols,...rows.map(r=>Object.values(r))];
  writeFileSync(join(out,name+'.csv'),lines.map(row=>row.map(enc).join(',')).join('\n')+'\n',{flag:'wx'});
}
