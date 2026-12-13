// Optional re-extraction from the original directories. The offline build reads only frozen tables.
import assert from 'node:assert/strict';
import {root,join,files,sha,text,idx,sorted,dated,checkDate,sum,digest,write,manifest} from './util.mjs';
import {dir,out,W,G,players,ids,finish,nameKeys} from './prepare.mjs';

const read=f=>text(join(root,'scratch',f)), raw=p=>files(join(root,'scratch'))
 .filter(x=>x.startsWith(p+'_')&&x.endsWith('.txt')).flatMap(x=>read(x).trim().split(/\r?\n/).map(x=>JSON.parse(x)));
const audit=[],records=[],versions=[],newSides=[],blocks=[],links=[],rosters=new Map(), pm=idx(ids);
const norm=s=>s.toLowerCase().replaceAll('ё','е').replace(/[^a-zа-я]/g,'');
const ru=s=>s.replace(/\s*\(\d{4}\)/,'').trim().split(/\s+/);
const namekey=s=>s==='Вазиев Карим Радикович Вазиев'||s==='Вазиев Карим Вазиев'?'карим вазиев':norm(ru(s)[0])+' '+norm(ru(s).at(-1));
const fullname=(s,reverse)=>s==='Да Коста Стефан'?'стефан коста':reverse?norm(ru(s)[1]||'')+' '+norm(ru(s)[0]):namekey(s);
const byPerson=Object.groupBy([...players.values()],p=>namekey(p.name)+'|'+p.birth_source_raw+'|'+p.game_position);
// Reviewed spelling variants. A spelling never overrides a mismatched class or date of birth.
const aliases25=new Map([
 ['Майкл Веккионе','sim100121'],['Люк Локхарт Цзя Ло','sim100187'],['Макс Комтуа','sim100176'],
 ['Александр Хмелевски','khl41952'],['Брэди Лайл','sim100044'],['Джоуи Кин','sim100179'],
 ['Джош Брук','sim100043'],['Гейдж Куинни','sim100462'],['Михаил Владислаавович Рольгизер','sim100354'],
 ['Бобби Вирджил Нарделла','sim100129'],['Николя Мелош','sim100045'],['Роб Хэмилтон','sim100058'],
 ['Сэм Энас','sim100056'],['Алекс Гальченюк','sim100451'],['Тейлор Бек','sim100232'],
 ['Закари Фукале','sim100042'],['Джош Ливо','sim100024']
]);
const club=(l,t)=>({
 'Драконы':'Шанхайские Драконы','Сокол Кр':'Сокол','ХК Кристалл С':'Кристалл','Динамо-Алтай Б':'Динамо-Алтай',
 'АКМ-Новомосковск':'АКМ Новомосковск','СМО МХК Атлант':'МХК Атлант','МХК Спартак МАХ':'МХК Спартак MAX',
 'Спутник Ал':'Спутник','МХК Динамо-М':'МХК Динамо М', 'Металлург':l==='VHL'?'Металлург Нк':'Металлург Мг',
 'Barys':'Барыс','Admiral':'Адмирал','Avangard':'Авангард','Amur':'Амур','Traktor':'Трактор','Ak Bars':'Ак Барс',
 'Sibir':'Сибирь','HC Sochi':'ХК Сочи','CSKA':'ЦСКА','Avtomobilist':'Автомобилист','Metallurg':'Металлург Мг',
 'Lada':'Лада','Dragons':'Шанхайские Драконы','Dynamo M':'Динамо М','Neftekhimik':'Нефтехимик','Salavat Yulaev':'Салават Юлаев',
 'SKA':'СКА','Severstal':'Северсталь','Lokomotiv':'Локомотив','Spartak':'Спартак','Dinamo Mn':'Динамо Мн','Torpedo':'Торпедо'
})[t]||t;
const tracker=(kind,id,reason,reference,detail='')=>audit.push({kind,id:String(id),reason,reference,detail});
for(const [lg,count] of [['KHL',22],['VHL',32],['MHL',39]]){
 const list=JSON.parse(read('historical-'+lg+'.json'));assert.equal(list.length,count);
 for(const {team,url,rs} of list){
  assert(url.includes('/tournament/'+({KHL:'6608',VHL:'6704',MHL:'6730'})[lg]+'/teams/'));
  assert(!rosters.has(lg+team));const people=[];
  for(const [no,name,pos,dob] of rs){
   const mk=namekey(name),cand=byPerson[mk+'|'+dob+'|'+pos]||[];
   let target=cand.length===1?cand[0].player_id:'';
   if(lg==='KHL'&&aliases25.has(name)){
    assert(!target);target=aliases25.get(name);
    assert.equal(players.get(target).birth_source_raw,dob);assert.equal(players.get(target).game_position,pos)
   }
   if(target&&pm.get(target).action!=='REVIEW')target='';
   people.push({target,no,name:mk,alias:target?namekey(players.get(target).name):'',pos,dob,url});
   if(target)links.push({player_id:target,league:lg,team,jersey:no,position:pos,reference:url,rule:aliases25.has(name)||target==='khl43020'?'reviewed_spelling_dob_position':'historical_name_dob_position_unique'});
  }
  rosters.set(lg+team,people)
 }
}
const letters=Object.fromEntries([...'абвгдеёжзийклмнопрстуфхцчшщъыьэюя'].map((l,i)=>[l,'a b v g d e e zh z i i k l m n o p r s t u f kh ts ch sh shch _ y _ e yu ya'.split(' ')[i]]));
const tr=s=>[...norm(s)].map(a=>letters[a]||a).join('').replace(/_/g,'').replace(/ye/g,'e').replace(/y/g,'i').replace(/kh/g,'h').replace(/ks/g,'x').replace(/(.)\1/g,'$1');
const eng=Object.groupBy(G('opening/position-evidence').filter(x=>x.field==='profile'&&x.observation.includes(' · KHL · ')),x=>x.player_id);
function find(lg,t,no,name,pos,kind){
 const people=rosters.get(lg+club(lg,t));assert(people,lg+' '+t);
 let pool=people.filter(z=>(pos==='S'?z.pos!=='G':z.pos===pos));
 if(kind==='hawk'){
  const last=tr(name.split(' ').at(-1));
  pool=pool.filter(x=>x.no===String(no)&&(last===tr(x.name.split(' ')[1])||
   (eng[x.target]||[]).some(e=>tr(e.observation.split(' · ')[0].normalize('NFD').replace(/\p{M}/gu,''))===tr(name))));
 }else{
  const k=fullname(name,kind!=='SM');
  pool=pool.filter(x=>x.name===k||x.alias===k);
  // A transfer can leave the number blank on the historic roster. Reject contradictory numbers in match documents.
  if(kind==='game'&&no)pool=pool.filter(x=>!x.no||x.no===String(no));
 }
 return pool.length===1?pool[0]:null
}
function secs(s){if(!s||s==='-')return 0;let m=s.match(/^(\d+):([0-5]\d)(?:\(\d+\))?$/);assert(m,s);return +m[1]*60+(+m[2])}
const seenGames=new Set(),seenPlayer=new Set(),snap='2025/26',eventIndex=[],primaryEvents=new Map();
function register(src,match){
 if(!primaryEvents.has(match))primaryEvents.set(match,src.event);
 const canonical=primaryEvents.get(match);
 eventIndex.push({event:src.event,canonical,league:src.league,observed_on:src.observed_on,fixture:match,reference:src.reference,
  usage:src.event===canonical?'single_box':'goalies_only'})
}
const metrics='games seconds goals assists shots saves minor blocks hits draws wins takeaways intercepts attempts successful misses penalized'.split(' ');
function evidence(group,lg,code,day,url,source_season=snap){
 const q={feed:group,league:lg,event:code,source_season,observed_on:day,precision:day?'day':'season',reference:url};
 checkDate(q,day?'strict':'archive');return q
}
function add(src,team,no,p,position,stat,who='',tag='',idref=''){
 const player_id=p?.target||'',role=position==='S'?p?.pos:position;
 if(player_id){assert.equal(pm.get(player_id).game_position,role);assert.equal(pm.get(player_id).action,'REVIEW')}
 if(!role)return;
 for(let [k,n] of Object.entries(stat)){assert(metrics.includes(k)&&Number.isInteger(k==='seconds'&&role==='G'?2*n:n)&&n>=0,src.event+' '+k+' '+n)}
 if(stat.wins!=null)assert(stat.wins<=stat.draws);if(stat.saves!=null)assert(stat.saves<=stat.shots);
 if(stat.successful!=null)assert(stat.successful<=stat.attempts);
 if(player_id){let k=[src.event,player_id,tag].join('|');assert(!seenPlayer.has(k),k);seenPlayer.add(k)}
 const rec_id=src.event+'.'+tag+String(records.length+1).padStart(6,'0');
 records.push({rec_id,...src,team,jersey:no,role,player_id,id_ref:p?.url||idref,match_rule:who,...stat});
}
const fill=JSON.parse(read('vhl-extra.json'));assert.equal(fill[898860][0][0],'');fill[898860][0][0]='Югра';
const matchKey=(l,d,ts)=>[l,d,...ts.map(t=>club(l,t)).sort()].join('|');
for(let [feed,lg,host] of [['KO','KHL','text.khl.ru/clubs'],['VHL','VHL','online.vhlru.ru/online'],['MO','MHL','text.mhl.khl.ru']]){
 for(let [id,date,teams,so] of raw(feed)){
  let url='https://'+host+'/'+id+'.html';if(!teams.length)teams=fill[id];assert.equal(teams.length,2);
  const mk=matchKey(lg,date,teams.map(t=>t[0]));assert(!seenGames.has(mk));seenGames.add(mk);
  const src=evidence('protocol',lg,'P'+id,date,url);
  if(lg!=='MHL'&&teams.some(t=>t[2].some(r=>!secs(r[3])&&r.slice(4).some(Boolean))||sum(t[2],r=>secs(r[3]))<14400)){
   tracker('protocol',id,'incomplete_minutes',url);seenGames.delete(mk);continue
  }
  register(src,mk);
  let [a,b]=teams.map(t=>t[1]);assert.equal(a[4],b[4]);assert.equal(a[5]+b[5],a[4]);
  for(let [team,total,roster] of teams){
   idx(roster,r=>r[0]);const tt=i=>sum(roster,x=>x[4+i]);
   for(let i of [0,2,4,5,6,7])assert.equal(total[i],tt(i),id+' team '+team);
   const control=(i)=>{if(tt(i)===total[i])return true;tracker('protocol',id,'team_delta_'+i,url,team+' '+tt(i)+'/'+total[i]);return false};
   const ast=control(1),pimOK=control(3);const tk=total.length>8&&control(8),it=total.length>9&&control(9);
   for(let [no,name,pos,tm,g,ass,shots,pim,draws,wins,blocks,hits,take,inter] of roster){
    const p=find(lg,team,no,name,pos,'game'),seconds=secs(tm);
    if(!seconds&&lg!=='MHL'){tracker('protocol',id,'no_toi',url,team+' #'+no);continue}
    const stat={games:1,goals:g,shots,blocks,hits,draws,wins};
    if(seconds)stat.seconds=seconds;
    if(ast)stat.assists=ass;
    if(pimOK)stat.penalized=Number(pim>0);
    if(tk)stat.takeaways=take;if(it)stat.intercepts=inter;
    add(src,team,no,p,pos,stat,'name+team+class+dob/roster')
   }
  }
  for(const [n,[sn,sname,st,gn,gname,gt,result]] of so.entries()){
   assert(st!==gt&&['Гол.','Мимо.','Вратарь.'].includes(result));assert(teams.some(t=>t[0]===st)&&teams.some(t=>t[0]===gt));
   const shot=find(lg,st,sn,sname,'S','game'),keeper=find(lg,gt,gn,gname,'G','game');
   for(let field of ['S','G']){
    const g=field==='G',p=g?keeper:shot;
    add({...src,feed:'series'},g?gt:st,g?gn:sn,p,g?'G':(p?.pos||'U'),
     {attempts:1,successful:Number(g?result!=='Гол.':result==='Гол.'),misses:Number(result==='Мимо.')},
     'series#'+(n+1),'SO'+(n+1)+field)
   }
  }
 }
}
// English club reports contain numbers and goalkeepers. The same game in the league feed wins.
for(let [id,date,teams,totals,arr] of raw('KHL')){
 const url='https://hawk.ru/match-center/'+id+'/',mk=matchKey('KHL',date,teams);
 const src=evidence('club','KHL','H'+id,date,url);
 let duplicate=seenGames.has(mk),bad=false;
 for(let side of [0,1]){
  const sk=arr.filter(r=>r[0]===side&&r[1]!=='G');
  idx(sk,r=>r[2]);
  const sums=[sum(sk,r=>Math.round(r[9]*r[10]/100)),sum(sk,r=>r[8]),sum(sk,r=>r[11]),sum(sk,r=>r[12])];
  if(sums.some((z,i)=>z!==totals[i][side])||sum(sk,r=>r[9])!==totals[0][0]+totals[0][1])bad=true
 }
 if(bad){tracker('club',id,'team_control_failed',url);continue}
 if([0,1].some(side=>sum(arr.filter(r=>r[0]===side&&r[1]!=='G'),r=>secs(r[4]))<14400||
   sum(arr.filter(r=>r[0]===side&&r[1]==='G'),r=>secs(r[4]))<3000)){
   tracker('club',id,'partial_box_or_missing_keeper',url);continue
 }
 if(duplicate)tracker('club',id,'league_first_goalies_only',url);
 register(src,mk);
 seenGames.add(mk);
 for(let [side,pos,no,name,tm,g,x,pim,shots,draws,pct,hits,blocks] of arr){
  if(duplicate&&pos!=='G')continue;
  const seconds=secs(tm);if(!seconds)continue;
  let team=teams[side],p=find('KHL',team,no,name,pos,'hawk');
  const stat=pos==='G'?{games:1,seconds,shots:x,saves:x-g}:{games:1,seconds,goals:g,assists:x,shots,draws,wins:Math.round(draws*pct/100),hits,blocks,penalized:Number(pim>0)};
  if(draws)assert(Math.abs(100*stat.wins/draws-pct)<0.011);
  add(src,team,no,p,pos,stat,'jersey+name+team+class+dob/roster')
 }
}
assert.equal(primaryEvents.size,seenGames.size);
out('events',sorted(eventIndex,'event'));
const freq=(f)=>idx(W(f).filter(r=>r.season==='2025'),r=>r.id);
const primary=freq('PlayerRates'),secondary=freq('LeagueSkillInputs'),previous=idx(W('PreviousRegular'),r=>r.id);
assert.equal(primary.size,473);idx([...primary.values()],x=>x.sourcePlayerId);assert.equal(secondary.size,406);
const alias=W('ForeignPlayers').find(x=>x.id==='sim100385');
assert.equal(alias.aliasOf,'sim100121');assert(!secondary.has(alias.aliasOf));
secondary.set(alias.aliasOf,{...secondary.get(alias.id),id:alias.aliasOf});secondary.delete(alias.id);
assert([...secondary.keys()].every(id=>primary.has(id)));
for(let [id,r] of primary){
 const p=players.get(id),s=secondary.get(id),prev=previous.get(id);
 if(s)for(let k of Object.keys(s))assert.equal(r[k],s[k]);
 let dif=prev?['games','goals','assists'].filter(k=>+r[k]!==+prev[k]).map(k=>k+'='+r[k]+'/'+prev[k]).join('|'):'';
 versions.push({player_id:id,provider_id:r.sourcePlayerId,second_extract:s?(id===alias.aliasOf?'equal_via_sim100385':'shared_fields_equal'):'missing',alternate:prev?(dif||'agree'):'unavailable',alternate_ref:prev?.source||''});
 if(pm.get(id).action!=='REVIEW')continue;
 const url='https://www.sport-express.ru/hockey/L/khl/2025-2026/statistic/players/?stage=main';
 const src=evidence('K25','KHL','R'+r.sourcePlayerId,'',url);
 const docs=links.filter(q=>q.player_id===id&&q.league==='KHL');assert(docs.length,id);
 let pos=docs[0].position;assert.equal(pos,p.game_position);assert.equal(pos==='G',r.saves!=='');
 const stat={games:+r.games,seconds:+r.seconds,shots:+r.shots};assert(stat.games>0&&stat.seconds>0);
 if(pos==='G')stat.saves=+r.saves;
 else {
  for(let k of ['goals','assists','blocks','hits','draws','minor','drawsWon']){assert(r[k]!==''||k==='drawsWon'&&+r.draws===0,id+k);stat[k==='drawsWon'?'wins':k]=+r[k]}
  if(dif.includes('assists'))delete stat.assists;
 }
 add(src,r.sourceClub,'',{target:id,url:docs.map(x=>x.reference).join(' | ')},pos,stat,'PlayerRates:2025#'+r.sourcePlayerId)
}
const earlier=[];
for(let code of ['S25','S24']){
 const year=code==='S25'?'2025/26':'2024/25',url='https://www.vhlru.ru/stats/players/'+(code==='S25'?'1374':'1306')+'/';
 for(let [i,[pos,name,no,team,games,tm,x,y,shots,pim,draws,wins,blocks,hits]] of raw(code).entries()){
  const seconds=secs(tm)*(pos==='G'?1:games);
  if(!seconds)continue;
  const stat=pos==='G'?{games,seconds,shots:x,saves:y}:{games,seconds,goals:x,assists:y,shots,draws,wins,blocks,hits};
  const token=digest(pos+':'+fullname(name,true)).slice(0,20);
  earlier.push({token,year,pos,...stat});
  if(code==='S24')continue;
  const p=find('VHL',team,no,name,pos,code);
  add(evidence(code,'VHL','V25-'+(i+1),'',url,year),team,no,p,pos,stat,'season+name+team+class+dob/roster')
 }
}
for(let [i,[name,teams,pos,games,goals,assists]] of raw('SM').entries()){
 const url='https://www.championat.com/hockey/_mhl/tournament/6730/statistic/player/goalpass/';
 let ppt=teams.split(' / ').map(t=>find('MHL',t,'',name,pos,'SM')).filter(x=>x?.target);
 if(new Set(ppt.map(x=>x.target)).size>1)continue;
 add(evidence('SM','MHL','M25-'+(i+1),'',url),teams,'',ppt[0],pos,{games,goals,assists},'season+name+team+class+dob/roster')
}
// The official 1371 tables can include more games than the points snapshot.
// Retain the old rows for audit, and take at most one club registration per skater.
const verifiedJunior=[],juniorCompare=[];
for(let [i,[url,team,name,no,games,assists,draws,wins,avg,hits,blocks,takeaways,intercepts]] of JSON.parse(read('mhl-reg.json')).entries()){
 assert.match(url,/^https:\/\/mhl\.khl\.ru\/stat\/players\/1371\/(skaters|defenses|all|forwards)\/\d+\/$/);
 const pos=url.includes('/defenses/')?'D':url.includes('/forwards/')?'F':'S';
 const p=find('MHL',team,no,name,pos,'game');
 if(!p?.target){tracker('junior',i+1,'unconfirmed_id',url,team+' #'+no);continue}
 const seconds=secs(avg)*games;
 if(!seconds){tracker('junior',i+1,'no_minutes',url,team+' #'+no);continue}
 verifiedJunior.push({i,url,team,no,p,stat:{games,assists,draws,wins,seconds,hits,blocks,takeaways,intercepts}})
}
for(const [player_id,items] of Object.entries(Object.groupBy(verifiedJunior,a=>a.p.target))){
 const [best,...other]=items.sort((a,b)=>b.stat.games-a.stat.games||a.i-b.i);
 const {i,url,team,no,p,stat}=best;
 for(let o of other)tracker('junior',o.i+1,'secondary_registration',o.url,player_id);
 const a=records.find(r=>r.feed==='SM'&&r.player_id===player_id);
 juniorCompare.push({player_id,club:team,games:stat.games,assists:stat.assists,reference:url,
  points_club:a?.team||'',points_games:a?.games??'',points_assists:a?.assists??'',points_ref:a?.reference||'',
  status:!a?'only_league':a.team!==club('MHL',team)?'different_scope':a.games===stat.games&&a.assists===stat.assists?'equal':'different',
  decision:'prefer_league_never_add'});
 add(evidence('M25','MHL','MR-'+(i+1),'',url),team,no,p,p.pos,stat,'1371+jersey+name+team+class+dob/roster')
}
out('junior-review',sorted(juniorCompare,'player_id'));
// Exact Latin spelling and year are only used to verify manually linked identities, never as model data.
const aliases=nameKeys;
const media=idx(JSON.parse(read('media.json')),q=>q.id);
const ahl=JSON.parse(read('ahl.json'));idx(ahl,r=>r[0]);
for(let [n,en,roles,team,games,goals,assists,page,id] of ahl){
 const role=roles.startsWith('D')?'D':'F';
 if(id){
  const p=players.get(id);
  assert.equal(aliases.filter(a=>a[0]===en&&a[2]===p.birth_source_raw.slice(-4)).length,1,id);
  assert.equal(p.game_position,role)
  if(media.has(id))assert.equal(media.get(id).name,en);
 }
 const url='https://www.eliteprospects.com/league/ahl/stats/2025-2026'+(page===1?'':'?page='+page);
 add(evidence('A25','AHL','A25-'+n,'',url),team,'',id?{target:id}:null,role,{games,goals,assists},'archive_rank_'+n,'',id?media.get(id)?.url||'identity_only/name_year_class':'')
}
const historical=W('GoalieHistory').filter(p=>/^\d{4}\/\d{4}$/.test(p.season)&&+p.season.slice(5)<=2026&&players.get(p.id)?.game_position==='G');
for(let r of historical){assert(+r.shots>=+r.saves&&+r.saves>=0&&+r.seconds>=0);assert(r.source.startsWith('http'))}
out('goalie-history',historical.map(r=>({player_id:r.id,season:r.season,stage:r.stage,team:r.club,games:r.games,shots:r.shots,saves:r.saves,seconds:r.seconds,reference:r.source,usage:'audit_only'})));
const nhl=JSON.parse(read('scouting.json'));for(let q of nhl.identified){
 const p=players.get(q.id),doc=nhl.lists[q.i];assert.equal(p.name,q.name);assert.equal(q.b,p.birth_source_raw);assert.equal(q.pos,p.game_position);
 const y=+doc.observed_on.slice(0,4);let source_season=(y-1)+'/'+String(y).slice(2);
 if(pm.get(q.id).action!=='REVIEW'||pm.get(q.id).age_status!=='identity_only'||q.id==='sim100168')continue;
 if(q.club.includes('\n'))continue;
 newSides.push({player_id:q.id,role:q.role,shoots:q.hand,observed_on:doc.observed_on,source_season,reference:doc.url+'#page='+q.pg,dated_by:doc.date_url,locator:q.last+', '+q.first});
}
// The C33 roster legend distinguishes a skater's Shot from a goalkeeper's Catch.
const tournament=[];
for(let q of JSON.parse(read('iihf.json'))){
 const p=players.get(q.id);
 assert(p&&p.name===q.name&&p.game_position===q.pos&&q.dob===p.birth_source_raw&&dated(q.day));
 if(pm.get(q.id).action!=='REVIEW'||pm.get(q.id).age_status!=='identity_only')continue;
 const year=+q.day.slice(0,4)-Number(q.day.slice(5,7)<'08');
 tournament.push({player_id:q.id,field:q.pos==='G'?'catches':'shoots',value:q.hand,observed_on:q.day,source_season:year+'/'+String(year+1).slice(2),
  reference:q.url,locator:q.locator,precision:'day'});
}
for(const q of media.values()){
 const p=players.get(q.id);
 assert(p&&p.game_position==='D'&&q.dob===p.birth_source_raw&&dated(q.day));
 assert(pm.get(q.id).action==='REVIEW'&&pm.get(q.id).age_status==='identity_only');
 const year=+q.day.slice(0,4)-1;
 tournament.push({player_id:q.id,field:'shoots',value:q.hand,observed_on:q.day,source_season:year+'/'+String(year+1).slice(2),
  reference:q.url,locator:q.locator,precision:'day',dated_by:q.date_url});
}
out('tournament-docs',sorted(tournament,'player_id','observed_on'),[...Object.keys(tournament[0]),'dated_by']);
// Counted career attempts as published, not added to the single games of the same players.
const career=JSON.parse(read('career.json'));assert.equal(idx(career,r=>r[0]).size,15);
for(let [id,n,y] of career){
 const player=players.get(id);assert(links.some(x=>x.league==='KHL'&&x.player_id===id),id);
 const src=evidence('career','KHL','SO-'+id,'2026-07-22','https://www.khl.ru/news/2026/07/22/563794.html');
 add(src,'KHL','',{target:id},player.game_position,{attempts:n,successful:y},'career_through_2025_26','','KHL/2026-07-22')
}
out('side-docs',sorted(newSides,'player_id','observed_on'));out('version-review',sorted(versions,'player_id'));out('audit',audit);
out('links',sorted(links,'player_id','league','team','jersey'));
out('observations',sorted(records,'rec_id'),[...Object.keys(records[0]).filter(k=>!metrics.includes(k)),...metrics]);
out('holdout-vhl',earlier,['token','year','pos',...metrics.slice(0,6),'blocks','hits','draws','wins']);
const inp=files(join(root,'scratch')).filter(x=>/^(?:(?:KO|KHL|MO|VHL|S24|S25|SM)_\d+\.txt|historical-(?:KHL|VHL|MHL)\.json|scouting\.json|vhl-extra\.json)$/.test(x));
out('capture-hashes',[...inp,'ahl.json','iihf.json','career.json','media.json','mhl-reg.json'].sort().map(file=>({file,sha256:sha(join(root,'scratch',file))})));
finish();
manifest(dir);
console.log('captured',records.length,'season links',links.length,'NHL docs',newSides.length,'all leagues');
for(let [feed,a] of Object.entries(Object.groupBy(records,x=>x.feed)))console.log(feed,a.length,a.filter(x=>x.player_id).length,new Set(a.map(x=>x.player_id).filter(Boolean)).size);
