// Read-only corroboration. Replays and copies never count towards the matrix.
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {chain,rows,validSlot,identity,config,date,digest,json,schedule,hash} from '../RC12Checks/store.mjs';
import {csv} from './lib.mjs';
const [base,destination,mode]=process.argv.slice(2);
const series=resolve(base),final=mode!=='snapshot',output=resolve(destination);
const target=join(series,'careers'),pin=json(join(target,'matrix.json')).pin;
const evidence=[],original=new Map(),interventions=[];
function source(id){
  if(!original.has(id)){
    const c=chain(join(target,id));
    assert.equal(c.manifest.kind,'original');
    assert.equal(identity(c.manifest.conf),identity(config({pin},id,'delegated',true)));
    original.set(id,c);
  }
  return original.get(id);
}
for(const folder of fs.readdirSync(series).filter(x=>/^(direct-|review-|beyond-)/.test(x)).sort()){
  const dir=join(series,folder);
  if(folder.startsWith('review-')){
    const {manifest,points,events}=chain(dir);
    const id=manifest.conf.plan.id,{origin}=manifest,prior=source(id);
    const a=origin.through,b=points.at(-1).to;
    assert.equal(manifest.kind,'retry');
    assert.equal(identity(manifest.conf),identity(prior.manifest.conf));
    assert.equal(origin.link,prior.points.find(p=>p.to===a).link);
    const tail=points.at(-1),blocked=tail.status==='blocked',ev=events.at(-1);
    assert(b>a && ev.complete.status===(blocked?1:0) && !ev.unsealed);
    if(blocked){
      const last=prior.points.at(-1);
      assert.equal(last.status,'blocked');assert.equal(last.to,b);
      assert.equal(ev.error,prior.events.at(-1).error);
      assert.equal(tail.sha,last.sha,'Blocked slot differs');
      assert.deepEqual(rows(last).filter(x=>x[0]==='state'||x[0]==='failure'),rows(tail).filter(x=>x[0]==='state'||x[0]==='failure'));
      const dirs=fs.readdirSync(series).filter(x=>x.startsWith('diagnostic-'+id+'-'+b+'-')&&fs.existsSync(join(series,x,'result.txt')));
      assert(dirs.length,'Missing command check on isolated Windows copy');
      const local=join(series,dirs.sort().at(-1));
      assert.equal(digest(join(local,'HockeyOffice.exe')),json(join(series,'checked.json')).exe);
      assert.equal(digest(join(local,'copy.xml')),tail.sha);
      const lines=fs.readFileSync(join(local,'result.txt'),'utf8').trim().split(/\r?\n/);
      const row=n=>Object.fromEntries(lines[n].split(' ').map(x=>x.split('=')));
      const initial=row(0),advised=row(3),slot=+initial.club;
      assert.equal(initial.assisted,'True');assert.equal(+initial.day,b);
      assert.equal(+advised.day,b);assert.equal(+row(5).day,b+1);
      assert.equal(lines[1],'before='+rows(last).find(x=>x[0]==='failure')[2]);
      assert.equal(lines[2],'advisor=OK');assert.equal(lines[4],'after=OK');assert.equal(lines[6],'PASS '+date(b+1));
      const log=rows(last),count=(d,k)=>log.find(x=>x[0]==='medical'&&+x[1]===d&&+x[2]===slot)[k].split('|').filter(Boolean).length;
      const state=log.find(x=>x[0]==='audit14'&&+x[1]===b&&x[2]==='nhl'&&+x[3]===slot&&x[4]==='end');
      assert.equal(+state[12],+initial.healthyF);
      interventions.push({id,slot,seed:manifest.conf.plan.seed,from:date(a),halt:date(b),day:b,assisted:1,
        ir:count(b,3),callsThreeDaysBefore:count(b-3,4),callsToday:count(b,4),
        contracts:+state[7],g:+state[10],d:+state[11],f:+state[12],reserveF:+initial.reserveF,
        before:+initial.main,after:+advised.main,afterF:+advised.healthyF,afterResF:+advised.reserveF,
        command:'cap82 auto',next:date(b+1),counted:0});
    }
    function projection(list){
      const out=[];
      for(const p of list.filter(x=>x.to>a&&x.from<b)){
        validSlot(p);
        for(const x of rows(p)){
          if(+x[1]<=a||+x[1]>b)continue;
          if(['game','technical','medical','ebug','cash'].includes(x[0]) ||
              x[0]==='audit14'&&['box','nhl','domestic','injury'].includes(x[2]))out.push(x);
        }
      }
      return out;
    }
    const before=projection(prior.points),after=projection(points);
    assert.equal(before.filter(x=>x[0]==='cash').length,84*(b-a));
    assert.equal(hash(JSON.stringify(after)),hash(JSON.stringify(before)));
    evidence.push({id,mode:'replay',case:folder.slice(7),from:date(a),to:date(b),days:b-a,rows:before.length,
      games:before.filter(x=>x[0]==='game').length,pre:before.filter(x=>x[2]==='nhl'&&x[4]==='before').length,
      digest:hash(JSON.stringify(before)),result:blocked?'REPRODUCED':'PASS',blockedSlot:blocked?tail.sha:''});
  }else{
    const r=json(join(dir,'result.json')),{id}=r;
    assert.equal(r.game,pin.game);assert.equal(r.checks,pin.checks);
    assert.equal(r.code,0);assert(r.result.startsWith('PASS'));
    const direct=r.mode==='direct14',p=source(id).points.find(x=>x.to===(direct?r.to:r.from));
    validSlot(p);assert.equal(r.input,p.sha);
    if(direct)assert.equal(p.from,r.from);
    else {
      assert(r.mode==='beyond14'&&r.from===1461&&r.to===1462);
      assert(r.result.includes('2030-08-02'));
    }
    assert.equal(p.sha,digest(join(dir,date(p.to),'slot.xml')));
    evidence.push({id,mode:r.mode,case:folder,from:date(r.from),to:date(r.to),days:r.to-r.from,digest:p.sha,result:'PASS'});
  }
}
if(final){
  for(const id of schedule('four').plans.map(p=>p.id)){
    if(source(id).points.at(-1).to===1461)assert(evidence.some(x=>x.id===id&&x.mode==='beyond14'));
  }
  const b=json(join(series,'checked.json')),launch=json(join(series,'launch.json')),q=json(join(series,'progress.json'));
  assert.equal(launch.game,b.game);assert.equal(launch.checks,b.checks);
  assert.equal(digest(b.ready).toUpperCase(),b.readyHash);
  assert.equal(pin.game,b.game);assert.equal(pin.checks,b.checks);
  assert.equal(pin.files['Study.exe'],b.study);
  const fields='version game tree checks study profile exe zip cf cfVersion nhl finance readyHash'.split(' ');
  const stamps=Object.fromEntries(fields.map(k=>[k,b[k]]));
  const finished=new Date(Math.max(...Array.from(original.values(),c=>Date.parse(c.events.at(-1).complete.finished)))).toISOString();
  Object.assign(stamps,{starts:pin.starts,workers:launch.workers,started:launch.started,finished,
    wallSeconds:Math.round((Date.parse(finished)-Date.parse(launch.started))/1000),days:q.verifiedDays,points:q.checkpoints});
  fs.writeFileSync(join(output,'run.json'),JSON.stringify(stamps,null,2)+'\n');
}
csv(output,'proof',evidence);
if(interventions.length)csv(output,'adviser',interventions);
for(const x of evidence)console.log(x.id,x.mode,x.from,x.to,x.rows??'',x.result);
