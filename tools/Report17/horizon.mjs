// Read the sealed facts alongside (not via) the office history.
// No simulation, derived plan recomputation, mailbox, staff or personal details in public results.
import {join,resolve} from 'node:path';
import fs from 'node:fs';
import assert from 'node:assert/strict';
import {csv,groups,key,get,index,rowKey,sum,unique,round,mean,date,season,august,K,V,N} from '../Acceptance14/lib.mjs';
import {chain,json,rows,validSlot,digest,schedule,day} from '../RC12Checks/store.mjs';
const [base,collected,where,...ids]=process.argv.slice(2);
const work=resolve(base),out=resolve(where),pin=json(join(work,'checked.json'));
fs.mkdirSync(out,{recursive:true});
const all=schedule('four').plans.map(x=>x.id);
const sample=ids.length?ids:all;
assert.equal(new Set(sample).size,sample.length);
assert.equal(pin.game,'45e05a32dc9dbfa062c17fbe6587dbbf67cabfb0');
assert.equal(pin.exe,'fdaead85c99be6dccf7a1f067033851626270d9c43d89be0211dc2a12ac55b30');
assert.equal(pin.checks,'bdae237a26868836f1df02e16a644a25a7ac85b3');
assert.equal(pin.readyHash.toLowerCase(),digest(pin.ready));
const counts=(a,k)=>a.filter(k).length, bucket=(a,ks)=>Object.fromEntries(ks.map(k=>[k,sum(a,k)]));
const focus=[6,8,11,13,16,17,12];
const data=new Map(),add=(k,r)=>get(data,k).push(r);
const allMarket=[],clubSets=new Map();
const generated=id=>/^(academy|junior|rook84|rookie|gen|draft|relief|ebug88)-/.test(id);
const roleTypes=new Set(['переход','обмен','свободный агент','Обмен НХЛ']);
const auditReview=new Set(['обсуждение','спад','срок проверки']);
const actionSet=new Set(['продление','выпуск МХЛ','вызов','отзыв','предложение','проект','назначение','окончание договора',
  'экономия','усиление','развитие','замена','отдан игрок','спонсор']);
function seasonFacts(a){
  const {id,dynamic,slot:controlled,days:end}=a.career;
  assert.equal(a.source.checks,pin.checks);assert.equal(a.source.game,pin.game);
  const {manifest,points}=chain(join(work,'careers',id),end);
  assert.equal(points.at(-1).link,a.source.last);assert.equal(manifest.conf.plan.seed,a.career.seed);
  const activity=new Map(),bills=new Map(),initial=new Map(),turn=new Map(),journeys=new Map();
  const flags=new Set(),calendar=new Map(),pairs=new Map();
  const combined=(y,t)=>key(y,t);
  const ledger=(y,t)=>get(activity,combined(y,t),()=>[]);
  let total=0;
  const admission=new Map(),reserves=new Map(),queued=new Map();
  for(const x of a.requests)queued.set(key(x.decision,x.slot),x);
  for(const p of points){
    validSlot(p);
    for(const x of rows(p)){
      const d=+x[1],y=season(d);
      if(x[0]==='audit17'&&x[2]==='gate'){
        const t=+x[3],stage=+x[4],tech=+x[5],simple=+x[6],pre=x[7],added=+x[10];
        const league=t>=52?N:simple?V:K;
        if((id==='N1'&&d>=255&&d<=257||id==='N3'&&d>=621&&d<=623)&&t===controlled)
          add('landmarks',{id,slot:t,day:d,date:date(d),stage,technical:tech,morning:pre,after:x[8],
            size:+x[11],used:+x[12],keepers:+x[13],onIce:+x[14],gf:+x[17],ga:+x[18]});
        const stat=get(admission,key(y,league,stage),()=>({id,year:y,league,stage,sides:0,human:0,technical:0,
          missingBefore:0,playedWithPre:0,added:0,changedBook:0,technicalWithPre:0,bad:0,noIceKeeper:0,oneKeeper:0}));
        stat.sides++;stat.human+=+(controlled===t);stat.technical+=tech;
        stat.missingBefore+=+(added<0);stat.bad+=+!!x[19];
        if(!tech){
          stat.playedWithPre+=+!!pre;stat.added+=+(!!pre&&added>0);
          stat.changedBook+=+(!!pre&&added===0&&!+x[9]&&t>=52);
          stat.noIceKeeper+=+(+x[14]===0);stat.oneKeeper+=+(+x[13]===1);
        }else stat.technicalWithPre+=+!!pre;
      }
      if(x[0]==='audit17'&&x[2]==='fund'){
        const rec=get(reserves,y,()=>({id,year:y,days:0,reserveDays:0,peakReserve:0,minFree:Infinity}));
        rec.days++;rec.reserveDays+=+(+x[4]>0);rec.peakReserve=Math.max(rec.peakReserve,+x[4]);rec.minFree=Math.min(rec.minFree,+x[5]);
        assert.equal(+x[3]-x[4],+x[5]);
      }
      if(x[0]==='game'){
        const stage=+x[3],flag=+x[8];
        if(!stage)continue;
        if(flag){flags.add(key(d,+x[4]));flags.add(key(d,+x[5]));}
      }
      if(x[0]==='audit14'&&x[2]==='box'&&+x[5]>0){
        const t=+x[3],gf=+x[6],ga=+x[7],win=gf>ga;
        ledger(y,t).push({d,stage:+x[5],rival:+x[4],won:win,lost:gf<=ga,pts:x[10]===''?(win?2:+x[8]):+x[10],flag:+flags.has(key(d,t))});
        total++;
      }
      if(x[0]==='audit17'&&x[2]==='flow'&&+x[10]>0)get(bills,key(+x[4],+x[3])).push({amount:+x[10],source:x[15]});
      if(x[0]==='active'&&d===0)initial.set(x[4],x[3]);
      if(x[0]==='audit17'&&x[2]==='money'){
        const request=queued.get(key(d,x[3]));
        if(request)request.observedAge=Math.max(0,+x[4]);
      }
      if(x[0]==='audit17'&&x[2]==='money'&&(d===august(y)||d+1===august(y+1)))
        turn.set(key(d,x[3]),{fund:+x[5],age:+x[4]});
      if(x[0]==='cash'&&(d===august(y)||d+1===august(y+1)))
        journeys.set(key(d,x[2]),{cash:+x[7],bank:+x[8],due:+x[9],paid:+x[19],newDue:+x[18],net:+x[21],loan:+x[15]-x[16]});
    }
  }
  assert.equal(total,2*a.career.official);
  assert.equal(sum([...admission.values()],'sides'),a.coverage17.allGates);
  assert(sum([...admission.values()],'bad')<=a.coverage17.issues);
  for(const x of admission.values())add('admission',x);
  for(const x of reserves.values())add('liquidity',x);
  const keyOf=x=>combined(x.year,x.slot), club=index(a.membership,keyOf);
  const rosterKeys=index(a.openings17,keyOf);
  for(const xs of groups(a.requests,'decision').values()){
    if(xs.length<2)continue;
    const tiebreak=x=>rosterKeys.get(keyOf(x)).key;
    const ranked=xs.slice().sort((x,y)=>y.observedAge-x.observedAge||y.gap-x.gap||tiebreak(x)-tiebreak(y));
    const visible=xs.every(x=>Number.isFinite(tiebreak(x))&&Number.isFinite(x.observedAge));
    add('queue',{id,date:date(xs[0].decision),count:xs.length,order:xs.map(x=>x.slot).join('|'),
      comparable:+visible,expected:visible?ranked.map(x=>x.slot).join('|'):'',match:visible?+ranked.every((x,i)=>x===xs[i]):null,
      gaps:sum(xs,'gap'),approved:sum(xs,'approved'),paid:sum(xs,'issued')});
  }
  for(const items of groups(a.hearing,x=>key(x.year,x.stage)).values()){
    const {year,stage}=items[0],calendar=['','01-15','03-01','03-15','04-15'];
    assert.equal(unique(items.map(x=>x.slot)),52);assert.equal(items.length,52);
    add('hearings',{id,year,stage,dynamic,date:(year+1)+'-'+calendar[stage],clubs:items.length,crisis:sum(items,'crisis'),
      withArrears:counts(items,x=>x.arrears>0),conditional:counts(items,x=>/условн/i.test(x.decision)),
      denied:counts(items,x=>/отказ/i.test(x.decision)),paused:counts(items,x=>x.next==='Приостановлен')});
  }
  const table=index(a.tables,keyOf),record=index(a.credit,keyOf);
  const boards=groups(a.board,keyOf),staff=groups(a.decisions17,keyOf),additions=groups(a.additions,keyOf);
  const moves=index(a.moves17,x=>x.ref);
  const licenses=index(a.hearing.filter(x=>x.stage===4),keyOf);
  const active=new Set(a.seasons.map(x=>x.year));
  const periods=a.membership.filter(x=>x.year<2030&&active.has(x.year));
  const meta=r=>({id,year:r.year,slot:r.slot,league:r.league,dynamic,human:+(controlled===r.slot)});
  function flowCheck(prev,next){
    assert(prev&&next);
    assert.equal(prev.cash+next.net,next.cash);
    assert.equal(prev.bank+next.loan,next.bank);
    assert.equal(prev.due+next.newDue-next.paid,next.due);
  }
  const resources=new Map(),sheets=new Map();
  for(let y=2026;y<=2029;y++){
    const d=august(y+1)-1;
    if(end<d)continue;
    const base=join(work,'..','years',id+'-'+y),proof=json(join(base,'proof.json'));
    assert.equal(proof.exe,pin.exe);assert.equal(proof.day,d);
    assert.equal(proof.seal.toLowerCase(),points.find(x=>x.to===d).link);
    assert.equal(proof.digest.toLowerCase(),digest(join(base,'private.csv')));
    const xs=fs.readFileSync(join(base,'private.csv'),'utf8').trim().split(/\r?\n/).map(x=>x.split(';'));
    const matches=sum([...activity].filter(([k])=>+k.split('/')[0]===y),([,v])=>v.length)/2;
    assert.equal(matches,+xs[0][2],id+' '+y+' season games');
    const ice=xs.filter(x=>x[0]==='ice');
    const clubs=xs.filter(x=>x[0]==='resources');
    assert.equal(clubs.length,84);
    const validation={id,year:y,games:matches,clubBooks:clubs.length,checked:ice.length,
      pushes:counts(ice,x=>x[5]==='усиление'),disagree:counts(ice,x=>x[5]==='усиление'&&(x[7]!==x[10]||x[8]!==x[11])),
      noIce:counts(ice,x=>x[5]==='усиление'&&+x[9]>=4&&!+x[7]),study:proof.study,input:proof.opening,evidence:proof.digest};
    add('yearScans',validation);
    for(const x of ice){
      const o={gamesLeft:+x[6],realGames:+x[7],realMinutes:+x[8],waitDays:+x[12],
        agrees:x[5]==='усиление'?+(x[7]===x[10]&&x[8]===x[11]):null};
      sheets.set(key(x[1],x[2],x[4]),o);
    }
    for(const x of clubs){
      const scale=+x[2]>=52?10:1;
      const [fixed,billed,insurance,lodging,camp,travel,staff,investment,tickets,passes,interest,wages,bonus,ancillary,facility,partners,operations,settlements]=x.slice(3).map(v=>+v/scale);
      resources.set(key(y,x[2]),{fixed,fixedPaid:billed,insurance,lodging,camp,travelBooked:travel,staffBooked:staff,projectsBooked:investment,
        tickets,passes,interest,wagesBooked:wages,bonus,ancillary,facility,partnersBooked:partners,operations,settlements,
        committed:fixed+insurance+wages+interest});
    }
  }
  for(const f of [...a.finance,...a.partialFinance.filter(x=>end===august(x.year+1)-1)]){
    const t=f.slot,y=f.year,k=keyOf(f),m=meta(f),r=record.get(k),future=club.get(combined(y+1,t));
    assert(r&&(future||end===august(y+1)-1));
    const hearing=licenses.get(k),z=august(y+1),prev=journeys.get(key(z-1,t)),next=journeys.get(key(z,t));
    if(next)flowCheck(prev,next);
    const post=turn.get(key(z,t)),before=turn.get(key(z-1,t));
    assert.equal(before.fund,r.fundDebt);
    const scale=t>=52?10:1;
    assert.equal(Math.round(f.overdue*scale),prev.due);assert.equal(Math.round(f.cash*scale),prev.cash);
    assert.equal(r.maxAcrossBoundary,f.continuous);
    if(!dynamic&&future)assert.equal(f.league,future.league);
    if(t<52)assert(hearing);
    const adm=hearing?.next;
    const planned=adm&&dynamic&&future?+(adm===future.league):'';
    const owner={...m,closed:+!!future,...resources.get(k),opening:f.opening,club:f.name,plan:f.plan,currency:f.currency,observed:f.days,
      negativeDays:f.negativeDays,cash:f.cash,bank:f.principal,fund:r.fundDebt,fundPast:r.pastFund,
      july:f.overdue,peak:f.peak,lateDays:f.lateDays,longest:f.longest,maxContinuous:r.maxAcrossBoundary,
      tail:r.tail,ageJuly:r.oldest,agePeak:r.peakAge,daysAt30:r.days30,daysAt90:r.days90,recovered:r.recoveries,
      relapsed:r.relapses,clearJulyIn:f.clearDay,still30:f.stillDebt30,still90:f.stillDebt90,nextDays:f.observedNext,
      income:f.income,expense:f.expense,owner:f.owner,region:f.region,leaguePay:f.leagueIncome,sponsors:f.partners,
      earned:f.retail,stock:f.stock,aid:f.aid,due:f.due,paid:f.paid,currentPct:f.currentPct,accrual:f.accrual,
      projects:r.investment,staff:r.staff,travel:r.travel,travelMode:r.transport,campMode:r.camp,
      transferIn:f.transferIn,transferOut:f.transferOut,farmDue:f.farmDue,farmIn:f.farmIn,farmOut:f.farmOut,
      applied:r.applications,repeat:r.repeat,approved:r.approvals,issued:r.issued,returned:r.returned,retained:r.held,
      paidFine:r.fines,preFunding:f.income-f.expense+f.paid-f.due,netFund:f.fundNet,borrowed:f.borrowed,repaid:f.repaid,
      license:hearing?.decision,next:future?.league,augCash:next?next.cash/scale:null,augBank:next?next.bank/scale:null,augDue:next?next.due/scale:null,
      augFund:post?.fund,augDueAdded:next?next.newDue/scale:null,augPaid:next?next.paid/scale:null,augNet:next?next.net/scale:null};
    assert.equal(Math.round(owner.cash*scale),sum([f.opening,f.income,-f.expense,f.borrowed,-f.repaid,f.aid,f.fundNet],v=>Math.round(v*scale)));
    add('accounts',owner);
    if(t<52)add('licensing',{...m,name:f.name,rank:hearing.rank,arrears:hearing.arrears,
      projected:hearing.funds,principal:hearing.principal,planApproved:hearing.ok,crisis:hearing.crisis,
      decision:hearing.decision,eligible:hearing.ready,offered:hearing.offered,april:adm,august:future?.league,asPlanned:planned,
      bankJuly:prev.bank,bankAug:next?.bank,loanJuly:before.fund,loanAug:post?.fund,wagesJuly:prev.due,
      wagesAdded:next?.newDue,wagesPaid:next?.paid,wagesAug:next?.due,changed:future?+(f.league!==future.league):null});
  }
  for(const m of periods){
    const y=m.year,t=m.slot,k=keyOf(m),info=meta(m);

    const list=boards.get(k)??[],changes=staff.get(k)??[],h=additions.get(k)??[],games=ledger(y,t);
    const rank=table.get(k),opening=list.find(x=>x.trigger==='задача'),result=list.find(x=>x.trigger==='итог сезона');
    if(m.league==='Приостановлен'){
      assert(!rank&&!games.length);
      continue;
    }
    const regular=games.filter(x=>x.stage===1),cup=games.filter(x=>x.stage>1),won=new Map();
    for(const x of cup)if(x.won)won.set(x.stage,(won.get(x.stage)??0)+1);
    // Result17 awards the title level 5 even in a shortened KHL bracket.
    // Count series from the protocols first, then compare the winner with the archive.
    const wonRounds=counts([...won.values()],x=>x===4);
    const champion=won.get(5)===4;
    assert.equal(champion,a.seasons.find(x=>x.year===y&&x.league===m.league).champion===t);
    const reached=champion?5:cup.length?1+wonRounds:0;
    assert.equal(regular.length,rank.played);
    const finished=result?.why.match(/место (\d+) при цели (\d+), кубок (\d+) из (\d+), побед в серии (\d+).*потери (\d+), усилений (\d+), нагрузка (\d+), без практики (\d+)/);
    const pushes=h.filter(x=>x.purpose==='усиление');
    // Mandate17 uses the shared Deadline62 signal. The final 18 calendar
    // days of the recipient's registration period are a separate measurement.
    const beforeDeadline=x=>date(x.day)>=(y+1)+'-01-08'&&date(x.day)<=(y+1)+'-01-25';
    const cutoff=m.league===N?day((y+1)+'-04-10')-40:day((y+1)+(m.league===V?'-02-01':'-01-25'));
    const last18=x=>x.day>cutoff-18&&x.day<=cutoff;
    const price=sum(pushes,x=>Math.max(0,x.cost)+Math.max(0,x.annual));
    const idle=counts(pushes,x=>x.available>=4&&x.starts*2<x.available);
    const fixed=!!opening&&opening.fixed===august(y)&&list.every(x=>x.target===opening.target&&x.cup===opening.cup&&x.fixed===opening.fixed&&x.day>=opening.fixed);
    const seriesWins=won.get(cup.at(-1)?.stage)??0;
    const planned=finished&&+finished[2]===opening?.target&&+finished[3]===reached&&+finished[4]===opening?.cup&&+finished[5]===seriesWins;
    const rankAt=result?+finished?.[1]:null;
    const last=games.at(-1)?.d;
    const closedEarly=result&&last>result.day;
    const reviews=list.filter(x=>auditReview.has(x.trigger));
    const hires=list.filter(x=>x.trigger==='назначение');
    const starts=new Set(hires.map(x=>x.day));
    let paidOk=0,actualHires=0,early=0,sport=0,stale=0;
    for(const x of hires){
      const simultaneous=list.filter(z=>z.day===x.day&&z.number<x.number);
      const reason=simultaneous.findLast(z=>auditReview.has(z.trigger)||z.trigger==='итог сезона');
      const d=changes.find(z=>z.day===x.day && z.coach===x.action);
      const postings=bills.get(key(x.day,t))??[];
      const related=postings.filter(p=>p.source.startsWith('Штаб · '+x.action+' · контракт '));
      const money=related[0]?.source.match(/контракт (\d+) млн ₽, компенсация (\d+) млн ₽/);
      const compensation=+(x.why.match(/компенсация (\d+)/)?.[1]??-1);
      const linked=!!(related.length===1&&money&&related[0].amount===-x.amount&&
        (+money[1]+compensation)*1e6===-x.amount&&+money[2]===compensation);
      const premature=d&&d.old&&d.oldUntil>x.day;
      const cause=reason?.verdict==='поиск'&&premature;
      const hire={...info,date:date(x.day),termBefore:d?.oldUntil,termAfter:d?.until,
        early:+!!premature,sport:+!!cause,trigger:reason?.trigger,matched:+!!d,amount:-x.amount,compensation:compensation*1e6,
        sameAmount:counts(postings,p=>p.amount===-x.amount),sameAppointment:related.length,onePosting:+linked};
      add('appointments',hire);
      if(linked)paidOk++;if(d)actualHires++;if(premature)early++;if(cause)sport++;
    }
    let warnings=0,subsequent=0,recovered=0,missed=0,ended=0,followMismatch=0;
    let impossible=0,calendarOff=0,actualOff=0,belowButKept=0;
    for(const x of reviews){
      if(x.verdict!=='предупреждение'&&x.verdict!=='поиск')continue;
      if(x.verdict==='предупреждение')warnings++;
      if(!x.dueGames)continue;
      const r=list.find(z=>z.number>x.number&&['срок проверки','итог сезона','смена тренера','окончание договора'].includes(z.trigger));
      const target=regular[x.dueGames-1];
      const nextToday=regular[x.games]?.d===x.day;
      const offset=target?target.d-x.due:null;
      if(!target)impossible++;
      if(offset!==null&&offset!==0)calendarOff++;
      let points,ok;
      if(r?.trigger==='срок проверки'){
        subsequent++;
        if(x.due!==r.day)actualOff++;
        points=sum(regular.slice(x.games,x.dueGames),'pts');
        const earned=r.why.match(/Набрано (-?\d+) при задаче (\d+)/);
        ok=!!target&&r.day===target.d&&!!earned&&+earned[1]===points&&+earned[2]===x.required;
        if(!ok)followMismatch++;
        if(points>=x.required&&r.verdict==='поддержка')recovered++;
        if(points<x.required&&r.verdict==='поддержка')belowButKept++;
      }else if(!target||r&&r.day<=target.d)ended++;
      else missed++;
      add('reviews',{...info,number:x.number,date:date(x.day),verdict:x.verdict,played:x.games,need:x.required,
        trigger:x.trigger,regular:regular.length,beforeFixture:+nextToday,dueGames:x.dueGames,due:date(x.due),
        actualGame:target?date(target.d):'',offset,unscheduled:+!target,calendarMatch:target?+!offset:'',
        next:r?.trigger,effectDays:r?.trigger==='срок проверки'?r.day-x.due:null,
        nextDay:r?date(r.day):'',nextVerdict:r?.verdict,earned:points,matched:ok==null?'':+ok});
    }
    let streak=0,maxLoss=0,slumps=0,noReview=0,unnamed=0,silentTen=0;
    const bad=[];
    for(const g of regular){
      if(g.lost){if(!streak)bad.push([g.d,g.d]);streak++;bad.at(-1)[1]=g.d;maxLoss=Math.max(maxLoss,streak);}
      else streak=0;
    }
    for(const [a,b] of bad){
      const rows=regular.filter(x=>x.d>=a&&x.d<=b);
      if(rows.length<5)continue;
      const seen=reviews.filter(x=>x.day>=rows[4].d&&x.day<=b);
      const outstanding=reviews.some(x=>x.day<rows[4].d&&x.dueGames>0&&x.due>=rows[4].d);
      const close=result?.day<=b;
      const named=!!changes.findLast(z=>z.day<=rows[4].d)?.coach;
      const full=reviews.filter(x=>x.day>=a&&x.day<=b);
      const cooling=reviews.some(x=>x.day<rows[4].d&&regular.filter(g=>g.d>x.day&&g.d<=rows[4].d).length<4);
      slumps++;
      if(!seen.length&&!outstanding&&!close){
        noReview++;
        if(!named)unnamed++;
        if(rows.length>=10&&!full.length)silentTen++;
      }
      add('slumps',{...info,from:date(a),to:date(b),losses:rows.length,technical:sum(rows,'flag'),
        reviews:seen.length,duringRun:full.length,outstanding:+outstanding,closed:+close,named:+named,cooling:+cooling,
        staffChange:+hires.some(x=>x.day>=a&&x.day<=b)});
    }
    for(const x of h){
      const tx=moves.get(x.ref);
      const ok=tx&&tx.buyer===t&&tx.player===x.player&&tx.day===x.day&&tx.cashDelta===-x.cost;
      if(!ok)stale++;
      assert(sheets.has(key(y,t,x.ref)),'missing archived purchase');
      add('reinforcements',{...info,...sheets.get(key(y,t,x.ref)),date:date(x.day),purpose:x.purpose,plan:x.plan,role:x.role,cost:x.cost,
        annual:x.annual,kind:tx?.kind,linked:+!!ok,deadline:+beforeDeadline(x),registration18:+last18(x),played:x.played,points:x.points,
        available:x.available,starts:x.starts,minutes:x.minutes});
    }
    const after=event=>result&&event.year===y&&event.number>result.number;
    const next=boards.get(combined(y+1,t))??[];
    const first=list.find(x=>after(x)&&actionSet.has(x.trigger));
    const personnel=list.find(x=>after(x)&&['продление','предложение','вызов','отзыв','выпуск МХЛ','назначение','окончание договора'].includes(x.trigger));
    const renewed=personnel?.trigger==='продление'?moves.get(personnel.action):undefined;
    const nextAug=next.find(x=>x.day<august(y+1)+31&&actionSet.has(x.trigger));
    const nextTx=a.moves17.find(x=>result&&x.day>result.day&&x.day<Math.min(end+1,august(y+1)+31)&&
      (x.buyer===t||x.seller===t)&&x.year<2030);
    const startPerson=changes.find(x=>x.day===august(y));
    const namedOnDay=d=>!!changes.findLast(z=>z.day<=d)?.coach;
    const gamesActing=counts(regular,g=>!namedOnDay(g.d));
    const chart=changes.filter(x=>x.from!==x.to&&x.from&&x.day>august(y));
    const dismiss=changes.filter(x=>x.old&&x.old!==x.coach&&x.day>august(y));
    const expire=dismiss.filter(x=>x.oldUntil<=x.day);
    const nonrenew=list.filter(x=>x.trigger==='окончание договора'&&x.verdict==='непродление');
    const tagged={...info,name:m.name,original:opening?.original,target:opening?.target,cup:opening?.cup,
      fixedDay:opening?.fixed,goalIntact:+fixed,rank:rank.rank,rankAt,assessedTarget:finished?+finished[2]:null,
      strong:result?+result.why.includes('сильный соперник да'):null,assessed:result?date(result.day):'',
      lastGame:date(last),earlyReview:+!!closedEarly,firstStage:cup[0]?.stage,wonRounds,champion:+champion,reached,outcomeOK:+!!planned,
      lastSeriesWins:finished?+finished[5]:null,injured:finished?+finished[6]:null,
      additions:h.length,push:pushes.length,deadline:counts(pushes,beforeDeadline),registration18:counts(pushes,last18),price,idle,
      costCheck:+!!(finished&&+finished[7]===pushes.length&&+finished[8]===price&&+finished[9]===idle),
      unlinked:stale,failures:result?.failures,before:result?.from,after:result?.to,cut:result?.cut,
      decision:result?.verdict,retainedAfterSearch:+!!(result&&list.some(x=>x.day===result.day&&x.trigger==='сохранение штаба')),
      changedAtEnd:+!!(result&&result.from!==result.to),sameCoach:+!!(result&&!starts.has(result.day)),
      firstAction:first?.trigger,actionDay:first?date(first.day):'',firstAmount:first?.amount,personnel:personnel?.trigger,staffOrRosterDay:personnel?date(personnel.day):null,renewWage:renewed?.wage,renewFuture:renewed?.futureDelta,
      firstMove:nextTx?.kind,moveDay:nextTx?date(nextTx.day):'',moveNet:nextTx?.buyer===t?nextTx.cashDelta:null,
      future:nextTx?.buyer===t?nextTx.futureDelta:null,augustObserved:+(y<2029&&end>=august(y+1)+30),
      augustAction:y<2029?nextAug?.trigger:'',augustDay:y<2029&&nextAug?date(nextAug.day):'',
      reviews:reviews.length,slumpChecks:counts(reviews,x=>x.trigger==='спад'),warnings,subsequent,recovered,
      missed,ended,followMismatch,impossible,calendarOff,actualOff,belowButKept,maxLoss,slumps,noReview,unnamed,silentTen,appointments:hires.length,actualHires,paidOk,early,sport,
      otherChanges:dismiss.length-sport,nonrenew:nonrenew.length,departedOnExpiry:expire.length,
      openingChange:+!!(startPerson?.old&&startPerson.old!==startPerson.coach),unnamedOpening:+!startPerson?.coach,
      gamesActing,allActing:+(regular.length>0&&gamesActing===regular.length),regular:regular.length,
      renewDecisions:counts(list,x=>x.trigger==='окончание договора'&&x.verdict==='продление'),
      nonrenewOnOpening:counts(nonrenew,x=>x.day===august(y)),
      changedOnOpening:+!!(startPerson?.from&&startPerson.from!==startPerson.to),
      renewals:counts(changes,x=>x.old&&x.old===x.coach&&x.until>x.oldUntil),
      changes:chart.length,courseOnly:counts(chart,x=>x.coach===x.old),
      risks:counts(list,x=>x.trigger==='риск зарплат'),cover:counts(list,x=>x.trigger==='покрытие восстановлено')};
    add('strategy',tagged);
    for(const scope of ['year','aug21']){
      const k=key(y,t,m.league,scope);
      get(clubSets,k).push({...info,scope,items:new Set()});
    }
  }
  for(const r of a.partialFinance){
    const t=r.slot,k=keyOf(r),p=boards.get(k)??[],score=p.find(x=>x.trigger==='итог сезона');
    add('observedPrefix',{...meta(r),name:r.name,through:r.through,days:r.days,games:ledger(r.year,t).length,
      objective:p.find(x=>x.trigger==='задача')?.target,assessed:score?date(score.day):'',
      old:score?.from,next:score?.to,decision:score?.verdict,cash:r.cash,overdue:r.overdue,loan:record.get(k).fundDebt,
      bank:r.principal,age:record.get(k).oldest,tail:record.get(k).tail});
  }
  // NHL records each direction as a separate transfer. Collapse only unambiguous two-way deals.
  const packages=new Map(),history=new Map(),priorTrade=new Map();
  const nhl=a.moves17.filter(x=>x.kind==='Обмен НХЛ'&&active.has(x.year));
  for(const rows of groups(nhl,x=>key(x.day,...[x.buyer,x.seller].sort())).values()){
    assert(rows.length===2&&rows[0].buyer===rows[1].seller&&rows[0].seller===rows[1].buyer,'Check unmatched NHL routes');
    rows.sort((a,b)=>a.buyer-b.buyer);
    const [left,right]=rows;
    assert(!left.other&&!right.other&&!left.fee&&!right.fee&&!left.extra&&!right.extra);
    packages.set(left.ref,right.player);packages.set(right.ref,false);
  }
  for(const x of a.moves17){
    if(!active.has(x.year)||packages.get(x.ref)===false)continue;
    const incoming=roleTypes.has(x.kind);
    const sides=new Map();
    const leg=(t,player,asset='игрок')=>{
      if(!player||t<0)return;
      const m=club.get(combined(x.year,t));if(!m)return;
      const label=key(t,asset,player);
      if(!sides.has(label))sides.set(label,{...meta(m),player,asset,source:t===x.buyer?x.seller:x.buyer,primary:+(t===x.buyer&&player===x.player)});
    };
    leg(x.buyer,x.player,x.kind.includes('права')?'права':'игрок');leg(x.seller,packages.get(x.ref)??x.other);
    for(const z of x.extra??[])leg(z.reverse?x.seller:x.buyer,z.player,z.type);
    const signature=key(x.buyer,x.seller,x.fee,[...sides.values()].some(r=>generated(r.player))?id:'',...[...sides.keys()].sort());
    if(['обмен','Обмен НХЛ'].includes(x.kind)&&x.seller>=0){
      const ids=[...sides.values()].map(r=>key(r.asset,r.player)).sort().join('|');
      const group=key(x.kind,...[x.buyer,x.seller].sort(),ids);
      const old=priorTrade.get(group);
      if(old){
        const reverse=[...sides.values()].every(r=>old.sides.has(key(r.source,r.asset,r.player)));
        const same=[...sides.keys()].every(k=>old.sides.has(k));
        add('roundTrips',{id,year:x.year,league:club.get(combined(x.year,x.buyer)).league,dynamic,
          human:+[x.buyer,x.seller].includes(controlled),left:x.buyer,right:x.seller,assets:sides.size,players:ids,
          previous:date(old.d),again:date(x.day),delay:x.day-old.d,oldFee:old.fee,fee:x.fee,
          reversed:+reverse,identical:+(same&&old.fee===x.fee),zeroFee:+(!x.fee&&!old.fee)});
      }
      priorTrade.set(group,{sides,d:x.day,fee:x.fee});
    }
    for(const r of sides.values()){
      const type=generated(r.player)?'created':initial.has(r.player)?'openingRoster':'outsideOpening';
      const identity=type==='created'?key(id,r.player):r.player;
      let back=null;
      if(incoming&&r.asset==='игрок'){
        const last=history.get(r.player);
        if(last&&r.slot===last.from&&r.source===last.to)back=x.day-last.d;
        history.set(r.player,{d:x.day,from:r.source,to:r.slot});
      }
      for(const scope of ['year','aug21']){
        const relative=x.day-august(x.year);
        if(scope==='aug21'&&(relative<1||relative>21))continue;
        allMarket.push({...r,type,identity,scope,signature,back,fee:x.fee,
          counter:[...sides.values()].filter(z=>z.slot!==r.slot).map(z=>z.player).sort().join('|'),kind:x.kind,market:+incoming});
        if(!incoming||r.asset!=='игрок')continue;
        const state=clubSets.get(key(x.year,r.slot,r.league,scope))?.find(s=>s.id===id);
        if(state)state.items.add(identity);
      }
    }
  }
  // A one-day substitute and the next morning's return are not two market deals.
  const relief=a.moves17.filter(x=>x.kind==='подмена'&&active.has(x.year));
  const returns=a.moves17.filter(x=>x.kind==='возврат после подмены');
  for(const rows of groups(relief,x=>key(x.year,x.buyer)).values()){
    const {year,buyer}=rows[0],entry=club.get(combined(year,buyer));
    assert(rows.every(x=>x.buyer===x.seller));
    const sizes=[...groups(rows,x=>x.player).values()].map(g=>g.length).sort((a,b)=>b-a);
    const returned=counts(rows,x=>returns.filter(z=>z.buyer===buyer&&z.player===x.player&&z.day===x.day+1).length===1);
    const matches=ledger(year,buyer);
    add('substitutes',{...meta(entry),first:date(rows[0].day),last:date(rows.at(-1).day),
      games:matches.length,days:unique(rows.map(x=>x.day)),calls:rows.length,different:sizes.length,
      most:sizes[0],created:counts(rows,x=>generated(x.player)),returnedNext:returned,
      atMatch:counts(rows,x=>matches.some(m=>m.d===x.day)),cash:sum(rows,'cashDelta')});
  }
  for(const r of a.forfeits){
    const t=r.loser,side=a.gates.find(x=>x.date===r.date&&x.slot===t);
    const other=a.gates.find(x=>x.date===r.date&&x.slot===(t===r.home?r.away:r.home));
    const gate=side?.before||'';
    const reason=t<0?'double':/Вратар/i.test(gate)||gate==='depth'&&r.goalies<2?'goalie':
      /Нападающий|Защитник/i.test(gate)?'skaters':/23 игр|лимит мест/i.test(gate+r.reason)?'places':
      /до пола|ниже пола/i.test(gate+r.reason)?'floor':/потолок|превышение/i.test(gate+r.reason)?'cap':gate?'other-denial':'review';
    add('technical',{id,year:r.year,league:r.league,date:r.date,dynamic,human:+(controlled===t),stage:r.stage,
      home:r.home,away:r.away,h:r.h,a:r.a,slot:t,name:r.name,goalies:r.goalies,skaters:r.skaters,reason,
      pregame:gate,secondary:other?.before??'',issued:+!!(side?.flag||other?.flag),from:r.from});
  }
  for(const x of a.gates.filter(x=>x.problem||!x.flag&&x.before))
    add('gateReview',{...x,dynamic,human:+(controlled===x.slot)});
  const lastBalance=a.balances.at(-1),issued=sum(a.requests,'issued');
  assert.equal(issued,-(lastBalance.issue16||0));
  const paidBack=lastBalance.return16||0;
  assert.equal(lastBalance.body,issued-paidBack);
  add('fundTotals',{id,dynamic,through:a.career.through,seed:lastBalance.seed,contributed:lastBalance.league||0,
    sanctions:lastBalance.floor16||0,repaid:paidBack,issued,cash:lastBalance.cash,body:lastBalance.body,
    reserved:lastBalance.reserved,free:lastBalance.free,attempts:a.requests.length,approvals:counts(a.requests,x=>x.approved>0),
    noDraw:counts(a.requests,x=>x.approved>0&&!x.issued),repeat:sum(a.requests,'repeat'),
    reduced:counts(a.requests,x=>x.issued&&x.issued<x.approved)});
  for(const k of ['seals','seasons','balances','requests','episodes17','sports','injuries','draft','people','migration','units','marketClub',
    'trades','domestic','nhl','depth','feeIssues','anomalies','denied','changes'])
    for(const x of a[k])add(k,x);
  add('careers',{...a.career,allGates:a.coverage17.allGates,gateIssues:a.coverage17.issues,
    targetedPayments:a.coverage17.targeted,fundPostings:a.coverage17.postings,last:a.source.last});
}
for(const id of sample){
  assert(all.includes(id));
  const a=json(join(collected,id+'.json'));
  assert.equal(id,a.career.id);
  if(!ids.length)assert(!a.source.snapshot,'Final run requires the complete event history');
  seasonFacts(a);
}
for(const list of clubSets.values()){
  for(const [i,x] of list.entries())for(const y of list.slice(i+1)){
    if(x.human||y.human)continue;
    const both=x.items.intersection(y.items).size,n=x.items.union(y.items).size;
    add('overlap',{year:x.year,league:x.league,slot:x.slot,scope:x.scope,left:x.id,right:y.id,
      leftMode:x.dynamic,rightMode:y.dynamic,nLeft:x.items.size,nRight:y.items.size,shared:both,
      twoEmpty:+!n,jaccard:n?both/n:null});
  }
}
for(const s of groups(allMarket,x=>key(x.id,x.year,x.league,x.scope,x.human,x.kind)).values()){
  const {id,year,league,scope,dynamic,human,kind}=s[0];
  add('activity',{id,year,league,scope,dynamic,human,kind,legs:s.length,primary:sum(s,'primary'),
    different:unique(s.map(x=>x.player)),created:counts(s,x=>x.type==='created'),opening:counts(s,x=>x.type==='openingRoster')});
}
for(const s of groups(allMarket.filter(x=>x.market&&!x.human&&x.asset==='игрок'),x=>key(x.year,x.league,x.scope,x.identity)).values()){
  const {year,league,scope,player}=s[0],worlds=unique(s.map(x=>x.id));
  if(worlds<2)continue;
  const g=[...groups(s,'slot')].map(([t,q])=>[t,unique(q.map(x=>x.id))]).sort((a,b)=>b[1]-a[1]);
  const comparable=s.every(x=>x.type==='openingRoster');
  add('recurring',{year,league,scope,player,openingActive:+comparable,worlds,rows:s.length,recipients:g.length,
    pair:g[0][1],recipient:g[0][0],fixed:unique(s.filter(x=>!x.dynamic).map(x=>x.id)),
    dynamic:unique(s.filter(x=>x.dynamic).map(x=>x.id)),worldIDs:[...new Set(s.map(x=>x.id))].join('|')});
}
for(const s of groups(allMarket.filter(x=>['обмен','Обмен НХЛ'].includes(x.kind)&&x.primary&&!x.human),x=>key(x.year,x.league,x.scope,x.signature)).values()){
  const {year,league,scope,slot}=s[0],worlds=unique(s.map(x=>x.id));
  if(worlds>=2)add('sameTrade',{year,league,scope,slot,worlds,worldIDs:s.map(x=>x.id).join('|'),other:s[0].source,player:s[0].player,
      returns:s[0].counter,fee:s[0].fee});
}
function summarize(){
  const d=k=>data.get(k)??[];
  const median=(s,k)=>{
    const a=s.map(x=>typeof k==='function'?k(x):x[k]).filter(Number.isFinite).sort((a,b)=>a-b);
    if(!a.length)return null;
    return (a[Math.floor((a.length-1)/2)]+a[Math.floor(a.length/2)])/2;
  };
  const per=(s,k)=>s.length?sum(s,k)/s.length:null;
  const accounts=d('accounts'),strategy=d('strategy'),asks=d('requests'),licensing=d('licensing');
  // The same slot is followed across divisions and suspension.
  const camps=index(licensing,rowKey);
  const same=index(strategy,rowKey);
  for(const x of accounts){
    const b=same.get(rowKey(x)),l=camps.get(rowKey(x));
    const past=asks.filter(a=>a.slot===x.slot&&a.id===x.id&&a.year<x.year&&a.year>x.year-4&&a.approved>0);
    x.priorApproved=past.length;x.priorWithoutIssue=counts(past,x=>!x.issued);x.atLimit=+(past.length>=2);
    x.subsequentApplication=+(x.applied>0&&asks.some(a=>a.slot===x.slot&&a.id===x.id&&a.year<x.year));
    x.appliedBefore=+asks.some(a=>a.slot===x.slot&&a.id===x.id&&a.year<x.year);
    x.refused=+(!!l&&x.league===K&&!!l.decision.match(/отказ.*лиг|отказ КХЛ|отказ в лицензии/i));
    if(b)Object.assign(x,{strategy:b.original,after:b.after,rank:b.rank,risks:b.risks,signings:b.push});
  }
  for(const g of groups(accounts,x=>key(x.year,x.slot)).values()){
    const {slot,club,year,currency}=g[0],dyn=g.filter(x=>x.dynamic);
    const known=dyn.filter(x=>x.next),prior=g.filter(x=>x.appliedBefore);
    const c={slot,club,year,currency,worlds:g.length,closed:sum(g,'closed'),human:sum(g,'human'),
      anyNegative:counts(g,x=>x.negativeDays>0),debt:counts(g,x=>x.bank>0),withLoan:counts(g,x=>x.fund>0),
      anyLate:counts(g,x=>x.peak>0),july:counts(g,x=>x.july>0),tail30:counts(g,x=>x.tail>=30),tail90:counts(g,x=>x.tail>=90),
      ever30:counts(g,x=>x.daysAt30>0),ever90:counts(g,x=>x.daysAt90>0),old30:counts(g,x=>x.ageJuly>=30),
      old90:counts(g,x=>x.ageJuly>=90),recovered:counts(g,x=>x.recovered>0),relapsed:counts(g,x=>x.relapsed>0),
      maxAge:Math.max(...g.map(x=>x.agePeak)),maxSpan:Math.max(...g.map(x=>x.maxContinuous)),
      cleared30:counts(g,x=>x.still30===0&&x.july>0),observed30:counts(g,x=>x.july>0&&x.nextDays>=30),
      cleared90:counts(g,x=>x.still90===0&&x.july>0),observed90:counts(g,x=>x.july>0&&x.nextDays>=90),
      applied:sum(g,'applied'),approved:sum(g,'approved'),previous:prior.length,
      subsequent:sum(g,'subsequentApplication'),repeatShare:per(prior,'subsequentApplication'),
      repeatFlag:sum(g,'repeat'),atLimit:sum(g,'atLimit'),limitedWithJuly:counts(g,x=>x.atLimit&&x.july),
      limitedWithZeroDraw:counts(g,x=>x.atLimit&&x.priorWithoutIssue),dynamic:dyn.length,dynamicK:counts(dyn,x=>x.league===K),refused:sum(dyn,'refused'),
      dynamicAugust:known.length,suspended:counts(known,x=>x.next==='Приостановлен'),
      up:counts(known,x=>x.next===K&&x.league===V),down:counts(known,x=>x.next===V&&x.league===K),
      fixed:g.length-dyn.length,medianDue:median(g,'due'),medianCash:median(g,'cash'),medianFund:median(g,'fund'),
      medianJuly:median(g,'july'),medianIncome:median(g,'income'),medianExpense:median(g,'expense'),
      medianFlow:median(g,'preFunding'),medianCommitted:median(g,'committed'),medianSponsors:median(g,'sponsors'),
      medianProjects:median(g,'projects'),medianTicket:median(g,'tickets'),medianRate:median(g,'currentPct')};
    add('clubYears',c);
    if(focus.includes(slot))add('focus',c);
  }
  for(const s of groups(strategy,x=>key(x.year,x.league,x.dynamic,x.human)).values()){
    const {year,league,dynamic,human}=s[0],targeted=s.filter(x=>x.push),missed=targeted.filter(x=>x.reached<x.cup);
    add('management',{year,league,dynamic,human,worlds:unique(s.map(x=>x.id)),clubs:s.length,
      ...bucket(s,['goalIntact','outcomeOK','costCheck','unlinked','reviews','slumpChecks','warnings','subsequent','recovered','ended','missed','followMismatch','impossible','calendarOff','actualOff','belowButKept','slumps','noReview','unnamed','silentTen','appointments',
        'actualHires','paidOk','early','sport','otherChanges','departedOnExpiry','openingChange','nonrenew','nonrenewOnOpening',
        'unnamedOpening','gamesActing','allActing','regular','renewals','renewDecisions','changes','courseOnly',
        'risks','cover','push','deadline','registration18','idle','changedAtEnd']),pushClubs:targeted.length,belowCup:missed.length,
      retained:sum(s,'retainedAfterSearch'),afterMiss:sum(missed,'changedAtEnd'),sameHead:counts(missed,x=>x.changedAtEnd&&x.sameCoach),
      placeMet:counts(missed,x=>x.rank<=x.target),unseenAugust:counts(s,x=>!x.augustObserved),
      highTurnover:counts(s,x=>x.early>1),mostChanges:Math.max(...s.map(x=>x.changes))});
  }
  for(const s of groups(strategy.filter(x=>!x.human),x=>key(x.slot,x.year,x.league)).values()){
    const {year,league,slot,name}=s[0];
    add('clubPlans',{year,league,slot,name,observations:s.length,fixed:s.filter(r=>!r.dynamic).length,dynamic:sum(s,'dynamic'),
      starts:unique(s.map(r=>r.original)),ends:unique(s.map(r=>r.after)),
      ...bucket(s,['reviews','warnings','recovered','early','nonrenew','push','idle','changedAtEnd','courseOnly','risks','cover'])});
  }
  for(const s of groups(allMarket.filter(x=>x.market&&x.asset==='игрок'),x=>key(x.year,x.league,x.scope,x.dynamic,x.human)).values()){
    const {year,league,scope,dynamic,human}=s[0],t=[...groups(s,'identity').values()].sort((a,b)=>b.length-a.length);
    const top=sum(t.slice(0,3),v=>v.length);
    const observed=strategy.filter(x=>x.year===year&&x.league===league&&x.human===human&&x.dynamic===dynamic);
    const traded=unique(s.map(x=>key(x.id,x.slot)));
    add('repeatMarket',{year,league,scope,dynamic,human,worlds:unique(observed.map(x=>x.id)),
      observed:observed.length,active:traded,incoming:s.length,primary:sum(s,'primary'),different:t.length,
      top,share:top/s.length,reversed30:counts(s,x=>x.back!==null&&x.back<=30),
      reversed90:counts(s,x=>x.back!==null&&x.back<=90),opening:counts(s,x=>x.type==='openingRoster'),created:counts(s,x=>x.type==='created')});
  }
  for(const s of groups(strategy,x=>key(x.year,x.league,x.dynamic,x.human)).values()){
    const {year,league,dynamic,human}=s[0];
    for(const scope of ['year','aug21']){
      if(d('repeatMarket').some(x=>x.year===year&&x.league===league&&x.dynamic===dynamic&&x.human===human&&x.scope===scope))continue;
      add('repeatMarket',{year,league,scope,dynamic,human,worlds:unique(s.map(x=>x.id)),observed:s.length,
        active:0,incoming:0,primary:0,different:0,top:0,share:null,reversed30:0,reversed90:0,opening:0,created:0});
    }
  }
  for(const s of groups(d('overlap'),x=>key(x.year,x.league,x.scope,x.leftMode+x.rightMode)).values()){
    const {year,league,scope}=s[0];
    const both=s.filter(x=>x.nLeft&&x.nRight),nonEmpty=s.filter(x=>!x.twoEmpty);
    add('similarity',{year,league,scope,mixedOrMode:['fixed','mixed','dynamic'][s[0].leftMode+s[0].rightMode],
      pairs:s.length,empty:sum(s,'twoEmpty'),nonEmpty:nonEmpty.length,both:both.length,score:per(nonEmpty,'jaccard'),bothScore:per(both,'jaccard')});
  }
  data.delete('overlap');
  for(const names of ['denied','gateReview','technical','feeIssues','anomalies','episodes17','observedPrefix','changes','appointments'])
    if(!d(names).length)csv(out,names,[],['id','year','slot']);
}
summarize();
for(const [k,v] of data)if(v.length)csv(out,k,v);
for(const [k,v] of data)console.log(k,v.length);
console.log('strategy',bucket(data.get('strategy'),['goalIntact','outcomeOK','costCheck','unlinked','missed','followMismatch','appointments','actualHires','paidOk','early','sport','noReview']));
