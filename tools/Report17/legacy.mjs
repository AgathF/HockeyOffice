// Keep the inherited release criteria intact and distinguish the reason for each failure.
// Full issues.csv contains private recovery paths and is never republished.
import {join,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {csv,read,groups,index,rowKey,key,sum} from '../Acceptance14/lib.mjs';
import {json} from '../RC12Checks/store.mjs';
const [base,destination,only]=process.argv.slice(2);
const work=resolve(base),out=resolve(destination);
const get=k=>read(join(out,k+'.csv'));
const careers=get('careers'),books=index(get('accounts'),rowKey);
const checks=[],rows=[],floor=[],roster=[],comparisons=[];
const kind=x=>{
  if(x.startsWith('Просрочка зарплаты'))return 'overdue';
  if(x.startsWith('Технический результат'))return 'technical';
  if(x.startsWith('Проверки пола/потолка'))return 'yearMinimum';
  if(x.startsWith('Сезон, таблица или архив'))return 'calendar';
  if(x.includes('TargetInvocationException')||x.includes('Адресат вызова'))return 'stopped';
  return x.match(/^(places|quota|cap|floor|registration) /)?.[1]??'other';
};
for(const c of careers.filter(c=>!only||c.id===only)){
  const id=c.id,root=only?work:join(work,id),s=json(join(root,'summary.json'));
  assert.equal(s.career,id);assert.equal(s.mode,'delegated');assert.equal(s.kind,'original');
  assert.equal(s.game,'45e05a32dc9dbfa062c17fbe6587dbbf67cabfb0');
  assert.equal(s.checks,'bdae237a26868836f1df02e16a644a25a7ac85b3');
  assert.equal(s.through,c.through);assert.equal(s.days,+c.days);assert.equal(s.matches,+c.matches);
  assert.equal(s.clubs,84);assert.equal(s.points,+c.points);assert.equal(s.technical,+c.technical);
  const local=k=>read(join(root,k+'.csv'));
  for(const [test,result] of s.checksByArea)checks.push({id,test,result});
  const reasons=local('issues');
  assert.equal(reasons.length,s.issues);
  const ledger=local('finance').filter(x=>x.coverage==='full');
  for(const x of ledger){
    const y=books.get(key(id,x.year,x.slot));assert(y);
    for(const [field,field2] of [['cash','cash'],['principalDebt','bank'],['overdue','july'],['income','income'],
      ['expenses','expense'],['paid','paid'],['due','due']])
      assert(Math.abs(x[field]-y[field2])<0.00001,[id,x.slot,x.year,field,x[field],y[field2]].join(' '));
  }
  for(const [category,list] of groups(reasons,x=>kind(x.reason))){
    if(category==='other')console.log(id,'unclassified',list.length,list[0].reason.slice(0,110));
    const days=list.map(x=>x.date).sort();
    rows.push({id,category,count:list.length,first:days.at(0),last:days.at(-1)});
  }
  comparisons.push({id,days:s.days,annual:+c.annual,closedBooks:ledger.length,clubs:s.clubs,pairs:s.pairs,
    payments:s.payments,controlSamples:s.controls,issues:s.issues,incidents:s.incidents,
    incompleteSegments:s.incomplete,leagueChecks:s.seasonsConfirmed,annualChecks:s.careerSeasons,atEnd:+s.atEnd});
  for(const x of local('annualFloor')){
    const y=books.get(key(id,x.year,x.slot));
    floor.push({id,...x,dynamic:+c.dynamic,human:+(c.slot===x.slot),paidDuringYear:y?.paidFine??null});
  }
  for(const [code,list] of groups(local('incidents'),x=>key(x.year,x.league,x.code))){
    const [year,league,issue]=code.split('/');
    roster.push({id,year,league,issue,episodes:list.length,samples:sum(list,'observations'),
      cleared:list.filter(x=>x.nextClear).length,clubs:new Set(list.map(x=>x.slot)).size});
  }
}
assert(comparisons.length);
csv(out,'release',comparisons);csv(out,'criteria',checks);csv(out,'alerts',rows);
csv(out,'floor',floor);csv(out,'rosterIssues',roster);
console.log('Verified',comparisons.length,'cases,',sum(comparisons,'closedBooks'),'closed ledger rows and',sum(rows,'count'),'alerts');
