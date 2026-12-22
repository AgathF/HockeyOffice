// Read-only observer. Run from the checks worktree. Only local Watch13 output is written.
// Usage: node <path>/watch.mjs <controller log stem> <fixed bin name> [--once]
import fs from 'node:fs';
import {join,resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
import {spawnSync} from 'node:child_process';
import assert from 'node:assert/strict';
import {setTimeout as delay} from 'node:timers/promises';
const [stem,bin,once]=process.argv.slice(2);
assert(/^\d{8}-\d{6}$/.test(stem)&&/^bin-[a-f0-9]{32}$/.test(bin));
const matrix=resolve('artifacts/Matrix13'), watch=resolve('artifacts/Watch13');
const {chain,rows,validSlot,config,plans,date,august,json,read,write,digest,end}=await import(
  pathToFileURL(resolve('tools/RC12Checks/store.mjs')));
const {pin,accept,plans:spec}=json(join(matrix,'matrix.json'));
assert.deepEqual(spec,plans);
assert.equal(accept,'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe');
assert.equal(pin.game,accept);
assert.equal(pin.checks,'9248975de479b9c2770b8516b1cb4fff60a39247');
assert.equal(digest(join('artifacts/RC12Checks',bin,'pin.json')),'810979ba1e2017bc4aa12db77f5da000a69e0dc181e06fb1d5958465a1c0d167');
const stop=dir=>fs.existsSync(join(dir,'STOP'));
const log=join(watch,stem), run=log+'-'+Date.now();
const info=txt=>{console.log(txt);fs.appendFileSync(run+'.events.log',new Date().toISOString()+' '+txt+'\n')};
const target=join(watch,'Resume-'+stem+'.json');
const resume='node .\\tools\\RC12Checks\\rc12.mjs resume-matrix .\\artifacts\\Matrix13 --bin=.\\artifacts\\RC12Checks\\'+bin+
  ' --accept='+accept+' --interval=30 --load=parallel';
const state=new Map();
const known=new Set(), totals=()=>[...state.values()].reduce((acc,r)=>{
  acc.seasons+=r.years.length; acc.careers+=Number(r.years.length===10);acc.checkpoints+=r.points;
  return acc;
},{seasons:0,careers:0,checkpoints:0});
function memo() {
  const csv=read(log+'.csv').split(/\r?\n/), h=csv.shift().split(','), v=csv.at(-1)?.split(',');
  const sample=v?Object.fromEntries(h.map((x,i)=>[x,v[i]])):null;
  return {timestamp:new Date().toISOString(),version:pin.version,game:accept,checks:pin.checks,
    matrix,bin,controllerLog:log+'.stdout.log',stderr:log+'.stderr.log',sample, ...totals(),
    original:[...state.values()],unstarted:plans.filter(x=>!state.has(x.id)).map(x=>x.id),
    stop:stop(matrix)||plans.some(x=>stop(join(matrix,x.id))),
    instructions:'Only after both writers have exited, locks are free, no STOP, verify pin, Study and latest point. Never repair pending or retry blocked games.',
    cwd:process.cwd(),resume};
}
const replace=(dest,obj)=>{const tmp=dest+'.'+process.pid+'.tmp';fs.writeFileSync(tmp,JSON.stringify(obj,null,2)+'\n');fs.renameSync(tmp,dest)};
function summary(root,record) {
  const code=record.id+'-'+record.day;
  const path=join(watch,'Summary-'+stem+'-'+code+'.json');
  if(fs.existsSync(path))return;
  const out=run+'-Analyze-'+code;
  const task=spawnSync(process.execPath,['tools/RC12Checks/rc12.mjs','analyze',root,'--out='+out],
    {encoding:'utf8',windowsHide:true});
  fs.writeFileSync(out+'.log',task.stdout+'\n'+task.stderr,{flag:'wx'});
  assert.equal(task.status,0,'Analyze failed, inspect '+out+'.log');
  const {career,through,points,clubs,matches,technical,pairs,issues,seasonsConfirmed,checksByArea}=json(join(out,'summary.json'));
  write(path,{career,through,points,clubs,matches,technical,pairs,issues,seasonsConfirmed,checksByArea,record,out});
  info('Summary '+path);
}
function tick(){
  let changed=false, last='', endCount=0;
  for(const plan of plans){
    const id=plan.id,root=join(matrix,id);
    if(!fs.existsSync(join(root,'run.json')))continue;
    const {manifest,points,events}=chain(root);
    assert.deepEqual(manifest.conf,config({pin},id,'delegated',true));assert.equal(manifest.kind,'original');
    const event=events.at(-1),p=points.at(-1);
    if(!p) continue;
    assert(event.run.loadGroup==='parallel'&&event.run.interval===30);
    const prev=state.get(id), failure=event.error??null;
    const terminal=p.to===end||p.status==='blocked'||!!failure;
    if(terminal)endCount++;
    last=id+' '+date(p.to);
    if(prev?.seal===p.link&&prev.failure===failure&&prev.exit===event.complete?.status&&prev.controller===event.run.pid)continue;
    changed=true;
    const record={id,club:plan.club,seed:plan.seed,dynamic:plan.dynamic,controller:event.run.pid,
      started:event.run.started,through:date(p.to),day:p.to,status:p.status,points:points.length,
      path:p.path,seal:p.link,slot:p.sha,rows:p.data,bytes:p.bytes,years:[],failure,exit:event.complete?.status};
    const newYears=[];
    for(const a of points){
      const iso=date(a.to);
      if(!iso.endsWith('-08-01')||a.to===0)continue;
      const y=Number(iso.slice(0,4))-1, tag=id+'-'+y;
      if(!known.has(tag)){
        validSlot(a);
        const data=rows(a), reports=data.filter(x=>x[0]==='season'&&+x[2]===y);
        assert.equal(a.to,august(y+1));
        assert.deepEqual(reports.map(x=>x[3]).sort(),['ВХЛ','КХЛ','НХЛ']);
        assert(reports.every(x=>x[5]==='1'&&+x[8]===y-2025));
        assert.equal(data.filter(x=>x[0]==='archive13'&&+x[2]===y&&+x[5]===0).length,1);
        known.add(tag);newYears.push({y,date:iso,path:a.path,seal:a.link,slot:a.sha});
      }
      record.years.push(y);
    }
    if(!prev||prev.seal!==p.link){validSlot(p);rows(p)}
    if(p.status==='blocked'||failure){
      const bad=failure?+failure.split(';')[0]:p.to;
      record.reason=failure||rows(p).find(x=>x[0]==='failure')?.[2];
      const prior=points.filter(x=>x.to<bad).at(-1);
      if(prior)record.diagnostic={checkpoint:prior.path,date:date(bad),
        command:'node .\\tools\\RC12Checks\\rc12.mjs replay .\\artifacts\\Matrix13\\'+id+' --point='+date(prior.to)+
          ' --until='+date(bad)+' --out=.\\artifacts\\Retry-'+id+'-'+bad+'-'+stem+' --accept='+accept+' --bin=.\\artifacts\\RC12Checks\\'+bin};
    }
    state.set(id,record);
    for(const a of newYears){
      const file=join(watch,'Year-'+stem+'-'+id+'-'+a.y+'.json');
      if(!fs.existsSync(file))write(file,{...memo(),boundary:a,note:'Sealed annual boundaries, subject to complete calendar and finance audit. Counts refer to time of observation.'});
      info('Year '+id+' '+a.date+' '+JSON.stringify(totals()));
    }
    if(terminal&&event.complete)summary(root,record);
  }
  if(changed)info(last+' '+JSON.stringify(totals()));
  replace(target,memo());
  return endCount===9&&[...state.values()].every(r=>r.exit!==undefined);
}
let attempts=0;
do{
  try {
    if(tick()||once==='--once')break;
    attempts=0;
    const idle=Date.now()-fs.statSync(log+'.csv').mtimeMs;
    if(idle>5*60000){info('No fresh process sample. Check writer locks, STOP and stderr.');break;}
  }catch(e){info(String(e.stack).slice(0,700)); if(++attempts>3||once==='--once')throw e;}
  await delay(30000);
}while(true);
info('Observer ended. No game processes launched by this monitor.');
