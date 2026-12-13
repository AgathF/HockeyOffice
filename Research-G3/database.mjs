import {DatabaseSync} from 'node:sqlite';
import {csv,game,legacy,by,write,keyed,type,txt,read,season,as_of,base} from './io.mjs';
import {skills,weights} from './model.mjs';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import fs from 'node:fs';
const slots=['LW','C','RW','LD','RD','G'],fields=[...slots,'shoots','catches'],key=['player_id','season','as_of'];
const players=csv('players.csv'),ids=by(players,'player_id'),fit=csv('position-fit.csv'),f=by(fit,'player_id'),ev=csv('position-evidence.csv'),est=csv('skill-estimates.csv'),summary=csv('coverage.csv'),rows=csv('ratings.csv'),audit=csv('review.csv');
const grouped=Object.groupBy(ev,x=>x.player_id);
assert.equal(read(base+'/VERSION').trim(),'0.41.3');
assert.equal(read('position-fit.csv').split(/\r?\n/)[0],[...key,...fields].join(','));
assert.deepEqual(legacy.map(p=>p.id).sort(),fit.map(p=>p.player_id).sort());
assert.equal(legacy.length,2496);assert.equal(players.length,legacy.length);
assert.equal(new Set(players.map(p=>p.player_id)).size,players.length);
assert.equal(new Set(skills.map(p=>p.key)).size,58);
let checked=0;
for(let p of players){
 let row=f[p.player_id],proof=grouped[p.player_id];
 assert.ok(row&&proof&&row.season===season&&row.as_of===as_of);
 assert.ok(/^\d{2}\.\d{2}\.\d{4}$/.test(p.birth_source_raw)&&p.birth_url&&proof.some(x=>x.field==='birth'&&x.value===p.birth_source_raw&&x.url===p.birth_url),p.player_id+' birth reference');
 for(let k of fields){
 let v=row[k];if(v==='')continue;
 assert.ok(slots.includes(k)?/^[0-3]$/.test(v):/^[LR]$/.test(v));
 assert.ok(proof.some(x=>x.field===k&&x.value===v&&x.url&&x.basis&&x.confidence&&x.observed_on),p.player_id+'/'+k);checked++
 }
 if(p.import_status==='HOLD'){assert.ok(fields.every(k=>row[k]===''));continue}
 assert.ok(p.game_position==='G'?row.shoots===''&&row.G==='3':row.catches===''&&row.G==='');
 assert.ok(row.shoots||row.catches||p.player_id==='sim100168');
}
for(let x of ev){
 assert.ok(ids[x.player_id]&&x.season===season&&x.as_of===as_of);
 assert.ok(x.url&&x.basis&&x.observed_on<=as_of&&/^\d{4}-\d\d-\d\d$/.test(x.observed_on),JSON.stringify(x));
 assert.ok(['high','medium','low'].includes(x.confidence),x.confidence);
}
let groups=Object.groupBy(est,x=>x.player_id);
for(let p of players){
 let a=groups[p.player_id]||[];
 assert.equal(a.length,p.import_status==='HOLD'?0:p.game_position==='G'?24:34);
 for(let e of a)assert.ok(+e.value>=1&&+e.value<=99&&e.key.startsWith('g_')===(p.game_position==='G'))
}
for(let x of summary){
 let sub=csv('checkpoints/'+x.league+'/position-fit.csv');assert.deepEqual(sub,fit.filter(y=>ids[y.player_id].league===x.league))
}
const hash=path=>createHash('sha256').update(fs.readFileSync(path)).digest('hex');
let inputs=['VERSION','HockeyOffice/Player.cs','HockeyOffice/PlayerModel.cs','HockeyOffice/MatchPlayer.cs','HockeyOffice/PeriodGame.cs','HockeyOffice/Office.cs','HockeyOffice/People.cs','HockeyOffice/Career.cs','HockeyOffice/Saves.cs','HockeyOffice/Hockey.cs','Lines41.cs','Value41.cs','WageCurve41.cs','Saves41.cs','Academy41.cs','Vhl41.cs','Deals41.cs',...['LeaguePlayers','PlayerEvidence','PlayerRates','VhlAudit','VhlReserve','YouthFull','AgentPool','LeagueClubs','YouthClubs','VhlClubs','ForeignPlayers','PreviousRegular','GoalieHistory','Calendar','VhlCalendar','PlayerMeasurements'].map(x=>x+'.csv')];
write('baseline-sha256.csv',inputs.map(path=>({path,sha256:hash(base+'/'+path)})));
let clubs=[];
for(let team of Object.values(Object.groupBy(players.filter(p=>p.league!=='FA'),p=>p.league+'-'+p.club_id))){
 let rows=team.map(p=>f[p.player_id]),count=k=>rows.filter(r=>r[k]!=='').length;
 clubs.push({league:team[0].league,club_id:team[0].club_id,club:team[0].club,n:team.length,skaters:team.filter(x=>x.game_position!=='G').length,goalies:team.filter(x=>x.game_position==='G').length,shoots:count('shoots'),catches:count('catches'),fit_any:rows.filter(r=>slots.some(s=>r[s]!=='')).length,ld_rd:rows.filter(x=>x.LD||x.RD).length,observed_line:team.filter(x=>+x.line_sample>0).length,usual_line:team.filter(x=>x.usual_line).length})
}
assert.equal(clubs.length,86);write('coverage-clubs.csv',clubs.sort((a,b)=>a.league.localeCompare(b.league)||a.club_id-b.club_id));
const src=[];
for(let group of Object.values(Object.groupBy(ev,x=>x.url))){
 let u=group[0].url;
 src.push({url:u,host:u.startsWith('https:')||u.startsWith('http:')?new URL(u).hostname:'HockeyOffice-Rolling',checked_on:as_of,fields:[...new Set(group.map(x=>x.field))].join('|'),observations:group.length,players:new Set(group.map(x=>x.player_id)).size})
}
write('sources.csv',src);
let sampled=[];
for(let [league,dir] of [['KHL','lines'],['VHL','lines-vhl'],['MHL','lines-mhl']]){
 let a=csv(dir+'/observations.csv'),b=csv(dir+'/games.csv');
 assert.equal(new Set(a.map(x=>x.player_id+'|'+x.date)).size,a.length);
 assert.ok(a.every(x=>ids[x.player_id]&&x.date<=as_of&&x.url&&x.line),'unmatched '+league);
 sampled.push({league,games:b.length,clubs:new Set(a.map(x=>x.club)).size,first:b.map(x=>x.date).sort()[0],last:b.map(x=>x.date).sort().at(-1),observations:a.length,players:new Set(a.map(x=>x.player_id)).size});
}
write('samples.csv',sampled);
let flags=[['source_players',players.length],['position_fields_with_proof',checked],['position_evidence',ev.length],['profiles',rows.length],['skill_values',est.length],['stat_proxy',est.filter(x=>x.method==='stat_proxy').length],['namesake_pairs',csv('identity-links.csv').length/2],['hold',players.filter(x=>x.import_status==='HOLD').length],['disputed_hand',audit.filter(x=>x.reason==='source_conflict').length],['clubs',clubs.length],['source_refs',src.length],['line_dates',sampled.reduce((a,x)=>a+x.observations,0)],['historic_slots',ev.filter(x=>x.field==='historic_slot').length]];
const file='HockeyOffice-G3.sqlite',tmp='Research-G3.tmp.sqlite';
if(fs.existsSync(tmp))fs.unlinkSync(tmp);
const db=new DatabaseSync(tmp);
db.exec('PRAGMA foreign_keys=ON;PRAGMA user_version=1; BEGIN;');
const cols=k=>k.map(x=>'"'+x+'"').join(','), pk='PRIMARY KEY('+cols(key)+')',fk='FOREIGN KEY('+cols(key)+') REFERENCES player('+cols(key)+')';
let ddl=[];
function table(name,a,constraints=[],num=[],ints=[],required=[]){
 if(!a.length)return;let headers=Object.keys(a[0]);
 let decl=headers.map(k=>'"'+k+'" '+(ints.includes(k)?'INTEGER':num.includes(k)?'REAL':'TEXT')+(required.includes(k)?' NOT NULL':''));
 let sql='CREATE TABLE "'+name+'" (\n  '+[...decl,...constraints].join(',\n  ')+'\n) STRICT;';
 ddl.push(sql);db.exec(sql);
 let insert=db.prepare('INSERT INTO "'+name+'" VALUES ('+headers.map(()=>'?').join(',')+')');
 for(let row of a)insert.run(...headers.map(k=>row[k]===''||row[k]==null?null:ints.includes(k)||num.includes(k)?Number(row[k]):String(row[k])));
}
table('player',players,[pk],[],['club_id','birth_year_game','usual_line','line_sample','start_day'],key);
table('position_fit',fit,[pk,fk,...slots.map(s=>'CHECK ("'+s+'" BETWEEN 0 AND 3)'),"CHECK(shoots IN ('L','R'))","CHECK(catches IN ('L','R'))",'CHECK(shoots IS NULL OR catches IS NULL)'],[],slots,key);
table('evidence',ev,[fk,"CHECK(kind IN ('fact','estimate','game'))"],[],[],[...key,'field','basis','url','confidence']);
table('opening_fit',csv('opening/position-fit.csv'),[pk],[],slots,key);
table('opening_dated',csv('opening/dated-only.csv'),[pk],[],slots,key);
table('opening_evidence',csv('opening/position-evidence.csv'),['FOREIGN KEY('+cols(key)+') REFERENCES opening_fit('+cols(key)+')'],[],[],[...key,'field','basis','url','confidence']);
table('opening_coverage',csv('opening/coverage.csv'));
table('height_review',csv('height-review.csv'),[fk],[],['game_cm','ep_cm']);
table('skill',skills,['PRIMARY KEY(key)','CHECK(direction IN (-1,1))'],['beta'],['direction']);
table('estimate',est,['PRIMARY KEY(player_id,season,as_of,key)',fk,'FOREIGN KEY(key) REFERENCES skill(key)','CHECK(value BETWEEN 1 AND 99)'],['observed','exposure','group_rate','weight','prior','legacy_projection','raw'],['value'],[...key,'key','value']);
table('rating',rows,[pk,fk],Object.keys(weights),['ovr','legacy_ovr','delta'],key);
table('role_weight',csv('role-weights.csv'),['PRIMARY KEY(role,key)','FOREIGN KEY(key) REFERENCES skill(key)'],['weight','total']);
table('parameter',csv('skill-parameters.csv'),['PRIMARY KEY(key)','FOREIGN KEY(key) REFERENCES skill(key)'],['k','slope']);
let log=csv('lines/stats.csv').map(x=>({player_id:x.player_id,date:x.date,club:x.club,line:x.line,faceoffs:x.faceoffs,won:'',url:x.url,competition:'KHL'}));
 for(let name of ['vhl','mhl'])if(fs.existsSync('lines-'+name+'/stats.csv'))for(let x of csv('lines-'+name+'/stats.csv'))log.push({player_id:x.player_id,date:x.date,club:x.club,line:x.line,faceoffs:x.faceoffs,won:x.won,url:x.url,competition:name.toUpperCase()});
 table('faceoff_sample',log,['PRIMARY KEY(competition,player_id,date)','CHECK(won IS NULL OR won BETWEEN 0 AND faceoffs)'],[],['line','faceoffs','won']);
 table('issue',audit,[fk]);table('source',src,['PRIMARY KEY(url)'],[],['observations','players']);
table('coverage',summary,[],[],Object.keys(summary[0]).slice(1));table('club_coverage',clubs);table('sample',sampled);table('identity_link',csv('identity-links.csv'),[fk]);table('id_audit',csv('legacy-src/exclusions.csv'));
table('paired_skill',csv('paired-skills.csv'));table('paired_geometry',csv('paired-geometry.csv'));table('line_experiment',csv('line-experiments.csv'));
table('checks',flags.map(([metric,value])=>({metric,value})),['PRIMARY KEY(metric)'],[],['value']);
let views='CREATE INDEX evidence_lookup ON evidence(player_id,field,observed_on);\nCREATE INDEX issue_lookup ON issue(player_id,reason);\nCREATE INDEX player_search ON player(league,club,name);\nCREATE VIEW roster AS SELECT p.*, f.LW,f.C,f.RW,f.LD,f.RD,f.G,f.shoots,f.catches,r.ovr FROM player p JOIN position_fit f USING(player_id,season,as_of) LEFT JOIN rating r USING(player_id,season,as_of);\nCREATE VIEW coach_review AS SELECT p.league,p.name,p.club,p.player_id,r.ovr,r.PP,r.PK,r.shutdown,r.finisher,r.G_PK,r.G_solo FROM player p JOIN rating r USING(player_id,season,as_of);';
db.exec(views);db.exec('COMMIT;');assert.equal(db.prepare('PRAGMA integrity_check').get().integrity_check,'ok');assert.equal(db.prepare('PRAGMA foreign_key_check').all().length,0);
assert.equal(db.prepare('SELECT count(*) n FROM roster').get().n,2496);
assert.equal(db.prepare('SELECT count(*) n FROM position_fit WHERE player_id=? AND shoots IS NULL').get('sim100168').n,1);
db.close();fs.renameSync(tmp,file);
txt('schema.sql','PRAGMA foreign_keys=ON;\nPRAGMA user_version=1;\n'+ddl.join('\n')+'\n'+views+'\n');
write('checks.csv',flags.map(([metric,value])=>({metric,value})));
console.log('integrity OK; foreign keys OK');console.table(Object.fromEntries(flags))
