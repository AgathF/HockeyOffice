// Run from the expanded package or point at one/two independent build-* directories.
import assert from 'node:assert/strict';
import {DatabaseSync} from 'node:sqlite';
import {root,join,checkManifest,text,csv,sha,sorted,idx,key,sid,fields,posCols,skCols,modes,L} from './util.mjs';
import {verifyPackage} from './validate.mjs';
const args=process.argv.slice(2);
if(!args.length)args.push('.');
assert(args.length<=2);
const runs=[];
for(let arg of args){
 assert(arg==='.'||/^build-[a-zA-Z0-9_-]+$/.test(arg));
 const folder=join(root,arg);
 checkManifest(folder,'SHA256.txt',arg==='.');
 const result=verifyPackage(folder);
 const meta=JSON.parse(text(join(folder,'verification.json')));
 assert.deepEqual(meta.sqlite,result.sqlite);
 assert.deepEqual(meta.verified.map(({before,...rest})=>rest),result.modes);
 const db=new DatabaseSync(join(folder,'evidence.sqlite'),{readOnly:true});
 const norm=r=>Object.fromEntries(Object.entries(r).map(([k,v])=>[k,String(v??'')]));
 const sql=(table,cols,mode)=>db.prepare('SELECT '+cols.join(',')+' FROM '+table+' WHERE mode=? ORDER BY player_id'+(cols===skCols?',key':'')).all(mode).map(norm);
 for(const mode of modes){
  const read=f=>csv(join(folder,mode,f+'.csv'));
  const position=read('position-fit'),skills=read('skills-start'),people=idx(read('id-map'));
  assert.deepEqual(sql('positions',posCols,mode),position);assert.deepEqual(sql('skills',skCols,mode),skills);
  const exclude=idx(read('field-holds'),r=>r.player_id+'|'+r.field);
  const trial=position.filter(p=>people.get(p.player_id).action==='REVIEW').map(p=>{
   const z={...p};for(let f of fields)if(exclude.has(z.player_id+'|'+f))z[f]='';return z
  });
  assert.deepEqual(sql('trial_positions',posCols,mode),trial);
  assert.deepEqual(sql('trial_skills',skCols,mode),skills);
  for(let lg of L)checkManifest(join(folder,'checkpoints',lg,mode));
  for(let [f,keys] of [['position-fit',['player_id']],['skills-start',['player_id','key']],['profiles-status',['player_id']]]){
   assert.deepEqual(read(f),sorted(L.flatMap(lg=>csv(join(folder,'checkpoints',lg,mode,f+'.csv'))),...keys))
  }
 }
 db.close();
 const manifest=join(folder,'SHA256.txt'),entries=text(manifest).trimEnd().split('\n');
 runs.push({folder,entries,digest:sha(manifest)});
 console.log('PASS',arg,entries.length,'files, SHA256.txt',sha(manifest),'dated-only recalculation, read-only preview',result.sqlite.trial)
}
if(runs.length===2){
 const [a,b]=runs;
 for(const mode of modes)for(const [file,keys] of [['position-fit',['player_id']],['skills-start',['player_id','key']],['sources',['source_id']]]){
  const get=run=>sorted(csv(join(run.folder,mode,file+'.csv')),...keys);
  assert.deepEqual(get(a),get(b))
 }
 const changed=[...new Set([...a.entries,...b.entries])].filter(r=>!a.entries.includes(r)||!b.entries.includes(r));
 assert.deepEqual(changed,[]);assert.equal(a.digest,b.digest);
 console.log('PASS all six sorted exports and every file digest including SQLite are identical')
}
