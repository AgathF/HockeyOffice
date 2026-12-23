// Separate copies for a direct, ordinary Advance and the next day after year four.
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import {spawnSync} from 'node:child_process';
import assert from 'node:assert/strict';
import {runtime,chain,slot,rows,validSlot,json,identity,config,date,digest} from '../RC12Checks/store.mjs';
const [base,mode,id,arg,folder]=process.argv.slice(2);
const series=resolve(base),target=join(series,'careers'),opts=json(join(series,'checked.json'));
const rt=runtime(opts.bin,'four');
assert.equal(opts.pin,digest(join(rt.bin,'pin.json')).toUpperCase());
const {manifest,points}=chain(join(target,id),+arg);
assert.equal(manifest.kind,'original');
assert.equal(identity(manifest.conf),identity(config(rt,id,'delegated',true)));
const p=points.at(-1),q=points.at(-2);
const root=resolve(folder);
fs.mkdirSync(root);
function copyPoint(a){
  validSlot(a);rows(a);
  const dir=join(root,date(a.to));
  fs.mkdirSync(dir);
  for(const name of ['slot.xml','rows.csv','seal']){
    const source=join(a.path,name);
    fs.copyFileSync(source,join(dir,name),fs.constants.COPYFILE_EXCL);
    assert.equal(digest(source),digest(join(dir,name)));
  }
  return join(dir,'slot.xml');
}
assert(['direct14','beyond14'].includes(mode));
if(mode==='beyond14')assert.equal(p.status,'annual');
const args=mode==='beyond14'?[mode,copyPoint(p),p.sha]:[mode,copyPoint(q),copyPoint(p)];
const result=spawnSync(rt.exe,args,{env:{...rt.env,HOCKEY_HOME:join(root,'isolated')},cwd:rt.bin,encoding:'utf8',windowsHide:true});
const evidence={id,mode,game:opts.game,checks:opts.checks,from:mode==='beyond14'?p.to:q.to,to:mode==='beyond14'?p.to+1:p.to,
  input:p.sha,code:result.status,result:result.stdout.trim(),error:result.stderr.trim()};
fs.writeFileSync(join(root,'result.json'),JSON.stringify(evidence,null,2));
validSlot(p);
console.log(evidence);
assert.equal(result.status,0);assert(result.stdout.startsWith('PASS'));
if(mode==='beyond14')assert(result.stdout.includes('2030-08-02'));
