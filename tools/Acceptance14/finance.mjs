import assert from 'node:assert/strict';
import {K,V,N,season,august,key,sum,days,groups,get,unique,index,ratio,pct,round,date,years,rowKey} from './lib.mjs';
function start(year,slot){
  return {year,slot,days:0,fundNet:0,income:0,expense:0,aid:0,due:0,paid:0,accrual:0,borrowed:0,repaid:0,otherDue:0,
    negativeDays:0,lateDays:0,lateEpisodes:0,cured:0,peak:0,longest:0,continuous:0,firstLate:'',minCash:Infinity,
    clearDay:null,stillDebt30:null,stillDebt90:null,observedNext:0,aidGranted:0,
    owner:0,region:0,leagueIncome:0,partners:0,farmIn:0,farmOut:0,farmAidIn:0,farmAidOut:0,
    ownerAid:0,aidPayments:0,requests:0,pendingDays:0,requestPeak:0,farmDue:0,receivable:0,
    transferIn:0,transferOut:0,waiversIn:0,waiversOut:0,otherIn:0,otherOut:0,lateFarmPeak:0,
    farmParts:0,totalFarm:0,retail:0,stock:0,priorPostings:0};
}
export function accounts(id,clubs){
  const yearsMap=new Map(),last=new Map(),pairs=new Map(),cashIds=new Set(),paidBySlot=new Map();
  const deals=new Map(),obligations=new Map(),entryIds=new Set(),asks=new Set(),bank=new Map();
  const stats={cash:0,postings:0,paired:0,late:0,partial:0,requests:0,transfers:0,early:0,aid:0,feeIssues:0};
  const getYear=(y,t)=>get(yearsMap,key(y,t),()=>start(y,t));
  const read=(x,d,year)=>{
    if(x[0]==='cash'){
      const t=+x[2],r=getYear(year,t),scale=+x[5];
      const [reserve,cash,principal,overdue,accruing,accrued,paid,income,expense,borrow,repay,aid,due,wages,
        bills,net,minimum,ticket,contracts,partners,stock,retail,drawn,Y,entries]=x.slice(6).map(Number);
      const old=last.get(t)??{d:-1,cash:reserve,principal:0,overdue:0,accrued:0,paid:0,entries:0};
      assert.equal(Y,year);assert.equal(d,old.d+1);assert.equal(scale,t>=52?10:1);
      assert.equal(cash-old.cash,net);const fundNet=Number(x[35]??0);
      assert.equal(net,income-expense+borrow-repay+aid+fundNet);r.fundNet+=fundNet;
      assert.equal(overdue,old.overdue+due-wages);assert.equal(principal,old.principal+borrow-repay);
      assert.equal(accrued,paid+accruing+overdue);assert.equal(paid,old.paid+wages);
      if(!r.days)Object.assign(r,{id,club:x[3],currency:x[4],scale,opening:old.cash,openingArrears:old.overdue,streak:0});
      r.days++;stats.cash++;stats.postings+=entries-old.entries;
      r.income+=income;r.expense+=expense;r.borrowed+=borrow;r.repaid+=repay;r.aid+=aid;
      r.due+=due;r.paid+=wages;r.otherDue+=bills;r.accrual+=accrued-old.accrued;
      r.partners+=partners;r.retail+=retail;r.stock+=stock;
      r.minCash=Math.min(r.minCash,minimum);r.negativeDays+=Number(cash<0);
      // Payment is FIFO in PayWages65. Track the vintage of each July balance
      // separately, even if a newer salary has fallen due before it is retired.
      for(let y=2026;y<year;y++){
        const q=yearsMap.get(key(y,t));
        if(!q?.overdue)continue;
        const days=d-august(y+1)+1,left=Math.max(0,q.overdue-(paid-q.cumulative));
        q.observedNext=days;
        if(!left && q.clearDay===null)q.clearDay=days;
        if(days===30)q.stillDebt30=left;
        if(days===90)q.stillDebt90=left;
      }
      const continuous=overdue>0?(old.continuous??0)+1:0;
      r.continuous=Math.max(r.continuous,continuous);
      if(overdue>0){
        r.lateDays++;r.peak=Math.max(r.peak,overdue);r.longest=Math.max(r.longest,++r.streak);
        if(!old.overdue)r.lateEpisodes++;
        if(!r.firstLate)r.firstLate=date(d);
      }else{r.streak=0;if(old.overdue)r.cured++;}
      assert.equal(r.aid,drawn,'Cumulative aid '+id+'/'+t+'/'+d);
      Object.assign(r,{cash,principal,overdue,accruing,cumulative:paid});
      last.set(t,{d,cash,principal,overdue,accrued,paid,entries,continuous});
    }else if(x[0]==='payment'){
      const t=+x[2],k=key(t,x[5],x[6]);
      if(x[4]==='charge'){assert(!obligations.has(k));obligations.set(k,+x[8]);}
      if(x[4]==='pay'){
        assert(obligations.has(k) && obligations.get(k)>=+x[9] && +x[9]>0,'Repeated salary or missing obligation');
        obligations.set(k,obligations.get(k)-x[9]);
        paidBySlot.set(t,(paidBySlot.get(t)??0)+Number(x[9]));
      }
    }else if(x[0]==='pair'){
      assert(!cashIds.has(x[2]) && x[4]!==x[5] && +x[6]===-x[7] && +x[6]<0);cashIds.add(x[2]);stats.paired++;
    }else if(x[0]==='audit14'&&['prior','entry','book','transfer','bill'].includes(x[2])){
      const t=+x[3], r=getYear(year,t);
      if(x[2]==='prior'){
        stats.early++;r.priorPostings++;
        if(season(+x[4])!==year){
          const q=getYear(year-1,t);
          q.outgoingOffset=(q.outgoingOffset??0)+(+x[6]-x[7]+Number(x[8])+Number(x[9]));
          r.incomingOffset=(r.incomingOffset??0)+(+x[6]-x[7]+Number(x[8])+Number(x[9]));
        }
      }else if(x[2]==='entry'){
        assert(!entryIds.has(x[5]));entryIds.add(x[5]);
        const source=x[6],other=+x[7],aid=+x[8],founder=+x[10];
        r.region+=+x[11];r.leagueIncome+=+x[9];
        if(aid){r.aidPayments++;stats.aid++;}
        if(source==='farm')assert.equal(aid,0);
        else if(source==='farmAid')assert.equal(founder,aid);
        else {r.owner+=founder-aid;r.ownerAid+=aid;}
        if(other){
          const k=source.startsWith('Тариф за отказы')?'waivers':
            /^(Переход |Освобождение ·|Права НХЛ ·)/.test(source)?'transfer':'other';
          r[k+(other>0?'In':'Out')]+=Math.abs(other);
          if(k!=='other'){
            const l=get(deals,key(x[4],source));
            l.push([d,t,other]);
          }
        }
      }else if(x[2]==='book'){
        Object.assign(r,{receivable:+x[8],farmDue:+x[9],farmReserved:+x[10],aidLimit:+x[11],lossYears:+x[12],trust:+x[13]});
        r.lateFarmPeak=Math.max(r.lateFarmPeak,r.farmDue);
        if(+x[5]>=0){
          const k=key(t,x[5]);
          if(!asks.has(k)){r.requests++;stats.requests++;asks.add(k);}
        }
        if(+x[6]>0){r.pendingDays++;r.requestPeak=Math.max(r.requestPeak,+x[6]);}
      }else if(x[2]==='transfer'){
        const [,, ,from,to,source,contract,due,at,deb,credit,neg,pos]=x;
        assert(!bank.has(deb)&&!bank.has(credit)&&+neg===-pos&&+pos>0&&+at>=+due&&+from!==+to);
        bank.set(deb,neg);bank.set(credit,pos);
        const b=getYear(year,+to);
        if(source==='farm'){r.farmOut+=+pos;b.farmIn+=+pos;r.farmParts++;if(+at>+due)stats.late++;}
        else{assert.equal(source,'farmAid');r.farmAidOut+=+pos;b.farmAidIn+=+pos;b.aidGranted++;}
        const a=get(pairs,key(contract,due),()=>({id,source,from:+from,to:+to,year:season(+due),due:date(+due),expected:null,paid:0,parts:0,late:0,last:''}));
        assert.equal(a.from,+from);assert.equal(a.to,+to);
        a.parts++;a.paid+=+pos;a.late+=Number(+at>+due);a.last=date(+at);
      }else if(x[2]==='bill'){
        const [,,,slot,peer,source,contract,due,value,paid,left,y]=x;
        const k=key(contract,due);
        assert.equal(+value-paid,+left);
        const a=get(pairs,k,()=>({id,source,from:+value>0?+peer:t,to:+value>0?t:+peer,year:+y,due:date(+due),expected:null,paid:0,parts:0,late:0,last:''}));
        if(a.expected===null)a.expected=Math.abs(value);
        assert.equal(a.expected,Math.abs(value));
        assert.equal(a.from,+value>0?+peer:t);assert.equal(a.to,+value>0?t:+peer);
        if(d>0 && d+1===august(year+1)) {
          a.julyPaid=Math.abs(paid);a.recorded=year;
          a.july=Math.abs(left);
        }
      }
    }
  };
  function finish(complete,end){
    const money=('fundNet opening openingArrears income expense aid due paid accrual borrowed repaid otherDue peak minCash owner region leagueIncome partners farmIn farmOut farmAidIn farmAidOut ownerAid requestPeak farmDue receivable transferIn transferOut waiversIn waiversOut otherIn otherOut lateFarmPeak retail stock cash principal overdue accruing farmReserved aidLimit incomingOffset outgoingOffset').split(' ');
    const result=[],partial=[];
    for(const r of yearsMap.values()){
      if(!r.days||r.year>=2030||r.days===1&&!complete.includes(r.year))continue;
      const full=complete.includes(r.year);
      if(full)assert.equal(r.days,days(r.year));
      else assert.equal(r.days,end-august(r.year)+1);
      const c=clubs.get(key(r.year,r.slot));assert(c);
      assert.equal(r.cash,r.opening+r.income-r.expense+r.borrowed-r.repaid+r.aid+r.fundNet);
      assert.equal(r.overdue,r.openingArrears+r.due-r.paid);
      assert.equal(r.aid,r.farmAidIn+r.ownerAid);
      const {scale,streak,totalFarm,cumulative,...data}=r;
      for(const field of money)data[field]=(r[field]??0)/scale;
      for(const field of ['stillDebt30','stillDebt90'])if(r[field]!==null)data[field]/=scale;
      const {year,slot,club,currency}=r;
      (full?result:partial).push({id,year,league:c.league,slot,club,name:c.name,currency,parent:c.parent,through:full?(year+1)+'-07-31':date(end),plan:c.plan/scale,farmPlan:c.farmPlan/scale,
        ...data,paidDuePct:pct(r.paid,r.due),paidTotalPct:pct(r.paid,r.due+r.openingArrears),
        currentPct:pct(Math.max(0,r.paid-r.openingArrears),r.due),noPay:Number(r.due>0&&!r.paid),
        netDebt:(r.principal+r.overdue+r.farmDue-r.cash)/scale,flow:(r.income-r.expense)/scale,
        cashToCosts:round(ratio(r.cash,r.expense)),adjusted:(r.income-r.expense-r.repaid+r.paid-r.due)/scale});
    }
    for(const y of complete){
      const a=result.filter(r=>r.year===y);
      assert.equal(a.length,84);
      for(const [x,z] of [['farmIn','farmOut'],['farmAidIn','farmAidOut'],['receivable','farmDue']])assert.equal(sum(a,x),sum(a,z));
    }
    for(const [t,b] of last)assert.equal(paidBySlot.get(t)??0,b.paid);
    assert.equal(sum([...obligations.values()],n=>n),sum([...last.values()],'overdue'));
    const feeIssues=[];
    for(const entries of deals.values()){
      // Ledger units are 10 per dollar, 1 per rouble. Cross-border fees clear at 100 RUB/USD.
      const balance=sum(entries,([d,t,cash])=>cash*(t>=52?10:1));
      if(balance||entries.length%2)feeIssues.push({id,day:entries[0][0],slot:entries[0][1],legs:entries.length,balance});
      else stats.transfers+=entries.length/2;
    }
    stats.feeIssues=feeIssues.length;
    const farms=[];
    for(const a of pairs.values()){
      if(a.expected!==null)assert(a.paid<=a.expected,'Overpaid farm');
      if(a.julyPaid!==undefined&&a.last<=(a.recorded+1)+'-07-31')assert.equal(a.julyPaid,a.paid,'Accumulated farm receipts');
      if(!complete.includes(a.year))continue;
      if(a.parts>1)stats.partial++;
      farms.push({...a,fromName:clubs.get(key(a.year,a.from)).name,toName:clubs.get(key(a.year,a.to)).name,
        outstanding:a.expected!==null?a.expected-a.paid:null});
    }
    assert.equal(stats.cash,(end+1)*84);
    return {finance:result,partialFinance:partial,farms,stats,feeIssues};
  }
  return {read,finish};
}
