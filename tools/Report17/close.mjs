// Check provenance and totals after horizon.mjs, budget.mjs and the separate copies.
// A pass here attests to the report. It is not a pass of the game.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import {csv,read,groups,key,sum,unique,index,rowKey,date,august} from '../Acceptance14/lib.mjs';
import {json,digest,schedule} from '../RC12Checks/store.mjs';
const [base,destination,mode]=process.argv.slice(2);
const work=resolve(base),out=resolve(destination),partial=mode==='prefix';
assert(mode===undefined||partial);
const get=k=>read(join(out,k+'.csv'));
const careers=get('careers'),books=get('accounts'),strategy=get('strategy'),seasons=get('seasons');
const seals=get('seals'),last=get('fundTotals'),gates=get('admission'),requests=get('requests'),scans=get('yearScans');
const matrix=join(work,'candidate17'),pin=json(join(matrix,'checked.json')),progress=json(join(matrix,'progress.json'));
const control=json(join(matrix,'launch.json'));
for(const k of ['game','checks','version','study','readyHash','pin'])assert.equal(control[k],pin[k]);
for(const k of ['game','checks','version','profile'])assert.equal(progress[k],pin[k]);
assert.equal(digest(pin.ready),pin.readyHash.toLowerCase());
assert.equal(digest(join(pin.bin,'Study.exe')),pin.study.toLowerCase());
assert.equal(digest(join(pin.bin,'HockeyOffice.exe')),pin.exe);
const plan=schedule('four').plans;
assert.deepEqual(plan,json(join(matrix,'careers','matrix.json')).plans);
if(!partial){
  assert.deepEqual(careers.map(x=>x.id),plan.map(x=>x.id));
  assert.equal(sum(careers,'days'),progress.verifiedDays);
  assert.equal(sum(careers,'annual'),progress.boundaries);
  assert.equal(seals.length,progress.checkpoints);
}
assert.equal(unique(scans.map(x=>x.study)),1);
assert.equal(sum(scans,'clubBooks'),books.length);
assert.equal(sum(scans,'games'),sum(careers,'official'));
assert.equal(sum(careers,'cash'),84*(careers.length+sum(careers,'days')));
assert.equal(sum(careers,'matches')*2,sum(gates,'sides'));
assert.equal(sum(careers,'technical')*2,sum(gates,'technical'));
assert.equal(sum(careers,'points'),seals.length);
assert.equal(sum(careers,'annual')*3,seasons.length);
assert.equal(sum(seasons,'clubs'),strategy.length);
assert.equal(sum(careers,'targetedPayments'),requests.filter(x=>+x.issued>0).length);
assert.equal(get('appointments').length,sum(strategy,'appointments'));
assert.equal(sum(get('management'),'reviews'),sum(strategy,'reviews'));
assert.equal(sum(get('focus'),'worlds'),7*scans.length);
assert.equal(sum(get('clubYears'),'worlds'),books.length);
assert.equal(get('keepers').length,9);
const reviews=get('reviews');
assert.equal(sum(strategy,'impossible'),reviews.filter(x=>+x.dueGames>+x.regular).length);
assert.equal(sum(strategy,'actualOff'),reviews.filter(x=>x.next==='срок проверки'&&x.nextDay!==x.due).length);
assert.equal(sum(strategy,'calendarOff'),reviews.filter(x=>x.actualGame&&x.actualGame!==x.due).length);
for(const x of reviews)if(x.actualGame)assert.equal(x.offset*86400000,Date.parse(x.actualGame)-Date.parse(x.due));
const financial=index(books,rowKey),finish=[],stops=[];
function receipt(root){
  const r=json(join(root,'receipt.json'));
  assert.equal(r.exe,pin.exe);
  assert.equal(digest(join(root,'slot.xml')),r.opening);
  assert.equal(digest(join(root,'result.csv')),r.result.toLowerCase());
  assert.equal(digest(join(root,'seal')),r.seal.toLowerCase());
  assert(seals.some(x=>x.id===r.id&&+x.day===r.from&&x.seal===r.seal.toLowerCase()));
  const data=fs.readFileSync(join(root,'result.csv'),'utf8').trim().split(/\r?\n/).map(x=>x.split(';'));
  return {r,data};
}
for(const c of careers){
  const id=c.id,p=progress.careers.find(x=>x.id===id),s=seals.filter(x=>x.id===id);
  assert.equal(s.at(-1).seal,c.last);assert.equal(s.at(-1).date,c.through);
  assert(s.every((q,i)=>+q.stateAreas===11&&(+q.from===(i?+s[i-1].day:-1))&&+q.day-q.from<=30));
  if(!partial){assert.equal(p.day,+c.days);assert.equal(p.seed,+c.seed);assert.equal(p.dynamic,+c.dynamic);}
  const f=last.find(x=>x.id===id);
  assert.equal(+f.cash,+f.seed+Number(f.contributed)+Number(f.sanctions)+Number(f.repaid)-f.issued);
  assert.equal(+f.body,f.issued-f.repaid);assert.equal(+f.free,f.cash-f.reserved);
  if(+c.endVerified){
    assert.equal(+c.days,1461);assert.equal(+c.year3,1);
    const dir=join(work,'beyond',id),proof=json(join(dir,'result.json'));
    for(const k of ['game','checks'])assert.equal(proof[k],pin[k]);
    assert.equal(proof.code,0);assert.equal(proof.mode,'beyond14');assert.equal(proof.id,id);
    assert.equal(proof.from,1461);assert.equal(proof.to,1462);
    assert.equal(proof.input,p.sha);
    assert.equal(digest(join(dir,c.through,'slot.xml')),proof.input);
    assert.equal(digest(join(dir,c.through,'seal')),c.last);
    const [pass,seed,through,archives,hash]=proof.result.split(';');
    assert.equal(pass,'PASS');assert.equal(seed,c.seed);assert.equal(through,'2030-08-02');assert.equal(hash,p.sha);
    finish.push({id,seed,through,archives,pass,input:proof.input,receipt:digest(join(dir,'result.json'))});
  }else if(c.failureDay){
    const {r,data}=receipt(join(work,'stops',id));
    assert.equal(r.target,+c.failureDay);assert.equal(r.from,+c.days);assert.equal(r.opening,p.sha);
    const stop=data.find(x=>x[0]==='stop'),after=data.find(x=>x[0]==='field'&&x[1]==='after');
    assert.equal(+stop[1],r.target);assert.equal(stop[3],'InvalidOperationException');
    assert.equal(stop[4],'True');assert.equal(stop[5],'True');
    const sellers=[...new Set(data.filter(x=>x[0]==='outside').map(x=>x[1]))];
    assert(sellers.length>0&&sellers.every(t=>after[6].split('|').includes(t)));
    stops.push({id,seed:c.seed,slot:c.slot,from:c.through,lastDay:r.from,attempt:r.target,date:date(r.target),
      passed:data.filter(x=>x[0]==='pass').length,exception:stop[3],snapshot:1,choose:1,khl:after[4],vhl:after[5],
      suspended:after[6],listed:sellers.join('|'),input:r.opening,proof:r.result});
  }else if(!partial)throw Error('Missing evidence '+c.id);
}
if(!partial)assert.equal(finish.length+stops.length,9);
csv(out,'beyond',finish,['id','seed','through','archives','pass','input','receipt']);
csv(out,'stops',stops);
for(const [k,pair] of groups(get('savings'),x=>key(x.from,x.slot))){
  assert.equal(pair.length,2,k);
  const [a,b]=pair;
  assert.equal(a.input,b.input);assert.equal(a.wages,b.wages);
  if(!+a.from)continue;
  const year=[2026,2027,2028,2029].find(y=>august(y+1)-1===+a.to);
  const row=financial.get(key('K1',year,a.slot));assert(row,k);
  for(const [x,y] of [['cash','finalCash'],['bank','finalBank'],['july','finalUnpaid'],['fund','finalLoan']])
    assert.equal(row[x],a[y],k+' '+x);
}
const lower=[],seen=new Set(),proofs=new Map();
function readGames(dir){
  if(proofs.has(dir))return proofs.get(dir);
  const {r,data}=receipt(dir),games=new Map();
  assert.equal(data.length%3,0);
  assert(r.target>r.from&&r.target-r.from<=30);
  for(let i=0;i<data.length;i+=3){
    const game=data[i],teams=data.slice(i+1,i+3);
    assert.equal(game[0],'game');
    assert(+game[1]>r.from&&+game[1]<=r.target);
    assert.deepEqual(teams.map(x=>x[1]),game.slice(2,4));
    assert.deepEqual(teams.map(x=>x[9]),game.slice(4,6));
    assert.deepEqual(teams.map(x=>x[10]),game.slice(4,6).reverse());
    const k=key(game[1],...game.slice(2,4).sort());
    assert(!games.has(k));games.set(k,{r,game,teams});
  }
  proofs.set(dir,games);
  return games;
}
for(const g of get('gateReview').filter(x=>x.league==='ВХЛ'&&x.flag==='0')){
  const day=(Date.parse(g.date)-Date.parse('2026-08-01'))/86400000;
  const prior=seals.findLast(x=>x.id===g.id&&+x.day<day);
  const k=key(day,...[g.slot,g.opponent].sort()),single=join(work,'gate-'+g.id+'-'+day+'b');
  const saved=fs.existsSync(join(single,'receipt.json'))?readGames(single).get(k):null;
  const {r,game,teams}=saved??readGames(join(work,'gate-groups',g.id+'-'+prior.day)).get(k);
  assert.equal(r.id,g.id);assert.equal(r.from,+prior.day);assert.equal(game[6],'False');
  const side=game[2]===g.slot?0:1;
  assert.deepEqual([game[2+side],game[3-side],game[4+side],game[5-side]],[g.slot,g.opponent,g.gf,g.ga]);
  assert.equal(teams[side][3],g.before);
  assert(teams.every(x=>+x[8]>0));
  for(const x of teams)if(x[3].startsWith('Вратарь'))
    assert(+x[2]+x[11].split('|').filter(p=>p==='Вратарь').length>=2,'unexplained goalie gap '+k);
  if(g.id==='V2'&&day===104){assert.equal(+teams[0][6],2);assert.equal(+teams[0][2],1);}
  if(seen.has(r.opening+k))continue;
  seen.add(r.opening+k);
  for(const x of teams)lower.push({id:r.id,from:r.from,date:date(day),slot:x[1],morningG:x[2],before:x[3],
    calls:x[4],newPlayers:x[5],calledKeepers:x[11].split('|').filter(p=>p==='Вратарь').length,extraKeepersOffSheet:x[6],size:x[7],onIceG:x[8],goals:x[9],against:x[10],input:r.opening});
}
csv(out,'lowerGates',lower);
for(const name of fs.readdirSync(out)){
  assert(/^[a-zA-Z0-9]+\.csv$/.test(name),name);
  const text=fs.readFileSync(join(out,name),'utf8');
  assert(!/([a-z]:[\\/]|@|password|token=|<Career>|\.xml|\.exe|System\.Reflection|^"?(?:=|\+))/im.test(text),name);
  assert(!text.includes('\ufffd'),name);
  get(name.slice(0,-4));
}
console.log(partial?'Verified sample':'Verified final observations',
  {worlds:careers.length,complete:finish.length,stopped:stops.length,annual:sum(careers,'annual'),
    accounts:books.length,leagueSeasons:seasons.length,games:sum(careers,'official'),points:seals.length});
