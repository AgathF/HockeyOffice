// Offline producer. No third-party data or JS runtime is needed by the game.
import { readFileSync as read, writeFileSync as write, mkdirSync } from 'node:fs'
import { join, resolve, dirname } from 'node:path'
import { createRequire } from 'node:module'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { createHash } from 'node:crypto'
import { gzipSync, zstdDecompressSync } from 'node:zlib'
import assert from 'node:assert/strict'

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..'), out = join(root, 'artifacts')
const ps = resolve(process.argv[2] || join(root,'../Research-PlayerSkills-v3/research/skills3/local/HockeyOffice-PlayerSkills-v3'))
const nhl = resolve(process.argv[3] || join(root,'../Research-NHL-v3/research/nhl/local/NHL-Opening-v3'))
const deps = resolve(process.env.HO_PARQUET_DEPS || join(root,'../Research-NHL-v2/research/nhl/local/deps'))
const require = createRequire(join(deps,'package.json'))
const { parquetReadObjects } = await import(pathToFileURL(require.resolve('hyparquet')))
const date = '2026-08-01'
const asOf = d => d instanceof Date ? d.toISOString().slice(0,10) : d
const hash = data => createHash('sha256').update(data).digest('hex')
function pinned(file, expected) {
  const b = read(file)
  assert.equal(hash(b),expected,'Changed input: '+file)
  return b
}
const history = JSON.parse(pinned(join(ps,'historical.json'),'0999b0b9fec1daf01c479ecd5d88275e982c2596e4b11c2de6fefabfe599549a'))
const manifest = JSON.parse(pinned(join(ps,'parquet/manifest.json'),'1b985219874219a8191368359f2d457265716cc06bb9e39d527c1c0a37afdeec'))
assert.equal(manifest.files.length,29)
for(const f of manifest.files){
  assert.equal(f.codec,'ZSTD')
  if(f.table!='PlayerPotential') assert.equal(history[f.table], f.source_sha256)
}
async function pq(file, digest){
  const b = pinned(file,digest)
  return await parquetReadObjects({file:b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength),
    compressors:{ZSTD:bytes=>zstdDecompressSync(bytes)}})
}
async function table(name){
  const f = manifest.files.find(x=>x.table===name)
  const rows = await pq(join(ps,'parquet',name+'.parquet'),f.sha256)
  assert.equal(rows.length,f.rows)
  for(const r of rows) if('as_of' in r) assert.equal(r.as_of,date)
  return rows
}
function index(rows,field='id'){
  const m = new Map(rows.map(r=>[String(r[field]),r]))
  assert.equal(m.size,rows.length,'Non-unique '+field)
  return m
}
function simple(bytes,sep){
  // Both frozen files have plain delimited fields. Reject a changed dialect.
  const [head,...lines] = bytes.toString('utf8').trimEnd().split(/\r?\n/), keys=head.split(sep)
  return lines.map(line=>{
    const v=line.split(sep)
    assert.equal(v.length,keys.length)
    return Object.fromEntries(keys.map((k,i)=>[k,v[i]]))
  })
}
const routes = index(simple(pinned(join(ps,'csv/routes.csv'),'3fc4b96ad6d571bc511f87704a32dae1fac0d9617169d9c91bae8f9b923df445'),','),'player_id')
const old = index(simple(pinned(join(out,'old341/g42-office.csv'),'17fcfbc46642c9c060284d5d6075a986ddd3e2f2c315ba771d4f94a6c5178227'),';'))
const people = index(await table('PlayerIdentity')), opening = index(await table('OpeningProfiles'))
const positions = index(await table('PlayerPositions')), physical = index(await table('PlayerPhysical'))
const base = index(await table('BaselinePotential')), potential = index(await table('PlayerPotential'))
const keys = await table('SkillDictionary')
const order = [false,true].map(goalie=>keys.filter(x=>x.skill.startsWith('g_')===goalie)
  .sort((a,b)=>a.idx-b.idx).map((x,i)=>{assert.equal(x.idx,i);return x.skill}))
assert.deepEqual(order.map(x=>x.length),[34,24])
const skills=new Map(), peopleByRating=new Map()
for(const x of people.values()){
  assert.match(x.id,/^[a-zA-Z0-9_-]+$/)
  const main=people.get(x.rating_id)
  assert.equal(main.rating_id,x.rating_id)
  assert.equal(main.position,x.position)
  if(main!==x) assert.equal(main.birth,x.birth)
  skills.set(x.id,new Map())
  if(!peopleByRating.has(x.rating_id)) peopleByRating.set(x.rating_id,[])
  peopleByRating.get(x.rating_id).push(x)
}
assert.equal(people.size,3760)
assert.equal(peopleByRating.size,3623)
for(const name of ['PlayerSkills','GoalieSkills']) for(const r of await table(name)){
  const group=skills.get(r.id)
  assert(!group.has(r.skill))
  assert(Number.isInteger(r.value) && r.value>=1 && r.value<=99 && /^[ABCDE]$/.test(r.category))
  group.set(r.skill,r)
}
// Dates of observation are distinct from retrieval dates. Future games are never features.
for(const r of await table('PlayerSeasons')) assert(r.season>=1900 && r.season<2026)
for(const r of await table('SkillSources')){
  const period=r.observed||''
  assert(period && !/2026[/-](20)?27/.test(period) && !/^202[7-9]/.test(period),period)
  if(/^\d{4}-\d\d-\d\d/.test(period)) assert(period.slice(0,10)<=date,period)
}
const other = index(await pq(join(nhl,'game_ready_v3/PlayerProfileV3.parquet'),
  '2d34a20a87ec7dc83bae0d2e55a695cac438276127ab027b8105bdce14f5809b'),'nhl_id')
const validation = index(await pq(join(nhl,'derived/SkillValidation.parquet'),
  'd065b86b8a64abc0cba5633fbb15467dc8cef425d3256f369c56f078368d5749'),'test')
for(const year of ['20242025','20252026'])
  assert(validation.get('draws_eb_'+year).value<validation.get('draws_raw_'+year).value)
const evidence = new Map(), face = new Map(), tentative = new Map()
let nonTentative=0, supported=0, same=0, overlap=0
for(const x of await pq(join(nhl,'game_ready_v3/SkillEvidence.parquet'),
  '8a241211cc3cd7e69699f216b95731f5f2777bb73da687a0015a9c800dd66470')){
  const id='nhl'+x.nhl_id, key=id+'|'+x.skill, own=skills.get(id).get(x.skill)
  assert(!evidence.has(key) && own && asOf(x.as_of)===date && people.get(id).position===x.role,
    [key,!!own,x.as_of,people.get(id).position,x.role].join('/'))
  evidence.set(key,x)
  const personal=x.evidence==='direct'||x.evidence==='proxy'
  if(personal && !Number(x.tentative)) nonTentative++
  if(personal && Number(x.tentative)) tentative.set(id,1+(tentative.get(id)||0))
  if(own.category!=='E') supported++
  if(personal && own.category!=='E') overlap++
  if(own.value===Number(x.value)) same++
  // Only an individually validated action, in a prospectively defined sample.
  // Never transplant the NHL scale or duplicate evidence for a shared RU player.
  if(x.skill==='faceoff' && x.role==='F' && x.evidence==='direct' && !Number(x.tentative)
     && x.signal?.includes('beta_draws') && x.sample_unit==='draws' && Number(x.sample_n)>=20
     && x.confidence==='medium' && peopleByRating.get(people.get(id).rating_id).length===1
     && other.get(String(x.nhl_id)).rating_confidence==='medium') face.set(id,Number(x.value))
}
assert.equal(other.size,2328); assert.equal(evidence.size,76392)
const pairs=new Set(['sim100041','sim100254','sim100386','vhl44424'])
const lines=['PlayerSkills-v3/34-24/1|'+date+'|3760|3623',...order.map(x=>x.join('|'))]
const audit=['id;rating_id;nhl_overall;ps_overall;nhl_confidence;ps_individual;nhl_supported;nhl_tentative;skill_source;other_values;name;position']
const expected=['id;overall100;base1000;adjusted1000;weight100000;points;league;gp;individual;rating_id']
const changed=new Set(), canon=new Map()
let n=0,accepted=0,adjustedRows=0,faceChanged=0,absDiff=0
for(const id of [...people.keys()].sort()){
  const x=people.get(id), o=opening.get(id), p=positions.get(id), size=physical.get(id)
  const b=base.get(id), later=potential.get(id), route=routes.get(id), goalie=x.position==='G'
  const ru=x.league!=='NHL', review=pairs.has(id)
  assert.equal(route.reason,review?'PAIR_REVIEW':ru?'G31_REVIEW':'NHL')
  assert.equal(route.position,x.position);assert.equal(route.league,x.league)
  for(const item of [o,b,later]) assert.equal(item.rating_id,x.rating_id)
  assert.equal(b.original,later.original)
  const weight=later.future_weight
  assert(weight===0 ? later.delta===0 : weight>=.10 && weight<=.15 && later.evidence && later.delta>0)
  assert(Math.abs(later.adjusted-b.original-later.delta)<.00001)
  if(weight){changed.add(x.rating_id);adjustedRows++}
  const keys=order[+goalie], vector=keys.map(key=>skills.get(id).get(key))
  assert.equal(vector.length,skills.get(id).size)
  n+=vector.length
  if(ru && !review) accepted+=vector.length
  const grades=vector.map(r=>r.category)
  const points=vector.map(r=>r.value)
  if(review) assert(o.individual===0 && grades.every(c=>c==='E') && !weight && !o.performance_weight)
  if(!ru){
    const alt=other.get(String(x.nhl_id))
    assert.equal(asOf(alt.as_of),date);assert.equal(alt.role,x.position)
    assert.equal(String(alt.person_id),x.person_id)
    absDiff+=Math.abs(alt.overall-o.overall)
    if(face.has(id)){
      const i=keys.indexOf('faceoff')
      if(points[i]!==face.get(id)) faceChanged++
      points[i]=face.get(id);grades[i]='A'
    }
    audit.push([id,x.rating_id,alt.overall,o.overall,alt.rating_confidence,o.individual,
      Number(alt.direct)+Number(alt.proxy),tentative.get(id)||0,face.has(id)?'NHL-Opening-v3:faceoff':'', 'PlayerSkills-v3',x.name,x.position].join(';'))
  }
  const map=review?(goalie?'000003':'?????0'):['LW','C','RW','LD','RD','G'].map(k=>p[k]??'?').join('')
  const hand=review || route.fields_held?'?':p.hand||'?'
  const prev=ru?old.get(id):null
  const year=Number(String(x.birth).slice(0,4))
  if(ru){
    assert.equal(prev.position,{F:'Нападающий',D:'Защитник',G:'Вратарь'}[x.position])
    assert(+prev.birth===year || (+prev.birth===year+1 && x.birth.slice(5,7)==='12'))
  }
  // Old game birth/terms are a separate, read-only snapshot. Never consult a research contract.
  const group=peopleByRating.get(x.rating_id)
  const alias=group.find(v=>v.league!=='NHL')?.id || x.existing_id || ''
  const values=Buffer.from(points).toString('base64')
  const core=[Math.round(o.overall*100),Math.round(b.original*1000),Math.round(later.adjusted*1000),
    Math.round(weight*100000),values]
  const fingerprint=core.join('|')
  if(canon.has(x.rating_id)) assert.equal(canon.get(x.rating_id),fingerprint)
  canon.set(x.rating_id,fingerprint)
  const promise=['Ротация','Основной состав','Ведущая роль'].indexOf(prev?.role)
  assert.equal(promise>=0,x.league==='VHL')
  const row=[id,x.league,x.rating_id,x.position,year,alias,map,hand,review?0:size.height_cm||0,
    review?0:size.weight_kg||0,grades.join(''),...core,Math.round(o.role_score*100),b.peak_age,
    prev?.team??'',prev?.wage??'',prev?.birth??'',review?'group':face.has(id)?'faceoff':'v3',promise]
  assert(row.every(v=>!/[|\r\n]/.test(String(v))))
  lines.push(row.join('|'))
  expected.push([id,...core,x.league,o.gp25||0,o.individual,x.rating_id].join(';'))
}
assert.deepEqual([n,accepted,changed.size,adjustedRows],[123540,47022,25,28])
const data=Buffer.from(lines.join('\n')+'\n'), packed=gzipSync(data,{level:9})
mkdirSync(out,{recursive:true})
write(join(out,'Skills341.gz'),packed)
write(join(out,'expected341.csv'),expected.join('\n')+'\n')
write(join(out,'nhl-comparison341.csv'),audit.join('\n')+'\n')
console.log({sha256:hash(data),bytes:packed.length,n,accepted,adjustedRows,persons:changed.size,
  nonTentative,supported,same,overlap,face:face.size,faceChanged,meanAbsNHL:absDiff/other.size})
