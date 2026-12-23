import fs from 'node:fs';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';
import assert from 'node:assert/strict';
import { read, write, create, config, launch, fork, chain, validSlot, rows, slot, identity, hash } from './store.mjs';

export function proof(rt,root) {
  fs.mkdirSync(root);
  const a=join(root,'continuous'),b=join(root,'restart'),test=join(root,'damage');
  const conf=config(rt,'K1');
  create(a,conf,'control');
  const opening=launch(rt,a,0);
  assert.equal(fork(a,b,0,'restart-test').sha,opening.sha);
  const straight=launch(rt,a,30);
  const cut=launch(rt,b,7);
  const damaged=fork(b,test,7,'damage-test');
  fs.truncateSync(slot(damaged),47);
  assert.throws(()=>launch(rt,test,30),/Damaged checkpoint/);
  validSlot(chain(test).points[0]);
  // Hit the managed loader checks with the exact valid slot and a foreign seed / data selection.
  function refuse(seed,selection,label) {
    const dir=join(root,label,'segment');
    fs.mkdirSync(dir,{recursive:true});
    const result=spawnSync(rt.exe,[dir,selection,identity(conf),'delegated',String(seed),'0','0','7','8','7',
      cut.link,slot(cut),cut.sha,'short',...(rt.pin.profile==='four'?[rt.pin.finance]:[])],{env:rt.env,cwd:rt.bin,encoding:'utf8',windowsHide:true});
    assert.equal(result.status,1);
    const reason=read(join(dir,'error.txt')).split(/\r?\n/)[0];
    assert.match(reason,label==='foreign-seed'?/Wrong seed/:/snapshot/);
    assert(!fs.readdirSync(dir).some(f=>f.startsWith('day-')));
    return reason;
  }
  const seed=refuse(71473,rt.pin.preliminary?'finance':'full','foreign-seed');
  const data=refuse(42191,rt.pin.preliminary?'full':'finance','foreign-data');
  const wrong=structuredClone(rt);
  wrong.pin.files['OpeningRC8.dat']='0'.repeat(64);
  assert.throws(()=>launch(wrong,b,30),/Wrong seed, data or revision/);
  const resumed=launch(rt,b,30);
  assert.equal(straight.to,resumed.to);
  const states=p=>Object.fromEntries(rows(p).filter(x=>x[0]==='state').map(x=>[x[2],x[3]]));
  const result={opening:opening.sha,until:30,daysBeforeStop:7,continuous:states(straight),restart:states(resumed),
    corruptRejected:true,previousIntact:true,seed,data,changedManifestRejected:true};
  const trace=dir=>chain(dir).points.flatMap(p=>rows(p))
    .filter(x=>!['state','day'].includes(x[0])).map(x=>x.join(';'));
  const all=trace(a),again=trace(b);
  result.dailyEqual=hash(all.join('\n'))===hash(again.join('\n'));
  result.rows=all.length;
  result.farm=again.find(x=>x.startsWith('pair;11;') && x.includes(';farm;0;41;'));
  const ska=again.filter(x=>x.startsWith('cash;') && x.split(';')[2]==='0').map(x=>x.split(';'));
  result.ska=ska.map(x=>({day:+x[1],cash:+x[7],ticket:+x[23],deals:+x[24],stockPaid:+x[26],merch:+x[27],
    accrual:+x[11],due:+x[18],paid:+x[19],debt:+x[9],sponsors:+x[25]}));
  const equivalent=spawnSync(rt.exe,['compare',slot(straight),slot(resumed)],{env:rt.env,cwd:rt.bin,encoding:'utf8',windowsHide:true});
  result.normalized=equivalent.stdout.trim();
  write(join(root,'comparison.json'),result);
  assert.equal(equivalent.status,0,equivalent.stderr);
  assert.equal(result.farm?.split(';').at(-1),'50062500','Paired payment on Aug 12');
  assert.equal(again.filter(x=>x.startsWith('payment;9;0;') && x.includes(';owner;')).length,1);
  assert(ska.slice(1).every(x=>+x[24]===4 && x.slice(31,34).join('')==='111'));
  assert(result.ska[27].sponsors>0);
  const close=result.ska[30];
  assert(close.due>0 && close.due===close.paid+close.debt && close.accrual===close.due);
  assert.equal(again.filter(x=>x.startsWith('payment;30;0;') && x.includes(';charge;')).length,1);
  assert.equal(result.ska[1].ticket,1650);
  assert.deepEqual(result.restart,result.continuous,'State after restart differs');
  assert(result.dailyEqual,'Mismatch at row '+all.findIndex((v,i)=>v!==again[i]));
  validSlot(straight);validSlot(resumed);
  for(const id of ['V1','N1']) {
    const path=join(root,id);
    create(path,config(rt,id),'startup-test');
    const p=launch(rt,path,1);
    validSlot(p);
    assert.equal(p.to,1);
  }
  console.log('PASS K1, 30 advances, split day 7, '+result.rows+' semantic rows, '+Object.keys(result.continuous).length+
    ' state hashes, Aug 10, 12, 28 and 31, corrupt/seed/data guards, V1 and N1.');
}
