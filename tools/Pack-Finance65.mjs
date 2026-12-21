// Node 22.15+ with hyparquet. The game itself reads only the verified embedded table.
import fs from 'node:fs'
import {join,resolve} from 'node:path'
import {createRequire} from 'node:module'
import {pathToFileURL} from 'node:url'
import {zstdDecompressSync} from 'node:zlib'
import {createHash} from 'node:crypto'
import assert from 'node:assert/strict'
const home=process.argv[2]||'../Research-ClubFinance-v1/research/ClubFinance-v1'
const root=join(home,'outputs','clubfinance-v1','parquet')
const requireFrom=createRequire(resolve(process.env.HO_PARQUET_DEPS||'../Research-NHL-v3/research/nhl/local/deps','package.json'))
const {parquetReadObjects}=await import(pathToFileURL(requireFrom.resolve('hyparquet')))
const hash=b=>createHash('sha256').update(b).digest('hex')
const manifest=fs.readFileSync(join(root,'manifest.json'),'utf8').replaceAll('\r\n','\n')
assert.equal(hash(manifest),'de2c0b1e68ada296244ddf0352842dc120359dcb9c8d96a677547e696e66f4a1')
const db={}
for(const {table,rows,sha256} of JSON.parse(manifest)){
  const b=fs.readFileSync(join(root,table+'.parquet'))
  assert.equal(hash(b),sha256,table)
  const file=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)
  db[table]=await parquetReadObjects({file,compressors:{ZSTD:b=>zstdDecompressSync(b)}})
  assert.equal(db[table].length,rows,table)
}
assert.equal(Object.keys(db).length,25)
const sum=(list,fn)=>list.reduce((s,x)=>s+fn(x),0)
const close=(a,b,tol=.000003)=>assert.ok(Math.abs(a-b)<tol,JSON.stringify({a,b}))
const byId=rows=>new Map(rows.map(x=>[x.club_id,x]))
const clubs=byId(db.clubs), params=byId(db.financial_parameters)
for(const rows of [db.clubs,db.financial_parameters])assert.equal(rows.length,84)
assert.equal(clubs.size,84)
assert.equal(params.size,84)
for(const k of ['registry_key','office_slot'])assert.equal(new Set(db.clubs.map(c=>c[k])).size,84)
assert.deepEqual(['KHL','VHL','NHL'].map(l=>db.clubs.filter(x=>x.league===l).length),[22,30,32])
for(const row of fs.readFileSync(join(home,'inputs/game.csv'),'utf8').trim().split(/\r?\n/).slice(1)){
  const [id,key,slot,league]=row.split(','), c=clubs.get(id)
  assert.deepEqual([c.registry_key,c.office_slot,c.league],[+key,+slot,league])
}
// Verify every scenario against monthly flows, in millions (seven decimal places in source).
assert.equal(db.scenarios.length,1008)
for(const row of db.scenarios){
  const months=db.monthly.filter(x=>x.club_id===row.club_id&&x.scenario===row.scenario).sort((a,b)=>a.month.localeCompare(b.month))
  assert.equal(new Set(months.map(m=>m.month)).size,12)
  let cash=params.get(row.club_id).opening_reserve, debt=0
  for(const m of months){
    close(m.opening,cash);close(m.arrears_start,debt)
    debt+=m.wages_due-m.wages_paid
    cash+=m.inflows-m.operating_other-m.capex_debt+m.emergency-m.wages_paid
    close(m.cash,cash);close(m.arrears,debt)
  }
  close(row.net,sum(months,x=>x.inflows-x.operating_other-x.capex_debt-x.wages_due))
  close(row.emergency,sum(months,x=>x.emergency))
  close(row.arrears,debt)
  close(cash-debt,params.get(row.club_id).opening_reserve+row.net+row.emergency)
}
const ska=sc=>db.scenarios.find(x=>x.club_id==='K00'&&x.scenario===sc)
const check=[ska('base').net,ska('no_retail').net,ska('crisis').emergency,ska('crisis').arrears].map(x=>x.toFixed(2))
assert.deepEqual(check,['30.64','-219.57','375.96','120.23'])
for(const p of params.values()){
  const stress=db.repeat_stress.filter(x=>x.club_id===p.club_id)
  assert.equal(stress.length,3)
  assert.ok(sum(stress,x=>x.emergency)<=1.5*p.emergency_limit+.000001)
}
const out=['CF1,id,key,slot,currency,external,region,parent,transfer,league,mediaNet,localNet,otherNet,partner,reserve,line,tolerance,reference,maxGrowthPpm,quarter,staff,operations,chargeBps,ticket,core,sportPpm']
for(const id of [...params.keys()].sort()){
  const p=params.get(id),c=clubs.get(id)
  assert.equal(p.status,'scenario')
  assert.equal(p.league,c.league)
  assert.equal(p.currency,c.currency)
  close(p.core,p.external_core+p.region+p.parent_transfer)
  close(p.farm_out,sum([...params.values()].filter(x=>x.parent===id),x=>x.parent_transfer))
  if(p.parent)assert.equal(c.link_rc9,p.parent)
  const n=c.league==='NHL',v=c.league==='VHL',m=p.media
  const money=x=>Math.round(x*1e6*(n?10:1))
  let national=0,local=0,other=0,staff,ops,bps
  // Only non-overlapping lines. Gate, stock, staff hires, actual venue, trips and works stay event-driven.
  if(n){
    const passes=Math.floor(.48*p.crowd)
    const gate=(p.crowd-.18*passes)*p.price*p.home/1e6
    const merch=p.crowd*p.home*13/1e6
    const rest=p.reference_budget-gate*1.18-merch-p.partner-p.crowd*p.home*(11*(id==='NNYR'?.50:p.share)+3*p.share)/1e6
    assert.ok(rest>0)
    national=money(rest*.51);local=money(rest*.32);other=money(rest)-national-local
    const cost=Math.max(63,(p.net_revenue_anchor-p.operating_anchor-89)*1.045-merch*.51)
    staff=cost*.22
    ops=cost*.40 // taxes, training, medical, insurance, equipment, marketing, development, draft, operations
    bps=0
  }else if(v){
    staff=20+.05*p.wages+8*m
    ops=3.4+7+6*m+5+9+5*m+8*m+14+9*m
    bps=2100
  }else{
    staff=45+.055*p.wages+38+41*m
    ops=16.2+34+22*m+17+15*m+21+33*m+55+40*m+46+26*m
    bps=1800
  }
  const transfer=money(p.parent_transfer),region=money(p.region),external=money(p.core)-transfer-region
  assert.ok(external>=0)
  out.push([1,id,c.registry_key,c.office_slot,p.currency,external,region,p.parent||'-',transfer,money(p.league_payout),
    national,local,other,money(p.partner),money(p.opening_reserve),money(p.emergency_limit),money(p.loss_tolerance),
    money(p.reference_budget),Math.round(1e6*p.max_growth),+(p.terms==='квартал'),money(staff),money(ops),bps,
    Math.round(p.price*(n?10:1)),money(p.core),Math.round(1e6*p.sport_weight)].join(','))
}
const data=out.join('\n')+'\n'
fs.writeFileSync(process.argv[3]||'ClubFinance65.csv',data)
console.log('PASS 25 tables, 84 bindings, 1008 scenarios, 12096 months, 3-year ceilings, SKA',check,'SHA256',hash(data))
