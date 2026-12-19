// Local, host-only review workbook. Use the same frozen inputs as the v4 package.
// node --max-old-space-size=8192 book4.mjs
import {readFileSync, mkdirSync, existsSync, symlinkSync, writeFileSync, copyFileSync} from "node:fs"
import {join, dirname} from "node:path"
import {fileURLToPath,pathToFileURL} from "node:url"
import {createRequire} from "node:module"
import assert from "node:assert/strict"

const root=dirname(fileURLToPath(import.meta.url)), local=join(root,"local")
const work=join(local,"book4"), out=join(local,"outputs","g342"), name="HockeyOffice-G342-Ratings.xlsx"
mkdirSync(work,{recursive:true});mkdirSync(out,{recursive:true})
const deps=process.env.G34_NODE_MODULES || join(root,"node_modules")
let resolver=work
try{
  if(!existsSync(join(work,"node_modules")))symlinkSync(deps,join(work,"node_modules"),process.platform==="win32"?"junction":"dir")
}catch(e){
  if(!["EACCES","EPERM"].includes(e.code))throw e
  resolver=dirname(deps)
}
const req=createRequire(join(resolver,"package.json"))
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(req.resolve("@oai/artifact-tool")))
const read=n=>readFileSync(join(local,n),"utf8").replace(/^\uFEFF/,"")
function* records(n){
  for(const s of read(n+".jsonl").trimEnd().split(/\r?\n/))yield JSON.parse(s)
}
// Parse incoming comma-delimited feeds before joining records to the JSONL evidence.
function csv(n){
  const s=read(n+".csv").trimEnd()+"\n",rows=[]
  let field="",row=[],quoted=false,columns
  for(let i=0;i<s.length;++i){
    const c=s[i]
    if(c==='"'){
      if(quoted && s[i+1]==='"'){field+='"';++i}
      else quoted=!quoted
    }else if(!quoted && (c===','||c==='\n')){
      row.push(field);field=""
      if(c==="\n"){
        if(!columns)columns=row
        else{
          assert.equal(columns.length,row.length,n+" row "+rows.length)
          rows.push(Object.fromEntries(columns.map((x,j)=>[x,row[j]])))
        }
        row=[]
      }
    }else if(c!=="\r")field+=c
  }
  assert.ok(!quoted && columns && new Set(columns).size===columns.length)
  return rows
}
const index=rows=>{const m=new Map(rows.map(r=>[r.id,r]));assert.equal(m.size,rows.length);return m}
const profiles=[...records("Profiles")],people=index(profiles), cohorts=index(csv("Cohorts")), control=index(csv("Control"))
const search=index(csv("SearchIndex")), coverage=csv("Coverage")
const rules=[...records("SkillRules")], skill=Object.fromEntries(rules.map(r=>[r.key,r.label]))
const lg={KHL:"КХЛ",VHL:"ВХЛ",NHL:"НХЛ"},position={F:"Нападающий",D:"Защитник",G:"Вратарь",all:"Все"}
const status={candidate_unverified:"Заявка не сверена",contract:"Договор",unsigned_prospect:"Юниор без договора",historical:"Архив",UFA:"НСА",dated_UFA:"НСА по публикации",dated_announcement:"Объявление клуба",RFA:"ОСА",outside_contract:"Внешний договор",inactive:"Неактивен",external:"За пределами лиги",regular:"Основной состав",reserve:"Резерв",bench:"Запас",dated_report:"Публикация"}
const leagues=Object.keys(lg), field=rules.slice(0,28), goalie=rules.slice(28)
const n=x=>{if(x==null||x==="")return null;assert.ok(Number.isFinite(+x),String(x));return +x}
const yes=x=>+x?"Да":"Нет", keys=p=>p.position==="G"?goalie:field
const roster=index(csv("Roster"))
assert.equal(roster.size,profiles.length)
const club=p=>roster.get(p.id).game_club||null, farm=p=>roster.get(p.id).farm_club||null
const bottom=p=>roster.get(p.id).bottom_clubs===""?"Вне состава":yes(roster.get(p.id).bottom_clubs)
const pastClubs=new Map()
for(const x of csv("History")){
  if(x.season!=="2025"||x.stage!=="Регулярка"||!x.team||+x.gp<=0)continue
  const k=x.rating_id+"/"+x.league
  if(!pastClubs.has(k))pastClubs.set(k,new Set())
  pastClubs.get(k).add(x.team)
}
const previous=p=>[...pastClubs.get(p.rating_id+"/"+lg[p.league])||[]].sort().join(", ")||null
const cohort=p=>p.league!=="NHL"?"Реестр":(["regular","bench","reserve"].includes(p.status)?"Состав":p.scope?"Вне состава, НСА":"Прочий реестр")
const trace=new Map(), get=t=>trace.get(t.rating_id)
for(const v of records("SkillTrace")){
  if(!get(v))trace.set(v.rating_id,{})
  assert.ok(!get(v)[v.skill] && v.low<=v.game && v.game<=v.high && v.reliability>=0 && v.reliability<=1)
  assert.equal(v.observed_only,v.grade==="E"?null:v.game)
  get(v)[v.skill]=v
}
assert.equal(people.size,3760);assert.equal(trace.size,3623);assert.equal(goalie.length,20)
profiles.sort((a,b)=>leagues.indexOf(a.league)-leagues.indexOf(b.league)||b.overall100-a.overall100||a.id.localeCompare(b.id))
for(const p of profiles){
  const c=cohorts.get(p.id), t=get(p)
  assert.equal(c.rating_id,p.rating_id);assert.equal(c.position,p.position);assert.equal(c.league,p.league)
  assert.equal(control.get(p.id).rating_id,p.rating_id)
  assert.equal(p.grades,keys(p).map(r=>t[r.key].grade).join(""))
  assert.equal(p.personal,Object.values(t).filter(v=>v.grade!=="E").length)
  assert.equal(p.synthetic,Number(!p.personal))
  assert.equal(p.new_cells,Object.values(t).filter(v=>v.new_input).length)
  p.conf=Object.values(t).reduce((s,v)=>s+v.reliability,0)/keys(p).length
  p.speedType=!t.speed?null:t.speed.grade==="E"?"Реконструкция":t.speed.grade==="C"?"Отзыв":"Измерения"
  for(const r of keys(p))assert.equal(p[r.key],t[r.key].game)
  assert.equal(p.overall100,keys(p).reduce((sum,r)=>sum+p[r.key]*(JSON.parse(r.weights)[p.position]||0),0))
}
// Join only the actual selected metrics. One record may support several skills.
function sourceRows(){
  const url=new Map()
  for(const r of records("Registry"))url.set(r.record_id,r.provider)
  for(const r of records("Sources4"))url.set(r.record_id,r.source)
  const sources=new Map(), used=new Map()
  for(const [id,t] of trace)used.set(id,new Set(Object.values(t).flatMap(v=>v.features.split(",").filter(Boolean))))
  for(const a of records("ActionMetrics")){
    const id=a.rating_id
    if(!used.get(id)?.has(a.metric))continue
    used.get(id).delete(a.metric)
    for(const input of JSON.parse(a.samples)){
      const u=url.get(input.ref)
      assert.ok(u,input.ref)
      const parsed=new URL(u), provider=parsed.hostname==="github.com"?
        parsed.pathname.split("/").slice(1,3).join("/"):parsed.hostname.replace(/^www\./,"")
      if(!sources.has(id))sources.set(id,new Map())
      const d=sources.get(id)
      if(!d.has(provider))d.set(provider,{metrics:new Set(),fresh:new Set(),refs:new Set(),years:new Set(),link:u})
      const b=d.get(provider)
      b.metrics.add(a.metric);b.refs.add(input.ref)
      if(input.new)b.fresh.add(a.metric)
      if(input.year)b.years.add(input.year)
    }
  }
  for(const [id,unused] of used)assert.equal(unused.size,0,id+": "+[...unused])
  const rows=[]
  for(const p of profiles)for(const [provider,b] of sources.get(p.rating_id)||[]){
    const list=s=>[...s].sort().join(", ")||null
    rows.push([lg[p.league],p.name,club(p),position[p.position],p.overall,provider,b.refs.size,list(b.years),list(b.metrics),list(b.fresh),p.id,p.rating_id,b.link,p.conf,previous(p)])
  }
  return rows
}
const sources=sourceRows()
const book=Workbook.create(), views=[], navy="#153557",text="#1E3348",muted="#445B73",blue="#255D85",plum="#524984",green="#216250",paper="#E8EFF6",ice="#EEF6FA"
const font=(color=text,bold=false,size=10)=>({name:"Arial",size,bold,color})
const col=i=>i<=26?String.fromCharCode(i+64):col(Math.floor((i-1)/26))+String.fromCharCode(65+(i-1)%26)
const count="#,##0", pct="0.0%", d2="0.00", delta="+0.00;-0.00;0.00"
function sheet(name,color,preview){
  const s=book.worksheets.add(name)
  s.showGridLines=false;s.tabColor=color;views.push([s,preview])
  return s
}
function title(s,line,n,scope){
  const rr=s.getRange("A2:"+col(n)+"2")
  rr.format={font:font(navy,true,15),borders:{bottom:{style:"thin",color:blue}},verticalAlignment:"center"}
  s.getRange("A1").format.rowHeightPx=9
  rr.format.rowHeightPx=36
  s.getRange("A2").values=[[line]]
  s.getRange("A3").values=[[scope]]
  s.getRange("A3").format.font={...font(muted),italic:true}
  s.getRange("A3").format.rowHeightPx=27
  s.getRange("A4").format.rowHeightPx=7
}
function band(r,color=navy,h=48){
  r.format={fill:color,font:font("#FFFFFF",true),verticalAlignment:"center",horizontalAlignment:"center",wrapText:true,
      borders:{insideVertical:{style:"thin",color:"#FFFFFF"}}}
  r.format.rowHeightPx=h
}
function table(tab,code,heading,info,headers,data,widths,options={}){
  const {color=blue,freeze=2,h=23,wrap=[],formats={},preview="A1:J9"}=options
  assert.equal(headers.length,widths.length,code)
  assert.equal(new Set(headers).size,headers.length)
  assert.ok(data.length&&data.every(r=>r.length===headers.length&&!r.includes(undefined)),code)
  const s=sheet(tab,color,preview), w=headers.length,m=data.length+5
  title(s,heading,w,info)
  const block=s.getRangeByIndexes(4,0,data.length+1,w)
  block.values=[headers,...data]
  const grid=s.tables.add("A5:"+col(w)+m,true,code)
  grid.style="TableStyleLight1";grid.showFilterButton=true
  const body=s.getRangeByIndexes(5,0,data.length,w)
  if(data.length<1000)body.format={font:font(),verticalAlignment:"center"}
  else body.format.verticalAlignment="center"
  s.getRange("A6:A"+m).format.rowHeightPx=h
  band(s.getRangeByIndexes(4,0,1,w),color,53)
  widths.forEach((v,i)=>{s.getCell(4,i).format.columnWidthPx=v})
  for(const k of wrap)s.getRange(k+"6:"+k+m).format.wrapText=true
  for(const [k,v] of Object.entries(formats))s.getRange(k+"6:"+k+m).setNumberFormat(v)
  s.freezePanes.freezeRows(5);s.freezePanes.freezeColumns(freeze)
  for(const index of [0,Math.floor(data.length/2),data.length-1]){
    const got=s.getRangeByIndexes(index+5,0,1,w).values[0]
    for(let i=0;i<w;i++)assert.equal(got[i]??null,data[index][i]??null)
  }
  console.log(new Date().toISOString(),code,data.length+" rows")
  return s
}
const overview=sheet("Обзор",navy,"A1:J24")
const common=p=>[lg[p.league],p.name,club(p),position[p.position],p.overall,bottom(p),p.conf,p.personal,+search.get(p.id).new_inputs]
const headers=["Лига","Игрок","Клуб в игре","Амплуа","Рейтинг","Нижняя треть v3","Надёжность","С данными","С новым источником"]
const widths=[78,240,200,140,99,122,135,118,134]
const player=p=>{const values=common(p);values.splice(3,0,farm(p),p.club,previous(p));return values}
const playerHeaders=["Лига","Игрок","Клуб в игре","Фарм","Клуб в профиле","Клубы 25/26",...headers.slice(3)]
const playerWidths=[78,230,177,157,175,248,...widths.slice(3)]
const idH=["ID профиля","ID игрока"],idW=[155,155]
for(const [g,arr] of [[false,field],[true,goalie]]){
  const pp=profiles.filter(p=>(p.position==="G")===g)
  const data=pp.map(p=>[...player(p),...arr.map(r=>p[r.key]),p.gp25,p.toi25,status[p.status]||p.status,cohort(p),p.id,p.rating_id])
  const h=[...playerHeaders,...arr.map(r=>r.label),"Игры 25/26","Мин за игру","Статус","Охват",...idH]
  const w=[...playerWidths,...arr.map(r=>Math.max(125,Math.max(...r.label.split(" ").map(x=>x.length))*9+28)),106,112,185,182,...idW]
  const s=table(g?"Вратари":"Полевые",g?"Goalies":"Skaters",g?"20 навыков вратарей":"28 навыков полевых игроков",
    "Roster, Profiles и History. В профиле российских лиг указан клуб по публикации, в НХЛ код из реестра. Клубы 25/26 взяты из регулярного сезона.",h,data,w,
    {color:navy,formats:{J:pct,[col(14+arr.length)]:d2},preview:"A1:L9"})
  s.getRange("H6:H"+(5+pp.length)).format.font=font(navy,true)
  s.getRange("I6:I"+(5+pp.length)).format.horizontalAlignment="center"
  s.getRange("M6:"+col(12+arr.length)+(5+pp.length)).conditionalFormats.add("colorScale",{
    colors:["#FFF0D7","#FFFFFF","#B8E3DB"],thresholds:[50,75,95]})
}
const versions=table("Версии","Scales","Изменение общей оценки",
  "Cohorts, Control и Profiles. Контроль использует новую формулу без дополнительных источников. В НХЛ нет сопоставимой базы G4.2.",
  ["Лига","Игрок","Клуб в игре","Амплуа","Нижняя треть v3","G4.2","G3.4.1","v4","Разница с G3.4.1","Контроль","Разница с контролем","Личных v3","Личных v4","С новым источником","Три по 73 в v3","Три по 73 в v4","Охват",...idH],
  profiles.map(p=>{
    const c=cohorts.get(p.id),x=control.get(p.id)
    return [...common(p).slice(0,4),bottom(p),n(c.old)??"нет базы сравнения",+c.v3,p.overall100/100,null,+x.overall100/100,null,
      +c.personal3,p.personal,+search.get(p.id).new_inputs,p.position==="G"?null:yes(c.triple3),p.position==="G"?null:yes([p.speed,p.acceleration,p.agility].every(x=>x===73)),cohort(p),p.id,p.rating_id]
  }),[78,240,200,140,122,155,105,90,120,112,130,113,113,130,106,106,180,...idW],
  {formats:{G:d2,H:d2,I:delta,J:d2,K:delta},preview:"A1:K9"})
for(const [k,formula] of [["I","=H6-G6"],["K","=H6-J6"]]){
  versions.getRange(k+"6").formulas=[[formula]]
  versions.getRange(k+"6:"+k+(5+profiles.length)).fillDown()
}
const level={...lg,"NHL-all":"НХЛ, реестр","NHL+UFA":"НХЛ с НСА"}
const groups={all:"Все",lower3:"Нижняя треть v3",lower4:"Нижняя треть v4",small:"Мало практики",regular10:"От 10 игр v3"}
const stage={G42:"G4.2",G341:"G3.4.1",V4:"v4",Control:"Контроль"}
const comp=csv("Comparison")
table("Шкала","Comparison","Распределение игровых рейтингов",
  "Comparison. Нижняя треть определяется в группе лиги и амплуа. У сравнимых пар разрыв в рейтинге не превышает двух баллов.",
  ["Лига","Амплуа","Выборка","Версия","Профили","Среднее","Станд. отклонение","Мин.","Макс.","От 80","От 85","Три по 73","Частая тройка","Частота, чел.","Дистанция до соседа","Близкие пары","Совпадения","Сравнимые пары","Роли расходятся"],
  comp.map(r=>[level[r.league],position[r.role],groups[r.group],stage[r.version],+r.n,+r.avg,+r.sd,+r.lo,+r.hi,+r.ge80,+r.ge85,+r.triple73,r.mode||null,+r.mode_n,n(r.nearest),n(r.near_pairs),n(r.twins),n(r.comparable),n(r.role_gap)]),
  [142,140,170,113,102,105,129,84,86,86,86,117,129,120,139,112,126,133,141],
  {formats:{F:d2,G:d2,O:d2,P:count,Q:count,R:count,S:pct},preview:"A1:M9"})
const pairs=csv("Pairs")
assert.equal(pairs.length,15)
const pairData=pairs.flatMap((r,i)=>[1,2].map(j=>{
  const v=k=>r[k+j],other=k=>r[k+(3-j)]
  assert.equal(people.get(v("id")).overall,+v("rating"))
  return [i+1,lg[r.league],position[r.position],v("name"),v("club"),+v("rating"),v("purpose"),v("skill"),+v("mark"),+v("opponent"),
    other("name"),r.group==="goalies"?"Вратари":"Нижняя треть v3",v("metric"),n(v("value")),n(v("other_value")),n(v("exposure")),
    +v("season"),lg[v("competition")]||v("competition"),v("id"),other("id"),v("source").replaceAll("|","\n")]
}))
table("Пары","ControlPairs","Контрольные пары и игровые задачи",
  "Pairs. Для игрока показан один основной сезон, для второго приведено средневзвешенное по доступным сезонам. Указан год начала сезона.",
  ["Пара","Лига","Амплуа","Игрок","Клуб","Рейтинг","Игровая задача","Навык","Балл","Балл второго","Второй игрок","Группа","Показатель","Игрок за сезон","Второй, взвешенное среднее","Объём выборки","Сезон","Лига факта","ID профиля","ID второго","Источник"],
  pairData,[75,77,144,230,182,97,240,217,84,95,224,158,150,124,187,110,97,99,150,150,650],
  {color:green,freeze:2,h:82,wrap:["G","H","U"],formats:{N:"0.0000",O:"0.0000",P:d2},preview:"A1:J9"})
const maps=sheet("Карты",green,"A1:J30")
title(maps,"Зоны бросков игроков НХЛ",10,"NhlMapPairs и NhlMap1–3. Регулярный сезон 2025/26. Клуб на карте относится к сезону наблюдения.")
maps.getRange("A1:J92").format.columnWidthPx=112
maps.getRange("A5:A92").format.rowHeightPx=24
const mapRows=csv("NhlMapPairs")
for(let i=0;i<3;i++){
  const png=readFileSync(join(local,"NhlMap"+(i+1)+".png"))
  const row=4+29*i, pair=mapRows.filter(x=>+x.pair===i+1)
  assert.equal(pair.length,2)
  maps.images.add({dataUrl:"data:image/png;base64,"+png.toString("base64"),anchor:{from:{row,col:0},extent:{widthPx:1110,heightPx:Math.round(1110*png.readUInt32BE(20)/png.readUInt32BE(16))}}})
  const line=maps.getCell(row+26,0)
  line.values=[[pair.map(x=>x.player+"  "+x.team_rs+"    "+x.games+" игр, "+x.attempts+" попыток").join("        ")]]
  line.format.font=font(navy,true)
}
const split={all:"Все",audit:"Разбор",holdout:"Отложенные",mixed:"Смешанные"}
const segments={all:"Все внешние оценки",expert:"Голосования",no_price:"Без суммы",opposite_price:"Цена против оценки",
  aligned:"Цена согласуется",club_aligned:"Подтверждены обе суммы",expert_aligned:"С голосованием и ценой",
  opening_aligned:"В группе на старте и с ценой",usage_aligned:"Без различий по вбрасываниям, с ценой"}
const comparison=csv("PriceSummary"), corrections=csv("PriceCorrections"), prices=index(csv("PriceAudit"))
const summaryOrder=(r)=>100*(r.position!=="all")+50*(r.split!=="all")+10*Object.keys(segments).indexOf(r.group)+leagues.indexOf(r.league)
comparison.sort((a,b)=>summaryOrder(a)-summaryOrder(b))
const summaryRows=comparison.map(r=>[lg[r.league],position[r.position],split[r.split],segments[r.group],+r.n,
  +r.before_inversion,+r.after_inversion,n(r.before_rate),n(r.after_rate),+r.before_review,+r.after_review,
  +r.before_robust,+r.after_robust,+r.before_all_below,+r.after_all_below,n(r.after_disjoint),n(r.after_all_below_no_E)])
table("Цена и рейтинг","Prices","Согласованность цены и внешней оценки",
  "PriceSummary. Расхождение означает более низкий рейтинг при преимуществе по внешнему признаку. Подгруппы пересекаются.",
  ["Лига","Амплуа","Часть","Условие","Пары","До, пар","После, пар","Доля до","Доля после","От 3 до","От 3 после","Устойчивые до","Устойчивые после","Все 5 ниже до","Все 5 ниже после","Интервалы раздельны","Все 5 ниже без E"],
  summaryRows,[78,147,145,307,98,88,103,112,106,108,108,127,132,113,124,145,119],
  {color:green,wrap:["D"],h:38,formats:{E:count,F:count,G:count,H:pct,I:pct},preview:"A1:K14"})
const signal={votes:"Голосование",playoff_seconds_per_game:"Время в плей-офф",playoff_start_share:"Старты в плей-офф"}
const money={agrees:"За первого",opposite:"За второго",close:"Разрыв < 10%",term:"Разный срок",missing:"Нет суммы"}
const details=corrections.map(r=>{
  const a=prices.get(r.first),b=prices.get(r.second)
  assert.equal(+a.after-(+b.after),+r.after_gap)
  return [lg[r.league],position[r.position],r.name1,r.name2,signal[r.signal],money[r.money],+r.before_gap,+r.after_gap,r.status,r.action,
    r.reason.split(" · ").join(". "),r.differences.split(" | ").map(x=>{const [key,v]=x.split(" ");return skill[key]+" "+v}).join(", "),
    split[r.split],yes(r.robust),n(a.value),n(b.value),a.currency,r.first,r.second]
})
table("Разбор пар","PriceReview","Разбор спорных пар",
  "PriceCorrections. Первый игрок выше по внешней оценке. Разрыв равен его рейтингу за вычетом рейтинга второго игрока.",
  ["Лига","Амплуа","Первый","Второй","Признак","Сравнение цен","До","После","Вывод","Действие","Причина","Разности по навыкам","Выборка","Устойчиво","Сумма 1","Сумма 2","Валюта","ID первого","ID второго"],
  details,[78,142,232,232,172,140,81,85,195,282,605,357,140,122,142,142,97,162,162],
  {color:green,h:92,wrap:["I","J","K","L"],formats:{O:count,P:count},preview:"A1:I8"})
const reasons={missing:"Нет суммы",no_opening_obligation:"Нет обязательства на старте",no_dated_cap_report:"Не найден датированный источник",entry_level:"Первый контракт",
  undated_or_post_cutoff:"Нет даты или поздняя публикация",accepted_press:"Сообщение СМИ",conflict:"Противоречие",accepted_club:"Подтверждение клуба",
  retained:"Удержание зарплаты",medical:"Медицинское ограничение",contract_or_reliability:"Договор или достоверность",new_dated_report:"Датированная публикация",term_review:"Требуется сверка срока"}
const priceStatus={estimate:"Оценка",media:"СМИ",club:"Клуб",excluded:"Исключено"}
table("Суммы","Contracts","Ценовые сведения на 1 августа 2026 года",
  "PriceAudit. В КХЛ и ВХЛ указана базовая сумма, в НХЛ учёт под потолком. Неизвестные и исключённые суммы оставлены пустыми.",
  ["Лига","Игрок","Клуб в игре","Амплуа","Рейтинг","Сумма","Валюта","Доля лимита","Источник","Основание","Регулярка, игр","Плей-офф, игр","Возраст","Выборка",...idH,"Ссылка на сумму"],
  profiles.map(p=>{
    const a=prices.get(p.id)
    assert.equal(+a.after,p.overall)
    return [...common(p).slice(0,5),n(a.value),a.currency,a.amount_pct_limit?+a.amount_pct_limit/100:null,priceStatus[a.status],reasons[a.reason]||a.reason,
      n(a.regular_gp),n(a.playoff_gp),n(a.age),split[a.group],p.id,p.rating_id,a.source||null]
  }),[78,240,200,140,102,143,96,116,130,287,125,124,102,138,...idW,565],
  {color:green,formats:{F:count,H:"0.00%"},wrap:["Q"],h:56,preview:"A1:J9"})
const clubData=profiles.map(p=>{
  const r=roster.get(p.id)
  assert.equal(p.club||"",r.profile_club)
  assert.equal(p.rating_id,r.rating_id)
  assert.ok(p.league==="NHL" || r.game_club)
  const verdict=p.league==="NHL"?"Реестр НХЛ":r.mismatch===""?"Нет публикации":+r.mismatch?"Расхождение":"Совпадение"
  return [lg[p.league],p.name,club(p),farm(p),r.playing_club||null,r.dated_club||null,verdict,
    r.published?Date.parse(r.published)/86400000+25569:null,status[p.status]||p.status,position[p.position],p.overall,bottom(p),
    n(r.game_slot),n(r.club_key),n(r.farm_id),r.game_source,p.id,p.rating_id,r.source||null]
})
const rosterSheet=table("Клубы","Roster","Составы на старте и датированные публикации",
  "Roster. В ВХЛ публикации сверены с фармом. Для НХЛ клубный код может отражать права на игрока. В состав входят 996 хоккеистов.",
  ["Лига","Игрок","Клуб в игре","Фарм","В составе","Клуб по публикации","Сверка","Дата публикации","Статус","Амплуа","Рейтинг","Нижняя треть v3","Индекс в игре","ID клуба","ID фарма","Основание",...idH,"Публикация"],
  clubData,[78,224,175,159,165,182,154,134,193,142,95,124,117,96,98,148,...idW,609],
  {color:blue,h:44,wrap:["S"],formats:{H:"dd.mm.yyyy"},preview:"A1:I10"})
rosterSheet.getRange("G6:G"+(5+clubData.length)).conditionalFormats.add("containsText",{text:"Расхождение",format:{fill:"#FCE8DC",font:{color:"#883A1C",bold:true}}})
const gaps=profiles.map(p=>{
  const ix=search.get(p.id),mis=keys(p).filter(r=>get(p)[r.key].grade==="E")
  const issue=ix.quarantine==="True"?"Проверить личность":p.synthetic?"Нет личных сигналов":!mis.length?"Без пробелов":"Часть навыков"
  const group=(a,b)=>keys(p).slice(a,b).filter(r=>get(p)[r.key].grade==="E").map(r=>r.label).join(", ")||null
  return [...common(p),issue,mis.length,p.speedType,group(0,7),group(7,14),group(14,21),group(21,28),p.id,p.rating_id]
})
table("Пробелы","Missing","Навыки без личных наблюдений",
  "SearchIndex и SkillTrace. Группа E. Номера соответствуют порядку навыков на листах полевых и вратарей. Для вратарей учитывается 20 навыков.",
  [...headers,"Покрытие","Пробелы","Скорость","Навыки 1–7","Навыки 8–14","Навыки 15–21","Навыки 22–28",...idH],
  gaps,[...widths,187,110,152,352,374,343,328,...idW],
  {color:plum,h:76,wrap:["M","N","O","P"],formats:{G:pct},preview:"A1:L9"})
for(const [g,arr] of [[false,field],[true,goalie]]){
  const pp=profiles.filter(p=>(p.position==="G")===g)
  const data=pp.map(p=>[...player(p),...arr.map(r=>{
    const v=get(p)[r.key]
    return v.grade==="E"?"E":v.grade+"  "+(v.reliability*100).toFixed(1).replace(".",",")+" %   "+v.features.split(",").join(", ")
  }),p.id,p.rating_id])
  const h=[...playerHeaders,...arr.map(r=>r.label),...idH]
  const w=[...playerWidths,...arr.map(()=>227),...idW]
  const s=table(g?"Основания В":"Основания П",g?"GoalOrigins":"SkateOrigins",g?"Происхождение навыков вратарей":"Происхождение навыков полевых",
    "SkillTrace. В ячейке указаны категория, надёжность и коды использованных признаков. E означает игровую реконструкцию.",h,data,w,
    {color:plum,h:56,formats:{J:pct},preview:"A1:L9"})
  s.getRange("I6:I"+(5+pp.length)).format.horizontalAlignment="center"
  const range=s.getRange("M6:"+col(12+arr.length)+(5+pp.length))
  range.format.wrapText=true
  range.conditionalFormats.add("cellIs",{operator:"equal",formula:'"E"',format:{fill:"#F5F1EC",font:{color:"#705038"}}})
}
table("Источники","Providers","Источники использованных признаков",
  "ActionMetrics, Registry и Sources4. Одна строка на профиль и источник. Коды связывают показатель с навыком. Ссылка приведена для примера.",
  ["Лига","Игрок","Клуб в игре","Амплуа","Рейтинг","Источник","Записи","Годы","Коды признаков","С новыми входами",...idH,"Пример ссылки","Надёжность профиля","Клубы 25/26"],
  sources,[78,240,200,140,100,263,105,205,590,570,...idW,582,147,254],
  {color:plum,h:86,wrap:["F","H","I","J","M","O"],formats:{N:pct},preview:"A1:H8"})
const cov=table("Охват","Coverage","Охват личных данных",
  "Coverage. НХЛ включает 996 игроков состава. Отдельно приведены состав с НСА и весь реестр. Эти три строки нельзя суммировать.",
  ["Лига","Профили","Игроки","Навыки","Без данных v3","Без данных v4","Впервые","Утрачено","Прирост к контролю","Новые источники, ячейки","Новые источники, игроки","Личные ячейки","Полевые","Скорость v3","Новые сведения о скорости","Измерения","Отзывы","Нет сведений","Проверка личности"],
  coverage.map(r=>[level[r.league],...["players","people","cells","before_none","after_none","gained_person","lost_person","gained_vs_control","new_source_cells","new_source_players","personal_cells","field","speed_before","new_speed","measured","expert","no_speed","quarantine"].map(k=>+r[k])]),
  [150,105,103,103,118,117,108,116,124,145,145,107,109,113,139,120,105,104,121],{color:plum,freeze:1,h:31,preview:"A1:K10"})
cov.getRange("B6:S10").setNumberFormat(count)
const skillSummary=csv("PerSkill")
table("По навыкам","BySkill","Происхождение и разброс оценок",
  "PerSkill. Категории A–E относятся к v4. Новые факты могут дополнять уже существующую личную оценку.",
  ["Лига","Амплуа","Выборка","Навык","Профили","С данными v3","Прямой A","Косвенные B, D","Отзыв C","Модель E","Новый источник","Впервые к контролю","Станд. отклонение","Мода","Доля моды"],
  skillSummary.map(r=>[level[r.league],position[r.role],groups[r.group],r.label,+r.n,+r.v3_evidence,+r.v4_direct,+r.v4_proxy,+r.v4_opinion,+r.v4_model,+r.source_used,+r.added_evidence,+r.sd,+r.mode,+r.mode_share]),
  [142,140,175,223,105,108,106,120,97,103,122,130,131,91,114],{color:plum,formats:{M:d2,O:pct},preview:"A1:K9"})
table("Веса","Weights","Вклад навыков в общую оценку",
  "SkillRules. Веса составляют 100 по каждому амплуа. В последнем столбце перед двоеточием указан вес признака, через запятую перечислены замены.",
  ["Набор","Номер","Навык","Ключ","Нападение","Защита","Вратари","Показатели и замены"],
  rules.map((r,j)=>{
    const w=JSON.parse(r.weights)
    return [j<28?"Полевые":"Вратари",j<28?j+1:j-27,r.label,r.key,w.F??null,w.D??null,w.G??null,r.formula]
  }),[110,90,232,186,126,104,119,577],{color:plum,wrap:["H"],h:48,preview:"A1:H9"})
// Keyed references keep the overview correct after sorting the Excel tables.
const byLeague=(sheet,count,column,row,criteria=[])=>{
  const address=c=>"'"+sheet+"'!$"+c+"$6:$"+c+"$"+(5+count)
  return "=SUMIFS("+address(column)+","+address("A")+",$A"+row+criteria.map(([key,value])=>","+address(key)+',"'+value+'"').join("")+")"
}
const s=overview
title(s,"HockeyOffice   /   Рейтинги игроков на 1 августа 2026 года",10,
  "G3.4.2. Сравнение включает реестры КХЛ и ВХЛ и составы НХЛ. Полные списки включают также архив и проспектов.")
const section=(i,head,color=navy)=>{
  const area=s.getRange("A"+i+":J"+i);area.values=[head];band(area,color,46)
}
;[145,105,116,124,123,128,121,119,129,129].forEach((w,i)=>s.getCell(0,i).format.columnWidthPx=w)
section(5,["Лига","Игроки","Впервые с данными","С новым источником","Только модель","Доля модели","Полевые","Скорость впервые","Измерения скорости","Отзывы о скорости"])
const gotCoverage=coverage.filter(r=>leagues.includes(r.league))
assert.equal(gotCoverage.length,3)
for(const [i,r] of gotCoverage.entries()){
  const row=6+i
  const p=profiles.filter(x=>x.league===r.league&&(x.league!=="NHL"||cohort(x)==="Состав"))
  assert.equal(p.length,+r.players)
  assert.equal(p.filter(x=>x.synthetic).length,+r.after_none)
  assert.equal(p.filter(x=>x.speedType==="Измерения").length,+r.measured)
  assert.equal(p.filter(x=>+search.get(x.id).new_inputs>0).length,+r.new_source_players)
  s.getRange("A"+row).values=[[lg[r.league]]]
  s.getRange("B"+row+":J"+row).formulas=[["C","G","K","F",null,"M","O","P","Q"].map(c=>c?byLeague("Охват",coverage.length,c,row):"=E"+row+"/B"+row)]
}
section(10,["Лига","Среднее G4.2","Среднее G3.4.1","Среднее v4","Разброс v4","Пары","Споры до","Споры после","С ценой¹","Споры с ценой¹"],green)
const expected=[]
for(const [i,key] of leagues.entries()){
  const r=11+i,ref=comp.map((x,j)=>[x,j+6]).filter(([x,j])=>x.league===key&&x.role==="all"&&x.group==="all")
  const find=v=>ref.find(([x])=>x.version===v)?.[1],all=comparison.findIndex(x=>x.league===key&&x.group==="all"&&x.position==="all"&&x.split==="all"), aligned=comparison.findIndex(x=>x.league===key&&x.group==="aligned"&&x.position==="all"&&x.split==="all")
  assert.ok(all>=0&&aligned>=0)
  s.getRange("A"+r).values=[[lg[key]]]
  const distribution=(c,v)=>byLeague("Шкала",comp.length,c,r,[["B","Все"],["C","Все"],["D",stage[v]]])
  const priceLink=(c,v="all")=>byLeague("Цена и рейтинг",comparison.length,c,r,[["B","Все"],["C","Все"],["D",segments[v]]])
  if(key==="NHL")s.getRange("B"+r).values=[["нет базы сравнения"]]
  else s.getRange("B"+r).formulas=[[distribution("F","G42")]]
  s.getRange("C"+r+":J"+r).formulas=[[distribution("F","G341"),distribution("F","V4"),distribution("G","V4"),
    ...["E","F","G"].map(c=>priceLink(c)),priceLink("E","aligned"),priceLink("G","aligned")]]
  expected.push([+comp[find("G341")-6].avg,+comp[find("V4")-6].avg,+comp[find("V4")-6].sd,+comparison[all].n,+comparison[all].before_inversion,+comparison[all].after_inversion,+comparison[aligned].n,+comparison[aligned].after_inversion])
}
for(const row of [6,11]){
  const block=s.getRange("A"+row+":J"+(row+2))
  block.format={font:font(text,false,11),verticalAlignment:"center"}
  block.format.rowHeightPx=33;block.setNumberFormat(count)
  s.getRange("A"+row+":A"+(row+2)).format.font=font(navy,true,11)
  s.getRange("A"+(row+1)+":J"+(row+1)).format.fill=ice
}
s.getRange("B13").format.wrapText=true;s.getRange("B13").format.rowHeightPx=42
s.getRange("F6:F8").setNumberFormat(pct);s.getRange("B11:E13").setNumberFormat(d2)
s.getRange("A9").format.rowHeightPx=16
s.getRange("A15:J15").format={fill:paper,font:font(navy,true,11),verticalAlignment:"center"}
s.getRange("A15").values=[["Как читать результаты"]];s.getRange("A15").format.rowHeightPx=31
const notes=[
 ["Данные","«Впервые» означает переход от полностью расчётного профиля v3 к хотя бы одному личному показателю в v4."],
 ["Скорость","Учитываются только полевые. Отзыв не даёт скорости в км/ч. При отсутствии сведений использована модельная оценка."],
 ["Шкала","Среднее и стандартное отклонение рассчитаны по игровому рейтингу после округления. На листе «Версии» сохранены сотые доли балла."],
 ["Споры","Игрок выше по голосованию или нагрузке в плей-офф, но ниже по рейтингу. Сравниваются два расчёта v4 до и после проверки."],
 ["¹ С ценой","Цена поддерживает внешнюю оценку и выше минимум на 10%. Последний столбец показывает оставшиеся споры в этих парах."],
 ["Достоверность","A означает прямой показатель, B учитывает один косвенный признак, C отражает отзыв, D объединяет несколько признаков, E даёт реконструкцию."],
 ["Надёжность","Среднее по всем навыкам учитывает ноль у категории E. Показатель отражает вес наблюдений в модели."],
 ["Источники","Сопоставьте ID профиля и код признака с листами «Основания П» или «Основания В». Один человек может иметь несколько профилей."],
 ["Выборка","Нижняя треть определяется по v3 отдельно для лиги и амплуа. В НХЛ в расчёт входят 996 игроков состава. Остальные помечены «Вне состава»."]]
s.getRange("A16:B24").values=notes
s.getRange("A16:J24").format={font:font(muted),verticalAlignment:"center"}
s.getRange("A16:A24").format.font=font(blue,true);s.getRange("A16:A24").format.rowHeightPx=26
book.recalculate()
for(const [cells,values] of [["C11:J13",expected],["B6:J8",gotCoverage.map(r=>[+r.people,+r.gained_person,+r.new_source_players,+r.after_none,+r.after_none/+r.players,+r.field,+r.new_speed,+r.measured,+r.expert])]]){
  const got=s.getRange(cells).values
  got.forEach((v,i)=>v.forEach((x,j)=>assert.ok(Number.isFinite(x)&&Math.abs(x-values[i][j])<1e-6,[cells,i,j,x,values[i][j]].join(" / "))))
}
for(const j of [0,Math.floor(profiles.length/2),profiles.length-1]){
  const p=profiles[j]
  assert.ok(Math.abs(versions.getRange("I"+(6+j)).values[0][0]-(p.overall100/100-cohorts.get(p.id).v3))<1e-6)
}
console.log((await book.inspect({kind:"table",range:"Обзор!A5:J8",include:"values,formulas",tableMaxCols:10,tableMaxRows:4,maxChars:650})).ndjson)
const errors=await book.inspect({kind:"match",searchTerm:"#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!",options:{useRegex:true,maxResults:5}})
if(/#(REF!|DIV\/0!|VALUE!|NAME\?|N\/A|NUM!|NULL!|SPILL!|CALC!)/.test(errors.ndjson))throw Error(errors.ndjson)
if(!process.argv.includes("--skip-unchanged-previews"))for(const [i,[sh,range]] of views.entries()){
  const blob=await book.render({sheetName:sh.name,range,scale:1,format:"png"})
  writeFileSync(join(work,"sheet"+i+".png"),new Uint8Array(await blob.arrayBuffer()))
  console.log(new Date().toISOString(),sh.name,range)
}
const filename=join(out,name),temporary=join(work,name)
const file=await SpreadsheetFile.exportXlsx(book)
await file.save(temporary)
copyFileSync(temporary,filename)
console.log(filename)
