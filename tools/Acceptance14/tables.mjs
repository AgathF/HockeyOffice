// Refresh only the data regions in an edited report. Prose and release decision are authored separately.
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import assert from 'node:assert/strict';
import {read,key,sum,index,unique,groups,mean,pct,years,leagues,round} from './lib.mjs';
const [base,data]=process.argv.slice(2),root=resolve(base),input=resolve(data??join(root,'data'));
const get=name=>read(join(input,name+'.csv')).map(r=>Object.fromEntries(Object.entries(r).map(([k,v])=>[k,v!==''&&Number.isFinite(+v)?+v:v])));
const missing=x=>x==null||x==='';
const f=(n,d=0)=>missing(n)?'—':n.toLocaleString('ru-RU',{minimumFractionDigits:d,maximumFractionDigits:d});
const m=(n,d=1)=>missing(n)?'—':f(n/1e6,d),p=(n,d=1)=>missing(n)?'—':f(n,d)+'%';
const y=n=>n+'/'+String(n+1).slice(-2);
const grade=(v,l)=>f(v)+' / '+f(l);
const source=get('careers'),north=get('north'),focus=get('focusNhl'),liq=get('liquidity');
const clubNames=['Лада','Трактор','СКА','АКМ','Югра','Норильск','Буран','Калуга'];
const risk=get('risk'),comp=get('comparison'),activity=get('activity'),age=get('age'),sports=get('leagues');
const roster=get('seasonFacts'),hot=get('byClub'),positions=get('position'),draft=get('draft');
const ag=index(age,r=>key(r.year,r.league)),rg=index(sports.filter(r=>r.stage===1),r=>key(r.year,r.league));
const table=(s,rows)=>{
  const cells=a=>'| '+a.join(' | ')+' |',h=s.split('|');
  for(const a of rows){assert.equal(a.length,h.length);assert(!a.some(v=>v==null||v===''));}
  return [cells(h),cells(h.map(()=>'---')),...rows.map(cells)].join('\n');
};
const tables={};
tables.volume=table('ID|Клуб|Seed|Динамика|3 года|Сезоны|Дни|Матчи|Офиц.|Точки|Минуты',
  source.map(r=>[r.id,r.club,r.seed,r.dynamic?'да':'нет',r.year3?'да':'нет',r.seasons,f(r.days),f(r.matches),f(r.official),r.points,f(r.wallSec/60,1)]));
for(const [k,stage] of [['regular',1],['cup',2]]){
  tables[k]=table('Лига|Сезон|Матчи|Голы|Броски|Реал.|Отраж.|После 60|ОТ|БУЛ|Доп. без разбивки',
    sports.filter(r=>r.stage===stage).map(r=>[r.league,y(r.year),f(r.games),f(r.goalsPerGame,2),f(r.shotsPerGame,1),
      p(r.shotPct,2),p(r.savePct,2),p(r.extraPct),f(r.overtime),f(r.shootouts),f(r.simpleExtra)]));
}
const units=get('units').filter(r=>r.coverage==='full');
tables.health=table('Лига|Сезон|Травмы|Вратари|От 24 дней|Дней по диагнозам|Менее 2 ВР¹|Без ВР|Менее 18 полевых|Менее 12 полевых',
  roster.map(r=>{
    const a=sports.filter(s=>s.year===r.year&&s.league===r.league);
    const b=units.filter(s=>s.year===r.year&&s.league===r.league);
    return [r.league,y(r.year),f(r.injuries),f(r.goalieInjuries),f(r.long),f(r.injuryDays),f(sum(a,'shortGoalies')),f(sum(b,'none')),f(sum(a,'shortSkaters')),f(sum(b,'under12'))];
  }));
tables.north=table('Сезон|Выходы|Сигнал до|Подтверждён|Потолок|Места|Пол|Кубок, потолок|Без игры¹',
  north.map(r=>[y(r.year),f(r.starts),f(r.bad),f(r.verified),r.capGames,r.placesGames,r.floorGames,r.playoffCapGames,r.withoutGame]));
tables.focus=table('Клуб|Выходы|Подтверждён|Снятия IR|Снятия LTIR|Вызовы|Менее 2 ВР|EBUG запас / лёд|Макс. договоров',
  [...groups(focus,'name')].map(([name,a])=>[name,f(sum(a,'starts')),sum(a,'verified'),sum(a,'irExit'),sum(a,'ltirExit'),sum(a,'recalls'),
    sum(a,'gamesUnder2'),grade(sum(a,'standby'),sum(a,'ebugIce')),Math.max(...a.map(r=>r.peakContracts))]));
const order=['RC13','Finance','Integration'];
const grid=(period,filter)=>table('Лига|Модель|Карьеры|Клубо-лет|Без выплат|Долг в июле|Доля|Выплаты к срокам|Касса ср., млн',
  leagues.flatMap(l=>order.map(tag=>comp.find(x=>x.period===period&&x.sample==='matched'&&x.group==='all'&&x.league===l&&x.model===tag)))
    .filter(x=>x&&filter(x)).map(r=>[r.league,r.model,r.runs,f(r.clubYears),r.zeroPaid,r.july,p(r.julyPct),p(r.paidDuePct,2),m(r.cashMean)]));
tables.matched=grid('1-4',()=>true);
tables.primary=grid('1-3',()=>true);
tables.like=table('ВХЛ|Модель|Клубо-лет|Без выплат|Долг в июле|Доля|Выплаты к срокам|Касса ср., млн',
  ['farm','independent'].flatMap(k=>order.map(tag=>comp.find(x=>x.period==='1-4'&&x.sample==='stable'&&x.group===k&&x.league==='ВХЛ'&&x.model===tag)))
    .map(r=>[r.group==='farm'?'Фарм':'Самост.',r.model,r.clubYears,r.zeroPaid,r.july,p(r.julyPct),p(r.paidDuePct,2),m(r.cashMean)]));
const types={all:'ВХЛ',farm:'Фарм',independent:'Самост.'};
tables.cash=table('Лига|Сезон|Клубо-лет|Долг 31.07|Старый долг через 90 дн.|Текущая оплата|Сроки ср., млн|Касса, медиана|Касса > расхода',
  liq.filter(r=>r.role==='all').map(r=>[r.league,y(r.year),r.clubs,grade(r.july,r.clubs),r.tracked90?grade(r.debt90,r.tracked90):'—',
    p(r.currentPct,2),m(r.dueAvg),m(r.cashMdn),r.overAnnual]));
tables.farms=table('ВХЛ|Сезон|Клубо-лет|Долг 31.07|Текущая оплата|Сроки ср., млн|Взносы, млн|Помощь, млн|Заявки / выплаты',
  liq.filter(r=>r.role!=='all').map(r=>[types[r.role],y(r.year),r.clubs,r.july,p(r.currentPct,2),m(r.dueAvg),m(r.farmIn),m(r.aid),
    r.role==='farm'?grade(r.requests,r.aidGranted):'—']));
const riskTable=b=>table('Клуб|Долг 31.07|Карьер с повтором|Все годы|Чистый следующий июль|Пик, млн|Подряд, дн.|Текущая оплата|Касса ср., млн',
  b.map(r=>[r.name,grade(r.july,r.clubYears),grade(r.repeatRuns,r.runs),r.allYears,r.followed?grade(r.recoveredNext,r.followed):'—',m(r.peak),
    r.continuous,p(r.currentPct,2),m(r.cashMean)]));
tables.clubs=riskTable(clubNames.map(n=>risk.find(r=>r.name===n)));
tables.repeat=riskTable(risk.filter(r=>!clubNames.includes(r.name)).sort((a,b)=>b.allYears-a.allYears||b.july-a.july||a.currentPct-b.currentPct).slice(0,8));
tables.clubbefore=table('Клуб|Наблюдений|Долг RC13|Долг Finance|Долг Integration|Оплата RC13|Оплата Finance|Оплата Integration',
  clubNames.map(name=>{
    const a=order.map(model=>hot.find(r=>r.name===name&&r.period==='1-4'&&r.model===model));
    return [name,a[0].clubYears,...a.map(r=>r.july),...a.map(r=>p(r.paidDuePct))];
  }));
tables.market=table('Лига|Сезон|Продления|Из них с ростом|Новая к старой|Короткие|СА|Обмены|Из других лиг|С игрой|От 300 мин',
  activity.map(r=>[r.league,y(r.year),f(r.renewals),f(r.raised),p(r.renewPct),f(r.bridges),f(r.free),f(r.swapRecords),
    f(r.foreignIn),f(r.withGames),f(r.with300)]));
tables.people=table('Лига|Август|Карьер|Возраст|35+|До 22 вкл.|Время ≤ 22|Остались¹|Рост¹|Медиана, млн|P90, млн|Пул СА, ср.',
  age.map(r=>[r.league,r.year,r.runs,f(r.age,2),p(r.oldPct),p(r.youngPct),p(rg.get(key(r.year,r.league))?.u22Pct),p(r.u22Stayed),
    f(r.u22Growth,2),m(r.medianWage,2),m(r.p90Wage,2),f(r.freeMean,1)]));
tables.draft=table('Драфт|Выборы|Подписали|В основе|С минутами|Полных лет после',
  [...groups(draft,r=>key(r.year,r.observed)).values()].map(a=>[a[0].year,f(sum(a,'picks')),f(sum(a,'signed')),f(sum(a,'roster')),f(sum(a,'played')),a[0].observed]));
tables.transition=table('Лига|Сезон|Клубо-лет|Сменили лигу|Сменили родителя|Превышения в дни игр|Годовой сбор, млн',
  positions.map(r=>[r.league,y(r.year),r.slots,r.changed,r.changeParent,r.overGames,m(r.levy,2)]));
const target=join(root,'Report.md');
const out=fs.readFileSync(target,'utf8').replace(/\r/g,'').replace(/<!-- table:(\w+) -->[\s\S]*?<!-- end -->/g,(_,name)=>{
  assert(Object.hasOwn(tables,name),name);
  return '<!-- table:'+name+' -->\n'+tables[name]+'\n<!-- end -->';
});
fs.writeFileSync(target,out);
console.log('Updated',out.match(/<!-- table:/g)?.length,'tables');
