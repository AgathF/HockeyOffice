// Run from research/nhl with Node 26 and the Codex spreadsheet runtime.
// Reads the local database in one read-only transaction. No game or network access.
import { DatabaseSync } from 'node:sqlite';
import { createRequire } from 'node:module';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { join } from 'node:path';
import { existsSync } from 'node:fs';
import { mkdir, writeFile } from 'node:fs/promises';
import { execFileSync } from 'node:child_process';
import assert from 'node:assert/strict';

process.chdir(fileURLToPath(new URL('.', import.meta.url)));
const runtime = join(process.env.USERPROFILE || process.env.HOME, '.cache/codex-runtimes/codex-primary-runtime/dependencies');
const req = createRequire(join(runtime, 'node/index.js'));
const { Workbook, SpreadsheetFile } = await import(pathToFileURL(req.resolve('@oai/artifact-tool')));
const scratch = 'local/bookwork';
await mkdir(scratch, {recursive:true});
const db = new DatabaseSync('local/HockeyOffice-NHL-G8.1-v1.sqlite', {readOnly:true});
db.exec('BEGIN');
const sql = s => db.prepare(s).all();
const one = s => Object.values(db.prepare(s).get())[0];
assert.equal(one('SELECT cutoff FROM metadata'), '2026-08-01');
assert.equal(one('SELECT start_season FROM metadata'),20262027);
const book = Workbook.create();
const home = book.worksheets.add('Обзор');
const groups = [];
const lookup = (dict,key) => dict[key] ?? key;
const confidence = x => lookup({high:'Высокая', medium:'Средняя', low:'Низкая', reference:'Справочно','per file':'По файлу'},x);
const pos = x => lookup({L:'ЛН',LW:'ЛН',R:'ПН',RW:'ПН',C:'ЦН',D:'З',F:'Н',G:'В'},x);
const hand = x => lookup({L:'Левый',R:'Правый'},x);
const year = x => x == null ? null : String(x).slice(0,4)+'/'+String(x).slice(-2);
const status = x => lookup({reported:'По источнику',candidate:'Кандидат',unknown:'Неизвестен',signed_ELC:'Подписан ELC',UFA:'НСА',RFA:'ОСА'},x);
const method = x => lookup({aggregate:'Статистика',limited:'Малая выборка',prior:'Базовая оценка'},x);
const stage = x => lookup({prospect:'Проспект',development:'Развитие',plateau:'Плато',veteran:'Ветеран'},x);
const staffRole = x => lookup({
  affiliate_head_coach:'Главный тренер фарм-клуба',assistant_coach:'Помощник тренера',
  assistant_general_manager:'Заместитель генменеджера',assistant_skating_coach:'Помощник тренера по катанию',
  assistant_to_gm:'Помощник генменеджера',assistant_to_video_coach:'Помощник видеотренера',
  assistant_video_coach:'Ассистент видеотренера',associate_coach:'Старший тренер',
  executive_vp_hockey_ops:'Исполнительный вице-президент',general_manager:'Генеральный менеджер',
  goalie_coach:'Тренер вратарей',goalie_development:'Развитие вратарей',goalie_scout_development:'Подбор и развитие вратарей',
  goaltending_director:'Руководитель по вратарям',head_coach:'Главный тренер',head_video_coach:'Главный видеотренер',
  hockey_operations_president:'Президент по хоккейным операциям',senior_adviser:'Старший советник',
  skills_coach:'Тренер по технике',video_coach:'Видеотренер',video_coordinator:'Координатор видео'
},x);
const navy = '#193655', blue = '#185C91', teal = '#14635F', ink = '#1F3247', light = '#EFF4FA';
const font = (bold=false,color=ink,size=10) => ({name:'Arial',size,bold,color});
const count = '#,##0', pct = '0.0%', dec = '#,##0.00', date = 'yyyy-mm-dd';
const col = n => n>26 ? col(Math.floor((n-1)/26))+String.fromCharCode((n-1)%26+65) : String.fromCharCode(n+64);
const header = r => {r.format={font:font(true,'#FFFFFF'),fill:navy,horizontalAlignment:'center',
    verticalAlignment:'center',wrapText:true,borders:{insideVertical:{style:'thin', color:'#FFFFFF'}}}};
const linked = r => { r.format.font=font(true,blue); };
const text = (s,a,t) => { s.getRange(a).values=[[t]]; };
const formula = (s,a,f) => { s.getRange(a).formulas=[['='+f]]; };
const dim = (s,r,h) => {s.getRange('A'+r).format.rowHeightPx=h};
function typed(v,fmt){
  if(v===null || v===undefined || v==='')return null;
  if(fmt===date) {
    if(!/^\d{4}-\d{2}-\d{2}$/.test(v)) throw Error('Invalid date '+v);
    const serial=Date.parse(v+'T00:00:00Z') / 86400000 + 25569;
    assert(Number.isInteger(serial),v);
    return serial;
  }
  if(fmt && typeof v!=='number')throw Error('Non-numeric input: '+v+' / '+fmt);
  return typeof v==='string' && v.startsWith('=') ? "'"+v : v;
}
// Column definition: heading, width in pixels, source field (or mapper), number format.
// A URL column uses a native hyperlink with a short readable label in Excel.
const link = (field='source_url',label='Источник') => [label,124,field,null,'url'];
const who = ['Игрок',242,'name_ru'], id = ['NHL ID',102,x=>String(x.nhl_id)];
function table(name,title,explain,unit,sqlText,cols,options={}){
  const sheet = book.worksheets.add(name);
  sheet.showGridLines=false;
  const rows = sql(sqlText), size=rows.length, end=size+3, last=col(cols.length);
  assert(size>0 && new Set(cols.map(c=>c[0])).size===cols.length);
  const links={A1:{sheet:'Обзор'}};
  const data = rows.map((r,i)=>cols.map((c,j)=>{
    if(typeof c[2]!=='function' && !(c[2] in r))throw Error(name+' field '+c[2]);
    const v=typeof c[2]==='function' ? c[2](r) : r[c[2]];
    if(c[4]==='url' && v){
      assert(/^https?:\/\//i.test(v));
      links[col(j+1)+(i+4)]={url:v};
      return 'Открыть';
    }
    return typed(v,c[3]);
  }));
  const number=groups.length+1;
  sheet.tabColor=options.color || blue;
  sheet.getRange('A1:'+last+'2').format={font:font(),verticalAlignment:'center'};
  text(sheet,'A1','Обзор'); linked(sheet.getRange('A1'));
  text(sheet,'B1',title); sheet.getRange('B1').format.font=font(true,navy,14);
  text(sheet,'A2',explain);sheet.getRange('A2').format.font={...font(false,'#455E73'),italic:true};
  dim(sheet,1,32);dim(sheet,2,27);dim(sheet,3,44);
  const head=sheet.getRange('A3:'+last+'3'), body=sheet.getRange('A4:'+last+end);
  head.values=[cols.map(c=>c[0])];
  body.values=data;
  const ref='A3:'+last+end;
  const t=sheet.tables.add(ref,true,'NHLTable'+number);
  t.style='TableStyleLight9'; t.showFilterButton=true;
  header(head);
  body.format.font=font();
  body.format.verticalAlignment='center';
  body.format.rowHeightPx=options.h || 23;
  cols.forEach((c,j)=>{
    const column=sheet.getRangeByIndexes(3,j,size,1);
    sheet.getCell(2,j).format.columnWidthPx=c[1];
    if(c[3])column.setNumberFormat(c[3]);
    if(c[4]==='url')linked(column);
    if(c[4]==='wrap')column.format.wrapText=true;
    if(c[4]==='flag')column.conditionalFormats.add('containsText',{text:'Кандидат',format:{fill:'#FFF1D6',font:{color:'#844A07'}}});
  });
  sheet.freezePanes.freezeRows(3);sheet.freezePanes.freezeColumns(options.freeze || 1);
  const region = letter => "'"+name+"'!"+letter+'4:'+letter+end;
  const g={name,ref,unit,rows:size,links,region,col:field=>{
    const j=cols.findIndex(c=>c[0]===field);assert(j>=0,field);return region(col(j+1));
  },freeze:options.freeze || 1,preview:options.preview || 'A1:H7'};
  groups.push(g);
  console.log(name,size,'rows');
  return g;
}

const clubs=table('Клубы','Клубы НХЛ','Число игроков и средний возраст относятся к установленным связям с клубом. Индекс и стратегия рассчитаны по результатам.','клубов',`
 SELECT c.*,a.arena,a.hockey_capacity,a.time_zone,f.ahl,f.echl,m.reported_org,m.mean_age_reported_org,m.competitive_index,m.strategy,
 g.name_ru AS gm,g.status AS gm_status,h.name_ru AS coach,r.points,r.playoff_series_won,d.attendance_per_game,o.principal_owner_or_group
 FROM clubs c JOIN arenas a USING(club) JOIN affiliations f USING(club) JOIN club_assessment m USING(club)
 JOIN staff h ON h.club=c.club AND h.role='head_coach' JOIN staff g ON g.club=c.club AND g.role='general_manager'
 JOIN owners o ON o.club=c.club LEFT JOIN results r ON r.club=c.club AND r.season=20252026
 LEFT JOIN attendance d ON d.club=c.club AND d.season=20252026 ORDER BY c.conference,c.division,c.name_ru`,[
  ['Код',92,'club'],['Клуб',211,'name_ru'],['Конференция',138,x=>x.conference==='Eastern'?'Восточная':'Западная'],
  ['Дивизион',159,x=>lookup({Pacific:'Тихоокеанский',Atlantic:'Атлантический',Central:'Центральный',Metropolitan:'Столичный'},x.division)],
  ['Игроков в базе',107,'reported_org'],['Средний возраст',110,'mean_age_reported_org','0.0'],
  ['Очки 25/26',89,'points'],['Серии выиграны 25/26',128,'playoff_series_won'],
  ['Индекс из 100',100,'competitive_index','0.0'],['Стратегия',217,x=>lookup({compete:'Борьба за плей-офф',contend:'Борьба за Кубок',rebuild:'Перестройка',retool:'Обновление состава'},x.strategy)],
  ['Главный тренер',194,'coach'],['Генеральный менеджер',222,x=>x.gm_status==='vacant'?'Вакансия':x.gm+(x.gm_status==='acting'?' (и. о.)':'')],
  ['АХЛ',263,'ahl'],['ECHL',228,'echl'],['Арена',270,'arena'],['Вместимость',138,'hockey_capacity',count],
  ['Зрителей за матч 25/26',148,'attendance_per_game',count],['Город',158,'city'],['Регион',175,'region'],
  ['Страна',99,'country'],['Часовой пояс',228,'time_zone'],['Год основания',112,'founded_year'],
  ['Кубки Стэнли',111,'stanley_cups'],['Владелец',450,'principal_owner_or_group'],['Название на английском',223,'name_en'],link()
],{freeze:2});
assert.equal(clubs.rows,32);
const people=table('Игроки','Игроки и оценки HockeyOffice','Рейтинг и потенциал по шкале 1–99. Базовая оценка применяется без достаточных наблюдений. Организация может отличаться от команды.','уникальных игроков',`
 SELECT p.*,r.organization,r.actual_team,r.contract_status,r.rights_club,r.review_required,r.availability,
 f.overall,f.potential,f.method,f.confidence AS rating_confidence,e.position_extra,e.style_ru,e.age_stage,b.existing_id
 FROM players p JOIN roster_evidence r USING(nhl_id) JOIN profiles f USING(nhl_id)
 JOIN extended e USING(nhl_id) JOIN bridge b USING(nhl_id)
 ORDER BY f.overall DESC,f.potential DESC,p.last_name,p.nhl_id`,[
  who,['Позиция',102,x=>pos(x.position)],['Возраст',100,'age'],['Рейтинг',95,'overall'],['Потенциал',116,'potential'],
  ['Статус договора',156,x=>status(x.contract_status),null,'flag'],['Организация',134,'organization'],
  ['Основа оценки',160,x=>method(x.method)],['Уверенность в оценке',137,x=>confidence(x.rating_confidence)],
  ['Стиль игры',185,'style_ru'],['Этап карьеры',137,x=>stage(x.age_stage)],['Доп. позиция',114,x=>pos(x.position_extra)],
  ['Хват / ловушка',121,x=>hand(x.shoots_catches)],['Дата рождения',137,'birth_date',date],['Рост, см',102,'height_cm'],
  ['Вес, кг',92,'weight_kg'],['Страна рождения',131,'birth_country'],['Спорт. страна',116,'nationality_reported'],
  ['Клуб с правами',123,'rights_club'],['Команда',198,'actual_team'],['Восстановление',170,x=>x.availability?'Есть сообщение':null],
  ['Нужна проверка',145,x=>x.review_required?'Да':'Нет'],['Имя на английском',233,x=>x.first_name+' '+x.last_name],
  ['Русское имя',155,x=>x.name_method==='existing'?'HockeyOffice':'Транскрипция'],id,['ID HockeyOffice',156,'existing_id'],
  ['ID персоны',178,'person_id'],link('bio_source_url','Биография')
]);
assert.equal(people.rows,one('SELECT count(*) FROM players'));
const statsQuery = goalie => `SELECT p.name_ru,p.position,s.* FROM stats s JOIN players p USING(nhl_id)
 WHERE p.position ${goalie?'=':'<>'} 'G' ORDER BY s.season DESC,s.game_type,${goalie?'s.wins DESC,s.gp DESC':'s.points DESC,s.goals DESC'},s.nhl_id`;
const common=[who,['Сезон',106,x=>year(x.season)],['Этап',127,x=>x.game_type===2?'Регулярный':'Плей-офф'],['Клубы',138,x=>x.clubs?.replaceAll('|',', ')],['Игры',78,'gp']];
const time=[['Минут за матч',115,x=>x.atoi_seconds==null?null:x.atoi_seconds/60,dec],['Минут всего',122,x=>x.toi_seconds==null?null:x.toi_seconds/60,'#,##0.0']];
const refs=[id,['Файл',252,'source'],['Дополнительные файлы',506,x=>x.extra_sources?.replaceAll('|',', ')]];
const skaters=table('Полевые','Полевые игроки за пять сезонов','Одна строка на игрока, сезон и этап. Показатели всех клубов объединены. Дополнительная статистика плей-офф доступна частично.','строк статистики полевых',statsQuery(false),[
  ...common,['Голы',74,'goals'],['Передачи',106,'assists'],['Очки',78,'points'],['Плюс / минус',100,'plus_minus'],
  ['Броски',88,'shots'],['Индив. xG',99,'ixg',dec],['Реализация',126,'shooting_pct',pct],...time,
  ['Штраф, мин',104,'pim'],['Силовые приёмы',110,'hits'],['Блоки',87,'blocks'],['Потери',94,'giveaways'],['Отборы',92,'takeaways'],
  ['Голы в большинстве',139,'pp_goals'],['Очки в большинстве',138,'pp_points'],['Очки в меньшинстве',145,'sh_points'],
  ['Вбрасывания',139,'faceoffs'],['Выиграно',112,'faceoff_wins'],['Доля xG на льду',121,x=>x.xgf_pct==null?null:x.xgf_pct/100,pct],
  ['Доля попыток CF',130,x=>x.cf_pct==null?null:x.cf_pct/100,pct],...refs
],{freeze:2});
const goalies=table('Вратари','Вратари за пять сезонов','КН показывает пропущенные шайбы за 60 минут. GSAx — разница между ожидаемыми и фактическими пропущенными шайбами.','строк статистики вратарей',statsQuery(true),[
  ...common,['Старты',98,'starts'],['Победы',94,'wins'],['На ноль',96,'shutouts'],['Отражено, %',124,'save_pct','0.00%'],
  ['КН',82,'gaa',dec],['Броски в створ',111,'shots_against'],['Отражено',114,'saves'],['Пропущено',124,'goals_against'],
  ['xG против',111,'xg_against',dec],['GSAx',99,'gsax',dec],...time,['Опасные броски',119,'high_danger_shots_against'],
  ['Отражено опасных',126,'high_danger_saves'],['Отражено опасных, %',146,'high_danger_sv','0.00%'],
  ['Меньшинство, %',151,'pk_save_pct','0.00%'],...refs
],{freeze:2});
assert.equal(skaters.rows+goalies.rows,one('SELECT count(*) FROM stats'));
const deals=table('Договоры','Договоры на сезон 2026/27','Суммы указаны в долларах США. Для кандидатов связь с клубом требует проверки. Пропущенная сумма неизвестна.','договоров и кандидатов',`
 SELECT p.name_ru,d.* FROM deals d JOIN players p USING(nhl_id)
 ORDER BY d.status DESC,d.club,d.cap_hit_usd DESC,p.last_name`,[
  who,['Клуб',83,'club'],['Связь с клубом',147,x=>status(x.organization_status),null,'flag'],
  ['Суммы',144,x=>lookup({disputed:'Расхождения',partial:'Частично',reported:'По источнику',unknown:'Неизвестны'},x.financial_status)],
  ['Средняя в год, $',137,'aav_usd',count],['Под потолком, $',143,'cap_hit_usd',count],['Выплаты, $',133,'cash_usd',count],
  ['Начало',105,x=>year(x.start_season)],['Конец',104,x=>year(x.end_season)],
  ['Тип',144,x=>lookup({extension:'Продление',standard:'Стандартный'},x.contract_type)],
  ['Уровни',163,x=>lookup({0:'Двусторонний',1:'Односторонний'},x.one_way)],
  ['База, $',131,'base_usd',count],['Бонус при подписании, $',150,'signing_bonus_usd',count],
  ['За результаты, $',142,'performance_bonus_usd',count],['Фарм-клуб, $',135,'minor_salary_usd',count],
  ['Условия',104,'clauses'],['После договора',130,x=>status(x.expiry_status)],['Подписавший клуб',146,'signing_club'],
  ['Подписан',127,'signed_date',date],['Истекает',127,'expiry_date',date],
  ['Надёжность',135,x=>confidence(x.confidence)],id,link(),['Дата события',136,'event_date',date],['Публикация',139,'published_at',date],['Получено',128,'retrieved_at',date]
],{color:teal});
assert.equal(deals.rows,one('SELECT count(*) FROM deals'));
table('Драфт','Выборы на драфте с 2023 по 2026 год','Клуб указан на дату выбора. Права могли перейти другой организации. Аннулированный выбор № 63 в 2026 году исключён.','выборов с NHL ID',`
 SELECT p.name_ru,d.* FROM draft d JOIN players p USING(nhl_id) ORDER BY d.year DESC,d.overall`,[
  who,['Год',80,'year'],['Номер',91,'overall'],['Раунд',89,'round'],['Клуб',86,'club'],['Позиция',109,x=>pos(x.position)],
  ['Хват / ловушка',116,x=>hand(x.shoots_catches)],['Дата рождения',130,'birth_date',date],id,['Английское имя',230,x=>x.first_name+' '+x.last_name],
  ['Дата драфта',133,'event_date',date],['Публикация',139,'published_at',date],['Получено',128,'retrieved_at',date],link(),link('player_url','Карточка')
],{color:teal});
table('Штаб','Руководители и тренеры','Включены опубликованные назначения, временные роли и вакансии. В одном клубе может быть несколько помощников.','должностей, включая вакансии',`
 SELECT * FROM staff ORDER BY club,CASE role WHEN 'general_manager' THEN 0 WHEN 'head_coach' THEN 1 ELSE 2 END,role,name_en`,[
  ['Клуб',98,'club'],['Сотрудник',213,'name_ru'],['Должность',290,x=>staffRole(x.role)],
  ['Статус',146,x=>lookup({acting:'И. о.',active:'В должности',vacant:'Вакансия'},x.status)],
  ['Уровень',133,x=>lookup({development:'Развитие',AHL_ECHL:'AHL и ECHL'},x.level)],
  ['Надёжность',137,x=>confidence(x.confidence)],link(),['Дата события',131,'event_date',date],['Публикация',139,'published_at',date],
  ['Получено',127,'retrieved_at',date],link('check_url','Сверка'),['Английское имя',226,'name_en']
],{freeze:2,color:teal,preview:'A1:G7'});
// Exact-match translations leave changed or previously unseen source terms intact.
const tr = field => row => lookup({
  'appointments and transactions':'Назначения и сделки',
  'contracts and assignment':'Договоры и направление в другие лиги',
  'official aggregates':'Официальные сводные показатели',
  'tracking and skating':'Трекинг и катание',
  'season roster':'Состав на сезон',
  'terms':'Условия использования',
  'CBA and effective periods':'Коллективное соглашение и сроки его действия',
  'minor league affiliations players and awards':'Фарм-клубы, игроки и награды',
  'handedness and history':'Хват и история выступлений',
  'shots and xG':'Броски и ожидаемые голы',
  'on-ice splits':'Статистика при игроке на льду',
  'location and context':'Координаты и игровой контекст',
  'models and player value':'Модели и оценка вклада игроков',
  'identity and prospect roles':'Идентификация и амплуа проспектов',
  'contract terms':'Условия договоров',
  'history':'История выступлений',
  'play by play and events':'Протоколы и события матчей',
  'event parsing':'Обработка событий матчей',
  'request and response schemas':'Схемы запросов и ответов',
  'historical skater and goalie events and bios':'Архив событий и биографий полевых и вратарей',
  'box scores and club splits':'Протоколы и статистика по клубам',
  'historical season totals and handedness':'Архив сезонных итогов и сведения о хвате',
  'incomplete reference control':'Неполная контрольная выборка',
  'claims and ID references':'Сведения о договорах и идентификаторы',
  'historical records arena information and awards':'История клубов, арены и награды',
  'portrait links':'Ссылки на портреты',
  'public':'Открытый доступ',
  'web shell':'Веб-интерфейс',
  'unavailable in this environment':'Недоступен при проверке',
  'homepage blocked / some indexed cards':'Главная страница недоступна, отдельные карточки в поиске',
  'available with terms':'Доступ на условиях сайта',
  'inaccessible here':'Недоступен при проверке',
  'public landing and subscription':'Открытая главная страница и разделы по подписке',
  'public terms / premium sections':'Открытые условия и платные разделы',
  'public landing':'Открытая главная страница',
  'public GitHub':'Открытый репозиторий GitHub',
  'individual dated confirmations':'Подтверждение отдельных событий и их дат',
  'club reports take priority':'Приоритет у сообщений клуба',
  'check individual disputed records':'Сверка спорных записей',
  'not imported':'Импорт не проводился',
  'not fetched':'Данные не загружены',
  'avoid unauthorized extraction and use of photos':'Исключены неразрешённый сбор и использование фотографий',
  'direct reference for rules':'Первоисточник правил',
  'individual reports only':'Только отдельные сообщения',
  'individual checks only':'Только точечные проверки',
  'no direct collection':'Прямого сбора нет',
  'no bulk import':'Массового импорта нет',
  'no site import / attributed secondary reports may occur in CC0 research':'Без импорта с сайта. В наборе CC0 возможны сведения со ссылками на вторичные публикации.',
  'R package not required':'Установка пакета R не требуется',
  'not run':'Код не запускался',
  'no forecasts or licensed source code imported':'Прогнозы и код не импортировались',
  'season 2025-26 rebuilt from games / 2023-24 Arizona missing':'Сезон 2025/26 восстановлен по матчам. В исходнике за 2023/24 отсутствует «Аризона».',
  '2025-26 early sample excluded from totals':'Ранняя выборка 2025/26 исключена из сезонных итогов',
  'not used for ratings':'В рейтингах не используется',
  'filter before cutoff and distinguish candidates':'Отбор по игровой дате, отдельный учёт кандидатов',
  'cross-check independent facts':'Перекрёстная сверка фактов',
  'check attribution and personality rights before use':'До использования проверить авторство и права на изображение',
  'own summaries and references':'Собственные сводки и ссылки',
  'links only':'Только ссылки',
  'permission not established':'Разрешение не подтверждено',
  'no redistribution assumed':'Право на распространение не установлено',
  'no bulk reuse permission assumed':'Право на массовое использование не установлено',
  'do not redistribute NHL content':'Не распространять материалы НХЛ',
  'link to documents':'Ссылки на документы',
  'no bulk rights assumed':'Право на массовое использование не установлено',
  'noncommercial with credit and special press terms / other uses require inquiry':'Некоммерчески с атрибуцией. Отдельные условия для прессы. Прочие способы требуют запроса.',
  'no proprietary ratings':'Закрытые рейтинги исключены',
  'no commercial database republication':'Без перепубликации коммерческой базы',
  'no database republication':'Без перепубликации базы',
  'rights reserved':'Права защищены',
  'MIT code not blanket data license':'Код под MIT. Общих прав на данные лицензия не даёт.',
  'GPL-3.0 code':'Код под GPL-3.0',
  'Apache-2.0 code':'Код под Apache-2.0',
  'GPL-3.0 project / historical extracts local only':'Проект под GPL-3.0. Исторические выборки только локально.',
  'MIT code / extracts local only':'Код под MIT. Выборки только локально.',
  'no explicit data license / local only':'Явная лицензия данных отсутствует. Только локально.',
  'local comparison only':'Только локальная сверка',
  'CC0-1.0 data / MIT code / no third party text':'Данные CC0-1.0, код MIT. Тексты третьих лиц исключены.',
  'original text not copied / CC BY-SA applies to article text':'Текст статей не копировался. Для текста действует CC BY-SA.',
  'per-file terms':'Условия каждого файла проверяются отдельно'
},row[field]);
table('Источники','Источники и условия использования','Реестр включает проверенные ресурсы, в том числе недоступные при сборе. Условия распространения указаны по сведениям реестра.','проверенных ресурсов',
 'SELECT * FROM sources ORDER BY name COLLATE NOCASE',[
  ['Ресурс',194,'name'],['Надёжность',141,x=>confidence(x.confidence)],link('source_url','Ссылка'),['Проверено',133,'checked_at',date],
  ['Сведения',267,tr('fields'),null,'wrap'],['Доступ',246,tr('access'),null,'wrap'],['Применение',342,tr('usage'),null,'wrap'],['Распространение',353,tr('redistribution'),null,'wrap']
],{h:67,color:'#627489',preview:'A1:F7'});
table('Файлы','Файлы исторической статистики и биографий','Имена файлов связывают строки статистики с версией данных в репозитории. Дата публикации относится к источнику.','исходных файлов',
 'SELECT * FROM inputs ORDER BY repo,file',[
  ['Файл',282,'file'],['Репозиторий',253,'repo'],link('source_url','Ссылка'),['Строк',105,'lines',count],
  ['Публикация',140,'published_at',date],['Получено',130,'retrieved_at',date],['Путь в репозитории',534,'path',null,'wrap'],['SHA-256',566,'sha256']
],{h:46,color:'#627489',preview:'A1:F7'});
// The overview is computed from the actual exported cells, then cross-checked against SQLite.
const checks = {};
const links = {};
const metric = (address,expr,expected)=>{
  formula(home,address,expr);
  checks[address]=expected;
};
home.showGridLines=false;
home.tabColor=navy;
const all=home.getRange('A1:G27');
all.format={font:font(),verticalAlignment:'center'};
all.format.rowHeightPx=26;
[176,119,255,28,246,112,112].forEach((w,i)=>{home.getCell(0,i).format.columnWidthPx=w});
dim(home,1,10);dim(home,2,37);dim(home,3,28);dim(home,4,10);dim(home,15,12);dim(home,16,31);dim(home,23,10);
text(home,'A2','HockeyOffice. База НХЛ на 1 августа 2026 года');
home.getRange('A2').format.font=font(true,navy,16);
home.getRange('A2:G2').format.borders={bottom:{style:'thin',color:blue}};
text(home,'A3','Сезон 2026/27. Исследовательская версия G8.1. Нажмите на название листа, чтобы открыть таблицу с фильтрами.');
home.getRange('A3').format.font={...font(false,'#415670'),italic:true};
const columns=(ref,items)=>{const r=home.getRange(ref); r.values=[items];header(r)};
columns('A5:C5',['Раздел','Строк','Что учтено']);
columns('E5:G5',['Данные об игроках','Игроков','Доля']);
dim(home,5,30);
for(const i of [6,8,10,12,14,18,20,22]){
  home.getRange('A'+i+':C'+i).format.fill=light;
  home.getRange('E'+i+':G'+i).format.fill=light;
}
groups.forEach((g,i)=>{
  const row=6+i;
  const cell='A'+row;
  text(home,cell,g.name);links[cell]={sheet:g.name};linked(home.getRange(cell));
  metric('B'+row,'COUNTA('+g.region('A')+')',g.rows);
  text(home,'C'+row,g.unit);
});
home.getRange('B6:B14').setNumberFormat(count);
const coverage=[
 ['Известна дата рождения','COUNT('+people.col('Дата рождения')+')','players WHERE birth_date IS NOT NULL'],
 ['Известен рост','COUNT('+people.col('Рост, см')+')','players WHERE height_cm IS NOT NULL'],
 ['Известен вес','COUNT('+people.col('Вес, кг')+')','players WHERE weight_kg IS NOT NULL'],
 ['Известна страна рождения','COUNTA('+people.col('Страна рождения')+')','players WHERE birth_country IS NOT NULL'],
 ['Установлена организация','COUNTA('+people.col('Организация')+')','roster_evidence WHERE organization IS NOT NULL'],
 ['Найден ID в HockeyOffice','COUNTA('+people.col('ID HockeyOffice')+')','bridge WHERE existing_id IS NOT NULL'],
 ['Оценка по статистике','COUNTIFS('+people.col('Основа оценки')+',"Статистика")',"profiles WHERE method='aggregate'"],
 ['Малая выборка','COUNTIFS('+people.col('Основа оценки')+',"Малая выборка")',"profiles WHERE method='limited'"],
 ['Только базовая оценка','COUNTIFS('+people.col('Основа оценки')+',"Базовая оценка")',"profiles WHERE method='prior'"]
];
coverage.forEach(([label,expr,from],i)=>{
  const row=i+6;
  text(home,'E'+row,label);
  const n=one('SELECT count(*) FROM '+from);
  metric('F'+row,expr,n);
  metric('G'+row,'F'+row+'/$B$7',n/people.rows);
});
home.getRange('F6:F14').setNumberFormat(count);home.getRange('G6:G14').setNumberFormat(pct);
text(home,'A16','Строки статистики по сезонам и этапам');
home.getRange('A16').format.font=font(true,navy,13);
columns('A17:C17',['Сезон','Полевые, РЧ','Вратари, РЧ']);
columns('E17:G17',['Полевые, плей-офф','Вратари, ПО','Всего']);
dim(home,17,34);
for(let i=0;i<5;i++){
  const season = 20212022+10001*i, row=i+18;
  text(home,'A'+row,year(season));
  for (const [letter,g,gt] of [['B',skaters,2],['C',goalies,2],['E',skaters,3],['F',goalies,3]]){
    const type=gt===2?'Регулярный':'Плей-офф';
    const formulaText='COUNTIFS('+g.col('Сезон')+',$A'+row+','+g.col('Этап')+',"'+type+'")';
    const expected=one(`SELECT count(*) FROM stats JOIN players USING(nhl_id) WHERE season=${season} AND game_type=${gt} AND position${g===goalies?'=':'<>'}'G'`);
    metric(letter+row,formulaText,expected);
  }
  metric('G'+row,'SUM(B'+row+':F'+row+')',one('SELECT count(*) FROM stats WHERE season='+season));
}
home.getRange('B18:G22').setNumberFormat(count);
text(home,'A24','Как читать данные');
home.getRange('A24').format.font=font(true,navy,12);
text(home,'A25','РЧ означает регулярный чемпионат, ПО — плей-офф. В сезонах 2021/22 и 2022/23 учтены игроки этого справочника.');
text(home,'A26','Для рейтингов использованы сезоны с 2023/24 по 2025/26. Потенциал — скрытая игровая оценка, доступная в исследовательской базе.');
text(home,'A27','Пустая ячейка означает отсутствие данных или неприменимость показателя. Неизвестный статус договора не означает, что игрок свободен.');
db.exec('COMMIT');
db.close();
book.recalculate();
const inspection=await book.inspect({kind:'table',range:'Обзор!A5:G14',include:'values,formulas',tableMaxRows:10,tableMaxCols:7,maxChars:2000});
console.log(inspection.ndjson);
for(const [a,expected] of Object.entries(checks)){
  const got=home.getRange(a).values[0][0];
  assert(typeof got==='number' && Math.abs(got-expected)<1e-8, a+' '+got+' != '+expected);
}
const scan=await book.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10},maxChars:600});
console.log(scan.ndjson);
const manifest=[{name:home.name,links,preview:'A1:G27',checks},...groups];
for(const [i,s] of manifest.entries()){
  const png=await book.render({sheetName:s.name,range:s.preview,scale:1,format:'png'});
  await writeFile(scratch+'/'+i+'.png',new Uint8Array(await png.arrayBuffer()));
}
await writeFile(scratch+'/links.json',JSON.stringify(manifest));
await (await SpreadsheetFile.exportXlsx(book)).save(scratch+'/tables.xlsx');
const py=join(runtime,'python',process.platform==='win32'?'python.exe':'bin/python3');
execFileSync(existsSync(py)?py:'python',['-B','workbook_data.py'],{stdio:'inherit'});
