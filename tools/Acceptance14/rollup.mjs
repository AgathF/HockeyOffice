import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {chain,json,digest,config,identity,schedule} from '../RC12Checks/store.mjs';
import {key,rowKey,groups,sum,mean,pct,ratio,round,date,csv,read,years,leagues,unique,index} from './lib.mjs';
import {compare} from './compare.mjs';
import {indicators} from './indicators.mjs';
const [base,saved,out,mode]=process.argv.slice(2);
const series=resolve(base),target=join(series,'careers'),report=join(series,'report'),dest=resolve(out);
const pin=json(join(target,'matrix.json')).pin,h=schedule('four'),snapshot=mode==='snapshot';
const runs=[],checks=[];
for(const p of h.plans){
  const source=join(saved,p.id+'.json');
  if(snapshot&&!fs.existsSync(source))continue;
  const r=json(source);
  const a=r.career;
  if(!snapshot)assert.equal(r.source.snapshot,false,'Only complete chains in a final rollup');
  const dir=join(target,p.id);
  const {points,manifest}=chain(dir,snapshot?a.days:null);
  assert.equal(r.source.last,points.at(-1).link);assert.equal(r.source.game,pin.game);
  assert.equal(r.source.checks,pin.checks);assert.equal(manifest.kind,'original');
  assert.equal(identity(manifest.conf),identity(config({pin},p.id,'delegated',true)));
  if(!snapshot){
    const ref=join(report,p.id),summary=json(join(ref,'summary.json'));
    assert.equal(a.days,summary.days);
    assert.equal(a.matches,summary.matches);
    assert.equal(a.technical,summary.technical);
    assert.equal(a.points,summary.points);
    assert.equal(a.paired,summary.pairs);
    const f=index(read(join(ref,'finance.csv')),r=>key(r.year,r.slot));
    for(const row of [...r.finance,...r.partialFinance]){
      const o=f.get(key(row.year,row.slot));assert(o);
      assert.equal(o.coverage,r.finance.includes(row)?'full':'partial');
      for(const field of ['opening','cash','income','aid','due','paid','overdue','adjusted']){
        assert(Math.abs(+o[field]-row[field])<.001,key(p.id,row.year,row.slot,field));
      }
      assert.equal(+o.expenses,row.expense);
    }
    const incidents=read(join(ref,'issues.csv'));
    a.standSeasons=summary.careerSeasons;a.standIssues=summary.issues;
    assert.equal(incidents.length,summary.issues);
    for(const [type,rows] of groups(incidents,x=>x.reason.startsWith('Проверки пола')?'годовой контроль':
      x.reason.startsWith('Просрочка зарплаты')?'просрочка':x.reason===a.reason?'остановка':x.reason.split(' ')[0]))
      checks.push({id:p.id,type,count:rows.length});
    if(!summary.atEnd||summary.provisional||summary.careerSeasons!==4)a.endVerified=0;
  }
  runs.push(r);
}
const data={careers:runs.map(r=>r.career),checks};
for(const name of Object.keys(runs[0]).filter(k=>Array.isArray(runs[0][k])))data[name]=runs.flatMap(r=>r[name]);
Object.assign(data,compare(data.finance,data.marketClub,data.migration));
Object.assign(data,indicators(data));
for(const a of data.denied){
  a.coverage=data.seasons.some(s=>s.id===a.id&&s.year===a.year&&s.league==='НХЛ'&&s.ok)?'full':'partial';
  a.controlled=Number(a.slot===data.careers.find(c=>c.id===a.id).slot);
}
const names13=new Set(['K1','K2','K3','V1','V2','V3','N2']);
for(const a of data.historical){
  const b=data.sports.filter(x=>x.year===a.year&&x.league===a.league&&x.stage===1&&names13.has(x.id)&&x.coverage==='full');
  a.nowYoungPct=pct(sum(b,'u22Minutes'),sum(b,'minutes'));a.nowGpm=round(ratio(sum(b,'goals'),sum(b,'played')),3);
}
const leagueStats=[];
for(const a of groups(data.sports.filter(s=>s.coverage==='full'&&s.stage>0),r=>key(r.year,r.league,r.stage)).values()){
  const {year,league,stage}=a[0],n=sum(a,'played');
  const r={year,league,stage,runs:a.length,games:sum(a,'games'),technical:sum(a,'technical'),
    goalsPerGame:round(ratio(sum(a,'goals'),n),3),shotsPerGame:round(ratio(sum(a,'shots'),sum(a,'measured')),3),
    measured:sum(a,'measured'),shotPct:pct(sum(a,'measuredGoals'),sum(a,'shots')),
    savePct:pct(sum(a,'saves'),sum(a,'saves')+sum(a,'against')),
    extraPct:pct(sum(a,'extra'),n),shootoutPct:pct(sum(a,'shootouts'),league==='ВХЛ'?sum(a,'measured'):n),homePct:pct(sum(a,'homeWins'),n),
    overtime:sum(a,'fullExtra')-sum(a,'shootouts'),shootouts:sum(a,'shootouts'),simpleExtra:sum(a,'simpleExtra'),
    goalieOnlyShots:sum(a,'goalieOnlyShots'),noGoalie:sum(a,'noGoalie'),
    shortGoalies:sum(a,'shortGoalies'),shortSkaters:sum(a,'shortSkaters'),u22Pct:pct(sum(a,'u22Minutes'),sum(a,'minutes'))};
  leagueStats.push(r);
}
data.leagues=leagueStats.sort((a,b)=>a.year-b.year||leagues.indexOf(a.league)-leagues.indexOf(b.league)||a.stage-b.stage);
const total={game:pin.game,checks:pin.checks,snapshot,careers:runs.length,verified:sum(data.careers,'endVerified'),
  seasons:sum(data.careers,'seasons'),leagueSeasons:sum(data.careers,'leagues'),year3:sum(data.careers,'year3'),
  days:sum(data.careers,'days'),matches:sum(data.careers,'matches'),official:sum(data.careers,'official'),
  technical:data.forfeits.length,points:data.seals.length,cash:sum(data.careers,'cash'),fees:data.feeIssues.length,
  clubs:data.finance.length,partialClubs:data.partialFinance.length,nhl:data.denied.length,confirmed:sum(data.denied,'confirmed'),
  completeNhl:sum(data.north,'verified'),scoreFlags:data.anomalies.length};
if(!snapshot){
  const official=json(join(report,'totals.json'));
  assert.equal(official.seasons,sum(data.careers,'standSeasons'));
  assert.equal(official.careers,runs.length);
  assert.equal(official.seasons,total.seasons);
  const progress=json(join(series,'progress.json'));
  assert.equal(progress.verifiedDays,total.days);
  assert.equal(progress.checkpoints,total.points);
  assert.equal(progress.boundaries,total.seasons);
  assert.equal(progress.finished,total.verified);
  total.standPassed=official.passed;
}
assert.equal(unique(data.careers.map(c=>c.id)),runs.length);
fs.mkdirSync(dest,{recursive:true});
if(!data.roles.length)csv(dest,'roles',[],'id year slot name from to parentOld parentNew limitOld limitNew newCost planOld planNew farmPlanOld farmPlanNew'.split(' '));
for(const [k,v] of Object.entries(data))if(v.length)csv(dest,k,v);
for(const [k,cols] of Object.entries({forfeits:'id year league date stage home away h a loser reason',anomalies:'id year league date stage home away slot problem expected actual',feeIssues:'id day slot legs balance',changes:'id date slot name from to oldParent parent',denied:'id year date slot name stage flags'}))
  if(!data[k]?.length)csv(dest,k,[],cols.split(' '));
fs.writeFileSync(join(dest,'totals.json'),JSON.stringify(total,null,2)+'\n');
console.log(total);
