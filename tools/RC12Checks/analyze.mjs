import fs from 'node:fs';
import { join,resolve } from 'node:path';
import assert from 'node:assert/strict';
import { chain, rows, validSlot, slot, date, day, august, write, read, json, here, horizon } from './store.mjs';
import { csv, median, p95, coverage, sum } from './history.mjs';

const pass='пройдено',fail='не пройдено',skip='не проверялось';
const leagues=['КХЛ','ВХЛ','НХЛ'];
const distinct=a=>new Set(a).size;
const share=(n,total)=>total?n/total:null;
const group=(m,k,init=()=>[])=>{if(!m.has(k))m.set(k,init());return m.get(k);};
function season(d){const s=date(d);return +s.slice(0,4)-Number(+s.slice(5,7)<8);}
const quote=x=>"'"+x.replaceAll("'","''")+"'";
const runner=quote(join(here,'rc12.mjs'));
function example(root,p,d,conf){
  const profile=conf.pin.profile==='four'?' --profile=four':'';
  const suffix=profile+(conf.full?' --accept='+conf.pin.game:'');
  return p?'node '+runner+' replay '+quote(root)+' --point='+date(p.to)+' --until='+date(Math.max(d,p.to+1))+
    ' --out='+quote(root+'-retry-'+d)+suffix:
    'node '+runner+' start '+quote(root+'-new-'+d)+' --id='+conf.plan.id+' --mode='+conf.mode+' --until='+date(Math.min(31,d))+profile;
}

// The authoritative record is the unique game. Older technical rows can be missing,
 // doubled (0:0), or identify the wrong side. Use them only for the reason.
export function forfeit14(x) {
  const [,d,l,s,h,a,f,g,flag]=x;
  if(flag!=='1')return null;
  const known=[f,g].every(v=>/^\d+$/.test(v)) && +f!==+g;
  return [d,known?(+f<+g?h:a):'-1',s,known?'См. протокол':'Разбор · исход неоднозначен',l,h,a];
}
export function analyze(root,dir) {
  const {manifest,points,events}=chain(root);
  const {conf,kind}=manifest;
  const {plan,mode,pin}=conf;
  const {years,end}=horizon(pin);
  const four=years===4;
  const through=points.at(-1)?.to??-1;
  const errors=[],days=new Map(),funds=new Map(),last=new Map(),journal=new Set(),maturities=new Set();
  const observations=[],episodes=[],open=new Map(),medical=[],past=new Map(),games=new Map(),keys=new Set();
  const rosters=new Map(),ice=new Map(),drafts=new Map(),moves=[],changes=[],seasons=new Map(),tables=new Map();
  const offsets13=[];
  const pairIds=new Set(),goalies=[],technical=[],floor=[],injuries=new Map(),checks=[],dayKeys=new Set();
  const iceIds=new Set(),exposures=new Map(),first=new Map(),boundaries=new Map(),annualFacts=[];
  const post13=[],archive13=[],limits13=[],dates13=[];
  const lastGame=new Map(),workload=[],firstActive=new Map();
  let previous=null,head=null,paidCount=0,advances=0,nControl=0,verifiedTo=-1,matched=0,lateCount=0;
  function issue(d,why,club='',prev=previous){
    if(d<0 || !Number.isInteger(d))d=Math.max(0,verifiedTo);
    const base=prev || (d===0?points[0]:null);
    const command=d===0 && base?'node '+runner+' inspect '+quote(root)+' --point='+date(d):example(root,prev,d,conf);
    errors.push([plan.id,date(d),club,why,base?slot(base):'',command]);
  }
  function ensure(ok,why){if(!ok)throw new Error(why);}
  function cash(x,d){
    const t=+x[2],currency=x[4],scale=+x[5];
    const [opening,balance,credit,debt,accruing,accrued,paid,income,expense,borrow,principal,aid,due,wages,
      obligations,net,minimum,ticket,deals,partners,stock,merch,drawn,y,entries,contracts,inventory,prices,loans,fund=0]=x.slice(6).map(Number);
    ensure(y===season(d) && (currency==='USD'?scale===10 && t>=52:currency==='RUB' && scale===1 && t<52),'Currency/year '+t);
    ensure(t>=0 && t<84 && x.length===(pin.fund?36:35) && x.slice(5).every(n=>Number.isSafeInteger(+n)),'Cash fields '+t);
    const prev=last.get(t) || {d:-1,balance:opening,debt:0,credit:0,paid:0,accrued:0,entries:0};
    ensure(prev.d+1===d,'Duplicate or missing day '+t);
    ensure(income-expense+borrow-principal+aid+fund===net && prev.balance+net===balance &&
      prev.debt+due-wages===debt && prev.paid+wages===paid && prev.credit+borrow-principal===credit &&
      accrued===paid+accruing+debt && accrued>=prev.accrued && entries>=prev.entries,'Ledger discrepancy '+t);
    if(t===head)ensure(contracts===+conf.sponsors && inventory===+conf.stock && prices===+conf.prices,'Changed delegation');
    const f=group(funds,y+'/'+t,()=>({y,t,id:x[3],currency,scale,opening:prev.balance,openDebt:prev.debt,
      openingAccrued:prev.accrued,low:prev.balance,first:'',income:0,expense:0,borrow:0,principal:0,aid:0,due:0,
      wages:0,obligations:0,stock:0,merch:0,partners:0,days:0}));
    if(t===0 && (date(d).endsWith('07-31') || date(d).endsWith('08-01')))
      dates13.push([date(d),balance,credit,debt,accruing,aid,borrow,principal,loans,drawn]);
    f.days++;
    f.low=Math.min(f.low,minimum);
    if(!f.first && (minimum<0 || debt>0))f.first=date(d);
    if(debt>0 && !prev.debt){
      lateCount++;
      issue(d,'Просрочка зарплаты '+debt/scale+' '+currency,t);
    }
    for(const [key,value] of Object.entries({income,expense,borrow,principal,aid,due,wages,obligations,stock,merch,partners}))
      f[key]+=value;
    ensure(f.aid===drawn,'Help posted twice or shifted '+t);
    Object.assign(f,{balance,debt,credit,accrued,accruing,paid,entries,loans,ticket,deals});
    last.set(t,{balance,debt,credit,accrued,paid,entries,d});
    if(!four && t===0 && (d===august(2031) || d===august(2036)))boundaries.set(d,{d,balance,debt,credit,loans});
  }
  function roster(x,d){
    nControl++;
    observations.push(x.slice(1));
    const t=+x[2],y=season(d),issues=x[18].split('|').filter(Boolean);
    const k=t+'/'+y,prior=group(open,k,()=>new Map());
    for(const [key,r] of prior)if(!issues.includes(key)){r.closed=date(d);prior.delete(key);}
    for(const key of issues){
      const o=group(prior,key,()=>{
        const a={t,y,league:x[3],code:key,first:date(d),count:0,denial:'',preventable:'',last:''};
        episodes.push(a);
        if(['places','quota','cap','floor','registration'].includes(key))
          issue(d,key+' '+(x[19]||x[4])+' '+x[14]+'/'+x[15]+' '+x[23],t);
        return a;
      });
      o.last=date(d);o.count++;
      if(x[19])o.denial=x[19];
      if(x[20] && key==='registration')o.preventable=date(d)+' recall '+x[20];
    }
  }
  function health(x,d){
    const t=+x[2],prev=past.get(t),ir=x[3].split('|').filter(Boolean),calls=x[4].split('|').filter(Boolean);
    ensure((prev?.d??-1)===d-1,'IR series '+t);
    const returns=prev?.ir.filter(id=>!ir.includes(id))||[];
    const newCalls=calls.filter(id=>!prev?.calls.includes(id));
    const ended=prev?.calls.filter(id=>!calls.includes(id))||[];
    if(!prev || returns.length || newCalls.length || ended.length || prev.ir.length!==ir.length ||
        prev.deferred!==x[6] || prev.carry!==x[5] || +x[8] || +x[10] || x[7]!=='')
      medical.push([date(d),t,x[11],ir.length,returns.length,newCalls.length,ended.length,calls.length,
        calls.filter(q=>q.endsWith(':1')).length,x[5],x[6],x[7],x[8],x[9],x[10]]);
    past.set(t,{d,ir,calls,carry:x[5],deferred:x[6]});
  }
  function game(x,d){
    const [league,stage,h,a,gf,ga,forfeit]=x.slice(2);
    const key=[d,league,stage,h,a].join('/');
    ensure(!keys.has(key),'Duplicate match '+key);
    keys.add(key);
    const line=group(games,[season(d),league,Math.min(+stage,2)].join('/'),
      ()=>({n:0,gf:0,ga:0,technical:0,home:0,metrics:Array.from({length:10},()=>[0,0])}));
    line.n++;
    if(+forfeit){
      const record=forfeit14(x);
      assert(record,'Unexpected Forfeit flag');
      technical.push(record);
      line.technical++;
      issue(d,'Технический результат '+league+' '+h+'–'+a+(record[1]==='-1'?' · разбор':''),record[1]);
      return;
    }
    line.gf+=+gf;line.ga+=+ga;line.home+=Number(+gf>+ga);
    x.slice(9).forEach((value,i)=>{if(value!==''){line.metrics[i][0]+=+value;line.metrics[i][1]++;}});
  }
  function add(row,p){
    const x=row,d=+x[1];
    ensure(Number.isInteger(d) && d>p.from && d<=p.to,'Unexpected observation date');
    switch(x[0]){
      case 'opening':
        head=+x[3];
        ensure(d===0 && +x[2]===plan.seed && +x[5]===plan.dynamic && +x[6]===1 &&
          +x[7]===+conf.draft && +x[12]===(pin.ledger??Number(pin.finance.slice(2))) && x[9]===(pin.preliminary?
            '8bab020b209b02660f9eef7df434e9a74a1431a1b91f97c389759aebcd96c2a2':
            '8cb6c3bf599259d86b3b09e03a40045d0b72dcb91490e31eb219515e4b30df23') &&
          (pin.preliminary?!x[10] && !x[11]:x[10]===pin.inputs['Opening11.dat'] && x[11]===pin.inputs['Snapshots11.json']),
          'Opening mismatch');
        break;
      case 'offset13':
        ensure(+x[3]===d-1,'Cash value date '+x[2]);
        offsets13.push([date(d),x[2],date(+x[3]),...x.slice(4)]);
        break;
      case 'cash':cash(x,d);break;
      case 'pair':
        ensure(!pairIds.has(x[2]) && x[4]!==x[5] && +x[6]===-(+x[7]),'Unmatched pair '+x[2]);
        pairIds.add(x[2]);break;
      case 'payment': {
        ensure(!journal.has(x[3]),'Duplicate payment '+x[3]);journal.add(x[3]);
        if(x[4]!=='pay'){
          const key=x[2]+'/'+x[5]+'/'+x[6];
          ensure(!maturities.has(key),'Duplicate obligation '+key);
          maturities.add(key);
        } else paidCount++;
        break;
      }
      case 'day':
        ensure(d===advances+1 && !dayKeys.has(d) && +x[2]===season(d-1) && +x[3]>0,'Advance gap/duplicate '+d);
        advances++;dayKeys.add(d);
        group(days,+x[2]).push({d,ms:+x[3],exportMs:+x[4],boundary:+x[5],memory:+x[6],load:p.loadGroup});
        break;
      case 'archive13':archive13.push(x.slice(2));ensure(+x[5]===0,'Replay window '+x[2]);break;
      case 'post13':post13.push(x.slice(2));break;
      case 'limits13':limits13.push(x.slice(1));break;
      case 'roster':roster(x,d);break;
      case 'medical':health(x,d);break;
      case 'injury':injuries.set(season(d),(injuries.get(season(d))||0)+1);break;
      case 'game':game(x,d);break;
      case 'load':{
        const t=x[2],gap=lastGame.has(t)?d-lastGame.get(t):'';
        lastGame.set(t,d);
        workload.push([date(d),+t>=52?'НХЛ':'КХЛ',t,Math.min(+x[3],2),gap,...x.slice(4)]);
        break;
      }
      case 'technical':{
        const [,,loser,stage,reason,l,h,a]=x;
        const match=technical.find(r=>r[0]===x[1] && r[1]===loser && r[2]===stage &&
          (!l || r[4]===l && r[5]===h && r[6]===a));
        if(match && reason && loser!=='-1')match[3]=reason;
        break;
      }
      case 'ebug':goalies.push(x.slice(1));break;
      case 'active':group(rosters,d+'/'+x[3]).push({id:x[4],role:x[5],age:+x[6],rating:+x[7]});break;
      case 'season':{
        const key=x[2]+'/'+x[3];ensure(!seasons.has(key),'Duplicate season '+key);seasons.set(key,x);
        break;
      }
      case 'table':group(tables,x[2]+'/'+x[3]).push(x.slice(2));break;
      case 'finalFloor':floor.push(x.slice(2));if(+x[5] || +x[6] || +x[8])issue(d,'Проверки пола/потолка за сезон '+x[2],x[3]);break;
      case 'ice': {
        const [year,l,stage,id,age,role,gp,seconds]=x.slice(2);
        const key=[year,l,stage,id].join('/');
        ensure(!iceIds.has(key),'Duplicate season statistics '+key);iceIds.add(key);
        if(+seconds>0 && !first.has(l+'/'+id))first.set(l+'/'+id,+year);
        group(ice,[year,l,stage].join('/')).push({id,age:+age,role,seconds:+seconds,gp:+gp});
        if(l==='НХЛ' && stage==='1')exposures.set(year+'/'+id,+seconds);
        break;
      }
      case 'main':if(!firstActive.has(x[2]))firstActive.set(x[2],d);break;
      case 'draft':{
        const k=x[2]+'/'+x[3],v=group(drafts,k,()=>({id:x[4],entry:0,active:0}));
        ensure(v.id===x[4],'Changed draft pick '+k);
        if(+x[5])v.entry=+x[5];
        if(+x[6] && !v.active)v.active=season(d);
        break;
      }
      case 'move':moves.push(x.slice(2));break;
      case 'change':changes.push(x.slice(1));break;
      case 'failure':issue(d,x[2],head);break;
      case 'audit14':ensure(pin.ledger===2,'Unexpected integration observation');break;
      case 'audit17':ensure(pin.fund===1,'Unknown fund');break;
      case 'state':break;
      default:throw new Error('Unknown row '+x[0]);
    }
  }
  for(const p of points) {
    validSlot(p);
    for(const row of rows(p)) {
      try {add(row,p);}
      catch(e){issue(+row[1],e.message,['cash','payment','roster','medical'].includes(row[0])?row[2]:'');}
    }
    if(advances!==p.to || last.size!==84 || [...last.values()].some(x=>x.d!==p.to) ||
       past.size!==32 || [...past.values()].some(x=>x.d!==p.to))
      issue(p.to,'Неполный журнал контрольной точки');
    verifiedTo=p.to;previous=p;
  }
  for(const e of events)if(e.error || (e.complete && e.complete.status!==0)) {
    const d=e.error?+e.error.split(';')[0]:e.last;
    if(!errors.some(x=>x[1]===date(Math.max(0,d)) && x[3]===e.error?.split(';')[2]))
      issue(d,e.error||'Process interrupted',head,points.filter(p=>p.to<d).at(-1)??null);
  }
  const interrupted=events.filter(e=>!e.complete || e.unsealed).length;
  const finance=[];
  for(const f of funds.values()){
    const close=august(f.y+1)<=through && f.days===august(f.y+1)-august(f.y);
    const flow=f.income-f.expense;
    const adjusted=flow-f.principal+f.wages-f.due;
    const norm=n=>n/f.scale;
    finance.push([f.y,f.t,f.id,f.currency,f.scale,close?'full':'partial',f.days,
      ...[f.opening,f.balance,f.credit,f.debt,f.accruing,f.credit+f.debt-f.balance,f.income,f.expense,f.borrow,
        f.principal,f.aid,f.accrued-f.openingAccrued,f.due,f.wages,f.obligations,f.obligations+f.due,flow,adjusted,
        f.low,f.ticket,f.partners,f.stock,f.merch].map(norm),f.first,f.deals,f.loans]);
  }
  const timings=[];
  for(const [y,list] of days){
    const sample=list.map(x=>x.ms),q=coverage(y,list.map(x=>x.d));
    const loads=[...new Set(list.map(x=>x.load))];
    const io=points.filter(p=>p.to>august(y) && p.to<=august(y+1));
    timings.push([y,q.complete?'full':'partial',list.length,q.missing,q.duplicates,loads.join('|'),
      sum(sample)/1000,median(sample),p95(sample),list.find(x=>x.boundary)?.ms,sum(list.map(x=>x.exportMs)),
      io.length,sum(io.map(p=>p.writeMs)),sum(io.map(p=>p.readMs)),sum(io.map(p=>p.checkMs)),
      sum(io.map(p=>p.bytes)),Math.max(...io.map(p=>p.peak)),Math.max(...list.map(x=>x.memory)),injuries.get(y)||0]);
    if(q.complete)for(const l of leagues) {
      const key=y+'/'+l,s=seasons.get(key),table=tables.get(key)||[];
      const regular=games.get(key+'/1')?.n||0,cup=games.get(key+'/2')?.n||0;
      const valid=s && +s[5]===1 && +s[4]===regular && +s[8]===y-2025 && +s[7]===table.length &&
        table.length===distinct(table.map(x=>x[3])) && sum(table.map(x=>+x[4]))===regular*2 &&
        cup>0 && +s[6]>=0 && table.some(x=>x[3]===s[6]) &&
        (ice.get(key+'/1')?.length||0)>0 && (ice.get(key+'/2')?.length||0)>0;
      if(!valid)issue(august(y+1),'Сезон, таблица или архив '+key,'',points.filter(p=>p.to<august(y+1)).at(-1));
      else matched++;
      annualFacts.push([y,l,s?.[4],regular,cup,table.length,s?.[6],s?.[8],valid?pass:fail]);
    }
  }
  const development=[],minutes=[],balance=[],cohorts=[],international=[];
  for(const [key,a] of rosters) {
    const [d,l]=key.split('/');
    for(const role of ['all',...new Set(a.map(x=>x.role))]){
      const group=role==='all'?a:a.filter(x=>x.role===role),young=group.filter(x=>x.age<=22).length;
      development.push([date(+d),l,role,group.length,median(group.map(x=>x.age)),sum(group.map(x=>x.age))/group.length,
        young,share(young,group.length),group.filter(x=>x.rating>=86).length,group.filter(x=>x.rating>=90).length]);
    }
  }
  for(const [key,a] of ice) {
    const [y,l,stage]=key.split('/');
    for(const role of ['all',...new Set(a.map(x=>x.role))]){
      const list=role==='all'?a:a.filter(x=>x.role===role);
      const total=sum(list.map(x=>x.seconds));
      const young=sum(list.filter(x=>x.age>0 && x.age<=22).map(x=>x.seconds));
      const missing=sum(list.filter(x=>x.age===0).map(x=>x.seconds));
      minutes.push([y,l,stage,role,list.length,total/60,young/60,share(young,total),missing/60,
        list.filter(x=>x.seconds>0 && first.get(l+'/'+x.id)===+y).length]);
    }
  }
  for(const [key,g] of games) {
    const n=g.n-g.technical;
    balance.push([...key.split('/'),g.n,g.technical,g.gf,g.ga,share(g.gf+g.ga,n),share(g.home,n),
      ...g.metrics.flatMap(([v,count])=>[count?v:'',count])]);
  }
  const draftYears=new Map();
  for(const [key,x] of drafts){
    const y=+key.split('/')[0],firstPlayed=first.get('НХЛ/'+x.id);
    group(draftYears,y).push({...x,active:x.active || firstActive.has(x.id),played:firstPlayed>=y});
  }
  for(const [y,a] of draftYears)cohorts.push([y,a.length,distinct(a.map(x=>x.id)),a.filter(x=>x.entry>0).length,
    a.filter(x=>x.entry && x.active).length,a.filter(x=>x.entry && x.played).length,Math.max(0,season(through)-y)]);
  const transfers=new Map();
  for(const [at,id,l] of moves){
    const y=season(+at)+1;
    const complete=through>=august(y+1) && annualFacts.some(r=>r[0]===y && r[1]==='НХЛ' && r.at(-1)===pass);
    group(transfers,l+'/'+y).push(complete?exposures.get(y+'/'+id)||0:null);
  }
  for(const [key,a] of transfers)international.push([...key.split('/'),a.length,a.filter(n=>n!==null).length,
    a.filter(n=>n>0).length,a.filter(n=>n>=18000).length,sum(a.filter(n=>n!==null))/60]);
  const check=(name,value,note='')=>checks.push([name,value===null?skip:value?pass:fail,note]);
  const provisional=pin.preliminary || pin.preview || !conf.full || mode!=='delegated' || kind!=='original';
  if(!four){
    const landmark=boundaries.get(august(2031));
    const ska=landmark && plan.id==='K1' && !provisional;
    const f5=[...funds.values()].filter(f=>f.t===0 && f.y<=2030);
    const loans=sum(f5.map(x=>x.borrow)),aid=sum(f5.map(x=>x.aid));
    const goals=ska && f5.length===5 && f5.every(f=>f.days===august(f.y+1)-august(f.y)) &&
      landmark.balance>=0 && landmark.debt===0 && !loans && !landmark.loans &&
      !landmark.credit && f5.at(-1).debt===0 && f5.at(-1).balance>=0;
    const noMask=goals && f5.at(-1).balance>=aid && landmark.balance>=aid+dates13.find(x=>x[0]==='2031-08-01')[5];
    check('СКА на 01.08.2031, без новых займов',ska?goals:null,landmark?
      'Касса '+landmark.balance+', просрочка '+landmark.debt+', займы '+loans+', помощь '+aid+' ₽':'До пятилетней границы');
    if(ska)check('СКА без финансовой помощи',noMask,'Остаток на обеих границах за вычетом помощи');
    if(ska && !goals)issue(august(2031),'СКА, долг или дефицит на пятом году',0,points.filter(p=>p.to<august(2031)).at(-1));
  }
  check('Проверенные точки и дни',points.length?advances===through && !errors.some(r=>/Duplicate|gap|Opening|Changed|Unknown|Unexpected|Неполный|Process|Exception/.test(r[3])):null,
    'Ходов '+advances+', точек '+points.length+', незавершённых сегментов '+interrupted);
  check('Касса и начисления на измеренных датах',last.size?last.size===84 && !errors.some(r=>/Cash|Ledger|Currency|Help|obligation|payment|pair|day|Неполный/.test(r[3])):null,
    'Клубов '+last.size+', парных переводов '+pairIds.size+', погашений ведомости '+paidCount);
  check('Зарплатный срок',lateCount?false:paidCount?!errors.some(r=>/Ledger|obligation|payment|Неполный/.test(r[3])):null,
    'Новых эпизодов просрочки '+lateCount);
  check('Потолок и лимиты на контрольных датах',nControl?!episodes.some(o=>['cap','floor','places','quota'].includes(o.code)) &&
    !errors.some(r=>r[3].includes('пола/потолка')):null);
  const unresolved=episodes.filter(r=>r.code==='registration' && !r.preventable).length;
  const preventable=episodes.filter(r=>r.preventable && r.t!==head).length;
  check('Предотвратимые отказы ИИ',preventable?false:unresolved || through<august(2027)?null:true,
    'Подтверждён вызов для '+preventable+', требуют разбора '+unresolved);
  check('Проведённые официальные матчи',[...games.keys()].some(k=>!k.endsWith('/0'))?
    !technical.length && !errors.some(x=>/Duplicate match|Технический результат/.test(x[3])):null);
  check('Полный сезон и архив',errors.some(r=>r[3].includes('Duplicate season'))?false:annualFacts.length?matched===annualFacts.length:null);
  const completedYears=Array.from({length:years},(_,i)=>2026+i).filter(y=>
    annualFacts.filter(r=>r[0]===y && r.at(-1)===pass).length===leagues.length);
  const atEnd=through===end && advances===end && points.at(-1)?.status==='annual' &&
    events.at(-1)?.complete?.status===0 && !events.at(-1)?.unsealed;
  check(four?'Четыре сезона G4.3':'Десять сезонов G4.3',provisional || through<end?null:
    atEnd && completedYears.length===years && errors.length===0);
  check('Сравнительное ускорение',null,'Нужен повтор на том же ПК, при тех же данных и нагрузке');
  const summary={career:plan.id,kind,mode,game:pin.game,checks:pin.checks,preview:pin.preview,
    version:pin.version,provisional,through:through>=0?date(through):null,days:advances,
    segments:events.length,incomplete:interrupted,points:points.length,pairs:pairIds.size,
    payments:journal.size,clubs:last.size,matches:keys.size,technical:technical.length,controls:nControl,
    observations:episodes.reduce((n,r)=>n+r.count,0),incidents:episodes.length,issues:errors.length,
    seasonsConfirmed:matched,careerSeasons:completedYears.length,atEnd,checksByArea:checks,development:development.filter(x=>x[2]==='all')};
  if(four) {
    summary.economy=finance.filter(r=>r[0]>=2026 && r[0]<2030 && r[5]==='full')
      .map(r=>[r[0]-2025,r[1],r[2],r[3],r[8],r[9],r[10],r[13],r[14],r[15],r[17],r[19],r[20],r[24]]);
    summary.youngMinutes=minutes.filter(r=>r[3]==='all' && +r[2]===1 && completedYears.includes(+r[0]))
      .map(r=>[+r[0]-2025,r[1],r[5],r[6],r[7],r[8]]);
  }
  fs.mkdirSync(dir);
  const out=(name,head,vals)=>csv(dir,name,head,vals);
  const financial='year slot club currency scale coverage days opening cash principalDebt overdue accruedNotDue netDebt income expenses borrowed repaid aid accrual due paid otherDue contractualDue operating adjusted minCash ticket partners stock merch firstGap deals loanCount';
  out('limits13','day slot regime grossLow grossHigh projected relief carry emergency kept buyout overage legacyExcess annualCash filed',limits13);
  out('archive13','year full compact misplaced',archive13);
  out('post13','year dealDay source target seller buyer observedDays games regularSeconds playoffSeconds missingVhlSheets',post13);
  out('offset13','observed slot valueDate netInternal posting fiscalYear',offsets13);
  out('ska13','date cash credit overdue accruedNotDue aidToday borrowedToday principalToday loanCount yearAid',dates13);
  out('finance',financial,finance);
  out('watch',financial,finance.filter(x=>['NWPG','K00','V96','V99'].includes(x[2])));
  out('timing','season coverage days missing duplicate load advance_s median_ms p95_ms boundary_ms observer_ms saves write_ms read_ms verify_ms bytes peakRSS managedBytes injuries',timings);
  out('segments','segment from target last interval load status unsealed started finished error',
    events.map(e=>[e.name,e.run?.from,e.run?.until,e.last,e.run?.interval,e.run?.loadGroup,
      e.complete?.copied?'copy':e.complete?.status??'interrupted',e.unsealed,e.run?.started,e.complete?.finished,e.error]));
  out('points','segment day status bytes write_ms read_ms verify_ms rss peakRSS wall_ms_since_process_start initialRead_ms sha256',
    points.map(p=>[p.name,p.to,p.status,p.bytes,p.writeMs,p.readMs,p.checkMs,p.rss,p.peak,p.wall,p.load,p.sha]));
  out('issues','career date slot reason checkpoint reproduce',errors);
  out('controls','day slot league regime active registered places max goalies defenders forwards imports foreignGoalies cap ceiling floor minimum observations reason legalRecall outside injured unit',observations);
  out('incidents','slot year league code first last observations nextClear registration legalRecall',
    episodes.map(o=>[o.t,o.y,o.league,o.code,o.first,o.last,o.count,o.closed,o.denial,o.preventable]));
  out('health','date slot cbaYear ir leftIR calls returned activeCalls exceptionCalls carryUSD deferredUSDDays nextUSD ebugUsed appearances short',medical);
  out('goalies','day slot benchOnly onIce goalieSeconds',goalies);
  out('technical','day slot stage reason league home away',technical);
  out('annualFloor','year slot closed lowDays capDays finalBase levy',floor);
  out('active','date league role count medianAge meanAge young youngShare rated86 rated90',development);
  out('ice','year league stage role players minutes youngMinutes youngShare unknownAgeMinutes firstObserved',minutes);
  out('draft','year picks distinctPlayers entry signedAndActive signedAndPlayed observationYears',cohorts);
  out('transfers','from fullYear moves observed played minutes300 totalMinutes',international);
  out('changes','day slot from to',changes);
  out('seasons','year league planned regular playoffs teams champion archiveCount result',annualFacts);
  out('tables','year league rank slot played wins goals against points',[...tables.values()].flat());
  out('balance','season league stage games technical homeGoals awayGoals goalsPerGame homeWinShare shootouts nSO shots nShots saves nSaves xG nxG penalties nP powerGoals nPP possessionSeconds nControl ebugSeconds nEmergency passAttempts nPass completedPasses nCompleted',balance);
  out('workload','date league slot stage daysSinceGame iceSeconds skaters matchedSkaters sumFatigue sumRhythm peakForm goals against shots saves xG',workload);
  out('status','test result detail',checks);
  write(join(dir,'summary.json'),summary);
  const label=provisional?'Короткая проверка или сравнение. В итоговую выборку не входит.':'Основная серия. Статус задан отдельно по каждому критерию.';
  const lines=['# G4.3 · '+plan.id+' · '+mode,'',label,'',
    'Игра '+pin.version+' · '+pin.game,'','Стенд '+pin.checks+(pin.preview?' (дерево разработки)':''),'',
    'Последняя проверенная дата '+(summary.through||'отсутствует')+'. Ходов '+advances+', контрольных точек '+points.length+'.','',
    '| Проверка | Статус | Подробности |','|---|---|---|',...checks.map(r=>'| '+r.join(' | ')+' |'),'',
    'Наблюдений по составам с замечаниями '+summary.observations+', отдельных эпизодов '+episodes.length+
      '. Недостаток глубины и технический результат учитываются отдельно.','',
    'Ошибки и команды повторения собраны в [issues.csv](issues.csv). Четыре контрольных клуба приведены в [watch.csv](watch.csv).',
    '',...errors.slice(0,10).map(e=>'- '+e[1]+' · '+e[2]+' · '+e[3])];
  fs.writeFileSync(join(dir,'report.md'),lines.join('\n')+'\n',{flag:'wx'});
  return summary;
}
