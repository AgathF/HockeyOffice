// Retrospective descriptive audit. No external packages, no game writes.
import {csv,game,legacy,type,by,season,as_of,write,txt} from './io.mjs';
import assert from 'node:assert/strict';
import {existsSync} from 'node:fs';
const players = by(legacy.filter(p=>p.league==='KHL'));
const source=process.argv[2]||(existsSync('position-fit.csv')?'position-fit.csv':'checkpoints/KHL/position-fit.csv');
const fit = csv(source).filter(p=>p.season===season&&p.as_of===as_of&&players[p.player_id]);
const pos = by(fit,'player_id');
assert.equal(fit.length,Object.keys(pos).length,'Duplicate profile');
assert.equal(fit.length,Object.keys(players).length,'Missing KHL profile(s)');
const years = {'2025':'2025/26','2026':'2026/27*'};
const raw = game('PlayerRates');
for (const k of ['id','sourcePlayerId']) assert.equal(new Set(raw.map(x=>x.season+'|'+x[k])).size,raw.length,k);
const rates = raw.filter(r=>players[r.id]).map(r=>{
    const role = type(players[r.id]), p = pos[r.id];
    const isG = role==='G';
    const hand = (isG?p.catches:p.shoots)||'U';
    assert.ok(['L','R','U'].includes(hand)&&years[r.season]&&role);
    assert.equal(r.saves!=='',isG);
    for (const name of ['games','seconds','shots',...(isG?['saves']:['draws','drawsWon','goals','ppGoals','evenGoals','assists','blocks','hits'])]){
        assert.ok((name==='seconds'?/^\d+(?:\.\d+)?$/:/^\d+$/).test(r[name]),r.id+' '+name);
        r[name]=Number(r[name]);
    }
    assert.ok(r.seconds>0&&r.games>0);
    assert.ok(isG?r.saves<=r.shots:(r.drawsWon<=r.draws&&r.goals<=r.shots&&r.ppGoals+r.evenGoals<=r.goals));
    const wing = (role==='F'&&p.C!=='3'&&((p.LW==='3')!==(p.RW==='3'))) ? (p.LW==='3'?'L':'R') : '';
    return {...r,role,hand,wing,points:r.goals+r.assists};
});
const groups=[], deltas=[], counts=[];
const sum = (rows,f)=>rows.reduce((s,p)=>s+p[f],0);
const fixed=(n,k=3)=>Number.isFinite(n)?Number(n.toFixed(k)):'';
const metrics={
    goals60:['goals','seconds',3600],assists60:['assists','seconds',3600],points60:['points','seconds',3600],
    shots60:['shots','seconds',3600],shot_pct:['goals','shots',100],pp_share_pct:['ppGoals','goals',100],
    blocks60:['blocks','seconds',3600],hits60:['hits','seconds',3600],draw_pct:['drawsWon','draws',100],save_pct:['saves','shots',100]
};
const value=(rows,[f,d,c])=>c*sum(rows,f)/sum(rows,d);
const metricsByRole=r=>Object.entries(metrics).filter(([name])=>r==='G'?name==='save_pct':name!=='save_pct');
const B=3000;
const seed=413032;
let state = seed;
const u=()=> (state=(Math.imul(state,1664525)+1013904223)>>>0)/4294967296;
const sample = rows=>Array.from({length:rows.length},()=>rows[Math.floor(u()*rows.length)]);
const quantile=(a,p)=>a[Math.floor(p*(a.length-1))];
const comps={
    F:x=>x.role==='F',
    D:x=>x.role==='D',
    G:x=>x.role==='G',
    F100:x=>x.role==='F'&&x.draws>=100,
    LW3:x=>x.wing==='L',
    RW3:x=>x.wing==='R'
};
const clubCompare=(l,r,spec)=>{
    const a=Object.groupBy(l,p=>p.sourceClub),b=Object.groupBy(r,p=>p.sourceClub);
    let clubs=0,num=0,den=0;
    for (const k of Object.keys(a)){
        if(!k||k==='Все команды'||!b[k])continue;
        const x=sum(a[k],spec[1]),y=sum(b[k],spec[1]);if(!x||!y)continue;
        const weight=x*y/(x+y);
        num+=(value(b[k],spec)-value(a[k],spec))*weight;den+=weight;clubs++;
    }
    return {clubs,within_club_delta:fixed(num/den,4)};
};
for (const [year,label] of Object.entries(years)){
    const set=rates.filter(x=>x.season===year);
    counts.push([label,raw.filter(x=>x.season===year).length,set.length,set.filter(x=>x.role!=='G').length,set.filter(x=>x.role!=='G'&&x.hand!=='U').length,set.filter(x=>x.role==='G').length,set.filter(x=>x.role==='G'&&x.hand!=='U').length,set.filter(x=>x.sourceClub==='Все команды').length]);
    for(const [role,pick] of Object.entries(comps)){
        const rows=set.filter(pick), prefix={stats_season:label.replace('*',''),profile_season:season,as_of,group:role};
        const isG=role==='G';
        const arr = ['L','R','U'].map(h=>rows.filter(p=>p.hand===h));
        assert.equal(arr.flat().length,rows.length);
        for(const [i,rs] of arr.entries()){
            const rec={...prefix,hand:['L','R','U'][i],players:rs.length,games:sum(rs,'games'),seconds:sum(rs,'seconds'),shots:sum(rs,'shots')};
            const stats=['goals','assists','ppGoals','evenGoals','blocks','hits','draws','drawsWon','saves'];
            for(const k of stats)rec[k]=(isG===(k==='saves'))?sum(rs,k):'';
            for(const [k,spec] of Object.entries(metrics))rec[k]=(isG===(k==='save_pct'))?fixed(value(rs,spec),4):'';
            groups.push(rec);
        }
        const [l,r]=arr;
        const specs=metricsByRole(role).filter(([key])=>role==='F100'?key==='draw_pct':key!=='draw_pct'||role==='F');
        const eligible=specs.filter(([,spec])=>[l,r].every(rs=>rs.filter(x=>x[spec[1]]>0).length>=10));
        const diffs=Object.fromEntries(eligible.map(([key])=>[key,[]]));
        if(eligible.length)for(let i=0;i<B;i++){
            const a=sample(l),b=sample(r);
            for(const [key,spec] of eligible){
                const delta=value(b,spec)-value(a,spec);
                if(Number.isFinite(delta))diffs[key].push(delta);
            }
        }
        for (const [key,spec] of specs){
            const ds=diffs[key]?.sort((a,b)=>a-b)||[];
            const dl=value(l,spec),dr=value(r,spec);
            const good=ds.length===B;
            const adj = good ? clubCompare(l,r,spec) : {clubs:'',within_club_delta:''};
            deltas.push({...prefix,metric:key,unit:key.endsWith('pct')?'pp':'per_60',n_L:l.length,n_R:r.length,
                n_L_exposed:l.filter(x=>x[spec[1]]>0).length,n_R_exposed:r.filter(x=>x[spec[1]]>0).length,
                L:fixed(dl,4),R:fixed(dr,4),delta_R_minus_L:good?fixed(dr-dl,4):'',
                p025:good?fixed(quantile(ds,0.025),4):'',p975:good?fixed(quantile(ds,0.975),4):'',
                repeats:ds.length,...adj,status:good?'descriptive':'insufficient'});
        }
    }
}
write('hand-groups.csv',groups);
write('hand-deltas.csv',deltas);
const pretty=(n,d=2)=>n===''?'—':Number(n).toFixed(d).replace(/^-0\.0+$/,'0.'+'0'.repeat(d)).replace('.',',');
const join=rec=>'| '+rec.join(' | ')+' |';
const table=(head,rows)=>[join(head),join(head.map(()=>'---')),...rows.map(join)].join('\n');
const summary=groups.filter(r=>['F','D','F100'].includes(r.group)&&r.hand!=='U').map(r=>[r.stats_season,r.group,r.hand,r.players,pretty(r.seconds/60,0),pretty(r.goals60),pretty(r.assists60),pretty(r.shots60),pretty(r.shot_pct,1),r.draws,pretty(r.draw_pct,1)]);
const comparisons=deltas.filter(r=>r.group==='F'&&['goals60','assists60','shots60','shot_pct','pp_share_pct'].includes(r.metric)||r.group==='D'&&['blocks60','shots60'].includes(r.metric)||r.group==='F100'&&r.metric==='draw_pct');
const mini=comparisons.map(r=>[r.stats_season,r.group,r.metric,pretty(r.delta_R_minus_L),r.status==='descriptive'?pretty(r.p025)+' … '+pretty(r.p975):'—',r.clubs||'—',pretty(r.within_club_delta)]);
const wing=Object.values(years).map(label=>{
    const rows=groups.filter(p=>p.stats_season===label.replace('*',''));
    const n=(g,h)=>rows.find(p=>p.group===g&&p.hand===h).players;
    return [label,...['LW3','RW3','G'].flatMap(g=>['L','R','U'].map(h=>n(g,h)))];
});
const omitted=raw.filter(x=>!players[x.id]).map(x=>x.id);
const decomposition=Object.values(years).map(label=>{
    const [l,r]=groups.filter(p=>p.stats_season===label.replace('*','')&&p.group==='F'&&p.hand!=='U');
    const sl=3600*l.shots/l.seconds,sr=3600*r.shots/r.seconds;
    const pl=l.goals/l.shots,pr=r.goals/r.shots;
    const gap=sr*pr-sl*pl, volume=(sr-sl)*(pr+pl)/2,accuracy=(pr-pl)*(sr+sl)/2;
    const pp=3600*(r.ppGoals/r.seconds-l.ppGoals/l.seconds);
    assert.ok(Math.abs(gap-volume-accuracy)<1e-10);
    return [label,...[gap,volume,accuracy,pp,gap-pp].map(v=>pretty(v,3))];
});
const both=rates.filter(x=>x.season==='2025'&&x.role==='F'&&x.hand!=='U'&&rates.some(y=>y.id===x.id&&y.season==='2026')).length;
function lineSection(){
    const raw=csv('lines/observations.csv').filter(p=>p.line&&p.url.includes('hawk.ru/match-center/'));
    const matches=new Set(raw.map(p=>p.url));
    const key=p=>[p.url,p.club].join('|');
    const records=Object.values(Object.groupBy(raw,p=>[key(p),p.line].join('|')));
    const five=records.filter(line=>line.length===5&&line.every(p=>players[p.player_id]&&pos[p.player_id].shoots)&&line.map(p=>type(players[p.player_id])).sort().join('')==='DDFFF');
    for (const line of five)assert.equal(new Set(line.map(p=>p.player_id)).size,5);
    const used=Object.values(Object.groupBy(five,g=>key(g[0]))).filter(lines=>lines.length>=2);
    const choose=(n,k)=>k===2?n*(n-1)/2:n*(n-1)*(n-2)/6;
    const tuple=(g,role)=>g.filter(p=>type(players[p.player_id])===role);
    const handcode=list=>list.map(x=>pos[x.player_id].shoots).sort().join('');
    const mix=list=>new Set(list.map(x=>pos[x.player_id].shoots)).size>1;
    const freq=[],compare=[];
    for (const role of ['D','F']){
        const k=role==='D'?2:3;
        const entries=five.map(g=>tuple(g,role));
        for(const code of (k===2?['LL','LR','RR']:['LLL','LLR','LRR','RRR'])){
            const subset=entries.filter(list=>handcode(list)===code);
            const uniq=new Set(subset.map(list=>list.map(p=>p.player_id).sort().join('|')));
            freq.push([role,code,subset.length,uniq.size,pretty(100*subset.length/entries.length,1)]);
        }
        let expected=0,actual=0,total=0;
        for(const side of used){
            const units=side.map(g=>tuple(g,role));
            const pool=units.flat();
            const countL=pool.filter(x=>pos[x.player_id].shoots==='L').length;
            const countR=pool.length-countL;
            assert.equal(new Set(pool.map(x=>x.player_id)).size,pool.length);
            const pMixed=1-(choose(countL,k)+choose(countR,k))/choose(pool.length,k);
            assert.ok(pMixed>=0&&pMixed<=1);
            actual+=units.filter(mix).length;
            total+=units.length;
            expected+=units.length*pMixed;
        }
        compare.push([role,total,actual,pretty(expected,1),pretty(100*actual/total,1),pretty(100*expected/total,1)]);
    }
    return [
        '## Хваты в заявленных сочетаниях КХЛ',
        'В [выборке заявок](lines/observations.csv) за 2026/27 рассмотрено '+matches.size+' матчей и '+records.length+' комбинаций «матч, клуб, номер звена» с найденными игроками. В расчёт вошли '+five.length+' полных пятёрок с двумя защитниками и тремя нападающими по широкому амплуа игры, у всех пяти есть ID группы KHL и известен хват. Отбрасываются неполные записи и нестандартный состав пятёрки. Буквы упорядочены только для подсчёта. LR означает два разных хвата, расположение по флангам неизвестно. Один и тот же состав мог встречаться несколько раз.',
        table(['Группа','Сочетание','В заявках','Уникальных наборов ID','Доля заявок, %'],freq),
        'Для '+used.length+' комбинаций «матч, клуб» удалось увидеть не менее двух полных пятёрок. В этом подмножестве сравним число сочетаний с обоими хватами со случайной перестановкой тех же нападающих между тройками и тех же защитников между парами в рамках одного клуба и матча. При L левых и R правых хватах вероятность сочетания обоих типов для k мест равна 1 − [C(L,k)+C(R,k)] / C(L+R,k), где C — число сочетаний. Ожидаемые числа суммируются по доступным местам для звеньев.',
        table(['Группа','Все сочетания','Оба хвата','Ожидаемо при перестановке','Наблюдается, %','Ожидается, %'],compare),
        'Разница характеризует подбор в этой выборке. Она не доказывает преимущество сочетания и не отделяет тренерский выбор от распределения мастерства по звеньям. Порядок в заявке не показывает минут совместной игры. Для оценки результативности потребуются реальные смены и события с обеими пятёрками.',
    ];
}
const checkSigns=(group,metric,test)=>{
    const subset=deltas.filter(r=>r.group===group&&r.metric===metric);
    return subset.length===2&&subset.every(r=>r.status==='descriptive'&&test(r));
};
const higher=r=>r.delta_R_minus_L>0;
const crosses=r=>r.p025<=0&&r.p975>=0;
const results=[
    checkSigns('F','shots60',higher)?'В обоих срезах нападающие с правым хватом чаще бросали за 60 минут.':'Разница в частоте бросков приведена отдельно по сезонам.',
    checkSigns('F','shot_pct',crosses)?'Для разницы в доле реализованных бросков оба интервала включают ноль.':'Разброс по реализации бросков показан в таблице интервалов.',
    'В большинстве особенно важно отделить результат от частоты назначения на роль. Нельзя использовать разницу групп как бонус к точности или к рейтингу. Число нападающих с известным хватом, попавших в оба среза, составляет '+both+'. Два среза статистически зависимы.'
];
const report=[
    '# КХЛ • ретроспективная проверка хвата',
    'Расчёт на '+as_of+' по HockeyOffice 0.41.3. Сезоны рассматриваются отдельно. 2026/27* охватывает только доступную часть сезона. В таблицах ниже 2026/27 без звёздочки обозначает тот же неполный срез. Расчёт привязывает обе выборки к профилям декабря 2026 года. Он не имитирует доступность сведений на старте 1 августа и не является проверкой прогноза.',
    '**Главный результат.** '+results.join(' '),
    table(['Сезон','Δ голов/60','За счёт частоты бросков','За счёт реализации','Δ голов в большинстве/60 общего времени','Δ остальных голов/60 общего времени'],decomposition),
    'Везде Δ = R минус L. Здесь два независимых способа разложить одну разность. Первый опирается на равенство голов за час произведению бросков за час и доли реализации. Вклад частоты равен разности частот, умноженной на среднее двух долей реализации. Вклад реализации рассчитан симметрично. Второй способ делит разницу на голы в большинстве и все прочие. Каждая пара слагаемых отдельно даёт Δ голов с точностью до округления. Данных о времени именно в большинстве нет. Это арифметическое разложение, оно не определяет причину различий.',
    '## Кто вошёл',
    table(['Сезон','Строк исходно','ID КХЛ','Полевые','Известен хват','Вратари','Известна ловушка','Сводно за клубы'],counts),
    'Из PlayerRates.csv взяты сезонные строки, совпадающие по ID с игроками группы KHL из legacy.csv. Один ID учитывается в сезоне один раз. Вне этой группы остались '+(omitted.length?omitted.join(', '):'0 записей')+'. Их спортивная статистика остаётся в игре. Выборка ограничена исходным составом карьеры, поэтому не представляет всех участников регулярки. У игроков, выступавших за несколько команд, бывают сводные строки «Все команды». Проверены уникальность ID игры и ID поставщика внутри сезона, наличие времени, границы числа побед, голов и сейвов. Источник позиций и рук — position-fit.csv по ключу ID, '+season+', '+as_of+'. Дата относится к оценке профиля. Используется непосредственно значение выгрузки со всеми оговорками её таблицы источников.',
    '## Полевые игроки',
    'F — нападающие, D — защитники. F100 — подгруппа нападающих, у которых не меньше 100 вбрасываний в данном сезоне. Порог выбран для проверки чувствительности к редким участникам на точке. Это условие по числу попыток, без присвоения амплуа. Для расчёта частот суммируются события и время всех игроков группы, затем число событий делится на суммарное время в часах. Средний процент — отношение сумм. Время дано в минутах с округлением, расчёт использует исходные секунды.',
    table(['Сезон','Группа','Хват','Игроки','Минуты','Г/60','П/60','Броски/60','Г/броски, %','Вбр.','Выигрыш, %'],summary),
    '## Устойчивость разницы между группами',
    'Δ — показатель R минус L. Проценты сравниваются в процентных пунктах. Диапазон отражает разброс при 3 000 повторных выборках с возвращением целых сезонных строк игроков внутри каждой группы. Показаны квантили 2,5 и 97,5%. Начальное значение генератора — '+seed+'. Интервал описывает чувствительность к составу выборки. Он не учитывает зависимость внутри матчей, отбор тренером, ошибки идентификации и множество сравнений. Разницы не публикуются, если хотя бы с одной стороны менее десяти игроков с положительным знаменателем метрики. Это проектное ограничение отчёта, а не критерий достоверности.',
    table(['Сезон','Группа','Метрика','Δ','Интервал','Клубы','Δ внутри клубов'],mini),
    (checkSigns('F100','draw_pct',higher)?'У нападающих с сотней и более вбрасываний доля побед у группы R выше в обоих срезах. ':'')+'Из этой статистики неизвестно, против каких центров и на каких точках выходили игроки. Хват R не тождественен выгодной стороне вбрасывания. '+(checkSigns('D','shots60',crosses)&&checkSigns('D','blocks60',crosses)?'Для защитников разброс по броскам и блокам допускает отсутствие разницы. ':'')+'Партнёра по паре из этих агрегатов установить нельзя.',
    'Проверка внутри клубов исключает сводные строки. Для каждого клуба с положительным знаменателем обеих групп берётся разность R и L. Клубы усредняются с весом a×b/(a+b), где a и b — суммарные знаменатели показателя в группах. Такой вес мал, когда на одной стороне почти нет наблюдений. Поправка меняет и состав выборки, и веса. Она не позволяет изолировать эффект хвата от игрового времени в большинстве, возраста, качества партнёров, системы и силы соперника.',
    '## Возможность сравнить фланги и ловушки',
    table(['Сезон','ЛН L','ЛН R','ЛН ?','ПН L','ПН R','ПН ?','ВР L','ВР R','ВР ?'],wing),
    'ЛН и ПН — группы LW3 и RW3. Включены только нападающие с оценкой 3 ровно на одном из двух краёв без одновременной оценки 3 в центре. Отметка в базе описывает оценку амплуа на декабрь. В данных нет распределения минут по фактическим флангам. Для вратарей указана сторона ловушки. Сопоставлять частоты редкой группы по нескольким людям с общей группой для баланса движка нельзя.',
    ...lineSection(),
    '## Как воспроизвести и прочитать файлы',
    'Запустить node hand-study.mjs в каталоге исследования на согласованном срезе. Нужны io.mjs, legacy.csv, lines/observations.csv, position-fit.csv и входные игровые таблицы версии 0.41.3. Если общая выгрузка ещё не создана, читается checkpoints/KHL/position-fit.csv. Путь к исходной игре задаётся G3_BASE. В [hand-groups.csv](hand-groups.csv) сохранены суммарные знаменатели и числители, включая U для неизвестной стороны. Группы F100, LW3 и RW3 пересекаются с F. Складывать их с F нельзя. В [hand-deltas.csv](hand-deltas.csv) приведены разности, численность групп и число игроков с ненулевым знаменателем. Пустая ячейка означает неприменимость, отсутствие базы или недостаток наблюдений. Для нулевой группы число событий равно нулю, частоты пусты.',
    'goals60, assists60, points60, shots60, blocks60, hits60 — голы, передачи, очки, броски, блоки и силовые приёмы за 60 минут общего времени. shot_pct — голы как доля бросков. pp_share_pct — доля голов в большинстве среди всех голов, без сведений о минутах в большинстве она не измеряет эффективность спецбригады. draw_pct — доля выигранных вбрасываний без разделения точек. save_pct — доля отражённых бросков. В поле shots у вратаря записаны броски по его воротам. Внутренние коды единиц pp и per_60 обозначают процентные пункты разницы и события за 60 минут.',
    'Первоисточник статистики согласно документации проекта — «Спорт-Экспресс» за [2025/26](https://www.sport-express.ru/hockey/L/khl/2025-2026/statistic/players/?stage=main) и [2026/27](https://www.sport-express.ru/hockey/L/khl/2026-2027/statistic/players/). Рассчитаны именно сохранённые в игре строки. Обновление онлайн-таблицы не меняет этот расчёт. Методика проверки отдельных эпизодов изложена в [обзоре](handedness.md).',
];
txt('hand-khl.md',report.join('\n\n')+'\n');
console.log('KHL hand study',counts,groups.length,deltas.length);
