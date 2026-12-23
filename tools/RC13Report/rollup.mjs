// Public, non-identifying rollups. Each environment contributes at most one observation per date.
import fs from 'node:fs';
import assert from 'node:assert/strict';
const sum=(a,f)=>a.reduce((n,r)=>n+Number(f(r)),0);
const groups=(a,f)=>Object.entries(Object.groupBy(a,f));
const round=v=>Math.round(v*1e6)/1e6;
const median=a=>{
  if(!a.length)return null;
  a=a.map(Number).sort((a,b)=>a-b);
  return (a[(a.length-1)>>1]+a[a.length>>1])/2;
};
const lines=file=>fs.readFileSync(new URL('../../'+file,import.meta.url),'utf8').replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/);
function names(){
  const upper=lines('LeagueClubs.csv').slice(1).map(l=>l.split(';')[0]);
  const lower=new Map(lines('VhlClubs.csv').map(l=>l.split(';').slice(0,2)));
  const north=new Map(lines('NhlData82.cs').map(l=>l.match(/^\s*"([A-Z]{3})\|([^|]+)\|/)).filter(Boolean).map(m=>m.slice(1,3)));
  const result=new Map();
  for(const entry of lines('ClubFinance65.csv').slice(1)){
    const [,id,,slot]=entry.split(','),key=id.slice(1);
    const name=id[0]==='K'?upper[+slot]:id[0]==='V'?lower.get(key):north.get(key);
    assert(name&&id&&!result.has(id));result.set(id,name);
  }
  assert.equal(result.size,84);return result;
}
export function rollup(log,add,states,youth,snapshot){
  const clubs=names(),fiscal=log.Finance;
  const {Careers:careers}=log;
  for(const s of states){
    const c=careers.find(x=>x.id===s.id),detail=log.Outcomes.find(x=>x.id===s.id);
    add('Progress',{id:s.id,club:c?clubs.get(detail.club):'',seed:c?.seed,dynamic:c?.dynamic,
      through:s.through,verifiedYears:c?.verifiedYears,tenYears:c?.tenYears,checkpoints:c?.points,
      official:c?.official,technical:c?.technical,reason:detail?.cause??'unstarted',
      status:s.status,issues:s.issues});
    if(!c)continue;
    assert.equal(c.days,+s.days);
    assert.equal(c.technical,log.Forfeits?.filter(x=>x.id===c.id).length??0);
    assert.equal(c.zeroScoreRows,log.technical?.filter(x=>x.id===c.id).length??0);
    const ledger=fiscal.filter(x=>x.id===c.id);
    assert.equal(sum(ledger,x=>x.days),c.rows);
    assert.equal(sum(ledger,x=>x.newDelays),log.Arrears?.filter(v=>v.id===c.id).length??0);
    assert.equal(sum(ledger,x=>x.daysLate),sum((log.Arrears??[]).filter(v=>v.id===c.id),v=>v.days));
    const cashDays=sum(ledger,x=>x.positiveCashDaysLate);
    assert.equal(cashDays,sum((log.LateCash??[]).filter(v=>v.id===c.id),v=>v.days));
    const years=log.Years.filter(v=>v.verified&&v.id===c.id);
    const times=log.timing.filter(v=>v.id===c.id&&v.coverage==='full');
    assert(times.every(x=>x.load==='parallel'&&!+x.duplicate&&!+x.missing));
    const risk=log.Limits?.filter(x=>x.id===c.id)??[];
    const regs=risk.filter(x=>x.code==='registration');
    const active=log.active.filter(x=>x.id===c.id&&x.role==='all'&&x.league==='КХЛ');
    const pct=y=>{const x=active.find(v=>v.date===y+'-08-01');return x?round(x.youngShare*100):''};
    add('Checks',{id:c.id,years:years.length,through:c.through,ledgerRows:c.rows,pairs:c.pairs,
      cashErrors:c.reconciliationErrors,delays:sum(ledger,x=>x.newDelays),daysLate:sum(ledger,x=>x.daysLate),
      affectedClubs:new Set(ledger.filter(x=>+x.daysLate).map(x=>x.club)).size,positiveCashDaysLate:cashDays,
      cap:risk.filter(x=>x.code==='cap').length,floor:risk.filter(x=>x.code==='floor').length,
      places:risk.filter(x=>x.code==='places').length,registrations:regs.length,
      withRecall:sum(regs,x=>x.recallEvidence),withoutRecall:regs.filter(x=>!x.recallEvidence).length,
      technical:c.technical,archiveErrors:sum(log.archive13.filter(r=>r.id===c.id),x=>x.misplaced),
      khlStartPct:pct(2026),khl5Pct:pct(2031),khl10Pct:pct(2036)});
    for(const [club,list] of groups(ledger,r=>r.club)){
      const last=list.at(-1),first=list[0],flow=k=>round(sum(list,f=>f[k]));
      const largest=list.reduce((a,b)=>+a.minCash<=+b.minCash?a:b);
      const closing=list.findLast(f=>f.coverage==='full');
      const adjusted=flow('adjusted');
      assert(Math.abs(adjusted-(last.cash-first.opening-flow('borrowed')-flow('aid')-last.overdue))<0.001);
      add('Clubs',{id:c.id,through:c.through,slot:last.slot,club,name:clubs.get(club),currency:last.currency,
        opening:first.opening,cash:last.cash,principalDebt:last.principalDebt,overdue:last.overdue,
        accruedNotDue:last.accruedNotDue,netDebt:last.netDebt,wagesDue:flow('due'),paid:flow('paid'),
        otherDue:flow('otherDue'),contractualDue:flow('contractualDue'),operating:flow('operating'),
        borrowed:flow('borrowed'),repaid:flow('repaid'),aid:flow('aid'),adjusted,
        minCash:largest.minCash,minDate:largest.minDate,firstDelay:first.firstDelayInCareer,
        newDelays:flow('newDelays'),daysLate:flow('daysLate'),lastFullYear:closing?.year,yearEnd:closing?.cash,
        yearEndOverdue:closing?.overdue,yearAdjusted:closing?.adjusted});
    }
  }
  for(const metric of youth){
    const {league,date}=metric;
    const a=log.active.filter(v=>v.league===league&&v.role==='all');
    const at=a.filter(x=>x.date===date);
    const before=at.map(x=>a.find(v=>v.id===x.id&&v.date==='2026-08-01'));
    assert.equal(at.length,+metric.pairedRuns);assert.equal(new Set(at.map(x=>x.id)).size,at.length);
    const med=(list,k)=>median(list.map(x=>x[k]));
    const b=med(before,'youngShare'),v=med(at,'youngShare');
    const test=league==='КХЛ'&&at.length===9?(v>=.8*b?'пройдено':'не пройдено'):'не проверялось';
    assert.equal(test,metric.khlThreshold);
    if(at.length){assert(Math.abs(metric.baseline-b)<1e-10);assert(Math.abs(metric.current-v)<1e-10)}
    const ice=log.ice.filter(x=>x.league===league&&x.role==='all'&&x.stage==='1');
    const regular=at.map(x=>ice.find(r=>r.id===x.id&&+r.year===+date.slice(0,4)-1)).filter(Boolean);
    const initial=at.map(x=>ice.find(r=>r.id===x.id&&r.year==='2026')).filter(Boolean);
    const pc=n=>n===null?'':round(100*n);
    add('Youth',{league,date,paired:at.length,initialPct:pc(b),currentPct:pc(v),
      targetPct:league==='КХЛ'&&at.length?pc(.8*b):'',retainedPct:b?pc(v/b):'',status:test,
      regularCount:regular.length,initialIcePct:pc(med(initial,'youngShare')),currentIcePct:pc(med(regular,'youngShare')),
      meanAge:med(at,'meanAge'),rated86:med(at,'rated86'),rated90:med(at,'rated90')});
  }
  for(const [league,blocks] of groups(log.seasons,x=>x.league)){
    const played=new Set(blocks.filter(x=>x.result==='пройдено').map(x=>x.id+'/'+x.year));
    const parity=log.Parity.filter(x=>x.league===league&&played.has(x.id+'/'+x.year));
    for(const stage of ['1','2']){
      const rows=log.balance.filter(r=>r.league===league&&r.stage===stage&&played.has(r.id+'/'+r.season));
      const count=sum(rows,r=>r.games),technical=sum(rows,r=>r.technical),n=count-technical;
      assert.equal(count,sum(blocks.filter(x=>x.result==='пройдено'),x=>stage==='1'?x.regular:x.playoffs));
      add('Sport',{league,stage,years:played.size,games:count,technical,
        goalsPerGame:n?round(sum(rows,r=>+r.homeGoals + +r.awayGoals)/n):'',
        homeWinShare:n?round(sum(rows,r=>r.homeWinShare*(r.games-r.technical))/n):'',
        xgCoverage:sum(rows,r=>r.nxG),xgPerMeasuredGame:sum(rows,r=>r.nxG)?round(sum(rows,r=>r.xG)/sum(rows,r=>r.nxG)):'',
        winners:stage==='2'?new Set(parity.map(r=>r.winner)).size:'',
        winSdMedian:stage==='1'?median(parity.map(r=>r.winSd)):''});
    }
  }
  if(!snapshot)assert.equal(log.Clubs.length,9*84);
}
