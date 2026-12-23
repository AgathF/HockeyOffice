import assert from 'node:assert/strict';
import {V,N,K,season,key,sum,get,index,ratio,pct,round,date,leagues,groups,mean,unique} from './lib.mjs';
function quartile(a,f,q){
  const v=a.map(x=>+x[f]).sort((a,b)=>a-b);
  return v.length?v[Math.ceil(v.length*q)-1]:null;
}
export function market(id,clubs){
  const census=new Map(),deals=[],contracts=new Map(),free=[],movements=[],picks=new Map(),signed=new Set(),ice=new Map();
  const read=(x,d,y)=>{
    if(x[0]==='active')get(census,key(y,x[3])).push({year:y,league:x[3],slot:+x[2],player:x[4],age:+x[6],rating:+x[7]});
    else if(x[0]==='audit14'&&x[2]==='contract')
      contracts.set(key(y,x[4]),{slot:+x[3],wage:+x[5]*(+x[3]>=52?100000:1000000),end:+x[6],extension:+x[7]});
    else if(x[0]==='audit14'&&x[2]==='free')
      free.push({id,date:date(d),pool:+x[3]?'НХЛ':'Внутренний',available:+x[4],u22:+x[5],rated80:+x[6],goalies:+x[7]});
    else if(x[0]==='audit14'&&x[2]==='deal'){
      const year=y-1,seller=+x[6],buyer=+x[7];
      assert.equal(season(+x[3]),year);
      deals.push({id,year,kind:x[5],seller,buyer,fee:+x[8],currency:x[9],
        previous:+x[10],wage:+x[11],end:+x[12],from:clubs.get(key(year,seller))?.league??x[13],
        to:clubs.get(key(year,buyer))?.league??x[14],actor:x[15]});
    }else if(x[0]==='post13'){
      movements.push({id,year:+x[2],from:x[4],to:x[5],days:+x[8],games:+x[9],regular:+x[10],playoff:+x[11],gaps:+x[12]});
    }else if(x[0]==='draft')picks.set(key(x[2],x[3]),{year:+x[2],player:x[4],entry:+x[5]});
    else if(x[0]==='main')signed.add(x[2]);
    else if(x[0]==='ice'&&+x[9]>0){
      const k=key(x[3],x[5]);if(!ice.has(k))ice.set(k,+x[2]);
    }
  };
  function finish(complete,end){
    const people=[],migration=[],trades=[],marketClub=[],draft=[];
    for(const a of census.values()){
      const {year,league}=a[0];
      const next=new Map((census.get(key(year+1,league))??[]).map(r=>[r.player,r]));
      const branch=p=>next.has(p.player)?next.get(p.player).rating-p.rating:null;
      const young=a.filter(p=>p.age>0&&p.age<=22);
      const stayed=young.filter(p=>next.has(p.player));
      const wage=a.map(p=>contracts.get(key(year,p.player))).filter(Boolean);
      assert.equal(a.length,wage.length);
      people.push({id,date:year+'-08-01',league,count:a.length,age:round(mean(a,'age'),3),old35:a.filter(p=>p.age>=35).length,
        young:young.length,youngPct:pct(young.length,a.length),u22SameLeague:next.size?stayed.length:null,
        u22Change:round(mean(stayed,branch),3),u22Improved:next.size?stayed.filter(p=>branch(p)>0).length:null,
        rated86:a.filter(p=>p.rating>=86).length,currency:league===N?'USD':'RUB',wageMedian:quartile(wage,'wage',.5),
        wageP90:quartile(wage,'wage',.9),wageMean:round(mean(wage,'wage'),2),expire:wage.filter(p=>p.end===year+1).length,
        renewed:wage.filter(p=>p.extension>0).length});
    }
    for(const [year,a] of groups([...picks.values()],'year')){
      draft.push({id,year,picks:a.length,distinct:unique(a.map(x=>x.player)),signed:a.filter(x=>x.entry>0).length,
        roster:a.filter(x=>x.entry&&signed.has(x.player)).length,
        played:a.filter(x=>x.entry&&ice.get(key(N,x.player))>=year).length,observed:Math.max(0,season(end)-year)});
    }
    for(const a of groups(movements,r=>key(r.year,r.from,r.to)).values()){
      const {year,from,to}=a[0];
      migration.push({id,year,from,to,deals:a.length,window:a.filter(p=>p.days>0).length,
        played:a.filter(p=>p.games>0).length,minutes300:a.filter(p=>p.regular+p.playoff>=18000).length,
        regularMinutes:round(sum(a,'regular')/60,2),cupMinutes:round(sum(a,'playoff')/60,2),
        incomplete:a.filter(p=>p.gaps>0).length});
    }
    for(const a of groups(deals,r=>key(r.year,r.kind,r.from,r.to)).values()){
      const {year,kind,from,to}=a[0];
      const renewing=a.filter(r=>r.kind==='продление'&&r.previous>0&&r.wage>0);
      trades.push({id,year,kind,from,to,count:a.length,positiveFee:a.filter(r=>r.fee>0).length,
        ai:a.filter(r=>r.actor==='ИИ').length,renewals:renewing.length,
        wagePct:pct(sum(renewing,'wage'),sum(renewing,'previous'))});
    }
    for(const year of complete){
      const a=deals.filter(r=>r.year===year);
      for(let t=0;t<84;t++){
        const c=clubs.get(key(year,t)),buy=a.filter(r=>r.buyer===t),sell=a.filter(r=>r.seller===t);
        const renew=buy.filter(r=>r.kind==='продление'&&r.previous>0&&r.wage>0);
        const unit=t>=52?100000:1000000;
        marketClub.push({id,year,league:c.league,slot:t,name:c.name,
          arrivals:buy.filter(p=>p.kind==='переход').length,departures:sell.filter(p=>p.kind==='переход').length,
          swaps:a.filter(p=>(p.buyer===t||p.seller===t)&&p.kind.toLowerCase().includes('обмен')).length,
          free:buy.filter(p=>p.kind==='свободный агент').length,renewals:renew.length,raised:renew.filter(p=>p.wage>p.previous).length,
          prior:sum(renew,'previous')*unit,newWages:sum(renew,'wage')*unit,currency:t>=52?'USD':'RUB',
          retainedPct:pct(sum(renew,'wage'),sum(renew,'previous')),rookies:buy.filter(p=>p.kind==='новичок').length,
          junior:buy.filter(p=>['выпуск школы','выпуск МХЛ','Первый контракт НХЛ'].includes(p.kind)).length,
          bridges:buy.filter(p=>p.kind==='Короткий договор НХЛ').length,
          activate:buy.filter(p=>p.kind==='Продление').length,
          expired:sell.filter(p=>['истечение','Истечение договора НХЛ'].includes(p.kind)).length,
          waived:buy.filter(p=>p.kind==='отказы').length});
      }
    }
    return {people,free,migration,trades,marketClub,draft};
  }
  return {read,finish};
}
