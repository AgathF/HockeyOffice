import assert from 'node:assert/strict';
import {V,N,K,years,key,sum,get,index,ratio,pct,round,date,leagues,groups,mean,unique,rowKey} from './lib.mjs';
import {reference,oldFile} from './reference.mjs';
import {read} from './lib.mjs';
export function compare(finance,marketClub,migration){
  const models=reference(),actual=index(finance,rowKey);
  const old=index(models.filter(r=>r.model==='RC13'),rowKey);
  const fixed=index(models.filter(r=>r.model==='Finance'),rowKey);
  const matched=finance.filter(r=>old.has(rowKey(r)));
  const stable=matched.filter(r=>{
    const ref=old.get(rowKey(r));
    return ref.league===r.league&&(ref.parent>=0)===(r.parent>=0);
  });
  const samples={matched,stable,all:finance};
  const periods=[['1-3',[2026,2027,2028]],['1-4',years],...years.map(y=>[String(y-2025),[y]])];
  const comparison=[],risk=[],byClub=[],clubRisk=[],historical=[],fees=index(marketClub,rowKey);
  function summarise(a){
    return {runs:unique(a.map(r=>r.id)),clubYears:a.length,currency:a[0]?.currency,
      negative:a.filter(x=>x.cash<0).length,zeroPaid:a.filter(x=>x.due>0&&!x.paid).length,
      zeroPaidPct:pct(a.filter(x=>x.due>0&&!x.paid).length,a.length),
      july:a.filter(x=>x.overdue>0).length,julyPct:pct(a.filter(x=>x.overdue>0).length,a.length),
      anyLate:a.filter(x=>x.peak>0).length,peak:Math.max(...a.map(x=>x.peak)),due:sum(a,'due'),paid:sum(a,'paid'),
      paidDuePct:pct(sum(a,'paid'),sum(a,'due')),overdue:sum(a,'overdue'),cashMean:round(mean(a,'cash'),2),
      income:sum(a,'income'),expense:sum(a,'expense'),aid:sum(a,'aid'),farm:sum(a,'farmOut'),
      farmAid:sum(a,'farmAidOut'),farmExpensePct:pct(sum(a,'farmOut')+sum(a,'farmAidOut'),sum(a,'expense')),
      outstanding:sum(a,'farmDue')};
  }
  for(const [sample,list] of Object.entries(samples)){
    const all=[...list.map(x=>({...x,model:'Integration'}))];
    if(sample!=='all')for(const x of list){
      const o=old.get(rowKey(x)),f=fixed.get(rowKey(x));
      assert.equal(o.club,x.club);assert.equal(x.currency,f.currency);all.push(o,f);
    }
    const parentSet=new Set(all.filter(r=>r.parent>=0).map(r=>key(r.model,r.id,r.year,r.parent)));
    for(const [period,ys] of periods){
      const range=all.filter(r=>ys.includes(r.year));
      for(const [model,aa] of groups(range,'model')){
        for(const [league,bb] of groups(aa,'league')){
          const parts=[['all',bb]];
          if(league===V)parts.push(['farm',bb.filter(r=>r.parent>=0)],['independent',bb.filter(r=>r.parent<0)]);
          if(league===K)parts.push(['parent',bb.filter(r=>parentSet.has(key(model,r.id,r.year,r.slot)))]);
          for(const [group,b] of parts)if(b.length)comparison.push({sample,model,period,league,group,...summarise(b)});
        }
        if(sample==='matched')for(const [club,b] of groups(aa,'club')){
          byClub.push({model,period,club,name:actual.get(rowKey(b[0])).name,...summarise(b)});
        }
      }
    }
  }
  for(const [period,ys] of periods){
    const range=finance.filter(r=>ys.includes(r.year));
    for(const [club,a] of groups(range,'club')){
      let run2=0,every=0,next=0,recovered=0,stubborn=0;
      for(const b of groups(a,'id').values()){
        if(b.filter(r=>r.overdue>0).length>=2)run2++;
        if(b.length===ys.length&&b.every(r=>r.overdue>0))every++;
        for(const r of b){
          const c=actual.get(key(r.id,r.year+1,r.slot));
          if(r.overdue>0&&c&&ys.includes(c.year)){next++;if(!c.overdue)recovered++;else stubborn++;}
        }
      }
      const m=a.map(r=>fees.get(rowKey(r)));
      const b={period,club,name:a[0].name,league:a[0].league,...summarise(a),
        affected:unique(a.filter(r=>r.overdue>0).map(r=>r.id)),repeatRuns:run2,allYears:every,followed:next,
        recoveredNext:recovered,repeatedNext:stubborn,recoveryPct:pct(recovered,next),lateDays:sum(a,'lateDays'),
        longest:Math.max(...a.map(r=>r.longest)),continuous:Math.max(...a.map(r=>r.continuous)),
        tracked30:a.filter(r=>r.stillDebt30!==null).length,unpaid30:a.filter(r=>r.stillDebt30>0).length,
        tracked90:a.filter(r=>r.stillDebt90!==null).length,unpaid90:a.filter(r=>r.stillDebt90>0).length,
        cashMin:Math.min(...a.map(r=>r.cash)),cashMax:Math.max(...a.map(r=>r.cash)),
        aboveAnnualCosts:a.filter(r=>r.cash>r.expense).length,
        requests:sum(a,'requests'),receivable:sum(a,'receivable'),currentPct:pct(sum(a,r=>Math.max(0,r.paid-r.openingArrears)),sum(a,'due')),
        transferIn:sum(a,'transferIn'),transferOut:sum(a,'transferOut'),signings:sum(m,'free'),renewals:sum(m,'renewals'),
        newToOld:pct(sum(m,'newWages'),sum(m,'prior')),arrivals:sum(m,'arrivals'),departures:sum(m,'departures')};
      if(period==='1-4')risk.push(b);
      clubRisk.push(b);
    }
  }
  const transferOld=read(oldFile('post13')).filter(r=>years.includes(+r.year));
  const crossOld=read(oldFile('ice')).filter(r=>r.stage==='1'&&r.role==='all'&&years.includes(+r.year));
  const oldGames=read(oldFile('balance')).filter(r=>r.stage==='1'&&years.includes(+r.season));
  for(const year of years)for(const league of leagues){
    const cohort=new Set(matched.filter(r=>r.year===year).map(r=>r.id));
    const a=transferOld.filter(r=>cohort.has(r.id)&&+r.year===year&&r.target===league);
    const b=migration.filter(r=>cohort.has(r.id)&&r.year===year&&r.to===league);
    const oldMinutes=crossOld.filter(r=>cohort.has(r.id)&&+r.year===year&&r.league===league);
    const oldSport=oldGames.filter(r=>cohort.has(r.id)&&+r.season===year&&r.league===league);
    if(!cohort.size)continue;
    historical.push({year,league,paired:cohort.size,beforeIn:a.length,nowIn:sum(b,'deals'),beforeIce:a.filter(r=>+r.games>0).length,
      nowIce:sum(b,'played'),beforeYoungPct:pct(sum(oldMinutes,'youngMinutes'),sum(oldMinutes,'minutes')),
      beforeGpm:round(ratio(sum(oldSport,r=>Number(r.homeGoals)+Number(r.awayGoals)),sum(oldSport,'games')-sum(oldSport,'technical')),3)});
  }
  return {comparison,risk,clubRisk,byClub,historical};
}
