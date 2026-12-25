import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {csv,groups,key,sum} from '../Acceptance14/lib.mjs';
import {json,read,digest} from '../RC12Checks/store.mjs';
const [base,name,out]=process.argv.slice(2);
const work=resolve(base),dir=resolve(name),dest=resolve(out,'RC17');
const exe=json(join(work,'candidate17','bound.json')).exe;
const proof=json(join(dir,'receipt.json'));
assert.equal(proof.exe,exe);
const file=join(dir,'private.csv');
assert.equal(digest(file),proof.output.toLowerCase());
const lines=read(file).trim().split(/\r?\n/).map(x=>x.split(';'));
const all=k=>lines.filter(x=>x[0]===k);
const distinct=(k,by)=>[...groups(all(k),by)].map(([,v])=>{
  for(const x of v)assert.deepEqual(x,v[0]);
  return v[0];
});
const staff=distinct('staff',x=>key(x[1],x[2],x[8])).map(x=>({
  test:x[1],phase:x[2],slot:+x[3],day:+x[4],target:+x[5],rank:+x[6],games:+x[7],earned:+x[8],
  lossesBeforeWarning:+x[9],injuries:+x[10],plan:x[11],discussed:x[12],outcome:x[13],warnings:+x[14],
  due:+x[15],matchesBy:+x[16],required:+x[17],hired:x[18]==='True',changed:x[19]!==x[20],exitIfDismissedM:+x[21],
  salaryM:+x[22],paid:+x[23],entries:+x[24],styleBefore:+x[25],styleAfter:+x[26]}));
const row=(test,phase='initial')=>staff.find(x=>x.test===test&&x.phase===phase);
assert.equal(row('cup').warnings,1);
for(const k of ['youth','injury','rank'])assert.equal(row(k).outcome,'поддержка');
assert.equal(row('severe','recovered').warnings,0);
assert.equal(row('severe','decline').paid,26000000);
for(const r of staff){
  assert.equal(r.changed,r.hired);
  if(r.hired)assert.equal(r.paid,(r.salaryM+r.exitIfDismissedM)*1e6);
  if(['human','cash'].includes(r.test)||['repeat','early'].includes(r.phase))assert(!r.hired&&!r.paid);
}
const post=distinct('post',x=>x[1]).map(x=>({
  test:x[1],slot:+x[2],fixed:+x[3],target:+x[4],cup:+x[5],intent:x[6],reached:+x[7],old:x[8],plan:x[9],
  cut:x[10]==='True',failures:+x[11],coach:x[12],review:+x[13],keptBid:x[15]==='True',paid:+x[16],events:x[17]}));
assert.equal(post.length,7);
for(const r of post){
  const cut=['early','twice'].includes(r.test);
  assert.equal(r.cut,cut);assert.equal(r.keptBid,!cut);assert.equal(r.old!==r.plan,cut);
}
const reload=all('compare').map(x=>({test:x[1],slot:+x[2],continuous:x[3],loaded:x[4],same:x[5]==='True'}));
assert(reload.length===4&&reload.every(x=>x.same));
const risk=all('risk').map(x=>({phase:x[1],slot:+x[2],day:+x[3],before:x[4],after:x[5],crisis:x[6]==='True',
  safeFrom:+x[7],low:+x[8],room:x[9]==='True',offer:x[10]==='True',travel:+x[11],camp:+x[12],
  sameCoach:x[13]===all('risk')[0][13],actions:x[14]}));
assert(risk.length===10&&risk[0].room&&risk[0].offer&&risk[1].crisis&&!risk[1].room&&!risk[1].offer);
assert(risk.at(-2).crisis&&!risk.at(-1).crisis&&risk.at(-1).room&&risk.every(x=>x.sameCoach));
const style=all('style').map(x=>({slot:+x[1],old:+x[2],next:+x[3],before:x[4],after:x[5],needBefore:x[6],needAfter:x[7],paid:+x[8]}));
assert(style.length===1&&style[0].needBefore!==style[0].needAfter);
const checks=[];
for(const id of ['N1','N3','K1','K3','FLA']){
  const path=join(work,'checks17',id),p=json(join(path,'check.json'));
  assert.equal(p.exe,exe);assert.equal(digest(join(path,'out.xml')),p.output.toLowerCase());
  assert.equal(digest(join(path,'audit.csv')),p.rows.toLowerCase());
  assert.equal(p.issues,0);assert.equal(p.technical,id==='FLA'?2:0);checks.push(p);
}
const day32=[];
for(const release of [16,17]){
  const path=join(work,'immediate',String(release)),p=json(join(path,'proof.json'));
  assert.equal(p.exe,json(join(work,release===16?'base16':'candidate17','bound.json')).exe);
  const x=join(path,'ledger.csv');
  assert.equal(digest(x),p.result.toLowerCase());assert.equal(digest(join(path,'input.xml')),p.before.toLowerCase());
  const ledger=read(x).trim().split(/\r?\n/).map(s=>s.split(';'));
  for(const slot of [6,11,15]){
    let prior;
    for(const a of ledger.filter(r=>r[0]==='balance'&&+r[2]===slot)){
      const flows=ledger.filter(r=>r[0]==='flow'&&r[1]===a[1]&&+r[2]===slot);
      const tx=ledger.filter(r=>r[0]==='move'&&r[1]===a[1]&&[+r[2],+r[3]].includes(slot));
      const change=sum(flows,r=>r[4]);
      if(prior!==undefined)assert.equal(+a[3],prior+change);
      prior=+a[3];
      day32.push({release,slot,day:+a[1],sameInput:p.before,cash:prior,change,bookWagesM:+a[8],overdue:+a[4],
        plan:a[7],entries:flows.length,action:tx.map(r=>r[4]).join('|'),player:tx.map(r=>r[5]).join('|'),
        counter:tx.map(r=>r[6]).join('|'),wageM:tx[0]?.[8],otherWageM:tx[0]?.[9],buyerCash:tx[0]?.[10],
        sellerCash:tx[0]?.[11],buyerFutureDelta:tx[0]?tx[0][13]-tx[0][12]:null});
    }
  }
}
assert.equal(new Set(day32.map(x=>x.sameInput)).size,1);
const lada=day32.filter(x=>x.slot===11&&x.day===33);
assert.deepEqual(lada.map(x=>x.change),[0,5000000]);
for(const [k,v] of Object.entries({staff,post,reload,risk,style,checks,day32}))csv(dest,k,v);
console.log('PASS',proof.cases.length,'synthetic and replay cases, 4 paired reads, 5 spot windows, 1 common day-32 slot');
