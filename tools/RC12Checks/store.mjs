import fs from 'node:fs';
import { join, resolve, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import { spawnSync, execFileSync } from 'node:child_process';
import assert from 'node:assert/strict';

export const here = dirname(fileURLToPath(import.meta.url));
export const repo = resolve(here,'../..');
export const read = p => fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'').trimEnd();
export const json = p => JSON.parse(read(p));
export const write = (p,obj) => fs.writeFileSync(p,JSON.stringify(obj,null,2)+'\n',{flag:'wx'});
export const hash = data => createHash('sha256').update(data).digest('hex');
export const digest = p => hash(fs.readFileSync(p));
export const date = n => new Date(Date.UTC(2026,7,1+n)).toISOString().slice(0,10);
export function day(s) {
  const d=(Date.parse(s+'T00:00:00Z')-Date.UTC(2026,7,1))/86400000;
  assert(Number.isInteger(d) && d>=0 && date(d)===s,'Expected YYYY-MM-DD from 2026-08-01');
  return d;
}
export const august = y => day(y+'-08-01');
export const end = august(2036);
export const plans = read(join(here,'runs.csv')).split(/\r?\n/).slice(1).map(s=>{
  const [id,seed,club,dynamic,start,year5,year10]=s.split(',');
  assert(start===date(0) && year5===date(august(2031)) && year10===date(end));
  return {id,seed:+seed,club,dynamic:+dynamic,start,year5,year10};
});
assert.equal(plans.length,9);
assert.equal(new Set(plans.map(p=>p.id)).size,9);
assert.equal(new Set(plans.map(p=>p.seed)).size,9);
assert.equal(hash(plans.map(p=>[p.id,p.seed,p.club,p.dynamic].join(',')).join('\n')),
  '1b9d8319e3acf2cb525a457eaef0260810037c66be8ed698272e851c4d44dbe8','RC9 matrix changed');
export const fourEnd=august(2030);
export const fourPlans=read(join(here,'runs-four.csv')).split(/\r?\n/).slice(1).map((s,i)=>{
  const [id,seed,club,dynamic,start,year3,year4,...extra]=s.split(',');
  const base=plans[i];
  assert.deepEqual([id,+seed,club,+dynamic,start],[base.id,base.seed,base.club,base.dynamic,base.start]);
  assert(!extra.length && year3===date(august(2029)) && year4===date(fourEnd));
  return {id,seed:+seed,club,dynamic:+dynamic,start,year3,year4};
});
assert.equal(fourPlans.length,9);
assert.equal(fourEnd,1461);
export function schedule(profile) {
  assert(['four','decade'].includes(profile),'Unknown profile');
  return profile==='four'
    ? {name:'four',years:4,end:fourEnd,plans:fourPlans,dates:[2027,2028,2029,2030]}
    : {name:'decade',years:10,end,plans,dates:[2031,2036]};
}
export function horizon(pin) {
  if(pin.profile==='four'){
    assert(pin.lastDay===fourEnd && ['0.42.0-rc16-integration','0.42.0-rc17-ai'].includes(pin.version) &&
      !pin.preliminary && /^CF[1-9]\d?$/.test(pin.finance),'Wrong four-season build');
    return schedule('four');
  }
  assert(pin.profile===undefined && !pin.version.includes('-rc14'),'Unknown profile');
  return schedule('decade');
}
export function runtime(bin,profile='decade') {
  bin=resolve(bin || read(join(repo,profile==='four'?'artifacts/RC17Checks/current':'artifacts/RC12Checks/current')));
  const pin=json(join(bin,'pin.json'));
  const selected=horizon(pin);
  assert.equal(selected.name,profile,'Wrong profile for this binary');
  const four=selected.name==='four';
  const checkRef=pin.preview?['write-tree']:['log','-1','--format=%H','--','tests/RC12Checks','tools/RC12Checks','tools/Acceptance17','tools/Acceptance14'];
  const git=(...args)=>execFileSync('git',['-C',repo,...args],{encoding:'utf8',windowsHide:true}).trim();
  assert.equal(git(...checkRef),pin.checks,'Rebuild the study for this checks revision');
  assert(!git('status','--porcelain','--untracked-files=all','--','tests/RC12Checks','tools/RC12Checks','tools/Acceptance17','tools/Acceptance14')
    .split('\n').some(x=>x && (!pin.preview || !/^[MA] /.test(x))),'Uncommitted checks');
  const save13=pin.version==='0.42.0-rc13-g43-save';
  const rc13=save13 || pin.version==='0.42.0-rc13-g43';
  if(four) {
    assert.equal(pin.ledger,2);
    assert.equal(pin.fund,1);
    assert.equal(pin.interval,30);
    assert.equal(pin.finance,'CF1');
    assert.equal(pin.branch,'archive/v'+pin.version);
    assert.equal(pin.files['HockeyOffice.exe'],pin.shipping);
    assert.equal(+read(join(bin,'schema.txt')),pin.schema);
    assert.equal(pin.inputs['ClubFinance65.csv'],'84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0');
    assert.equal(git('branch','--show-current'),'research/rc17-acceptance-v1');
    const inputs=json(join(repo,'tools/Acceptance17/resources.json'));
    for(const [k,v] of Object.entries(inputs))assert.equal(pin.inputs[k],v,k);
    if(pin.version==='0.42.0-rc16-integration'){
      assert.equal(pin.game,'622f3c86435d33da32274cd0eb8434f543829157');
      assert.equal(pin.shipping,'1e1bf4016934850fc223b2f905c900891d0575662fd36ed9f292680c752d2ce3');
      assert.equal(pin.schema,6);
    }
    for(const v of [pin.game,pin.tree,pin.checks])assert.match(v,/^[a-f0-9]{40}$/);
    for(const v of [pin.shipping,pin.inputs['ClubFinance65.csv']])assert.match(v,/^[a-f0-9]{64}$/);
    assert.equal(pin.legacy,'1b108e1462f005715be2139365f8749e68013daaab9847f1fe5d03f324217117');
    assert.equal(pin.starts,digest(join(here,'runs-four.csv')),'Wrong starts file');
  } else if(rc13) {
    assert(!pin.preliminary);
    assert.equal(pin.game,save13?'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe':'7e46dbb19e521a7e1613d01f1c83105fdd4440ac');
    assert.equal(pin.tree,save13?'7e5d2fc15530ba6480de36a47a4d7b215eb9bdfc':'978c187397d37a44e1b0da9e5bc9358f06d7eeb4');
    assert.equal(pin.shipping,save13?'17db8b4120dd4b638f088669f1a298df0df4ba03045f49282ad071ee2fdd9479':'a36e546f3874152fea7a2bf069fd27f40345f1a18900e7bb0e2c6ff89b2c30a1');
    assert.equal(pin.inputs['ClubFinance65.csv'],'84c734bf3ac556fed36caa29b25c0596defd1da032094f6dae22bed7d44f12f0');
  } else assert.equal(pin.version,pin.preliminary?'0.42.0-rc11-finance':'0.42.0-rc12-integration');
  if(!four)assert.equal(pin.finance,'CF1');
  for(const [key,value] of Object.entries(pin.files))
    assert.equal(digest(join(bin,key)),value,'Changed runtime input '+key);
  const exe=join(bin,'Study.exe');
  const env={...process.env,HOCKEY_HOME:join(bin,'isolated')};
  assert(!env.HOCKEY_FINANCE_RC10,'Disable legacy finance override');
  const resources=execFileSync(exe,['inputs'],{cwd:bin,env,encoding:'utf8',windowsHide:true}).trim().split(/\r?\n/);
  assert.equal(resources.shift(),'version;'+pin.version,'Wrong study version');
  pin.embedded=Object.fromEntries(resources.map(x=>x.split(';').slice(1)));
  if(rc13 || four)assert.deepEqual(pin.embedded,pin.resources,'Windows and study resources differ');
  for(const [name,value] of Object.entries(pin.embedded))
    assert.equal(value,pin.inputs[name] || pin.files[name],'Embedded resource '+name);
  for(const [name,value] of Object.entries(pin.inputs))
    assert.equal(pin.embedded[name] || pin.files[name],value,'Snapshot '+name);
  if(!pin.preliminary) {
    const s=json(join(bin,'Snapshots11.json'));
    assert(s.skills==='v61-full' && s.opening==='v2' && s.cutoff==='2026-08-01T00:00:00+03:00','Wrong selection');
    for(const [k,n] of Object.entries({full:'Skills61.gz',vhl:'Opening11.dat',baseline:'Skills344.gz',rc8:'OpeningRC8.dat'}))
      assert.equal(s[k],pin.files[n],n);
    assert.equal(s.raw,'8cb6c3bf599259d86b3b09e03a40045d0b72dcb91490e31eb219515e4b30df23');
  }
  return {bin,pin,exe,env};
}
export function config(rt,id,mode='delegated',full=false) {
  const plan=horizon(rt.pin).plans.find(p=>p.id===id);
  assert(plan && ['delegated','commerce10','manual'].includes(mode),'Unknown career or mode');
  assert(!full || (rt.pin.profile!=='four'||rt.pin.version==='0.42.0-rc17-ai'),'Only RC17 can run four');
  assert(!full || (!rt.pin.preliminary && !rt.pin.preview && mode==='delegated'),'Full run requires accepted build');
  return {format:'rc12.1',plan,mode,full,depth:true,draft:id[0]==='N',sponsors:mode!=='manual',stock:mode!=='manual',
    prices:mode==='delegated',fx:100,bonuses:false,pin:rt.pin};
}
export function create(root,conf,kind='original',origin=null) {
  fs.mkdirSync(root);
  write(join(root,'run.json'),{conf,kind,origin,created:new Date().toISOString()});
}
export const identity = conf=>hash(JSON.stringify(conf));
const pointRE=/^day-\d{5}$/;
const segmentRE=/^segment-\d{5}$/;
export function segments(root){return fs.readdirSync(root).filter(x=>segmentRE.test(x)).sort();}
export function slot(p){return join(p.path,'slot.xml');}
export function validSlot(p){
  assert(p && fs.existsSync(slot(p)) && fs.statSync(slot(p)).size===p.bytes &&
    digest(slot(p))===p.sha,'Damaged checkpoint '+(p?.path || 'missing'));
}
export function rows(p) {
  const file=join(p.path,'rows.csv');
  assert.equal(digest(file),p.data,'Corrupt journal '+file);
  return read(file).split(/\r?\n/).map(s=>s.split(';'));
}
export function chain(root,through=null) {
  const manifest=json(join(root,'run.json'));
  const conf=manifest.conf;
  const profile=horizon(conf.pin);
  assert.deepEqual(conf.plan,profile.plans.find(p=>p.id===conf.plan.id),'Wrong plan for profile');
  const stamp=identity(conf);
  const points=[],events=[];
  const names=segments(root);
  let link='root',prev=-1;
  for(const name of names) {
    const dir=join(root,name);
    const files=fs.readdirSync(dir);
    const run=files.includes('segment.json')?json(join(dir,'segment.json')):null;
    const complete=files.includes('exit.json')?json(join(dir,'exit.json')):null;
    const error=files.includes('error.txt')?read(join(dir,'error.txt')).split(/\r?\n/)[0]:null;
    if(run)assert(run.until<=(conf.full?profile.end:31) && run.parent===link && run.from===prev && run.identity===stamp,'Segment parent '+name);
    const unsealed=files.filter(f=>f.startsWith('pending-')).length;
    for(const f of files.filter(x=>pointRE.test(x)).sort()){
      const path=join(dir,f),seal=join(path,'seal');
      const [v,s,parent,from,to,status,sha,data,bytes,writeMs,readMs,checkMs,rss,peak,wall,load]=read(seal).split(';');
      assert(run && v===conf.format && s===stamp && parent===link && +from===prev && +to===+f.slice(4) &&
        (prev<0?+to===0 && status==='opening':+to>prev) && +to<=run.until,'Checkpoint sequence '+path);
      link=digest(seal);
      prev=+to;
      points.push({name,path,from:+from,to:prev,status,sha,data,bytes:+bytes,writeMs:+writeMs,
        readMs:+readMs,checkMs:+checkMs,rss:+rss,peak:+peak,wall:+wall,load:+load,link,loadGroup:run.loadGroup});
      if(through===prev)return {manifest,points,events,names};
    }
    if(complete)assert(complete.link===link,'Missing or changed final point '+name);
    events.push({name,run,complete,error,unsealed,last:prev});
  }
  assert(through===null,'Requested checkpoint unavailable');
  return {manifest,points,events,names};
}

export function launch(rt,root,until,interval=30,accept='',loadGroup='unknown') {
  const {manifest,points,events,names}=chain(root);
  const {conf}=manifest, {plan:p,mode,full}=conf;
  assert.equal(identity(config(rt,p.id,mode,full)),identity(conf),'Wrong seed, data or revision');
  if(full)assert.equal(accept,rt.pin.game,'Require --accept=<game SHA> to run the full matrix');
  const head=points.at(-1),from=head?.to??-1,parent=head?.link??'root';
  assert(Number.isInteger(interval) && interval>=1 && interval<=366,'Interval 1..366');
  assert(Number.isInteger(until) && until>from && until<=(full?horizon(conf.pin).end:31),'Invalid target or short-run limit');
  assert(!fs.existsSync(join(root,'STOP')),'Remove the STOP marker before resuming');
  if(head) {
    validSlot(head);
    for(const p of points) {
      assert.equal(digest(join(p.path,'rows.csv')),p.data,'Corrupt journal '+p.path);
      validSlot(p);
    }
    assert(head.status!=='blocked','Blocked career. Replay from the prior point into a new directory');
  }
  const last=events.at(-1);
  if(last && !last.complete && last.run?.pid) {
    let alive=true;
    try{process.kill(last.run.pid,0);}catch(e){if(e.code==='ESRCH')alive=false;}
    assert(!alive,'Segment controller still active');
  }
  // A killed process leaves an unsealed tail. Only an explicit game or validation error is terminal.
  assert(!events.some(e=>e.error),'A failed attempt cannot be resumed as an original. Use replay');
  const segment=join(root,'segment-'+String(names.length+1).padStart(5,'0'));
  fs.mkdirSync(segment);
  const key=identity(conf);
  write(join(segment,'segment.tmp'),{from,parent,until,interval,identity:key,pid:process.pid,
    loadGroup,started:new Date().toISOString()});
  fs.renameSync(join(segment,'segment.tmp'),join(segment,'segment.json'));
  const args=[segment,rt.pin.preliminary?'finance':'full',key,mode,p.seed,p.club,p.dynamic,from,until,interval,
    parent,head?slot(head):'-',head?.sha??'-',full?(rt.pin.profile==='four'?'accepted4':'accepted'):'short'].map(String);
  if(rt.pin.profile==='four')args.push(rt.pin.finance);
  const result=spawnSync(rt.exe,args,{cwd:rt.bin,env:rt.env,stdio:'inherit',windowsHide:true});
  const after=chain(root).points.at(-1);
  const marker=join(segment,'exit.tmp');
  write(marker,{status:result.status,signal:result.signal,link:after?.link??'root',finished:new Date().toISOString()});
  fs.renameSync(marker,join(segment,'exit.json'));
  if(result.error)throw result.error;
  assert.equal(result.status,0,'Study stopped. See '+segment);
  assert(after && (after.to===until || after.status==='paused'),'Target missed');
  return after;
}

// Retry/fork is a private copy of a verified prefix. No file in the source is changed.
export function fork(src,dest,through,kind='retry') {
  const {manifest,points}=chain(src,through);
  for(const p of points){validSlot(p);rows(p);}
  create(dest,manifest.conf,kind,{source:resolve(src),through,link:points.at(-1).link});
  for(const p of points) {
    const dir=join(dest,p.name);
    if(!fs.existsSync(dir)) {
      fs.mkdirSync(dir);
      fs.copyFileSync(join(src,p.name,'segment.json'),join(dir,'segment.json'));
    }
    fs.cpSync(p.path,join(dir,'day-'+String(p.to).padStart(5,'0')),{recursive:true,errorOnExist:true,force:false});
  }
  for(const name of segments(dest))write(join(dest,name,'exit.json'),
    {link:points.filter(x=>x.name===name).at(-1).link,status:0,copied:true});
  return chain(dest).points.at(-1);
}
