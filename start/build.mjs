// Offline reconstruction. No external process, game code, RNG, network, or mutable input.
import fs from 'node:fs';
import assert from 'node:assert/strict';
import {root,join,files,sha,text,put,write,csv,idx,sorted,checkManifest,manifest,pick,sum,L,modes,fields,row,posCols,skCols,srcCols,key,sid,checkDate} from './util.mjs';
import {parameters,model,extend,klass,validateInput} from './model.mjs';
import {verifyBaseline,checkMode,counts,validPosition,validSkill} from './validate.mjs';
import {database} from './database.mjs';
import {evaluate} from './evaluation.mjs';

const label=process.argv[2]||'build-repeat';assert(/^build-[a-zA-Z0-9_-]+$/.test(label));
const dest=join(root,label),snapshot=fs.existsSync(join(root,'snapshot'))?join(root,'snapshot'):join(root,'private/frozen');
assert(!fs.existsSync(dest),'Use a new build-* directory');checkManifest(snapshot);
const data=f=>csv(join(snapshot,f+'.csv')),exportTable=(f,a,cols)=>write(join(dest,f+'.csv'),a,cols);
const {players,dictionary}=verifyBaseline(data),obs=data('observations'),obsById=idx(obs,x=>x.rec_id),people=[...players.values()];
validateInput(obs,players);
fs.mkdirSync(dest);fs.cpSync(snapshot,join(dest,'snapshot'),{recursive:true});
for(let file of files(join(root,'start')).filter(x=>!x.includes('/')&&/\.(?:mjs|sql|md)$/.test(x))){
 put(join(dest,'start',file),text(join(root,'start',file)).replaceAll('\r\n','\n'))
}
put(join(dest,'versions.json'),text(join(snapshot,'versions.json')));
exportTable('parameters',parameters);
const cross=evaluate(obs,data('holdout-vhl'));
exportTable('holdout',cross.report);exportTable('holdout-pairs',cross.pairs);
const goalieHistory=data('goalie-history').filter(r=>r.season==='2025/2026'&&r.stage==='РЧ');
const audit=obs.filter(r=>r.role==='G'&&r.feed==='K25').map(r=>{
 const a=goalieHistory.filter(x=>x.player_id===r.player_id);
 const alt=k=>a.length?sum(a,x=>+x[k]):'';
 return {player_id:r.player_id,games:r.games,shots:r.shots,saves:r.saves,seconds:r.seconds,history_games:alt('games'),history_shots:alt('shots'),
  history_saves:alt('saves'),history_seconds:alt('seconds'),verdict:!a.length?'missing':+r.shots===alt('shots')&&+r.saves===alt('saves')?'counts_agree':'difference',
  reference:r.reference,history_refs:a.map(x=>x.reference).join(' | '),use:'context_only'}
});
exportTable('goalie-review',sorted(audit,'player_id'));
let work={};
for(let mode of modes){
 const positions=data(mode+'-positions'),proof=data(mode+'-proof'),start=counts(positions,players);
 const {changes,issues}=extend(positions,proof,players,data('side-docs'),obs,mode,data('tournament-docs')),fit=idx(positions);
 for(let [player_id,field] of [['sim100168','shoots'],['vhl15802','catches']]){
  issues.push({player_id,field,reason:player_id==='sim100168'?'conflicting_hands':'date_conflict',detail:'snapshot/case-refs.csv'})
 }
 const {groups,members,calculations}=model(obs,mode);
 const sources=[],lineage=[],skills=[];
 for(let [i,x] of sorted(proof,'player_id','field','reference','observed_on','origin').entries()){
  const source_id='P'+String(i+1).padStart(6,'0');
  checkDate(x,mode);
  sources.push({source_id,...pick(x,srcCols.slice(1))});
  lineage.push({...pick(x,['player_id','field','value','origin','confidence']),source_id,dated_by:x.dated_by||''})
 }
 const calcs=calculations.map(c=>{
  const source_id='S-'+c.player_id+'-'+c.key;
  sources.push({source_id,source_season:'2025/26',observed_on:c.observed_on,precision:c.precision,reference:'calculations.csv#'+source_id,
    basis:c.basis+'. '+c.group_id+' · '+c.y+'/'+c.n+' · k='+c.k+' · w='+c.weight});
  skills.push({...row(c.player_id),...pick(c,['key','value','method','confidence']),source_id});
  return {source_id,...c}
 });
 let sourceMap=idx(sources,x=>x.source_id);idx(skills,sid);idx(positions,key);
 work[mode]={positions,fit,start,calcs,skills,groups,members,proof:lineage,changes,issues,sources:sorted(sources,'source_id'),sourceMap,
  bySkill:Object.groupBy(skills,x=>x.player_id),profiles:[],coverage:[],gaps:[],exceptions:[],roles:[]}
}
// Independent book-keeping for each game league, both variants. Each checkpoint is verified before moving on.
for(let league of L){
 const roster=people.filter(p=>p.league===league),ids=new Set(roster.map(x=>x.player_id));
 for(let mode of modes){
  const w=work[mode],position=roster.map(x=>w.fit.get(x.player_id)),skill=w.skills.filter(x=>ids.has(x.player_id));
  for(let p of position)validPosition(p,players);for(let r of skill)validSkill({...r,value:String(r.value)},players,dictionary,w.sourceMap);
  const proofIds=new Set(w.proof.filter(x=>ids.has(x.player_id)).map(x=>x.player_id+'|'+x.field));
  for(let p of position)for(let f of fields)assert.equal(!!p[f],proofIds.has(p.player_id+'|'+f));
  const profiles=roster.map(p=>{
   const player_id=p.player_id,cl=klass(p),expected=cl==='S'?34:24,items=w.bySkill[player_id]||[],n=items.length;
   assert(n<=expected&&(!n||p.action==='REVIEW'));
   const status=p.action!=='REVIEW'?'blocked':n===expected?'complete':n?'partial':'empty';
   const reasons=[];
   if(status==='blocked')reasons.push(p.action);
   if(status==='empty')reasons.push('insufficient_evidence');
   if(p.case_id)reasons.push('case_'+p.case_id);
   if(p.flags||p.age_status!=='identity_only')reasons.push('verify_identity');
   for(let q of w.issues.filter(x=>x.player_id===player_id))reasons.push(q.reason);
   if(reasons.length)w.exceptions.push({player_id,reason:reasons.join('|'),action:p.action,start_day:p.start_day,case_id:p.case_id,detail:w.issues.find(x=>x.player_id===player_id)?.detail||p.flags});
   return {player_id,league,class:cl,status,expected,available:n,missing:expected-n,prior:items.filter(x=>x.method==='prior').length,action:p.action}
  });
  w.profiles.push(...profiles);
  for(let cl of ['S','G']){
   let list=profiles.filter(x=>x.class===cl),n=sum(list,x=>x.available),pri=sum(list,x=>x.prior);
   const count=status=>list.filter(x=>x.status===status).length;
   w.coverage.push({league,class:cl,total:list.length,complete:count('complete'),partial:count('partial'),empty:count('empty'),
    incomplete_incl_empty:count('partial')+count('empty'),blocked:count('blocked'),deferred:list.filter(x=>x.action==='DEFER').length,skills:n,
    missing:sum(list,x=>x.missing),prior:pri,prior_share:n?pri/n:'',estimated:n-pri});
   for(let d of dictionary.values())if(d.class===cl){
    const c=skill.filter(x=>x.key===d.key).length;
    w.gaps.push({league,class:cl,key:d.key,name:d.name,eligible:list.length-count('blocked'),with_value:c,missing_eligible:list.length-count('blocked')-c,
     blocked:count('blocked'),needed:d.observable})
   }
  }
  w.roles.push({league,total:position.length,...counts(position,players),...Object.fromEntries(fields.map(f=>['known_'+f,position.filter(p=>p[f]).length]))});
  const checkpoint=join(dest,'checkpoints',league,mode);
  write(join(checkpoint,'position-fit.csv'),position,posCols);write(join(checkpoint,'skills-start.csv'),skill,skCols);
  write(join(checkpoint,'profiles-status.csv'),profiles);manifest(checkpoint);checkManifest(checkpoint);
  console.log('PASS',league,mode,position.length,'IDs,',skill.length,'skills,',profiles.filter(x=>x.available).length,'profiles with evidence')
 }
}
const verified=[];
for(let mode of modes){
 const w=work[mode],out=(f,a,c)=>exportTable(mode+'/'+f,a,c);
 out('position-fit',w.positions,posCols);out('skills-start',w.skills,skCols);out('sources',w.sources,srcCols);
 out('id-map',people);out('calculations',w.calcs);out('cohorts',w.groups);out('cohort-inputs',w.members);
 out('position-proof',w.proof);out('changes',w.changes);out('coverage',w.coverage);out('gaps',w.gaps);
 out('field-holds',sorted(w.issues.map(x=>({...x,baseline:w.fit.get(x.player_id)[x.field],import_action:'skip_field'})),'player_id'));
 out('profiles-status',sorted(w.profiles,'player_id'));out('exceptions',sorted(w.exceptions,'player_id'));out('role-counts',w.roles);
 const base=join(dest,mode),before=w.start;
 const a=checkMode(dest,mode,players,dictionary,data,obsById);verified.push({...a,before});
 for(let [f,keys] of [['position-fit',['player_id']],['skills-start',['player_id','key']],['profiles-status',['player_id']]]){
  assert.deepEqual(csv(join(base,f+'.csv')),sorted(L.flatMap(lg=>csv(join(dest,'checkpoints',lg,mode,f+'.csv'))),...keys))
 }
 console.log('PASS',a)
}
const sqlite=database(dest);
put(join(dest,'verification.json'),JSON.stringify({verified,sqlite},null,2)+'\n');
console.log('PASS',sqlite);
if(fs.existsSync(join(dest,'start/REPORT.md')))put(join(dest,'REPORT.md'),text(join(dest,'start/REPORT.md')));
if(fs.existsSync(join(dest,'start/README.md')))put(join(dest,'README.md'),text(join(dest,'start/README.md')).replace('](INPUTS.md)','](start/INPUTS.md)').replace('](schema.sql)','](start/schema.sql)'));
manifest(dest);checkManifest(dest);console.log('PASS tree',sha(join(dest,'SHA256.txt')))
