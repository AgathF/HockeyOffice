// Launch with the bundled Node runtime and NODE_PATH pointing to its node_modules.
import fs from 'node:fs';
import {resolve,dirname,join} from 'node:path';
import {createRequire} from 'node:module';
import assert from 'node:assert/strict';
import {read,key,index,sum,round} from './lib.mjs';
const {Workbook,SpreadsheetFile}=createRequire(import.meta.url)('@oai/artifact-tool');
const [source,output,preview]=process.argv.slice(2);
const wb=Workbook.create(),root=resolve(source);
const totals=JSON.parse(fs.readFileSync(join(root,'totals.json'),'utf8'));
const get=name=>read(join(root,name+'.csv'));
const runs=get('careers'),fin=get('finance'),clubs=get('risk'),teams=get('focusNhl');
if(!totals.snapshot){
  assert.equal(clubs.length,84);assert.equal(fin.length,totals.seasons*84);
  assert.equal(totals.seasons,sum(runs,'seasons'));assert.equal(totals.days,sum(runs,'days'));
}
const ink='#152C43',teal='#006A68',blue='#164267',steel='#415D70',wine='#92382F';
const font='Calibri',F=(color,size=11,bold=false)=>({name:font,size,color,bold});
const C=n=>n<=26?String.fromCharCode(64+n):'A'+String.fromCharCode(38+n);
const formats={i:'#,##0',code:'0',pct:'0.0%',p2:'0.00%',m:'#,##0.00;[Red](#,##0.00);0.00',
  n:'0.00',dec:'0.0',s:'@'};
function display(x,fmt){
  if(x==null||x==='')return null;
  if(fmt==='s')return String(x);
  assert(Number.isFinite(+x),'Not a number '+x);
  switch(fmt){
    case 'm':return +x/1e6;
    case 'pct':case 'p2':return +x/100;
    default:return +x;
  }
}
function season(x){const y=Number(x.year);return y+'/'+String(y+1).slice(-2);}
const year=[season,'Сезон',106,'s'],id=['id','Карьера',94,'s'],league=['league','Лига',85,'s'],club=['name','Клуб',222,'s'];
const unit=['currency','Валюта',94,'s'];
const sheets=[],specs=[];
function table(name,title,note,list,columns,lock=2,accent=blue){
  const n=columns.length,last=C(n),end=list.length+5;
  assert(list.length>0&&n<=52);
  const sheet=wb.worksheets.add(name);
  sheets.push(sheet);
  const R=s=>sheet.getRange(s);
  function label(range,value,txt,height){
    const r=R(range);r.merge();r.values=[[value]];r.format.font=txt;
    r.format.horizontalAlignment='left';r.format.rowHeightPx=height;
  }
  sheet.showGridLines=false;
  R('A1:'+last+end).format.verticalAlignment='center';
  R('A1').format.rowHeightPx=10;
  label('A2:'+C(Math.min(n,8))+'2',title,F(ink,16,true),34);
  R('A2:'+last+'2').format.borders={bottom:{style:'thin',color:accent}};
  label('A3:'+C(Math.min(n,10))+'3',note,F(steel,11),26);
  R('A4').format.rowHeightPx=6;
  const block=R('A5:'+last+end),data=list.map(r=>columns.map(([key,,w,fmt='i'])=>display(typeof key==='function'?key(r):r[key],fmt)));
  block.values=[columns.map(c=>c[1]),...data];
  const t=sheet.tables.add('A5:'+last+end,true,'RC14Table'+sheets.length);
  t.style='TableStyleLight9';t.showFilterButton=true;
  const body=R('A6:'+last+end);
  body.format.font=F(ink,11);body.format.rowHeightPx=24;
  const top=R('A5:'+last+'5');
  top.format.fill=accent;top.format.font=F('#FFFFFF',11,true);
  top.format.horizontalAlignment='center';top.format.wrapText=true;top.format.rowHeightPx=48;
  for(let i=0;i<columns.length;i++){
    const [field,,width,fmt='i']=columns[i],c=C(i+1);
    R(c+'5').format.columnWidthPx=width;
    const range=R(c+'6:'+c+end);
    range.setNumberFormat(formats[fmt]);
    range.format.horizontalAlignment=fmt==='s'?'left':'right';
    if(['currentPct','u22Pct','verified','july','renewPct','paidDuePct'].includes(field)){
      const notice=['verified','july'].includes(field);
      range.format.fill=notice?'#FAEDE8':'#E5F4F2';range.format.font=F(notice?wine:teal,11,true);
    }
  }
  if(lock){sheet.freezePanes.freezeRows(5);sheet.freezePanes.freezeColumns(lock);}
  specs.push({name,end,n,columns,data,range:'A1:'+C(Math.min(n,10))+Math.min(end,12)});
  return {sheet,R,end,last,label};
}
const bad=totals.confirmed,units=get('units'),absence=sum(units,'none');
const summary=table('Приёмка','HockeyOffice 0.42   /   Приёмка RC14',
  (totals.snapshot?'Проверка шаблона':bad?'Выпуск отложить. НХЛ — '+bad+' выходов с отказом. ВХЛ — '+absence+' выходов без вратаря.':'Отчёт по одиночным карьерам.')+
  '   Даты с 01.08.2026 по 01.08.2030.',runs,[
    id,['club','Стартовый клуб',223,'s'],[r=>+r.dynamic?'Да':'Нет','Динамика',108,'s'],['through','Последняя дата',127,'s'],
    ['seasons','Сезоны',91],['days','Дни',94],['matches','Все матчи',109],['official','Офиц. игры',115],['technical','Тех. итог',105],
    ['points','Точки',96],['seed','Seed',101,'code'],['postings','Проводки',121],['paired','Пары',100]],0);
const {R,end,label}=summary;
for(const [i,r] of runs.entries())if(+r.endVerified!==1){
  const alert=R('A'+(i+6)+':E'+(i+6));alert.format.fill='#FAEDE8';alert.format.font=F(wine,11,true);
}
const line=end+1;
label('A'+line+':D'+line,'Итого по исходным карьерам',F(ink,11,true),29);
const totalCols=['E','F','G','H','I','J','L','M'];
for(const c of totalCols){
  const p=R(c+line);
  p.formulas=[['=SUM('+c+'6:'+c+end+')']];p.setNumberFormat('#,##0');
}
const total=R('A'+line+':M'+line);total.format.fill='#E5F4F2';total.format.font=F(ink,11,true);
total.format.borders={top:{style:'thin',color:teal}};
for(const [i,s] of [
  'Красным выделены незавершённые карьеры. Время их наблюдения включено в итоговые дни и матчи.',
  'Клубы и Финансы    ·    Фильтруйте по клубу и карьере. Денежные показатели даны в миллионах валюты строки.',
  'Сравнение    ·    Парная выборка по одинаковым карьерам и годам. В общей выборке только завершённые сезоны Integration.',
  'Лиги и НХЛ    ·    В таблице заявок одна встреча даёт два выхода команд. Отказы проверены до и после игры.',
  'Кадры    ·    Возраст и договоры на 1 августа. Доля времени учитывает регулярный чемпионат, включая вратарей.',
  'Составы    ·    Официальные протоколы. Первая строка показывает сезон «Югры» без вратаря в K3.',
  'Основа    ·    0.42.0-rc14-integration   /   '+totals.game+'   /   four'
].entries())label('A'+(line+2+i)+':L'+(line+2+i),s,F(steel,11),25);
specs[0].range='A1:M'+(line+8);
table('Клубы','Повторяемость зарплатного долга','Один случай — клуб в одной карьере за сезон. Восстановление означает отсутствие долга в следующий июль.',
  [...clubs].sort((a,b)=>b.july-a.july||b.lateDays-a.lateDays),[
  club,['league','Лига старта',113,'s'],unit,['clubYears','Случаи',96],['july','Долг в июле',111],['julyPct','С долгом',108,'pct'],
  ['affected','Карьер с долгом',122],['repeatRuns','Повтор в карьере',129],['allYears','Все 4 года',108],
  ['followed','Есть следующий июль',144],['recoveredNext','Погасили к нему',135],['recoveryPct','Восстановление',150,'pct'],
  ['unpaid90','Остаток через 90 дн.',132],['continuous','Подряд, дней',116],['peak','Пик долга, млн',123,'m'],
  ['cashMean','Касса, среднее',137,'m'],['currentPct','Текущая оплата',134,'pct'],['requests','Заявки фарма',125],['zeroPaid','Без выплат',105]],1,teal);
table('Финансы','Деньги клубов по сезонам','Млн RUB или USD. Расход включает выплаты. Помощь дана отдельно от доходов. Оплата текущего года учитывает старый долг в первую очередь.',
  fin,[
    club,id,year,league,unit,['opening','Касса 01.08',128,'m'],['income','Доход',128,'m'],['expense','Расход',128,'m'],
    ['aid','Помощь',116,'m'],['cash','Касса 31.07',128,'m'],['principal','Кредиты',110,'m'],
    ['openingArrears','Старый долг',116,'m'],['due','К выплате',115,'m'],['paid','Выплачено',118,'m'],
    ['overdue','Долг 31.07',115,'m'],['currentPct','Текущая оплата',122,'pct'],['lateDays','Дней долга',108],
    ['owner','Владелец',120,'m'],['region','Регион',111,'m'],['farmOut','Фармам',109,'m'],['farmIn','От головного',123,'m'],
    ['requests','Заявки',96],['farmAidIn','Помощь фарму',130,'m'],['transferIn','Продажи',115,'m'],['transferOut','Покупки',114,'m']],2,teal);
const group={all:'Вся лига',farm:'Фармы',independent:'Самостоятельные',parent:'Головные'};
table('Сравнение','Экономика в трёх расчётах','Период дан по номеру сезона. В строках «Вся лига» учтены все подгруппы. Finance сохраняет решения RC13.',
  get('comparison'),[
    [r=>({all:'Все',matched:'Парные',stable:'Та же лига и роль'})[r.sample],'Выборка',168,'s'],['model','Версия',132,'s'],['period','Период',96,'s'],
    league,[r=>group[r.group],'Группа',169,'s'],['runs','Карьеры',104],['clubYears','Клубо-лет',113],
    ['zeroPaid','Без выплат',108],['july','Долг 31.07',106],['julyPct','С долгом',112,'pct'],
    ['paidDuePct','Выплаты к срокам',133,'pct'],unit,['overdue','Долги, млн',135,'m'],['cashMean','Касса, ср. млн',137,'m'],
    ['aid','Помощь, млн',137,'m']],2,teal);
table('Лиги','Матчи трёх лиг','Броски и реализация относятся к подробным протоколам. В ВХЛ буллиты определены по счёту и личным голам.',
  get('leagues'),[
    year,league,[r=>+r.stage===1?'Регулярный':'Плей-офф','Этап',135,'s'],['games','Матчи',98],['technical','Тех. итог',104],
    ['goalsPerGame','Голы за игру',111,'n'],['measured','Подробные',121],['shotsPerGame','Броски за игру',119,'n'],
    ['shotPct','Реализация',126,'p2'],['savePct','Отражено',114,'p2'],['extraPct','После 60 мин',120,'pct'],
    ['overtime','Победа в ОТ',111],['shootouts','Буллиты',99],['simpleExtra','Доп. время ВХЛ без разбивки',150],
    ['shortGoalies','Менее 2 вратарей',129],['shortSkaters','Менее 18 полевых',131],['u22Pct','Время до 22 вкл.',128,'pct']],2);
table('НХЛ','Проверка заявок перед матчем','Полные сезоны. Сначала вся лига, затем семь клубов контроля. Отказы вне матча исключены.',
  [...get('north').map(r=>({...r,name:'Вся НХЛ'})),...teams],[
    club,year,['starts','Выходы',105],['bad','До игры',98],['verified','До и после без смены',126],
    ['placesGames','Места',96],['floorGames','Пол',87],['capGames','Потолок',101],['playoffCapGames','Потолок в кубке',123],
    ['contractsGames','Сверх 50',106],['peakContracts','Макс. договоров',125],['irExit','Выход из IR',114],['ltirExit','Снятия LTIR',115],
    ['recalls','Вызовы',98],['gamesUnder2','Менее 2 вратарей',126],['standby','EBUG в запасе',123],['ebugIce','EBUG в игре',120],
    ['maxOver','Сверх лимита, USD',151],['maxGap','До пола, USD',140]],2,wine);
const incidentType={floor:'Ниже пола',cap:'Выше потолка',places:'Лишние места',contracts:'Договоры',playoffCap:'Потолок плей-офф',registration:'Регистрация'};
table('Отказы','Отказ регистрации и проведённая игра','Все наблюдения, включая неполные сезоны. Устойчивый отказ требует неизменной основы и расчёта до и после игры.',
  get('denied'),[club,id,['date','Дата',128,'s'],[r=>incidentType[r.flags]??r.flags,'Причина',169,'s'],
    [r=>+r.confirmed?'Да':'Перепроверить','Устойчивый',145,'s'],['result','Счёт клуба',115,'s'],['contracts','Договоры',112],
    ['places','Места',99],['goalies','Вратари',107],['defenders','Защита',98],['forwards','Нападение',111],
    ['cap','Зачёт, USD',134],['ceiling','Предел, USD',134],['floor','К полу, USD',134],['minimum','Пол, USD',126],
    ['from','Точка повтора',136,'s']],2,wine);
const act=index(get('activity'),r=>key(r.year,r.league)),reg=index(get('leagues').filter(r=>r.stage==='1'),r=>key(r.year,r.league));
const development=get('age').map(r=>({...r,...act.get(key(r.year,r.league)),u22Pct:reg.get(key(r.year,r.league))?.u22Pct}));
table('Кадры','Составы и рынок','Снимок на 1 августа и события следующего за ним сезона. Пул России общий. Зарплата в млн валюты строки.',
  development,[
    ['year','Август',102,'code'],league,['active','В составе',109],['age','Возраст',104,'n'],['oldPct','35 и старше',123,'pct'],
    ['youngPct','До 22 вкл.',113,'pct'],['u22Pct','Время ≤ 22',112,'pct'],['u22Growth','Рост рейтинга ≤ 22',122,'n'],
    unit,['medianWage','Медиана',113,'m'],['p90Wage','90-й процентиль',135,'m'],['renewals','Продления',123],
    ['renewPct','Новая к старой',129,'pct'],['bridges','Короткие НХЛ',131],['foreignIn','Из других лиг',122],
    ['withGames','С играми',107],['free','Подписано СА',125],['freeMean','СА на рынке, ср.',132,'dec']],2);
const teamNames=index(units,r=>key(r.id,r.year,r.slot));
table('Составы','Составы в официальных матчах','За сезон каждой команды приведены число выходов с неполным составом и первая дата минимума полевых.',
  units.sort((a,b)=>b.none-a.none||a.minSkaters-b.minSkaters||b.under18-a.under18),[
    club,id,year,league,[r=>r.coverage==='full'?'Да':'Нет','Полный год',105,'s'],
    ['games','Выходы',95],['none','Без вратаря',106],['under12','Менее 12 полевых',104],['under18','Менее 18 полевых',104],
    ['minSkaters','Минимум полевых',102],['date','Дата',126,'s'],['goalies','Вратари',95],
    [r=>teamNames.get(key(r.id,r.year,r.opponent)).name,'Соперник',224,'s'],['score','Счёт клуба',97,'s'],
    ['from','Точка повтора',136,'s']],2,wine);
wb.recalculate();
for(const [c,field] of [['E','seasons'],['F','days'],['G','matches'],['H','official'],['I','technical'],['J','points']]){
  assert.equal(R(c+line).values[0][0],totals[field],field);
}
const previewDir=resolve(preview);fs.mkdirSync(previewDir,{recursive:true});
for(let i=0;i<specs.length;i++){
  const s=specs[i],sheet=sheets[i];
  const probe=await wb.inspect({kind:'table',sheetId:sheet.name,range:'A5:F7',include:'values,formulas',maxChars:500});
  assert(!/#REF!|#DIV\/0!|#VALUE!|#NAME\?|#N\/A|#NUM!/.test(probe.ndjson),s.name);
  assert.equal(sheet.tables.items.length,1);
  const png=await wb.render({sheetName:s.name,range:s.range,format:'png',scale:1});
  fs.writeFileSync(join(previewDir,(i+1)+'.png'),new Uint8Array(await png.arrayBuffer()));
  console.log(s.name,s.end-5,'rows');
}
const f=await SpreadsheetFile.exportXlsx(wb);
fs.mkdirSync(dirname(resolve(output)),{recursive:true});await f.save(resolve(output));
console.log('Saved',output);
