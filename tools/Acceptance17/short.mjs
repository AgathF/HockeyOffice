import {spawnSync} from 'node:child_process';
import fs from 'node:fs';
import {join,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {json,read,digest,write} from '../RC12Checks/store.mjs';

const dir=resolve(process.argv[2]), b=json(join(dir,'bound.json'));
const seeds=[42191,71473,99017,183221,284113,375019,74699,186581];
const cases=seeds.map(seed=>[String(seed),seed,-1]).concat([['repeat',42191,-1],['reload',42191,0]]);
const exe=join(b.bin,'Probe17.exe');
assert.equal(digest(b.ready),b.readyHash.toLowerCase());
assert.equal(digest(exe),b.observer.toLowerCase());
assert.equal(digest(join(b.bin,'HockeyOffice.exe')),b.exe);
for(const [file,sha] of Object.entries(b.inputs))if(fs.existsSync(join(b.bin,file)))assert.equal(digest(join(b.bin,file)),sha);
const src=json(b.ready);
for(const [file,sha] of Object.entries(src.embeddedResources))if(fs.existsSync(join(b.bin,file)))assert.equal(digest(join(b.bin,file)),sha);
const roots=[];
for(const [id,seed,day] of cases){
  const path=join(dir,id), receipt=join(path,'receipt.json');
  const spec={binding:digest(join(dir,'bound.json')),id,seed,day,team:0,advances:21,args:[true,false]};
  if(!fs.existsSync(receipt)){
    const target=join(path,'trial-'+Date.now());
    fs.mkdirSync(path,{recursive:true});
    const result=spawnSync(exe,[b.exe,target,''+seed,''+day],{cwd:path,encoding:'utf8',windowsHide:true});
    assert.equal(result.status,0,result.stderr||String(result.error));
    write(receipt,{spec,target,proof:digest(join(target,'done')),log:digest(join(target,'local.csv'))});
  }
  const r=json(receipt);
  assert.deepEqual(r.spec,spec);
  assert.equal(digest(join(r.target,'done')),r.proof);
  assert.equal(digest(join(r.target,'local.csv')),r.log);
  const [ms,hash]=read(join(r.target,'done')).split(';');
  assert.equal(digest(join(r.target,'observed.csv')),hash);
  roots.push({id,path:r.target,ms:+ms,hash,log:r.log});
  console.log(id,Math.round(ms)+' ms',hash);
}
for(const r of roots.slice(8)){
  const a=roots[0];
  if(a.hash!==r.hash){
    const lines=x=>read(join(x.path,'observed.csv')).split(/\r?\n/);
    const base=lines(a),next=lines(r),i=base.findIndex((s,i)=>s!==next[i]);
    console.error('First difference',r.id,i,base[i],next[i]);
    process.exitCode=1;
  }
  if(r.id==='repeat')assert.equal(a.log,r.log,'decision trace');
}
if(!fs.existsSync(join(dir,'short.json')))write(join(dir,'short.json'),roots);
else assert.deepEqual(json(join(dir,'short.json')),roots);
