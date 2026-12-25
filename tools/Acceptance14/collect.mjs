// Derive aggregates from a read-only prefix. Never consumes an unsealed folder.
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {chain,identity,config,date,validSlot,rows,json,digest,slot,schedule,august} from '../RC12Checks/store.mjs';
import {season,key,sum,unique,years,leagues,read,round} from './lib.mjs';
import {accounts} from './finance.mjs';
import {audit} from '../Acceptance17/audit.mjs';
import {sport} from './sport.mjs';
import {market} from './market.mjs';
import {rosterAudit} from './rosters.mjs';
const [base,id,out,cut]=process.argv.slice(2);
const series=resolve(base),target=join(series,'careers'),dir=join(target,id);
const spec=json(join(target,'matrix.json')),checked=json(join(series,'checked.json'));
const h=schedule('four');
assert.deepEqual(spec.plans,h.plans);
assert.equal(spec.pin.game,checked.game);assert.equal(spec.pin.checks,checked.checks);
assert.equal(spec.pin.files['Study.exe'],checked.study);
assert.equal(spec.pin.profile,'four');assert(!spec.pin.preview&&!spec.pin.preliminary);
assert.equal(spec.pin.starts,'4354014881696aa2d416b50550f2ee698e244db764bce301e29da7fd51baf86e');
const {manifest,points,events}=chain(dir,cut?+cut:null),p=manifest.conf.plan;
assert.equal(identity(manifest.conf),identity(config({pin:spec.pin},id,'delegated',true)));
assert.equal(manifest.kind,'original');
if(!cut)assert(!events.some(e=>e.run?.interval!==30));
const last=points.at(-1),end=last.to;
const complete=years.filter(y=>points.some(a=>a.to===august(y+1)&&a.status==='annual'));
const clubs=new Map(),fin=accounts(id,clubs),games=sport(id,clubs,points);
const rosters=rosterAudit(id,clubs,points,games.find),ai=market(id,clubs),seals=[];
const a17=audit(id,{...p,get slot(){return opening;}},clubs);
let opening,advances=0,bytes=0,readMs=0,writeMs=0,advanceMs=0,reasons=[],annual=0,high=0;
for(const a of points){
  validSlot(a);
  assert(a.to-a.from<=30);
  const fields=new Set();
  for(const x of rows(a)){
    const d=+x[1],y=season(d);
    assert(d>a.from&&d<=a.to);
    if(x[0]==='audit14'&&x[2]==='club'){
      const t=+x[3];
      clubs.set(key(y,t),{id,year:y,slot:t,name:x[4],league:x[5],parent:+x[6],capM:+x[7],external:+x[8],plan:+x[9],farmPlan:+x[10]});
    }
    if(x[0]==='state'){assert.equal(d,a.to);assert.match(x[3],/^[0-9a-f]{64}$/);fields.add(x[2]);}
    if(x[0]==='opening'){opening=+x[3];assert.equal(+x[2],p.seed);assert.equal(+x[5],p.dynamic);assert.equal(+x[12],2);}
    if(x[0]==='day'){assert.equal(d,++advances);advanceMs+=+x[3];if(+x[5]){annual++;assert.equal(d,august(y));}}
    if(x[0]==='failure')reasons.push(x[2]);
    a17.read(x,d,y);fin.read(x,d,y);games.read(x,d,y);rosters.read(x,d,y);ai.read(x,d,y);
  }
  assert.deepEqual([...fields].sort(),['commerce','contracts','finance','fund','games','management','membership','payroll','progress','rosters','world']);
  assert.equal(advances,a.to);
  bytes+=a.bytes;readMs+=a.readMs;writeMs+=a.writeMs;high=Math.max(high,a.peak);
  seals.push({id,date:date(a.to),from:a.from,day:a.to,status:a.status,slotBytes:a.bytes,
    stateAreas:fields.size,readMs:Math.round(a.readMs),writeMs:Math.round(a.writeMs),seal:a.link});
}
const sports=games.finish(complete),data=fin.finish(complete,end),obs=rosters.finish(complete,end);
const result={...a17.finish(complete,end),...sports,...data,...obs,...ai.finish(complete,end),seals};
const success=complete.filter(y=>sports.seasons.filter(s=>s.ok&&s.year===y).length===3);
const event=events.at(-1),failure=event?.error?.split(';')||[];
const period=event?.complete?.finished?Math.round((Date.parse(event.complete.finished)-Date.parse(manifest.created))/1000):null;
const career={id,club:clubs.get(key(2026,opening)).name,slot:opening,seed:p.seed,dynamic:p.dynamic,through:date(end),days:end,
  seasons:success.length,annual,leagues:sports.seasons.filter(s=>s.ok).length,year3:+years.slice(0,3).every(y=>success.includes(y)),
  endVerified:+(last.status==='annual'&&end===1461&&event?.complete?.status===0&&!event.unsealed&&success.length===4),
  matches:sports.matches,official:sports.official,technical:sports.forfeits.length,points:points.length,status:last.status,
  segments:events.length,failureDay:failure[0]??'',reason:reasons.at(-1)||failure[2]||'',wallSec:period,
  advanceSec:round(advanceMs/1000,1),writeSec:round(writeMs/1000,1),readSec:round(readMs/1000,1),
  slotMiB:round(bytes/2**20,2),peakMiB:round(high/2**20,2),...data.stats};
result.career=career;
result.membership=[...clubs.values()].map(({plan,farmPlan,external,...r})=>({...r,plan:plan/(r.slot>=52?10:1),farmPlan:farmPlan/(r.slot>=52?10:1),
  openingCap:obs.domestic.find(o=>o.year===r.year&&o.slot===r.slot)?.openCap,
  limit:obs.domestic.find(o=>o.year===r.year&&o.slot===r.slot)?.limit,
  parentName:r.parent>=0?clubs.get(key(r.year,r.parent)).name:''}));
result.source={id,checks:spec.pin.checks,game:spec.pin.game,last:last.link,snapshot:!!cut};
fs.writeFileSync(out,JSON.stringify(result));
console.log(JSON.stringify(career));
console.log('score/shot flags',sports.anomalies.length,'pregame denials',obs.denied.length,'rows',data.finance.length);
