import assert from 'node:assert/strict';
import {V,N,K,season,key,sum,get,index,ratio,pct,round,date,leagues,groups,checkpoint} from './lib.mjs';
export function sport(id,clubs,points){
  const games=[],scheduled=[],table=[],facts=[],byDay=new Map(),lines=new Map(),teams=new Map(),stages=new Map();
  const anomalies=[],forfeits=[],health=new Map(),units=new Map();
  const find=(d,t)=>byDay.get(key(d,t));
  function read(x,d,year){
    if(x[0]==='game'){
      const league=x[2],stage=+x[3],home=+x[4],away=+x[5];
      const m={d,year,league,stage,home,away,h:+x[6],a:+x[7],flag:+x[8],xg:x[12]===''?null:+x[12],shots:+x[10],saves:+x[11],box:{}};
      games.push(m);
      for(const t of [home,away]){
        if(find(d,t))anomalies.push({id,date:date(d),league,slot:t,problem:'twoGames'});
        byDay.set(key(d,t),m);
      }
    }else if(x[0]==='technical'){
      const m=find(d,+x[6]);if(m)m.reason=x[4];
    }else if(x[0]==='audit14'&&x[2]==='box'){
      const t=+x[3],m=find(d,t);
      assert(m && m.stage===+x[5] && !m.box[t]);
      m.box[t]={t,opponent:+x[4],gf:+x[6],ga:+x[7],extra:+x[8],so:+x[9],pts:x[10]===''?null:+x[10],unit:+x[11],
        goalies:+x[12],personal:+x[13],shots:+x[14],saves:+x[15],against:+x[16],eligibleGoal:+x[17],eligibleSk:+x[18],
        regulation:x[19]===''?null:+x[19],detail:x[20]};
    }else if(x[0]==='audit14'&&x[2]==='plan'){
      scheduled.push({year:year-1,league:x[3],d:+x[4],home:+x[5],away:+x[6]});
    }else if(x[0]==='table'){
      table.push({id,year:+x[2],league:x[3],rank:+x[4],slot:+x[5],played:+x[6],wins:+x[7],gf:+x[8],ga:+x[9],points:+x[10]});
    }else if(x[0]==='season'){
      facts.push({id,year:+x[2],league:x[3],planned:+x[4],archives:+x[5],champion:+x[6],clubs:+x[7],archiveCount:+x[8]});
    }else if(x[0]==='ice'){
      const r=get(lines,key(x[2],x[3],x[4]),()=>({goals:0,saves:0,shots:0,against:0,seconds:0,young:0,unknown:0,people:0}));
      r.goals+=+x[10];r.saves+=+x[13];r.shots+=+x[12];r.against+=+x[14];r.seconds+=+x[9];
      if(+x[6]>0&&+x[6]<=22)r.young+=+x[9];if(!+x[6])r.unknown+=+x[9];r.people++;
    }else if(x[0]==='audit14'&&x[2]==='injury'){
      const league=clubs.get(key(year,x[3]))?.league??'нет привязки';
      const r=get(health,key(year,league),()=>({id,year,league,injuries:0,days:0,long:0,goalies:0,warmup:0}));
      r.injuries++;r.days+=+x[4];r.long+=Number(+x[4]>=24);r.goalies+=Number(x[5]==='Вратарь');
      r.warmup+=Number(x[6]==='Разминка НХЛ');
    }
  }
  function finish(complete){
    const stagesResult=[],allFacts=[],scheduleKeys=new Set(),actualKeys=new Set();
    const gameKey=g=>key(g.d,g.home,g.away);
    const failed=(m,problem,slot,expected,actual)=>{
      anomalies.push({id,year:m.year,league:m.league,date:date(m.d),stage:m.stage,home:m.home,away:m.away,
        slot,problem,expected,actual,from:checkpoint(points,m.d)});
    };
    for(const m of scheduled){assert(!scheduleKeys.has(gameKey(m)));scheduleKeys.add(gameKey(m));}
    for(const m of games){
      const {d,year,league,stage,home,away,h,a,flag}=m;
      const p=m.box[home],q=m.box[away];
      assert(p&&q&&p.opponent===away&&q.opponent===home&&p.gf===h&&q.gf===a&&q.ga===h&&p.ga===a);
      const full=complete.includes(year);
      if(stage===1&&full){
        if(!scheduleKeys.has(gameKey(m)))failed(m,'unexpectedFixture',home);
        actualKeys.add(gameKey(m));
      }
      if(flag){
        const loser=h===a?-1:h<a?home:away;
        const b=m.box[loser];
        forfeits.push({id,year,league,date:date(d),from:checkpoint(points,d),stage,home,away,h,a,loser,
          name:clubs.get(key(year,loser))?.name,goalies:b?.eligibleGoal,skaters:b?.eligibleSk,
          reason:m.reason||'не указана',shootout:p.so});
      }
      const s=Math.min(stage,2);
      const z=get(stages,key(year,league,s),()=>({id,year,league,stage:s,coverage:full?'full':'partial',games:0,played:0,
        technical:0,goals:0,personal:0,homeWins:0,extra:0,shootouts:0,shots:0,measured:0,measuredGoals:0,saves:0,against:0,
        emptyNetOrOther:0,xgGames:0,xg:0,shortGoalies:0,shortSkaters:0,badScores:0,badPoints:0,badShots:0,
        simpleExtra:0,fullExtra:0,goalieOnlyShots:0,noGoalie:0}));
      z.games++;
      // VHL retains Extra, not a separate shootout flag. An awarded goal has no personal credit.
      const so=league===V?Number(p.extra===1&&h+a===p.personal+q.personal+1):p.so;
      const measured=p.shots+q.shots>0;
      if(flag)z.technical++;
      else{
        z.played++;z.goals+=h+a;z.personal+=p.personal+q.personal;z.homeWins+=Number(h>a);
        z.extra+=p.extra;z.shootouts+=so;z.saves+=p.saves+q.saves;z.against+=p.against+q.against;
        if(league===V&&!measured){z.simpleExtra+=p.extra;z.goalieOnlyShots+=p.saves+q.saves+p.against+q.against;}
        else z.fullExtra+=p.extra;
        z.emptyNetOrOther+=p.personal+q.personal-p.against-q.against;
        if(measured){z.shots+=p.shots+q.shots;z.measured++;z.measuredGoals+=p.personal+q.personal;}
        if(m.xg!==null){z.xgGames++;z.xg+=m.xg;}
        if(h===a)failed(m,'tie',home);
        if(so&&(!p.extra||stage>=2))failed(m,'shootoutStage',home);
        if(p.regulation!==null&&p.extra!==Number(p.regulation===q.regulation))failed(m,'regulationTie',home);
        assert.equal(m.shots,p.shots+q.shots);assert.equal(m.saves,p.saves+q.saves);
      }
      for(const b of [p,q]){
        const opp=b===p?q:p, won=b.gf>b.ga;
        const pts=won?2:flag?0:b.extra?1:0;
        if(!flag){
          if(stage>0){
            const sk=b.unit-b.goalies;
            const r=get(units,key(year,b.t),()=>({id,year,league,slot:b.t,name:clubs.get(key(year,b.t)).name,
              coverage:full?'full':'partial',games:0,regular:0,measured:0,under18:0,under15:0,under12:0,
              under18Detailed:0,none:0,one:0,missing:0,minSkaters:Infinity}));
            r.games++;r.regular+=+(stage===1);r.measured+=+measured;
            assert(b.unit,'Missing match lineup '+key(id,d,b.t));
            r.under18+=+(sk<18);r.under15+=+(sk<15);r.under12+=+(sk<12);
            r.under18Detailed+=+(measured&&sk<18);
            r.none+=+(b.goalies===0);r.one+=+(b.goalies===1);
            if(sk<r.minSkaters)Object.assign(r,{minSkaters:sk,from:checkpoint(points,d),date:date(d),opponent:b.opponent,
              goalies:b.goalies,score:b.gf+':'+b.ga,detail:+measured});
          }
          if(b.unit){
            z.shortGoalies+=Number(b.goalies<2&&(league!==V||measured));z.shortSkaters+=Number(b.unit-b.goalies<18);
            z.noGoalie+=Number(b.goalies===0);
            if(b.gf!==b.personal+(won?so:0)){failed(m,'score',b.t,b.gf,b.personal+(won?so:0));z.badScores++;}
            if(measured&&b.shots!==b.personal+opp.saves){failed(m,'shots',b.t,b.personal+opp.saves,b.shots);z.badShots++;}
          }
          if(b.pts!==null&&pts!==b.pts){failed(m,'points',b.t,pts,b.pts);z.badPoints++;}
        }
        if(stage===1&&full){
          const r=get(teams,key(year,league,b.t),()=>({played:0,wins:0,gf:0,ga:0,points:0}));
          r.played++;r.wins+=+won;r.gf+=b.gf;r.ga+=b.ga;r.points+=pts;
        }
      }
    }
    for(const g of scheduled)if(!actualKeys.has(gameKey(g)))failed({...g,stage:1},'missingFixture',g.home);
    for(const t of table){
      const calc=teams.get(key(t.year,t.league,t.slot));
      t.name=clubs.get(key(t.year,t.slot))?.name;
      t.differences=['played','wins','gf','ga','points'].filter(k=>t[k]!==calc?.[k]).join(' ');
    }
    for(const f of facts){
      const {year:y,league:l}=f;
      const tableRows=table.filter(t=>t.year===y&&t.league===l);
      const playoff=games.filter(m=>m.league===l&&m.year===y&&m.stage>=2);
      let bracketDiff=0,series=0,prior=null;
      // In an 8–15 team KHL the first round starts at stage 3.
      const first=l===K&&tableRows.length<16?3:2;
      if(playoff.some(m=>m.stage<first||m.stage>5))bracketDiff++;
      const participants=new Set([...clubs.values()].filter(c=>c.year===y&&c.league===l).map(c=>c.slot));
      for(let stage=first;stage<=5;stage++){
        const pairs=groups(playoff.filter(m=>m.stage===stage),m=>key(Math.min(m.home,m.away),Math.max(m.home,m.away)));
        const entrants=new Set(),winners=new Set();
        if(pairs.size!==2**(5-stage))bracketDiff++;
        series+=pairs.size;
        for(const games of pairs.values()){
          const a=games[0].home,b=games[0].away,score=new Map([[a,0],[b,0]]);
          for(const t of [a,b]){
            if(entrants.has(t)||prior&&!prior.has(t))bracketDiff++;
            entrants.add(t);
          }
          for(const m of games){
            if(l===N&&m.flag&&m.h===0&&m.a===0){
              const next=games[games.indexOf(m)+1];
              if(!next||next.d!==m.d+1||next.h===next.a)bracketDiff++;
              continue;
            }
            if(score.get(a)>=4||score.get(b)>=4||m.h===m.a)bracketDiff++;
            const t=m.h>m.a?m.home:m.away;
            score.set(t,score.get(t)+1);
          }
          if(Math.max(...score.values())!==4)bracketDiff++;
          winners.add(score.get(a)>score.get(b)?a:b);
        }
        prior=winners;
      }
      if(!prior.has(f.champion))bracketDiff++;
      const final=playoff.filter(m=>m.stage===5);
      const wins=final.filter(m=>(m.h>m.a?m.home:m.away)===f.champion).length;
      const reg=stages.get(key(y,l,1));
      const planned=scheduled.filter(m=>m.league===l&&m.year===y);
      const each=l===K?34:l===N?42:participants.size-1;
      const memberDiff=tableRows.filter(r=>!participants.has(r.slot)).length+
        [...participants].filter(t=>!tableRows.some(r=>r.slot===t)||planned.filter(m=>m.home===t).length!==each||
          planned.filter(m=>m.away===t).length!==each).length+
        playoff.filter(m=>!participants.has(m.home)||!participants.has(m.away)).length;
      const pairDiff=l===V?planned.length-new Set(planned.map(m=>key(m.home,m.away))).size:0;
      const result={...f,memberDiff,pairDiff,winner:clubs.get(key(y,f.champion))?.name,calendar:planned.length,regular:reg?.games,
        calendarDiff:planned.filter(m=>!actualKeys.has(gameKey(m))).length,
        tableDiff:tableRows.filter(r=>r.differences).length,playoffs:playoff.length,series,bracketDiff,final:final.length,championWins:wins};
      result.ok=Number(result.calendar===f.planned&&result.regular===f.planned&&!result.calendarDiff&&
        !result.memberDiff&&!result.pairDiff&&!result.tableDiff&&!result.bracketDiff&&f.archives===1&&f.archiveCount===y-2025&&tableRows.length===f.clubs&&wins===4);
      allFacts.push(result);
    }
    for(const [k,r] of stages){
      const t=lines.get(k);
      stagesResult.push({...r,xg:round(r.xg,3),goalsPerGame:round(ratio(r.goals,r.played)),shotsPerGame:round(ratio(r.shots,r.measured)),
        shotPct:pct(r.measuredGoals,r.shots),savePct:pct(r.saves,r.saves+r.against),
        extraPct:pct(r.extra,r.played),shootoutPct:pct(r.shootouts,r.league===V?r.measured:r.played),homePct:pct(r.homeWins,r.played),
        statsGoalsDiff:t?t.goals-r.personal:null,statsShotsDiff:t?t.shots-r.shots:null,statsSavesDiff:t?t.saves-r.saves:null,
        statsAgainstDiff:t?t.against-r.against:null,minutes:t?round(t.seconds/60):null,u22Minutes:t?round(t.young/60):null,
        u22Pct:t?pct(t.young,t.seconds):null,ageUnknownMinutes:t?round(t.unknown/60):null});
    }
    return {sports:stagesResult,units:[...units.values()],tables:table,seasons:allFacts,forfeits,anomalies,injuries:[...health.values()],
      matches:games.length,official:games.filter(m=>m.stage>0).length};
  }
  return {read,finish,find};
}
