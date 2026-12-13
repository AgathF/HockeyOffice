// G31.1. No legacy rating, age, status, draft rank, salary, 2026/27 feature or tuning data.
import assert from 'node:assert/strict';
import {sorted,sum,idx,row,cmp,checkDate,dated,cut} from './util.mjs';
export const rules=[
 ['faceoff','wins','draws',1,'Победы на точке без поправки на соперника и зону'],
 ['passing','assists','volume',1,'Голевые передачи зависят от реализации партнёра'],
 ['shot_block','blocks','volume',1,'Блоки зависят от владения соперника'],
 ['aggression','hits','volume',1,'Частота силовых приёмов зависит от роли'],
 ['discipline','penalized','volume',-1,'Матчи с личным штрафом, без оценки вынужденности'],
 ['stick_check','takeaways','volume',1,'Отборы без разметки конкретного действия клюшкой'],
 ['anticipation','intercepts','volume',1,'Перехваты зависят от доступных линий паса'],
 ['shootout','successful','attempts',1,'Реализация серии, промах входит в знаменатель'],
 ['g_shootout','successful','attempts',1,'Доля отражённых в створ в послематчевых сериях. Промахи и штрафные броски исключены']
].map(([key,num,den,sign,basis])=>({key,num,den,sign,basis}));
export const klass=p=>p.game_position==='G'?'G':'S';
export const scales={
 // unit, min sample, added exposure, scale
 seconds:[1800,18000,12],games:[3,20,12],draws:[8,100,100],attempts:[2,18,40]
};
export const parameters=rules.flatMap(rule=>(rule.den==='volume'?['seconds','games']:[rule.den]).map(unit=>{
 let [min,k,scale]=scales[unit];
 return {...rule,unit,min,k,scale,centre:75,limit:15,origin:'design_G31.1_no_fit',available_through:'2026-07-31'}
}));
export const history='https://www.khl.ru/news/2025/07/30/548914.html';
const isGame=x=>x.feed==='protocol'||x.feed==='club';
export function validateInput(input,people){
 idx(input,x=>x.rec_id);
 const appearances=[],pair=new Map(),events=new Map(),archives=new Set();
 for(let x of input){
  checkDate(x,'archive');assert.equal(x.source_season,'2025/26');assert.match(x.reference,/^https:\/\//);
  let sources={
   protocol:['KHL VHL MHL',/^https:\/\/(text\.khl\.ru\/clubs|text\.mhl\.khl\.ru|online\.vhlru\.ru\/online)\/\d+\.html$/],
   club:['KHL',/^https:\/\/hawk\.ru\/match-center\/\d+\/$/],
   K25:['KHL',/sport-express\.ru\/hockey\/L\/khl\/2025-2026\/statistic\/players\/\?stage=main$/],
   S25:['VHL',/vhlru\.ru\/stats\/players\/1374\/$/],
   M25:['MHL',/^https:\/\/mhl\.khl\.ru\/stat\/players\/1371\/(skaters|defenses|all|forwards)\/\d+\/$/],
   SM:['MHL',/championat\.com\/hockey\/_mhl\/tournament\/6730\/statistic\/player\/goalpass\/$/],
   A25:['AHL',/eliteprospects\.com\/league\/ahl\/stats\/2025-2026(\?page=\d+)?$/],
   career:['KHL',/www\.khl\.ru\/news\/2026\/07\/22\/563794\.html$/]
  };sources.series=sources.protocol;
  const [leagues,rx]=sources[x.feed];assert(leagues.split(' ').includes(x.league));assert.match(x.reference,rx);
  assert.equal(x.precision,isGame(x)||['series','career'].includes(x.feed)?'day':'season');
  if(x.feed==='career')assert.equal(x.observed_on,'2026-07-22');
  else if(x.observed_on)assert(x.observed_on>='2025-09-01'&&x.observed_on<='2026-06-30');
  assert(['D','F','G','U'].includes(x.role));
  if(x.player_id){
   let p=people.get(x.player_id);assert(p&&p.action==='REVIEW',x.player_id);assert.equal(x.role,p.game_position);
   if(isGame(x))appearances.push(x);
   if(!x.observed_on){const k=x.player_id+'|'+x.feed;assert(!archives.has(k));archives.add(k)}
  }
  for(let k of 'games seconds goals assists shots saves minor blocks hits draws wins takeaways intercepts attempts successful misses penalized'.split(' ')){
   if(x[k]==='')continue;
   assert(/^\d+(\.5)?$/.test(x[k])&&Number.isInteger(+x[k]*(k==='seconds'&&x.role==='G'?2:1)),x.rec_id+' '+k);
  }
  assert(+x.wins<=+x.draws&&+x.successful<=+x.attempts&&+x.saves<=+x.shots&&(x.shots===''||+x.goals<=+x.shots)&&+x.penalized<=+x.games,x.rec_id);
  if(isGame(x)||x.feed==='series'){
   if(!events.has(x.event))events.set(x.event,[x.observed_on,x.reference,x.league]);
   assert.deepEqual(events.get(x.event),[x.observed_on,x.reference,x.league]);
  }
  if(isGame(x)){
   assert.equal(x.games,'1');assert(x.league==='MHL'||+x.seconds>0&&+x.seconds<=4*3600);
   if(x.role!=='G')assert(x.draws!==''&&x.wins!=='');
  }else if(x.feed==='series'){
   assert.equal(x.attempts,'1');assert(['0','1'].includes(x.misses));
   if(x.misses==='1')assert.equal(x.successful,x.role==='G'?'1':'0');
   let k=x.event+'#'+x.match_rule;
   let a=pair.get(k)||[];a.push(x);pair.set(k,a)
  }
 }
 idx(appearances,x=>x.player_id+'@'+x.observed_on);
 for(let [k,a] of pair){assert.equal(a.length,2,k);assert.equal(a.filter(x=>x.role==='G').length,1);assert.equal(sum(a,x=>+x.successful),1);assert.equal(a[0].misses,a[1].misses);assert.notEqual(a[0].team,a[1].team)}
 for(let [event,a] of Object.entries(Object.groupBy(input.filter(x=>isGame(x)&&x.role!=='G'),x=>x.event))){
  const ts=Object.values(Object.groupBy(a,x=>x.team));assert.equal(ts.length,2,event);
  // A registered skater with no TOI is excluded from all game-rate features.
  const draws=ts.map(t=>sum(t,x=>+x.draws));assert.equal(draws[0],draws[1],event);assert.equal(sum(a,x=>+x.wins),draws[0],event)
 }
}
export function normalize(y,n,m,unit,sign){
 const [min,k,scale]=scales[unit];assert(n>=min&&m>0);
 const weight=n/(n+k),rate=(y+k*m)/(n+k);
 const difference=unit==='attempts'||unit==='draws'?rate-m:rate/m-1;
 const score=75+Math.max(-15,Math.min(15,sign*scale*difference));
 return {weight,rate,score,value:Math.round(score)}
}
// A miss counts against the shooter but never as a save. Career tables have no separate miss count.
export const supports=(r,def)=>def.key!=='g_shootout'||(r.feed==='series'&&r.role==='G'&&r.misses==='0');
function bucket(r,def){
 if(!supports(r,def))return;
 const unit=def.den==='volume'?(['MHL','AHL'].includes(r.league)?'games':'seconds'):def.den;
 if((r.role==='G')!==def.key.startsWith('g_')||r[def.num]===''||!(+r[unit]>0))return;
 const cls=unit==='draws'?'S':unit==='attempts'?(r.role==='G'?'G':'S'):r.role;
 const feed=isGame(r)?'day':r.feed;
 return {unit,feed,group_id:[r.league,cls,def.key,unit,feed].join('.')}
}
function total(rows,num,unit){return {y:sum(rows,r=>+r[num]),n:sum(rows,r=>+r[unit])}}
const fmt=x=>Number(x.toFixed(10));
export function model(inputs,mode){
 const groups=[],members=[],candidates=[];
 const eligible=inputs.filter(x=>mode==='archive'||x.precision==='day');for(let x of eligible)checkDate(x,mode);
 const official=new Set(eligible.filter(x=>x.feed==='M25').map(x=>x.player_id));
 const usable=eligible.filter(x=>x.feed!=='SM'||!official.has(x.player_id));
 for(let def of rules){
  const cases={};
  for(let r of usable){
   let tag=bucket(r,def);if(!tag)continue;
   const box=cases[tag.group_id]??={...tag,league:r.league,all:[]};box.all.push(r)
  }
  for(let t of Object.values(cases)){
   let {unit,group_id,feed,all,league}=t;
   // For the KHL season file and the points-only junior table, never fit a mean to surviving IDs / point scorers.
   let compare=feed==='career'?cases[group_id.replace(/\.career$/,'.series')]?.all:
    ['K25','SM','M25'].includes(feed)?cases[group_id.replace(/\.(K25|SM|M25)$/,'.day')]?.all:all;
   if(!compare?.length)continue;
   const others=Object.groupBy(compare,r=>r.player_id),pop=total(compare,def.num,unit);
   const compDays=compare.map(x=>x.observed_on).sort(),compDate=compDays.at(-1);
   const group={group_id,league,key:def.key,unit,num:def.num,feed,group_y:pop.y,group_n:pop.n,last_day:compDate,
    reference:'cohort-inputs.csv#'+group_id,method:'exclude_target',rows:compare.length};
   groups.push(group);
   for(let r of compare)members.push({group_id,rec_id:r.rec_id});
   for(let [player_id,list] of Object.entries(Object.groupBy(all,x=>x.player_id))){
    if(!player_id)continue;
    const {y,n}=total(list,def.num,unit);
    if(n<scales[unit][0]||(unit==='seconds'&&sum(list,x=>+x.games)<3)||(feed==='A25'&&n<15))continue;
    const removed=total(others[player_id]||[],def.num,unit);
    const reference_n=pop.n-removed.n,reference_y=pop.y-removed.y;
    if(reference_n<=0||reference_y<=0||compare.length-(others[player_id]||[]).length<30)continue;
    const m=reference_y/reference_n,a=normalize(y,n,m,unit,def.sign);
    const days=list.map(x=>x.observed_on).sort(),last=days.at(-1);
    const observed_on=last&&compDate?[last,compDate].sort().at(-1):'';
    const confidence=def.key==='faceoff'&&n>=100?'medium':'low';
    candidates.push({player_id,key:def.key,value:a.value,method:'estimated',confidence,group_id,league,feed,unit,
     games:sum(list,x=>+x.games),seconds:sum(list,x=>+x.seconds),y,n,reference_y,reference_n,mean:fmt(m),k:scales[unit][1],weight:fmt(a.weight),
     rate:fmt(a.rate),score:fmt(a.score),personal_last:last,observed_on,precision:observed_on?'day':'season',
     records:list.map(r=>r.rec_id).sort().join(' '),basis:def.basis+({
      SM:'. Промежуточный архив результативности, итог сезона не подтверждён',
      M25:'. Регулярный чемпионат МХЛ 1371, одна клубная строка',
      A25:'. Архив АХЛ, неполная выборка',
      S25:'. Регулярный чемпионат ВХЛ 1374, среднее время умножено на игры',
      K25:'. РЧ КХЛ, строки 2025 из PlayerRates',
      career:'. Накопленные попытки в КХЛ на дату публикации'
     }[feed]||'')})
   }
  }
 }
 // Never stack partial entries on a full season or multiply one ID by its registrations.
 const chosen=[];
 for(let a of Object.values(Object.groupBy(candidates,c=>c.player_id+'|'+c.key))){
  a.sort((x,y)=>Number(y.feed==='career')-Number(x.feed==='career')||y.weight-x.weight||cmp(x.group_id,y.group_id));
  chosen.push(a[0])
 }
 return {calculations:sorted(chosen,'player_id','key'),groups:sorted(groups,'group_id'),members:sorted(members,'group_id','rec_id')}
}
export function extend(pos,proof,people,scouting,inputs,mode,tournament=[]){
 const grid=idx(pos),changes=[],issues=[];
 const push=(id,field,val,origin,srcs,basis,confidence='low')=>{
  const p=grid.get(id);if(p[field]||people.get(id).action!=='REVIEW')return;
  p[field]=val;
  changes.push({player_id:id,field,before:'',after:val,origin,dates:srcs.map(q=>q.observed_on).join(' | '),reference:srcs.map(q=>q.reference).join(' | ')});
  for(let q of srcs){
   checkDate({...q,precision:'day'},'strict');
   proof.push({player_id:id,field,value:val,origin,source_season:q.source_season,observed_on:q.observed_on,precision:'day',
    reference:q.reference,dated_by:q.dated_by||'',confidence,basis:basis+(q.locator?' · '+q.locator:q.team?' · '+q.team+' №'+q.jersey:'')})
  }
 };
 for(let [id,list] of Object.entries(Object.groupBy(scouting,q=>q.player_id))){
  const p=people.get(id);assert(p&&p.action==='REVIEW'&&p.game_position!=='G'&&id!=='sim100168');
  for(let q of list){assert.match(q.reference,/^https:\/\/media\.nhl\.com\/.*Skaters.*pdf#page=\d+$/);assert.match(q.dated_by,/^https:\/\//);assert(['L','R'].includes(q.shoots))}
  let hands=new Set(list.map(q=>q.shoots)),old=grid.get(id).shoots;
  if(hands.size>1||old&&!hands.has(old)){
   issues.push({player_id:id,field:'shoots',reason:'scouting_conflict',detail:list.map(q=>q.observed_on+' '+q.shoots+' '+q.reference).join(' | ')});
   assert(!old);continue
  }
  push(id,'shoots',list[0].shoots,'central_scouting',list,'Поле Shot. Сверены ФИО, полная дата рождения и амплуа','medium');
  for(let f of ['LW','C','RW']){
   const support=list.filter(q=>q.role===f);
   if(support.length&&p.game_position==='F')push(id,f,'1','central_scouting',support,'Датированный профиль Pos. Опыт на позиции в сезоне драфта, текущие минуты неизвестны')
  }
 }
 // A conflicting external review can veto an import but never supply an alternative side.
 const review=new Set(['sim100066','sim100156','khl22050','sim100166','sim100283','sim100082','khl16365','vhl15649']);
 for(let [id,list] of Object.entries(Object.groupBy(tournament,q=>q.player_id))){
  const field=list[0].field,p=people.get(id);
  assert(p&&p.action==='REVIEW'&&id!=='sim100168'&&field===(p.game_position==='G'?'catches':'shoots'));
  for(let q of list){
   checkDate(q,'strict');assert(q.field===field&&['L','R'].includes(q.value));
   if(q.dated_by){
    assert.match(q.reference,/^https:\/\/(d7ejvexv8z1z7\.cloudfront\.net\/assets|assets\.ngin\.com\/attachments)\/.*\.pdf#page=\d+$/);
    assert(q.dated_by.startsWith('https://')&&field==='shoots'&&list.length===1);
   }else assert.match(q.reference,/^https:\/\/stats\.iihf\.com\/Hydra\/\d+\/IHM\d+.*_33_.*\.pdf#page=1$/);
  }
  const prior=grid.get(id)[field],sides=new Set(list.map(q=>q.value));if(prior)sides.add(prior);
  if(review.has(id)||sides.size>1){
   assert(mode==='archive'?sides.size>1:!prior,id);
   const refs=list.map(q=>q.observed_on+' '+q.value+' '+q.reference);
   issues.push({player_id:id,field,reason:'tournament_conflict',detail:refs.join(' | ')});
   continue
  }
  if(list[0].dated_by)push(id,field,list[0].value,'game_notes',list,'Shoots в заявке на игру. Сверены полная дата рождения, номер, имя и класс')
  else push(id,field,list[0].value,'iihf_roster',list,'IIHF C33, Shoots/Catches. Сверены имя, полная дата рождения, номер в документе и класс. Давняя заявка')
 }
 for(let [id,list] of Object.entries(Object.groupBy(inputs.filter(r=>r.player_id&&isGame(r)),r=>r.player_id))){
  const p=people.get(id);
  if(p.game_position==='F'){
   const draws=list.filter(x=>+x.draws>=7);
   if(new Set(draws.map(x=>x.observed_on)).size>=3)push(id,'C','1','draw_usage',draws,'По 7 и более вбрасываний минимум в три даты. Используется только объём, без доли побед')
  }else if(p.game_position==='G'){
   const starts=list.filter(x=>x.role==='G'&&+x.seconds>=1200);
   if(new Set(starts.map(x=>x.observed_on)).size>=2)push(id,'G','3','keeper_minutes',starts,'Вратарская специализация. Два дня и более с 20 минутами в воротах','medium')
  }
 }
 return {changes:sorted(changes,'player_id','field'),issues}
}
