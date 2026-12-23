// RC13 Save: compute small publication tables only from the three local exports.
import {readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {join} from 'node:path';
import assert from 'node:assert/strict';
const [x,d,l,out]=process.argv.slice(2);
assert.equal(process.argv.length,6,'node final.mjs Export Review Ledger NewTables');
function read(dir,name){
  const split=s=>s.slice(1,-1).split('","').map(f=>f.replaceAll('""','"'));
  const [head,...lines]=readFileSync(join(dir,name+'.csv'),'utf8').trim().split(/\r?\n/);
  const keys=split(head);
  return lines.map(line=>{
    const values=split(line);
    assert.equal(values.length,keys.length);
    return Object.fromEntries(keys.map((k,i)=>[k,values[i]]));
  });
}
const tables=new Map();
const add=(name,row)=>{if(!tables.has(name))tables.set(name,[]);tables.get(name).push(row)};
const count=(a,f)=>a.filter(f).length;
const group=(a,k)=>Object.entries(Object.groupBy(a,r=>r[k]));
const sum=(a,k)=>a.reduce((s,r)=>s+(+r[k]),0);
const sums=(a,keys)=>Object.fromEntries(keys.split(' ').map(k=>[k,sum(a,k)]));
const clubs=read(x,'Clubs'),debt=read(l,'Debt'),entries=read(l,'Entries');
const years=read(x,'Finance'),careers=read(x,'Careers'),complete=new Set(careers.filter(c=>+c.tenYears).map(c=>c.id));
function compare(left,right,key,fields){
  const rows=new Map(right.map(r=>[key(r),r]));
  assert.equal(rows.size,right.length);
  for(const a of left){
    const b=rows.get(key(a));
    assert(b,key(a));rows.delete(key(a));
    for(const field of fields.split(' ')){
      const [k,p=k]=field.split('/');
      assert(a[k]!=null&&b[p]!=null&&(a[k]===b[p]||Math.abs(a[k]-b[p])<.0001),field+' '+key(a));
    }
  }
  assert.equal(rows.size,0);
}
assert.equal(careers.length,9);assert.equal(clubs.length,9*84);
assert(careers.every(c=>c.source==='matrix'&&(+c.tenYears===1||c.status==='blocked')));
compare(debt,clubs,r=>r.id+'/'+r.club,
  'through currency due/wagesDue paid unpaid/overdue openingCash/opening finalCash/cash principal/principalDebt netDebt aid borrowed adjusted');
compare(entries,years,r=>r.id+'/'+r.club+'/'+r.year,
  'slot currency coverage opening cash income expenses adjusted overdue Salary/paid Due73/due Rescue73/aid');
assert.equal(sum(debt,'entries'),sum(entries,'entries'));
const full=entries.filter(a=>a.coverage==='full');
assert.equal(full.length,84*sum(careers,'verifiedYears'));
for(const [league,rows] of group(full,'competition')){
  add('Economy',{league,clubYears:rows.length,noPay:count(rows,r=>+r.Due73>0&&+r.Salary===0),
    overdueJuly:count(rows,r=>+r.overdue>0),negativeBeforeInterest:count(rows,r=>+r.adjustedBeforeInterest<0),
    negative:count(rows,r=>+r.adjusted<0),journalEntries:sum(rows,'entries')});
}
const managed={K1:'K00',K2:'K01',K3:'K06',V1:'V79',V2:'V85',V3:'V89',N1:'NDAL',N2:'NCHI',N3:'NWSH'};
for(const r of clubs){
  const main=r.club===managed[r.id];
  if(!main&&!(r.id==='K1'&&['V96','V99','NWPG','V104'].includes(r.club)))continue;
  const item=debt.find(v=>v.id===r.id&&v.club===r.club);
  const {id,club,name,currency,through,cash,principalDebt,overdue,wagesDue,otherDue,contractualDue,
    netDebt,operating,adjusted,firstDelay,minCash,minDate,aid,borrowed}=r;
  add('Examples',{id,club,name,managed:+main,currency,through,cash,principalDebt,overdue,wagesDue,otherDue,
    contractualDue,netDebt,operating,adjusted,firstDelay,minCash,minDate,aid,borrowed,interest:item.interest,
    beforeInterest:item.beforeInterest,noPayYears:item.yearsWithNoPay});
}
const cases=read(d,'Cases'),risks=read(d,'Risk'),conditions=read(x,'Incidents');
for(const [league,a] of group(risks,'league')){
  const limits=conditions.filter(v=>v.league===league);
  const by=key=>sum(limits.filter(l=>l.code===key),'episodes');
  assert.equal(by('registration'),sum(a,'episodes'));
  add('Availability',{league,...sums(a,'samples withGame lowGoalies lowDefenders lowForwards cap floor quota budget places denials denialsWithGame episodes managedEpisodes withRecall offIRFirst'),
    capEpisodes:by('cap'),floorEpisodes:by('floor'),placesEpisodes:by('places'),budgetEpisodes:by('clubBudget')});
}
const denials=cases.filter(v=>v.code==='registration');
assert.equal(denials.length,sum(risks,'episodes'));
for(const [firstReason,a] of group(denials,'firstReason')){
  add('Registration',{firstReason,episodes:a.length,observations:sum(a,'samples'),cleared:count(a,r=>r.nextClear),
    gameOnFirst:sum(a,'official'),leftIROnFirst:count(a,r=>+r.offIR),managed:sum(a,'managed')});
}
for(const [pair,a] of group(read(x,'Transfers'),'pair')){
  add('Movement',{pair,...sums(a,'deals observed played minutes300 incomplete')});
}
for(const [year,a] of group(read(x,'draft'),'year')){
  assert.equal(new Set(a.map(r=>r.observationYears)).size,1);
  add('DraftSummary',{year,careers:a.length,observationYears:a[0].observationYears,
    ...sums(a,'picks distinctPlayers entry signedAndActive signedAndPlayed')});
}
for(const [league,a] of group(read(x,'FirstIce').filter(r=>+r.year>2026&&complete.has(r.id)),'league')){
  add('Debuts',{league,years:a.length,...sums(a,'firstObserved young unknownAge')});
}
for(const [role,a] of group(read(d,'Pathways'),'role')){
  add('Development',{role,...sums(a,'players khl nhl')});
}
mkdirSync(out);
const enc=v=>'"'+String(v??'').replaceAll('"','""')+'"';
for(const [name,rows] of tables){
  const header=Object.keys(rows[0]);
  for(const row of rows)assert.deepEqual(Object.keys(row),header);
  writeFileSync(join(out,name+'.csv'),[header,...rows.map(r=>Object.values(r))].map(l=>l.map(enc).join(',')).join('\n')+'\n',{flag:'wx'});
}
console.log(clubs.length,'clubs x runs,',full.length,'complete club-years,',sum(entries,'entries'),'journal entries,',tables.size,'tables');
