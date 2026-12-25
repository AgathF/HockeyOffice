// Compare observations only after proving both runs start from one sealed XML.
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {csv,groups,sum} from '../Acceptance14/lib.mjs';
import {digest,json,read} from '../RC12Checks/store.mjs';
const [base,rc,out]=process.argv.slice(2).map(p=>resolve(p));
const cases=fs.readdirSync(rc).filter(name=>name.endsWith('-flow')||name.endsWith('-economy'));
assert.equal(cases.length,8);
const receipts=[],comparison=[];
const get=(folder,name)=>{
  const dir=join(folder,name);
  const proof=json(join(dir,'done.json'));
  assert.equal(digest(join(dir,'input.xml')),proof.input.toLowerCase());
  assert.equal(digest(join(dir,'local.csv')),proof.output.toLowerCase());
  return {proof,rows:read(join(dir,'local.csv')).trim().split(/\r?\n/).map(x=>x.split(';'))};
};
for(const name of cases){
  const first=get(base,name),second=get(rc,name);
  const p=second.proof;
  assert.equal(first.proof.input,p.input);assert.equal(first.proof.case,p.case);
  receipts.push({test:p.case,input:p.input,exe:p.exe,observer:p.observer,rows:p.output});
  const track=(slot,data)=>{
    const ofKind=k=>data.rows.filter(x=>x[0]===k && +x[2]===slot);
    const stocks=ofKind('stock');
    const flow=ofKind('entry').filter(x=>+x[6]);
    const moves=data.rows.filter(x=>x[0]==='move' && (+x[2]===slot || +x[6]===slot));
    const license=ofKind('license').at(-1)?.[3];
    return {stocks,flow,moves,license};
  };
  const kind=x=>!x?'':+x[7]?'fund':+x[8]?'salary':+x[10]?'league':+x[11]?'partner':+x[12]?'travel':
    +x[13]?'camp':+x[14]?'project':+x[15]?'staff':+x[16]?'owner':+x[17]?'region':
    /Расторж/.test(x[4])?'termination':/Регуляр|плей-офф/i.test(x[4])?'match':'other';
  const difference=(a,b,key)=>{
    for(let i=0;i<Math.max(a.length,b.length);i++)if(key(a[i])!==key(b[i]))return [a[i],b[i]];
    return [];
  };
  for(const slot of new Set(first.rows.filter(x=>x[0]==='stock').map(x=>+x[2]))){
    const a=track(slot,first),b=track(slot,second);
    assert.deepEqual(a.stocks.map(x=>+x[1]),b.stocks.map(x=>+x[1]));
    assert.deepEqual(a.stocks[0].slice(3,11),b.stocks[0].slice(3,11));
    const [u,v]=difference(a.flow,b.flow,x=>x&&[x[1],x[3],kind(x),x[6]].join('|'));
    const [m,n]=difference(a.moves,b.moves,x=>x&&x.slice(1,10).join('|'));
    const pair={test:name,slot,from:+a.stocks[0][1],to:+a.stocks.at(-1)[1],cash0:+a.stocks[0][3],late0:+a.stocks[0][4]};
    function end(data,d,mv,version){
      const last=data.stocks.at(-1);
      const values={cash:+last[3],overdue:+last[4],bank:+last[5],fund:+last[6],paid:sum(data.flow,x=>x[8]),
        plan:last[11],license:data.license??'',payroll:+last[18],net:sum(data.flow,x=>x[6]),
        firstFlowSeen:d?.[1],booked:d?.[3],category:kind(d),amount:d?.[6],moveDay:mv?.[1],action:mv?.[3],
        player:mv?.[4],fee:mv?.[7],wage:mv?.[8],futureDelta:mv?mv[13]-mv[12]:null};
      assert.equal(values.cash-pair.cash0,values.net,name+' '+slot);
      for(const [k,v] of Object.entries(values))pair[k+version]=v;
    }
    end(a,u,m,16);end(b,v,n,17);
    comparison.push(pair);
  }
}
fs.mkdirSync(join(out,'RC17'),{recursive:true});
csv(join(out,'RC17'),'controls',receipts);
csv(out,'pairedFlows',comparison);
console.log(comparison.length,'matched club windows',comparison.filter(r=>r.amount16||r.amount17).length,'with a different payment');
