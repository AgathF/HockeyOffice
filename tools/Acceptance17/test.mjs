import assert from 'node:assert/strict';
import {checkMembers,checkSheet,posting,audit} from './audit.mjs';
import {accounts} from '../Acceptance14/finance.mjs';
import {sport} from '../Acceptance14/sport.mjs';
import {market} from '../Acceptance14/market.mjs';
import {rosterAudit} from '../Acceptance14/rosters.mjs';
import {K,V,N,key,season} from '../Acceptance14/lib.mjs';
import {chain,rows,validSlot} from '../RC12Checks/store.mjs';

const suspended='Приостановлен';
const list=Array.from({length:84},(_,slot)=>({slot,league:slot<15?K:slot<44?V:slot<52?suspended:N}));
checkMembers(list);
assert.throws(()=>checkMembers(list.slice(1)),/membership/);
assert.throws(()=>checkMembers([...list.slice(1),list[1]]),/membership/);
assert.throws(()=>checkMembers(list.map(r=>r.slot===60?{...r,league:V}:r)),/assignment/);
const lower={league:V,stage:1,simple:1,used:18,size:18,goalies:1,usedGoalies:1,gf:3,goals:3,ga:1,against:1};
assert.equal(checkSheet(lower),'');
assert.equal(checkSheet({...lower,usedGoalies:0}),'no-keeper');
assert.equal(checkSheet({...lower,goals:2}),'lower-totals');
assert.equal(checkSheet({...lower,suspended:1}),'suspended');
const denial={league:N,stage:1,flag:1,size:0,used:0,gf:0,ga:5,before:'cap',after:'cap',unchanged:1,newPlayers:0};
assert.equal(checkSheet(denial),'');
assert.equal(checkSheet({...denial,used:1}),'technical-sheet');
const bad={...denial,flag:0,size:20,used:19,usedGoalies:1};
assert.equal(checkSheet(bad),'denied-both');
assert.equal(checkSheet({...bad,unchanged:0,after:''}),'');
const f={cash:0,body:0};
posting(f,'seed',500000000,0);
posting(f,'league',15,86);
posting(f,'floor16',7,-7);
posting(f,'issue16',-100,100);
posting(f,'return16',1,-1);
assert.deepEqual([f.cash,f.body],[499999923,99]);
assert.throws(()=>posting({...f},'seed',500000000,0));
assert.throws(()=>posting({...f},'league',16,85));
assert.throws(()=>posting({...f},'return16',100,-100));
assert.throws(()=>posting({...f},'floor16',5,5));

const b=audit('probe',{},new Map());
b.read('audit17;2;decision;4;2026;1;2;0;3;4;Cup;Stable;итог сезона;поддержка;425;0;0;0;0;head;;0;test;1;1;0;1;Cup'.split(';'),2,2026);
b.read('audit17;2;addition;4;2026;1;ref;player;усиление;Cup;7;9;5;4;52;20;21;role'.split(';'),2,2026);
const x=b.finish([],-1);
assert.deepEqual([x.board[0].slot,x.board[0].to,x.board[0].cut,x.additions[0].minutes],[4,'Stable',1,52]);
if(process.argv[2]){
  const dir=process.argv[2],{points,manifest}=chain(dir);
  const clubs=new Map(),id=manifest.conf.plan.id;
  const a=audit(id,{...manifest.conf.plan,slot:0},clubs),fin=accounts(id,clubs);
  const games=sport(id,clubs,points),checks=[fin,games,rosterAudit(id,clubs,points,games.find),market(id,clubs),a];
  for(const p of points){
    validSlot(p);
    for(const x of rows(p)){
      const d=+x[1],y=season(d);
      if(x[0]==='audit14'&&x[2]==='club')clubs.set(key(y,x[3]),{year:y,slot:+x[3],name:x[4],league:x[5],plan:+x[9],farmPlan:+x[10]});
      for(const check of checks)check.read(x,d,y);
    }
  }
  const end=points.at(-1).to;
  const results=checks.map(check=>check.finish([],end));
  assert.equal(results.at(-1).credit.length,84);
  assert.equal(results[0].stats.cash,84*(end+1));
  assert.equal(results.at(-1).coverage17.allGates,results[1].matches*2);
  assert.equal(results.at(-1).coverage17.days,end+1);
}
console.log('PASS membership, side admission, loan ledger and short summaries');
