// Node.js 20+. Use only the included, hand-checked game and identity digest.
import { readFileSync, writeFileSync } from 'node:fs';
import { strict as assert } from 'node:assert';
const root=new URL('./',import.meta.url);
const {people,matches}=JSON.parse(readFileSync(new URL('match-input.json',root),'utf8'));
const fmt=v=>/[",\n\r]/.test(String(v))?'"'+String(v).replaceAll('"','""')+'"':String(v);
const save=(file,headers,rows)=>writeFileSync(new URL(file,root),[headers,...rows.map(row=>row.map(fmt).join(','))].join('\r\n')+'\r\n','utf8');
const persons=new Map(people.map(([id,n,latin,no,club])=>[id,{n,latin,no,club,rows:[]}]));
assert.equal(persons.size,people.length);
const seen=new Set(),gameIds=new Set(),states=new Map(),res=[],stats=[];
const inc=(m,k)=>m.set(k,(m.get(k)??0)+1);
for(const [date,url,h,a,events] of matches.sort((x,y)=>x[0].localeCompare(y[0])||x[1].localeCompare(y[1]))){
  assert.match(date,/^2026-(09|10|11|12)-\d\d$/);assert.ok(date<='2026-12-06');assert.ok(h!==a);
  assert.match(url,/^https:\/\/hawk\.ru\/match-center\/\d+\/$/);
  assert(!gameIds.has(url));gameIds.add(url);
  const cnt=new Map();
  for(const club of [h,a])inc(states,club);
  for(const [id,line,fo] of events){
    const p=persons.get(id);assert.ok(p && [h,a].includes(p.club));
    const key=id+'|'+date;assert(!seen.has(key),key);seen.add(key);
    assert([1,2,3,4].includes(line));assert(Number.isInteger(fo)&&fo>=0&&fo<=60);
    inc(cnt,p.club+line);assert(cnt.get(p.club+line)<=5);
    p.rows.push({date,line,fo});
    res.push([id,date,p.club,'',line,url,'high','Заявлен в звене '+line+' · №'+p.no+' '+p.latin+' · вбрасываний за матч '+fo+'. Фланг не указан.']);
    stats.push([id,date,p.club,line,p.no,p.latin,fo,url]);
  }
}
const summary=[];
for (const [id,p] of persons) {
  const cnt=[1,2,3,4].map(l=>p.rows.filter(r=>r.line===l).length);
  const n=p.rows.length;
  assert(n>0);
  const top=Math.max(...cnt);
  const mode=n>=3 && top/n>=0.60 && cnt.filter(x=>x===top).length===1?String(1+cnt.indexOf(top)):'';
  summary.push([id,'2026/27','2026-12-13',p.club,n,states.get(p.club),...cnt,mode,p.rows.reduce((s,r)=>s+r.fo,0),p.rows.filter(r=>r.fo>=7).length,p.rows.at(0).date,p.rows.at(-1).date]);
}
assert.equal(states.size,22);
save('observations.csv','player_id,date,club,slot,line,url,confidence,basis',res);
save('stats.csv','player_id,date,club,line,jersey,name_en,faceoffs,url',stats);
save('frequencies.csv','player_id,season,as_of,club,observations,games_sampled,line1,line2,line3,line4,frequent_line_model,total_faceoffs,games_7plus_faceoffs,first_date,last_date',summary);
save('games.csv','date,home,away,linked_skaters,url',matches.map(([dt,url,h,a,ev])=>[dt,h,a,ev.length,url]));
save('clubs.csv','club,games_sampled,players,observations,frequent_line_model,three_games_7plus',Array.from(states,([club,ng])=>{let u=summary.filter(r=>r[3]===club);return [club,ng,u.length,u.reduce((s,r)=>s+r[4],0),u.filter(r=>r[10]).length,u.filter(r=>r[12]>=3).length]}));
console.log(JSON.stringify({games:gameIds.size,clubs:states.size,players:persons.size,observations:seen.size,frequent_line:summary.filter(r=>r[10]).length,three_games_7plus:summary.filter(r=>r[12]>=3).length,min:Math.min(...states.values()),max:Math.max(...states.values()),first:matches[0][0],last:matches.at(-1)[0]}));