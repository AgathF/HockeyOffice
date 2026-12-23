// Public indicators use club and competition aggregates only.
import assert from 'node:assert/strict';
import {V,N,K,years,key,sum,index,ratio,pct,round,leagues,groups,mean,unique,rowKey} from './lib.mjs';
function med(list,f,q=.5){
  const values=list.map(typeof f==='function'?f:r=>r[f]).sort((a,b)=>a-b);
  return values.length?round(values[Math.ceil(q*values.length)-1],3):null;
}
const count=(a,f)=>a.filter(f).length;
const pctChange=(a,first,last)=>pct(sum(a,last),sum(a,first));
const title=r=>r.date.slice(0,4);
const focus=[60,83,56,67,81,75,57];
export function indicators(x){
  const members=index(x.membership,rowKey),market=index(x.marketClub,rowKey);
  const runs=index(x.careers,r=>r.id);
  const finance=x.finance,seasonFacts=[],age=[],position=[],liquidity=[],roles=[],activity=[],north=[],focusNhl=[];
  const open=new Set(finance.map(r=>key(r.id,r.year)));
  const at=(a,year,league)=>a.filter(r=>r.year===year&&r.league===league&&open.has(key(r.id,year)));
  for(const r of x.membership){
    if(r.league===N)continue;
    const c=members.get(key(r.id,r.year+1,r.slot));
    if(!c)continue;
    assert.equal(r.league!==c.league,x.changes.some(q=>q.id===r.id&&q.slot===r.slot&&q.date===(r.year+1)+'-08-01'));
    if(r.league!==c.league||r.parent!==c.parent){
      assert(runs.get(r.id).dynamic||r.league===c.league);
      roles.push({id:r.id,year:r.year+1,slot:r.slot,name:r.name,from:r.league,to:c.league,parentOld:r.parentName,
        parentNew:c.parentName,limitOld:r.limit,limitNew:c.limit,newCost:c.openingCap,planOld:r.plan,planNew:c.plan,
        farmPlanOld:r.farmPlan,farmPlanNew:c.farmPlan});
    }
  }
  for(const year of [...years,2030])for(const league of leagues){
    const y=x.people.filter(r=>+title(r)===year&&r.league===league);
    if(!y.length)continue;
    const incumbents=y.filter(r=>r.u22SameLeague!==null),n=sum(incumbents,'u22SameLeague');
    const f=x.free.filter(r=>+title(r)===year&&r.pool===(league===N?N:'Внутренний'));
    age.push({year,league,runs:y.length,active:sum(y,'count'),age:round(sum(y,r=>r.age*r.count)/sum(y,'count'),2),
      old35:sum(y,'old35'),oldPct:pct(sum(y,'old35'),sum(y,'count')),young:sum(y,'young'),youngPct:pct(sum(y,'young'),sum(y,'count')),
      rated86:sum(y,'rated86'),u22Observed:incumbents.length?n:null,u22Stayed:pct(n,sum(incumbents,'young')),
      u22Improved:pct(sum(incumbents,'u22Improved'),n),u22Growth:round(ratio(sum(incumbents,r=>r.u22SameLeague*r.u22Change),n),3),
      currency:y[0].currency,medianWage:med(y,'wageMedian'),p90Wage:med(y,'wageP90'),
      avgWage:round(sum(y,r=>r.count*r.wageMean)/sum(y,'count'),2),
      freePool:f[0].pool,freeMean:round(mean(f,'available'),1),freeRated:round(mean(f,'rated80'),1),
      freeYoung:round(mean(f,'u22'),1),freeGoalies:round(mean(f,'goalies'),1)});
  }
  for(const year of years){
    const f=x.nhl.filter(r=>r.year===year&&r.coverage==='full');
    if(f.length){
      const team=(list,slot)=>{
        const idSet=new Set(list.map(r=>r.id)),all=x.denied.filter(r=>r.year===year&&idSet.has(r.id)&&(slot==null||r.slot===slot));
        const ep=x.episodes.filter(r=>r.year===year&&idSet.has(r.id)&&(slot==null||r.slot===slot));
        const stats={year,slot,name:slot==null?N:list[0].name,runs:idSet.size,teams:list.length,
          starts:sum(list,'regular')+sum(list,'playoff'),bad:all.length,verified:sum(all,'confirmed'),
          different:unique(all.map(a=>key(a.id,a.date,Math.min(a.slot,a.opponent),Math.max(a.slot,a.opponent)))),
          affected:unique(all.map(a=>a.id)),clubs:unique(all.map(a=>a.slot)),episodes:ep.length,withoutGame:count(ep,r=>!r.games),
          ltirToGame:count(ep,r=>r.ltirExit&&r.games),irToGame:count(ep,r=>r.irExit&&r.games),
          maxStreak:Math.max(...list.map(r=>r.maxStreak)),minG:Math.min(...list.map(r=>r.minG)),
          peakContracts:Math.max(...list.map(r=>r.maxContracts)),peakActive:Math.max(...list.map(r=>r.maxPlacesLimited)),
          maxOver:Math.max(...list.map(r=>r.maxOver)),maxGap:Math.max(...list.map(r=>r.maxGap))};
        for(const k of ['regular','playoff','capGames','floorGames','placesGames','playoffCapGames','contractsGames',
          'notFiled','offDenied','afterOnly','grace','irExit','ltirExit','ltirStart','recalls','returned',
          'short','standby','ebugIce','gamesUnder2','summerOver','exceptionDays','cupAlert','lateFix'])stats[k]=sum(list,k);
        assert.equal(stats.bad,sum(list,'gameDenial'));
        return stats;
      };
      north.push(team(f,null));
      for(const slot of focus)focusNhl.push(team(f.filter(r=>r.slot===slot),slot));
    }
    for(const league of leagues){
      const a=at(finance,year,league);if(!a.length)continue;
      const s=at(x.sports,year,league),regular=s.filter(r=>r.stage===1),cup=s.filter(r=>r.stage===2);
      const h=at(x.injuries,year,league),g=at(x.seasons,year,league),z=at(x.depth,year,league);
      assert.equal(sum(g,'regular'),sum(regular,'games'));assert.equal(sum(g,'playoffs'),sum(cup,'games'));
      const played=sum(regular,'played')+sum(cup,'played');
      const detail=sum(regular,'measured')+sum(cup,'measured');
      seasonFacts.push({year,league,runs:g.length,passed:sum(g,'ok'),scheduled:sum(g,'planned'),regular:sum(regular,'games'),
        playoffs:sum(cup,'games'),exhibitions:sum(s.filter(r=>!r.stage),'games'),series:sum(g,'series'),
        bracketDiff:sum(g,'bracketDiff'),tableDiff:sum(g,'tableDiff'),calendarDiff:sum(g,'calendarDiff'),
        measured:detail,played,injuries:sum(h,'injuries'),injuryDays:sum(h,'days'),goalieInjuries:sum(h,'goalies'),
        warmup:sum(h,'warmup'),long:sum(h,'long'),samples:sum(z,'samples'),under2:sum(z,'under2'),
        shortD:sum(z,'shortD'),shortF:sum(z,'shortF'),maxInjured:Math.max(...z.map(r=>r.maxInjured))});
      for(const [role,b] of [['all',a],...(league===V?[['farm',a.filter(r=>r.parent>=0)],['independent',a.filter(r=>r.parent<0)]]:[])]){
        if(!b.length)continue;
        const traded=b.map(r=>market.get(rowKey(r)));
        const money={year,league,role,clubs:b.length,currency:b[0].currency,late:count(b,r=>r.peak),
          july:count(b,r=>r.overdue),julyPct:pct(count(b,r=>r.overdue),b.length),lateDays:sum(b,'lateDays'),
          prolonged:count(b,r=>r.longest>=90),cashMdn:med(b,'cash'),cash90:med(b,'cash',.9),
          overAnnual:count(b,r=>r.cash>r.expense),overTwo:count(b,r=>r.cash>2*r.expense),negative:count(b,r=>r.cash<0),
          debt30:count(b,r=>r.stillDebt30>0),tracked30:count(b,r=>r.stillDebt30!==null),
          debt90:count(b,r=>r.stillDebt90>0),tracked90:count(b,r=>r.stillDebt90!==null),
          paidPct:pct(sum(b,'paid'),sum(b,'due')),currentPct:pct(sum(b,r=>Math.max(0,r.paid-r.openingArrears)),sum(b,'due')),
          allPaidPct:pct(sum(b,'paid'),sum(b,r=>r.due+r.openingArrears)),zero:sum(b,'noPay'),
          below75:count(b,r=>r.currentPct<75),dueAvg:round(mean(b,'due'),2),salaryIncomePct:pct(sum(b,'due'),sum(b,'income')),
          renewals:sum(traded,'renewals'),raised:sum(traded,'raised'),renewPct:pctChange(traded,'prior','newWages')};
        for(const k of ['income','owner','region','partners','leagueIncome','farmIn','expense','farmOut','aid','farmAidOut',
          'farmAidIn','ownerAid','requests','aidGranted','borrowed','repaid','cash','principal','accruing','accrual','otherDue','openingArrears',
          'paid','due','overdue','transferIn','transferOut','waiversIn','waiversOut','farmDue','receivable','adjusted'])money[k]=sum(b,k);
        liquidity.push(money);
      }
      const deals=at(x.marketClub,year,league),m=at(x.domestic,year,league);
      const by=x.migration.filter(r=>r.year===year&&r.to===league);
      const changes=x.trades.filter(r=>r.year===year&&(r.to===league||r.from===league));
      const renewals=changes.filter(r=>r.kind==='продление'&&r.to===league);
      const ac={year,league,runs:g.length,clubs:a.length,aiRenewals:sum(renewals,'ai'),renewPct:pctChange(deals,'prior','newWages'),
        swapRecords:sum(changes.filter(r=>r.kind.toLowerCase().includes('обмен')),'count'),
        foreignIn:sum(by,'deals'),withGames:sum(by,'played'),with300:sum(by,'minutes300'),
        sharePlaying:pct(sum(by,'played'),sum(by,'deals')),minutes:round(sum(by,'regularMinutes')+sum(by,'cupMinutes'),2),
        movesOut:sum(x.migration.filter(r=>r.year===year&&r.from===league),'deals')};
      for(const k of ['arrivals','departures','free','renewals','raised','prior','newWages','rookies','junior','bridges','activate','expired','waived'])ac[k]=sum(deals,k);
      activity.push(ac);
      if(m.length){
        const filed=m.filter(r=>r.closed!==undefined),annual=k=>filed.length?sum(filed,k):null;
        if(league===K)assert.equal(filed.length,m.length);
        position.push({year,league,slots:m.length,overGames:sum(m,'overGames'),underGames:sum(m,'underGames'),
          daysOver:sum(m,'daysOver'),afterFiling:sum(m,'afterFiling'),capDays:annual('capDays'),interim:annual('interim'),
          levyClubs:filed.length?count(filed,r=>r.levy>0):null,levy:annual('levy'),closed:annual('closed'),
          changed:a.filter(r=>members.get(key(r.id,year+1,r.slot))?.league!==league).length,
          links:a.filter(r=>r.parent>=0).length,
          changeParent:a.filter(r=>members.get(key(r.id,year+1,r.slot))?.parent!==r.parent).length});
      }
    }
  }
  // Focused control windows and per-club counts replace the daily private observations.
  const windowCases=x.examples.filter(r=>r.slot===60&&r.id==='N1'||r.slot===83&&r.id==='N3'||r.slot===57&&r.id==='K2'||
    [56,67].includes(r.slot)&&r.id==='N2'||[81,75].includes(r.slot));
  const result={seasonFacts,age,position,liquidity,roles,activity,north,focusNhl,examples:windowCases};
  delete x.returns;
  return result;
}
