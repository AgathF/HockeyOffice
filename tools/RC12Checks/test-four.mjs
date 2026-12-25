// No matrix. Use an isolated two-day career and synthetic summaries.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { join,resolve } from 'node:path';
import { execFileSync,spawnSync } from 'node:child_process';
import { schedule,horizon,config,create,launch,chain,runtime,validSlot,rows,write,date,day,identity,here } from './store.mjs';
import { analyze } from './analyze.mjs';
import { totals14 } from './summary14.mjs';

const root=resolve(process.argv[2]);
fs.mkdirSync(root);
const rt=runtime(process.argv[3],'four'),h=horizon(rt.pin);
assert.equal(date(h.end),'2030-08-01');
assert.equal(date(h.end+1),'2030-08-02');
assert.equal(day('2029-08-01'),1096);
assert.equal(schedule('decade').end,3653);
assert.deepEqual(h.plans.map(p=>p.id),['K1','K2','K3','V1','V2','V3','N1','N2','N3']);
assert.throws(()=>runtime(rt.bin,'decade'),/Wrong profile/);
assert.throws(()=>horizon({...rt.pin,version:'0.42.0-rc13-g43-save'}));
assert.throws(()=>horizon({...rt.pin,lastDay:3653}));
const sample=h.plans.map(p=>({career:p.id,careerSeasons:4,seasonsConfirmed:12,days:1461,
  through:date(h.end),provisional:false,atEnd:true,issues:0}));
assert.equal(totals14(sample,h).seasons,36);
assert(totals14(sample,h).passed);
for(const diff of [{atEnd:false},{issues:1},{careerSeasons:3},{through:'2030-08-02'},{days:1460},{seasonsConfirmed:11},{provisional:true}])
  assert(!totals14([...sample.slice(1),{...sample[0],...diff}],h).passed);
assert(!totals14(sample.slice(1),h).passed);
assert.throws(()=>totals14([...sample,sample[0]],h));
for(const test of ['check-horizon','check-forfeit'])
  console.log(execFileSync(rt.exe,[test],{cwd:rt.bin,env:rt.env,windowsHide:true,encoding:'utf8'}).trim());
const bad=join(root,'past-limit');
fs.mkdirSync(bad);
const no=spawnSync(rt.exe,[bad,'full','test','delegated','42191','0','0','-1','1462','30','root','-','-','short',rt.pin.finance],
  {cwd:rt.bin,env:rt.env,windowsHide:true,encoding:'utf8'});
assert(no.status===1 && /Out of scope/.test(no.stderr) && !fs.existsSync(join(bad,'day-00000')));
const run=join(root,'probe');
const conf=config(rt,'K1');
create(run,conf,'restart-test');
launch(rt,run,1);
const old=chain(run).points.at(-1);
const pending=join(run,'segment-00002','pending-test');
fs.mkdirSync(pending,{recursive:true});
write(join(run,'segment-00002','segment.json'),{parent:old.link,from:1,until:2,identity:identity(conf)});
fs.writeFileSync(join(pending,'rows.csv'),'day;2;interrupted');
assert.throws(()=>launch({...rt,pin:{...rt.pin,game:'0'.repeat(40)}},run,2),/revision/);
assert.throws(()=>launch(rt,run,32),/short-run limit/);
const end=launch(rt,run,2);
assert.equal(end.to,2);
validSlot(end);rows(end);
const summary=analyze(run,join(root,'analysis'));
assert(summary.provisional && summary.days===2 && summary.incomplete===1 && summary.issues===0);
assert(!summary.checksByArea.some(r=>/2031|Десять/.test(r[0])));
assert.equal(chain(run).points[1].link,old.link);
if(!rt.pin.preview){
  const example=join(root,'empty');
  fs.mkdirSync(example);
  write(join(example,'matrix.json'),{pin:rt.pin,accept:rt.pin.game,plans:h.plans});
  const out=join(root,'empty-report');
  const aggregate=spawnSync(process.execPath,[join(here,'rc12.mjs'),'aggregate',example,'--profile=four','--out='+out],
    {windowsHide:true,encoding:'utf8'});
  assert.equal(aggregate.status,1);
  const empty=JSON.parse(fs.readFileSync(join(out,'totals.json')));
  assert(!empty.passed && empty.target===36 && empty.seasons===0);
  if(rt.pin.version==='0.42.0-rc17-ai'){
  const trial=join(root,'limited');
  create(trial,config(rt,'N1','delegated',true),'control');
  assert.throws(()=>launch(rt,trial,h.end+1,30,rt.pin.game),/target/);
  assert.throws(()=>launch(rt,trial,1,30,'0'.repeat(40)),/accept/);
  launch(rt,trial,1,30,rt.pin.game);
  assert.equal(chain(trial).points.at(-1).to,1);
  }else assert.throws(()=>config(rt,'N1','delegated',true),/Only RC17/);
}
console.log('PASS four-season plan, refusal, interruption, resume, summaries. No matrix.');
