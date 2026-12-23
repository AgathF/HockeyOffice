// Supplement an existing collect export. No game calls, retries, or writes to the matrix.
// node diagnose.mjs Matrix13 Aggregate Export fresh-destination
import {readFileSync, mkdirSync, writeFileSync, existsSync} from 'node:fs';
import {join, resolve} from 'node:path';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import {books} from './books.mjs';

assert.equal(process.argv.length,6);
const [matrix,aggregate,source,out]=process.argv.slice(2).map(p=>resolve(p));
assert(!existsSync(out),'Choose a fresh output directory');
const read=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'').trimEnd();
const sha=b=>createHash('sha256').update(b).digest('hex');
const game='e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe';
const checks='9248975de479b9c2770b8516b1cb4fff60a39247';
const conf=JSON.parse(read(join(matrix,'matrix.json')));
assert.equal(conf.pin.game,game);
assert.equal(conf.accept,game);
assert.equal(conf.pin.checks,checks);
const date=d=>new Date(Date.UTC(2026,7,1+d)).toISOString().slice(0,10);
const stamp=(slot,day)=>slot+'/'+day;
const csv=(root,name,optional=false)=>{
  const path=join(root,name+'.csv');
  if(optional&&!existsSync(path))return [];
  const split=line=>line.slice(1,-1).split('","').map(v=>v.replaceAll('""','"'));
  const [header,...lines]=read(path).split(/\r?\n/).map(split);
  return lines.map(row=>{
    assert.equal(header.length,row.length,path);
    return Object.fromEntries(header.map((k,i)=>[k,row[i]]));
  });
};
const tables=new Map();
function add(name,row){
  if(!tables.has(name))tables.set(name,[]);
  const lines=tables.get(name);
  if(lines.length)assert.deepEqual(Object.keys(row),Object.keys(lines[0]));
  for(const [key,value] of Object.entries(row)){
    if(typeof value==='number')assert(Number.isFinite(value),key+' not finite');
    assert(value!==undefined,name+' '+key+' undefined');
  }
  lines.push(row);
}
const groups=(a,f)=>Object.entries(Object.groupBy(a,f));
const sum=(a,f)=>a.reduce((n,r)=>n+(+f(r)),0);
const pct=(a,b)=>b?Math.round(a/b*1e6)/1e4:'';
const fix=n=>Math.round(n*1e3)/1e3;
function quantile(a,p){
  if(!a.length)return '';
  const ns=a.toSorted((x,y)=>x-y);
  return fix(ns[Math.ceil(p*ns.length)-1]);
}
const data=name=>csv(source,name);
const careers=data('Careers'), clubs=data('Clubs'), finance=data('Finance'), risk=csv(source,'Limits',true);
const passedYears=new Set(data('Years').filter(x=>+x.verified).map(x=>x.id+'/'+x.year));
const pressures=new Map(), transitions=[], allPoints=[], allDays=[], allBoundaries=[];
const dateKey=year=>year+'-08-01';
const keyClubs=new Set(['K00','K01','V96','V99','V104','NWPG','NCHI','NVGK','NSJS']);
assert.equal(new Set(careers.map(c=>c.id)).size,careers.length);
for(const c of careers){
  const {id}=c;
  assert(conf.plans.some(p=>p.id===id&&p.seed===+c.seed&&p.dynamic===+c.dynamic));
  const root=join(aggregate,id);
  const summary=JSON.parse(read(join(root,'summary.json')));
  assert.equal(summary.game,game);assert.equal(summary.checks,checks);
  assert.equal(summary.kind,'original');assert.equal(summary.mode,'delegated');
  assert.equal(summary.days,+c.days);assert.equal(summary.through,c.through);
  const years=finance.filter(f=>f.id===id);
  const pointList=csv(root,'points');
  const bySlot=new Map(clubs.filter(r=>r.id===id).map(r=>[+r.slot,r]));
  assert.equal(bySlot.size,84);assert.equal(pointList.length,+c.points);
  assert.equal(+pointList.at(-1).day,+c.days);
  const cuts=new Map([0,41,44,82].map(t=>[t,new Map()]));
  const marks=[],daily=[],boundaries=[],debut=new Map(),weeks=new Map(),ir=new Map();
  const games=new Map(), controls=new Map(), lastCash=new Map();
  let slots=0,previous=-1,parent='root';
  for(const p of pointList){
    const d=+p.day;
    assert(/^segment-\d{5}$/.test(p.segment)&&Number.isInteger(d)&&d>=0&&d<=3653);
    const dir=join(matrix,id,p.segment,'day-'+String(d).padStart(5,'0'));
    const seal=readFileSync(join(dir,'seal'));
    const v=seal.toString().trim().split(';');
    assert.equal(v[2],parent);assert.equal(+v[3],previous);assert.equal(+v[4],d);
    assert.equal(v[6],p.sha256);assert.equal(v[5],p.status);
    const buf=readFileSync(join(dir,'rows.csv'));assert.equal(sha(buf),v[7]);
    parent=sha(seal);previous=d;
    for(const line of buf.toString().trimEnd().split(/\r?\n/)){
      const x=line.split(';'),n=+x[1],t=+x[2];
      if(x[0]==='day'){
        assert.equal(n,daily.length+1);
        daily.push(+x[3]);if(+x[5])boundaries.push(+x[3]);
      }else if(x[0]==='cash'){
        slots++;
        if(cuts.has(t))cuts.get(t).set(+x[29],+x[30]);
        const cash=+x[7], debt=+x[9], scale=+x[5];
        const prev=lastCash.get(t);
        if(prev?.debt>0&&prev.cash>0){
          const k=id+'/'+x[3];
          if(!pressures.has(k))pressures.set(k,{id,club:x[3],currency:x[4],days:0,home:0,
            paidNext:0,partialNext:0,noPayment:0,coveredNext:0,firstMiss:'',missCash:'',missDebt:''});
          const r=pressures.get(k);
          r.days++;r.home+=Number(games.get(stamp(t,n-1))?.home===t);
          const paid=+x[19];
          r.paidNext+=Number(paid>0);
          r.partialNext+=Number(paid>0&&paid<Math.min(prev.debt,prev.cash));
          r.coveredNext+=Number(paid>=Math.min(prev.debt,prev.cash));
          if(!paid){
            r.noPayment++;
            if(!r.firstMiss){r.firstMiss=date(n-1);r.missCash=prev.cash/scale;r.missDebt=prev.debt/scale}
          }
        }
        lastCash.set(t,{cash,debt});
        if(keyClubs.has(x[3])&&[0,1826,3653].includes(n)){
          marks.push({id,date:date(n),slot:t,club:x[3],currency:x[4],cash:cash/scale,credit:x[8]/scale,
            overdue:debt/scale,netDebt:(+x[8]+debt-cash)/scale,accrued:x[10]/scale});
        }
      }else if(x[0]==='game'){
        const g={home:+x[4],away:+x[5],stage:+x[3],technical:+x[8]};
        for(const slot of [g.home,g.away])games.set(stamp(slot,n),g);
      }else if(x[0]==='medical'){
        const now=x[3].split('|').filter(Boolean), old=ir.get(t)??[];
        const off=old.filter(v=>!now.includes(v)).length;
        if(off)weeks.set(stamp(t,n),off);
        ir.set(t,now);
      }else if(x[0]==='roster'){
        const r={day:n,slot:t,league:x[3],flags:x[18].split('|'),reg:Boolean(x[19]),recall:Boolean(x[20])};
        controls.set(stamp(t,n),r);
      }else if(x[0]==='ice'&&+x[9]>0&&passedYears.has(id+'/'+t)){
        if(!debut.has(x[5]))debut.set(x[5],new Map());
        const history=debut.get(x[5]);
        if(!history.has(x[3]))history.set(x[3],{year:t,age:+x[6],role:x[7],seconds:0});
        const entry=history.get(x[3]);
        if(t===entry.year)entry.seconds+=+x[9];
      }else if(x[0]==='change'){
        const club=bySlot.get(t);
        add('LeagueChanges',{id,date:date(n),club:club.club,name:club.name,from:x[3],to:x[4]});
      }
    }
  }
  assert.equal(slots,+c.rows);assert.equal(daily.length,+c.days);
  allDays.push(...daily);allBoundaries.push(...boundaries);allPoints.push(...pointList);
  performance(id,daily,boundaries,pointList);
  const last=pointList.at(-1);
  const slot=join(matrix,id,last.segment,'day-'+String(last.day).padStart(5,'0'),'slot.xml');
  const book=id==='K1'?data('Books').filter(x=>x.id===id):
    await books(slot,last.sha256,new Map([...cuts].map(([t,q])=>[t,[...q].map(([year,end])=>({year,end}))])),years);
  for(const m of marks){
    const y=+m.date.slice(0,4);
    const all=years.filter(f=>f.club===m.club&&+f.year<y);
    const entries=book.filter(b=>b.club===m.club&&+b.year<y);
    assert.equal(all.length,y-2026);assert(all.every(x=>x.coverage==='full'));
    assert.equal(entries.length,cuts.has(m.slot)?all.length:0);
    const tot=field=>fix(sum(all,f=>f[field]));
    const earned=field=>entries.length?fix(sum(entries,f=>f[field])):'';
    const owner=earned('Founder'),first=entries[0],end=entries.at(-1);
    add('Milestones',{...m,fullYears:all.length,priorJuly:all.at(-1)?.cash??'',
      due:tot('due'),paid:tot('paid'),adjusted:tot('adjusted'),aid:tot('aid'),borrowed:tot('borrowed'),
      founder:owner,founderFirst:first?.Founder??'',founderLast:end?.Founder??'',
      uplift:entries.length?fix(owner-first.Founder*entries.length):'',
      tickets:earned('Tickets'),salaryFirst:first?.Salary??'',salaryLast:end?.Salary??'',
      firstDelay:all.find(f=>+f.newDelays>0)?.firstDelayInCareer??''});
  }
  for(const [club,list] of groups(years.filter(f=>f.coverage==='full'),f=>f.club)){
    const a=bySlot.get(+list[0].slot);
    const debt=list.filter(x=>+x.daysLate>0);
    const sustained=debt.filter(x=>+x.adjusted<0);
    const crossed=debt.filter(x=>+x.overdue>0);
    const timing=debt.filter(x=>x.pattern==='timing');
    const rescue=debt.filter(x=>x.pattern==='funded');
    add('ClubYears',{id,club,name:a.name,currency:a.currency,full:list.length,late:debt.length,
      negativeWhenLate:sustained.length,endInArrears:crossed.length,timing:timing.length,
      funded:rescue.length,allYearLate:debt.filter(x=>+x.daysLate===+x.days).length,
      firstDelay:a.firstDelay,daysLate:a.daysLate,peak:Math.max(...list.map(x=>+x.peakArrears)),
      finalCash:a.cash,overdue:a.overdue,credit:a.principalDebt,netDebt:a.netDebt,
      operating:a.operating,adjusted:a.adjusted,aid:a.aid,borrowed:a.borrowed});
  }
  const obs=[...controls.values()];
  const spots=risk.filter(r=>r.id===id);
  for(const a of spots){
    const n=Math.round((Date.parse(a.first)-Date.UTC(2026,7,1))/86400000);
    const t=+a.slot,k=stamp(t,n),r=controls.get(k),g=games.get(k);
    assert(r?.flags.includes(a.code));assert.equal(+a.actualGame,Number(!!g));
    const off=weeks.get(k)??0;
    const before=pointList.findLast(p=>+p.day<n);
    add('Cases',{id,club:a.club,league:a.league,managed:a.managed,code:a.code,first:a.first,
      last:a.last,samples:a.observations,nextClear:a.nextClear,firstReason:a.primary,
      capOver:a.capOver,floorGap:a.floorGap,unit:a.unit,places:a.places,limit:a.max,
      goalies:a.goalies,defenders:a.defenders,forwards:a.forwards,offIR:off,official:Number(g?.stage>0),
      forfeit:g?.technical??'',nextOfficial:a.nextOfficial,nextTechnical:a.nextTechnical,
      legalRecall:a.recallEvidence,replayFrom:before?date(+before.day):''});
  }
  for(const [league,sub] of groups(obs,r=>r.league)){
    const due=spots.filter(a=>a.league===league);
    const denied=due.filter(a=>a.code==='registration');
    const flagged=sub.filter(a=>a.reg);
    assert.equal(sum(denied,x=>x.observations),flagged.length);
    const official=r=>games.get(stamp(r.slot,r.day))?.stage>0;
    const sampled=sub.filter(official);
    const count=f=>sampled.filter(r=>r.flags.includes(f)).length;
    add('Risk',{id,league,samples:sub.length,withGame:sampled.length,
      lowGoalies:count('goalies'),lowDefenders:count('defenders'),lowForwards:count('forwards'),
      cap:count('cap'),floor:count('floor'),quota:count('quota'),budget:count('clubBudget'),
      places:count('places'),denials:flagged.length,denialsWithGame:flagged.filter(official).length,
      episodes:denied.length,managedEpisodes:denied.filter(x=>+x.managed).length,
      withRecall:denied.filter(x=>+x.recallEvidence).length,
      offIRFirst:denied.filter(x=>weeks.has(stamp(x.slot,Math.round((Date.parse(x.first)-Date.UTC(2026,7,1))/86400000)))).length});
  }
  // Entrants need two fully observed seasons after their first VHL ice time.
  for(const h of debut.values()){
    const v=h.get('ВХЛ'),k=h.get('КХЛ'),nh=h.get('НХЛ');
    if(!v||v.year===2026||v.age<=0||v.age>22||k?.year<=v.year||
      ![1,2].every(i=>passedYears.has(id+'/'+(v.year+i))))continue;
    transitions.push({id,year:v.year,role:v.role,minutes:v.seconds/60,
      khl:Number(k?.year<=v.year+2),nhl:Number(nh?.year>v.year&&nh.year<=v.year+2)});
  }
}
performance('all',allDays,allBoundaries,allPoints);
function performance(id,days,boundaries,points){
  const mem=points.map(p=>+p.peakRSS);
  const bytes=points.map(p=>+p.bytes);
  const p95=n=>quantile(points.map(p=>+p[n]),.95);
  add('Performance',{id,days:days.length,load:'parallel',p50ms:quantile(days,.5),p95ms:quantile(days,.95),
    boundaries:boundaries.length,boundaryP50ms:quantile(boundaries,.5),boundaryP95ms:quantile(boundaries,.95),
    points:points.length,p95ReadMs:p95('read_ms'),p95WriteMs:p95('write_ms'),p95VerifyMs:p95('verify_ms'),
    peakRSSMiB:fix(Math.max(...mem)/1048576),maxSlotMiB:fix(Math.max(...bytes)/1048576),
    slotsGiB:fix(sum(bytes,x=>x)/1073741824)});
}
for(const r of pressures.values()){
  assert.equal(r.days,r.noPayment+r.partialNext+r.coveredNext);
  add('NextPay',r);
}
for(const r of csv(source,'LateCash',true)){
  const obs=pressures.get(r.id+'/'+r.club);
  assert.equal(obs?.days??0,+r.observedTomorrow);
  assert.equal(obs?.paidNext??0,+r.nextDayPaid);
}
for(const [id,byId] of groups(transitions,v=>v.id)){
  for(const [role,a] of [...groups(byId,v=>v.role),['all',byId]]){
    const khl=sum(a,v=>v.khl);
    add('Pathways',{id,role,players:a.length,through:Math.max(...a.map(v=>v.year)),
      firstYearMinutesP50:quantile(a.map(v=>v.minutes),.5),khl,khlPct:pct(khl,a.length),nhl:sum(a,v=>v.nhl)});
  }
}
mkdirSync(out);
const enc=v=>'"'+String(v??'').replaceAll('"','""')+'"';
for(const [name,rows] of tables){
  const text=[Object.keys(rows[0]),...rows.map(r=>Object.values(r))].map(l=>l.map(enc).join(',')).join('\n')+'\n';
  writeFileSync(join(out,name+'.csv'),text,{flag:'wx'});
  console.log(name,rows.length);
}
