// Event-level data stay local. The public tables contain counts and league totals.
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {csv,groups,sum,unique,key,round,mean} from '../Acceptance14/lib.mjs';
import {json,digest,read} from '../RC12Checks/store.mjs';
const [base,candidate,dest]=process.argv.slice(2).map(p=>resolve(p));
const deals=['обмен','переход','свободный агент'],worlds=[],choice=[],players=[];
for(const [release,dir] of [[16,base],[17,candidate]]){
  const paths=json(join(dir,'short.json'));
  for(const {id:seed,path,hash,log} of paths.slice(0,8)){
    assert.equal(digest(join(path,'observed.csv')),hash);
    assert.equal(digest(join(path,'local.csv')),log);
    const lines=read(join(path,'observed.csv')).trim().split(/\r?\n/).map(x=>x.split(';'));
    const all=k=>lines.filter(x=>x[0]===k);
    const origin=new Map(all('origin').map(x=>[x[2],x]));
    const names=new Map(all('name').map(x=>[x[3],+x[2]]));
    const khl=t=>t>=1&&t<=21;
    const raw=read(join(path,'local.csv')).trim().split(/\r?\n/);
    const pick=raw.filter(x=>khl(names.get(x.split(' · ')[1])) && x.includes(' · выбор '));
    let sampled=0,withOther=0,near=0,runnerUp=0,stay=0,hold=0;
    for(const s of pick){
      const [f,rest='']=s.split(' · альтернативы ');
      const rating=x=>Number(x.match(/\((-?\d+\.?\d*)\) · /)?.[1]);
      const best=rating(f);
      if(!Number.isFinite(best))continue;
      sampled++;
      if(/ · выбор (состав|ждать) /.test(f)){stay++;continue;}
      const others=rest.split(' / ').filter(x=>! /^(состав|ждать) /.test(x)).map(rating).filter(Number.isFinite);
      if(others.length)withOther++;
      if(others.some(x=>Math.abs(best-x)<=1.0))near++;
      if(Math.max(...others)>best)runnerUp++;
      if(rest.split(' / ').some(x=>/^(состав|ждать) /.test(x)&&rating(x)>best))hold++;
    }
    const tx=all('deal').filter(x=>khl(+x[5])&&deals.includes(x[4]));
    const bids=all('bid').filter(x=>khl(+x[2]));
    const distinct=[...groups(bids,x=>key(x[2],x[3],x[4],x[5],x[6],x[7])).values()].map(a=>a[0]);
    const hired=distinct.filter(x=>tx.some(t=>t[5]===x[2]&&t[7]===x[3]&&+t[1]>=+x[1]&&t[4]==='свободный агент'));
    const open=distinct.filter(x=>+x[7]>21&&!hired.includes(x));
    choice.push({release,seed,logged:pick.length,sampled,stayOrWait:stay,alternative:withOther,withinOne:near,
      belowOther:runnerUp,belowHold:hold,quoted:distinct.length,signed:hired.length,pending:open.length,
      expiredOrLost:distinct.length-hired.length-open.length});
    const trades=tx.filter(x=>x[4]==='обмен');
    const paired=trades.filter(x=>origin.has(x[7])&&origin.has(x[8]));
    const diff=x=>origin.get(x[7])[5]-origin.get(x[8])[5];
    const downgraded=paired.filter(x=>diff(x)<0&&+x[9]>0&&x[22]-x[21]>0);
    for(const x of tx){
      const p=origin.get(x[7]),q=origin.get(x[8]);
      players.push({release,seed,id:x[7],to:+x[5],salary:+x[10],fee:+x[9],payroll:+x[22]-x[21],forecast:+x[18],
        cash:+x[16]-x[15],goalie:p?.[3]==='Вратарь',exchange:x[4]==='обмен',samePosition:q&&q[3]===p?.[3],
        negative: +x[18]<0,sign:+x[11]});
    }
    worlds.push({release,seed,acquired:tx.length,trades:trades.length,comparable:paired.length,
      lowerRatedPaidMore:downgraded.length,noRatingGain:paired.filter(x=>diff(x)<=0).length,
      samePosition:paired.filter(x=>origin.get(x[7])[3]===origin.get(x[8])[3]).length,
      postNegative:tx.filter(x=>+x[18]<0).length,worseNegative:tx.filter(x=>+x[18]<Math.min(0,+x[17])).length,
      feesM:sum(tx,x=>Math.max(0,+x[9])),cashChange:sum(tx,x=>+x[16]-x[15]),payChange:sum(tx,x=>+x[22]-x[21]),
      signingM:sum(tx,x=>+x[11]),futureChange:sum(tx,x=>+x[24]-x[23])});
  }
}
csv(dest,'selection',choice);
csv(dest,'marketCost',worlds);
const popular=[];
for(const a of groups(players,x=>key(x.release,x.id)).values()){
  if(unique(a.map(x=>x.seed))<2)continue;
  const {release,id,goalie}=a[0];
  popular.push({release,id,goalie,worlds:unique(a.map(x=>x.seed)),clubs:unique(a.map(x=>x.to)),rows:a.length,
    meanFeeM:mean(a,'fee'),meanWageM:mean(a,'salary'),meanPayrollChange:mean(a,'payroll'),negative:a.filter(x=>x.negative).length});
}
csv(dest,'frequent',popular);
for(const data of [choice,worlds])for(const [version,list] of groups(data,'release'))
  console.log(version,Object.fromEntries(Object.keys(list[0]).slice(2).map(k=>[k,sum(list,k)])));
