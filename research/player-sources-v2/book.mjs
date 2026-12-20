import {createRequire} from 'node:module'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {join,dirname} from 'node:path'
import fs from 'node:fs'
const req=createRequire(import.meta.url)
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const base=dirname(fileURLToPath(import.meta.url)), local=join(base,'local')
const input=JSON.parse(fs.readFileSync(join(local,'views.json'),'utf8'))
const w=Workbook.create(),front=w.worksheets.add('Обзор')
const ink='#152C45',sea='#006864',dark='#204E6E',aqua='#DFF4EE',pale='#E9F1F8',white='#FFFFFF',slate='#35506A',warm='#FFF2D8',orange='#8E460F'
const col=i=>String.fromCharCode(i+65), pages=[], links=[{}]
const fmt=(color=ink,bold=false,size=10,fill)=>({...(fill?{fill}:{}),font:{name:'Calibri',bold,size,color},verticalAlignment:'center',wrapText:true})
function band(s,where,text,fill,color=ink,size=11,bold=false,h=28){
 let r=s.getRange(where)
 r.merge();r.values=[[text]]
 r.format={...fmt(color,bold,size,fill),rowHeight:h}
}
const seen=[['Обзор','A1:H24']]
function table(name,note,defs,minH=40){
 const rows=input[pages.length],n=pages.length+1,ln={}
 const s=w.worksheets.add(name),r=addr=>s.getRange(addr)
 s.showGridLines=false
 const cols=defs.split('|').map(z=>z.split('~')),last=col(cols.length-1),end=rows.length+4
 let cut=0,px=0
 while(px<122 && cut<cols.length)px+=Number(cols[cut++][2])
 const right=col(cut-1)
 band(s,'A1:'+right+'1','  ←  Обзор      /      HOCKEYOFFICE     •     ИСТОЧНИКИ  2.0',ink,white,10,true,22)
 ln.A1='#Обзор'
 band(s,'A2:'+right+'2','  '+name+(name==='Отзывы RC4'?'':'     /     '+rows.length.toLocaleString('ru-RU')),white,ink,16,true,34)
 band(s,'A3:'+right+'3','  '+note,pale,slate,11,false,42)
 r('A4:'+last+'4').values=[cols.map(z=>z[1])]
 for(let j=0;j<rows.length;j+=300){
  const chunk=rows.slice(j,j+300).map((obj,offset)=>cols.map(([key,label,width,kind],i)=>{
    let v=obj[key]
    if(v==null||v==='')return null
    if(kind==='link' && /^https?:\/\//.test(v)){ln[col(i)+(5+j+offset)]=v;return 'Открыть ↗'}
    if(kind==='link')return null
    return v
  }))
  r('A'+(5+j)+':'+last+(4+j+chunk.length)).values=chunk
 }
 const tab=s.tables.add('A4:'+last+end,true,'View'+n)
 tab.style='TableStyleLight9';tab.showFilterButton=true
 r('A4:'+last+'4').format={...fmt(white,true,10,sea),rowHeight:41}
 r('A5:'+last+end).format={...fmt(ink,false,10),rowHeight:minH}
 cols.forEach(([key,label,width,kind],i)=>{
  let c=col(i),b=r(c+'5:'+c+end)
  r(c+'4').format.columnWidth=Number(width)
  if(+width<=17)b.format.horizontalAlignment='center'
  if(kind==='key'||kind==='link')b.format.font={name:'Calibri',bold:true,color:kind==='link'?'#1460A0':dark,size:10}
  if(kind==='dec')b.setNumberFormat('0.00')
  if(kind==='lead')b.format.fill=aqua
 })
 s.freezePanes.freezeRows(4)
 seen.push([name,'A1:'+right+Math.min(end,9)])
 links.push(ln);pages.push({name,cols,end})
}
table('Лиги','Охват считается по уникальным людям. В разных столбцах могут быть одни и те же игроки. E означает исходную подстановку v5.1.','league~Лига~12~key|profiles~Игроков~13|goalies~Вратарей~13|any~Любая связь~15|usable~С данными~15~lead|only_context~Только контекст~16|none~Нет связи~15|local~В своей лиге~16|direct~Прямой факт~15|tracking~Ряд G01~13|proxy~Косвенно~14|recent~С 2022/23~14|archive~До 2022/23~14|missing51~Было E~12|new_E~Пар E с данными~16|players_E~Людей с E и данными~17|direct_E~Прямых пар E~15|remaining_E~E без сигнала~15|no_gain_skills~Навыков без прироста~17',37)
table('Игроки','Фильтруйте по имени, клубу или ID. Справа указаны прежние данные, новые наблюдения и пробелы. Пустая ячейка клуба означает неподтверждённую заявку.','name~Игрок~30~key|league~Лига~11|club~Клуб старта~22|position~Поз.~10|usable~Навыков с данными~15~lead|new_E~Из них E~12|added~Добавлено~47|check~Проверить~47|absent~Нет данных для E~58|context_only~Только контекст~45|known~Известно в v5.1, A–D~64|observed_leagues~Лиги наблюдения~22|sources~Источники~26|rating_id~ID личности~20|id~ID профиля~20|status~Заявка~26',110)
table('48 навыков','По каждому навыку указано число игроков с дополнительными данными. Ноль означает, что новых свидетельств вне контекста нет.','label~Навык~29~key|role~Роль~15|KHLusable~КХЛ~12~lead|VHLusable~ВХЛ~12~lead|NHLusable~НХЛ~12~lead|applied~Коды v2~27|measure~Что измерять~49|caution~Ограничение~53|skill~Ключ~26|sources~Каталог v1~26|community~Поиск~28',70)
table('По навыкам','Было E и новые данные считаются по одной паре «человек — навык». В новых данных могут быть измерения из другой лиги. Подстановки не менялись.','league~Лига~11|label~Навык~28~key|profiles~Всего~12|A~Было A~12|E~Было E~12|usable~С данными~14~lead|new_E~Из них E~13|missing~E без сигнала~15|direct~Прямой факт~14|tracking~Ряд G01~12|proxy~Косвенно~13|context~Контекст~14|local~В своей лиге~14|direct_E~Прямых E~12|skill~Ключ~24',33)
table('Примеры','Исходная величина относится к указанному окну. Поля «Ключ факта» и «Строка» ведут к подробностям в FactIndex и источнике.','name~Игрок~26~key|observed_league~Лига матча~13|club~Клуб~23|period~Период~16|metric~Метрика~26|value~Значение~14~lead|unit~Единица~17|denominator~Основание~15|url~Источник~15~link|note~Как читать~52|stage~Стадия~15|current_league~Старт~12|source_id~Код~14|source_row~Строка~32|fact_key~Ключ факта~42|rating_id~ID личности~19',64)
table('Скорость','Км/ч. Ряд G01 — регулярки 2024/25 и 2025/26. Повторный уровень — медиана мест 2–6. P90 приводится от 10 игр. Пики лиги и архивные значения показаны отдельно.','name~Полевой~29~key|league~Старт~11|grade~v5.1~10|games~Строк > 0~13|valid~После фильтра~15|median~Медиана~13~dec|p90~P90~12~dec|repeated~Повторный уровень~15~dec|peak~Пик сырой~14~dec|eligible~После сверки~15~lead|club~Клуб пика~23|date~Дата матча~17|url~G01~15~link|prior~Пик v1~12|prior_period~Период v1~33|previous~Архив~16~link|note~Ограничение~27|rating_id~ID личности~20',41)
table('Вратари','Пасы относятся только к G01, обе регулярки вместе. Знаменатель — все попытки. В поле «Добавлено» учитываются и другие лиги. Пасы не определяют решение выйти.','name~Вратарь~29~key|league~Старт~11|club~Клуб старта~21|stick~Клюшка v5.1~14|behind~Выход v5.1~13|games~Игр с пасом~15|completed~Точные~12|attempts~Попытки~13|pct~Точность, %~14~dec|url~Пример~15~link|prior~Окон v1~12|added~Добавлено~46|check~Проверить~48|rating_id~ID личности~20',62)
table('Пробелы КХЛ','46 полевых и 11 вратарей без нужной строки G01. В колонке «Метрика» может быть лишь косвенная характеристика. Подробные интервалы находятся в GapsFacts.','name~Игрок~27~key|position~Поз.~10|result~Результат~38|observed_league~Лига матча~14|club~Клуб~23|metric~Метрика~22|value~Число~13|unit~Ед.~14|url~Ссылка~15~link|note~Ограничение~55|status~Статус~23|season~Сезон с~13|stage~Этап~13|rating_id~ID личности~19',75)
table('Без сигнала','Все три лиги. У этих игроков по новым источникам найден только контекст или нет связи. Исходные пробелы указаны по каждому человеку.','name~Игрок~28~key|league~Старт~12|club~Клуб старта~21|position~Поз.~10|context_only~Только контекст~34|check~Проверить~47|absent~Исходные E без новых данных~64|rating_id~ID личности~20',97)
table('Проверка имён','20 полевых и 6 вратарей. Подтверждение личности не подтверждает каждое число. Протоколы клубов и СМИ перечислены отдельно.','name~Игрок~29~key|khl_id~ID КХЛ~14|decision~Решение~17|dob_url~Дата рождения~17~link|match_url~Матч~15~link|club_url~Клуб~15~link|event_date~Дата игры~17|seconds~Секунды~13|note~Проверка~59|rating_id~ID личности~19',78)
table('Расхождения','Сопоставление с внешним ориентиром. Для N10 расхождение может относиться к клубу, времени или числу игр даже при одинаковом количестве бросков.','name~Игрок~27~key|source~Код~11|metric~Метрика~28|period~Окно~29|ref~Ориентир~15|test~Архив~15|unit~Единица~13|url~Сверка~15~link|other~Архивная строка~16~link|note~Решение~53|rating_id~ID личности~20',57)
table('Каталог','Коды сохранены, одинаковые наборы объединены ключом DS. Число связей с навыками не означает число независимых измерений. Для MoneyPuck.com действуют отдельные условия.','code~Код~14~key|name~Источник~38~key|status_v2~Статус v2~18|applied_rows~Связей~13|verified_url~Пример~15~link|provider~Поставщик~30|kind~Тип~23|applied_skills~Связанные навыки~43|league~Лига~24|period~Период~27|stage~Этап~26|units~Единицы~38|quality~Проверка~35|license~Права~47|url~Карточка~16~link|license_url~Условия~15~link|version~Версия~45|dataset_id~Набор~16|source_id~Ключ~19',94)
table('История','318 связей между версией, таблицей и поставщиком. Строки разных версий пересекаются. Повторы и расчёты раскрыты в CatalogReuse и CatalogDerived.','version~Версия~20~key|table~Таблица~26|host~Ресурс~39|rows~Строк~13|ids~ID~12|urls~URL~12|example~Пример~15~link|codes~Коды~24|reuse~Пересечение~43|years~Период~25|stage~Стадия~24|usage_id~Ключ~33',63)
table('Отзывы RC4','Одна строка на эпизод. Укажите версию, ID личности и ключ навыка из реестра. Для спорного случая вставьте ключ факта из FactIndex.','reviewer~Автор~19|build~Сборка~19|day~Дата игры~17|rating_id~ID личности~21|skill~Навык~23|role~Роль~18|episode~Эпизод~37|expected~Ожидалось~39|actual~На льду~39|scouting~Разведка~22|fact~Ключ факта~32|ref~Материал~40',45)
front.showGridLines=false
for(let i=0;i<8;i++)front.getRange(col(i)+'1').format.columnWidth=[17,16,16,16,17,17,17,18][i]
const row=(i,t,fill=pale,color=ink,size=11,bold=false,h=30)=>band(front,'A'+i+':H'+i,'  '+t,fill,color,size,bold,h)
row(1,'HOCKEYOFFICE      /      ИССЛЕДОВАНИЕ  2.0                                        01.08.2026    •    00:00 МСК',ink,white,11,true,30)
row(2,'Какие наблюдения появились у игроков',white,ink,21,true,48)
row(3,'В расчёте участвуют 2 428 клубных записей. Сведения из других лиг относятся к клубу на дату события. Оценки RC4 сохранены.',white,slate,11,false,33)
let headers=['Старт','Игроков','С данными','В своей лиге','Только контекст','Нет связи','Пар E с данными','E без сигнала']
front.getRange('A5:H5').values=[headers];front.getRange('A5:H5').format={...fmt(white,true,10,sea),horizontalAlignment:'center',rowHeight:38}
for(let j=0;j<3;j++){
 let i=6+j
 front.getRange('A'+i).values=[['КХЛ ВХЛ НХЛ'.split(' ')[j]]]
 front.getRange('B'+i+':H'+i).formulas=[['B','E','H','F','G','O','R'].map(c=>"='Лиги'!"+c+(j+5))]
 front.getRange('A'+i+':H'+i).format={...fmt(ink,false,12,j%2?pale:white),horizontalAlignment:'center',rowHeight:32}
}
front.getRange('A9').values=[['Итого']]
front.getRange('B9:H9').formulas=[['B','C','D','E','F','G','H'].map(c=>'=SUM('+c+'6:'+c+'8)')]
front.getRange('A9:H9').format={...fmt(ink,true,12,aqua),horizontalAlignment:'center',rowHeight:36}
front.getRange('B6:H9').setNumberFormat('#,##0')
row(11,'Как читать результаты',ink,white,12,true,28)
row(12,'«С данными» включает прямые факты, пригодные ряды скорости G01 и косвенные признаки. «В своей лиге» — часть этого числа. Пример из другой лиги сохраняет исходную единицу и клуб.',pale,ink,11,false,36)
row(13,'E — исходная подстановка для пары «игрок — навык». Новое свидетельство может быть косвенным или основанным на одном эпизоде. Пересчёт навыков потребует отдельного решения.',warm,orange,11,false,36)
row(14,'КХЛ   /   Из 373 полевых без пика у 327 найдена положительная скорость. У 326 остался хотя бы один пригодный матч, у 288 — не менее 30.',pale,ink,11,false,36)
row(15,'ВХЛ   /   Все 11 прежних прямых замеров скорости относятся к КХЛ. Смены, игровое время и вбрасывания ВХЛ описывают другие стороны игры.',white,slate,11,false,35)
row(16,'НХЛ   /   Отобранные повторы голов дают сведения о движении в эпизоде. Сезонная частота из них не выводится. Данные вратарей включают MoneyPuck.com.',pale,ink,11,false,35)
row(18,'Перейти к разделу',sea,white,12,true,29)
for(let i=0;i<pages.length;i++){
 let j=19+Math.floor(i/4), c=(i%4)*2, cell=col(c)+j
 band(front,cell+':'+col(c+1)+j,'  '+pages[i].name+'  →',i%2?pale:aqua,dark,11,true,29)
 links[0][cell]='#'+pages[i].name
}
row(24,'Полные события хранятся в Parquet. Для обратного поиска используются rating_id и skill. Контрольные итоги проверены при экспорте.',white,slate,10,false,27)
fs.writeFileSync(join(local,'layout.json'),JSON.stringify({links,pages}))
w.recalculate()
let check=await w.inspect({kind:'table',range:'Обзор!A5:H9',include:'values,formulas',tableMaxRows:5,tableMaxCols:8})
fs.writeFileSync(join(local,'inspection.txt'),check.ndjson)
const errors=await w.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10},summary:'formula check'})
console.log(errors.ndjson.slice(0,200))
for(const [sheetName,range] of seen){
 let b=await w.render({sheetName,range,format:'png',scale:sheetName==='Обзор'?0.98:0.8})
 fs.writeFileSync(join(local,sheetName+'.png'),new Uint8Array(await b.arrayBuffer()))
}
await (await SpreadsheetFile.exportXlsx(w)).save(join(local,'rendered.xlsx'))
console.log('Done',seen.length)
