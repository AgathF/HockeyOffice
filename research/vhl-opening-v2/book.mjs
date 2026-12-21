// Author the private workbook from the same rows as the deltas and Parquet.
import fs from 'node:fs'
import {join,dirname,resolve} from 'node:path'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {createRequire} from 'node:module'
const here=dirname(fileURLToPath(import.meta.url)), dir=resolve(here,'../../artifacts/vhl2')
const req=createRequire(join(process.env.HO_ARTIFACT_DEPS||here,'package.json'))
const {Workbook,SpreadsheetFile}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const wb=Workbook.create(), data=JSON.parse(fs.readFileSync(join(dir,'tables.json'),'utf8'))
const navy='#102B43',sea='#006F71',ink='#15334A',sand='#FFF0D6',rust='#944209',gray='#506781',white='#FFFFFF'
const top=wb.worksheets.add('Обзор')
top.showGridLines=false
const col=n=>n>26?col(Math.floor((n-1)/26))+String.fromCharCode(65+(n-1)%26):String.fromCharCode(64+n)
const fill=(rg,c,f=ink,size=10,b=false)=>{
 rg.format.fill=c
 rg.format.font={name:'Calibri',size,color:f,bold:b}
 rg.format.verticalAlignment='center'
}
function band(s,addr,value,color=navy,fg=white,size=12){
 const rg=s.getRange(addr);rg.merge();rg.values=[[value]];fill(rg,color,fg,size,true)
 rg.format.horizontalAlignment='left'
}
const focus='Очередь|Игрок|RC8|Итог|Установлено|Действие|Основание|Решение или пробел|Права и договор|Плательщик RC8|Плательщик после|Направлен до|Направлен после|Поз.|Рейтинг RC8|Доверие к назначению|Публикация|Временная граница|rating_id|id|Рождение|Полное имя|Приоритет|Было в RC8|Ссылка решения|Место|Профиль|Идентификация|Оклад RC8, млн ₽|Год окончания RC8|Режим прав|Сборы или проба|Поздние события'
const sheets=[
 ['decisions','Решения','Установленные команды','Пакет содержит только строки с действием «Пакет». Другие назначения требуют отдельного решения.',focus,sea],
 ['unresolved','Нерешённые','Сохранить в RC8 до уточнения','Отфильтруйте очередь 1 для оставшихся исходных конфликтов. Пустое назначение означает недостаток подтверждений.',focus,rust],
 ['changes','Операции','Предложение для новых карьер','Код направления равен коду клуба ВХЛ. Ноль означает прямой договор в модели. Оклад и год окончания сохранены из RC8.','',sea],
 ['clubs','Клубы','Составы и лимиты ВХЛ','Первыми показаны затронутые клубы. Численность включает школу RC8. Ориентир для глубины состава — 2 вратаря, 6 защитников и 12 нападающих.','',sea],
 ['parents','Плательщики','Клубы КХЛ • сценарная оценка','В сценарии к базе 21+ прибавлен весь номинал фарма. Все денежные суммы в миллионах рублей.','',sea],
 ['departures','Уходы','Прекращение прежнего основания','Уход сам по себе не подтверждает ни следующий клуб, ни статус свободного агента.','',rust],
 ['newcomers','Новички','Кандидаты вне списка 402','43 позиции сводки ВХЛ и три дополнительных направления из МХЛ. Совпадения по имени требуют сверки. Новых профилей нет.','',rust],
 ['sources','Источники','Журнал источников','Для просмотра цепочки событий выберите rating_id. Оценка относится к факту в конкретном документе. Число ссылок не равно числу независимых свидетельств.','',navy],
 ['identity','Личности','Имена, даты рождения и история','Совпадение имени и года в молодёжном справочнике требует проверки. «История» указывает на предыдущий сезон.','',navy]
]
const widths={'Игрок':220,'Очередь':90,'RC8':153,'Итог':205,'Установлено':160,'Действие':184,'Основание':412,
 'Решение или пробел':352,'Права и договор':315,'Факт и границы':448,'Права':315,'Раздел':293,'Дата':121,
 'Доверие к назначению':161,'Публикация':130,'Рождение':123,'Временная граница':200,'Поз.':75,'Рейтинг RC8':98,
 'rating_id':131,'id':137,'Клуб':158,'ФИО по базе':248,'Факт':390,'Что требуется':305,'Контроль':294,'Сверка':337,
 'Источник':294,'Ссылка решения':302,'Профиль':284,'Клуб в документе':210,'Сценарий':265,'Примечание':246,'Режим прав':243,
 'Обоснование':391,'Полное имя':255,'Домен':197,'Место':302,'Родитель':158,'Локатор':283,'Вид':162,'Учёт':170,'Приоритет':230}
const layouts=[]
for(const [id,title,heading,subtitle,select,accent] of sheets){
 const s=wb.worksheets.add(title), arr=data[id],keys=select?select.split('|'):Object.keys(arr[0]),n=arr.length,nc=keys.length
 s.showGridLines=false
 s.freezePanes.freezeRows(3)
 const all=s.getRangeByIndexes(0,0,n+3,nc)
 const d=s.getRangeByIndexes(2,0,n+1,nc)
 const sizes=keys.map(k=>widths[k]||Math.max(112,Math.min(260,Math.max(k.length+2,...arr.map(z=>String(z[k]).length))*7.5+23)))
 const values=arr.map(r=>keys.map(k=>{
    if(r[k]===undefined)throw Error(k)
    const v=r[k];return typeof v==='string'&&/^\d{4}-\d\d-\d\d$/.test(v)?Math.round(Date.parse(v)/86400000)+25569:v===''?null:v
 }))
 d.values=[keys,...values]
 const t=s.tables.add(d,true,'HO_'+id)
 t.style='TableStyleLight1'
 t.showFilterButton=true
 const body=s.getRangeByIndexes(3,0,n,nc)
 body.format.font={name:'Calibri',size:10,color:ink}
 body.format.verticalAlignment='center';body.format.wrapText=true
 body.format.rowHeight=60
 for(let j=0;j<nc;j++){
    const rg=s.getRangeByIndexes(3,j,n,1)
    rg.format.columnWidthPx=sizes[j]
    if(arr.some(r=>/^\d{4}-\d\d-\d\d$/.test(r[keys[j]])))rg.setNumberFormat('dd.mm.yyyy')
    if(keys[j]==='Игрок'||keys[j]==='Клуб'||keys[j]==='Родитель')fill(rg,'#EAF4F6',navy,10,true)
    if(keys[j]==='Источник'||keys[j]==='Ссылка решения'||keys[j]==='Профиль')rg.format.font={name:'Calibri',size:10,color:'#006A9C'}
 }
 const hdr=s.getRangeByIndexes(2,0,1,nc)
 fill(hdr,accent,white,10,true);hdr.format.wrapText=true;hdr.format.rowHeight=36
 band(s,'A1:'+col(nc)+'1','   ВХЛ    /    02     •     '+heading+'     /     '+n,navy,white,14)
 band(s,'A2:'+col(nc)+'2','   '+subtitle,'#E8EFF5',ink,10)
 s.getRange('A1').format.rowHeight=31;s.getRange('A2').format.rowHeight=25
 const heights=values.map(line=>Math.min(375,Math.max(34,Math.max(...line.map((v,j)=>Math.ceil(String(v??'').length*7.9/(sizes[j]-18))))*15+13)))
 layouts.push({title,keys,sizes,heights,id,freeze:id==='clubs'||id==='changes'||id==='parents'||id==='newcomers'?1:2})
}
fs.writeFileSync(join(dir,'layout.json'),JSON.stringify(layouts))
const a=top.getRange('A1:F23')
fill(a,'#F3F7FA')
a.format.rowHeight=25
;[250,129,117,131,146,153].forEach((w,i)=>top.getRangeByIndexes(0,i,23,1).format.columnWidthPx=w)
band(top,'A1:F1','   HOCKEYOFFICE     /     ВХЛ                                   СТАРТОВЫЕ НАЗНАЧЕНИЯ     •     v2',navy,white,16)
top.getRange('A1').format.rowHeight=40
band(top,'A2:F2','   Основа RC8     /     события до 01.08.2026 00:00 МСК     /     только новые карьеры     /     в игру не внесено','#DDE9EF',ink,11)
band(top,'A4:F4','   01     Результат проверки по очередям',sea)
top.getRange('A5:F5').values=[['Очередь','Прежняя','Другая','Конфликт','Нет данных','Всего']]
fill(top.getRange('A5:F5'),'#D9E7ED',navy,11,true)
top.getRange('A6:A9').values=[['1    Противоречия RC8'],['2    Вратари, 75+, направления'],['3    Остальные'],['Всего игроков']]
fill(top.getRange('A6:F8'),white,ink,11)
fill(top.getRange('A9:F9'),navy,white,12,true)
const rr=['Подтверждена прежняя команда','Доказано другое назначение','Остался конфликт','Недостаточно данных']
for(let i=1;i<=3;i++){
 const ff=rr.map((label,j)=>{
    const sheet=j<2?'Решения':'Нерешённые',end=(j<2?data.decisions:data.unresolved).length+3
    return '=COUNTIFS(\''+sheet+'\'!A4:A'+end+','+i+',\''+sheet+'\'!D4:D'+end+',"'+label+'")'
 })
 top.getRange('B'+(5+i)+':F'+(5+i)).formulas=[[...ff,'=SUM(B'+(5+i)+':E'+(5+i)+')']]
}
top.getRange('B9:F9').formulas=[Array.from('BCDEF',c=>'=SUM('+c+'6:'+c+'8)')]
top.getRange('B5:F9').format.horizontalAlignment='center'
band(top,'A11:F11','   02     Какие изменения можно перенести в игру',sea)
const metrics=[['Команда установлена','=SUM(B9:C9)','В том числе 7 подтверждений средней уверенности. Все они сохраняют клуб.'],
 ['Нерешённые','=SUM(D9:E9)','Осталось 19 исходных конфликтов. Добавлена одна проверка личности.'],
 ['В пакет','=COUNTIF(\'Решения\'!F4:F84,"Пакет")','6 смен команды и 2 правки направления с сохранением клуба.'],
 ['Иная команда вне пакета','=COUNTIFS(\'Решения\'!D4:D84,"Доказано другое назначение",\'Решения\'!F4:F84,"<>Пакет")','10 назначений вне ВХЛ RC8, 2 проверки МХЛ и 1 возрастной лимит.']]
for(const [idx,[name,form,note]] of metrics.entries()){
 const r=12+idx
 const z=top.getRange('A'+r+':F'+r)
 fill(z,idx===3?sand:white,ink,11,true)
 top.getRange('A'+r).values=[[name]]; const cell=top.getRange('B'+r)
 cell.formulas=[[form]];fill(cell,idx===3?rust:sea,white,13,true);cell.format.horizontalAlignment='center'
 band(top,'C'+r+':F'+r,'   '+note,idx===3?sand:white,ink,10)
}
band(top,'A17:F17','   03     Как читать книгу',navy)
;['Решения и Нерешённые    /    Ищите игрока по имени или rating_id. Сведения о правах указаны отдельно от команды.',
  'Операции и Клубы    /    Посмотрите составы до и после. Деньги указаны в млн ₽ по действующим окладам RC8.',
  'Плательщики    /    Оценка для трёх клубов КХЛ. Реальные суммы договоров и условия возмещения не установлены.',
  'Уходы и Новички    /    Списки для сверки. Автоматического удаления и создания профилей нет.',
  'Источники и Личности    /    Ссылки, даты, границы действия документов и совпадения имён.'].forEach((tx,i)=>band(top,'A'+(18+i)+':F'+(18+i),'   '+tx,i%2?'#E7EFF4':white,ink,10))
band(top,'A23:F23','   Контроль копии     •     878 строк     /     46 → 48 направлений     /     общий фонд без изменений     /     откат совпал по SHA-256',navy,white,10)
wb.recalculate()
const errors=await wb.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#N/A|#NAME\\?',options:{useRegex:true,maxResults:5}})
console.log(errors.ndjson?.slice(0,220),JSON.stringify(top.getRange('B9:F9').values))
for(const [title,range,file] of [['Обзор','A1:F23','cover'],['Операции','A1:E7','ops']]){
 const pic=await wb.render({sheetName:title,range,scale:1,format:'png'})
 fs.writeFileSync(join(dir,file+'.png'),new Uint8Array(await pic.arrayBuffer()))
}
const result=await SpreadsheetFile.exportXlsx(wb)
await result.save(join(dir,'draft.xlsx'))
