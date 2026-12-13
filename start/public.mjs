// Public research extract: derived game values and aggregate tests. Keep all raw data on the host.
import {root,join,put,text,sha,write,idx,csv,modes,sorted,checkManifest,manifest} from './util.mjs';
import {verifyPackage} from './validate.mjs';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const label=process.argv[2];assert(/^build-[a-zA-Z0-9_-]+$/.test(label));
const src=join(root,label),out=join(root,'start/public');
checkManifest(src);verifyPackage(src);
assert(!fs.existsSync(out),'Generate in a fresh checkout or use the existing public extract');
const files=['verification.json','versions.json','parameters.csv','holdout.csv'];
for(const name of files)put(join(out,name),text(join(src,name)));
const estimates=new Map();
for(const mode of modes){
 const get=n=>csv(join(src,mode,n+'.csv'));
 for(const f of ['coverage','role-counts','gaps']){
  const rows=get(f);
  const keys=Object.keys(rows[0]).filter(k=>k!=='needed');
  write(join(out,mode+'-'+f+'.csv'),rows,keys)
 }
 for(const s of get('skills-start')){
  assert.equal(s.method,'estimated');assert(['low','medium'].includes(s.confidence));
  const k=s.player_id+'|'+s.key;
  const r=estimates.get(k)||{player_id:s.player_id,key:s.key,strict:'',strict_confidence:'',archive:'',archive_confidence:''};
  assert(!r[mode]);r[mode]=s.value;r[mode+'_confidence']=s.confidence;estimates.set(k,r)
 }
}
write(join(out,'estimates.csv'),sorted([...estimates.values()],'player_id','key'));
put(join(out,'host-manifest.sha256'),sha(join(src,'SHA256.txt'))+'  SHA256.txt\n');
manifest(out);checkManifest(out);
console.log('PASS public estimates',estimates.size,'keys and two coverage summaries')
