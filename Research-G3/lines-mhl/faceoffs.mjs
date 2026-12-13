import assert from 'node:assert/strict';
import { legacy, by, clubnames, read, write } from '../io.mjs';
const dir='lines-mhl/';
const games=by(JSON.parse(read(dir+'lineup-input.json')));
const reports=JSON.parse(read(dir+'faceoff-input.json'));
const players=by(legacy);
const stats=[],seen=new Set(),gameIDs=new Set();
const sum=(list,f)=>list.reduce((v,r)=>v+f(r),0);
for(const {id,totals} of reports){
  const game=games[id];
  assert(game&&!gameIDs.has(id)); gameIDs.add(id);
  const url='https://mhl.khl.ru/pdf/1440/'+id+'/game-'+id+'-ru.pdf';
  assert.equal(totals.length,2);
  assert.equal(totals[0].n,totals[1].n);
  assert.equal(totals[0].w+totals[1].w,totals[0].n);
  for(const [side,{club,n,w,facts,other}] of totals.entries()){
    assert.equal(game.clubs[side],club);
    const all=[...facts,...other];
    assert.equal(new Set(all.map(x=>x[0])).size,all.length);
    assert.equal(sum(all,x=>x[1]),n);
    assert.equal(sum(all,x=>x[2]),w);
    for(const [jersey,faceoffs,won] of facts){
      assert(Number.isInteger(faceoffs)&&Number.isInteger(won)&&faceoffs>0&&won>=0&&won<=faceoffs);
      const matches=game.facts.filter(([c,idx,line,j])=>c===club&&j===jersey);
      assert.equal(matches.length,1);
      const [,idx,line,,player_id]=matches[0];
      assert(!seen.has(player_id+'|'+game.date)); seen.add(player_id+'|'+game.date);
      const p=players[player_id];
      assert(p.league==='MHL'&&+p.club===club&&p.position!=='Вратарь');
      stats.push({player_id,date:game.date,club:clubnames.MHL[club],line,jersey,name:p.name,faceoffs,url,won});
    }
  }
}
write(dir+'stats.csv',stats);
const grouped=Object.values(Object.groupBy(stats,x=>x.player_id));
console.log({games:reports.length,clubs:new Set(stats.map(x=>x.club)).size,rows:stats.length,players:grouped.length,
    team_sides:sum(reports,r=>r.totals.length),draws_both_sides:sum(reports,r=>sum(r.totals,t=>t.n)),matched_draws:sum(stats,x=>x.faceoffs),matched_wins:sum(stats,x=>x.won),
    repeated:grouped.filter(group=>group.filter(x=>x.faceoffs>=7).length>=3).length});
