// Author only a private analytical workbook. Run from any directory with the managed Node runtime.
import path from 'node:path'
import fs from 'node:fs/promises'
import os from 'node:os'
import {createRequire} from 'node:module'
import {fileURLToPath} from 'node:url'
import {execFileSync} from 'node:child_process'
import assert from 'node:assert/strict'

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
const temp = path.join(root, 'local', 'book')
const runtime = process.env.HO_BOOK_RUNTIME || path.join(os.homedir(), '.cache/codex-runtimes/codex-primary-runtime/dependencies')
const dep = createRequire(path.join(runtime, 'node', 'package.json'))
const {Workbook, SpreadsheetFile} = dep('@oai/artifact-tool')
const JSZip = dep('jszip')
const sharp = dep('sharp')
const python = process.env.HO_BOOK_PYTHON || path.join(runtime, 'python', 'python.exe')
execFileSync(python, ['-B', path.join(root, 'book/input.py')], {stdio:'inherit', cwd:root})
const data = JSON.parse(await fs.readFile(path.join(temp,'input.json'), 'utf-8'))
for (const x of data.sources) {
    const day = new Date(x.extracted+'T00:00:00Z')
    assert(day.toISOString().startsWith(x.extracted))
    x.extracted=day.valueOf()/86400000+25569
}
const wb = Workbook.create()
const navy = '#193550', blue = '#285680', cornflower = '#EBF2FC', ink = '#213B52', grey = '#506880'
const tone = {up:{fill:'#E3F4EF',font:{color:'#155F56',bold:true}},down:{fill:'#FBEAE3',font:{color:'#903B20',bold:true}}}
const type = (color=ink,bold=false,size=10) => ({name:'Arial',color,bold,size})
const col = n => (n<26 ? '' : col(Math.floor(n/26)-1)) + String.fromCharCode(65+n%26)
const F = '0.00', G = '0.000', S = '0.00000', I = '#,##0', plus = '+0;-0;0', decimal='+0.00;-0.00;0.00'
const clean = v => typeof v==='string' && v.startsWith('=') ? "'"+v : v
const controls = []
const lookup = {}
const overview = wb.worksheets.add('Итог')
overview.tabColor = navy
overview.showGridLines = false

function lines(v, width) {
    if (typeof v !== 'string') return 1
    let count = 0
    for (const paragraph of v.split(/\r?\n/)) {
        let used = 0
        count++
        for (const word of paragraph.split(/\s+/)) {
            let px = 0
            for (const c of word) px += /[il1.,:'!|тг]/.test(c) ? 4.8 : /[ШЩЖФЮЫМWшщюмф]/.test(c) ? 11.6 : /[А-ЯA-Z]/.test(c) ? 9.7 : 7.8
            if (used && used+px+4>width) {count++;used=0}
            while (px>width) {count++;px-=width}
            used += px+4
        }
    }
    return count
}
function textRow(sheet,row,last,text,title=false) {
    const range = sheet.getRange('A'+row+':'+last+row)
    range.format = {font:type(title?navy:grey,title,title?15:10),rowHeightPx:title?36:30,verticalAlignment:'center',horizontalAlignment:'left',wrapText:false}
    sheet.getRange('A'+row).values = [[text]]
    if (title) range.format.borders={bottom:{style:'thin',color:'#83A2C0'}}
}
function header(range,h=43) {
    range.format={fill:blue,font:type('#FFFFFF',true),rowHeightPx:h,verticalAlignment:'center',
        horizontalAlignment:'center',wrapText:true,borders:{insideVertical:{style:'thin',color:'#FFFFFF'}}}
}
function table(key, name, title, note, spec, split=1) {
    const rows=data[key]
    if (!rows.length) return
    const keys = spec.map(x=>x[0]), labels=spec.map(x=>x[1]), n=keys.length, last=col(n-1), end=rows.length+4
    assert(new Set(labels.map(x=>x.toLowerCase())).size===n, 'Duplicate column in '+name)
    const coords = 'A4:'+last+end
    const sheet=wb.worksheets.add(name)
    sheet.showGridLines=false
    if (controls.length<2) sheet.tabColor=blue
    const get=a=>sheet.getRange(a)
    const widths=spec.map(([k,label,w],i)=>{
        assert(Object.hasOwn(rows[0], k), name+': unknown field '+k)
        const width=Math.max(w||108,Math.min(260, Math.max(...label.split(' ').map(t=>t.length))*9+30))
        get(col(i)+'4').format.columnWidthPx=width
        return width
    })
    get('A1').format.rowHeightPx=9
    textRow(sheet,2,last,title,true)
    textRow(sheet,3,last,note)
    get('A4:'+last+'4').values=[labels]
    const body=get('A5:'+last+end)
    for (let i=0;i<rows.length;i+=400) {
        const batch=rows.slice(i,i+400).map(x=>keys.map(k=>clean(x[k])))
        sheet.getRangeByIndexes(i+4,0,batch.length,n).values=batch
    }
    const t=sheet.tables.add(coords,true,'Skills61_'+key)
    t.style='TableStyleLight9'
    t.showFilterButton=true
    const hh=Math.max(2,...labels.map((v,j)=>lines(v,widths[j]-33)))*18+10
    header(get('A4:'+last+'4'),hh)
    const heights=rows.map(x=>Math.max(26,...keys.map((k,j)=>lines(x[k],widths[j]-16)*18+8)))
    const freq=new Map()
    heights.forEach(h=>freq.set(h,(freq.get(h)||0)+1))
    const standard=[...freq].sort((a,b)=>b[1]-a[1])[0][0]
    body.format={font:type(),verticalAlignment:'center',wrapText:true,rowHeightPx:standard}
    if (rows.length<100) body.format.borders={insideHorizontal:{style:'thin',color:'#D2DFE9'}}
    for (let i=0;i<rows.length;) {
        const h=heights[i]
        assert(h<530,name+' row height '+(i+5))
        let j=i+1
        while (j<rows.length && heights[j]===h) j++
        if (h!==standard) get('A'+(i+5)+':A'+(j+4)).format.rowHeightPx=h
        i=j
    }
    const fields={}
    spec.forEach(([k,label,w,format,mark],j)=>{
        const id=col(j), region=get(id+'5:'+id+end)
        fields[k]="'"+name+"'!$"+id+'$5:$'+id+'$'+end
        const values=rows.map(x=>x[k]).filter(v=>v!=null)
        const numeric=values.length && values.every(v=>typeof v==='number')
        if (format && values.length) assert(numeric, name+' '+k+' expected a number')
        if (numeric) {
            const fmt=format || (values.every(Number.isInteger)?I:F)
            region.setNumberFormat(k==='extracted'?fmt:fmt.split(';').map(m=>m+'_0').join(';'))
        }
        region.format.horizontalAlignment=numeric?'right':'left'
        if (!j || mark==='result') region.format.font=type(navy,true)
        if (mark==='delta') {
            for (const [operator,theme] of [['greaterThan',tone.up],['lessThan',tone.down]])
                region.conditionalFormats.add('cellIs',{operator,formula:0,format:theme})
        }
        if (mark==='warn') region.conditionalFormats.add('containsText',{text:'Да',format:tone.down})
        if (mark==='link') region.format.font=type('#1E67A2')
    })
    lookup[key]=fields
    sheet.freezePanes.freezeRows(4)
    if (split) sheet.freezePanes.freezeColumns(split)
    let w=0,j=0,y=120+hh,i=0
    while (j<n && w<1080 && w+widths[j]<1530) w+=widths[j++]
    while(i<heights.length && y<265) y+=heights[i++]
    controls.push({name,coords,split,range:'A1:'+col(Math.max(0,j-1))+(4+Math.max(i,1))})
    console.log(name, coords)
}

const player=['name','Игрок',204], league=['league','Лига',84], pos=['position','Амплуа',99], rid=['rating_id','ID рейтинга',154]
const stage=['stage','Расчёт',153], year=['season','Сезон',106]
const group=[player,league,pos], method=['method','Что изменили',143]
const src=['source','Источник',190]
const fill=(k,label,width,format=null)=>[k,label,width,format,'result']
const delta=(k,label,width,f=decimal)=>[k,label,width,f,'delta']
const axes=(k,l,w=112,format=null,prefix=false)=>['base','fixed','full'].map((a,j)=>[prefix?a+'_'+k:k+'_'+a,l+' '+['v6','со старыми нормами','v6.1'][j],w,format,j===2?'result':null])
const has=(k,columns)=>Object.hasOwn(data.players[0],k)?columns:[]

table('players','Игроки','Изменения в карточках игроков',
    'Фильтр «80+» выбирает изменившиеся карточки. «Числитель» означает замену личных блоков хотя бы за один сезон.',
    [...group,['changed','Есть изменения',122],['high','80+',78], ...axes('block','Блоки',106),delta('delta_block','Изм. блока',94,plus),
     ['overall_base','Рейтинг v6',103],fill('overall_full','Рейтинг v6.1',107),['overall_changed','Рейтинг изменён',113],
     ['exact_base','Сила v6',98,F],fill('exact_full','Сила v6.1',100,F),delta('delta_exact','Изм. силы',103),
     ['role_label','Роль v6',160],...axes('score','Оценка роли',123,F),
     ['score_changed','Оценка роли изменилась',135],['tactic_base','Тактика v6',162],['tactic_full','Тактика v6.1',166],
     ['tactic_changed','Смена тактики',113],...has('sport_base',[['sport_base','Лучшая роль v6',165],['sport_full','Лучшая роль v6.1',165]]),
     ['sport_changed','Смена лучшей роли',123],['changed_roles','Изменённых оценок ролей',139],['room_changed','Запас изменён',115],['market_changed','Рынок изменён',115],
     ['canpay_changed','Доступность шага изменилась',151],['specialist_changed','Смена специализации',159],
     ['block_changed','Блоки изменены',115],['exact_changed','Сила изменена',115],method,['skills','Навыки',218],
     ['risk','В группе 536',113],['khl8','Восьмёрка КХЛ',120],['club','Клуб на старте',171],rid,['game_id','ID в игре',154]],1)

data.growth=data.players
table('growth','Запас и рынок','Запас роста и рыночная оценка',
    'Рынок показан в млн ₽ за год. Потолок учитывает прежнюю поправку один раз. Шаг зависит от возраста и оставшихся баллов.',
    [...group,['room_status','Изменение запаса',156],['room_base','Запас v6',100,G], fill('room_full','Запас v6.1',108,G),
     delta('delta_room','Изм. запаса',116,'+0.000;-0.000;0.000'),['new_conflict','Новое превышение',136,null,'warn'],
     ['adjusted','Потолок с поправкой',126,G],['exact_base','Сила v6',96,F],['exact_full','Сила v6.1',100,F],
     ['cap','Базовый потолок',124,G],['age','Возраст, лет',109],['peak','Пик, лет',100],
     ['expected3','Прогноз за 3 года',116,'0.0000'],['minstep_full','Мин. шаг v6.1',118,G],
     ...has('eligible_step_full',[['eligible_step_full','Шаг по возрасту v6.1',125,G]]),
     ['canpay_base','Доступен шаг v6',116],['canpay_full','Доступен шаг v6.1',118],
     ...axes('market','Рынок',135,F),delta('delta_market','Изм. рынка',126),['market_changed','Рынок изменён',111],rid])

table('roles','Роли','Пригодность к игровым ролям',
    'Одна строка соответствует одной оценке игрока. Смена лучшей тактики и изменение балла выбранной роли учитываются отдельно.',
    [...group,['label','Роль',186],['kind','Тип оценки',145],['base','v6',102,F],['fixed','Старые нормы',115,F],
     fill('full','v6.1',90,F),delta('delta','Изм. оценки',117),['role','Код роли',152],rid])

table('trace','Расчёт','От числа блоков до целого балла',
    'Промежуточный расчёт сохраняет нормы v6. В v6.1 заново рассчитаны нормы по сезонам и амплуа. Указаны оба этапа.',
    [player,method,['full_stage','Эффект в v6.1',290],...axes('block','Блоки',108,null,true),
     ['changes21','Разница за 2021/22',114,plus],['changes22','Разница за 2022/23',114,plus],
     ['fixed_stage','Эффект со старыми нормами',290],...axes('signal','Сигнал',124,S,true),
     ...axes('raw','Балл до ограничений',141,S,true),...axes('cap','После ограничений',134,S,true),
     ...axes('step','Поправка',118,S,true),...axes('raw6','До округления',126,S,true),
     ...axes('positioning','Выбор позиции',130,null,true),...axes('stick_check','Отбор',121,null,true),
     ...axes('overall','Рейтинг',120,null,true),league,pos,rid,['source_id','ID источника',160]])

table('pair','Пары','Сходство профилей навыков',
    'Внутри одной лиги и амплуа разница сил не превышает двух баллов. Из профилей вычтен средний уровень. Столбцы с порогами пересекаются.',
    [['selection','Состав пар',172],stage,league,pos,['pairs','Всего пар',110],fill('lt2','Ближе 2',99),fill('lt25','Ближе 2,5',108),
     ['duplicates','Дубли',94],['added','Новых пар',106],['removed','Выбывших пар',119],['in2','Вошли под 2',114],
     ['out2','Вышли за 2',106],['in25','Вошли под 2,5',116],['out25','Вышли за 2,5',116]],2)

table('spread','Разброс','Распределение навыка блокирования',
    'Каждая группа показана для исходного расчёта, изменения числителя и полного пересчёта. Процентили отражают баллы навыка.',
    [stage,league,pos,['n','Игроков',110],['mean','Среднее',105,F],['sd','Станд. отклонение',132,F],
     ['min','Минимум',105],['p05','5-й процентиль',136,F],['p50','Медиана',115,F],['p95','95-й процентиль',143,F],
     ['max','Максимум',115],['low','Нижняя группа',125],['high','Верхняя группа',125],
     ['specialists','Специалисты',136],['block_specialists','Специалисты по блокам',150],['block_enter','Стали специалистами по блокам',158],
     ['block_exit','Перестали быть специалистами по блокам',174],['tail_moved','Сменили группу',129],['cap99','Достигли 99',121],
     ['distinct','Различных баллов',137]],2)

table('norms','Нормы','Нормы личных блоков за 60 минут',
    'Отбор от 69,6 минуты. Учитываются игроки вне клубной базы. Для расчёта отклонения крайние значения ограничены 3-м и 97-м процентилями.',
    [year,pos,['total','Наблюдений',132],['eligible','В норме',116],['external','Из них вне базы',128],['corrected','Исправлено в норме',143],
     ['mu_old','Медиана v6',119,S],fill('mu_new','Медиана v6.1',122,S),['sd_old','Отклонение v6',124,S],
     fill('sd_new','Отклонение v6.1',126,S)],0)

table('corrections','Сезоны','Проверка личных блоков в регулярных чемпионатах НХЛ',
    'MoneyPuck.com использован для некоммерческой сверки. Пустое поле означает отсутствие данных. «Замена» указывает на решение для кандидата.',
    [player,year,['in_risk','В выборке 909',112],['applied','Замена',105],['old_blocks','Блоки PS-A05',115],
     fill('new_blocks','Блоки в расчёте',122),['box_blocks','Протоколы',125],['event_blocks','События',110],
     ['mp_blocks','MoneyPuck.com',150],['mp_difference','Расхождение с MoneyPuck.com',166],['nhl_blocks','Сводка НХЛ',119],['decision','Решение',233],['reason','Обоснование',470],
     ['checked_games','Проверено игр',118],['gp_ice','Игры PS-A05',108],['gp_box','Игры в протоколах',135],
     ['gp_mp','Игры MoneyPuck.com',155],['clubs','Клубы сезона',155],['team_change','Переход в сезоне',128],
     ['sec_ice','PS-A05, с',113],['sec_sample','В формуле, с',120],['sec_box','В протоколах, с',125],
     ['sec_mp','MoneyPuck.com, с',166],['gp_zero','Заявки без смен',128],['home_blocks','Дома',97],['away_blocks','В гостях',105],
     ['missed_blocks','Блоки пропущенных матчей',148],['residual','Остаток',118],['attempts_blocked','Свои попытки заблокированы',158],['onice_blocks','Блоки команды на льду',146],
     ['scope','Выборка',149],['eligible','Входит в норму',126],['eff','Вес в минутах',135,S],['base_z','Оценка z v6',119,S],
     ['fixed_z','Оценка z со старыми нормами',136,S],['full_z','Оценка z v6.1',119,S],['source','Источники',235],
     ['rating_id','Ключ НХЛ',156],['model_id','ID рейтинга',156]],2)

table('sources','Источники','Источники и условия использования',
    'Сводки и события могут описывать одни и те же матчи. Перед включением в игру нужно отдельно проверить условия распространения.',
    [src,['use','Применение',270],['rights','Условия использования',390],['unit','Единица',220],['extracted','Дата получения',145,'yyyy-mm-dd'],
     ['version','Версия',310],['url','Адрес',500,null,'link']])

const R=a=>overview.getRange(a)
const P=lookup.players, C=lookup.corrections, GROW=lookup.growth
const widths=[208,95,105,105,110,110,110,102,110,110,161]
R('A1:K30').format={font:type(),verticalAlignment:'center',rowHeightPx:26,wrapText:false}
widths.forEach((v,j)=>{R(col(j)+'1').format.columnWidthPx=v})
R('A1').format.rowHeightPx=9
textRow(overview,2,'K','PlayerSkills v6.1. Личные блоки и сила игроков',true)
textRow(overview,3,'K','Кандидат для сравнения с RC7 на 1 августа 2026 года. Игра и потенциал сохранены. Сверка с MoneyPuck.com для некоммерческого исследования.')
const count=(field,condition='Да')=>field+',"'+condition+'"'
const risk=count(C.in_risk)
const totals=[['Расхождений в выборке','=COUNTIFS('+risk+')'],['Исправлено','=COUNTIFS('+risk+','+count(C.applied)+')'],
              ['Сохранено','=B4-D4'],['Открыт запас','=COUNTIFS('+count(GROW.room_status,'Открылся')+')'],
              ['Обнулён запас','=COUNTIFS('+count(GROW.room_status,'Обнулился')+')']]
totals.forEach(([label,form],i)=>{
    R(col(i*2)+'4').values=[[label]]
    const cell=R(col(i*2+1)+'4')
    cell.formulas=[[form]]
    cell.format={font:type(navy,true,13),horizontalAlignment:'center'}
})
R('A4:J4').format.fill=cornflower
R('A4:J4').format.rowHeightPx=34
R('A4:J4').format.wrapText=true
textRow(overview,5,'K','Все замены основаны на протоколах НХЛ. У 906 из 909 записей итог совпал с MoneyPuck.com. Три исключения показаны в начале листа «Сезоны».')
textRow(overview,6,'K','Сколько игроков изменилось по сравнению с v6',true)
R('A7:K7').values=[['Группа','Навыки','Блоки','Оценка роли v6','Лучшая роль','Ведущая тактика','Точная сила','Целый рейтинг','Запас роста','Оценка рынка','Доступность первого шага']]
header(R('A7:K7'))
const metric=['changed','block_changed','score_changed','sport_changed','tactic_changed','exact_changed','overall_changed','room_changed','market_changed','canpay_changed']
const expected=['changed','block','score','sport','tactic','exact','overall','room','market','canpay']
const filter=[
    ['Все игроки',null,null,'ALL'],['Изменили числитель','method','Числитель','DIRECT'],['Только новые нормы','method','Нормы','INDIRECT'],
    ['Исходные 536 игроков','risk','Да','RISK'],['Игроки 80+','high','Да',null],['Восемь игроков КХЛ','khl8','Да','KHL8']
]
const expectedResults=new Map()
filter.forEach(([group,key,value,groupId],i)=>{
    const row=i+8
    R('A'+row).values=[[group]]
    R('B'+row+':K'+row).formulas=[metric.map(k=>'=COUNTIFS('+count(P[k])+(key?','+count(P[key],value):'')+')')]
    const control=data.summary.find(x=>x.stage==='full' && x.group===groupId)
    metric.forEach((k,j)=>{
        const tally=data.players.filter(x=>(!key || x[key]===value) && x[k]==='Да').length
        if(groupId) assert.equal(tally,control[expected[j]],'Mismatch with independent impact control '+groupId+' '+expected[j])
        expectedResults.set(col(j+1)+row,tally)
    })
})
for (const n of [8,10,12,17,21,23,25,27]) R('A'+n+':K'+n).format.fill=n===8?cornflower:'#F1F6FA'
R('A8:K8').format.font=type(navy,true,11)
R('B8:K13').format.horizontalAlignment='center'
textRow(overview,14,'K','Группы пересекаются. В строке «80+» учтены игроки с рейтингом от 80 в любой из двух версий. Новая оценка роли не всегда меняет лучшую роль.')
textRow(overview,15,'K','Два примера из регулярного чемпионата 2022/23',true)
for (const row of [16,20]) {
    const labels=['Игрок',...(row===16?['Блоки PS-A05','Блоки НХЛ']:['Рейтинг v6','Рейтинг v6.1']),
        'Навык v6','Навык при старых нормах','Навык v6.1','Сила v6','Сила v6.1','Запас v6','Запас v6.1','ID рейтинга']
    R('A'+row+':K'+row).values=[labels]
    header(R('A'+row+':K'+row),58)
}
textRow(overview,19,'K','Восемь игроков КХЛ из исходной группы',true)
data.cases.forEach((id,j)=>{
    const row=j<2?17+j:19+j
    const key='$K'+row
    R('K'+row).values=[[id]]
    const source=data.players.find(x=>x.rating_id===id)
    const sourceSeason=data.corrections.find(x=>x.model_id===id && x.season==='2022/23')
    const pick=k=>{
        const fields=k.startsWith('room_')?GROW:P
        assert(fields[k], k)
        return '=INDEX('+fields[k]+',MATCH('+key+','+fields.rating_id+',0))'
    }
    const blk=k=>'=SUMIFS('+C[k]+','+C.model_id+','+key+','+C.season+',"2022/23")'
    const tail=['block_base','block_fixed','block_full','exact_base','exact_full','room_base','room_full']
    const fields=j<2?['old_blocks','box_blocks']:['overall_base','overall_full']
    R('A'+row+':J'+row).formulas=[[pick('name'),...fields.map(j<2?blk:pick),...tail.map(pick)]]
    const actual=[source.name,...fields.map(k=>(j<2?sourceSeason:source)[k]),...tail.map(k=>source[k])]
    actual.forEach((v,k)=>expectedResults.set(col(k)+row,v))
    R('G'+row+':H'+row).setNumberFormat(F)
    R('I'+row+':J'+row).setNumberFormat(G)
    R('F'+row).format.font=type(navy,true)
    R('K'+row).format.font=type(grey)
    R('B'+row+':J'+row).format.horizontalAlignment='center'
})
textRow(overview,29,'K','Точная сила показана до округления карточки. В примерах учтены оба сезона и все зависимые навыки. Сроки и суммы действующих контрактов неизменны.')
for(const a of ['B4','D4','F4','H4','J4']) {
    const all=data.summary.find(x=>x.stage==='full'&&x.group==='ALL')
    const riskRows=data.corrections.filter(x=>x.in_risk==='Да')
    const replaced=riskRows.filter(x=>x.applied==='Да').length
    assert.equal(riskRows.filter(x=>x.new_blocks===x.mp_blocks).length,906)
    expectedResults.set(a,({B4:riskRows.length,D4:replaced,F4:riskRows.length-replaced,H4:all.opened,J4:all.closed})[a])
}
wb.recalculate()
for (const [addr,v] of expectedResults) assert.equal(R(addr).values[0][0],v,'Итог!'+addr+' expected '+v+' observed '+R(addr).values[0][0])
const sample=await wb.inspect({kind:'table',sheetId:'Итог',range:'A4:K18',include:'values,formulas',tableMaxRows:15,tableMaxCols:11,maxChars:2600})
assert(sample.ndjson)
await fs.writeFile(path.join(temp,'overview.ndjson'),sample.ndjson)
const errors=await wb.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',
    options:{useRegex:true,maxResults:10},maxChars:1200})
assert(!/#REF!|#DIV\/0!|#VALUE!|#NAME\?|#N\/A|#NUM!|#NULL!|#SPILL!|#CALC!/.test(errors.ndjson),errors.ndjson)
const pages=[{name:'Итог',range:'A1:K29'},...controls]
for (const [i,page] of pages.entries()) {
    const img=await wb.render({sheetName:page.name,range:page.range,scale:1,format:'png'})
    const preview=Buffer.from(await img.arrayBuffer())
    await fs.writeFile(path.join(temp,'view'+i+'.png'),preview)
    if (i===0) continue
    page.preview=preview
    const meta=await sharp(preview).metadata()
    page.width=meta.width
    page.height=meta.height
}
const w=Math.max(...controls.map(x=>x.width))+10, bottoms=[0,0]
const tiles=controls.map(({preview:input,height})=>{
    const col=bottoms[0]<=bottoms[1]?0:1, top=bottoms[col]
    bottoms[col]+=height+10
    return {input,left:col*w,top}
})
await sharp({create:{width:w*2,height:Math.max(...bottoms),channels:3,background:'#D8E6EF'}})
    .composite(tiles).png().toFile(path.join(temp,'contact.png'))
const dest=path.join(root,'outputs','HockeyOffice-PlayerSkills-v61.xlsx')
const draft=path.join(temp,'proof.xlsx')
await fs.mkdir(path.dirname(dest),{recursive:true})
const file=await SpreadsheetFile.exportXlsx(wb)
await file.save(draft)
const zip=await JSZip.loadAsync(await fs.readFile(draft))
for(const [i,page] of pages.entries()) {
    const sheet=await zip.file('xl/worksheets/sheet'+(i+1)+'.xml').async('string')
    assert(!sheet.includes(' t="e"'),page.name+' exported error')
    if(!i) {
        assert((sheet.match(/<[^<>]*:?f>/g)||[]).length>=expectedResults.size,'Missing formulas')
        continue
    }
    const tbl=await zip.file('xl/tables/table'+i+'.xml').async('string')
    assert(tbl.includes('autoFilter ref="'+page.coords+'"'),page.name+' Excel filter')
    assert(sheet.includes('ySplit="4"'),page.name+' frozen rows')
    if(page.split) assert(sheet.includes('xSplit="'+page.split+'"'),page.name+' frozen columns')
}
await fs.rename(draft,dest)
console.log('Verified',controls.length,'filtered tables and',expectedResults.size,'summary formulas')
