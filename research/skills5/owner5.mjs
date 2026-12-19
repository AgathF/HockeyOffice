// Use the workstation's spreadsheet runtime, never the game's dependencies.
import {createRequire} from 'node:module'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {join,dirname} from 'node:path'
import fs from 'node:fs/promises'
const req=createRequire(import.meta.url)
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const out=join(dirname(fileURLToPath(import.meta.url)),'local')
const data=JSON.parse(await fs.readFile(join(out,'owner.json'),'utf8'))
const w=Workbook.create(), front=w.worksheets.add('Итоги')
const ink='#142F47', sea='#006B68', faint='#E7F4F1', pale='#EDF3F9', orange='#92410A', warm='#FFF1DC'
function col(i){let s='';for(i++;i;i=Math.floor((i-1)/26))s=String.fromCharCode(65+(i-1)%26)+s;return s}
const head=(fill=ink,size=11)=>({fill,font:{name:'Calibri',bold:true,size,color:'#FFFFFF'},verticalAlignment:'center'})
function band(sheet,range,str,fill,color,size=11,bold=false,h=24){
 const a=sheet.getRange(range);a.merge();a.values=[[str]]
 a.format={fill,font:{name:'Calibri',color,bold,size},verticalAlignment:'center',wrapText:true,rowHeight:h}
}
front.showGridLines=false
const first=front.getRange('A1:I27')
first.format={font:{name:'Calibri',size:11,color:ink},rowHeight:22,verticalAlignment:'center'}
;[20,13,16,17,18,16,16,12,12].forEach((v,i)=>front.getRange(col(i)+'1').format.columnWidth=v)
const strip=(r,t,...args)=>band(front,'A'+r+':I'+r,t,...args)
strip(1,'  HOCKEYOFFICE     /     0.42 RC3     /     G3.4.3                                          ВЛАДЕЛЕЦ   •   01.08.2026    МСК',ink,'#BEE7E0',11,true,25)
strip(2,'  Сила и запас развития   ·   PlayerSkills v5.1',ink,'#FFFFFF',19,true,39)
strip(3,'  Из 1 279 игроков с отрицательным запасом v4 у 733 появился шанс вырасти. У 546 запас остался нулевым.',faint,sea,12,true,32)
strip(4,'  Модель оценивает возможность. Даже при положительном запасе сезон может закончиться спадом. Потолок зафиксирован при старте.',pale,ink,11,false,28)
front.getRange('A6:I6').values=[['Клубы','ID','Минус v4','Открыт рост','Остался ноль','Все нули v5','Средний балл','80+','85+']]
front.getRange('A6:I6').format={...head(sea),wrapText:true,rowHeight:31,horizontalAlignment:'center'}
front.getRange('A7:I9').values=data.summary
front.getRange('A8:I8').format.fill=pale
front.getRange('A10').values=[['Три лиги']]
front.getRange('B10:I10').formulas=[Array.from({length:8},(_,j)=>j===5?'=SUMPRODUCT(B7:B9,G7:G9)/B10':'=SUM('+col(j+1)+'7:'+col(j+1)+'9)')]
front.getRange('A10:I10').format={fill:faint,font:{color:sea,bold:true},rowHeight:26}
front.getRange('B7:I10').setNumberFormat('#,##0')
front.getRange('G7:G10').setNumberFormat('0.00')
strip(12,'  01    Проверка модели     •     295 отложенных наблюдений, горизонт три сезона',ink,'#FFFFFF',12,true)
strip(13,'  Ранговая корреляция для прироста выросла с 0,416 до 0,490. Средняя абсолютная ошибка составила 1,604 балла против 1,592 у старого ориентира.',pale,ink,11,false,31)
strip(14,'  Все 10 случаев U23 получили запас. Из 733 с открытым ростом у 350 есть минимум один полный балл. В группе 34+ у 143 из 147 запас нулевой.',pale,ink,11,false,28)
strip(15,'  Риск   •   При скрытии измерений скорости реконструкция ошибается на 7,79 балла навыка, нейтральная оценка — на 6,50. Контрольная группа — 199 игроков.',warm,orange,11,true,36)
strip(17,'  02    Как читать книгу',ink,'#FFFFFF',12,true)
const notes=[
'  Блокировка  /  в исторической проверке выросли минимум на балл 34 из 115 с открытым запасом и 6 из 49 с нулевым. Возраст на дату старта.',
'  Все профили  /  3 760 ID соответствуют 3 623 личностям. У 14 свободных агентов НХЛ и 1 318 архивных записей отдельные статусы.',
'  Навыки  /  A — замер, B — косвенные данные, C — качественное наблюдение, D — сочетание признаков, E — реконструкция. Пусто означает «нет данных».',
'  Прогноз  /  опора A — длинная история, B — ограниченная, C — фрагменты, E — нет свежей базы. Запас дан в баллах, Δ3 — изменение за три сезона.',
'  Рынок  /  цена и внешний признак совпали по направлению у 19 пар КХЛ и 115 пар НХЛ. Для ВХЛ нет сопоставимых сумм.',
'  Полевые 28 и Вратари 20  /  каждое значение до и после. Сопоставляйте разные записи одного человека по rating_id. Сила рассчитана только из навыков.',
'  Источники  /  G342, архив G5.1, PlayerSkills v4.2 и v5.1. Ссылки на индивидуальные наблюдения и денежные сведения приведены в соответствующих строках.'
]
notes.forEach((v,i)=>strip(18+i,v,i%2?pale:'#F8FAFC',ink,11,false,29))
strip(26,'  Только для владельца    /    Не передавать участникам совместной карьеры вместе с Guest.',sea,'#FFFFFF',11,true)
const types={'2':'0.00','3':'0.000',date:'dd.mm.yyyy',pct:'0.0%',int:'#,##0'}
for(let i=0;i<data.book.length;i++){
 const tab=data.book[i],s=w.worksheets.add(tab.name)
 s.showGridLines=false
 const last=col(tab.cols.length-1),n=tab.rows.length+3
 const range=(a)=>s.getRange(a)

 let cut=0,total=0
 while(total<123 && cut<tab.cols.length)total+=Number(tab.cols[cut++][1])
 const end=col(cut-1)
 band(s,'A1:'+end+'1','  '+String(i+1).padStart(2,'0')+'     /     '+tab.name+'       ·       '+tab.rows.length.toLocaleString('ru-RU')+' записей',ink,'#FFFFFF',14,true,29)
 band(s,'A2:'+end+'2','  '+tab.note,faint,sea,11,false,35)
 range('A3:'+last+'3').values=[tab.cols.map(a=>a[0])]
 for(let j=0;j<tab.rows.length;j+=500){
    const chunk=tab.rows.slice(j,j+500)
    range('A'+(4+j)+':'+last+(3+j+chunk.length)).values=chunk
 }
 const table=s.tables.add('A3:'+last+n,true,'HO5Table'+(i+1))
 table.style='TableStyleLight9';table.showFilterButton=true
 const title=range('A3:'+last+'3')
 title.format={...head(sea,10),wrapText:true,rowHeight:42}
 range('A4:A'+n).format.rowHeight=tab.name==='Звёзды'?62:18
 tab.cols.forEach(([label,v,f],j)=>{
   const c=col(j),body=range(c+'4:'+c+n)
   range(c+'3').format.columnWidth=Number(v)
   if(types[f])body.setNumberFormat(types[f])
   if(f==='text')body.format.wrapText=true
   if(['Запас v5','Сила v5','Порог v5','Вклад в силу','Разрыв, баллы'].includes(label))body.format.font={color:sea,bold:true}
   if(label==='Запас v4')body.format.font={color:orange}
 })
 s.freezePanes.freezeRows(3)
 console.log('Sheet',tab.name,tab.rows.length,last)
}
w.recalculate()
const check=await w.inspect({kind:'table',range:'Итоги!A6:I10',include:'values,formulas',tableMaxRows:5,tableMaxCols:9})
console.log(check.ndjson.slice(0,1300))
for(const [sheetName,range,file] of [['Итоги','A1:I26','summary'],['U23','A1:L8','sample']]){
 let preview=await w.render({sheetName,range,format:'png',scale:1.0})
 await fs.writeFile(join(out,file+'.png'),new Uint8Array(await preview.arrayBuffer()))
}
const result=await SpreadsheetFile.exportXlsx(w)
await result.save(join(out,'HockeyOffice-PlayerSkills-v5.1.xlsx'))
console.log('PASS workbook export')
