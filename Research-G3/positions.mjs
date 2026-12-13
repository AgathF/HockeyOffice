import {legacy,by,norm,type,game,json,write,clubnames,csv,keyed,as_of,season,base,txt} from './io.mjs';
import {generate} from './match.mjs';
import fs from 'node:fs';
const slots=['LW','C','RW','LD','RD','G'], fields=[...slots,'shoots','catches'],key=['player_id','season','as_of'];
const K=by(game('LeaguePlayers')),ev=by(game('PlayerEvidence')),au=by(game('VhlAudit')),vhl=by(game('VhlReserve')),mhl=by(game('YouthFull')),fa=by(game('AgentPool'));
const optional=file=>fs.existsSync(file)?csv(file):[];
const datasets=[['KHL','lines'],['VHL','lines-vhl'],['MHL','lines-mhl']];
const lines=datasets.flatMap(([comp,dir])=>optional(dir+'/observations.csv').map(x=>({...x,comp})));
const detail=datasets.flatMap(([comp,dir])=>optional(dir+'/stats.csv').map(x=>({...x,comp})));
const flaggedM=optional('lines-mhl/role-conflicts.csv');
const khlRoutes=json('rosters-KHL');
const arch=[...optional('lines/archive-slots.csv'),...optional('inputs/archive-vhl.csv')],sidesD=optional('inputs/defense-KHL.csv'),checkC=optional('goalie-catches-audit.csv');
const checkpoint=process.argv[2]||'ALL',leagues=checkpoint==='ALL'?['KHL','VHL','MHL','FA']:[checkpoint];
const fits=[],observations=[],catalog=[],issues=[],summary=[],usage=[];
const names=Object.groupBy(legacy,p=>norm(p.name));const duplicate=new Set(legacy.filter(p=>names[norm(p.name)].length>1).map(p=>p.id));
for(let lg of leagues){
 let extra=fs.existsSync('inputs/extra-'+lg+'.csv')?csv('inputs/extra-'+lg+'.csv'):[];
 if(fs.existsSync('inputs/skaters-'+lg+'.csv'))extra.push(...csv('inputs/skaters-'+lg+'.csv'));let catches=json('catch-'+lg); let rosters=json('rosters-'+lg),dates=json('dob-'+lg);
 let official=json('official-'+lg);
 for(let {p,star,ep} of generate(lg)){
 let startAt=observations.length;let id=p.id,g=type(p)==='G',basekey=keyed(id),club=clubnames[lg][p.club]||'Свободные агенты';
 let o=(field,value,observation,url,confidence,basis,kind='fact',date=as_of,source_season=season)=>observations.push({...basekey,field,value,kind,observation,observed_on:date,checked_on:as_of,source_season,url,confidence,basis});
 let issue=(field,reason,detail)=>issues.push({...basekey,league:lg,name:p.name,field,reason,detail});
 let fit={...basekey,...Object.fromEntries(fields.map(s=>[s,'']))};
 let source=vhl[id]?.source||mhl[id]?.source||fa[id]?.profile||ev[id]?.source||'HockeyOffice-Rolling/LeaguePlayers.csv#'+id;
 let playerLines=lines.filter(x=>x.player_id===id&&x.comp===lg);
 for(let row of lines.filter(x=>x.player_id===id&&x.comp!==lg))o('other_league_line',row.line,row.comp+' · '+row.club+' · звено '+row.line,row.url,row.confidence,row.basis,'fact',row.date);
 let tags=[],hands=[],dob=au[id]?.birth||'',orig=type(p);
 let addhand=(field,val,desc,url,conf,basis)=>{ if((g?'catches':'shoots')!==field||!['L','R'].includes(val))return;hands.push({field,val,desc,url,conf,basis});o(field,val,desc,url,conf,basis)};
 let profile=(s,url,conf,basis)=>{if(!s)return;tags.push([s,url,conf,basis]);o('profile',s,'Амплуа в профиле '+s,url,conf,basis)};
 o('game_position',orig,p.position+' · '+club,'HockeyOffice-Rolling/'+(mhl[id]?'YouthFull.csv':vhl[id]?'VhlReserve.csv':fa[id]?'AgentPool.csv':'LeaguePlayers.csv')+'#'+id,'high','Запись старта 0.41.3, включая People и PilotRoster. Не подтверждает конкретный фланг.','game');
 if(duplicate.has(id))issue('identity','name_collision','Сверять полную дату и клуб. Не переносить по одному имени.');
 if(star){
 let desc=star.name+' №'+star.no+' · '+star.age+' лет · '+star.height+' см';
 let how='KHLAllStar, '+(g?'колонка «Ловит», сторона ловушки':'колонка «Хват»')+' в заявке клуба. Сверены ФИО и контекст заявки.';
 addhand(g?'catches':'shoots',star.hand,desc,star.url,star.url===ev[id]?.source?'high':'medium',how);
 o('roster_position',star.pos,desc,star.url,'medium','Раздел клубной заявки');
 }
  for(let a of flaggedM.filter(x=>x.player_id===id)){
 issue('roster_position','game_report_difference',a.date+' · '+a.roster_role+' / '+a.stats_role+' · '+a.stats_url);
 o('conflicting_role',a.stats_role,'Протокол статистики против заявки '+a.roster_role,a.stats_url,'low','Расхождение с '+a.start_url+'. Не переносить в позиции.','fact',a.date)
 }
 if(K[id]){
 let team=khlRoutes.find(r=>r.club===K[id].club);
 let matches=team?.players.filter(r=>Math.abs(r[3].slice(-4)-p.birth)<=1&&norm(r[2].split(' ')[0]+r[2].split(' ').at(-1))===norm(p.name))||[];
 if(matches.length===1){let line=matches[0];dob=line[3];o('roster_position',type({position:line[1][0].toUpperCase()+line[1].slice(1)}),line[2]+' · '+line[3]+' · №'+line[0],team.url,'medium','«Чемпионат», ФИО, клуб, возраст. В заявке могут быть и ушедшие игроки.')}
 }
 let hold=id==='mhl1073868196';
 if(lg==='MHL'){
 let team=rosters.find(r=>r.club===p.club),chosen=team?.players.filter(r=>r[3].endsWith(p.birth)&&norm(r[2].split(' ')[0]+r[2].split(' ').at(-1))===norm(p.name));
 if(chosen?.length===1){let line=chosen[0];dob=line[3];o('roster_position',type({position:line[1][0].toUpperCase()+line[1].slice(1)}),line[2]+' · '+line[3]+' · №'+line[0],team.url,'medium','«Чемпионат», ФИО, год и клуб YouthFull.')}
 }
 if(hold){
 let url='https://engmhl.khl.ru/players/45453/';profile('D',url,'high','04.01.2009, №4 Локо-76, МХЛ прямо указывает Defense.');
 o('shoots','L','Shoots Left',url,'high','Официальная МХЛ, №4. Заблокирован автоматический перенос в карточку вратаря.');
 issue('game_position','quarantine','№4 Локо-76, 04.01.2009. МХЛ указывает защитника, игра и Чемпионат — вратаря. Согласовать смену класса до импорта.');
 }
 let audit=au[id]||Object.values(au).find(a=>a.khlId===id);
 if(audit){
 dob=audit.birth;
 let team=rosters.find(r=>r.club===audit.vhl);
 let line=team?.players.find(r=>r[3]===dob&&norm(r[2]).startsWith(norm(audit.fullName.split(' ')[0])));
 if(line)o('roster_position',type({position:line[1][0].toUpperCase()+line[1].slice(1)}),line[2]+' · '+line[3]+' · №'+line[0],team.url,'high','Заявка ВХЛ, фамилия, полная дата и клуб VhlAudit.');
 }
 let d=dates.find(row=>row[0]===id);if(d){
 let parsed=new Date(d[3]+' UTC');let day=Number.isFinite(+parsed)?parsed.toISOString().slice(0,10).split('-').reverse().join('.'):'';
 if(day&&dob&&day!==dob){issue('identity','date_conflict',dob+' / '+d[3]);ep=null}
 if(day&&!dob)dob=day;
 o('birth',day||d[3],d[1]+' · '+d[3],d[2],'medium','Дата для проверки тёзок. Сопоставление с клубом отдельно.');
 }
 let off=official.find(q=>q.id===id);
 if(off){if(off.dob)dob=off.dob;if(off.hand)addhand(off.field||'shoots',off.hand,off.name,off.url,off.conf||'high',off.basis);if(off.pos)o('roster_position',off.pos,off.name,off.url,'high',off.basis)}
 if(ep){
 let name=ep.name+' · '+ep.birth+' · '+(ep.no?'№'+ep.no+' · ':'')+ep.pos;
 let why='Elite Prospects, заявка '+ep.season+'. Сопоставление по имени, клубу, году и/или номеру и габаритам.';
 let conf=+ep.birth===+p.birth&&+ep.club===+(K[id]?.club??p.club)?'high':'medium';
 if(+ep.birth!==+p.birth)issue('birth','year_difference','Игра '+p.birth+' / EP '+ep.birth+' · '+ep.name+'. Год игры не изменён.');
 if(+ep.club!==+(lg==='VHL'?p.club:(K[id]?.club??p.club)))issue('club','other_club','В профиле '+ep.url+'. Сохранён клуб игры.');
 profile(ep.pos,ep.url,conf,name+'. '+why);
 if(!g)addhand('shoots',ep.hand,name,ep.url,conf,why+' Поле Shoots.');
 let c=catches.find(row=>row[0]===ep.name&&(!row[3]||row[3].endsWith(ep.birth)));
 if(g&&c){let day=c[3]?new Date(c[3]+' UTC').toISOString().slice(0,10).split('-').reverse().join('.'):'';
 let conflict=day&&dob&&day!==dob;
 if(conflict)issue('birth','date_conflict',dob+' / '+day+'. Приоритет официальной заявки, у EP отличается дата.');
 addhand('catches',c[1],ep.name+' · '+c[3],c[2],conflict?'medium':'high','Личный профиль Elite Prospects, Catches означает сторону руки с ловушкой.');if(!dob&&day)dob=day}
 }
 for(let z of extra.filter(x=>x.player_id===id)){
 if(!dob){let match=z.basis.match(/\b\d{2}\.\d{2}\.\d{4}\b/);if(match&&match[0].endsWith(p.birth))dob=match[0]}
 if(z.field==='profile')profile(z.value,z.url,z.confidence,z.basis);
 else addhand(z.field,z.value,z.basis,z.url,z.confidence,z.basis)
 }
 if(id==='mhl3974721618'){dob='21.05.2008';o('birth',dob,p.name,mhl[id].source,'high','Клуб, формат даты ММ/ДД/ГГГГ.')}
 if(id==='mhl1646604515'){dob='14.04.2007';o('birth',dob,p.name,'https://www.championat.com/hockey/_mhl/tournament/6730/players/548658/','medium','Карточка игрока предыдущего сезона.','fact',as_of,'2025/26')}
 for(let a of checkC.filter(x=>x.player_id===id)){
 addhand('catches',a.observation,a.name+' · '+a.birth,a.url,a.confidence,a.basis);if(!dob)dob=a.birth}
 if(id==='mhl1769990046')addhand('catches','R','Максим Подомацкий · ловушка справа','https://snipers.hcsibir.ru/media/news/maksim-podomatskiy-otets-ochen-pomog-mne-dostich-etogo-urovnya/','high','Прямое объяснение вратаря в клубном интервью.');
 let sides=new Set(hands.map(h=>h.val));
 if(sides.size===1)fit[hands[0].field]=hands[0].val;
 if(sides.size>1)issue(hands[0].field,'source_conflict',hands.map(h=>h.val+' '+h.url).join(' | '));
 if(!sides.size&&!hold)issue(g?'catches':'shoots','unknown','Нет однозначной привязки к явному полю источника');
 if(hold)fit.shoots=fit.catches='';
 let exposed=tags.flatMap(row=>row[0].split('/')).filter(x=>slots.includes(x));
 if(hold){}else if(g){fit.G=3;o('G',3,'Специализация вратаря',tags[0]?.[1]||star?.url||source,'high','Выделенная позиция ВР в игре. Модельное соответствие основной роли, не уровень таланта.','estimate')}
 else for(let s of new Set(exposed)){
 let tag=tags.find(row=>row[0].split('/').includes(s));
 let primary=tag[0].split('/')[0]===s;
 fit[s]=primary?3:2;
 o(s,fit[s],tag[0],tag[1],primary?'medium':'low','Порядок точных позиций профиля → проектный уровень. '+(primary?'Первая роль.':'Дополнительная роль.')+' Частота выхода не измерена.','estimate')
 }
 if(id==='sim100351'){
 let url='https://hctraktor.org/belye-medvedi/media/news/91813-lichnaya-tsel-byt-luchshim-vo-vsekh-aspektakh-kak-v-atake-tak-i-v-oborone-ivan-vydrenkov/';
 o('side_report','LD/RD','Иван Выдренков, Трактор. Подтверждает опыт с обеих сторон и особую роль справа при большинстве.',url,'high','Интервью игрока на сайте клуба.');
 for(let s of ['LD','RD']){fit[s]=2;o(s,2,'Игроку привычны оба фланга',url,'medium','Самооценка, без утверждения о природной стороне или доле смен.','estimate')}
 }
 for(let a of sidesD.filter(x=>x.player_id===id)){
 if(!['LD','RD'].includes(a.slot))throw Error('invalid side');
 let y=+a.date.slice(0,4)-(+a.date.slice(5,7)<8?1:0),srcSeason=y?y+'/'+String(y+1).slice(-2):'';
 o('side_report',a.slot,a.basis,a.url,a.confidence,'Сведения о фланге в источнике.','fact',a.date||as_of,srcSeason);
 if(+a.level){fit[a.slot]=Math.max(+fit[a.slot],+a.level);o(a.slot,fit[a.slot],a.basis,a.url,'low','Оценка привычности по указанию стороны, не сила защитника.','estimate',as_of,srcSeason)}}
 let history=arch.filter(x=>x.player_id===id);
 for(let a of history)o('historic_slot',a.slot,a.club+' · №'+a.jersey+' · звено '+a.line,a.url,a.confidence,a.basis,'fact',a.date,a.season);
 for(let s of slots){let rows=history.filter(x=>x.slot===s);let n=new Set(rows.map(x=>x.date)).size;
 if(!hold&&!g&&n>=2&&!fit[s]){fit[s]=1;o(s,1,n+' архивных заявок с явным флангом',rows[0].url,'low','Гипотеза об опыте по двум или более датам. Требует свежего подтверждения. Не считать текущей расстановкой.','estimate',as_of,rows[0].season)}}
 let faceRows=detail.filter(x=>x.player_id===id&&x.comp===lg&&+x.faceoffs>0);
 for(let row of faceRows)o('faceoffs',row.faceoffs,row.club+' · попыток '+row.faceoffs+(row.won!==undefined?' · побед '+row.won:''),row.url,'high','Итог по игроку за весь матч без деления по спецбригадам.','fact',row.date);
 let face=faceRows.filter(x=>+x.faceoffs>=7);
 if(orig==='F'&&!fit.C&&new Set(face.map(x=>x.date)).size>=3){
 fit.C=1;o('C',1,face.length+' матчей с ≥7 вбрасываниями',face[0].url,'low','Косвенный сигнал подмены центра. Вбрасывания не доказывают игру в центре. Проверить на видео. См. таблицу статистики матчей данной лиги.','estimate')}
 let counts={};for(let row of playerLines){if(row.line)counts[row.line]=(counts[row.line]||0)+1;
 if(row.slot&&slots.includes(row.slot))o('slot',row.slot,'Звено '+row.line,row.url,row.confidence,row.basis,'fact',row.date);
 if(row.line)o('line',row.line,row.club+' · звено '+row.line,row.url,row.confidence,row.basis,'fact',row.date)}
 for(let s of slots){let sample=playerLines.filter(x=>x.slot===s);let n=new Set(sample.map(x=>x.date)).size;if(n<2)continue;
 let fraction=n/new Set(playerLines.filter(x=>slots.includes(x.slot)).map(x=>x.date)).size;
 let code=n>=6&&fraction>=.65?3:n>=4&&fraction>=.3?2:1;
 if(!fit[s]||fit[s]<code){fit[s]=code;o(s,code,n+' отдельных дат с ролью '+s,sample[0].url,n>=4?'medium':'low','Порог повторяемости в размеченных протоколах.','estimate')}}
 let freq=Object.entries(counts).sort((a,b)=>b[1]-a[1]),nLines=freq.reduce((a,x)=>a+x[1],0),usual=nLines>=3&&freq[0][1]/nLines>=.6?freq[0][0]:'';
 if(usual)o('usual_line',usual,freq[0][1]+' из '+nLines+' заявок',playerLines[0].url,'low','Не менее трёх дат, доля ≥60%. Только наблюдаемая выборка.','estimate');
 if(!slots.some(s=>fit[s]!==''))issue('fit','unknown','Широкое амплуа без точной роли');
 let proofs=observations.slice(startAt);
 let ref=proofs.find(x=>x.field==='birth'&&x.value===dob)||proofs.find(x=>x.observation.includes(dob)||x.basis.includes(dob));
 let birthUrl=ref?.url||audit?.profileUrl||off?.url||catches.find(x=>x[0]===ep?.name)?.[2];
 if(!dob||!birthUrl)throw Error('Missing DOB source '+id);
 if(!proofs.some(x=>x.field==='birth'&&x.value===dob))o('birth',dob,p.name+' · '+club,birthUrl,ref?.confidence||'medium',ref?'Дата приведена в наблюдении или основании по этому же адресу.':audit?'Дата из VhlAudit 0.41.3, ссылка на профиль ВХЛ.':'Дата из поля рождения в профиле. Дата приведена к ДД.ММ.ГГГГ.');
 let main=hold?'D':g?'G':tags[0]?.[0].split('/')[0]||orig;
 if(!hold&&main==='D'&&orig==='F')issue('profile','broad_position_difference','Порядок D/F у поставщика отличается от амплуа игры. Проверить использование.');
 catalog.push({...basekey,league:lg,club,club_id:p.club,name:p.name,birth_year_game:p.birth,birth_source_raw:dob,birth_url:birthUrl,game_position:orig,import_status:hold?'HOLD':'REVIEW',primary_profile:main,other_profile:tags[0]?.[0].split('/').slice(1).join('/')||'',source_profile:tags[0]?.[0]||'',usual_line:usual,line_sample:nLines,line_counts:freq.map(x=>x.join('×')).join(' '),source_ref:source,profile_url:tags[0]?.[1]||'',start_day:p.day});
 fits.push(fit);
 }
}
for(let lg of leagues){
 let ids=new Set(catalog.filter(x=>x.league===lg).map(x=>x.player_id));let f=fits.filter(x=>ids.has(x.player_id)),c=catalog.filter(x=>ids.has(x.player_id)),count=(field)=>f.filter(x=>x[field]!=='').length;
 summary.push({league:lg,n:f.length,skaters:c.filter(x=>x.game_position!=='G').length,goalies:c.filter(x=>x.game_position==='G').length,shoots:count('shoots'),catches:count('catches'),source_profile:c.filter(x=>x.source_profile).length,additional_exact:f.filter(x=>slots.filter(s=>x[s]!=='').length>1).length,fit_any:f.filter(x=>slots.some(s=>x[s]!=='')).length,forward:c.filter(x=>x.game_position==='F').length,defense:c.filter(x=>x.game_position==='D').length,...Object.fromEntries(slots.map(s=>[s,count(s)])),line_sample:c.filter(x=>x.line_sample).length,usual_line:c.filter(x=>x.usual_line).length,conflicts:issues.filter(x=>x.league===lg&&x.reason==='source_conflict').length})
}
if(checkpoint==='ALL'){
 let twins=[];let grouped=Object.groupBy(catalog,x=>norm(x.name)+'#'+x.birth_source_raw);
 for(let group of Object.values(grouped))if(group.length>1&&group[0].birth_source_raw)for(let a of group){
 let other=group.filter(b=>a!==b).map(x=>x.player_id).join('|');
 twins.push({...keyed(a.player_id),name:a.name,birth:a.birth_source_raw,club:a.club,possible_same_player:other});
 issues.push({...keyed(a.player_id),league:a.league,name:a.name,field:'identity',reason:'same_name_dob',detail:other+'. Совпали имя, фамилия и полная дата. Разные ID сохранены.'})}
 write('identity-links.csv',twins);
}
const folder=checkpoint==='ALL'?'':'checkpoints/'+checkpoint+'/';if(folder)fs.mkdirSync(folder,{recursive:true});
write(folder+'position-fit.csv',fits,[...key,...fields]);write(folder+'position-evidence.csv',observations);write(folder+'players.csv',catalog);write(folder+'review.csv',issues);write(folder+'coverage.csv',summary);console.table(summary);
