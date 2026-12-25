import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {csv,groups,key,sum} from '../Acceptance14/lib.mjs';
import {json,read,digest,chain} from '../RC12Checks/store.mjs';
const [base,destination,...starts]=process.argv.slice(2);
const work=resolve(base),out=resolve(destination),results=[];
const pin=json(join(work,'candidate17','checked.json'));
fs.mkdirSync(out,{recursive:true});
for(const n of starts){
  const dir=join(work,'savings'+n),proof=json(join(dir,'receipt.json'));
  assert.equal(proof.exe,pin.exe);assert.equal(digest(join(dir,'input.xml')),proof.opening.toLowerCase());
  const {points}=chain(join(work,'candidate17','careers','K1'),+n);
  assert.equal(points.at(-1).sha,proof.opening.toLowerCase());
  const load=mode=>{
    const f=join(dir,mode+'.csv');
    assert.equal(digest(f),proof[mode].toLowerCase());
    return read(f).trim().split(/\r?\n/).map(x=>x.split(';'));
  };
  const actual=load('actual'),cuts=load('cuts');
  for(const slot of [6,8,11,13,16,17,12]){
    const get=(a,kind,step)=>a.find(x=>x[0]===kind&&+x[2]===slot&&(step===undefined||x[3]===step));
    const input=get(actual,'look','original');
    assert.deepEqual(input,get(cuts,'look','original'));
    const order=get(cuts,'order');
    const flow=a=>a.filter(x=>x[0]==='day'&&+x[2]===slot);
    const [normal,saving]=[flow(actual),flow(cuts)];
    assert.equal(normal.length,proof.end-proof.day);assert.equal(saving.length,normal.length);
    const diff=normal.findIndex((x,i)=>x[17]!==saving[i][17]);
    for(const [mode,a,daily] of [['normal',actual,normal],['economy',cuts,saving]]){
      const o=get(a,'look','opening'),last=daily.at(-1);
      const [cash,scheduled,passes,gates,bills,sites,awayCamp,service,end,low,payroll,tax,overdue,bank,loan,wages,travel,camp]=o.slice(4).map(Number);
      assert.equal(cash+scheduled+passes+gates-bills-sites-awayCamp-service,end);
      assert.deepEqual(o.slice(16,20),input.slice(16,20));
      let balance=cash;
      for(const row of daily){balance+=Number(row[17]);assert.equal(balance,+row[3]);}
      const total=i=>sum(daily,r=>r[i]);
      const minimum=bills+sites+service;
      results.push({from:proof.day,to:proof.end,slot,mode,command:+!!(order&&mode==='economy'),applied:+!!(order?.[3]==='True'&&mode==='economy'),
        cash,overdue,bank,loan,wages,travel,camp,scheduled,passes,gates,bills,sites,awayCamp,service,end,low,payroll,tax,
        minimum,needAfterCash:Math.max(0,minimum-cash-scheduled),firstCashDiff:diff<0?null:+normal[diff][1],
        finalCash:+last[3],finalUnpaid:+last[4],finalBank:+last[5],finalLoan:+last[6],finalWages:+last[18],
        paid:total(9),due:total(10),netFund:total(11),travelPaid:total(12),campPaid:total(13),staff:total(14),
        investment:total(15),sponsors:total(16),difference:+last[3]-normal.at(-1)[3],input:proof.opening});
    }
  }
}
csv(out,'savings',results);
console.log('PASS',results.length,'club windows and cumulative ledger balances');
