import {DatabaseSync} from 'node:sqlite';
import {root,join,files,csv,text,put,modes} from './util.mjs';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const quote=k=>{assert(/^[a-zA-Z0-9_]+$/.test(k));return '"'+k+'"'};
export function database(dest){
 const file=join(dest,'evidence.sqlite');assert(!fs.existsSync(file));
 const db=new DatabaseSync(file);
 db.exec(text(join(root,'start/schema.sql')));db.exec('BEGIN');
 const load=(t,rows,mode='',extra=null)=>{
  if(!rows.length)return;
  const keys=Object.keys(rows[0]),cols=mode?['mode',...keys]:keys;
  if(extra!==null){
   const links=cols.filter(k=>['player_id','target','key'].includes(k)).map(k=>'FOREIGN KEY('+quote(k)+') REFERENCES '+(k==='key'?'dictionary':'id_map'));
   const fields=cols.map(k=>quote(k)+' TEXT');
   db.exec('CREATE TABLE '+quote(t)+'('+[...fields,...links,...extra].join(',')+') STRICT');
  }
  const cmd=db.prepare('INSERT INTO '+quote(t)+' ('+cols.map(quote).join(',')+') VALUES('+cols.map(()=>'?').join(',')+')');
  for(let r of rows)try{cmd.run(...(mode?[mode]:[]),...keys.map(k=>r[k]===''?null:r[k]))}catch(e){throw Error(t+' '+mode+' '+JSON.stringify(r).slice(0,200),{cause:e})}
 };
 for(let t of ['id-map','dictionary','identity','events','observations'])load(t.replaceAll('-','_'),csv(join(dest,'snapshot',t+'.csv')));
 load('parameters',csv(join(dest,'parameters.csv')));
 const pk={conflicts:['PRIMARY KEY(case_id)'],'case-refs':['PRIMARY KEY(evidence_id)','FOREIGN KEY(case_id) REFERENCES conflicts'],
  'version-review':['PRIMARY KEY(player_id)'],generated:['PRIMARY KEY(excluded_id)'],'input-hashes':['PRIMARY KEY(path)']};
 for(let t of ['conflicts','case-refs','links','loader-decisions','side-docs','tournament-docs','goalie-history','version-review','junior-review','generated','audit','input-hashes','capture-hashes','holdout-vhl','baseline']){
  load(t.replaceAll('-','_'),csv(join(dest,'snapshot',t+'.csv')),'',pk[t]||[])
 }
 for(let t of ['holdout','holdout-pairs','goalie-review'])load(t.replaceAll('-','_'),csv(join(dest,t+'.csv')),'',[]);
 for(let mode of modes){
  const read=f=>csv(join(dest,mode,f+'.csv'));
  for(let [t,f] of Object.entries({positions:'position-fit',sources:'sources',position_proof:'position-proof',cohorts:'cohorts',cohort_inputs:'cohort-inputs',skills:'skills-start',calculations:'calculations'}))load(t,read(f),mode);
  load('personal_inputs',read('calculations').flatMap(c=>c.records.split(' ').map(rec_id=>({source_id:c.source_id,rec_id}))),mode);
  load('field_holds',read('field-holds'),mode);
  for(let t of ['changes','exceptions','coverage','gaps','profiles-status','role-counts']){
   let rows=read(t);if(!rows.length)continue;
   load(t.replaceAll('-','_'),rows,mode,mode==='strict'?[]:null)
  }
 }
 db.exec('COMMIT');db.close();
 return checkDatabase(file)
}
export function checkDatabase(file){
 const db=new DatabaseSync(file,{readOnly:true});
 const ok=db.prepare('PRAGMA integrity_check').all(),fk=db.prepare('PRAGMA foreign_key_check').all();
 assert.equal(ok.length,1);assert.equal(ok[0].integrity_check,'ok');assert.equal(fk.length,0);
 const count=sql=>db.prepare('SELECT COUNT(*) AS n FROM '+sql).get().n;
 assert.equal(count('positions'),4992);assert.equal(count('id_map'),2496);
 assert.equal(count("events e JOIN events c ON e.canonical=c.event WHERE e.fixture!=c.fixture OR c.canonical!=c.event OR e.observed_on!=c.observed_on"),0);
 assert.equal(count("events e WHERE NOT EXISTS (SELECT 1 FROM observations o WHERE o.event=e.event)"),0);
 assert.equal(count('events'),538);assert.equal(count("events WHERE usage='goalies_only'"),31);
 const games=count("events WHERE usage='single_box'");assert.equal(games,507);
 assert.equal(count('skills'),count('calculations'));
 assert.equal(count("personal_inputs p JOIN observations o USING(rec_id) JOIN calculations c USING(mode,source_id) WHERE o.player_id IS NULL OR c.player_id!=o.player_id OR (c.mode='strict' AND o.precision!='day')"),0);
 assert.equal(count("cohort_inputs i JOIN observations o USING(rec_id) WHERE i.mode='strict' AND o.precision!='day'"),0);
 assert.equal(count("sources s WHERE NOT EXISTS (SELECT 1 FROM skills p WHERE p.mode=s.mode AND p.source_id=s.source_id) AND NOT EXISTS (SELECT 1 FROM position_proof p WHERE p.mode=s.mode AND p.source_id=s.source_id)"),0);
 const trial=modes.map(mode=>{
  const q=(table,extra='')=>count(table+" WHERE mode='"+mode+"'"+extra);
  const eligible=q('trial_positions'),shoots=q('trial_positions',' AND shoots IS NOT NULL'),catches=q('trial_positions',' AND catches IS NOT NULL');
  const skills=q('trial_skills'),excluded_fields=q('field_holds',' AND baseline IS NOT NULL');
  assert.equal(eligible,2474);assert.equal(skills,q('skills'));assert.equal(q('field_holds'),11);
  assert.deepEqual([shoots,catches,excluded_fields],mode==='strict'?[234,45,0]:[1614,52,8]);
  return {mode,eligible,shoots,catches,excluded_fields,skills}
 });
 assert.equal(count("trial_positions p JOIN field_holds h USING(mode,player_id) WHERE (h.field='shoots' AND p.shoots IS NOT NULL) OR (h.field='catches' AND p.catches IS NOT NULL)"),0);
 const out={integrity_check:'ok',foreign_key_errors:0,games,observations:count('observations'),skills:count('skills'),personal_links:count('personal_inputs'),cohort_links:count('cohort_inputs'),trial};
 db.close();return out
}
