// Read-only observer. Only closed points count. A pending day is informational.
import fs from 'node:fs';
import {join,resolve} from 'node:path';
import os from 'node:os';
import {chain,slot,digest,validSlot,date,json,schedule,config,identity} from '../RC12Checks/store.mjs';
import assert from 'node:assert/strict';
const [base,mode,pid]=process.argv.slice(2);
const series=resolve(base),target=join(series,'careers'),opts=json(join(series,'launch.json'));
const {plans}=schedule('four');
const cache=new Set();
let past=os.cpus();
function load(){
  const curr=os.cpus();
  const totals=a=>a.reduce(([sum,idle],c)=>[sum+Object.values(c.times).reduce((x,y)=>x+y,0),idle+c.times.idle],[0,0]);
  const [a,b]=totals(past),[c,d]=totals(curr);past=curr;
  return c>a?Math.round(100*(1-(d-b)/(c-a))):null;
}
function replace(name,value) {
  const dst=join(series,name),tmp=dst+'.'+process.pid+'.tmp';
  fs.writeFileSync(tmp,value);
  fs.renameSync(tmp,dst);
}
function alive(n) {
  try{process.kill(n,0);return true;}catch(e){return e.code!=='ESRCH';}
}
function observe(p,meta){
  const dir=join(target,p.id), info={id:p.id,club:p.club,seed:p.seed,dynamic:p.dynamic,dir,day:null,
     date:null,seasons:0,points:0,state:'в очереди',checkpoint:null};
  try {
    if(!fs.existsSync(join(dir,'run.json')))return info;
    const {manifest,points,events}=chain(dir), e=events.at(-1),last=points.at(-1);
    assert.equal(manifest.kind,'original');
    assert.equal(identity(manifest.conf),identity(config({pin:meta.pin},p.id,'delegated',true)));
    for(const a of points){
      assert(a.to-a.from<=30);
      if(!cache.has(a.link)){
        validSlot(a);assert.equal(digest(join(a.path,'rows.csv')),a.data);
        cache.add(a.link);
      }
    }
    const years=points.filter(a=>a.status==='annual').map(a=>a.to);
    assert.deepEqual(years,[365,731,1096,1461].filter(n=>n<=(last?.to??-1) && n!== (last?.status==='blocked'?last.to:-1)));
    if(last)Object.assign(info,{day:last.to,date:date(last.to),seasons:years.length,points:points.length,
      checkpoint:slot(last),sha:last.sha,status:last.status,year3:years.includes(1096)});
    const busy=e?.run?.pid && !e.complete && alive(e.run.pid);
    info.state=e?.error || last?.status==='blocked'?'отказ':busy?'идёт':
      last?.to===1461 && e?.complete?.status===0 && last.status==='annual'?'завершена':
      !e?'подготовка':e.complete?.status===0?'пауза':'прерывание';
    info.failure=e?.error??null;
    info.pid=busy?e.run.pid:null;
    info.segment=e?.name;
    if(busy){
      const segment=join(dir,e.name);
      try{
        const pending=fs.readdirSync(segment).find(n=>n.startsWith('pending-'));
        const path=join(segment,pending,'rows.csv'), size=fs.statSync(path).size;
        const data=Buffer.alloc(Math.min(size,262144));
        const fd=fs.openSync(path,'r');
        try{fs.readSync(fd,data,0,data.length,size-data.length);}finally{fs.closeSync(fd);}
        const day=+(Array.from(data.toString('utf8').matchAll(/^day;(\d+);.*\r?\n/gm)).at(-1)?.[1]);
        if(day>info.day){info.pendingDay=day;info.pendingDate=date(day);}
      }catch{} // the writer can seal and rename between two reads
    }
    return info;
  }catch(err){
    if(mode==='verify')throw err;
    return {...info,state:'нужна проверка',error:err.message};
  }
}
function refresh(){
  const meta=fs.existsSync(join(target,'matrix.json'))?json(join(target,'matrix.json')):null;
  if(meta){
    assert.deepEqual(meta.plans,plans);
    assert.equal(meta.accept,opts.game);
    assert.equal(meta.pin.checks,opts.checks);
    assert.equal(meta.pin.files['Study.exe'],opts.study);
  } else assert.notEqual(mode,'verify');
  const careers=plans.map(p=>observe(p,meta));
  const disk=fs.statfsSync(series);
  const sum=k=>careers.reduce((n,r)=>n+(r[k]??0),0);
  const gb=n=>Math.round(n/2**30*10)/10;
  const report={updated:new Date().toISOString(),started:opts.started,version:opts.version,game:opts.game,
    checks:opts.checks,profile:'four',interval:30,bin:opts.bin,series,target,workers:opts.workers,
    cpuPct:load(),ramFreeGiB:gb(os.freemem()),diskFreeGiB:gb(disk.bavail*disk.bsize),
    resume:opts.resume,verifiedDays:sum('day'),boundaries:sum('seasons'),checkpoints:sum('points'),
    finished:careers.filter(r=>r.state==='завершена').length,careers};
  if(mode==='verify')return;
  const lines=['HockeyOffice '+opts.version+' · '+report.updated,
    'Подтверждённые точки. Итог по трём лигам сверяет aggregate.',
    ...careers.map(i=>[i.id,i.state,i.date??'—',i.seasons+'/4',i.points+' точек',
      i.pendingDate?'текущий день '+i.pendingDate+' без подтверждения':'',i.error??i.failure??'',i.checkpoint??i.dir].filter(Boolean).join('   ')),
    'Завершено '+report.finished+'/9, границ '+report.boundaries+'/36, дней '+report.verifiedDays+'/13149.',
    'После технической остановки и выхода всех писателей',opts.resume,opts.bin,target];
  replace('progress.json',JSON.stringify(report,null,2)+'\n');
  replace('progress.txt','\ufeff'+lines.join('\r\n')+'\r\n');
}
do {
  try { refresh(); }catch(e){ if(mode!=='watch')throw e;console.error(e.message); }
  if(mode!=='watch'|| !alive(+pid))break;
  await new Promise(r=>setTimeout(r,20000));
}while(true);
