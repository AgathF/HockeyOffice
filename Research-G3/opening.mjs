import fs from 'node:fs';
import assert from 'node:assert/strict';
import {csv,by,write,json,as_of,season,legacy} from './io.mjs';
import {generate} from './match.mjs';
const date='2026-08-01',folder='opening/',leagues=['KHL','VHL','MHL','FA'];
fs.mkdirSync(folder,{recursive:true});
const rows=csv('players.csv'),now=by(csv('position-fit.csv'),'player_id'),ev=csv('position-evidence.csv'),identity=by(rows,'player_id');
const blocked=new Set(csv('review.csv').filter(r=>['quarantine','date_conflict','year_difference','name_collision','same_name_dob'].includes(r.reason)).map(x=>x.player_id));
const prepare=s=>s.normalize('NFD').replace(/\p{M}/gu,'').toLowerCase().replace(/[^a-z]/g,'');
const cm=v=>v.includes("'")?Math.round((parseInt(v)*12+parseInt(v.split("'")[1]))*2.54):+v;
const all=leagues.slice(0,3).flatMap(lg=>json('history-'+lg).flatMap(t=>t.players.map(([name,pos,birth,height,weight,hand,jersey])=>({name,pos,birth,height:cm(height),hand,jersey,url:t.url,lg,club:t.club,season:t.season}))));
assert.ok(all.every(x=>x.season==='2025-2026'&&x.url.endsWith('/2025-2026')));
const index=Object.groupBy(all,x=>prepare(x.name)+'#'+x.birth);
const link=Object.fromEntries(leagues.flatMap(lg=>generate(lg)).map(x=>[x.p.id,x.ep]));
const sourceBy=Object.groupBy(ev.filter(r=>r.observed_on<date&&['historic_slot','side_report'].includes(r.field)),r=>r.player_id);
const fields=['LW','C','RW','LD','RD','G','shoots','catches'],slots=fields.slice(0,6),fit=[],strict=[],evidence=[],warnings=[];
const original=by(legacy);
const heightAudit=rows.filter(p=>link[p.player_id]&&cm(link[p.player_id].height)>0&&Math.abs(cm(link[p.player_id].height)-original[p.player_id].height)>4).map(p=>({player_id:p.player_id,season,as_of,league:p.league,name:p.name,game_cm:original[p.player_id].height,ep_cm:cm(link[p.player_id].height),url:link[p.player_id].url,reason:'Свыше 4 см. Сверить измерения и идентичность. Исходная запись игры сохранена.'}));
write('height-review.csv',heightAudit);
const side=csv('inputs/defense-KHL.csv').filter(x=>x.date&&x.date<date&&+x.level>0);
for(let p of rows){
 const id=p.player_id, ep=link[id],key={player_id:id,season,as_of:date},isG=p.game_position==='G';
 let obj={...key,...Object.fromEntries(fields.map(x=>[x,'']))};
 function proof(field,value,row,kind,basis,confidence='low',observation=row.observation||''){
   evidence.push({...key,field,value,kind,observation,observed_on:row.observed_on||'',checked_on:as_of,source_season:row.source_season||'2025/26',url:row.url,confidence,basis,precision:row.observed_on?'day':'season'});
 }
 const warn=(reason,detail)=>warnings.push({...key,league:p.league,name:p.name,reason,detail});
 if(p.import_status==='HOLD'||+p.start_day>0){
   warn('excluded',p.import_status==='HOLD'?'HOLD':'Входит в игру с дня '+p.start_day);fit.push(obj);strict.push({...obj});continue
 }
 const events=sourceBy[id]||[];
 for(let r of events)proof(r.field,r.value,r,'fact',r.basis,r.confidence);
 for(let slot of slots){
   let a=events.filter(r=>r.field==='historic_slot'&&r.value===slot);
   if(new Set(a.map(x=>x.observed_on)).size>=2&&!isG){obj[slot]='1';proof(slot,'1',a.at(-1),'estimate','Опыт в двух или более датированных заявках до старта. См. все historic_slot.')}
 }
 for(let r of side.filter(x=>x.player_id===id)){
   let fact=events.find(q=>q.url===r.url&&q.value===r.slot);assert.ok(fact);
   obj[r.slot]=r.level;proof(r.slot,r.level,fact,'estimate','Опыт на стороне по датированному сообщению. Без переноса текущей формы.');
 }
 strict.push({...obj});
 if(!blocked.has(id)&&ep&&ep.birth===p.birth_source_raw.slice(-4)){
   let team=index[prepare(ep.name)+'#'+ep.birth]||[];
   let compatible=team.filter(x=>x.height&&Math.abs(x.height-cm(ep.height))<=4&&(x.pos==='G')===isG);
   if(team.length&&compatible.length!==team.length){warn('ambiguous',team.map(x=>x.name+' '+x.height+' '+x.pos).join(' / '));compatible=[]}
   if(compatible.length){
    const why='Архив EP за 2025/26. Совпали полное написание имени в EP и год, расхождение роста в двух записях EP до 4 см, проверен тип игрока. Клуб архивного сезона может быть другим. Поля переиздаются, день недоступен.';
    for(let r of compatible){
      r.observation=r.name+' · '+r.birth+' · '+r.height+' см · '+r.lg+' · '+r.pos;
      proof('profile',r.pos,r,'fact',why,'medium');
      if(!isG&&['L','R'].includes(r.hand))proof('archive_shoots',r.hand,r,'fact',why+' Поле Shoots.','medium');
    }
    let hands=new Set(compatible.map(q=>q.hand).filter(x=>['L','R'].includes(x)));
    if(!isG&&hands.size){
      const h=[...hands][0];
      if(hands.size===1&&now[id].shoots===h){
        obj.shoots=h;proof('shoots',h,compatible.find(x=>x.hand===h),'estimate','Реконструкция по архивному Shoots. Позднее расхождение блокирует перенос.','medium')
      }else warn('shoots_conflict',Array.from(hands).join('/')+' / '+(now[id].shoots||'Unknown'));
    }
    for(let s of slots){
      let supported=compatible.filter(x=>x.pos.split('/').includes(s));
      if(!supported.length)continue;
      let first=compatible.every(x=>x.pos.split('/')[0]===s);
      obj[s]=first?'3':'2';
      proof(s,obj[s],supported[0],'estimate',first?'Первая роль во всех найденных сезонных записях. Реконструкция, нет датированного протокола исполнения.':'Дополнительная роль или разный порядок в архивах. Реконструкция опыта.',first?'medium':'low');
    }
   }
 }else if(blocked.has(id))warn('identity','Сезонную привязку отложить до сверки личности.');
 fit.push(obj)
}
assert.equal(fit.length,2496);
const proofs=Object.groupBy(evidence,x=>x.player_id);
for(let [set,onlyDays] of [[fit,false],[strict,true]]){
 for(let obj of set)for(let f of fields)if(obj[f])assert.ok(proofs[obj.player_id]?.some(r=>r.field===f&&r.value===obj[f]&&(!onlyDays||r.precision==='day')),obj.player_id+'/'+f)
}
assert.ok(evidence.every(r=>r.url&&(!r.observed_on||r.observed_on<date)));
let coverage=leagues.map(league=>{
 let filter=r=>identity[r.player_id].league===league,subset=fit.filter(filter),count=field=>subset.filter(x=>x[field]).length;
 return {league,keys:subset.length,available_in_game:subset.filter(x=>identity[x.player_id].start_day==='0').length,archive_profile:new Set(evidence.filter(x=>filter(x)&&x.field==='profile').map(x=>x.player_id)).size,dated_fit:strict.filter(x=>filter(x)&&slots.some(k=>x[k])).length,fit_any:subset.filter(x=>slots.some(k=>x[k])).length,...Object.fromEntries(fields.map(f=>[f,count(f)]))}
});
write(folder+'position-fit.csv',fit);write(folder+'dated-only.csv',strict);write(folder+'position-evidence.csv',evidence);
write(folder+'review.csv',warnings);write(folder+'coverage.csv',coverage);
console.table(coverage)
