// Supplement to the sealed RC13 Save export. Inputs come only from the accepted career and its aggregate.
import assert from 'node:assert/strict';
import {join} from 'node:path';
import {books} from './books.mjs';
const date=d=>new Date(Date.UTC(2026,7,1+d)).toISOString().slice(0,10);
const day=s=>(Date.parse(s+'T00:00:00Z')-Date.UTC(2026,7,1))/864e5;
const season=d=>+date(d).slice(0,4)-(date(d).slice(5,7)<'08'?1:0);
const groups=(a,f)=>Object.entries(Object.groupBy(a,f));
const sum=(a,f)=>a.reduce((n,r)=>n+Number(f(r)),0);
const num=v=>Math.round(1e4*v)/1e4;
const get=(m,k,f)=>{if(!m.has(k))m.set(k,f());return m.get(k)};
const episodeKey=(s,y)=>s+'/'+y;
const watch=[0,41,44,82];
export function detail(id,data,add,finance,ctl) {
  const prior=new Map(),yearly=new Map(),first=new Map(),monthly=new Map(),debts=new Map();
  const games=new Map(),seen=new Set(),beginnings=new Map(),health=new Map(),reasons=[];
  const cuts=new Map(watch.map(t=>[t,[]]));
  const gamesByDay=new Map(),forfeits=[],liquid=[],fiscal=new Map();
  const clubAt=new Map(finance.map(f=>[+f.slot,f.club]));
  const bySlot=new Map(ctl.map(x=>[x.day+'/'+x.slot,x]));
  let managed;
  function observe(x) {
    const [kind,ds,ts]=x,d=+ds,t=+ts;
    if(kind==='opening'){ managed=+x[3];return; }
    if(kind==='failure'){reasons.push({date:date(d),reason:ts});return;}
    if(kind==='cash'){
      const y=+x[29],k=episodeKey(t,y),scale=+x[5],cash=+x[7],overdue=+x[9];
      const prev=prior.get(t)??{cash:+x[6],overdue:0};
      const r=get(yearly,k,()=>({openDebt:prev.overdue,low:prev.cash,lowDate:date(d),newDelays:0,
        daysLate:0,negativeDays:0,peak:overdue,positiveLate:0,end:+x[30]}));
      r.end=+x[30];
      if(+x[22]<r.low){r.low=+x[22];r.lowDate=date(d)}
      if(cash<0)r.negativeDays++;
      if(overdue>0) {
        r.daysLate++;
        if(cash>0)r.positiveLate++;
        if(!prev.overdue){
          r.newDelays++;
          if(!first.has(t))first.set(t,date(d));
          const episode={id,slot:t,club:x[3],currency:x[4],start:date(d),last:date(d),cleared:'',
            days:0,openingCash:prev.cash/scale,due:+x[18]/scale,paid:+x[19]/scale,
            closeCash:cash/scale,unpaid:overdue/scale,peak:0,daysWithCash:0};
          debts.set(t,episode);add('Arrears',episode);
        }
        const a=debts.get(t);
        a.days++;a.last=date(d);a.peak=Math.max(a.peak,overdue/scale);a.daysWithCash+=Number(cash>0);
        r.peak=Math.max(r.peak,overdue);
      }else if(prev.overdue){debts.get(t).cleared=date(d);debts.delete(t)}
      if(id==='K1'&&watch.includes(t)){
        const month=date(d).slice(0,7);
        const m=get(monthly,t+'/'+month,()=>({id,club:x[3],currency:x[4],month,days:0,
          opening:prev.cash,minimum:prev.cash,cash:0,due:0,paid:0,otherDue:0,overdue:0,income:0,expenses:0,
          operating:0,aid:0,borrowingNet:0,scale}));
        m.days++;m.cash=cash;m.minimum=Math.min(m.minimum,+x[22]);m.due+=+x[18];m.paid+=+x[19];
        m.otherDue+=+x[20];m.overdue=overdue;m.income+=+x[13];m.expenses+=+x[14];m.operating=m.income-m.expenses;
        m.aid+=+x[17];m.borrowingNet+=x[15]-x[16];
        assert.equal(m.opening+m.operating+m.aid+m.borrowingNet,m.cash);
      }
      if(cash>0&&overdue>0)liquid.push({id,club:x[3],slot:t,day:d,date:date(d),currency:x[4],cash:cash/scale,overdue:overdue/scale,paid:+x[19]/scale,nextWage:''});
      if(prev.waiting)prev.waiting.nextWage=+x[19]/scale;
      prior.set(t,{cash,overdue,waiting:cash>0&&overdue>0?liquid.at(-1):null});
    }
    if(kind==='game'){
      const m={d,l:ts,stage:+x[3],home:+x[4],away:+x[5],h:+x[6],a:+x[7],forfeit:+x[8]};
      if(m.forfeit)forfeits.push({...m,shootout:x[9]});
      for(const team of [m.home,m.away]){
        get(games,team,()=>[]).push(m);gamesByDay.set(ds+'/'+team,m);
      }
    }
    if(kind==='medical'){
      const r=get(health,t,()=>({days:0,irDays:0,irPlayerDays:0,callDays:0,exceptionDays:0,carryMax:0,deferralMax:0,
        used:0,short:0,maxNext:null}));
      r.days++;r.irDays+=Number(!!x[3]);r.irPlayerDays+=x[3].split('|').filter(Boolean).length;
      r.callDays+=Number(!!x[4]);r.exceptionDays+=Number(x[4].split('|').some(v=>v.endsWith(':1')));
      r.carryMax=Math.max(r.carryMax,+x[5]);r.deferralMax=Math.max(r.deferralMax,+x[6]);
      if(x[7]!=='')r.maxNext=Math.max(r.maxNext??0,+x[7]);r.used+=+x[8];r.short+=+x[10];
    }
    if(kind==='ice'&&+x[9]>0){
      const lg=x[3],key=lg+'/'+x[5],year=+x[2];
      if(seen.has(key))return;
      seen.add(key);
      const r=get(beginnings,lg+'/'+year,()=>({id,year,league:lg,firstObserved:0,young:0,unknownAge:0}));
      r.firstObserved++;r.young+=Number(+x[6]>0&&+x[6]<=22);r.unknownAge+=Number(x[6]==='0');
    }
  }
  async function finish(dir,last,verified,faults) {
    for(const f of finance) {
      const t=+f.slot,y=+f.year,k=episodeKey(t,y),r=yearly.get(k),scale=+f.scale;
      assert.equal(r.low/scale,+f.minCash);
      const change=+f.overdue-r.openDebt/scale;
      const adjusted=num(+f.operating-(+f.repaid)-change);
      assert(Math.abs(adjusted-f.adjusted)<0.0001);
      const status=f.coverage!=='full'?'partial':!r.daysLate?'onTime':
        adjusted<0?'negativeFlow':+f.overdue?'unsettled':+f.aid>0||+f.borrowed>0?'funded':
        r.openDebt>0?'openingDebt':'timing';
      const rec={openingArrears:r.openDebt/scale,firstDelayInCareer:first.get(t)??'',minDate:r.lowDate,
        newDelays:r.newDelays,daysLate:r.daysLate,negativeDays:r.negativeDays,peakArrears:r.peak/scale,
        positiveCashDaysLate:r.positiveLate,pattern:status};
      fiscal.set(k,rec);
      if(id==='K1'&&watch.includes(t))cuts.get(t).push({year:y,end:r.end});
    }
    for(const {scale,...m} of monthly.values()){
      for(const k of Object.keys(m))if(typeof m[k]==='number'&&k!=='days')m[k]/=scale;
      add('Months',m);
    }
    if(id==='K1'){
      const book=await books(join(dir,last.seg,last.name,'slot.xml'),last.slot,cuts,finance);
      for(const r of book)add('Books',{id,...r});
    }
    for(const [club,list] of groups(liquid,x=>x.club)){
      const home=x=>gamesByDay.get(x.day+'/'+x.slot)?.home===x.slot;
      add('LateCash',{id,club,days:list.length,homeGames:list.filter(home).length,
        observedTomorrow:list.filter(x=>x.nextWage!=='').length,nextDayPaid:list.filter(x=>x.nextWage>0).length,
        first:list[0].date,firstCash:list[0].cash,firstOverdue:list[0].overdue,firstNextDayPaid:list[0].nextWage});
    }
    for(const b of beginnings.values())add('FirstIce',b);
    const stop=reasons.at(-1),error=faults.at(-1);
    const bad=stop?day(stop.date):error?+error.split(';')[0]:null;
    const at=bad===null?null:verified.filter(v=>v.d<bad).at(-1);
    const cause=stop?.reason??error?.split(';').slice(2).join(' ')??'';
    add('Outcomes',{id,managed,club:clubAt.get(managed),through:date(last.d),days:last.d,status:last.status,
      cause:stop?'game':error?'exception':last.d===3653?'complete':'partial',failure:bad===null?'':date(bad),
      detail:cause,priorPoint:at?date(at.d):'',priorSegment:at?.seg??'',priorDay:at?.name??''});
    for(const [t,h] of health){
      const net=goalies.get(t)??{};
      assert.equal(h.days,last.d+1);
      add('Emergency',{id,slot:t,club:clubAt.get(t),...h,benchOnly:net.bench??0,onIce:net.played??0,
        repeated:net.repeats??0,zeroGoalieSeconds:net.zero??0});
    }
    for(const r of data('transfers'))add('FollowingSeason',{id,...r});
    // Sport12 emits a technical row per zero-scoring side only. A shootout
    // forfeit may have two nonzero scores. Count the game flag exactly once.
    const zeroRows=data('technical');
    for(const f of zeroRows){
      const m=gamesByDay.get(f.day+'/'+f.slot);
      assert(m?.forfeit&&+f.stage===m.stage&&(m.home===+f.slot?m.h:m.a)===0);
    }
    assert.equal(forfeits.length,sum(data('balance'),r=>r.technical));
    for(const m of forfeits){
      const loser=m.h===m.a?null:m.h<m.a?m.home:m.away;
      const c=bySlot.get(m.d+'/'+loser);
      const rows=zeroRows.filter(f=>+f.day===m.d&&[m.home,m.away].includes(+f.slot));
      assert.equal(rows.length,Number(m.h===0)+Number(m.a===0));
      add('Forfeits',{id,date:date(m.d),league:m.l,stage:m.stage,home:clubAt.get(m.home),away:clubAt.get(m.away),
        homeGoals:m.h,awayGoals:m.a,shootout:m.shootout,loser:clubAt.get(loser),zeroScoreRows:rows.length,
        recordedReason:rows.find(f=>+f.slot===loser)?.reason,goalies:c?.goalies,defenders:c?.defenders,
        forwards:c?.forwards,injured:c?.injured,flags:c?.observations,recall:c?Number(!!c.legalRecall):''});
    }
    for(const r of data('incidents')){
      if(!['registration','cap','floor','places','quota','clubBudget'].includes(r.code))continue;
      const t=+r.slot,d=day(r.first),c=bySlot.get(d+'/'+t),g=gamesByDay.get(d+'/'+t);
      const next=games.get(t)?.find(x=>x.d>d&&x.stage>0);
      assert(c&&c.observations.split('|').includes(r.code));
      const recall=!!r.legalRecall;
      const primary=c.reason.includes('Превышение')?'ceiling':c.reason.includes('больше 23')?'roster23':
        c.reason.includes('До пола')?'floor':c.reason.includes('Для матча')?'depth':c.reason.includes('Плей-офф')?'playoffs':c.reason?'filing':
        c.regime==='regular'?'waiverCandidate':'limit';
      add('Limits',{id,club:clubAt.get(t),slot:t,year:r.year,league:r.league,managed:Number(t===managed),
        code:r.code,first:r.first,last:r.last,observations:r.observations,nextClear:r.nextClear,primary,
        firstFlags:c.observations,regime:c.regime,places:c.places,max:c.max,goalies:c.goalies,defenders:c.defenders,
        forwards:c.forwards,injured:c.injured,unit:c.unit,capOver:Math.max(0,c.cap-c.ceiling),floorGap:Math.max(0,c.minimum-c.floor),
        actualGame:Number(!!g),technical:g?.forfeit??'',nextOfficial:next?date(next.d):'',nextTechnical:next?.forfeit??'',
        recallEvidence:Number(recall),firstLegalRecall:recall?r.legalRecall.slice(0,10):''});
    }
    const standings=data('tables');
    for(const [key,list] of groups(standings,x=>x.league+'/'+x.year)){
      const {year,league}=list[0],wins=list.map(x=>x.wins/x.played),avg=sum(wins,x=>x)/wins.length;
      const champ=data('seasons').find(x=>x.league===league&&x.year===year)?.champion;
      const keySlots=new Set(list.map(x=>x.slot));assert.equal(keySlots.size,list.length);
      add('Parity',{id,year,league,clubs:list.length,games:sum(list,x=>x.played)/2,
        topClub:clubAt.get(+list[0].slot),winner:clubAt.get(+champ),championRank:list.find(x=>x.slot===champ)?.rank,
        winSd:num(Math.sqrt(sum(wins,x=>(x-avg)**2)/wins.length)),best:num(Math.max(...wins)),worst:num(Math.min(...wins)),
        topPoints:list[0].points,bottomPoints:list.at(-1).points});
    }
    for(const team of [0,41,44,49,58,75,81,82]){
      const controls=ctl.filter(v=>+v.slot===team);
      for(const [yr,list] of groups(controls,x=>season(+x.day))){
        const matches=(games.get(team)??[]).filter(x=>season(x.d)===+yr&&x.stage>0);
        const flagged=k=>list.filter(c=>c.observations.split('|').includes(k)).length;
        add('Focus',{id,club:clubAt.get(team),slot:team,year:yr,league:list[0].league,samples:list.length,
          cap:flagged('cap'),floor:flagged('floor'),places:flagged('places'),denials:flagged('registration'),
          goalies:flagged('goalies'),defenders:flagged('defenders'),forwards:flagged('forwards'),
          minGoalies:Math.min(...list.map(x=>+x.goalies)),minDefenders:Math.min(...list.map(x=>+x.defenders)),
          minForwards:Math.min(...list.map(x=>+x.forwards)),official:matches.length,technical:sum(matches,x=>x.forfeit),
          firstGame:matches.length?date(matches[0].d):''});
      }
    }
  }
  const goalies=new Map();
  for(const x of data('goalies')){
    const r=get(goalies,+x.slot,()=>({bench:0,played:0,repeats:0,zero:0,previous:false}));
    const used=+x.benchOnly||+x.onIce;
    r.bench+=+x.benchOnly;r.played+=+x.onIce;r.repeats+=Number(!!used&&!!r.previous);
    r.zero+=Number(+x.goalieSeconds===0);r.previous=used;
  }
  return {observe,finish,columns:f=>fiscal.get(episodeKey(f.slot,f.year)),technical:()=>forfeits.length};
}
