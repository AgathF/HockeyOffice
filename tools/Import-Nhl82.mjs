// An explicit local experiment. Never run from build.ps1 or on network clients.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import { gzipSync } from 'node:zlib';
import assert from 'node:assert/strict';

const root=path.dirname(path.dirname(fileURLToPath(import.meta.url)));
const db=path.resolve(process.argv[2] || path.join(root,'..','Research-NHL-v3','research','nhl','local','NHL-Opening-v3'));
const aliases=path.resolve(process.argv[3] || path.join(root,'..','Research-PlayerSkills-v3','research','skills3','local','stage','PlayerIdentity.jsonl'));
const manifest=JSON.parse(fs.readFileSync(path.join(db,'manifest.json'),'utf8').replace(/^\uFEFF/,''));
const cutoff='2026-08-01';
assert.equal(manifest.package,'NHL-Opening-v3');
assert.equal(manifest.cutoff,cutoff);
assert.equal(manifest.schema_version,'3.0.0');
assert.equal(manifest.automatic_import,false);

// CSV mirrors of the local Parquet tables are checked against the same manifest.
// Semicolon-separated, double quotes escaped by doubling. Empty fields stay unknown.
function csv(bytes) {
  const s=bytes.toString('utf8').replace(/^\uFEFF/,'');
  let headers, row=[], field='', quote=false;
  const rows=[];
  for(let i=0;i<=s.length;i++){
    const c=s[i]??'\n';
    if(c==='"' && (quote || !field.length)){
      if(quote && s[i+1]==='"'){ field+='"'; i++; }
      else quote=!quote;
    } else if(!quote && (c===';' || c==='\n' || c==='\r')){
      if(c!==';' && !row.length && !field) continue;
      row.push(field); field='';
      if(c===';') continue;
      if(!headers) headers=row;
      else {
        assert.equal(row.length,headers.length,'Unexpected number of columns near '+row[0]);
        const obj={};
        for(let j=0;j<row.length;j++) obj[headers[j]]=row[j];
        rows.push(obj);
      }
      row=[];
    } else field+=c;
  }
  assert(!quote,'Unterminated CSV field');
  return rows;
}
function table(name) {
  const meta=manifest.tables.find(t=>t.name===name);
  const bytes=fs.readFileSync(path.join(db,'exports','csv',name+'.csv'));
  assert.equal(createHash('sha256').update(bytes).digest('hex'),meta.csv_sha256,'Wrong snapshot: '+name);
  const rows=csv(bytes);
  assert.equal(rows.length,meta.rows,name);
  return rows;
}
function indexed(name,key='nhl_id'){
  const rows=table(name);
  const byId=new Map(rows.map(x=>[x[key],x]));
  assert.equal(byId.size,rows.length,'Non-unique key in '+name);
  return byId;
}
const sections=['G82\t1\t2026-08-01\texperiment-host-only'];
function emit(name,rows,keys){
  const columns=keys.split(' ');
  sections.push('@'+name,columns.join('\t'));
  for(const row of rows){
    const fields=columns.map(k=>{ assert(Object.hasOwn(row,k),name+' missing '+k); return row[k]??''; });
    assert(fields.every(f=>!/[\t\r\n]/.test(String(f))),'Bad TSV field in '+name);
    sections.push(fields.join('\t'));
  }
}

const clubs=indexed('CareerReadiness','club');
const opening=indexed('OpeningRosterAugust'), roster=indexed('ProjectedSeasonRoster'), lines=indexed('ProjectedLinesV3');
const contracts=indexed('ContractObligations'), people=indexed('PlayerAvailability'), ids=indexed('PlayerIdentities');
const profiles=indexed('ImportProfilesV3'), ratings=indexed('PlayerProfileV3'), bios=indexed('Players');
const rights=indexed('AugustRights'), reviews=indexed('AugustTermReviews');
const holds=new Set(table('ImportBlockers').filter(b=>b.severity==='hold').map(b=>b.nhl_id));
const localIds=new Set(['LeaguePlayers','VhlReserve','AgentPool','YouthFull','ForeignPlayers','PlayerMeasurements']
  .flatMap(file=>csv(fs.readFileSync(path.join(root,file+'.csv'))).map(p=>p.id)));
const bridge=new Map();
if(fs.existsSync(aliases)){
  for(const s of fs.readFileSync(aliases,'utf8').split(/\r?\n/).filter(Boolean)){
    const row=JSON.parse(s);
    if(row.league==='NHL' && row.as_of===cutoff) bridge.set(String(row.nhl_id),row);
  }
}
const statistics=new Map();
for(const line of table('HistoricalStatistics')){
  if(line.league!=='NHL' || line.game_type!=='2' || Number(line.season)>20252026 || !line.gp)continue;
  const prev=statistics.get(line.nhl_id) || {maxgp:0,six:0};
  prev.maxgp=Math.max(prev.maxgp,Number(line.gp)); if(Number(line.gp)>=6)prev.six++;
  statistics.set(line.nhl_id,prev);
}
function datedUfa(id){
  const p=people.get(id), source=rights.get(id);
  return p?.state==='UFA' && !p.club && !p.organization && !p.contract_owner && !p.actual_team &&
    !p.loan_status && !p.rights_owner && p.outside_contract==='0' && !holds.has(id) && !contracts.has(id) &&
    source?.rights_basis==='unrestricted' && source.free_agent_status==='UFA' && !source.rights_owner &&
    source.rights_url && source.rights_event_date && source.rights_event_date<=cutoff &&
    source.rights_published_at && source.rights_published_at<=cutoff;
}
const skills=new Map();
const keys={G:[],S:[]};
for(const x of table('SkillDictionary')) keys[x.kind][Number(x.skill_index)]=x.skill;
for(const x of table('SkillEvidence')){
  if(!roster.has(x.nhl_id) && !datedUfa(x.nhl_id))continue;
  assert(x.host_only==='1' && x.as_of===cutoff && Number.isInteger(+x.value) && +x.value>0 && +x.value<=99);
  const kind=ratings.get(x.nhl_id).role==='G'?'G':'S';
  const i=Number(x.skill_index), vector=skills.get(x.nhl_id) || [];
  assert.equal(keys[kind][i],x.skill,'Unknown skill '+x.skill);
  assert.equal(vector[i],undefined);
  vector[i]=x.value;
  skills.set(x.nhl_id,vector);
}
const linked=new Set(), candidates=[], agents=[], identities=[], uids=new Set(), enrollment={};
for(const [id,p] of people) {
  const a=profiles.get(id), match=ids.get(id), b=bridge.get(id);
  const official=opening.get(id), r=roster.get(id), o=contracts.get(id), rt=rights.get(id);
  assert(/^\d+$/.test(id) && p.as_of===cutoff && p.person_id===a.person_id && p.person_id===bios.get(id).person_id);
  assert(a.auto_import==='0' && a.host_only==='1' && a.release_clearance==='0' && a.confirmed_registration==='0');
  assert.equal(a.existing_id,match.existing_id);
  assert(!uids.has(p.person_id)); uids.add(p.person_id);
  if(a.existing_id){
    assert(match.status==='matched' && a.existing_id===p.person_id && localIds.has(a.existing_id));
    assert(!linked.has(a.existing_id)); linked.add(a.existing_id);
  }
  if(b) assert(b.person_id===p.person_id && (b.existing_id||'')===a.existing_id && b.canonical_id==='nhl'+id,'Identity bridge mismatch: '+id);
  if(official) {
    assert(o && o.club===p.club && official.club===p.contract_owner && p.club===p.organization &&
      p.person_id===official.person_id && p.person_id===o.person_id && o.currency==='USD' &&
      official.auto_import==='0' && official.confirmed_registration==='0' &&
      rt?.rights_owner===p.club && p.rights_owner===p.club && p.rights_basis==='active_spc','Contract owner mismatch: '+id);
  }
  const stat=statistics.get(id);
  identities.push({...p,rights_basis:p.rights_basis||rt?.rights_basis||'',existing_id:a.existing_id,canonical_id:b?.canonical_id||'nhl'+id,rating_id:b?.rating_id||'',
    maxgp:stat?.maxgp??'',six:stat?.six??'',hold:holds.has(id)?1:0,term:o?.end_season||'',
    release_clearance:a.release_clearance,auto_import:a.auto_import,confirmed_registration:a.confirmed_registration,host_only:a.host_only,
    line:a.line,slot:a.slot,group:a.group,review:a.review,document_screen:a.document_screen});
  // Admission is confined to the unambiguous contractual intersection. A draft
  // record, dangling rights, disputed loan or other employer is never enough.
  const ufa=datedUfa(id);
  if(!r && !ufa) continue;
  if(ufa) assert(!r && !official && (!a.existing_id || a.existing_id.startsWith('free-')));
  else assert(official && !holds.has(id) && !a.existing_id && !p.actual_team && p.outside_contract==='0' &&
    !p.loan_status && p.state==='contract' && p.availability==='projected_only' && p.camp_status==='projected_candidate' &&
    r.club===p.club && r.person_id===p.person_id && !r.loan_status && r.rights_owner===p.club &&
    r.projected_group===a.group && r.selected===a.selected && r.confirmed_registration==='0' && r.auto_import==='0' &&
    o.end_season>=20262027 && o.net_cap_usd>0 && o.season==='20262027' && o.as_of===cutoff,'Admission mismatch: '+id);
  const selected=r?.selected==='1', line=lines.get(id);
  if(selected) assert(line && line.slot===r.slot && line.group===r.projected_group && line.club===p.club &&
    line.auto_import==='0' && line.confirmed_registration==='0' && line.projection==='1','Lineup: '+id);
  else if(!ufa) assert(r.projected_group==='reserve');
  const review=reviews.get(id);
  if(review?.usable==='1') assert.equal(review.club,p.club,'Review club: '+id);
  const card=ratings.get(id), bio=bios.get(id), vector=skills.get(id), goalie=p.position==='G';
  assert(card.host_only==='1' && card.as_of===cutoff && card.person_id===p.person_id &&
    vector.filter(Boolean).length===(goalie?24:34) && card.role===(goalie?'G':p.position==='D'?'D':'F'));
  const verified=(!bio.measurement_published_at || bio.measurement_published_at<=cutoff) && !a.review.includes('measurement_date');
  const common={nhl_id:id,name:p.name_ru||p.name_en,position:p.position,birth:p.birth_date.slice(0,4) || (p.age?2026-p.age:''),
    height:verified?bio.height_cm:'',weight:verified?bio.weight_kg:'',hand:bio.shoots_catches,jersey:bio.jersey_last,
    points:vector.join(','), prior:card.prior_mask, map:card.position_map, rating:card.overall, ceiling:card.potential,
    risk:card.injury_tendency,flags:a.review,national:bio.nationality_reported||bio.birth_country};
  if(ufa){ agents.push(common);continue; }
  const season=+o.end_season.toString().slice(0,4);
  candidates.push({...common,club:r.club,net:o.net_cap_usd,years:season-2025,twoWay:o.one_way==='0'?1:0,
    group:r.projected_group,slot:r.slot,line:r.line});
  enrollment[r.club]??={regular:0,bench:0,reserve:0};
  enrollment[r.club][r.projected_group]++;
}
assert.equal(people.size,2328); assert.equal(linked.size,173); assert.equal(opening.size,1306);
assert.equal(candidates.length,996); assert.equal(agents.length,14); assert.equal(clubs.size,32);
for(const [club,check] of clubs){
  const n=enrollment[club];
  assert(check.auto_import==='0' && check.official_registration==='0' && check.ready_for_career==='0' &&
    n.regular===20 && n.bench===+check.bench && n.reserve===+check.other_candidates,club);
}
emit('PlayerAvailability',identities,'nhl_id person_id existing_id canonical_id rating_id name_ru organization org_id state contract_owner rights_owner rights_basis actual_team loan_status free_agent_status availability camp_status outside_contract external_league term maxgp six hold group line slot review document_screen host_only auto_import confirmed_registration release_clearance');
emit('Camp',candidates,'nhl_id club name position birth height weight jersey hand points prior map rating ceiling risk net years twoWay group slot line flags national');
emit('FreeAgents',agents,'nhl_id name position birth height weight jersey hand points prior map rating ceiling risk flags national');
emit('CareerReadiness',clubs.values(),'club mean_ovr selected');
emit('ContractObligations',contracts.values(),'nhl_id club start_season end_season one_way base_usd minor_salary_usd guaranteed_min_usd nhl_cash_usd planning_cash_usd aav_usd planning_cap_usd cap_method retaining_club retained_cap_usd net_cap_usd offseason_min_usd offseason_max_usd duty registration_usd availability ltir_status ltir_authorized clauses performance_bonus_usd');
emit('ContractYears',table('ContractYears'),'nhl_id season snapshot_club aav_usd cap_hit_usd base_usd performance_bonus_usd minor_salary_usd cash_usd one_way clauses retaining_club retained_cap_usd');
emit('EffectiveCapAdjustments',table('EffectiveCapAdjustments'),'club season kind player_name amount_usd');
emit('OffseasonCap',table('OffseasonCap'),'club scenario_min_usd scenario_max_usd');
emit('RegularSeasonCap',table('RegularSeasonCap'),'club projected_usd bonus_excess_usd standard_ltir_bound_usd season_ending_bound_usd');
const coach=indexed('CoachSkillsV3','staff_id'), staff=table('Staff').filter(s=>s.status==='active' && s.level==='NHL' && (!s.event_date || s.event_date<=cutoff));
const heads=staff.filter(s=>s.role==='head_coach').map(s=>({...s,...coach.get(s.staff_id)}));
assert.equal(heads.length,32);
const coachKeys='control transition forecheck neutralZone adaptability communication dialogue youth veterans stars'.split(' ');
const coachRows=heads.map(s=>[s.name_ru,...coachKeys.map(k=>s[k])].join('\t'));
assert(coachRows.every(line=>/^[^\r\n\t]+(?:\t[1-9]\d?){10}$/.test(line)));
const specialists=new Map(table('StaffSpecialists').filter(s=>s.season==='20262027' && ['PP','PK'].includes(s.specialty))
  .map(s=>[s.club+'|'+s.staff_id,s.specialty]));
const assigned=new Set(), assistants=[];
for(const s of staff) {
  const duty=s.role==='goalie_coach'?3:({PP:1,PK:2}[specialists.get(s.club+'|'+s.staff_id)]);
  if(duty && s.name_ru && !assigned.has(s.club+duty) && !assigned.has(s.staff_id)){
    assistants.push({club:s.club,role:duty,name:s.name_ru}); assigned.add(s.club+duty); assigned.add(s.staff_id);
  }
}
emit('Assistants',assistants,'club role name');
const out=path.join(root,'artifacts','Nhl82.dat');
fs.mkdirSync(path.dirname(out),{recursive:true});
// Static club setup never deserializes a hidden player profile.
const coaches=Buffer.from(coachRows.join('\n'));
const header=Buffer.alloc(8);
header.write('HO82');
header.writeUInt32LE(coaches.length,4);
const members=gzipSync(sections.join('\n')+'\n',{level:9});
const bytes=Buffer.concat([header,coaches,createHash('sha256').update(members).digest(),members]);
fs.writeFileSync(out,bytes);
console.log('G8.2 experimental host-only. Players:',candidates.length,'active:',candidates.filter(x=>x.group!=='reserve').length,
  'links:',linked.size,'G3.4.1 aliases:',bridge.size,'head coaches:',heads.length,'assistants:',assistants.length,'UFA:',agents.length);
console.log(out,createHash('sha256').update(bytes).digest('hex'));
