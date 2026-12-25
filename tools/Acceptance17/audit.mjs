import assert from 'node:assert/strict';
import {get,key,season,august,date,K,V,N} from '../Acceptance14/lib.mjs';

export function checkMembers(list){
  assert.deepEqual(list.map(t=>t.slot).sort((a,b)=>a-b),Array.from({length:84},(_,i)=>i),'membership IDs');
  for(const t of list)assert(t.slot>=52?t.league===N:[K,V,'Приостановлен'].includes(t.league),'membership assignment');
  const n=l=>list.filter(t=>t.league===l).length;
  assert(n(K)>=8&&n(K)<=24&&n(V)>=16&&n(N)===32,'league size');
}
export function checkSheet(r){
  if(r.flag)return r.size||r.used||![0,5].includes(r.gf)||![0,5].includes(r.ga)||r.gf+r.ga>5?'technical-sheet':'';
  if(r.suspended)return 'suspended';
  if(!r.used||!r.usedGoalies)return 'no-keeper';
  if(r.simple&&(r.goalies!==1||r.gf!==r.goals||r.ga!==r.against||r.size<16))return 'lower-totals';
  if(r.league===N&&r.stage>0&&r.unchanged&&!r.newPlayers&&r.before&&r.before===r.after)return 'denied-both';
  return '';
}
export function posting(fund,type,amount,peer){
  assert(Number.isSafeInteger(amount)&&amount!==0);
  if(type==='seed')assert(!fund.seed&&amount===500000000,'opening reserve');
  else {
    assert(fund.seed===500000000);
    if(type==='league')assert(peer>0&&amount===Math.floor((amount+peer)*15/100),'15% levy');
    else assert(['issue16','floor16','return16'].includes(type)&&amount===-peer&&(type==='issue16'?amount<0:amount>0),'fund cash link');
  }
  fund[type]=(fund[type]??0)+amount;
  fund.cash+=amount;
  if(type==='issue16'||type==='return16')fund.body-=amount;
  assert(fund.cash>=0&&fund.body>=0,'fund conservation');
}
export function audit(id,plan,clubs){
  const money=new Map(),fund={cash:0,body:0},balances=[],hearing=[],requests=new Map(),hired=[],moves=[],gates=[],membership=[],byDay=new Map();
  const board=[], additions=new Map();
  const linked=new Set(),paid=new Map(),issued=new Map(),episodes=[],exposures=new Map(),prior=new Map();
  let dayCount=0,allGates=0,subtotals=0,postings=0;
  function account(y,t){
    return get(money,key(y,t),()=>({id,year:y,slot:t,oldest:-1,peakAge:-1,investment:0,staff:0,travel:0,arrearsPaid:0,
      days30:0,days90:0,relapses:0,recoveries:0,maxAcrossBoundary:0,issued:0,returned:0,fines:0,held:0}));
  }
  function read(x,d,y){
    if(x[0]==='cash'){
      const t=+x[2],q=account(y,t),s=prior.get(t)??{streak:0,cures:0};
      q.cash=+x[7];q.unpaid=+x[9];q.scale=+x[5];
      if(q.unpaid){
        if(!s.streak){
          if(s.cures)q.relapses++;
          s.current={id,slot:t,started:date(d),startSeason:y,relapse:+(s.cures>0),through:date(d),days:0,peak:0,cleared:''};
          episodes.push(s.current);
        }
        s.streak++;s.current.days++;s.current.through=date(d);
        s.current.peak=Math.max(s.current.peak,q.unpaid/q.scale);
      }else if(s.streak){
        s.cures++;q.recoveries++;s.current.cleared=date(d);s.streak=0;
      }
      q.days30+=+(s.streak>=30);q.days90+=+(s.streak>=90);
      q.maxAcrossBoundary=Math.max(q.maxAcrossBoundary,s.streak);
      q.tail=s.streak;prior.set(t,s);
      return;
    }
    if(x[0]==='game'){
      for(const [t,o,gf,ga] of [[+x[4],+x[5],+x[6],+x[7]],[+x[5],+x[4],+x[7],+x[6]]]){
        const k=key(d,t);
        assert(!byDay.has(k),'duplicate game');
        byDay.set(k,{opponent:o,league:x[2],stage:+x[3],gf,ga,flag:+x[8]});subtotals++;
      }
      return;
    }
    if(x[0]!=='audit17')return;
    const t=+x[3];
    switch(x[2]){
      case 'money':{
        const q=account(y,t);
        assert.equal(q.unpaid>0,+x[4]>=0,'age / wage balance');
        q.peakAge=Math.max(q.peakAge,+x[4]);q.oldest=+x[4];
        q.fundDebt=+x[5];q.pastFund=+x[6];q.investment+=+x[7];q.staff+=+x[8];q.travel+=+x[9];
        q.arrearsPaid+=+x[10];q.transport=+x[11];q.camp=+x[12];q.farm=+x[13];
        break;
      }
      case 'posting':{
        assert(!linked.has(x[3]),'duplicate fund posting');linked.add(x[3]);postings++;
        const valueDay=+x[4],slot=+x[5],type=x[6],amount=+x[7];
        posting(fund,type,amount,+x[8]);
        if(type!=='seed'){
          const q=account(season(valueDay),slot);
          if(type==='issue16'){q.issued-=amount;issued.set(key(slot,x[9],valueDay),-amount);}
          if(type==='return16')q.returned+=amount;
          if(type==='floor16')q.fines+=amount;
          if(type==='league')q.held+=amount;
        }
        break;
      }
      case 'flow':
        if(x[14]){
          const k=key(t,x[14],x[4]);
          paid.set(k,(paid.get(k)??0)+Number(x[7]));
        }
        break;
      case 'request':{
        const year=+x[4],k=key(t,year),r={id,year,slot:t,askedDay:+x[5],decision:+x[6],due:+x[7],released:+x[8],
          ask:+x[9],gap:+x[10],backing:+x[11],approved:+x[12],held:+x[13],issued:+x[14],body:+x[15],repeat:+x[16]};
        if(requests.has(k))assert.equal(requests.get(k).askedDay,r.askedDay,'second application');
        requests.set(k,r);
        assert(r.approved<=Math.min(r.gap,r.ask,250000000)&&r.approved>=r.issued+r.held,'loan bound');
        assert([...requests.values()].filter(p=>p.slot===t&&p.year<=year&&p.year>year-4&&p.approved>0).length<=2,'loan window');
        break;
      }
      case 'fund':{
        assert.equal(d,dayCount++,'fund day');
        assert.equal(+x[3],fund.cash);assert.equal(+x[6],fund.body);
        assert(+x[4]>=0&&+x[5]>=0&&+x[4]+Number(x[5])===fund.cash);
        if(d===0||d===august(y)||d+1===august(y+1)||+x[4]||balances.at(-1)?.postings!==postings)
          balances.push({id,date:date(d),year:y,postings,...fund,reserved:+x[4],free:+x[5]});
        break;
      }
      case 'member':
        membership.push({id,year:y,slot:t,name:x[4],league:x[5],cash:+x[6],bank:+x[7],overdue:+x[8],fund:+x[9],accrued:+x[10],key:+x[11]});
        break;
      case 'hearing':{
        const stage=+x[4];
        assert.equal(date(d),(y+1)+['','-01-15','-03-01','-03-15','-04-15'][stage]);
        hearing.push({id,year:y,slot:t,stage,rank:+x[5],arrears:+x[6],plan:+x[7],funds:+x[8],lower:+x[9],
          ready:+x[10],offered:+x[11],principal:x[12],past:x[13],ok:x[14],crisis:x[15],next:x[16],decision:x[17]});
        break;
      }
      case 'gate':{
        const k=key(d,t),g=byDay.get(k);
        assert(g&&g.stage===+x[4]&&g.flag===+x[5]&&g.gf===+x[17]&&g.ga===+x[18],'protocol side');
        byDay.delete(k);allGates++;
        const r={id,year:y,date:date(d),slot:t,...g,simple:+x[6],before:x[7],after:x[8],unchanged:+x[9],newPlayers:+x[10],
          size:+x[11],used:+x[12],goalies:+x[13],usedGoalies:+x[14],goals:+x[15],against:+x[16],
          suspended:clubs.get(key(y,t))?.league==='Приостановлен'};
        r.problem=x[19]||checkSheet(r);
        if(r.problem||r.flag||r.before||r.newPlayers||r.suspended)gates.push(r);
        break;
      }
      case 'decision':
        board.push({id,slot:t,year:+x[4],number:+x[5],day:+x[6],fixed:+x[7],target:+x[8],cup:+x[9],from:x[10],to:x[11],
          trigger:x[12],verdict:x[13],due:+x[14],dueGames:+x[15],required:+x[16],games:+x[17],points:+x[18],
          coach:x[19],action:x[20],amount:+x[21],why:x[22],horizon:+x[23],failures:+x[24],crisis:+x[25],cut:+x[26],original:x[27]});
        break;
      case 'addition':
        additions.set(key(t,x[4],x[6]),{id,slot:t,year:+x[4],day:+x[5],ref:x[6],player:x[7],purpose:x[8],plan:x[9],
          cost:+x[10],annual:+x[11],available:+x[12],starts:+x[13],minutes:+x[14],played:+x[15],points:+x[16],role:x[17]});
        break;
      case 'plan':
        hired.push({id,year:y,day:d,slot:t,league:x[4],from:x[5],to:x[6],since:+x[8],review:+x[9],warning:+x[11],
          played:+x[12],points:+x[13],renew:+x[14],old:x[15],coach:x[16],oldUntil:+x[17],until:+x[18],salary:+x[19]});
        break;
      case 'move':{
        const m={id,year:season(t),day:t,ref:x[4],kind:x[5],buyer:+x[6],seller:+x[7],player:x[8],other:x[9],
          fee:+x[10],wage:+x[11],end:+x[12],sign:+x[13],cashDelta:+x[15]-x[14],futureDelta:+x[21]-x[20]};
        moves.push(m);exposures.set(x[4],m);
        break;
      }
      case 'asset':{
        const m=exposures.get(x[3]);assert(m);
        (m.extra??=[]).push({player:x[4],type:x[5],reverse:+x[6]});break;
      }
    }
  }
  function finish(complete,end){
    assert.equal(dayCount,end+1);assert.equal(allGates,subtotals);assert.equal(byDay.size,0);
    assert.deepEqual(paid,issued,'fund amounts must be paid to salaries on issue day');
    for(const y of [...new Set(membership.map(x=>x.year))]){
      const list=membership.filter(r=>r.year===y);
      checkMembers(list);
      for(const r of list){
        assert.equal(clubs.get(key(y,r.slot)).league,r.league);
        const prev=membership.find(p=>p.year===y-1&&p.slot===r.slot);
        if(!prev)continue;
        assert.equal(prev.key,r.key);
        if(!plan.dynamic)assert.equal(prev.league,r.league,'fixed membership');
      }
      if(complete.includes(y))for(let stage=1;stage<=4;stage++){
        const cases=hearing.filter(r=>r.year===y&&r.stage===stage);
        assert.equal(cases.length,52);assert.equal(new Set(cases.map(x=>x.slot)).size,52);
      }
    }
    const credit=[...money.values()].filter(r=>r.year<2030).map(q=>{
      const {scale,cash,unpaid,farm,...r}=q;
      assert(scale);
      for(const k of ['investment','staff','travel','arrearsPaid'])r[k]/=scale;
      const asks=[...requests.values()].filter(x=>x.slot===r.slot&&x.year===r.year);
      return {...r,applications:asks.length,repeat:asks.filter(x=>x.repeat).length,approvals:asks.filter(x=>x.approved>0).length,
        dynamic:plan.dynamic,human:+(+plan.slot===r.slot),complete:+complete.includes(r.year)};
    });
    return {board,additions:[...additions.values()],credit,balances,hearing,requests:[...requests.values()],episodes17:episodes,gates,decisions17:hired,moves17:moves,
      openings17:membership,coverage17:{id,allGates,days:dayCount,postings,targeted:issued.size,issues:gates.filter(r=>r.problem).length}};
  }
  return {read,finish};
}
