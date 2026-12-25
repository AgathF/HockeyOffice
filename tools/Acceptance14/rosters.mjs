import assert from 'node:assert/strict';
import {V,N,K,key,get,unique,ratio,pct,round,date,leagues,season,august,checkpoint} from './lib.mjs';
const ids=s=>new Set(s?s.split('|'):[]);
const drop=(a,b)=>a?[...a].filter(v=>!b.has(v)).length:0;
const focus=[56,57,60,67,75,81,83];
function state(x){
  return {t:+x[3],stage:+x[5],filed:+x[6],contracts:+x[7],places:+x[8],max:+x[9],
    goalies:+x[10],defenders:+x[11],forwards:+x[12],cap:+x[13],ceiling:+x[14],floor:+x[15],minimum:+x[16],relief:+x[17],
    exception:+x[18],carry:+x[19],payroll:+x[20],exempt:ids(x[21]),denial:x[22],cupCost:+x[23],cupLimit:+x[24],
    waivers:+x[25],reserveG:+x[26],returns:+x[27],summer:+x[28],summerCap:+x[29],summerLimit:+x[30],main:x[31]};
}
function codes(p){
  const flags=[];
  if(p.contracts>50)flags.push('contracts');
  if(p.stage===1){
    if(p.floor<p.minimum)flags.push('floor');
    if(p.cap>p.ceiling)flags.push('cap');
    if(p.places>p.max)flags.push('places');
  }else if(p.stage>1&&p.cupCost>p.cupLimit)flags.push('playoffCap');
  if(p.denial&&!flags.length)flags.push('registration');
  return flags.join(' ');
}
export function rosterAudit(id,clubs,points,find){
  const north=new Map(),domestic=new Map(),prev=new Map(),before=new Map(),medical=new Map();
  const issues=[],examples=[],returns=[],promotion=[],depth=new Map(),minimum=new Map(),episodes=[];
  const record=(y,t)=>get(north,key(y,t),()=>({id,year:y,slot:t,name:clubs.get(key(y,t))?.name,
    days:0,regular:0,playoff:0,gameDenial:0,sameRosterDenial:0,capGames:0,floorGames:0,placesGames:0,
    playoffCapGames:0,contractsGames:0,notFiled:0,offDenied:0,afterOnly:0,grace:0,
    minG:100,maxContracts:0,maxPlacesLimited:0,summerOver:0,maxRelief:0,maxCarry:0,maxOver:0,maxGap:0,
    irExit:0,ltirExit:0,ltirStart:0,recalls:0,returned:0,short:0,standby:0,ebugIce:0,gamesUnder2:0,
    regularDays:0,denialDays:0,maxStreak:0,exceptionDays:0,first:'',last:'',cupAlert:0,lateFix:0}));
  const read=(x,d,y)=>{
    if(x[0]==='medical'){
      const t=+x[2],r=record(y,t),old=medical.get(t),ir=ids(x[3]),calls=ids(x[4]);
      const cleared=drop(old?.ir,ir),added=old?drop(calls,old.calls):0;
      r.irExit+=cleared;r.recalls+=added;r.returned+=drop(old?.calls,calls);r.short+=+x[10];
      medical.set(t,{ir,calls,cleared,added});
    }else if(x[0]==='ebug'){
      const r=record(y,+x[2]);
      r.standby+=+x[3];r.ebugIce+=+x[4];
    }else if(x[0]==='roster'){
      const t=+x[2],r=get(depth,key(y,t),()=>({id,year:y,slot:t,league:x[3],samples:0,under2:0,shortD:0,shortF:0,minG:99,minD:99,minF:99,maxInjured:0}));
      r.samples++;r.under2+=Number(+x[9]<2);r.shortD+=Number(+x[10]<6);r.shortF+=Number(+x[11]<12);
      r.minG=Math.min(r.minG,+x[9]);r.minD=Math.min(r.minD,+x[10]);r.minF=Math.min(r.minF,+x[11]);
      r.maxInjured=Math.max(r.maxInjured,+x[22]);
    }else if(x[0]==='change'){
      const t=+x[2],old=clubs.get(key(y-1,t));
      promotion.push({id,date:date(d),slot:t,name:old?.name,from:x[3],to:x[4],oldParent:old?.parent,oldPlan:old?.plan});
    }else if(x[0]==='finalFloor'){
      const t=+x[3],period=+x[2];
      minimum.set(key(period,t),{closed:+x[4],interim:+x[5],capDays:+x[6],finalBase:+x[7],levy:+x[8]});
    }else if(x[0]==='audit14'&&x[2]==='domestic'){
      const t=+x[3],c=clubs.get(key(y,t)),m=find(d,t);
      const r=get(domestic,key(y,t),()=>({id,year:y,slot:t,name:c.name,league:x[4],games:0,overGames:0,underGames:0,
        daysOver:0,afterFiling:0,maxOver:0,openCap:+x[5],limit:+x[6],openingMin:+x[8],firstOverGame:'',
        filing:x[9],filedLoad:null,firstValid:'',bothEnds:0,firstOpponent:null,firstScore:'',firstFrom:'',maxMinimum:0}));
      const gap=+x[5]-x[6],short=+x[8]-x[7];
      // KhlRules41.Year turns over on 1 June. SeasonYear switches on 1 August.
      const current=date(d)<(y+1)+'-06-01';
      if(current)assert.equal(r.limit,+x[6]);
      else if(!r.juneLimit)Object.assign(r,{juneLimit:+x[6],juneLoad:+x[5]});
      r.maxMinimum=Math.max(r.maxMinimum,+x[8]);
      if(date(d)===r.filing)r.filedLoad=+x[5];
      if(current&&gap<=0&&r.openCap>r.limit)r.firstValid||=date(d);
      if(gap>0){r.daysOver++;r.afterFiling+=Number(current&&date(d)>=x[9]);r.maxOver=Math.max(r.maxOver,gap);}
      if(m&&m.stage>0){
        r.games++;r.underGames+=Number(short>0);
        if(gap>0){
          r.overGames++;r.bothEnds+=Number(r.lastCap>r.limit);
          if(!r.firstOverGame){
            r.firstOverGame=date(d);r.firstOpponent=m.home===t?m.away:m.home;r.firstFrom=checkpoint(points,d);
            r.firstScore=m.home===t?m.h+':'+m.a:m.a+':'+m.h;
          }
        }
      }
      if(current)r.mayLoad=+x[5];
      r.lastCap=+x[5];
    }else if(x[0]==='audit14'&&x[2]==='nhl'){
      const s=state(x),t=s.t;
      if(x[4]==='before'){assert(!before.has(t));before.set(t,s);return;}
      const r=record(y,t),p=before.get(t),m=find(d,t),old=prev.get(t),med=medical.get(t);
      const cal=date(d),reg=cal>=y+'-09-28'&&cal<=(y+1)+'-04-10';
      if(m)assert(p&&m.stage===p.stage,'NHL pre-game coverage '+d+'/'+t);
      if(p)assert(m,'Missing NHL game '+d+'/'+t);
      const left=drop(old?.exempt,s.exempt),start=old?drop(s.exempt,old.exempt):0;
      r.days++;r.ltirExit+=left;r.ltirStart+=start;
      r.maxContracts=Math.max(r.maxContracts,s.contracts,p?.contracts??0);
      r.maxRelief=Math.max(r.maxRelief,s.relief);r.maxCarry=Math.max(r.maxCarry,s.carry);
      r.exceptionDays+=Number(s.exception>0);
      if(s.summer&&s.summerCap>s.summerLimit)r.summerOver++;
      const official=m?.stage>0;
      if(reg){
        r.regularDays++;
        if(s.denial){
          r.denialDays++;
          if(!official)r.offDenied++;
          else if(!p.denial)r.afterOnly++;
        }else if(!official&&s.waivers&&codes({...s,stage:1}))r.grace++;
        if(s.max<100)r.maxPlacesLimited=Math.max(r.maxPlacesLimited,s.places);
      }
      const streak=reg && s.denial?(old?.streak??0)+1:0;
      let episode=old?.episode;
      if(!streak && episode){
        episode.closed=cal;
        episode.resolution=reg?'within':'end';
        episode=null;
      }else if(streak===1){
        episode={id,year:y,slot:t,name:r.name,opened:cal,from:checkpoint(points,d),days:0,
          openingFlags:codes({...s,stage:1}),gameFlags:'',priorRelief:old?.relief,relief:s.relief,priorCap:old?.cap,cap:s.cap,
          ceiling:s.ceiling,floor:s.floor,minimum:s.minimum,priorPlaces:old?.places,places:s.places,
          returned:s.returns,irExit:med.cleared,ltirExit:left,calls:med.added,pending:s.waivers,
          games:0,unchanged:0,firstGame:'',lastGame:'',closed:'',resolution:'open'};
        episodes.push(episode);
      }
      if(streak)episode.days++;
      if(cal>(y+1)+'-04-10'&&s.denial)r.cupAlert++;
      r.maxStreak=Math.max(r.maxStreak,streak);
      const detail={id,year:y,date:cal,slot:t,name:r.name,stage:p?.stage??-1,from:checkpoint(points,d),
        opponent:m?.box[t]?.opponent??(m?(m.home===t?m.away:m.home):null),contracts:(p??s).contracts,
        places:(p??s).places,maxPlaces:(p??s).max>100?null:(p??s).max,goalies:(p??s).goalies,
        reserveG:(p??s).reserveG,defenders:(p??s).defenders,forwards:(p??s).forwards,
        cap:(p??s).cap,ceiling:(p??s).ceiling,floor:(p??s).floor,minimum:(p??s).minimum,relief:(p??s).relief,
        carry:(p??s).carry,exception:(p??s).exception,filed:(p??s).filed,cupCost:p?.cupCost??null,cupLimit:p?.cupLimit??null,
        irExit:med.cleared,ltirExit:left,added:start,recalls:med.added,waivers:s.waivers,returns:s.returns,
        before:p?.denial??'',after:s.denial,afterCap:s.cap,afterCeiling:s.ceiling,afterFloor:s.floor,afterPlaces:s.places,
        result:m?(m.home===t?m.h+':'+m.a:m.a+':'+m.h):'',forfeit:m?.flag??null};
      if(official){
        const flags=codes(p);
        if(p.stage===1)r.regular++;else r.playoff++;
        r.minG=Math.min(r.minG,p.goalies);r.gamesUnder2+=Number(p.goalies<2);
        if(p.stage===1&&p.filed!==y)r.notFiled++;
        const same=p.main===s.main && p.cap===s.cap && p.ceiling===s.ceiling&&p.floor===s.floor&&p.places===s.places;
        if(flags && !m.flag){
          r.gameDenial++;r.sameRosterDenial+=Number(same&&!!s.denial&&p.stage===1);
          r.capGames+=Number(flags.includes('cap'));r.floorGames+=Number(flags.includes('floor'));
          r.placesGames+=Number(flags.includes('places'));r.playoffCapGames+=Number(flags.includes('playoffCap'));
          r.contractsGames+=Number(flags.includes('contracts'));
          if(p.stage===1){r.maxGap=Math.max(r.maxGap,p.minimum-p.floor);r.maxOver=Math.max(r.maxOver,p.cap-p.ceiling);}
          r.first||=cal;r.last=cal;
          if(p.stage===1&&episode){
            episode.games++;episode.unchanged+=+same;episode.firstGame||=cal;episode.lastGame=cal;
            episode.gameFlags=[...new Set((episode.gameFlags+' '+flags).trim().split(' '))].join(' ');
          }
          r.lateFix+=Number(p.stage===1&&!s.denial);
          issues.push({...detail,flags,unchanged:+same,episode:episode?.opened??'',confirmed:+(p.stage===1&&same&&!!p.denial&&!!s.denial)});
        }
      }
      if(focus.includes(t)&&(left||start||med.cleared||s.returns))returns.push({...detail,returns:s.returns});
      if((t===60&&d>=117&&d<=124)||(t===83&&d>=103&&d<=107)||(t===81&&d>=180&&d<=184)||
        (t===75&&d>=437&&d<=441)||(t===57&&d>=1153&&d<=1156)||([56,67].includes(t)&&d===861)||
        (t===56&&m&&(m.home===67||m.away===67)&&y===2028))examples.push(detail);
      prev.set(t,{exempt:s.exempt,cap:s.cap,places:s.places,relief:s.relief,streak,episode});before.delete(t);
    }
  };
  function finish(complete,end){
    assert.equal(before.size,0);
    const northern=[...north.values()].filter(r=>r.days>1);
    const byYear=[...domestic.values()];
    for(const r of byYear)Object.assign(r,minimum.get(key(r.year,r.slot))??{});
    for(const r of promotion){
      const y=+r.date.slice(0,4),t=r.slot,c=clubs.get(key(y,t)),l=domestic.get(key(y,t));
      Object.assign(r,{parent:c.parent,plan:c.plan,openCap:l?.openCap,limit:l?.limit});
    }
    const scoped=a=>a.map(r=>({...r,coverage:complete.includes(r.year)?'full':'partial'}));
    for(const r of northern)if(r.minG===100)r.minG=null;
    for(const r of [...northern,...issues,...episodes,...examples,...returns,...depth.values()])r.name=clubs.get(key(r.year,r.slot))?.name;
    return {nhl:scoped(northern),denied:issues,episodes,examples,returns,domestic:scoped(byYear),changes:promotion,
      depth:scoped([...depth.values()])};
  }
  return {read,finish};
}
