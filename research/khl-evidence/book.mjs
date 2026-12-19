// Workbook for private review. Use the existing workstation spreadsheet runtime.
import {createRequire} from 'node:module'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {join,dirname} from 'node:path'
import fs from 'node:fs'
const req=createRequire(import.meta.url)
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const out=join(dirname(fileURLToPath(import.meta.url)),'local')
function load(name){return fs.readFileSync(join(out,'tables',name+'.jsonl'),'utf8').trimEnd().split('\n').map(l=>JSON.parse(l))}
const w=Workbook.create(),front=w.worksheets.add('Итоги')
const ink='#152F49',teal='#006B67',faint='#E4F4F1',pale='#E9F0F6',slate='#3C546B',warm='#FFF2D7',orange='#8E450F',white='#FFFFFF'
const col=i=>String.fromCharCode(65+i)
const fmt=(color=ink,bold=false,size=10,fill)=>({...(fill?{fill}:{}),font:{name:'Calibri',bold,size,color},verticalAlignment:'center',wrapText:true})
function band(s,where,text,fill,color=ink,size=11,bold=false,h=28){
 let a=s.getRange(where);a.merge();a.values=[[text]]
 a.format={...fmt(color,bold,size,fill),rowHeight:h}
}
const names={KHL:'КХЛ',VHL:'ВХЛ',NHL:'НХЛ',MIXED:'Смеш.',F:'Нападающие',D:'Защитники',G:'Вратари'}
const cov=load('Coverage'),reg=load('Registry554'),gf=load('Goalies56'),speed=load('Speed425'),facts=load('Facts')
const feedback=load('Feedback'),other=load('LinkedKHL'),gaps=load('Gaps')
const links=new Map([...other,...reg].map(x=>[x.rating_id,x]))
const labels=Object.fromEntries(gaps.map(x=>[x.skill,x.label]))
const find=(r,m)=>facts.filter(x=>x.rating_id===r && x.metric===m && x.status==='web')
const a=cov[0],pass=gf.filter(x=>x.g_stick==='E'&&x.stick_pass_windows).length,behind=gf.filter(x=>x.behind_episodes).length
const rr=v=>front.getRange(v)
front.showGridLines=false
;[29,11,15,14,15,14,15,13,14].forEach((v,i)=>rr(col(i)+'2').format.columnWidth=v)
band(front,'A2:I2','HOCKEYOFFICE     /     КХЛ      •      Наблюдения за игроками, v1',null,ink,19,true,34)
band(front,'A3:I3','  PLAYER SKILLS  v5.1      /      Срез на 1 августа 2026 года, 00:00 МСК      /      Рабочая книга для владельца и тестера',ink,white,11,true,25)
band(front,'A5:C5','  '+a.web+' из '+a.players+'    •    открытые источники',faint,teal,13,true,33)
band(front,'D5:F5','  '+a.combined+'    •    с учётом смен',pale,ink,13,true,33)
band(front,'G5:I5','  '+a.no_new+'    •    без новых данных',warm,orange,13,true,33)
band(front,'A7:I7','  01     /     Охват по игрокам    •    категории пересекаются, их нельзя складывать',ink,white,11,true,24)
rr('A8:I8').values=[['Группа','Всего','Из открытых источников','Прямые','Косвенные','Экспертные','Смены из архива','Всего с новым','Без новых данных']]
rr('A8:I8').format={...fmt(white,true,10,teal),rowHeight:32}
const order=[0,3,4,5,6,7,8,9,1,2]
rr('A9:I18').values=order.map(i=>{let r=cov[i];return [names[r.group]||r.group,r.players,r.web,r.direct,r.indirect,r.expert,r.recovered,r.combined,r.no_new]})
for(let j=9;j<=18;j++)rr('A'+j+':I'+j).format={...fmt(ink,j===9,11,j===9?faint:j%2?pale:white),rowHeight:20}
rr('B8:I18').format.horizontalAlignment='center'
band(front,'A19:I19','  ВХЛ и НХЛ учитывают только связи с материалами КХЛ. Нижняя треть по v4 служит ориентиром для выборки. Фактическое звено может отличаться.',pale,slate,10,false,30)
band(front,'A21:I21','  02     /     Исходные пробелы E    •    оценки в игре не менялись',ink,white,11,true,24)
for(const [i,t,note] of [
 [22,'Скорость    /    '+a.E_speed, a.gap_22_26+' игроков с пиками за 2022/23–2025/26. У '+a.gap_archive+' есть только старые замеры. У '+a.remaining_speed+' максимум неизвестен.'],
 [23,'Клюшка    /    '+a.E_stick,'У '+pass+' вратарей есть число точных передач и попыток. Для первого паса отдельной серии нет.'],
 [24,'За воротами    /    '+a.E_behind,'У '+behind+' вратарей найдены отдельные эпизоды. Число возможностей неизвестно у всех 56.']]){
 band(front,'A'+i+':B'+i,'  '+t,faint,teal,11,true,28)
 band(front,'C'+i+':I'+i,'  '+note,pale,ink,11,false,28)
}
band(front,'A26:I26','  03     /     Как проверить игрока',ink,white,11,true,24)
for(const [i,txt] of [
 [27,'Начните с «Реестра». Через фильтр найдите фамилию, клуб или ID. Если клуб на старте неизвестен, проверьте отдельный столбец с историей за 2025/26.'],
 [28,'По общему ID найдите «Новые» и «Прежние» сведения. Сопоставьте лигу, период, стадию и объём. Смена или дистанция за матч не подтверждают пиковую скорость.'],
 [29,'Запишите замечание на листе «Отзывы». Выберите категорию и добавьте версию, дату, ожидаемое поведение и эпизод. Для второго замечания скопируйте строку игрока.'],
 [30,'На листе «Метрики» показаны и нулевые результаты поиска. Прочерк в источнике или пустое поле означают отсутствие данных. Число 0 — наблюдаемое значение.']])
 band(front,'A'+i+':I'+i,'  '+txt,i%2?pale:white,ink,11,false,31)
const views=[['Итоги','A1:I30']]
let n=0
function table(name,note,defs,rows,h=30){
 const s=w.worksheets.add(name),r=addr=>s.getRange(addr)
 s.showGridLines=false;n++
 const cols=defs.split('|').map(z=>z.split('~')),last=col(cols.length-1),end=rows.length+4
 let cut=0,px=0
 while(px<122 && cut<cols.length)px+=Number(cols[cut++][1])
 const right=col(cut-1)
 band(s,'A2:'+right+'2',String(n).padStart(2,'0')+'     /     '+name+'      •      '+rows.length.toLocaleString('ru-RU')+' записей',null,ink,16,true,30)
 band(s,'A3:'+right+'3','  '+note,faint,teal,11,false,36)
 r('A4:'+last+'4').values=[cols.map(z=>z[0])]
 if(rows.some(row=>row.length!==cols.length))throw Error(name+' columns')
 for(let j=0;j<rows.length;j+=400){
  const chunk=rows.slice(j,j+400).map(row=>row.map(v=>v===''?null:v??null))
  r('A'+(5+j)+':'+last+(4+j+chunk.length)).values=chunk
 }
 const tab=s.tables.add('A4:'+last+end,true,'Evidence'+n)
 tab.style='TableStyleLight9';tab.showFilterButton=true
 r('A4:'+last+'4').format={...fmt(white,true,10,teal),rowHeight:36}
 r('A5:'+last+end).format={...fmt(ink,false,10),rowHeight:h}
 cols.forEach(([label,width,kind],i)=>{
  let c=col(i),a=r(c+'5:'+c+end)
  r(c+'4').format.columnWidth=Number(width)
  if(+width<=18)a.format.horizontalAlignment='center'
  if(kind==='key')a.format.font={name:'Calibri',bold:true,color:teal,size:10}
  if(kind==='dec')a.setNumberFormat('0.00')
  if(kind==='url')a.format.font={name:'Calibri',size:9,color:'#1C5483'}
 })
 s.freezePanes.freezeRows(4)
 views.push([name,'A1:'+right+'8'])
 console.log(name,rows.length,last)
 return s
}
const ids=x=>[x.name,x.club,x.position,x.id,x.rating_id,x.clubs25]
const idhead='Игрок~28~key|Клуб на старте~23|Поз.~9|ID профиля~16|Общий ID~16|Клубы 25/26~27'
const byName=(a,b)=>a.name.localeCompare(b.name,'ru')
reg.sort(byName)
table('Реестр','Фильтры ищут по двум ID, позиции и клубу. Клуб на старте взят из Profiles51. В истории может быть несколько клубов. E означает исходную подстановку.',
 idhead+'|Результат~26~key|Новые строки~13|Прямые~12|Косвенные~13|Экспертные~13|Матчи со сменами~14|Скорость v5.1~12|Клюшка v5.1~12|За воротами v5.1~13|Пробелов E~12|Пробелы v5.1~82|Возраст~11|Игр 25/26~12|Мин/игру 25/26~13~dec|Статус клуба~25',
 reg.map(x=>[...ids(x),x.result,x.web,x.direct,x.indirect,x.expert,x.shift_boxes,x.speed,x.g_stick,x.g_behind_net,x.missing_n,x.missing.split('|').map(m=>labels[m]||m).join(', '),x.age,x.gp25,x.toi25,x.status]),66)
const fb=table('Отзывы','Найдите игрока по имени, клубу или ID. Введите данные справа от истории. Используйте отдельную строку для каждого замечания.',
 idhead+'|Кто проверял~19|Категория~22|Сборка~18|Игровая дата~17|Спорный навык~24|Роль и звено~24|Что открыл скаут~28|Пример эпизода~42|Ожидалось~36|В игре~36|Ссылка на пример~46',
 feedback.sort(byName).map(x=>[...ids(x),...Array(11).fill(null)]),34)
fb.getRange('G5:Q558').format.fill='#FFF8E9'
for(const [c,values] of [['G',['Владелец','Тестер']],['H',['Рейтинг','Роль','Скаутинг','Импорт','Движок','Интерфейс','Другое']]])
 fb.getRange(c+'5:'+c+'558').dataValidation={rule:{type:'list',values}}
const sLabel=y=>y+'/'+String(y+1).slice(-2)
const priority=x=>x.speed_window==='2022–26'?0:x.speed_window?1:2
table('Скорость','Все 425 исходных E. Показан пик за последнее найденное окно. Дата публикации может отличаться от даты рывка. Полный список окон есть в «Новых».',
 'Игрок~28~key|Период данных~20|Пик, км/ч~13~dec|Сезон~13|Этап~12|Клуб в источнике~25|Окно наблюдения~40|Публикация~16|Общий ID~16|Поз.~10|Клуб на старте~23|История 25/26~26|Источник~68~url',
 speed.sort((x,y)=>priority(x)-priority(y)||byName(x,y)).map(x=>{
 const f=find(x.rating_id,'speed_max').find(f=>f.url===x.peak_url && f.period===x.peak_period)
 return [x.name,x.speed_window||'Не найден',x.latest_peak,f?sLabel(f.season):null,f?.stage,f?.club,x.peak_period,f?.published,x.rating_id,x.position,x.club,x.clubs25,x.peak_url]
 }),42)
table('Вратари','B и E взяты из v5.1. «Окна» показывают число новых серий всех передач. Успех первого паса и частота ошибок за воротами неизвестны.',
 'Вратарь~27~key|Клуб на старте~23|Клюшка v5.1~13|Окна передач~12|За воротами v5.1~14|Эпизоды за воротами~14|Прочие данные о клюшке~24|Точные / попытки по периодам~46|Общий ID~16|Клубы 25/26~26|ID профиля~16|Результат~24',
 gf.sort((a,b)=>b.stick_pass_windows-a.stick_pass_windows||byName(a,b)).map(x=>{
 let f=find(x.rating_id,'g_stick_pass_pct'),misc=facts.filter(z=>z.status==='web'&&z.rating_id===x.rating_id&&z.metric.startsWith('g_stick')&&z.metric!=='g_stick_pass_pct')
 return [x.name,x.club,x.g_stick,x.stick_pass_windows,x.g_behind_net,x.behind_episodes,misc.length?misc.length+' набл.':null,f.map(z=>sLabel(z.season)+' '+z.stage+' • '+z.n+'/'+z.denominator).join('\n'),x.rating_id,x.clubs25,x.id,x.result]
 }),54)
const metricNames={
accel_gt_0p5:'Ускорения > 0,5 м/с²',accel_gt_2:'Ускорения > 2 м/с²',advancing_pass_m:'Продвижение пасами',alternate:'Ассистент капитана',
avg_carry_kmh:'Средняя скорость с шайбой',avg_kmh:'Средняя скорость',avg_shift_seconds:'Средняя смена',battles_won:'Выигрыши шайбы',blocks:'Блоки бросков',
bursts32:'Рывки у порога 32 км/ч',captain:'Капитан',carrying_m:'Дистанция с шайбой',chance_assists:'Пасы под опасный бросок',
distance_m:'Дистанция за период',distance_per_minute:'Дистанция в минуту',first_step_time:'Время на старте',
g_behind_net_exit:'Решение о выходе',g_behind_net_opportunities:'Возможности для выхода',g_behind_net_outlet:'Пас из-за ворот',
g_behind_net_penalty:'Удаление за воротами',g_behind_net_return:'Возврат в ворота',g_behind_net_stop:'Остановка за воротами',g_behind_net_turnover:'Потеря за воротами',
g_first_pass_success:'Точность первого паса',g_return_seconds:'Время возврата',g_stick_completed:'Точные пасы вратаря',
g_stick_leave:'Оставление шайбы',g_stick_miscontrol:'Ошибка обработки',g_stick_outlet:'Передача вратаря',g_stick_pass_pct:'Точность передач вратаря',
g_stick_stop:'Остановка шайбы',g_stick_style:'Стиль игры клюшкой',g_stick_turnover:'Потеря при игре клюшкой',g_stick_usage:'Работа клюшкой',
game_distance_m:'Дистанция за матч',game_shifts:'Смены за матч',giveaways:'Потери шайбы',goals_minus_xg:'Голы сверх xG',gsax:'Предотвращённые голы',
intercepts:'Перехваты',movement_xy:'Траектория игрока',pass_pct:'Точность передач',passes:'Передачи',pk_seconds_per_game:'Меньшинство за матч',
possession_s:'Владение шайбой',quality_of_competition:'Сила соперников',received_passes:'Принятые передачи',scored_shot_probability:'Вероятность гола при броске',
screens:'Заслоны',shootoutAttempts:'Попытки в серии буллитов',shootoutWon:'Успехи в серии буллитов',shot_distance_m:'Дистанция броска',
shot_kmh:'Скорость шайбы при броске',shot_target_accuracy:'Точность броска',shot_xy:'Координаты броска',skating_review:'Экспертная оценка катания',
speed_band_time_pct:'Доля времени в диапазоне',speed_max:'Пиковая скорость',sprint_m:'Дистанция спринтов',takeaways:'Отборы',work_m:'На рабочей скорости',
xg:'Ожидаемые голы',zone_entries:'Входы в зону с шайбой'}
const byFact=new Map(facts.map(z=>[z.fact_id,z]))
const matching=gaps.filter(g=>g.evidence_ids).sort(byName)
table('По навыкам','Только исходные E с новыми сведениями. Несколько фактов могут относиться к одному периоду. Остальные пробелы перечислены в «Реестре» и в Gaps.',
 'Игрок~28~key|Навык~24|Результат~36|Связано строк~13|Общий ID~16|Что найдено~42|Код навыка~22|Клуб на старте~23|История 25/26~27|Один из источников~70~url',
 matching.map(x=>{
 const xs=x.evidence_ids.split(' | ').map(k=>byFact.get(k)),p=links.get(x.rating_id)
 return [x.name,x.label,x.status,xs.length,x.rating_id,[...new Set(xs.map(z=>metricNames[z.metric]))].join(', '),x.skill,p.club,p.clubs25,xs[0].url]
 }),52)
const types={direct:'Прямое',indirect:'Косвенное',expert:'Экспертное',derived:'Расчёт'}
const confidence={high:'Высокая',medium:'Средняя',low:'Низкая'}
const st={prior:'Учтено',repeat:'Повтор',web:'Новое',derived:'Расчёт'}
function factSheet(title,note,select){
 const rows=facts.filter(select).sort((a,b)=>byName(a,b)||a.metric.localeCompare(b.metric)||a.season-b.season)
 table(title,note,
 'Игрок~28~key|Показатель~30|Значение~14|Ед.~14|Сезон~13|Этап~12|Клуб в источнике~25|Общий ID~16|Объём~12|Ед. объёма~18|Знаменатель~15|Ед. базы~17|Период~35|День события~16|Публикация~16|Тип~16|Уверенность~16|Лига факта~14|Лига старта~14|Статус~14|Источник~70~url|Оговорка~68|ID факта~25|Пересечение~25|Набор~15|Код показателя~29',
 rows.map(z=>[z.name,metricNames[z.metric]||z.metric,z.value,z.unit,sLabel(z.season),z.stage,z.club,z.rating_id,z.n,z.n_unit,z.denominator,z.den_unit,z.period,z.event_date,z.published,types[z.kind],confidence[z.confidence],names[z.observed_league],names[links.get(z.rating_id)?.league],st[z.status],z.url,z.note,z.fact_id,z.overlap,z.feed,z.metric]),title==='Расчёты'?85:65)
}
factSheet('Новые','Все лиги старта. Фильтруйте по общему ID и показателю. REG — регулярка, PO — плей-офф. Вложенные периоды не складываются. Для оценки смотрите оговорку.',x=>x.status==='web')
factSheet('Прежние','Исходный трекинг, включая замеры скорости из НХЛ для игроков КХЛ. Повторы помечены и исключены из прироста. REG+PO означает неразделимые стадии.',x=>['prior','repeat'].includes(x.status))
const avg=new Map(facts.filter(x=>x.metric==='avg_shift_seconds').map(z=>[z.overlap,z.value]))
table('Смены','Восстановлены по скобкам после времени на льду в протоколах. Средняя смена рассчитана в секундах. Суммы сезонов могут уже включать эти матчи.',
 'Игрок~28~key|Матч~16|Клуб в протоколе~24|Смены~12|Время на льду, с~15|Секунд на смену~15~dec|Общий ID~16|Лига старта~14|Источник~54~url|ID факта~25',
 facts.filter(z=>z.status==='recovered').sort((a,b)=>byName(a,b)||a.period.localeCompare(b.period)).map(x=>[x.name,x.period,x.club,x.value,x.denominator,avg.get(x.fact_id),x.rating_id,names[links.get(x.rating_id)?.league],x.url,x.fact_id]),26)
factSheet('Расчёты','Метры в минуту и разность голов с xG. Для xG число бросков в створ дано для контекста. Исходная строка указана в поле «Пересечение». Средняя смена — на листе «Смены».',x=>x.kind==='derived'&&x.metric!=='avg_shift_seconds')
table('Метрики','Игроки КХЛ по показателям. В прежних данных учтены также блоки, отборы и перехваты из SeasonDetails и Games. Для скорости здесь учтены только замеры КХЛ.',
 'Показатель~30~key|Код~28|Ед.~14|Прежние~14|Новые~13|Из архива~14|Расчёты~14|Повторы~13|Границы применения~66',
 load('Metrics').map(x=>[metricNames[x.metric],x.metric,x.unit,x.prior,x.web,x.recovered,x.derived,x.repeat,x.note]),45)
table('Сверка','Спорные значения и повторные публикации вынесены отдельно. Решение относится только к указанному показателю.',
 'Игрок~27~key|Общий ID~16|Сезон~14|Этап~12|Показатель~25|Решение~44|Что обнаружено~62|Источник~69~url',
 load('Conflicts').map(x=>[x.name,x.rating_id,sLabel(x.season),x.stage,x.metric,x.decision,x.detail,x.url]),72)
table('ВХЛ и НХЛ','Пересечения с архивом и новыми материалами КХЛ. Стартовая лига берётся из профиля. Полный состав и отсутствующие показатели есть в OtherLeagues.',
 'Игрок~28~key|Старт~12|Клуб на старте~28|Поз.~10|Общий ID~16|История КХЛ~13|Матчи КХЛ~12|Прежние факты~14|Новые строки~13|Из архива~13|Скорость v5.1~14|Клюшка v5.1~13|За воротами v5.1~14|Результат~26|ID профиля~16',
 other.sort(byName).map(x=>[x.name,names[x.league],x.club,x.position,x.rating_id,x.history_rows,x.games,x.prior_khl,x.web,x.shift_boxes,x.speed,x.g_stick,x.g_behind_net,x.result,x.id]),37)
table('Источники','Реестр включает старые материалы и проверенные адреса без извлечённых данных. Число игроков относится к связанным записям. URL можно скопировать в браузер.',
 'Домен~29~key|Привязано игроков~15|Годы начала сезонов~29|Этапы~19|Наборы~36|Ссылка~76~url|Показатели~68',
 load('Sources').map(x=>[x.host,x.people,x.years,x.stages,x.feeds,x.url,x.metrics]),64)
table('Доступ','Где искали данные, что удалось увидеть и какие ограничения остались. Сведения из методических источников не добавляют игроков к охвату.',
 'Раздел~21~key|Наблюдение и ограничения~70|Ссылка~70~url',load('Access').map(x=>[x.scope,x.finding,x.url]),65)
for(const [sheetName,range] of views){
 const view=await w.render({sheetName,range,format:'png',scale:sheetName==='Итоги'?0.9:0.64})
 fs.writeFileSync(join(out,sheetName+'.png'),new Uint8Array(await view.arrayBuffer()))
}
const result=await SpreadsheetFile.exportXlsx(w)
await result.save(join(out,'HockeyOffice-KHL-Evidence-v1.xlsx'))
console.log('PASS workbook export')
