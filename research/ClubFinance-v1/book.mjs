import fs from 'node:fs'
import {createRequire} from 'node:module'
const {Workbook,SpreadsheetFile}=createRequire(import.meta.url)('@oai/artifact-tool')
const wb=Workbook.create(), data=k=>JSON.parse(fs.readFileSync('local/'+k+'.json','utf8'))
const val=(r,k)=>r[k]??null
const vars=data('financial_parameters'), hist=data('financial_history'), scen=data('scenarios'), rc=data('rc9_clubs')
const labels={KHL:'КХЛ',VHL:'ВХЛ',NHL:'НХЛ',confirmed:'Сведения источника',estimate:'Оценка',unknown:'Неизвестно',
 dated:'До среза',review:'Для проверки',missing:'Нет данных',before_cut:'До среза',undated:'Нет даты',later:'После среза',
 in_range:'В диапазоне',over:'Выше потолка',under:'Ниже пола',club_budget:'Бюджет клуба',ai:'ИИ',desk:'Стенд',
 normal:'В норме',freeze:'Заморозка',reduce:'Сокращение',dismissal_review:'Пересмотр должности'}
const txt=x=>labels[x]??x
const col=n=>n<=26?String.fromCharCode(64+n):'A'+col(n-26)
const main='102F49', teal='00786F',dark='13334B'
let index=0,views=[]
function sheet(name,title,note,items,cols,widths,options={}){
 const sh=wb.worksheets.add(name);sh.showGridLines=false
 const fields=cols.map(s=>s.split('|')[0]),heads=cols.map(s=>s.split('|')[1])
 const last=col(cols.length),end=items.length+4
 const span=(a,b)=>sh.getRange(a+':'+b)
 const merge=(i,str,bg,size,color)=>{
    const r=span('A'+i,last+i);r.merge();sh.getRange('A'+i).values=[[str]]
    r.format={fill:'#'+bg,font:{name:'Calibri',bold:i===1,color:'#'+color,size},verticalAlignment:'center',rowHeight:i===1?32:25}
 }
 merge(1,'   '+title,main,16,'FFFFFF');merge(2,'   '+note,'DFEFEE',10,'145757')
 const rows=items.map(d=>fields.map(k=>['league','mode','decision','status','window','cap_check'].includes(k)||name=='Покрытие'?txt(val(d,k)):val(d,k)))
 span('A4',last+end).values=[heads,...rows]
 const t=sh.tables.add('A4:'+last+end,true,'ClubFinance'+(++index));t.style='TableStyleLight9';t.showFilterButton=true
 const body=span('A5',last+end)
 body.format={font:{name:'Calibri',size:10,color:'#'+dark},verticalAlignment:'center',rowHeight:options.h||20}
 const head=span('A4',last+'4')
 head.format={fill:'#'+teal,font:{bold:true,color:'#FFFFFF',size:10},wrapText:true,rowHeight:32,verticalAlignment:'center'}
 fields.forEach((f,i)=>{
   const c=col(i+1);const column=span(c+'5',c+end)
   column.format.columnWidth=widths[i]??18
   if((options.wrap||[]).includes(f))column.format.wrapText=true
   if((options.money||[]).includes(f))column.setNumberFormat('#,##0.0;[Red](#,##0.0);0.0')
   if((options.pct||[]).includes(f))column.setNumberFormat('0.0%')
   if((options.accent||[]).includes(f)){column.format.fill='#E3F3EB';column.format.font={bold:true,color:'#13594F',size:10}}
 })
 sh.freezePanes.freezeRows(4)
 if(options.formulas)for(const [c,expr] of Object.entries(options.formulas))span(c+'5',c+end).formulas=items.map((_,j)=>[expr.replaceAll('@',j+5)])
 views.push([name,'A1:'+last+'8'])
 return sh
}
const base=scen.filter(r=>r.scenario==='base').map(r=>({...r,...vars.find(p=>p.club_id===r.club_id),net:null}))
const id=['league|Лига','name|Клуб','club_id|ID'], money='currency|Валюта'
sheet('Клубы','HockeyOffice     /     Финансы 84 клубов     •     2026/27',
'Сценарий на 1 августа 2026 г.    •    Денежные суммы в миллионах    •    Сальдо до экстренной помощи    •    A–D обозначают ресурс поддержки в игре.',
base,[...id,money,'grade|Ресурс','revenue|Поступления','outflow|Расходы','net|Сальдо','core|Поддержка¹','opening_reserve|Резерв','emergency_limit|Лимит помощи','emergency|Выделено','closing_cash|Касса на конец','peak_arrears|Пик долга','cap_check|План заявки','reason|¹ Включена в поступления. Основание профиля'],
[12,29,12,13,12,17,16,15,17,15,16,15,16,14,20,62],{money:['revenue','outflow','net','core','opening_reserve','emergency_limit','emergency','closing_cash','peak_arrears'],accent:['net'],formulas:{H:'=F@-G@'},h:45,wrap:['reason']})
sheet('Сценарии','Денежный план     /     12 условий для каждого клуба',
'Результаты расчёта model.py в млн валюты клуба. Рост зарплат проверяется отдельно по лимиту. Отрицательная касса показывает нехватку средств по прочим статьям.',
scen,[...id,'caption|Условие',money,'attendance|Зрителей','revenue|Поступления','expenses|Текущие затраты','after_backing|После поддержки','capex_debt|Капвложения и долг','net|Сальдо','emergency|Помощь','peak_arrears|Пик долга по зарплате','closing_cash|Касса на конец','cap_check|План заявки','decision|Решение'],
 [12,29,12,27,13,14,16,17,16,17,15,14,18,16,20,25],{money:['revenue','expenses','after_backing','capex_debt','net','emergency','peak_arrears','closing_cash'],accent:['net']})
sheet('RC9','RC9     /     54 сезона мира, 4 536 наблюдений',
'Накопленные результаты по режиму управления и лиге. Денежные потоки в среднем за сезон, млн. Доля учитывает хотя бы один день с долгом.',
rc,[ 'league|Лига','club|Клуб','club_id|ID','mode|Режим',money,'seasons|Сезонов','any_overdue_seasons|С долгом за год','rate|Доля','overdue_seasons|С долгом 1 августа','cash_in|Приход','expense_due|К оплате','flow_due|Сальдо','peak_inyear|Пик долга','Partners|Партнёры','Merch|Мерч','league_payment|Лига, доход'],
[12,29,12,13,13,12,15,14,16,15,16,14,15,14,14,15],{money:['cash_in','expense_due','flow_due','peak_inyear','Partners','Merch','league_payment'],pct:['rate'],accent:['rate'],formulas:{H:'=G@/F@'}})
sheet('Покрытие','Доступность сведений     /     факт и дата публикации',
'«Для проверки» означает отсутствие даты или публикацию после среза. Столбцы с числами считают записи. Детали доступны на листе «Наблюдения».',
data('coverage'),[...id,'observations|Записей','confirmed|По источнику','estimates|Оценок','dated_pre|До среза','undated|Без даты','later|Позднее','legal|Юрлицо','owner|Собственник','sponsor|Спонсор','regional|Регион','commercial|Выручка','gates|Зрители','ticket|Тарифы','payroll|Игроки'],
[12,29,12,13,14,12,13,13,13,18,18,18,18,18,18,18,18],{accent:['dated_pre']})
sheet('Наблюдения','Исходные сведения     /     история и последующая проверка',
'Год и сезон учитываются раздельно. Пропуск не равен нулю. Значения в million даны в млн. У одного клуба могут быть вложенные статьи и разные периметры.',
hist,[...id,'season|Период','metric|Показатель','value|Содержание','amount|Значение',money,'unit|Единица','status|Статус','window|Публикация','published|Дата','source_id|Источник','scope|Периметр','notes|Ограничения','url|Ссылка'],
[12,29,12,15,30,51,17,12,17,24,16,16,15,26,74,63],{wrap:['value','notes'],h:63})
sheet('Реестр','Источники     /     связь по коду источника',
'Записи реестра могут ссылаться на одну публикацию в разных разделах. Подробные оговорки о методиках приведены в записках по лигам.',
data('sources'),['source_id|Код','registry|Раздел','title|Документ','published|Публикация','checked|Проверка','window|Период','notes|Как использован','url|Ссылка'],
[15,16,56,17,16,16,70,72],{wrap:['title','notes'],h:75})
wb.recalculate()
const view=await wb.inspect({kind:'table',range:'Клубы!A4:H6',include:'values,formulas',tableMaxRows:3,tableMaxCols:8})
console.log(view.ndjson.slice(0,800))
console.log((await wb.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10}})).ndjson.slice(0,350))
for(const [sheetName,range] of views){
 const b=await wb.render({sheetName,range,scale:.62,format:'png'})
 fs.writeFileSync('local/'+sheetName+'.png',new Uint8Array(await b.arrayBuffer()))
}
const result=await SpreadsheetFile.exportXlsx(wb)
await result.save('outputs/clubfinance-v1/ClubFinance-v1.xlsx')
