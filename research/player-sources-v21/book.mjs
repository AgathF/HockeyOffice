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
const seen=[['Обзор','A1:H23']]
function table(name,note,defs,minH=40){
 const rows=input[pages.length],n=pages.length+1,ln={}
 const s=w.worksheets.add(name),r=addr=>s.getRange(addr)
 s.showGridLines=false
 const cols=defs.split('|').map(z=>z.split('~')),last=col(cols.length-1),end=rows.length+4
 let cut=0,px=0
 while(px<122 && cut<cols.length)px+=Number(cols[cut++][2])
 const right=col(cut-1)
 band(s,'A1:'+right+'1','  ←  Обзор      /      HOCKEYOFFICE     •     ИСТОЧНИКИ  2.1',ink,white,10,true,22)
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
table('Лиги','Охват считается от версии 2.0. В колонке «Впервые» учтены игроки, у которых ранее был только контекст либо не было наблюдений.','league~Лига~11~key|players~Игроков~12|with_signal~С данными~14|first~Впервые~14~lead|added~Новых пар~14|gained_E~Из них E~13~lead|left_E~Осталось E~15|changed~С правкой~14|edits~Правок~13|first_external~Впервые извне~16|was_none~Не было связи~16|was_context~Был контекст~17|fresh_E~Внешние E~14|derived_E~Производные E~17|E_direct~Прямые E~14|E_proxy~Косвенные E~16|E_expert~Экспертные E~17|E20~Пробелы v2.0~17|replaced_E~Изменены E~15',33)
table('Реестр','Фильтр «Версия» выделяет новые карточки. Вклад учитывает пересечения с v2.0. Один игрок может встречаться у нескольких поставщиков.','source_id~ID~18~key|name~Источник~34|status~Статус~23|url~Перейти~15~link|new_people~Впервые~13|new_pairs~Новых пар~14~lead|new_E~Из них E~12|signals~Игроков~13|origin~Версия~12|new_family~Новая группа~27|provider~Первоисточник~36|seasons~Период~27|league~Лиги~20|units~Единицы~28|fields~Поля~54|identity~Проверка личности~38|skills~Ключи навыков~52|note~Ограничения~52|license~Лицензия~40|rights~Можно использовать~47|version~Снимок или SHA~43|checked~Сверено~17|renewal~Проверка~24|example~Пример~15~link',86)
table('Профили','Сила рассчитана по целым навыкам. Клуб показан при подтверждённой привязке. Нижняя треть определяется по игровому времени в своей лиге.','name~Игрок~29~key|league~Лига~10|position~Поз.~9|club~Клуб старта~22|before~v5.1~11~dec|after~v2.1~11~dec|delta~Сдвиг~11~dec|edits~Правок~11~lead|added~Новых пар~14|gained_E~Из E~11|left_E~Пробелы~13|usage~Нагрузка~22|role~Роль~18|changes~Изменение и вклад в силу~53|rating_id~ID игрока~19|group20~Сведения v2.0~20|sources21~Источники новых сведений~42|status~Статус заявки~27',30)
table('Правки','Показаны только изменения, видимые после округления навыка. «Вклад» измеряет изменение общей силы. Веса игры не менялись.','name~Игрок~28~key|league~Лига~10|label~Навык~29|before~Было~10|after~Стало~10~lead|delta~Сдвиг~10|effect~Вклад~11~dec|url~Источник~15~link|sample~Выборка~19|note~Обоснование~65|source_id~Источники~27|rating_id~ID игрока~20|skill~Код навыка~25|confidence~Доверие~14|url2~Сверка~15~link',65)
table('Исходные 178','В этом списке 130 игроков без связи и 48 с одним контекстом в v2.0. Внешние факты выделены отдельно от обработки прежних игр.','name~Игрок~29~key|league~Лига~10|position~Поз.~10|group20~Ранее~20|added~Новых пар~14~lead|added_external~Внешние~13|only_derived~Расчёт из архива~17|left_E~Пробелы E~14|sources21~Источники~46|rating_id~ID игрока~20',37)
table('Пробелы','E — исходная подстановка v5.1. При нескольких типах данных учитывается сильнейший. Контекст не закрывает пробел.','league~Лига~11~key|position~Поз.~10|label~Навык~32|total~Всего~11|E20~Без данных v2.0~17|gained_E~Новые E~14~lead|left_E~Осталось E~15|edits~Правок~12|E_direct~Прямые~12|E_tracking~Телеметрия~15|E_proxy~Косвенные~15|E_expert~Мнения~13|fresh_E~Извне~12|derived_E~Из архива~15|skill~Ключ~28',32)
table('48 навыков','Первые столбцы описывают подход к оценке. Число новых строк включает контекст. Сведения из одного события могут относиться к разным навыкам.','label~Навык~28~key|role~Амплуа~15|method~Метод в v2.1~49|trust~Уверенность~33|edits~Правок~12~lead|measure~Что наблюдать~49|constraint~Контекст и ограничения~45|model_sources~Источники правок~33|source21~Источники наблюдений~52|samples~Строк~12|new_pairs~Новых пар~13|gained_E~Из E~12|left_E~Пробелы E~15|skill~Код~25',90)
table('Факты','По одному примеру на лигу, навык и источник из новых пар. Объём зависит от метрики. Полный указатель хранится в FactIndex21.','name~Игрок~28~key|league~Старт~10|label~Навык~24|method~Вид~15|observed_league~Где~12|season~Сезон с~12|url~Источник~15~link|value~Величина или мнение~42|unit~Единица~15|denominator~Основание~16|note~Комментарий~55|src~Код~19|stage~Стадия~15|club~Клуб~25|metric~Метрика~37|rating_id~ID игрока~20|example~Ключ факта~29',62)
table('Скорость','КХЛ, км/ч. Здесь ряды от 10 игр. Для правок нужны минимум 30 игр текущей регулярки. «Повтор» — медиана мест со второго по шестое.','name~Игрок~28~key|league~Старт~10|season~Сезон с~12|games~Игр~10|arenas~Арен~10|peak~Пик~11~dec|p90~P90~11~dec|adjusted_p90~P90 с поправкой~16~dec|rep~Повтор~12~dec|p95~P95~11~dec|clubs~Клубы~34|peak_arena~Арена пика~40|peak_day~Дата~16|url~Пик~14~link|rating_id~ID игрока~18',32)
table('Пары','Игроки близкой исходной силы. Для двух навыков показаны оценки обоих игроков в исследовательском варианте. Дистанция ниже 2 означает близкий профиль.','league~Лига~10~key|position~Поз.~9|name1~Первый~28|name2~Второй~28|after1~Сила 1~12~dec|after2~Сила 2~12~dec|distance21~Дистанция~16~dec|label1~Навык А~26|new1_1~А у 1~10|new1_2~А у 2~10|label2~Навык Б~26|new2_1~Б у 1~10|new2_2~Б у 2~10|before1~Ранее 1~13~dec|before2~Ранее 2~13~dec|usage~Нагрузка~16',39)
table('Сила','raw — до округления навыков, skills — после, display — целая оценка на карточке. Индексы 51 и 21 относятся к v5.1 и варианту v2.1.','league~Лига~11~key|position~Поз.~11|version~Версия~17|n~Игроков~12|p1~P1~11~dec|median~Медиана~13~dec|p90~P90~11~dec|p99~P99~11~dec|maximum~Максимум~16~dec|sd~Разброс~13~dec|mean_skill_sd~Средний разброс навыков~22~dec',28)
table('Сходство','full — полный профиль, common — только общие подтверждённые признаки. Основной порог близости равен 2. Для чувствительности показаны 1,5 и 2,5.','league~Лига~10~key|position~Поз.~9|version~Версия~16|support~Сравнение~16|axes~Осей~10|pairs~Пар~12|exact~Дубли~12|near~Близкие~13~lead|near15~До 1,5~12|near25~До 2,5~12|median_distance~Медиана расстояния~21~dec',32)
table('Проверки','Средняя абсолютная ошибка на отложенных наблюдениях. Положительный выигрыш означает снижение ошибки. Интервалы в разных единицах не суммируются.','test~Проверка~28~key|league~Лига~10|position~Поз.~9|n~N~10|mae_base~База~12~dec|mae~Модель~12~dec|gain~Выигрыш~13~dec|low~Низ 95%~12~dec|high~Верх 95%~12~dec|correlation~Корреляция~16~dec|unit~Единица~21|period~Разбиение~28',34)
table('Цена','Первый игрок дороже и выше по внешнему ориентиру. Отрицательная разница означает более низкую силу. Разные валюты и типы контрактов не смешиваются.','league~Лига~10~key|name1~Первый~28|name2~Второй~28|before~Разница v5.1~15|after~Разница v2.1~15|currency~Валюта~12|amount1~Сумма 1~17|amount2~Сумма 2~17|source1~Цена 1~14~link|source2~Цена 2~14~link|performance1~Игра 1~14~link|performance2~Игра 2~14~link',42)
front.showGridLines=false
for(let i=0;i<8;i++)front.getRange(col(i)+'1').format.columnWidth=[17,16,16,16,17,17,17,18][i]
const row=(i,t,fill=pale,color=ink,size=11,bold=false,h=30)=>band(front,'A'+i+':H'+i,'  '+t,fill,color,size,bold,h)
row(1,'HOCKEYOFFICE     /     PLAYERSOURCES   2.1                                   СРЕЗ    01.08.2026    •    00:00 МСК',ink,white,11,true,30)
row(2,'Индивидуальные наблюдения и пробные оценки',white,ink,20,true,46)
row(3,'Сравнение с PlayerSkills v5.1 по 2 428 игрокам. Исследовательский вариант отделён от игры. Потенциал и действующие оценки сохранены.',white,slate,11,false,34)
row(4,'01     /     Что добавилось к PlayerSources 2.0',dark,white,11,true,25)
front.getRange('A5:H5').values=[['Старт','Игроков','С данными','Впервые','Новых пар','Из них E','Осталось E','С правкой']]
front.getRange('A5:H5').format={...fmt(white,true,10,sea),horizontalAlignment:'center',rowHeight:32}
for(let j=0;j<3;j++){
 let i=6+j
 front.getRange('A'+i).values=[['КХЛ ВХЛ НХЛ'.split(' ')[j]]]
 front.getRange('B'+i+':H'+i).formulas=[['B','C','D','E','F','G','H'].map(c=>"='Лиги'!"+c+(j+5))]
 front.getRange('A'+i+':H'+i).format={...fmt(ink,false,12,j%2?pale:white),horizontalAlignment:'center',rowHeight:30}
}
front.getRange('A9').values=[['Итого']]
front.getRange('B9:H9').formulas=[['B','C','D','E','F','G','H'].map(c=>'=SUM('+c+'6:'+c+'8)')]
front.getRange('A9:H9').format={...fmt(ink,true,12,aqua),horizontalAlignment:'center',rowHeight:34}
front.getRange('B6:H9').setNumberFormat('#,##0')
row(10,'Пара — один игрок и один навык. E обозначает подстановку v5.1. Наличие наблюдения ещё не означает, что оценку стоит менять.',white,slate,11,false,33)
row(11,'02     /     Что проверить после отзывов RC4',dark,white,11,true,25)
row(12,'КХЛ     Верхняя скорость по серии матчей устойчивее разового рекорда. Проверить шкалу баллов и случаи снижения у лидеров.',pale,ink,11,false,32)
row(13,'ВХЛ     У вратарей часто есть лишь три сопоставимых признака. По серии буллитов нельзя судить о выходах за ворота.',white,ink,11,false,32)
row(14,'НХЛ     Частота фиксаций отражает стиль. Вклад качества броска, защиты и возможности продолжить игру требует проверки.',pale,ink,11,false,32)
row(15,'03     /     Открыть раздел',dark,white,11,true,25)
for(let i=0;i<pages.length;i++){
 const c=(i%4)*2,j=16+Math.floor(i/4),cell=col(c)+j
 band(front,cell+':'+col(c+1)+j,'  '+pages[i].name+'  →',i%2?pale:aqua,dark,11,true,28)
 links[0][cell]='#'+pages[i].name
}
row(20,'Источники • 182 карточки, включая методики и отклонённые наборы. На листе «Реестр» есть ссылки, ограничения и вклад в покрытие.',white,slate,10,false,29)
row(21,'Полные профили и строки событий доступны в Parquet. Ключи поиска — rating_id и skill. Данные MoneyPuck.com предназначены для исследования.',white,slate,10,false,30)
row(22,'Вариант для сопоставления   /   G3.4.4                                       Составы и игровые файлы не менялись',ink,white,10,true,25)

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
