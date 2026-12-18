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
const folder='local/stage2/', out=folder+'workbook/'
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
const problems={outside_contract:'Договор за пределами НХЛ',injury:'Травма',injury_review:'Уточнить длительность отсутствия',step_away:'Приостановка выступлений',expected:'Ожидается игра за рубежом',announced_loan:'Объявлена аренда',RFA_no_contract:'Права ОСА, нет договора',unresolved_identity_or_club:'Уточнить клуб или статус',exclude_later_agreement:'Отделить более поздний договор',different_payroll_team:'Клуб в поздней ведомости отличается',term_unverified:'Не подтверждён срок',cap_proxy:'Вместо cap hit использована AAV',term_unknown:'Срок неизвестен',verify_term:'Сверить срок',reserve_charge_check:'Уточнить зачёт резерва',projected_cap_over:'Превышение потолка в сценарии',existing_review:'Расхождение в v1',term_or_financial_review:'Проверить срок или сумму',cap_vs_registry:'Расхождение с реестром',estimated_cap:'Оценка cap hit',aav_difference:'Расхождение AAV',deferred_compensation:'Отложенная выплата',cash_difference:'Расхождение cash',measurement_date:'Дата замера'}
const section={hold:'Не включать',review:'Сверить',lineup_review:'Риск заявки',scenario:'Расчёт бюджета'}
const code=x=>x.split('|').map(v=>problems[v]||v).join(' • ')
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
 const t=s.tables.add(ref,true,'NHLv2Table'+(views.length+1));t.style='TableStyleLight9';t.showFilterButton=true
 header(s.getRange('A3:'+last+'3'))
 body.format.font=font();body.format.rowHeightPx=name==='Проверка'?40:23;body.format.verticalAlignment='center'
 cols.forEach((c,j)=>{
   s.getCell(2,j).format.columnWidthPx=c[1]
   const col=s.getRangeByIndexes(3,j,n,1)
   if(c[3]==='url')col.format.font=font(true,blue)
   else if(c[3])col.setNumberFormat(c[3])
   if(c[4])col.format.wrapText=true
 })
 s.freezePanes.freezeRows(3);s.freezePanes.freezeColumns(freeze)
 views.push({name,rows:n,ref,links:urls,freeze,preview:'A1:'+last+'7'})
}
const clubs=data('OpeningClubs'),profiles=data('ImportProfiles')
const people=new Map(data('Players').map(x=>[x.nhl_id,x])),coaches=json('coaches')
const nm=x=>people.get(x.nhl_id)?.name_ru
table('Клубы','01   /   Комплектование клубов','Слева игровая выборка. В колонке «Организация» учтены все договоры, в том числе недоступные игроки.',clubs,
 [team,['Клуб НХЛ',244,'name_ru'],['Готовы',89,'eligible'],['Нападение',107,'forwards'],['Центры',90,'centers'],['Защита',92,'defenders'],['Вратари',92,'goalies'],['Основа',89,'projected_twenty'],['Скамейка',108,'bench'],['Резерв',87,'reserve'],['Недоступны',118,'unavailable'],['Организация',123,'organization'],['С проверкой сумм',125,'document_ready'],['Договоры молодёжи',127,'signed_prospects'],['Только права',122,'rights_only'],['Средний OVR',117,'strength',dec],['Тренер',206,'head_coach'],['Арена',254,'arena'],['Мест',100,'hockey_capacity',num]],2)
table('Бюджет','02   /   Расчёт под потолком, USD','Условный резерв и отсутствие без признания льготы LTIR. Отрицательный остаток требует пересмотра состава.',clubs,
 [team,['Остаток',142,'projected_space_usd',num],['Нагрузка',145,'scenario_cap_usd',num],['Лимит',135,'planning_limit_usd',num],['Заявка',139,'lineup_net_cap_usd',num],['Резерв',118,'reserve_cap_usd',num],['Травмы',126,'injured_cap_usd',num],['Удержания',129,'retained_usd',num],['Прочее',120,'other_cap_usd',num],['Вне расчёта до проверки',146,'long_absence_review_usd',num],['Деньги заявки',147,'scenario_cash_usd',num],['Сверить в заявке',137,'lineup_to_review']])
table('Звенья','03   /   Возможная расстановка','Прогноз на основе игровой силы и нагрузки. Стороны защиты и смену фланга проверить отдельно.',data('OpeningLines'),
 [team,['Ряд',73,'line'],['Место',109,x=>pos(x.slot)],who,['Амплуа',99,x=>pos(x.position)],['Рейтинг',95,'overall'],['Матчи РЧ',99,'gp_202526'],['Срок и суммы',128,x=>yn(x.document_ready)],['Модель, USD',142,'game_net_cap_usd',num],['Метод',195,x=>({listed:'По позиции',side_projection:'Выбор стороны',wing_projection:'Смена фланга',reserve_projection:'Скамейка'})[x.basis]],id])
table('Игроки','04   /   Реестр хоккеистов','«В подборе» ограничивает кандидатов для расстановки. Импорт всех строк отключён. ОСА означает наличие прав без действующего договора.',profiles,
 [who,['Клуб',80,'organization'],['Статус',184,x=>state[x.state]],['В подборе',109,x=>yn(x.profile_ready)],['Группа',140,x=>role[x.projected_group]],['Амплуа',93,x=>pos(x.position)],['Рейтинг',94,'overall'],['Возраст',91,'age'],['Рост, см',95,x=>people.get(x.nhl_id).height_cm],['Вес, кг',93,x=>people.get(x.nhl_id).weight_kg],['Имя по источнику',236,'name_en'],['Сверка имени',161,x=>({existing:'Внутренний ID',verified_ru:'Карточка',draft_ru:'Список драфта',estimated:'Транслитерация'})[x.name_method]],['Права',93,'rights_owner'],['Рынок НХЛ',114,'nhl_market'],['Фактический клуб',210,'actual_team'],['Прямые',95,'direct'],['Косвенные',109,'proxy'],['Фото',86,x=>yn(x.photo)],id,['Ключ личности',195,'person_id']])
table('Договоры','05   /   Договоры на сезон 2026/27, USD','Суммы по договору, включая спорные записи. Прочерк или пустое поле означает отсутствие подтверждения. Фактические выплаты хранятся отдельно.',data('Contracts'),
 [['Хоккеист',230,nm],team,['Связь',132,x=>x.organization_status==='reported'?'Принята':'Кандидат'],['Cash',131,'cash_usd',num],['AAV',131,'aav_usd',num],['Cap hit',126,'cap_hit_usd',num],['Срок до',118,'expiry_date'],['Проверка',209,'finance_review'],['Вид',145,'contract_type'],['Источник cash',213,'salary_basis'],['Источник cap hit',180,'cap_basis'],['Оговорки',145,'clauses'],id,['Договор',112,'source_url','url'],['Ведомость',127,'salary_source_url','url']])
table('Проверка','06   /   Препятствия для импорта','Причин у одного хоккеиста может быть несколько. Вопросы по договору и невозможность выйти на лёд разделены.',data('ImportBlockers'),
 [team,['Категория',158,x=>section[x.severity]],who,['Причина',480,x=>code(x.reason),null,true],id,['Ключ личности',185,'person_id']])
table('Навыки','07   /   На чём основаны 34 и 24 оценки','Проценты показывают источник данных. Наличие персонального сигнала не гарантирует точность итогового балла.',data('SkillCoverage'),
 [['Навык',245,'name_ru'],['Группа',109,x=>x.kind==='S'?'Полевые':'Вратари'],['Личный v1',110,'v1_individual',num],['Личный v2',110,'v2_individual',num],...['Прямой','Косвенный','Возраст','Группа оценки'].map((a,i)=>[a,126,x=>x[['direct_pct','proxy_pct','age_pct','group_pct'][i]]/100,pct]),['Изменено',113,'value_changed',num],['Ключ',190,'skill']])
table('Тренеры','08   /   Профили тренеров','Указаны 32 действующих главных тренера и 7 кандидатов. Для нейтральной оценки нет индивидуального основания.',data('CoachSkills'),
 [['Тренер',238,x=>coaches[x.staff_id].name_ru||coaches[x.staff_id].name_en],['Клуб',88,x=>coaches[x.staff_id].club],['С данными',116,'evidence_keys'],['Нейтрально',122,'baseline_keys'],['Контроль',115,'control'],['Переходы',118,'transition'],['Прессинг',117,'forecheck'],['Средняя зона',123,'neutralZone'],['Адаптация',118,'adaptability'],['Общение',112,'communication'],['Диалог',104,'dialogue'],['Молодёжь',115,'youth'],['Ветераны',112,'veterans'],['Звёзды',111,'stars']])
table('Лиги','09   /   Сравнение по амплуа','Индикатор отражает результативность или долю сэйвов с поправками. Перенос этого числа на все качества игрока недопустим.',data('ScaleExamples'),
 [['Лига',87,'league'],['Амплуа',93,x=>pos(x.position)],['Группа',154,x=>({leaders:'Лидеры',median:'Середина',reserve:'Резерв',young:'Молодёжь',youth:'Молодёжь',middle:'Середина',prospects:'Молодёжь',reserves:'Резерв'})[x.cohort]||x.cohort],['Место',90,'rank'],['Хоккеист',240,'player_name'],['Матчи',91,'games'],['Минут в игре',120,'avg_minutes',dec],['Индикатор',120,'indicator',dec],['Клубы',220,'clubs']])
table('Фото','10   /   Атрибуция фотографий','Права и авторство сохраняются при использовании. В полном пакете приведены изменения и контрольные суммы файлов.',data('Portraits').filter(x=>x.file_path),
 [['Человек',213,'name'],['Снимок',125,'event_date'],['Лицензия',164,'license'],['Автор',311,'author'],['Оригинал',116,'source_url','url'],['Условия',114,'license_url','url'],['Файл',349,'file_path']])
home.showGridLines=false;home.tabColor=navy
const coverage=data('CoverageChange')
const sizes=[274,83,85,96,540]
sizes.forEach((w,i)=>{home.getCell(0,i).format.columnWidthPx=w})
heading(home,1,'E','HOCKEYOFFICE     /     NHL OPENING     •     01.08.2026                                       G8.1.2     /     V2',navy,'#FFFFFF',16,44)
heading(home,2,'E','32 расстановки по 20 игроков     •     87 мест на скамейке     •     295 профилей прошли дополнительную проверку сроков и сумм',ice,teal,11,32)
heading(home,3,'E','Проверьте «Даллас» и четыре длительных отсутствия. Автоматический импорт отключён. Все суммы указаны в USD.','#FFF0DC',amber,10,28)
home.getRange('A5:E5').values=[['Показатель','v1','v2','Разница','Как читать результат']]
header(home.getRange('A5:E5'))
const end=coverage.length+5
const body=home.getRange('A6:E'+end)
body.values=coverage.map(r=>[r.label,r.v1,r.v2,null,r.note])
body.format={font:font(),rowHeightPx:27,verticalAlignment:'center'}
home.getRange('D6:D'+end).formulas=coverage.map((x,i)=>['=C'+(6+i)+'-B'+(6+i)])
coverage.forEach((x,i)=>{
 checks['D'+(6+i)]=x.change
 if(i%2===0)home.getRange('A'+(6+i)+':E'+(6+i)).format.fill=ice
})
home.getRange('B6:C'+end).setNumberFormat(num)
home.getRange('D6:D'+end).setNumberFormat('+#,##0;[Red](#,##0);0')
home.getRange('C6:D'+end).format.font=font(true,teal)
heading(home,end+2,'E','ПЕРЕХОД К ТАБЛИЦАМ     /     Для возврата нажмите заголовок листа',navy,'#FFFFFF',11,30)
const notes=['Состав, резерв, прогноз силы и арена','Условная нагрузка на потолок по клубам','Сочетания и вратари','Профили, амплуа и владельцы прав','Условия, источники и ограничения','Клубы и игроки, требующие проверки','Доли персональных и групповых сигналов','Оценки штаба и надёжность','Примеры сравнения КХЛ и НХЛ','Правообладатели и лицензии']
views.forEach((v,i)=>{
 const r=end+3+i
 val(home,'A'+r,v.name);links['A'+r]={sheet:v.name}
 home.getRange('A'+r).format={font:font(true,blue),rowHeightPx:24}
 val(home,'B'+r,v.rows);val(home,'E'+r,notes[i])
})
home.freezePanes.freezeRows(5)
book.recalculate()
for(const [a,v]of Object.entries(checks))assert.equal(home.getRange(a).values[0][0],v)
console.log((await book.inspect({kind:'table',range:'Обзор!A5:E9',include:'values,formulas',tableMaxRows:5,tableMaxCols:5,maxChars:750})).ndjson)
console.log((await book.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10},maxChars:500})).ndjson)
const manifest=[{name:home.name,links,checks,preview:'A1:E15'},...views]
for(const [i,v]of manifest.entries()){
 const png=await book.render({sheetName:v.name,range:v.preview,scale:1,format:'png'})
 writeFileSync(out+i+'.png',new Uint8Array(await png.arrayBuffer()))
}
writeFileSync(out+'links.json',JSON.stringify(manifest))
await (await SpreadsheetFile.exportXlsx(book)).save(out+'tables.xlsx')
