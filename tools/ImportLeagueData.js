// Usage: node tools/ImportLeagueData.js <directory containing reg.html, stats.html, salary.html>
const fs=require('fs'),path=require('path');
const root=path.join(__dirname,'..'),snapshot=process.argv[2];
if(!snapshot)throw new Error('Provide the directory of the three Sport-Express source pages.');
const read=f=>fs.readFileSync(f,'utf8').replace(/^\uFEFF/,'');
const money=read(path.join(snapshot,'salary.html'));
const start=money.indexOf('"players":[',money.indexOf('"playersBySeason"'))+10;
const end=money.indexOf('],"commands":[{"id":',start);
if(start<10||end<start)throw new Error('Unrecognised salary table.');
const wages=JSON.parse(money.slice(start,end+1));
const stat=f=>JSON.parse(read(path.join(snapshot,f+'.html')).match(/<script id="__NEXT_DATA__"[^>]*>(.*?)<\/script>/s)[1]).props.pageProps.vm.components.statsByPlayers.stats.groups;
const norm=s=>s.toLowerCase().replace(/ё/g,'е').replace(/[^а-яa-z0-9]/g,'').replace(/й/g,'и');
const club=s=>norm(s).replace('металлургмг','металлург').replace('динамомн','динамоминск').replace(/^динамом$/,'динамомосква').replace('хксочи','сочи').replace('шанхаи','шанхаи').replace('шанхаидрэгонс','шанхаидраконы');
const aliases={'Сэм Анас':'Сэм Энэс','Александр Хмелевский':'Александр Хмелевски'};
const key=s=>norm(aliases[s]||s).replace(/сэм(?:энас|энэс|анас)/,'сэмэнас').replace('хмелевскии','хмелевски');
const rows=f=>read(path.join(root,f)).trim().split(/\r?\n/).slice(1).map(l=>l.split(';'));
const roster=rows('LeaguePlayers.csv'); const clubs=rows('LeagueClubs.csv').map(r=>r[0]);
const allStats=[],salary=[],matched=new Set();
for(const [file,season] of [['reg',2025],['stats',2026]]){
 const groups=stat(file);for(const r of roster){
 const entries=groups.slice(0,2).flatMap(g=>g.players).filter(t=>key(t.player.firstName+' '+t.player.lastName)===key(r[2]));
 if(!entries.length||new Set(entries.map(t=>t.player.id)).size!==1)continue;
 // Pick the combined line if offered; never sum a combined row and individual club lines.
 const t=entries.sort((a,b)=>b.paramsValue.find(x=>x.code==='matches').value-a.paramsValue.find(x=>x.code==='matches').value)[0];
 const v=Object.fromEntries(t.paramsValue.map(x=>[x.code,x.value]));const goalie=t.role.code==='goalkeeper';const gp=goalie?v.matchesOnIce:v.matches;
 if(!(gp>0))continue;
 const clock=String(v.onIce).split(':').map(Number);const sec=goalie?+v.onIce:gp*(clock[0]*60+clock[1]);
 if(!Number.isFinite(sec))throw Error(r[2]);
 allStats.push([r[0],season,gp,goalie?v.goalsPlus:v.goals,v.pass,v.shots,goalie?v.saves:'',sec,v.bodyCheckCount??'',v.obstructionShots??'',v.faceOff??'',v.faceOffWinning??'',t.player.id,t.team.name]);matched.add(r[0]);
 }}
for(const r of roster){
 const matches=wages.filter(t=>key(t.firstName+' '+t.lastName)===key(r[2]) && t.commands.some(c=>club(c.name)===club(clubs[+r[1]])));
 if(matches.length!==1)continue;const t=matches[0],team=t.commands.find(c=>club(c.name)===club(clubs[+r[1]]));
 // Samoylov renegotiated in August. Keep his separately sourced opening contract.
 if(r[0]==='sam'|| !(t.bonus>0))continue;
 salary.push([r[0],r[1],t.bonus,r[2]==='Александр Барабанов'?24:'',t.isJunior?1:0,'https://www.sport-express.ru/hockey/khl/money/2026-2027/'+team.tag+'/']);
}
function write(file,header,rows){fs.writeFileSync(path.join(root,file),header+'\n'+rows.map(r=>r.join(';')).join('\n')+'\n');}
write('LeagueSkillInputs.csv','id;season;games;goals;assists;shots;saves;seconds;hits;blocks;draws;drawsWon;sourcePlayerId;sourceClub',allStats);
write('LeaguePay.csv','id;openingClub;baseMillions;commercialMillions;capExemptAtSnapshot;source',salary);
console.log('STATS',roster.length,matched.size,allStats.filter(x=>x[1]===2025).length,allStats.filter(x=>x[1]===2026).length,'WAGES',salary.length);
