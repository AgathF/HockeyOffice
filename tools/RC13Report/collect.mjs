// Read-only export from a sealed subset or finished RC13 Save matrix and its matching aggregate.
// node collect.mjs <Matrix13> <Aggregate> <new directory>
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import {detail} from './detail.mjs';
import {rollup} from './rollup.mjs';
const [base,aggregate,out]=process.argv.slice(2,5).map(p=>path.resolve(p));
const snapshot=process.argv[5]==='--snapshot';
assert(process.argv.length===5||snapshot);
const join=path.join, read=p=>fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'').trimEnd(), json=p=>JSON.parse(read(p));
const log=Object.create(null), add=(name,row)=>{(log[name]??=[]).push(row)};
const sum=(list,f)=>list.reduce((v,r)=>v+(+f(r)),0);
const p95=ns=>ns.length?ns.toSorted((a,b)=>a-b)[Math.ceil(.95*ns.length)-1]:'';
const iso=d=>new Date(Date.UTC(2026,7,1+d)).toISOString().slice(0,10);
const start=y=>Math.round((Date.UTC(y,7,1)-Date.UTC(2026,7,1))/864e5);
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const group=(rows,f)=>Object.entries(Object.groupBy(rows,f));
const round=v=>Math.round(1e4*v)/1e4;
const parse=l=>l.slice(1,-1).split('","').map(x=>x.replaceAll('""','"'));
const csv=p=>{
 const [h,...lines]=read(p).split(/\r?\n/), ks=parse(h);
 return lines.filter(Boolean).map(l=>{
   const vs=parse(l);assert.equal(vs.length,ks.length,p);
   return Object.fromEntries(ks.map((k,i)=>[k,vs[i]]));
 });
};
const enc=v=>'"'+String(v??'').replaceAll('"','""')+'"';
function save(name,lines){
 if(!lines?.length)return;
 const cols=Object.keys(lines[0]);
 for(const x of lines)assert.deepEqual(Object.keys(x),cols);
 const contents=[cols,...lines.map(x=>Object.values(x))].map(l=>l.map(enc).join(',')).join('\n')+'\n';
 fs.writeFileSync(join(out,name+'.csv'),contents,{flag:'wx'});
}
const {pin,plans,accept}=json(join(base,'matrix.json'));
assert.equal(accept,'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe'); assert.equal(pin.game,accept);
assert.equal(pin.checks,'9248975de479b9c2770b8516b1cb4fff60a39247');assert(!pin.preview&&!pin.preliminary);
assert.equal(plans.length,9);
assert.equal(new Set(plans.map(x=>x.id)).size,9);
assert(!fs.existsSync(out));
const states=csv(join(aggregate,'careers.csv'));
assert.deepEqual(states.map(s=>s.id),plans.map(p=>p.id));
for(const plan of plans){
 const id=plan.id, dir=join(base,id), file=k=>join(aggregate,id,k);
 if(!fs.existsSync(file('summary.json'))){
   assert(snapshot&&states.find(s=>s.id===id).through==='','Unexpected missing career '+id);
   continue;
 }
 const result=json(file('summary.json')), data=k=>csv(file(k+'.csv'));
 assert.equal(result.through,states.find(s=>s.id===id).through);
 assert(result.career===id&&result.kind==='original'&&result.mode==='delegated'&&!result.provisional);
 assert(result.game===accept&&result.checks===pin.checks);
 const finance=data('finance'),calendar=data('seasons'),timing=data('timing'),ctl=data('controls');
 const limits=data('limits13'),med=data('health'),points=data('points');
 const audit=detail(id,data,add,finance,ctl);
 const faults=[],verified=[],late=new Map(),lows=new Map(),balances=new Map(),journalIds=new Set();
 let rows=0,pairs=0,advanced=0,offsets=0,errorsCash=0,storage=0;
 for(const seg of fs.readdirSync(dir).filter(p=>/^segment-\d+$/.test(p)).sort()){
   const abs=join(dir,seg);
   for(const name of fs.readdirSync(abs).filter(p=>/^day-\d+$/.test(p)).sort()){
     const sub=join(abs,name),seal=read(join(sub,'seal')).split(';');
     if(snapshot&&+seal[4]>result.days)continue;
     const d=+seal[4],fileRows=join(sub,'rows.csv');
     assert.equal(+seal[3],verified.at(-1)?.d??-1);
     assert.equal(sha(fileRows),seal[7]);
     assert.equal(fs.statSync(join(sub,'slot.xml')).size,+seal[8]);
     verified.push({d,seg,name,slot:seal[6],status:seal[5]});
     storage+=fs.statSync(fileRows).size+(+seal[8]);
     for(const line of read(fileRows).split(/\r?\n/)){
       const x=line.split(';'),day=+x[1],t=+x[2];
       audit.observe(x);
       if(x[0]==='day'){assert.equal(day,++advanced);continue}
       if(x[0]==='pair'){assert.equal(+x[6],-(+x[7]));assert.notEqual(x[4],x[5]);pairs++;continue}
       if(x[0]==='payment'){assert(!journalIds.has(x[3]));journalIds.add(x[3]);continue}
       if(x[0]==='offset13'){assert.equal(+x[3],day-1);offsets++;continue}
       if(x[0]!=='cash')continue;
       rows++;
       const prev=balances.get(t)??{day:-1,cash:+x[6],debt:0,overdue:0,paid:0,entries:0};
       assert.equal(day,prev.day+1);
       const key=x[29]+'/'+t, net=+x[21];
       if(+x[9]>0&&!late.has(key))late.set(key,iso(day));
       if(+x[22]<0&&!lows.has(key))lows.set(key,iso(day));
       if(+x[7]!==prev.cash+net||+x[13]-x[14]+(+x[15])-x[16]+(+x[17])!==net||
          +x[8]!==prev.debt+(+x[15])-x[16]||+x[9]!==prev.overdue+(+x[18])-x[19]||
          +x[12]!==prev.paid+(+x[19])||+x[11]!== +x[9]+(+x[10])+(+x[12])||+x[30]<prev.entries)errorsCash++;
       balances.set(t,{day,cash:+x[7],debt:+x[8],overdue:+x[9],paid:+x[12],entries:+x[30]});
       if(t===0&&id==='K1'&&/-0[78]-(01|31)$/.test(iso(day))&&['07-31','08-01'].includes(iso(day).slice(5))){
          add('SKA', {date:iso(day),cash:+x[7],principal:+x[8],overdue:+x[9],accruedNotDue:+x[10],
            aidSinceOpening:sum(finance.filter(f=>f.slot==='0'&&+f.year<+x[29]),f=>f.aid)+(+x[28]),
            annualAid:+x[28],loanCount:+x[34]});
       }
     }
   }
   const err=join(abs,'error.txt');
   if(fs.existsSync(err)&&(!snapshot||data('segments').some(s=>s.segment===seg&&s.error)))faults.push(read(err).split(/\r?\n/)[0]);
 }
 assert(verified.length>0);
 const last=verified.at(-1);
 assert.equal(sha(join(dir,last.seg,last.name,'slot.xml')),last.slot);
 assert.equal(result.days,last.d);assert.equal(advanced,last.d);assert.equal(rows,(advanced+1)*84);
 assert.equal(result.pairs,pairs);assert.equal(result.points,verified.length);
 assert.equal(result.payments,journalIds.size);
 await audit.finish(dir,last,verified,faults);
 const checkedYears=[];
 for(let y=2026;y<=2035;y++){
   const year=calendar.filter(r=>+r.year===y), timingYear=timing.find(r=>+r.season===y);
   const full=last.d>=start(y+1)&&timingYear?.coverage==='full'&&year.length===3&&
     new Set(year.map(v=>v.league)).size===3&&year.every(r=>r.result==='пройдено')&&
     finance.filter(v=>+v.year===y&&v.coverage==='full'&&+v.days===start(y+1)-start(y)).length===84;
   if(full)checkedYears.push(y);
   add('Years',{id,year:y,through:result.through,verified:full?1:0,days:timingYear?.days,
       khl:year.find(r=>r.league==='КХЛ')?.result,vhl:year.find(r=>r.league==='ВХЛ')?.result,nhl:year.find(r=>r.league==='НХЛ')?.result});
 }
 const fail=faults.at(-1),bad=fail?+fail.split(';')[0]:null;
 const source=fail?verified.filter(v=>v.d<bad).at(-1):null;
 add('Careers',{id,source:snapshot?'snapshot':'matrix',seed:plan.seed,club:plan.club,dynamic:plan.dynamic,through:iso(last.d),days:last.d,
   tenYears:Number(checkedYears.length===10),verifiedYears:checkedYears.length,points:verified.length,
   matches:result.matches,official:sum(data('balance').filter(x=>+x.stage>0),x=>x.games),
   technical:audit.technical(),zeroScoreRows:result.technical,issues:result.issues,
   stopDay:bad,stopDate:fail?iso(bad):'',replayFrom:source?iso(source.d):'',status:last.status,
   rows,pairs,payments:journalIds.size,priorDayPostings:offsets,reconciliationErrors:errorsCash,
   sizeMiB:round(storage/1048576),slotMiB:round(points.at(-1).bytes/1048576)});
 console.log(id,iso(last.d),checkedYears.length,'years',result.matches,'games',errorsCash,'cash errors',fail?.slice(0,128)??'');
 for(const f of finance){
    const key=f.year+'/'+f.slot;
    assert(Math.abs(f.principalDebt*1+(+f.overdue)-f.cash-f.netDebt)<.0001);
    assert(Math.abs(+f.opening+(+f.operating)+(+f.borrowed)-f.repaid+(+f.aid)-f.cash)<.0001);
    assert(Math.abs(+f.income-f.expenses-f.operating)<.0001);
    const line={id,...f,...audit.columns(f),firstNegativeCash:lows.get(key),firstUnpaid:late.get(key)};
    add('Finance',line);
    if(['K00','V96','V99','NWPG'].includes(f.club))add('Watch',line);
 }
 for(const k of ['active','ice','timing','seasons','archive13','draft','balance','changes','annualFloor','post13','status','technical']){
   for(const r of data(k))add(k,{id,...r});
 }
 for(const x of ctl){
   const flags=x.observations.split('|').filter(Boolean);
   if(!flags.length)continue;
   const hard=flags.filter(c=>['cap','floor','places','quota','clubBudget'].includes(c));
   const phase=x.league==='НХЛ'&&x.regime==='regular';
   const grace=phase&&!x.reason&&hard.length>0;
   const diagnosis=x.reason
      ? x.legalRecall?'recall':x.reason.includes('Превышение')?'ceiling':
        x.reason.includes('больше 23')?'roster23':x.reason.includes('До пола')?'floor':
        x.reason.includes('Для матча')?'depth':'filing'
      : grace?'pendingWaivers':hard.length?'otherLimit':'depthSignal';
   add('Exceptions',{id,date:iso(+x.day),slot:x.slot,league:x.league,regime:x.regime,
       flags:x.observations,diagnosis,places:x.places,max:x.max,goalies:x.goalies,defenders:x.defenders,
       forwards:x.forwards,unit:x.unit,cap:x.cap,ceiling:x.ceiling,floor:x.floor,minimum:x.minimum,
       registration:Number(!!x.reason),recallEvidence:Number(!!x.legalRecall),injured:x.injured});
 }
 for(const v of limits.filter(r=>['58','75','81'].includes(r.slot))){
    const x=ctl.find(w=>w.day===v.day&&w.slot===v.slot);
    if(!x)continue;
    if(v.day==='0'||x.observations||['09-28','08-01','07-31'].includes(iso(+v.day).slice(5)))
      add('NHL',{id,date:iso(+v.day),...v,charge:x.cap,ceiling:x.ceiling,flags:x.observations,
         registration:Number(!!x.reason)});
 }
 const incidents=data('incidents');
 for(const [code,list] of group(incidents,v=>v.code)){
   for(const [league,sub] of group(list,v=>v.league)){
     add('Incidents',{id,league,code,episodes:sub.length,clubs:new Set(sub.map(v=>v.slot)).size,
       observations:sum(sub,v=>v.observations),withLegalRecall:sub.filter(v=>v.legalRecall).length,
       closed:sub.filter(v=>v.nextClear).length,first:sub.map(v=>v.first).sort()[0],
       last:sub.map(v=>v.last).sort().at(-1)});
   }
 }
 for(const [team,list] of group(ctl,r=>r.slot)){
   const h=med.filter(r=>r.slot===team),z=limits.filter(r=>r.slot===team);
   const failures=incidents.filter(r=>r.slot===team);
   const max=f=>h.length?Math.max(...h.map(x=>+x[f])):'';
   const sumH=f=>h.length?sum(h,x=>x[f]):'';
   const summers=list.filter(v=>v.regime==='summer'),regular=list.filter(v=>v.regime==='regular');
   add('Roster',{id,team,samples:list.length,minGoalies:Math.min(...list.map(r=>+r.goalies)),
    minDefenders:Math.min(...list.map(r=>+r.defenders)),minForwards:Math.min(...list.map(r=>+r.forwards)),
    summerOver:summers.length?summers.filter(x=>+x.cap>+x.ceiling).length:'',
    regularOver:regular.length?regular.filter(x=>+x.cap>+x.ceiling).length:'',
    minPlaces:Math.min(...list.map(r=>+r.places)),maxPlaces:Math.max(...list.map(r=>+r.places)),
    registrationEpisodes:failures.filter(x=>x.code==='registration').length,
    recallEvidence:failures.filter(x=>x.legalRecall).length,
    irPeak:max('ir'),leftIR:sumH('leftIR'),calls:sumH('calls'),returned:sumH('returned'),
    exceptionPeak:max('exceptionCalls'),ebugGames:sumH('ebugUsed'),shortGames:sumH('short'),
    maxCarry:max('carryUSD'),maxDeferredUSDDays:max('deferredUSDDays'),maxReliefUSD:z.length?Math.max(...z.map(r=>+r.relief)):''});
 }
 for(const [league,sub] of group(data('workload'),r=>r.league)){
   const gaps=sub.filter(r=>r.daysSinceGame!=='');
   add('Workload',{id,league,teamGames:sub.length,gaps:gaps.length,backToBack:gaps.filter(r=>r.daysSinceGame==='1').length,
    duplicateDays:gaps.filter(r=>r.daysSinceGame==='0').length,
    skaters:sum(sub,x=>x.skaters),matched:sum(sub,x=>x.matchedSkaters),
    fatigue:sum(sub,x=>x.matchedSkaters)?round(sum(sub,x=>x.sumFatigue)/sum(sub,x=>x.matchedSkaters)):'',
    rhythm:sum(sub,x=>x.matchedSkaters)?round(sum(sub,x=>x.sumRhythm)/sum(sub,x=>x.matchedSkaters)):'',
    p95TeamSeconds:p95(sub.map(x=>+x.iceSeconds))});
 }
 for(const [pair,sub] of group(data('post13'),r=>r.source+'→'+r.target)){
   const seconds=r=>+r.regularSeconds+(+r.playoffSeconds),eligible=sub.filter(r=>+r.observedDays>0);
   add('Transfers',{id,pair,deals:sub.length,observed:eligible.length,played:eligible.filter(x=>seconds(x)>0).length,
     minutes300:eligible.filter(x=>seconds(x)>=18000).length,
     regularMinutes:round(sum(eligible,x=>x.regularSeconds)/60),playoffMinutes:round(sum(eligible,x=>x.playoffSeconds)/60),
     incomplete:sub.filter(x=>+x.missingVhlSheets>0).length});
 }
 add('Storage',{id,points:points.length,firstBytes:points[0].bytes,lastBytes:points.at(-1).bytes,
   largestBytes:Math.max(...points.map(r=>+r.bytes)),readP95ms:p95(points.map(r=>+r.read_ms)),
   writeP95ms:p95(points.map(r=>+r.write_ms)),peakRSS:Math.max(...points.map(r=>+r.peakRSS))});
}
if(!snapshot)assert.equal(log.Careers.length,9);
assert.equal(log.Years.length,10*log.Careers.length);
assert.equal(log.Finance.filter(x=>x.year==='2026').length,log.Careers.length*84);
for(const line of log.SKA??[])line.withoutAid=line.cash-line.aidSinceOpening;
assert(log.Careers.every(r=>r.reconciliationErrors===0),'Recheck daily ledger');
rollup(log,add,states,csv(join(aggregate,'youth.csv')),snapshot);
fs.mkdirSync(out,{recursive:true});
for(const [name,lines] of Object.entries(log))save(name,lines);
console.log('Full careers',sum(log.Careers,r=>r.tenYears),'seasons',sum(log.Years,r=>r.verified),
 'unreconciled cash',sum(log.Careers,r=>r.reconciliationErrors));
