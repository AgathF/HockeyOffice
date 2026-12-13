// Offline conversion of verified, pre-matched MHL line assignments. Input does not store full dates of birth again.
import assert from 'node:assert/strict';
import { legacy, by, clubnames, norm, json, read, write } from '../io.mjs';
const dir='lines-mhl/';
const games=JSON.parse(read(dir+'lineup-input.json'));
const roster=by(json('rosters-MHL'),'club');
const players=legacy.filter(p=>p.league==='MHL'&&p.position!=='Вратарь');
const rows=[],log=[],dates=new Set(),gameIDs=new Set();
const clubs=clubnames.MHL;
for(const g of games){
  assert(!gameIDs.has(g.id)&&/^903\d{3}$/.test(g.id));
  assert(g.date>='2026-09-01'&&g.date<='2026-12-12');
  gameIDs.add(g.id);
  const url='https://mhl.khl.ru/pdf/1440/'+g.id+'/game-'+g.id+'-start-ru.pdf';
  const jerseys=new Set(),units={};
  for(const [club,index,line,jersey,id] of g.facts){
    const [referenceNumber,position,full,birth]=roster[club].players[index];
    const names=full.split(' ');
    const choices=players.filter(p=>+p.club===club&&p.birth===birth.slice(-4)&&p.position.toLowerCase()===position&&
      norm(p.name)===norm(names[0]+names.at(-1)));
    assert.equal(choices.length,1,id+' triplet');
    assert.equal(choices[0].id,id);
    assert(g.clubs.includes(club)&&line>=1&&line<=4&&id!=='mhl1073868196');
    assert(!dates.has(g.date+'|'+id));
    dates.add(g.date+'|'+id);
    assert(!jerseys.has(club+'|'+jersey),'duplicate number '+g.id+' '+jersey);
    jerseys.add(club+'|'+jersey);
    const unit=club+'|'+line;
    units[unit]=(units[unit]||0)+1;
    assert(units[unit]<=5);
    const same=+referenceNumber===jersey;
    const basis='Заявка МХЛ · №'+jersey+' · '+position+' · звено '+line+
      '. ФИО, дата рождения, клуб и амплуа сверены.'+(same?'':' Номер в сезонной заявке отличается.')+' Фланг не указан.';
    rows.push({player_id:id,date:g.date,club:clubs[club],slot:'',line,url,confidence:same?'high':'medium',basis});
  }
  log.push({game_id:g.id,date:g.date,home:clubs[g.clubs[0]],away:clubs[g.clubs[1]],source_skaters:g.total,matched:g.facts.length,omitted:g.total-g.facts.length,url});
}
const usage=Object.groupBy(rows,r=>r.player_id);
const frequencies=Object.entries(usage).map(([id,items])=>{
  const counts=[1,2,3,4].map(l=>items.filter(x=>x.line===l).length);
  const most=Math.max(...counts);
  return {player_id:id,club:items[0].club,dates:items.length,first:items[0].date,last:items.at(-1).date,
    line_1:counts[0],line_2:counts[1],line_3:counts[2],line_4:counts[3],
    usual_line_estimate:items.length>=3&&most/items.length>=.6?counts.indexOf(most)+1:''};
});
const report=Object.entries(clubs).map(([code,club])=>{
  const seen=frequencies.filter(x=>x.club===club);
  return {club_id:code,club,games:games.filter(g=>g.clubs.includes(+code)).length,
    observations:rows.filter(x=>x.club===club).length,skaters:players.filter(p=>p.club===code).length,
    observed:seen.length,repeated_3:seen.filter(x=>x.dates>=3).length,usual_line:seen.filter(x=>x.usual_line_estimate).length};
});
write(dir+'observations.csv',rows);
write(dir+'games.csv',log);
write(dir+'frequencies.csv',frequencies);
write(dir+'clubs.csv',report);
console.log({games:games.length,clubs:report.length,first:games[0].date,last:games.at(-1).date,source:log.reduce((a,g)=>a+g.source_skaters,0),rows:rows.length,
    high:rows.filter(x=>x.confidence==='high').length,medium:rows.filter(x=>x.confidence==='medium').length,roster:players.length,observed:frequencies.length,
    repeated_3:frequencies.filter(x=>x.dates>=3).length,usual_line:frequencies.filter(x=>x.usual_line_estimate).length,clubMin:Math.min(...report.map(x=>x.games)),clubMax:Math.max(...report.map(x=>x.games))});
