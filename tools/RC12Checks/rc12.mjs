// Node 22+, standard modules only. There is deliberately no implicit long run.
import fs from 'node:fs';
import { join,resolve } from 'node:path';
import assert from 'node:assert/strict';
import { runtime, config, create, launch, chain, fork, identity, date, day, horizon, schedule, rows, validSlot,
  slot, json, write } from './store.mjs';
import { history, median, csv } from './history.mjs';
import { analyze } from './analyze.mjs';
import { totals14, passed14 } from './summary14.mjs';
import { proof } from './proof.mjs';
import { Worker } from 'node:worker_threads';
import os from 'node:os';

const [action='verify',...args]=process.argv.slice(2);
const pathArg=args.length && !args[0].startsWith('--')?args.shift():null;
const opts={};
for(const arg of args){
  const m=/^--(id|until|point|interval|mode|accept|out|load|rc9|rc11|bin|seed|profile|workers)=(.+)$/.exec(arg);
  assert(m && !Object.hasOwn(opts,m[1]),'Bad or repeated option '+arg);
  opts[m[1]]=m[2];
}
const profile=opts.profile??'decade';
assert(['four','decade'].includes(profile),'Expected --profile=four or decade');
const root=pathArg?resolve(pathArg):null;
const output=()=>{assert(opts.out,'Supply --out=<fresh directory>');return resolve(opts.out);};
const interval=+(opts.interval??30);
const load=opts.load??'unknown';
const until=opts.until?day(opts.until):undefined;
const point=opts.point?day(opts.point):null;
const accept=opts.accept??'';
assert(['solo','parallel','unknown'].includes(load));
assert(Number.isInteger(interval) && interval>=1 && interval<=366);
function print(s) {
  console.log(s.career,s.kind,s.mode,s.through,'days',s.days,'issues',s.issues);
  for(const entry of s.checksByArea)console.log(entry.join('  '));
}
function verifyExpected(c) {
  if(opts.id)assert.equal(c.plan.id,opts.id,'Wrong career');
  if(opts.seed)assert.equal(c.plan.seed,+opts.seed,'Wrong seed');
  if(opts.mode)assert.equal(c.mode,opts.mode,'Wrong mode');
}
function report(dir,out) {
  assert(!fs.existsSync(out),'Choose a fresh report directory');
  try{return analyze(dir,out);}
  catch(e) {
    // Even when the last seal or payload is unreadable, identify the latest usable prefix.
    let prev=null,bad=null;
    for(const s of fs.readdirSync(dir).filter(x=>/^segment-\d+$/.test(x)).sort()){
      for(const d of fs.readdirSync(join(dir,s)).filter(x=>/^day-\d+$/.test(x)).sort()){
        try {
          bad=+d.slice(4);
          const p=chain(dir,bad).points.at(-1);
          validSlot(p);rows(p);prev=p;
        } catch {break;}
      }
      if(bad!==prev?.to)break;
    }
    const conf=json(join(dir,'run.json')).conf;
    if(!fs.existsSync(out))fs.mkdirSync(out);
    const quote=s=>"'"+s.replaceAll("'","''")+"'";
    const cmd=prev && bad>prev.to?'node '+quote(process.argv[1])+' replay '+quote(dir)+' --point='+date(prev.to)+
      ' --until='+date(bad)+' --out='+quote(dir+'-retry')+(conf.full?' --accept='+conf.pin.game:'')+(conf.pin.profile==='four'?' --profile=four':''):
      'node '+quote(process.argv[1])+' inspect '+quote(dir);
    csv(out,'damage','career date reason lastVerified reproduce',[[conf.plan.id,bad===null?'':date(bad),e.message,prev?slot(prev):'',cmd]]);
    throw e;
  }
}
function inspect() {
  const {manifest,points}=chain(root,point);
  verifyExpected(manifest.conf);
  const last=points.at(-1);
  validSlot(last);
  const a=rows(last);
  console.log(manifest.conf.plan,manifest.kind,manifest.conf.mode,slot(last),last.sha);
  console.log(a.filter(x=>['opening','failure','state'].includes(x[0]) || x[0]==='roster' && x[18]).map(x=>x.join(';')).join('\n'));
}
async function matrix(rt) {
  const {plans,end}=horizon(rt.pin);
  const workers=+(opts.workers??1);
  assert(Number.isInteger(workers) && workers>=1 && workers<=plans.length);
  if(profile==='four')assert(rt.pin.version==='0.42.0-rc17-ai'&&interval===30,'Only the accepted RC17 series at 30 days');
  if(workers>1)assert(profile==='four' && load==='parallel' && rt.pin.ledger===2);
  assert(!opts.id && !opts.mode && !opts.seed && until===undefined && point===null,'Matrix always runs all nine approved starts');
  assert(!rt.pin.preliminary && !rt.pin.preview && rt.pin.game===accept && /^[a-f0-9]{40}$/.test(accept),
    'Matrix disabled. A matching --accept=<integrated SHA> and full data are required');
  const spec={pin:rt.pin,accept,plans};
  if(action==='matrix') {
    fs.mkdirSync(root);
    write(join(root,'matrix.json'),spec);
  } else assert.deepEqual(json(join(root,'matrix.json')),spec,'Different matrix or build');
  const failed=[],queue=plans.slice();
  let stopping=false;
  async function next() {
   while(queue.length && !stopping) {
    if(fs.existsSync(join(root,'STOP')))break;
    const plan=queue.shift();
    const dest=join(root,plan.id);
    const expected=config(rt,plan.id,'delegated',true);
    try {
      if(!fs.existsSync(dest))create(dest,expected);
      else {
        const {manifest,points}=chain(dest);
        assert(manifest.kind==='original' && identity(manifest.conf)===identity(expected),'Different attempt');
        if(points.at(-1)?.to===end){
          const last=points.at(-1);
          validSlot(last);rows(last);
          assert(last.status==='annual','Not a completed season boundary');
          continue;
        }
      }
      if(workers===1)launch(rt,dest,end,interval,accept,load);
      else await new Promise((ok,fail)=>{
        const w=new Worker(new URL('./worker14.mjs',import.meta.url),{
          workerData:{bin:rt.bin,pin:rt.pin,dest,end,interval,accept,load}});
        w.once('error',fail);
        w.once('exit',code=>code===0?ok():fail(Error('Worker exit '+code)));
      });
    } catch(e){failed.push(plan.id);console.error(plan.id,e.message);}
    if(fs.existsSync(join(dest,'STOP')))stopping=true;
   }
  }
  const pool=[];
  for(let n=0;n<workers && queue.length;n++){
    if(n>0){
      await new Promise(r=>setTimeout(r,3000));
      if(os.freemem()<(2+2*(n+1))*2**30 || fs.statfsSync(root).bavail*fs.statfsSync(root).bsize<30*2**30)break;
    }
    pool.push(next());
  }
  await Promise.all(pool);
  if(failed.length)throw Error('Stopped careers '+failed.join(','));
}
function aggregate(out) {
  const m=json(join(root,'matrix.json'));
  const selected=horizon(m.pin);
  const {plans,end,years,dates}=selected;
  assert.equal(profile,selected.name,'Different aggregate profile');
  assert.deepEqual(m.plans,plans,'Matrix starts differ');
  assert(!m.pin.preliminary && !m.pin.preview && m.accept===m.pin.game);
  fs.mkdirSync(out);
  const cases=[],youth=[],all=[];
  for(const p of plans) {
    const dir=join(root,p.id);
    if(!fs.existsSync(join(dir,'run.json'))){cases.push([p.id,'не проверялось','','','']);continue;}
    const r=json(join(dir,'run.json'));
    assert(r.kind==='original' && identity(r.conf)===identity(config({pin:m.pin},p.id,'delegated',true)),
      'Different or repaired attempt '+p.id);
    try {
      const s=report(dir,join(out,p.id));
      all.push(s);
      cases.push([p.id,s.issues?'не пройдено':passed14(s,selected)?'пройдено':'не проверялось',
        s.through,s.days,s.issues]);
    } catch(e){cases.push([p.id,'не пройдено','','',e.message]);}
  }
  for(const league of ['КХЛ','ВХЛ','НХЛ'])for(const d of dates.map(y=>y+'-08-01')){
    const pairs=all.map(s=>{
      const pick=at=>s.development.find(r=>r[0]===at && r[1]===league)?.[7];
      return [pick('2026-08-01'),pick(d)];
    }).filter(a=>a.every(Number.isFinite));
    const a=median(pairs.map(r=>r[0])),b=median(pairs.map(r=>r[1]));
    youth.push([league,d,pairs.length,a,b,years===10 && league==='КХЛ' && pairs.length===9?(b>=.8*a?'пройдено':'не пройдено'):'не проверялось']);
  }
  csv(out,'careers','id status through days issues',cases);
  csv(out,'youth','league date pairedRuns baseline current khlThreshold',youth);
  if(years===4){
    csv(out,'economy','career year slot club currency cash principal overdue income expense borrowed aid due paid adjusted',
      all.flatMap(s=>s.economy.map(r=>[s.career,...r])));
    csv(out,'youngMinutes','career year league minutes u22Minutes share unknownMinutes',
      all.flatMap(s=>s.youngMinutes.map(r=>[s.career,...r])));
    const results=totals14(all,selected);
    write(join(out,'totals.json'),results);
    console.log(results);
    if(!results.passed)process.exitCode=1;
  }
  console.table(cases);
}
function execute(){
  if(!['verify','plan'].includes(action))assert(root,'Supply a directory');
  if(action==='history'){
    assert(opts.rc9 && opts.rc11,'Provide --rc9 and --rc11 artifacts directories');
    return history(root,resolve(opts.rc9),resolve(opts.rc11));
  }
  if(action==='analyze')return print(report(root,output()));
  if(action==='aggregate')return aggregate(output());
  if(action==='inspect')return inspect();
  if(action==='plan'){
    const selected=schedule(profile);
    console.log(JSON.stringify({...selected,until:date(selected.end),mode:'delegated',careerSeasons:selected.years*selected.plans.length},null,2));
    return;
  }
  const rt=runtime(opts.bin,profile);
  const {end}=horizon(rt.pin);
  const {pin}=rt;
  console.log(pin.version,pin.game,'checks',pin.checks,pin.preview?'staged tree':'commit',
    pin.preliminary?'PRELIMINARY v6 / RC8':'v6.1 full / Opening v2',pin.finance);
  if(action==='verify'){
    if(accept)assert(accept===pin.game && !pin.preliminary && !pin.preview,'Wrong accepted version');
    console.log(pin.inputs,'Study',pin.files['Study.exe'],'embedded',Object.keys(pin.embedded).length);
    return;
  }
  if(action==='proof'){
    proof(rt,root);
    for(const id of ['continuous','restart','V1','N1']) {
      const s=report(join(root,id),join(root,'report-'+id));
      assert.equal(s.clubs,84);
      assert.equal(s.days,id.length===2?1:30);
      for(const check of s.checksByArea.slice(1,3))assert.equal(check[1],'пройдено',check[0]);
      if(id==='restart')print(s);
    }
    return;
  }
  if(action==='matrix' || action==='resume-matrix')return matrix(rt);
  if(action==='start'){
    const conf=config(rt,opts.id||'K1',opts.mode);
    verifyExpected(conf);
    assert((until??1)<=31 && point===null && !accept,'Short only');
    create(root,conf,conf.mode==='delegated'?'original':'comparison');
    return launch(rt,root,until??1,interval,'',load);
  }
  if(action==='resume' || action==='replay'){
    const {conf}=json(join(root,'run.json'));
    verifyExpected(conf);
    assert.equal(identity(conf),identity(config(rt,conf.plan.id,conf.mode,conf.full)),'Revision or snapshot mismatch');
    assert(until!==undefined,'Supply --until=YYYY-MM-DD');
    if(conf.full)assert.equal(accept,pin.game,'Match the accepted game SHA');
    if(action==='resume'){
      assert(point===null,'Resume only the latest checkpoint. Use replay to branch');
      return launch(rt,root,until,interval,accept,load);
    }
    assert(point!==null && until>point && until<=(conf.full?end:31),'Replay requires --point and a later target');
    const dest=output();
    fork(root,dest,point);
    return launch(rt,dest,until,interval,accept,load);
  }
  throw Error('Expected verify, start, resume, inspect, replay, proof, history, analyze, matrix, resume-matrix or aggregate');
}
try {await execute();}
catch(e){console.error(e.message);process.exitCode=1;}
