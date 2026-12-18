// Read the same typed columns as Parquet. Hyperlinks are attached by the v1 OOXML helper.
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs'
import { join } from 'node:path'
import { createRequire } from 'node:module'
import { pathToFileURL,fileURLToPath } from 'node:url'
import assert from 'node:assert/strict'
process.chdir(fileURLToPath(new URL('../',import.meta.url)))
const runtime=join(process.env.USERPROFILE||process.env.HOME,'.cache/codex-runtimes/codex-primary-runtime/dependencies')
const req=createRequire(join(runtime,'node/index.js'))
const {Workbook,SpreadsheetFile}=await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const folder='local/stage3/', out=folder+'workbook/'
mkdirSync(out,{recursive:true})
const json=n=>JSON.parse(readFileSync(folder+n+'.json','utf8'))
const specs=new Map(json('index').map(t=>[t.name,t]))
const data=n=>{const f=specs.get(n).fields.map(x=>x[0]);return json(n).map(r=>Object.fromEntries(f.map((c,i)=>[c,r[i]])))}
const book=Workbook.create(),home=book.worksheets.add('Обзор')
const navy='#132F48',teal='#00695F',ice='#EBF4F7',ink='#1A374F',blue='#116490',amber='#9A481A'
const font=(bold=false,color=ink,size=10)=>({name:'Arial',bold,color,size})
const num='#,##0;[Red](#,##0);0',dec='0.00',pct='0.0%'
const label=i=>String.fromCharCode(65+i)
const val=(s,k,v)=>{s.getRange(k).values=[[v]]}
const heading=(s,row,last,phrase,fill,color,size,height)=>{
 const range=s.getRange('A'+row+':'+last+row)
 range.merge();val(s,'A'+row,phrase)
 range.format={fill,font:font(true,color,size),verticalAlignment:'center',rowHeightPx:height}
}
const header=r=>{r.format={fill:teal,font:font(true,'#FFFFFF'),verticalAlignment:'center',wrapText:true,rowHeightPx:40}}
const views=[], links={}, checks={}
const id=['NHL ID',105,r=>String(r.nhl_id||'')],who=['Хоккеист',230,'name_ru'],team=['Клуб',83,'club']
const yn=t=>t?'Да':'Нет'
const pos=x=>({L:'ЛН',LW:'ЛН',C:'ЦН',R:'ПН',RW:'ПН',D:'З',LD:'ЛЗ',RD:'ПЗ',G:'ВР',BENCH:'Скамейка'})[x]||x
const state={outside_contract:'Договор вне НХЛ',contract:'Контракт',inactive:'Вне состава',external:'Внешнее размещение',historical:'История',unsigned_prospect:'Проспект без договора',unresolved:'Требует сверки',RFA:'ОСА',UFA:'НСА'}
const role={regular:'В заявке',bench:'Скамейка',reserve:'Резерв',external:'Вне НХЛ',inactive:'Недоступен'}
function table(name,title,sub,rows,cols,freeze=1){
 const s=book.worksheets.add(name),n=rows.length,last=label(cols.length-1),ref='A3:'+last+(3+n),urls={}
 s.showGridLines=false;s.tabColor=teal
 heading(s,1,last,title,navy,'#FFFFFF',14,34)
 heading(s,2,last,sub,ice,ink,10,26)
 urls.A1={sheet:home.name}
 s.getRange('A3:'+last+'3').values=[cols.map(x=>x[0])]
 const matrix=rows.map((r,i)=>cols.map((c,j)=>{
   const v=typeof c[2]==='function'?c[2](r):r[c[2]]
   if(v==null||v==='')return null
   if(c[3]==='url'){assert(/^https?:\/\//.test(v));urls[label(j)+(i+4)]={url:v};return 'Открыть'}
   return typeof v==='string'&&v.startsWith('=')?"'"+v:v
 }))
 const body=s.getRangeByIndexes(3,0,n,cols.length)
 body.values=matrix
 const t=s.tables.add(ref,true,'NHLv3Table'+(views.length+1));t.style='TableStyleLight9';t.showFilterButton=true
 header(s.getRange('A3:'+last+'3'))
 body.format.font=font();body.format.rowHeightPx=({'Решения':56,'Правила':80,'Навыки':54,'Портреты':38})[name]||25;body.format.verticalAlignment='center'
 cols.forEach((c,j)=>{
   s.getCell(2,j).format.columnWidthPx=c[1]
   const col=s.getRangeByIndexes(3,j,n,1)
   if(c[3]==='url')col.format.font=font(true,blue)
   else if(c[3])col.setNumberFormat(c[3])
   if(c[4])col.format.wrapText=true
   if(c[1]<=136 && !c[3])col.format.horizontalAlignment='center'
 })
 s.freezePanes.freezeRows(3);s.freezePanes.freezeColumns(freeze)
 views.push({name,rows:n,ref,links:urls,freeze,preview:'A1:'+last+'7'})
}
const names=new Map(data('PlayerAvailability').map(r=>[r.nhl_id,r])),coaches=json('coaches')
const nm=['Хоккеист',227,r=>names.get(r.nhl_id)?.name_ru||names.get(r.nhl_id)?.name_en]
const camp={outside_organization:'Вне организации',projected_candidate:'Кандидат',reserve_review:'Проверить резерв',unavailable_or_medical_review:'Нет допуска',external_hold:'Внешнее размещение'}
const conf={high:'Высокая',medium:'Средняя',low:'Низкая',insufficient:'Недостаточно'}
const summer={listed_within:'В пределах',exposure_overlap:'Пересекает лимит',above_without_exception:'Выше без льгот'}
const cap={range_scenario:'В диапазоне',over_without_exception:'Выше потолка'}
const salary={annual_crosscheck:'Годовая сверка',reported_v1:'Данные v1',phr_checked:'Сверка PHR',spc_season_checked:'Сезон договора',calculated_full_spc:'Расчёт по годам',aav_proxy:'Оценка по AAV',puckpedia_season:'PuckPedia',individual_report:'Отдельный отчёт',phr_rounded:'Округление PHR'}
const actions={small_margin:'Малый запас',medical_recheck:'Статус травмы',review_bench_loan:'Отправка в резерв',optional_bench:'Размер скамейки',summer_ltir_review:'Летняя льгота',ordinary_ltir_max:'Верхняя граница LTIR',season_ending_max:'Пропуск сезона',reduce_without_ltir:'Снижение без LTIR'}
const url=(k='source_url')=>['Источник',102,k,'url']
const fn=(k,format=num,width=135)=>[k[0],width,k[1],format]
const usd=(title,k)=>fn([title,k])
const confcol=['Надёжность',136,r=>conf[r.rating_confidence||r.confidence]]
const homeRows=data('DataQuality')
table('Клубы','01    /    Готовность клубов','01.08.2026    •    В основе 12 нападающих, 6 защитников и 2 вратаря. Слабые признаки исключены только в столбце «Строго».',data('CareerReadiness'),[
 team,['Организация',229,'name_ru'],['Договоры',92,'organization'],['В лагерь',84,'camp_candidates'],['Основа',78,'core'],['Запас',78,'bench'],['Сверить',90,'lineup_review'],
 ['Рейтинг',89,'mean_ovr',dec],['Личные оценки',98,r=>r.individual_pct/100,pct],['Строго',92,r=>r.excluding_tentative_pct/100,pct],['Лето',177,r=>summer[r.summer_status]],['Заявка',162,r=>cap[r.registration_status]],['Готов к старту',115,r=>yn(r.ready_for_career)]],2)
table('Межсезонье','02    /    Обязательства на 1 августа  •  USD','Лимит 114 400 000. Диапазон по известным статьям без автоматического LTIR. Неизвестные дни в заявке и открытые предложения требуют подтверждения.',data('OffseasonCap'),[
 team,['По учтённым статьям',190,r=>summer[r.cap_status]],usd('Мин. нагрузка','scenario_min_usd'),usd('Макс. нагрузка','scenario_max_usd'),usd('Мин. сверх лимита','min_excess_usd'),['Нет данных о днях',120,'prior_roster_days_required'],['Открытые вопросы по ОСА',126,'qos_to_confirm'],['Оценки по AAV',98,'aav_proxy_count'],usd('Удержания','retained_out_usd'),usd('Выкупы','buyouts_usd'),usd('Перенос','prior_overage_usd'),['Подтверждённое нарушение',155,r=>r.confirmed_violation===1?'Да':'Не установлено']])
table('Регистрация','03    /    Прогноз к подаче заявки  •  USD','Прогноз при неизменной расстановке и без льгот. Отрицательный запас показан красным в скобках. Пол 76 900 000, потолок 104 000 000.',data('RegularSeasonCap').sort((a,b)=>a.projected_space_usd-b.projected_space_usd),[
 team,['Прогноз',164,r=>cap[r.cap_status]],usd('Нагрузка','projected_usd'),usd('Запас','projected_space_usd'),['В заявке',83,'active_count'],usd('Основа','lineup_usd'),usd('Скамейка','bench_usd'),usd('Мед. резерв','medical_hold_usd'),usd('Вне заявки','loan_residual_usd'),usd('Разница с v2','difference_vs_v2_usd'),usd('Удержания','retained_out_usd'),usd('Выкупы','buyouts_usd'),usd('Перенос','prior_overage_usd'),usd('Сверх резерва премий','bonus_excess_usd')])
table('Решения','04    /    Варианты для менеджера  •  USD','Условные варианты нельзя складывать. Состав и исторические суммы сохранены. Перед решением проверьте медицинские и договорные условия.',data('ManagementScenarios'),[
 team,['Вариант',191,r=>actions[r.action]],['Условия и последствия',510,'condition_ru',null,true],usd('Изменение запаса','scenario_delta_space_usd'),usd('Нагрузка после','projection_after_usd'),nm,url()])
table('Звенья','05    /    Прогнозные сочетания','727 мест. Решения по игрокам с пометкой «Нет» в графе «Сверено» требуют дополнительной проверки. Все сочетания предварительные.',data('ProjectedLinesV3'),[
 team,who,['Группа',111,r=>r.group==='regular'?'Основа':role[r.group]],['Звено',74,'line'],['Место',90,r=>pos(r.slot)],['Возраст',84,'age'],['Рейтинг',85,'overall'],confcol,['Сверено',98,r=>yn(r.document_screen)],['Прямые',81,'direct'],['Косвенные',103,'proxy'],['Из них слабые',95,'tentative'],usd('Нагрузка, USD','net_cap_usd'),id],2)
table('Профили','06    /    Хоккеисты и развитие','Закрытые данные хоста. Потенциал и развитие рассчитаны по прошлым сезонам. Интервал отражает модельную неопределённость.',data('PlayerProfileV3'),[
 nm,['Клуб',83,r=>names.get(r.nhl_id).organization],['Позиция',84,r=>pos(r.position_main)],['Возраст',82,'age'],['Рейтинг',83,'overall'],confcol,['Потенциал',105,'potential'],['Низ',65,'potential_low'],['Верх',69,'potential_high'],['Стиль',233,'style_ru'],['Через год',92,'projected_1y'],['Через 3 года',92,'projected_3y'],['Через 5 лет',92,'projected_5y'],['Стабильность',130,'stability'],['Риск травм',106,'injury_tendency'],id])
table('Доступность','07    /    Права и доступность на 1 августа','Принадлежность к клубу, статус свободного агента и возможность участвовать в лагере определены отдельно. Пустое поле означает отсутствие данных.',data('PlayerAvailability'),[
 nm,['Клуб',84,'organization'],['Договор',99,'contract_owner'],['Права',92,'rights_owner'],['Статус',220,r=>state[r.state]||r.state],['Св. агент',92,'free_agent_status'],['Лагерь',200,r=>camp[r.camp_status]],['Проспект',90,r=>yn(r.is_prospect)],['Лига вне НХЛ',131,'external_league'],id])
table('Договоры','08    /    Суммы договоров  •  USD','Ставка за сезон отличается от фактических выплат. Для оценки по AAV поле cap hit остаётся пустым. Источник относится к расчёту нагрузки.',data('ContractObligations'),[
 team,nm,usd('Ставка НХЛ','nhl_cash_usd'),usd('AAV','aav_usd'),usd('Cap hit','cap_hit_usd'),usd('В расчёте клуба','net_cap_usd'),['Метод',168,r=>salary[r.cap_method]],confcol,url('cap_source_url'),['Тип',150,r=>r.one_way==null?null:r.one_way?'Односторонний':'Двусторонний'],usd('За подписание','signing_bonus_usd'),usd('За результат','performance_bonus_usd'),usd('Удержано','retained_cap_usd'),['Подписан',115,'signed_date'],['Проверить дату',110,r=>yn(r.signature_review)],id],2)
table('Статистика','09    /    Полнота истории с 2021/22 по 2025/26','Подсчёт сезонов и строк. Базовые данные за пять сезонов требуют согласованности вратарских бросков. Расширенный фильтр зависит от амплуа.',data('StatisticsCoverage'),[
 nm,['Охват',165,r=>({nhl:'Есть НХЛ',other_only:'Только другие лиги',no_observation:'Нет наблюдений'})[r.status]],['Регулярки НХЛ',104,'nhl_regular'],['Плей-офф НХЛ',103,'nhl_playoffs'],['Иные лиги, строк',117,'other_rows'],['База за 5 лет',117,r=>yn(r.nhl_core_five_clean)],['Расширенный 2025/26',127,r=>yn(r.rich_last)],['Баланс бросков, замечаний',143,'sa_balance_flags'],id])
table('Навыки','10    /    Аудит 58 характеристик','Прямые и косвенные оценки опираются на данные игрока. Столбец «Добавлено» включает слабые признаки. Ограничения указаны для каждого навыка.',data('SkillAudit'),[
 ['Характеристика',199,'name_ru',null,true],['Тип',88,r=>r.kind==='G'?'ВР':'Полевой'],['Прямые',85,'direct'],['Косвенные',102,'proxy'],['Добавлено',103,'added'],['Ограничения',498,'limitations',null,true],['Желаемый замер',290,'desired_measurement',null,true],['По возрасту',101,'age'],['По группе',97,'group']])
table('Тренеры','11    /    Профили тренеров','Сводные оценки по наблюдениям. Последние 56 дополнений имеют низкую уверенность и требуют проверки перед импортом.',data('CoachSkillsV3'),[
 ['Тренер',238,r=>coaches[r.staff_id].name_ru],['Клуб',84,r=>coaches[r.staff_id].club],['Рейтинг',86,'overall_estimate'],confcol,['С данными',103,'evidence_keys'],['Контроль',95,'control'],['Переходы',105,'transition'],['Прессинг',99,'forecheck'],['Гибкость',87,'adaptability'],['Молодёжь',101,'youth'],['Ветераны',99,'veterans'],['Звёзды',87,'stars'],['Общение',98,'communication']])
table('Правила','12    /    Даты применения финансовых правил','Расчёты и ограничения приведены по состоянию на 1 августа. При переходе между редакциями CBA учитываются отдельные даты вступления положений в силу.',data('DatedCapRules'),[
 ['Основание',240,'reference',null,true],['С',110,'valid_from'],['По',110,'valid_through'],['Содержание',541,'formula_ru',null,true],usd('Сумма, USD','amount_usd'),url()])
table('Портреты','13    /    Источники и лицензии','Отдельные снимки могут показывать прежний клуб. Для публикации используйте полное указание авторства и условий из PortraitsV3.',data('PortraitsV3'),[
 ['Имя',227,'name'],['Клуб',80,'club'],['Автор',425,'author',null,true],['Лицензия',164,'license'],url(),['Условия',108,'license_url','url'],['Выбор',88,r=>yn(r.preferred)],id])
home.showGridLines=false;home.tabColor=navy
heading(home,1,'F','HOCKEYOFFICE     /     НХЛ     •     Старт карьеры на 1 августа 2026 года',navy,'#FFFFFF',17,42)
heading(home,2,'F','G8.1.3     /     Сравнение версий     •     32 прогнозных состава     •     Для автоматического импорта нет разрешённых профилей',teal,'#FFFFFF',11,30)
heading(home,3,'F','Пустое поле означает отсутствие сопоставимых данных. Разница рассчитана с итоговой v2. Ссылки на таблицы расположены ниже.',ice,ink,10,26)
const end=homeRows.length+5
;[302,97,96,98,97,474].forEach((w,i)=>{home.getCell(4,i).format.columnWidthPx=w})
home.getRange('A5:F5').values=[['Показатель','v1','v2','v3','v3 − v2','Как читать результат']]
header(home.getRange('A5:F5'))
const body=home.getRange('A6:F'+end)
body.values=homeRows.map(x=>[x.label,x.v1,x.v2,x.v3,null,x.note])
body.format={font:font(),rowHeightPx:29,verticalAlignment:'center'}
home.getRange('B6:E'+end).format.horizontalAlignment='center'
homeRows.forEach((x,i)=>{
 const r=i+6
 if(x.v2!=null){home.getRange('E'+r).formulas=[['=D'+r+'-C'+r]];checks['E'+r]=x.v3-x.v2}
 if(!(i%2))home.getRange('A'+r+':F'+r).format.fill=ice
})
home.getRange('B6:D'+end).setNumberFormat(num)
home.getRange('E6:E'+end).setNumberFormat('+#,##0;[Red](#,##0);0')
home.getRange('D6:D'+end).format.font=font(true,teal)
heading(home,end+2,'F','ПЕРЕХОД К ТАБЛИЦАМ     /     Для возврата нажмите заголовок листа',navy,'#FFFFFF',11,30)
views.forEach((v,i)=>{
 const r=end+3+i
 val(home,'A'+r,v.name);links['A'+r]={sheet:v.name}
 home.getRange('A'+r).format={font:font(true,blue),rowHeightPx:24}
 val(home,'B'+r,v.rows);val(home,'F'+r,'Строк в таблице  •  '+v.rows.toLocaleString('ru-RU'))
})
home.freezePanes.freezeRows(5)
book.recalculate()
for(const [a,v]of Object.entries(checks))assert.equal(home.getRange(a).values[0][0],v)
console.log((await book.inspect({kind:'table',range:'Обзор!A5:F9',include:'values,formulas',tableMaxRows:5,tableMaxCols:5,maxChars:750})).ndjson)
console.log((await book.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10},maxChars:500})).ndjson)
const manifest=[{name:home.name,links,checks,preview:'A1:F15'},...views]
for(const [i,v]of manifest.entries()){
 const png=await book.render({sheetName:v.name,range:v.preview,scale:1,format:'png'})
 writeFileSync(out+i+'.png',new Uint8Array(await png.arrayBuffer()))
}
writeFileSync(out+'links.json',JSON.stringify(manifest))
await (await SpreadsheetFile.exportXlsx(book)).save(out+'tables.xlsx')
