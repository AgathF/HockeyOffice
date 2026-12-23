// Check the public report against the aggregates and exercise its offline filters.
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import {runInNewContext} from 'node:vm';
import assert from 'node:assert/strict';
import {read,key,rowKey,index,sum,groups,unique} from './lib.mjs';
import {schedule,json,date} from '../RC12Checks/store.mjs';
const [base,mode]=process.argv.slice(2);
const root=resolve(base),dir=join(root,'data'),get=k=>read(join(dir,k+'.csv'));
const meta=json(join(dir,'run.json')),t=json(join(dir,'totals.json'));
const c=get('careers'),fin=get('finance'),part=get('partialFinance'),r=get('risk'),log=get('seals');
assert(!t.snapshot);assert.equal(c.length,9);assert.equal(meta.game,t.game);assert.equal(meta.checks,t.checks);
assert.equal(c.length,t.careers);assert.equal(t.days,meta.days);assert.equal(t.points,meta.points);
assert.equal(t.seasons*3,t.leagueSeasons);assert.equal(get('seasons').length,t.leagueSeasons);
assert.equal(fin.length,84*t.seasons);assert.equal(index(fin,rowKey).size,t.clubs);assert.equal(r.length,84);
assert.equal(get('tables').length,fin.length);
assert.equal(sum(r,'clubYears'),fin.length);
assert.equal(sum(r,'july'),fin.filter(x=>+x.overdue>0).length);
assert.equal(sum(get('sports'),'games'),t.matches);
assert.equal(sum(get('sports').filter(s=>+s.stage>0),'games'),t.official);
assert.equal(sum(get('sports'),'technical'),t.technical);
const games=get('sports').filter(s=>+s.stage>0);
const units=get('units');
assert.equal(sum(units,'games'),2*(t.official-sum(games,'technical')));
assert.equal(sum(units,'none'),sum(games,'noGoalie'));
assert.equal(sum(units,'under18'),sum(games,'shortSkaters'));
assert.equal(sum(units,'measured'),2*sum(games,'measured'));
assert.equal(index(units,rowKey).size,units.length);
assert.equal(sum(get('checks'),'count'),sum(c,'standIssues'));
assert.equal(sum(get('denied'),'confirmed'),t.confirmed);
assert.equal(sum(get('denied').filter(s=>s.coverage==='full'),'confirmed'),t.completeNhl);
assert.equal(sum(get('nhl'),'regular')+sum(get('nhl'),'playoff'),2*sum(get('sports').filter(s=>s.league==='НХЛ'&&+s.stage>0),'games'));
for(const s of get('sports').filter(z=>z.coverage==='full'&&+z.stage>0)){
  for(const field of ['statsGoalsDiff','statsShotsDiff','statsSavesDiff','statsAgainstDiff'])assert.equal(s[field],'0',key(s.id,s.year,s.stage,s.league,field));
}
const proof=get('proof'),adviser=get('adviser');
for(const p of schedule('four').plans){
  const a=c.find(k=>k.id===p.id);assert.equal(+a.seed,+p.seed);assert.equal(+a.dynamic,+p.dynamic);
  const at=log.filter(k=>k.id===p.id);
  assert.equal(+at.at(-1).day,+a.days);assert.equal(+a.points,at.length);
  assert.equal(a.through,date(+a.days));assert.equal(+a.annual,+a.seasons);
  assert.equal(+a.cash,84*(1+Number(a.days)));
  assert.equal(+a.technical,get('forfeits').filter(r=>r.id===p.id).length);
  assert.equal(at.filter(z=>z.status==='annual').length,+a.seasons);
  for(const [i,z] of at.entries()){
    assert.equal(+z.stateAreas,8);assert.match(z.seal,/^[a-f0-9]{64}$/);
    assert.equal(+z.from,i?+at[i-1].day:-1);assert(+z.day-Number(z.from)<=30);
  }
  if(+a.endVerified){
    assert.equal(+a.days,1461);assert.equal(+a.seasons,4);assert.equal(+a.year3,1);
    assert(proof.some(x=>x.id===p.id&&x.mode==='beyond14'&&x.result==='PASS'&&x.to==='2030-08-02'));
  }else{
    assert.equal(a.status,'blocked');assert.equal(+a.failureDay,+a.days);
    assert(proof.some(x=>x.id===p.id&&x.result==='REPRODUCED'&&x.to===a.through));
    assert(adviser.some(x=>x.id===p.id&&x.halt===a.through&&x.counted==='0'&&x.next===date(+a.days+1)));
    assert.equal(part.filter(x=>x.id===p.id&&x.through===a.through).length,84);
  }
}
for(const a of [...fin,...part]){
  const close=(x,y)=>assert(Math.abs(x-y)<0.001,rowKey(a));
  close(+a.opening+Number(a.income)-a.expense+Number(a.borrowed)-a.repaid+Number(a.aid),+a.cash);
  close(+a.openingArrears+Number(a.due)-a.paid,+a.overdue);
  close(+a.aid,+a.farmAidIn+Number(a.ownerAid));
  assert(+a.currentPct>=0&&+a.currentPct<=100);
}
for(const a of groups([...fin,...part],r=>key(r.id,r.year)).values()){
  assert.equal(a.length,84);
  for(const [x,z] of [['farmIn','farmOut'],['farmAidIn','farmAidOut'],['receivable','farmDue']])assert.equal(sum(a,x),sum(a,z));
  assert.equal(sum(a,'otherIn')+sum(a,'otherOut'),0);
}
const refs=get('comparison').filter(r=>r.sample==='matched'&&r.period==='1-4'&&r.group==='all');
for(const a of groups(refs,'model').values())assert.equal(sum(a,'clubYears'),7*4*84);
for(const [k,a] of groups(get('comparison').filter(r=>r.sample==='stable'&&r.group!=='parent'),r=>key(r.period,r.group,r.league))){
  assert.equal(a.length,3,k);assert.equal(unique(a.map(r=>r.clubYears)),1,k);
}
for(const file of fs.readdirSync(dir)){
  assert(/^\w+\.(json|csv)$/.test(file));
  const path=join(dir,file);
  if(file.endsWith('.csv'))read(path);
  const s=fs.readFileSync(path,'utf8');
  assert(!/[a-z]:[\\/]|slot\.xml|\.exe\b|powershell|node tools|[\r\n]".*","[=@+]|[^\s,]+@[^\s,]+|\b(?:NaN|undefined|Infinity)\b/i.test(s),'Check disclosure '+file);
}
console.log('PASS identity, coverage, event and club totals, paired groups, annual statistics, cash, copies and CSV');
if(mode==='data')process.exit(0);
// Regression checks for the findings in the published v1.1 decision.
assert.equal(t.standPassed,false);
assert.deepEqual([t.verified,t.seasons,t.days,t.points,t.matches,t.official,t.technical],[7,29,11103,404,101591,99607,0]);
assert.equal(sum(get('checks'),'count'),1812);
assert.deepEqual(c.filter(x=>+x.endVerified===0).map(x=>[x.id,x.through]),[['N1','2027-04-13'],['N3','2028-04-13']]);
assert.equal(proof.filter(x=>x.mode==='replay').length,11);
const denied=get('denied').filter(v=>+v.confirmed);
assert(denied.every(r=>+r.stage===1&&!+r.controlled&&r.before&&r.after&&+r.unchanged));
assert.equal(unique(denied.map(r=>key(r.id,r.date,Math.min(r.slot,r.opponent),Math.max(r.slot,r.opponent)))),308);
assert.deepEqual(['cap','places','floor'].map(k=>denied.filter(v=>v.flags===k).length),[67,59,185]);
assert.equal(denied.filter(v=>v.flags==='floor'&&+v.contracts===50).length,169);
assert.equal(sum(games.filter(x=>x.league==='НХЛ'&&+x.stage===1),'games'),41664);
const yug=units.find(v=>v.id==='K3'&&v.year==='2029'&&v.name==='Югра');
assert.deepEqual([yug.date,yug.score,+yug.none,+yug.minSkaters,+yug.games],['2029-09-08','5:1',58,4,58]);
assert.equal(sum(units,'none'),58);
assert.equal(sum(units.filter(v=>v.league==='ВХЛ'),'under12'),670);
assert.equal(sum(fin,'noPay'),0);
assert.equal(sum(fin,'farmDue'),38758684);
assert.equal(sum(fin,'farmAidIn'),699742199);
assert.equal(sum(fin,'farmIn'),45136081477);
assert.equal(r.filter(v=>+v.july===29).length,4);
assert.equal(fin.filter(x=>x.name==='Коламбус Блю Джекетс'&&x.year==='2029'&&+x.currentPct<26).length,7);
assert.equal(fin.filter(x=>+x.currentPct===0).length,1);
const baseV=get('comparison').filter(x=>x.period==='1-3'&&x.sample==='matched'&&x.league==='ВХЛ'&&x.group==='all');
assert.deepEqual(['RC13','Finance','Integration'].map(x=>+baseV.find(y=>y.model===x).july),[489,22,45]);
console.log('PASS release findings, NHL denials, VHL lineups, arrears and three-way comparison');
const src=f=>fs.readFileSync(join(root,f),'utf8');
const html=src('Report.html'),script=html.split('<script>').at(-1).split('</script>')[0];
const content=html.match(/<script id="data" type="application\/json">(.*?)<\/script>/s)[1];
const embedded=JSON.parse(content);assert.equal(embedded.length,fin.length);
const element=()=>({children:[],value:'',classList:{toggle(){}},addEventListener(){},setAttribute(){},
  append(x){this.children.push(x)},add(x){this.append(x)},replaceChildren(){this.children=[]},content:{cloneNode(){return {}}}});
const nodes=new Map();
const document={getElementById(k){if(!nodes.has(k))nodes.set(k,element());return nodes.get(k)},
  createElement:()=>element(),querySelectorAll:s=>s==='main article'?[{id:'s1',getBoundingClientRect(){return {top:0}}}]:[]};
document.getElementById('data').textContent=content;
const context={document,Option:function(text,value){this.text=text;this.value=value},addEventListener(){}};
runInNewContext(script,context,{timeout:5000});
assert.equal(nodes.get('focus').children.length,8);
assert.equal(nodes.get('club').children.length,84);
for(const {name} of r){
  const a=fin.filter(x=>x.name===name);
  nodes.get('club').value=name;context.show();
  assert.equal(nodes.get('results').children.length,a.length);
  assert.equal(nodes.get('stats').children.length,4);
}
nodes.get('season').value='2026';nodes.get('career').value='K1';context.show();
assert.equal(nodes.get('results').children.length,1);
nodes.get('career').value='N1';context.show();assert.equal(nodes.get('results').children.length,0);
for(const file of fs.readdirSync(root).filter(x=>/\.(html|md)$/.test(x))){
  const text=src(file);
  assert(!/@@\w+@@|TODO|NaN|\{\{[^}]+\}\}/.test(text),file);
  const match=file.endsWith('.html')?/href="([^"]+)"/g:/\]\(([^)]+)\)/g;
  for(const m of text.matchAll(match)){
    const href=m[1];if(href.startsWith('https://')||href.startsWith('#'))continue;
    assert(fs.existsSync(resolve(root,href.split('#')[0])),file+' '+href);
  }
}
console.log('PASS 84 clubs, eight focus shortcuts, individual season filter, excluded cut, internal links');
