import {readFileSync} from 'node:fs';
import {join} from 'node:path';
import {gunzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';

const base=process.argv[2];
const data=readFileSync('artifacts/Nhl82.dat');
assert.equal(createHash('sha256').update(data).digest('hex'),'5a07b43b7c1647bfc2130af990e7e7a87d9b536a414b86afb345cf465008cfdb');
const tables=new Map(gunzipSync(data.subarray(data.indexOf(Buffer.from([31,139,8]))))
  .toString().trimEnd().split('\n@').slice(1).map(s=>{const [key,...lines]=s.split('\n');return [key,lines];}));
function rows([header,...lines],sep='\t'){
  const cols=header.split(sep);
  return lines.map(line=>Object.fromEntries(line.split(sep).map((cell,i)=>[cols[i],cell])));
}
const local=name=>rows(readFileSync(join(base,name+'.csv'),'utf8').trimEnd().split(/\r?\n/),',');
const sum=(list,field)=>list.reduce((s,x)=>s+Number(x[field]),0);
const all=local('private-ledger'),clubs=local('opening');
const slot=Object.fromEntries(clubs.map(x=>[x.team,x.slot]));
const source=rows(tables.get('ContractObligations'));
const costs=rows(tables.get('EffectiveCapAdjustments')).filter(x=>x.season==='20262027');
assert.equal(all.length,source.length+costs.length+source.filter(x=>x.retaining_club).length);
let holds=0;
for(const a of source){
  const entries=all.filter(x=>x.key.split(':').at(-1)===a.nhl_id);
  const own=entries.filter(x=>x.kind!=='retained');
  assert.equal(own.length,1,a.nhl_id);
  const [x]=own;
  assert.equal(x.team,slot[a.club]);
  assert.equal(+x.net,+a.planning_cap_usd-Number(a.retained_cap_usd));
  assert.equal(+x.retained,Number(a.retained_cap_usd));
  assert.equal(+x.summerCents,Math.round(Number(a.offseason_min_usd)*100));
  assert.equal(+x.high,+a.offseason_max_usd);
  assert.equal(+x.regular,Number(a.registration_usd));
  assert.equal(+x.existingBonus,Number(a.performance_bonus_usd));
  assert.equal(x.twoWay==='True',a.one_way==='0');
  if(a.retaining_club){
    const y=entries.find(x=>x.kind==='retained');
    assert.equal(y.team,slot[a.retaining_club]);
    assert.equal(+y.regular,+a.retained_cap_usd);
    assert.equal(+y.summerCents,100*Number(a.retained_cap_usd));
    holds++;
  }
}
assert.deepEqual(all.filter(x=>['prior_overage','buyout','retained_buyout'].includes(x.kind)).map(x=>[x.team,x.kind,x.regular]).sort(),
  costs.map(x=>[slot[x.club],x.kind,x.amount_usd]).sort());
for(const c of clubs){
  const list=all.filter(x=>x.team===c.slot);
  assert.equal(sum(list,'regular')+Number(c.bonus),+c.used);
  assert.equal(sum(list,'cash'),+c.cash);
  const bonus=list.reduce((s,x)=>s+(+x.net?Number(x.existingBonus)*x.summerCents/(x.net*100):0),0);
  assert.equal(Math.round(sum(list,'summerCents')/100)+Math.max(0,Math.round(bonus)-7800000),+c.low);
  assert.equal(sum(list,'high')+Math.max(0,sum(list.filter(x=>+x.high>0),'existingBonus')-7800000),+c.high);
}
console.log('PASS',source.length,'contracts,',costs.length,'adjustments,',holds,'retained charges,',clubs.length,'clubs');
