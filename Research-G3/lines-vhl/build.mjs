// Run from F:\KHL\Research-G3, Node 22+, using the G3 snapshot of 0.41.3 inputs.
import {legacy,by,norm,type,game,json,write,clubnames,keyed,read} from '../io.mjs';
import {strict as assert} from 'node:assert';
const root='lines-vhl/', input=JSON.parse(read(root+'game-facts.json'));
const {names,clubs,games,missing,labels}=input, rosters=json('rosters-VHL'), audit=game('VhlAudit'), players=by(legacy);
assert.deepEqual(labels,['Первые пятерки','Вторые пятерки','Третьи пятерки','Четвёртые пятерки']);
assert.deepEqual([...missing,...games.map(x=>x.id)].sort((a,b)=>a-b), Array.from({length:467},(_,i)=>i+1));
const clean=s=>s.toLowerCase().replace(/ё/g,'е').replace(/[^а-яa-z0-9]/g,'');
const fname=s=>clean(s.split(/\s+/).slice(0,2).join(' '));
const cname=s=>clean(s.replace(/^ХК\s+/i,'').trim());
const aliases={'соколкр':'сокол','кристаллс':'кристалл','динамоспб':'динамоспб','металлургнк':'металлургнк'};
const mapClub=s=>Object.keys(clubnames.VHL).find(id=>cname(clubnames.VHL[id])===(aliases[cname(s)]||cname(s)));
const freq=new Map(), sample=new Map(), matched=[],stats=[],summary=[],source=[],uncertain=[],exclusions=[],done=new Set(),gameIDs=new Set();
const inc=(m,i)=>m.set(i,(m.get(i)||0)+1);
const dict=new Map();
for(const a of audit){
  const pid=a.khlId||a.id, p=players[pid];
  if(!p||p.league!=='VHL'||p.club!==a.vhl||type(p)==='G'||!a.jersey||!a.birth?.endsWith(p.birth)||!a.snapshot) continue;
  const raw=a.fullName.split(' '), [surname,first]=raw;
  const role=type(p);
  const check=norm(p.name)===norm(first+' '+surname)||norm(p.name)===norm(first+' '+raw[2]+' '+surname);
  if(!check)continue;
  const roster=rosters.find(r=>r.club===a.vhl);
  if(!roster)continue;
  const confirmations=roster.players.filter(([n,t,s,b])=>+n===+a.jersey&&b===a.birth&&fname(s)===fname(a.fullName)&&t===(role==='F'?'нападающий':'защитник'));
  if(confirmations.length!==1)continue;
  const k=[a.vhl,+a.jersey,role,fname(a.fullName)].join('/');
  assert(!dict.has(k),k);
  dict.set(k,{id:pid,a,role,roster:roster.url});
}
for(const g of games.sort((a,b)=>a.date.localeCompare(b.date)||a.id-b.id)){
 const date=g.date, url='https://online.vhlru.ru/online/'+(903995+g.id)+'.html';
 const skip=reason=>exclusions.push({game:g.id,date,url,reason});
 assert(!gameIDs.has(g.id)); gameIDs.add(g.id);
 if(!/^2026-(09|10|11|12)-\d\d$/.test(date)||date>'2026-12-12'){skip('date');continue}
 const club= g.box.map(([i])=>clubs[i]), teams=club.map(mapClub);
 if(!teams[0]||!teams[1]||teams[0]===teams[1]||clean(club.join('-'))!==clean(g.title)){skip('club '+club.join('/')+' vs '+g.title);continue}
 if(g.box.some(([,att,won,s])=>s.reduce((sum,r)=>sum+r[3],0)!==att||s.reduce((sum,r)=>sum+r[4],0)!==won)||g.box[0][1]!==g.box[1][1]||g.box[0][2]+g.box[1][2]!==g.box[0][1]){skip('faceoff totals');continue}
 if(g.lines.some(([l,n,s,t])=>l<1||l>4||!['D','F'].includes(t))){skip('line headings');continue}
 const listed=new Map();let totalFound=0;
 for(const [l,n,s,t] of g.lines){
   const key=n+'/'+t+'/'+fname(names[s]);
   if(!listed.has(key)) listed.set(key,[]);
   listed.get(key).push([l,n,names[s],t]);
 }
 const candidates=[];let consistent=true;
 for(let side=0;side<2;side++){
   const h=teams[side], counts=[0,0,0,0,0];
   for(const [no,nameIndex,role,f,w,toi] of g.box[side][3]){
     const k=no+'/'+role+'/'+fname(names[nameIndex]), y=listed.get(k);
     if(!y||y.length!==1)continue;
     const [l,n,name]=y[0];
     counts[l]++;totalFound++;
     if(!Number.isInteger(f)||!Number.isInteger(w)||f<w||w<0||f>75)consistent=false;
     const player=dict.get(h+'/'+k);
     if(!player){candidates.push({hold:{game:g.id,date,club:clubnames.VHL[h],line:l,jersey:no,name,role,reason:'identity',url}});continue}
     const initials=names[nameIndex].split(' ')[2];
     const actual=player.a.fullName.split(' ')[2];
     if(initials&&actual&&initials.endsWith('.')&&clean(initials)!==clean(actual[0])){
       candidates.push({hold:{game:g.id,date,club:clubnames.VHL[h],line:l,jersey:no,name,role,reason:'patronymic',url}});continue
     }
     candidates.push({player,h,name,no,role,l,f,w,toi});
   }
   if(counts.some(v=>v>5)) consistent=false;
 }
 if(!consistent||totalFound<30){skip('line quality');continue}
 const local=new Set();
 if(candidates.some(x=>{if(!x.player)return false;const id=x.player.id;if(local.has(id)||done.has(id+'/'+date))return true;local.add(id);return false})){skip('duplicate ID/day');continue}
 for(const h of teams)inc(sample,h);
 let linked=0;
 for(const r of candidates){
   if(r.hold){uncertain.push(r.hold);continue}
   const {player,h,name,no,role,l,f,w,toi}=r;
   const player_id=player.id,club=clubnames.VHL[h], line=l;
   done.add(player_id+'/'+date); linked++;
   const basis='Заявлен в звене '+l+' · №'+no+' '+name+' · вбрасываний за матч '+f+'. Фланг не указан.';
   matched.push({player_id,date,club,slot:'',line,url,confidence:'high',basis});
   stats.push({player_id,date,club,line,jersey:no,name,faceoffs:f,url,won:w,toi,position:role,roster_url:player.roster,birth_check:player.a.birth,roster_id:player.a.id});
   if(!freq.has(player_id))freq.set(player_id,[]);
   freq.get(player_id).push({date,line,f,w,h,club});
 }
 source.push({game:g.id,date,home:clubnames.VHL[teams[0]],away:clubnames.VHL[teams[1]],listed:g.lines.length,verified_box:totalFound,linked_skaters:linked,url});
}
for (const [player_id,rows] of freq){
 const n=rows.length, c=[1,2,3,4].map(l=>rows.filter(r=>r.line===l).length), best=Math.max(...c),mode=n>=3&&best/n>=.6&&c.filter(i=>i===best).length===1?String(c.indexOf(best)+1):'';
 summary.push({...keyed(player_id),club:rows[0].club,observations:n,games_sampled:sample.get(rows[0].h),line1:c[0],line2:c[1],line3:c[2],line4:c[3],frequent_line_model:mode,total_faceoffs:rows.reduce((s,r)=>s+r.f,0),games_7plus_faceoffs:rows.filter(r=>r.f>=7).length,first_date:rows[0].date,last_date:rows.at(-1).date});
}
const info=[...sample].map(([id,count])=>{let club=clubnames.VHL[id], sub=summary.filter(r=>r.club===club);return {club,games_sampled:count,players:sub.length,observations:sub.reduce((s,r)=>s+r.observations,0),frequent_line_model:sub.filter(r=>r.frequent_line_model).length,three_games_7plus:sub.filter(r=>r.games_7plus_faceoffs>=3).length}});
assert.equal(matched.length,done.size);
assert.equal(summary.reduce((s,r)=>s+r.observations,0),matched.length);
assert.equal(source.length+exclusions.length,games.length);
assert.equal(info.reduce((s,r)=>s+r.games_sampled,0),2*source.length);
const absent=missing.map(game=>({game,url:'https://online.vhlru.ru/online/'+(903995+game)+'.html',status:'no verified protocol'}));
write(root+'unavailable.csv',absent,['game','url','status']);
write(root+'observations.csv',matched);
write(root+'stats.csv',stats);
write(root+'frequencies.csv',summary);
write(root+'games.csv',source);
write(root+'clubs.csv',info);
write(root+'omitted.csv',exclusions,['game','date','url','reason']);
write(root+'unlinked.csv',uncertain,['game','date','club','line','jersey','name','role','reason','url']);
console.log({catalog:dict.size,verified_games:source.length,loaded:games.length,skipped:exclusions.length,observations:matched.length,unlinked:uncertain.length,players:summary.length,usual_line:summary.filter(r=>r.frequent_line_model).length,three_games_7plus:summary.filter(r=>r.games_7plus_faceoffs>=3).length,clubs:info.length,min_games:Math.min(...sample.values()),max_games:Math.max(...sample.values()),first:source[0]?.date,last:source.at(-1)?.date});
