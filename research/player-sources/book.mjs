// Private registry. Resolve the workstation spreadsheet runtime via NODE_PATH.
import {createRequire} from 'node:module'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {join,dirname} from 'node:path'
import fs from 'node:fs'
const req=createRequire(import.meta.url)
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const base=dirname(fileURLToPath(import.meta.url)), local=join(base,'local'),out=join(base,'outputs','player-sources-v1')
fs.mkdirSync(out,{recursive:true})
const data=JSON.parse(fs.readFileSync(join(local,'register.json'),'utf8')),a=data.counts
const w=Workbook.create(),front=w.worksheets.add('Обзор')
const ink='#152C45',sea='#006864',dark='#204E6E',aqua='#DFF4EE',pale='#E9F1F8',white='#FFFFFF',slate='#35506A',warm='#FFF2D8',orange='#8E460F'
const col=i=>String.fromCharCode(i+65)
const fmt=(color=ink,bold=false,size=10,fill)=>({...(fill?{fill}:{}),font:{name:'Calibri',bold,size,color},verticalAlignment:'center',wrapText:true})
function band(s,where,text,fill,color=ink,size=11,bold=false,h=28){
 let r=s.getRange(where)
 r.merge();r.values=[[text]]
 r.format={...fmt(color,bold,size,fill),rowHeight:h}
}
const seen=[['Обзор','A1:H25']]
let n=0
function table(name,note,defs,rows,minH=31){
 const s=w.worksheets.add(name),r=addr=>s.getRange(addr)
 s.showGridLines=false;n++
 const cols=defs.split('|').map(z=>z.split('~')),last=col(cols.length-1),end=rows.length+4
 let cut=0,px=0
 while(px<123 && cut<cols.length)px+=Number(cols[cut++][1])
 const right=col(cut-1)
 band(s,'A2:'+right+'2',name+'   /   '+rows.length.toLocaleString('ru-RU'),null,ink,16,true,30)
 band(s,'A3:'+right+'3','  '+note,pale,slate,11,false,39)
 r('A4:'+last+'4').values=[cols.map(z=>z[0])]
 if(rows.some(row=>row.length!==cols.length))throw Error(name+' columns')
 for(let j=0;j<rows.length;j+=400){
  const chunk=rows.slice(j,j+400).map(row=>row.map(v=>v===''?null:v??null))
  r('A'+(5+j)+':'+last+(4+j+chunk.length)).values=chunk
 }
 const tab=s.tables.add('A4:'+last+end,true,'Origins'+n)
 tab.style='TableStyleLight9';tab.showFilterButton=true
 r('A4:'+last+'4').format={...fmt(white,true,10,sea),rowHeight:35}
 r('A5:'+last+end).format={...fmt(ink,false,10),rowHeight:minH}
 cols.forEach(([label,width,kind],i)=>{
  let c=col(i),b=r(c+'5:'+c+end)
  r(c+'4').format.columnWidth=Number(width)
  if(+width<=18)b.format.horizontalAlignment='center'
  if(kind==='key')b.format.font={name:'Calibri',bold:true,color:dark,size:10}
  if(kind==='date')b.setNumberFormat('dd.mm.yyyy')
  if(kind==='num')b.setNumberFormat('#,##0')
  if(kind==='dec')b.setNumberFormat('0.00')
  if(kind==='url')b.format.font={name:'Calibri',size:10,color:'#165782'}
 })
 rows.forEach((row,i)=>{
  const lines=Math.max(...row.map((v,j)=>typeof v==='string'?Math.ceil(v.length/(Number(cols[j][1])*.86)):1))
  const height=Math.max(minH,lines*15+6)
  if(height>minH)r('A'+(5+i)).format.rowHeight=height
 })
 s.freezePanes.freezeRows(4)
 seen.push([name,'A1:'+right+'8'])
 return s
}
const first=['K2','K5','K6','D1','N2','K1','K3','K4','K7','K8','K9','K10','K11','K12','K13','K14','K15','K16','K17','K18','K19','K20','K21','K22','K23','V1','V2','V3','V4']
const rank=k=>first.includes(k)?first.indexOf(k):first.length
const sources=data.catalog.sort((x,y)=>rank(x[0])-rank(y[0]))
const cat=table('Источники','Статус относится к конкретному показателю. Для одной площадки может быть несколько строк. Разрешение на просмотр не означает права на массовую выгрузку.',
 'Код~10~key|Ресурс~26~key|Статус~20|Что можно добавить~59|Лига~14|Уже использовали~41|Происхождение~26|Ограничения~62|URL~73~url',
 sources.map(x=>[x[0],x[2],x[4],x[6],x[1],x[5],x[3],x[7],x[8]]),59)
sources.forEach((z,i)=>{
 const r=cat.getRange('C'+(5+i))
 if(['Запросить','Уточнить'].includes(z[4]))r.format={...fmt(orange,true,10,warm)}
 if(['Расширить','Новый источник','Новое поле'].includes(z[4]))r.format={...fmt(sea,true,10,aqua)}
})
table('Навыки','E означает подстановку в v5.1. Уровни A–D и текущие признаки взяты из Evidence51. Коды ведут на лист «Источники». Видео требует разметки.',
 'Профиль~14|Навык~26~key|С E~10~num|Всего~10~num|Источники~21|Что проверять~56|Какой вывод ограничен~57|Признаки v5.1~44|Ключ~24|A~10|B~10|C~10|D~10|Первая ссылка~69~url',data.skills,48)
const pilotRows=data.sample.map(x=>[x[0],x[2],x[3],x[4],x[6],x[7],x[8],x[9],x[10],null,x[12],x[5],x[1],x[13],x[14],x[15]])
const pilot=table('Примеры','Проверка пригодности источников. Девять пиков НХЛ за короткие отрезки остаются кандидатами. Передачи вратаря приведены отдельно по стадиям. Оценки не менялись.',
 'Игрок~25~key|Лига~10|Сезон~13|Этап~10|Игры~10|Показатель~21|Значение~14|База~11|Исходная мера~19|Расчёт~14~dec|Ед.~10|Клуб~21|Общий ID~16|Как проверено~51|Основной URL~76~url|Дополнение~60~url',pilotRows,52)
for(const [i,x] of data.sample.entries()){
 const k=5+i
 const f=x[2]==='НХЛ'?'G'+k+'*1.609344':x[12]==='м/мин'?'G'+k+'*60000/H'+k:'100*G'+k+'/H'+k
 pilot.getRange('J'+k).formulas=[['=ROUND('+f+',2)']]
}
pilot.getRange('J5:J17').format.fill=aqua
const pRows=data.per.map(x=>[x[0],x[1],x[5],x[18],x[6],x[7],x[8],x[9],x[10],x[11],x[2],x[3],x[4],x[17],x[12],x[13],x[14],x[16],x[15]])
table('Игроки','Все 554 профиля КХЛ. Матчи считаются для полевых с положительным временем. Номер шага относится к одноимённой очереди на листе «Матчи». Пусто означает отсутствие привязки.',
 'Игрок~28~key|Поз.~9|Пик до проверки~19|Игр в архиве~13|Игр лиги~12|Игр клуба без DC в v1~15|Шаг лиги~12|Шаг клуба~12|Сезоны EDGE на проверку~22|Пример~23|Клуб на старте~23|В КХЛ за 25/26~27|Общий ID~17|ID профиля~16|Клюшка v5.1~12|За воротами v5.1~14|Всего E~12|Новые источники KHL v1~39|Источники по ID во всех версиях~80',pRows,36)
const tRows=data.trials.map(([kind,order,day,stage,clubs,...tail])=>[kind,order,Date.parse(day+'T00:00:00Z')/86400000+25569,stage,clubs,...tail])
table('Матчи','Две независимые очереди. В «КХЛ» проверяется доступность поля скорости, в «Клубе» — дистанции. На каждом шаге выбрано больше всего ещё не встречавшихся игроков без пика.',
 'Очередь~14~key|Шаг~10|Дата~17~date|Этап~11|Пара клубов~40|В игре без пика~14|Впервые~14|Всего разных~16|Ссылка из архива~56~url',tRows,30)
table('Уже брали','Одна строка на сочетание версии, таблицы и источника. ID уникальны внутри строки. Итоги разных таблиц и версий пересекаются. Годы начала показаны от первого до последнего.',
 'Версия~14|Таблица~22~key|Источник~41|Строк~13~num|ID~11~num|URL~10~num|Годы~15|Стадии~19|Лиги~52|Содержание~43|Поля~64|Тип~23|Пример URL~70~url',data.usage,39)
table('Ссылки КХЛ','Архив Sources из KHL Evidence v1. Числа отражают строки Facts по всем лигам старта. Включены адреса для сверки и методики без прямых наблюдений. Актуальность всех ссылок повторно не проверялась.',
 'Домен~30~key|Разделы~27|Годы~20|Стадии~14|Игроков~13|Ранее~11|Новые~12|Смены~12|Повтор~12|Показатели~56|URL~75~url',data.refs,36)
table('Архив НХЛ','Подлинные формулировки из NHL-Opening v3. Более поздние PlayerSkills могли использовать другие каналы. Например, MoneyPuck позже вошёл в расчёты 5 на 5 косвенно.',
 'Ресурс~23~key|Доступ при сборе~25|Поля~33|Применение в NHL-Opening~45|Условия в архиве~46|Источник~70~url',data.nhlist,44)
const r=s=>front.getRange(s)
front.showGridLines=false
;[24,14,18,16,19,17,17,18].forEach((width,i)=>r(col(i)+'2').format.columnWidth=width)
function bar(i,text,fill=ink){band(front,'A'+i+':H'+i,'  '+text,fill,white,11,true,24)}
band(front,'A2:H2','HockeyOffice   /   Источники данных о хоккеистах',null,ink,18,true,36)
band(front,'A3:H3','  Реестр v1 от 20 декабря 2026 года. Игровые события до 1 августа 2026 года, 00:00 МСК. База сравнения — PlayerSkills v5.1 и KHL Evidence v1.',pale,slate,11,false,30)
const kpis=[
 ['Источники и разделы',"'Источники'!A5:A57",53],
 ['Навыки',"'Навыки'!B5:B52",48],
 ['Профили КХЛ',"'Игроки'!A5:A558",554],
 ['Архив ссылок',"'Ссылки КХЛ'!A5:A876",872]
]
for(const [i,[lab,ref]] of kpis.entries()){
 let l=col(i*2),c=col(i*2+1)
 band(front,l+'5:'+c+'5','  '+lab,i%2?aqua:pale,slate,11,true,20)
 let b=r(l+'6:'+c+'6');b.merge();b.formulas=[['=COUNTA('+ref+')']];b.format={...fmt(i%2?sea:ink,true,18,i%2?aqua:pale),horizontalAlignment:'center',rowHeight:30}
}
bar(8,'Что осталось проверить по скорости')
const summarise=(i,lab,f,title)=>{
 band(front,'A'+i+':B'+i,'  '+lab,i%2?pale:white,ink,11,true,32)
 const b=r('C'+i);b.formulas=[['='+f]];b.format={...fmt(sea,true,14,aqua),horizontalAlignment:'center'}
 band(front,'D'+i+':H'+i,'  '+title,i%2?pale:white,ink,11,false,32)
}
summarise(9,'Без пика в архиве','COUNTIF(\'Игроки\'!C5:C558,"Нет замера")','Из исходных 425 пробелов у 28 нашлись пики 2022/23–2025/26, ещё у 24 только более ранние замеры.')
summarise(10,'С известными матчами','COUNTIFS(\'Игроки\'!C5:C558,"Нет замера",\'Игроки\'!D5:D558,">0")','В архиве '+a.n_plays.toLocaleString('ru-RU')+' строк с ненулевым временем на льду. Наличие замера в отчёте ещё нужно проверить.')
summarise(11,'Без матчей в выборке','C9-C10','Понадобятся другие протоколы. Игры за пределами КХЛ следует вести отдельным рядом.')
summarise(12,'С играми в НХЛ с 2021/22','COUNTA(\'Игроки\'!I5:I558)','У девяти из этой группы найден пик за 2023/24 в отчёте Frozen Tools. От одной до девяти игр на человека.')
bar(14,'Где искать в первую очередь',dark)
for(const [i,label,note] of [
 [15,'Скорость в КХЛ','K2 и K3 описывают максимальную скорость по игрокам. Первые десять матчей лиги в очереди охватывают '+a.top10+' фамилий. Для автоматического сбора требуется разрешение КХЛ.'],
 [16,'Нагрузка и роль','K5 и K20 дают дистанцию DC и время. Из '+(a.n_dist+a.club_games)+' клубных матчей с полевыми в выборке дистанции использованы лишь в '+a.n_dist+'. K6 позволяет отделить игру в равных составах.'],
 [17,'Пасы вратарей','В D1 и D2 для Хенрика Хаукеланна нашлись попытки и точные пасы по стадиям DEL. Выходы за ворота требуют отдельного учёта возможностей.'],
 [18,'Другие лиги','N2 даёт замеры НХЛ в милях в час. D4 содержит пики, дистанцию и ускорения в DEL. Тот же матч на двух сайтах учитывается один раз.']]){
 band(front,'A'+i+':B'+i,'  '+label,i%2?pale:white,dark,11,true,39)
 band(front,'C'+i+':H'+i,'  '+note,i%2?pale:white,ink,11,false,39)
}
bar(20,'Как пользоваться реестром')
for(const [i,txt] of [
 [21,'Лист «Навыки» показывает исходные пробелы E и коды подходящих источников. По коду откройте нужную строку в «Источниках». Фильтры доступны во всех таблицах.'],
 [22,'Лист «Игроки» связывает профиль с источниками. Для поиска протокола используйте пару «Очередь» и «Шаг» на листе «Матчи». У лиги и клуба отдельная нумерация.'],
 [23,'Лист «Уже брали» показывает, какие материалы использовали в каждом исследовании. Поля архивов могут пересекаться. REG означает регулярный чемпионат, PO — плей-офф.'],
 [24,'Лист «Примеры» содержит проверенные вручную строки для разбора. Итоги прежней базы сохранены. Пустое поле указывает на отсутствие записи в этом отборе.']])
 band(front,'A'+i+':H'+i,'  '+txt,i%2?pale:white,ink,11,false,29)
w.recalculate()
const check=await w.inspect({kind:'table',range:'Обзор!A5:H12',include:'values,formulas',tableMaxRows:8,tableMaxCols:8})
fs.writeFileSync(join(local,'inspection.txt'),check.ndjson)
const errors=await w.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10},summary:'formula error scan'})
console.log(errors.ndjson.slice(0,200))
for(const [sheetName,range] of seen){
 const view=await w.render({sheetName,range,format:'png',scale:sheetName==='Обзор'?0.9:0.72})
 fs.writeFileSync(join(local,sheetName+'.png'),new Uint8Array(await view.arrayBuffer()))
}
await (await SpreadsheetFile.exportXlsx(w)).save(join(out,'HockeyOffice-PlayerSources-v1.xlsx'))
console.log('Done',seen.length)
