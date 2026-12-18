// Frozen G3.4 review workbook. Requires @oai/artifact-tool from the managed Node runtime.
import {readFileSync, mkdirSync, existsSync, symlinkSync, writeFileSync, copyFileSync} from "node:fs"
import {join, dirname} from "node:path"
import {fileURLToPath,pathToFileURL} from "node:url"
import {createRequire} from "node:module"
import {homedir} from "node:os"
import assert from "node:assert/strict"
const root=dirname(fileURLToPath(import.meta.url)), local=join(root,"local")
const work=join(local,"book"), name="HockeyOffice-PlayerSkills-v3", out=join(local,name)
mkdirSync(work,{recursive:true});mkdirSync(out,{recursive:true})
const deps=process.env.G34_NODE_MODULES || join(homedir(),".cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules")
let resolver=work
try{
  if(!existsSync(join(work,"node_modules")))symlinkSync(deps,join(work,"node_modules"),process.platform==="win32"?"junction":"dir")
}catch(e){
  if(!["EACCES","EPERM"].includes(e.code))throw e
  resolver=dirname(deps)
}
const req=createRequire(join(resolver,"package.json"))
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(req.resolve("@oai/artifact-tool")))
const read=n=>readFileSync(join(local,"stage",n+".jsonl"),"utf8").trim().split(/\r?\n/).map(x=>JSON.parse(x))
const byId=rows=>{const m=new Map(rows.map(r=>[r.id,r])); assert.equal(m.size,rows.length);return m}
const profiles=read("OpeningProfiles"), people=byId(profiles), potential=byId(read("PlayerPotential"))
const sk=read("SkillDictionary"), cov=read("Coverage"), validation=read("ModelValidation")
const players=new Map(profiles.map(p=>[p.id,new Map()])), definitions=Object.fromEntries(sk.map(s=>[s.skill,s]))
const leagues={KHL:"КХЛ",VHL:"ВХЛ",NHL:"НХЛ"}, pos={F:"Нападающий",D:"Защитник",G:"Вратарь",S:"Полевые"}
const state={candidate_unverified:"Заявка не сверена",contract:"Договор",unsigned_prospect:"Юниор без договора",historical:"Архив",UFA:"НСА",unresolved:"Уточнить",dated_announcement:"Объявление клуба",RFA:"ОСА",outside_contract:"Внешний договор",inactive:"Неактивен",external:"За пределами лиги"}
state.dated_report="Датированная публикация"
const roles={forecheck:"Прессинг",PK:"Меньшинство",shootout:"Буллиты",PP:"Большинство",shutdown:"Сдерживание",G_load:"Нагрузка",C:"Центр",G_solo:"Один на один",finisher:"Завершение",wing:"Край",transition:"Переходы",point:"На синей",G_PK:"Меньшинство"}
const stage={development:"Развитие",decline_risk:"Риск спада",plateau:"Плато",uncertain:"Неясно"}
const models={legacy:"Игровая статистика",age:"Возраст",persistence:"Инерция",individual:"Индивидуальная"}
const units={points:"Очки за 60 мин",ppg:"Очки за матч",goals:"Голы за 60 мин",assists:"Передачи за 60 мин",shots:"Броски за 60 мин",hits:"Силовые за 60 мин",blocks:"Блоки за 60 мин",minutes:"Минуты за матч",sv:"Доля отражений"}
const order=Object.keys(leagues)
const group=t=>t.split("-").map(a=>leagues[a]||pos[a]||({all:"Вся выборка",U23:"До 23 лет","23+":"От 23 лет"})[a]||a).join(" / ")
const label=(s,fn)=>s?s.split("|").map(fn).join(", "):null
profiles.sort((a,b)=>order.indexOf(a.league)-order.indexOf(b.league)||b.overall-a.overall||a.id.localeCompare(b.id))
const stats=new Map(), codes="ABCDE".split("")
for(const table of ["PlayerSkills","GoalieSkills"]){
  for(const z of read(table)){
    const m=players.get(z.id), p=people.get(z.id)
    assert.ok(!m.has(z.skill)&&z.value>=1&&z.value<=99&&codes.includes(z.category))
    m.set(z.skill,z.value)
    const k=p.league+z.skill
    if(!stats.has(k))stats.set(k,{A:0,B:0,C:0,D:0,E:0,confidence:0,n:0})
    stats.get(k)[z.category]++
  }
}
for(const r of read("SkillConfidence")){
  const t=stats.get(people.get(r.id).league+r.skill), value=players.get(r.id).get(r.skill)
  assert.ok(r.low<=value&&value<=r.high)
  t.confidence+=r.confidence;t.n++
}
assert.equal(sk.length,58);assert.equal(cov.length,174);assert.equal(profiles.length,potential.size)
for(const p of profiles) {
  const x=potential.get(p.id)
  assert.equal(p.rating_id,x.rating_id)
  assert.equal(people.get(p.rating_id).rating_id,p.rating_id)
  assert.equal(potential.get(p.rating_id).delta,x.delta)
  assert.equal(p.skills,players.get(p.id).size)
  assert.ok(x.future_weight<=.15&&x.future_weight>=0&&Math.abs(x.original_weight+x.future_weight-1)<.00001)
  assert.ok(Math.abs(x.adjusted-x.original-x.delta)<1e-5)
  if(x.future_weight===0)assert.equal(x.original,x.adjusted)
}
const book=Workbook.create(), sheets=["Обзор","Полевые","Вратари","Потенциал","Покрытие","Прогноз"].map(v=>book.worksheets.add(v))
const [summary,field,goal,growth,evidence,forecast]=sheets
for(const s of sheets)s.showGridLines=false
const navy="#153557",text="#1E3348",muted="#445B73",blue="#225C88",plum="#524984",green="#246751",paper="#E8EFF6",ice="#EEF6FA"
const font=(color=text,bold=false,size=10)=>({name:"Arial",size,bold,color})
const col=i=>i<=26?String.fromCharCode(i+64):col(Math.floor((i-1)/26))+String.fromCharCode(65+(i-1)%26)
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
function band(r,color=navy){
  r.format={fill:color,font:font("#FFFFFF",true),verticalAlignment:"center",horizontalAlignment:"center",wrapText:true,
      borders:{insideVertical:{style:"thin",color:"#FFFFFF"}}}
  r.format.rowHeightPx=44
}
const nf=(s,c,start,end,fmt)=>s.getRange(c+start+":"+c+end).setNumberFormat(fmt)
function table(s,tableName,heading,info,headers,data,widths,accent,freeze=2,h=23){
  assert.equal(headers.length,widths.length)
  assert.equal(new Set(headers).size,headers.length)
  assert.ok(data.every(r=>r.length===headers.length&&!r.includes(undefined)),tableName)
  const n=headers.length,m=data.length+5
  s.tabColor=accent
  title(s,heading,n,info)
  const block=s.getRangeByIndexes(4,0,data.length+1,n)
  block.values=[headers,...data]
  const grid=s.tables.add("A5:"+col(n)+m,true,tableName)
  grid.style="TableStyleLight1";grid.showFilterButton=true
  const body=s.getRangeByIndexes(5,0,data.length,n)
  body.format.font=font()
  body.format.verticalAlignment="center";body.format.rowHeightPx=h
  band(s.getRangeByIndexes(4,0,1,n),accent)
  widths.forEach((v,i)=>{s.getCell(4,i).format.columnWidthPx=v})
  s.freezePanes.freezeRows(5);s.freezePanes.freezeColumns(freeze)
  for(const index of [0,Math.floor(data.length/2),data.length-1]){
    const got=s.getRangeByIndexes(index+5,0,1,n).values[0]
    for(let i=0;i<n;i++)assert.equal(got[i]??null,data[index][i]??null)
  }
  console.log(tableName,data.length+" rows")
  return m
}
const countFmt="#,##0",pct="0.0%",d2="0.00",d3="0.000",delta="+0.000;-0.000;0.000"
const labels=["Лига","Игрок","ID","Амплуа","Возраст","Рейтинг","Уверенность","Навыки с данными","Матчи 2025/26"]
const common=p=>[leagues[p.league],p.name,p.id,pos[p.position],p.age,p.overall,p.confidence,p.individual,p.gp25]
function skills(s,isG){
  const subset=profiles.filter(r=>(r.position==="G")===isG)
  const dict=sk.filter(x=>x.skill.startsWith("g_")===isG).sort((a,b)=>a.idx-b.idx)
  const size=dict.length
  const rows=subset.map(p=>[...common(p),...dict.map(x=>players.get(p.id).get(x.skill)),p.club,state[p.status]||p.status,
     label(p.best_roles,k=>roles[k]||k),label(p.strengths,k=>definitions[k].label),label(p.limitations,k=>definitions[k].label),p.person])
  const m=table(s,isG?"Goalies":"Skaters",isG?"Вратари на 1 августа 2026 года":"Полевые игроки на 1 августа 2026 года",
    "Шкала от 1 до 99. Уверенность усреднена по навыкам. Пустая ячейка означает отсутствие данных. Источники — OpeningProfiles и "+(isG?"GoalieSkills":"PlayerSkills")+".",
    [...labels,...dict.map(r=>r.label),"Клуб","Статус","Роли","Сильные стороны","Слабые стороны","ID человека"],
    rows,[87,246,141,137,100,105,134,124,111,...dict.map(r=>Math.max(108,Math.min(290,35+9*Math.max(...r.label.split(" ").map(w=>w.length)),r.label.length*9+30))),155,214,278,490,510,147],navy,2)
  nf(s,"F",6,m,d2);nf(s,"G",6,m,pct)
  s.getRange("F6:F"+m).format.fill="#DFEEF8"
  s.getRange("J6:"+col(9+size)+m).setNumberFormat("0")
  let offset=9
  for(const [g,color] of [["Техника",blue],["Психология",plum],["Физика",green]]){
    const len=dict.filter(r=>r.domain===g).length
    if(len){s.getRangeByIndexes(4,offset,1,len).format.fill=color;offset+=len}
  }
  s.getRange("A5").format.rowHeightPx=64
  return m
}
const endF=skills(field,false),endG=skills(goal,true)
const sorted=profiles.toSorted((a,b)=>potential.get(b.id).delta-potential.get(a.id).delta)
const endP=table(growth,"Potential","Скрытый потенциал",
 "Границы и вероятность относятся к исходному сценарию. Для подсчёта по людям выберите «Да» в столбце «Основной профиль». Источник — PlayerPotential.",
 ["Лига","Игрок","ID","Сила","Исходный","С поправкой","Изменение","Вес 2026/27","Вес базы","Нижняя граница","Верхняя граница","Вероятность достижения","Пик, лет","Траектория","Основание поправки или отказа","ID человека","rating_id","Основной профиль"],
 sorted.map(p=>{const x=potential.get(p.id);return [leagues[p.league],p.name,p.id,p.overall,x.original,x.adjusted,x.delta,x.future_weight,x.original_weight,
 x.original_low,x.original_high,x.reach_probability,x.peak_age,stage[x.trajectory]||x.trajectory,x.reason,p.person,p.rating_id,p.id===p.rating_id?"Да":"Нет"]}),
 [87,246,141,84,118,125,124,106,108,116,116,135,105,143,580,148,141,140],plum,2,38)
for(const c of "DJK")nf(growth,c,6,endP,d2)
for(const c of "EF")nf(growth,c,6,endP,d3)
nf(growth,"G",6,endP,delta)
for(const c of "HIL")nf(growth,c,6,endP,pct)
growth.getRange("O6:O"+endP).format.wrapText=true
growth.getRange("G6:G"+endP).conditionalFormats.add("cellIs",{operator:"notEqual",formula:0,format:{fill:"#D9EDE1",font:{bold:true,color:green}}})
const sum=(a)=>a.reduce((x,y)=>x+y,0)
const coverRows=cov.map(r=>{
  const st=stats.get(r.league+r.skill),a=codes.map(c=>r["after_"+c]),b=codes.map(c=>r["before_"+c])
  assert.equal(sum(a),st.n)
  assert.deepEqual(a,codes.map(c=>st[c]))
  return [leagues[r.league],r.label,r.skill.startsWith("g_")?"Вратари":"Полевые",definitions[r.skill].domain,sum(b),sum(a),
          1-b[4]/sum(b),1-a[4]/sum(a),st.confidence/st.n,...a,...b,r.skill]
})
const endC=table(evidence,"Coverage","Покрытие 58 навыков по лигам",
 "Доля с личными данными включает категории A–D. Столбцы A–E содержат число оценок каждого типа. Источники — Coverage и SkillConfidence.",
 ["Лига","Навык","Класс","Группа","Всего до","Всего сейчас","Доля до","Доля сейчас","Средняя уверенность",
 ...codes.map(k=>k+" сейчас"),...codes.map(k=>k+" до"),"Ключ навыка"],
 coverRows,[87,315,113,139,92,102,101,108,131,...codes.map(()=>98),...codes.map(()=>91),209],green)
for(const c of "GHI")nf(evidence,c,6,endC,pct)
evidence.getRange("H6:H"+endC).conditionalFormats.add("cellIs",{operator:"equal",formula:0,format:{fill:"#FCE7D8",font:{color:"#84401B",bold:true}}})
const endV=table(forecast,"Forecast","Проверка прогноза на сезоне 2025/26",
 "Обучение по 2024/25 включительно. Чем меньше абсолютная ошибка, тем точнее прогноз. Ошибка дана в единицах показателя. Источник — ModelValidation.",
 ["Показатель","Группа","Класс","Модель","Игроков","Средняя абс. ошибка","Станд. ошибка среднего","Среднеквадр. ошибка","Смещение","Корреляция","Выборка < 30"],
 validation.map(r=>[units[r.metric]||r.metric,group(r.group),r.class_code==="G"?"Вратари":"Полевые",models[r.model]||r.model,r.n,r.mae,r.se_mae,r.rmse,r.bias,r.correlation,r.small_sample?"Да":"Нет"]),
 [203,193,111,203,104,121,139,141,122,126,126],green,1)
forecast.getRange("F6:J"+endV).setNumberFormat("0.0000")
forecast.getRange("A5").format.rowHeightPx=55
forecast.getRange("K6:K"+endV).conditionalFormats.add("containsText",{text:"Да",format:{fill:"#FCE7D8",font:{color:"#84401B"}}})

summary.tabColor=navy
const area=summary.getRange("A1:H25")
area.format.font=font();area.format.verticalAlignment="center";area.format.rowHeightPx=26
;[144,136,135,130,138,150,152,146].forEach((w,i)=>{summary.getCell(0,i).format.columnWidthPx=w})
title(summary,"HockeyOffice   /   Профили хоккеистов на 1 августа 2026 года",8,
 "В выборке "+profiles.length+" профилей и "+new Set(profiles.map(p=>p.rating_id)).size+" игрока. Каждую поправку учитываем один раз по лиге основного профиля (ID = rating_id).")
const mhead=(n,v)=>{const a=summary.getRange("A"+n+":H"+n);a.values=[v];band(a)}
mhead(5,["Лига","Полевые","Вратари","Профили","С личными данными","Средняя сила полевых","Средняя сила вратарей","Поправка к потенциалу, чел."])
const range=(sheet,c,n)=>"'"+sheet+"'!$"+c+"$6:$"+c+"$"+n
const refF=range("Полевые","A",endF),refG=range("Вратари","A",endG),refP=range("Потенциал","A",endP),refC=range("Покрытие","A",endC)
const expected=[]
for(const [i,l] of order.entries()){
 const r=6+i,t="$A"+r,f=profiles.filter(x=>x.league===l)
 const a=f.filter(x=>x.position!=="G"),b=f.filter(x=>x.position==="G")
 summary.getRange(t.slice(1)).values=[[leagues[l]]]
 summary.getRange("B"+r+":H"+r).formulas=[["=COUNTIFS("+refF+","+t+")","=COUNTIFS("+refG+","+t+")","=SUM(B"+r+":C"+r+")",
  "=COUNTIFS("+refF+","+t+","+range("Полевые","H",endF)+",\">0\")+COUNTIFS("+refG+","+t+","+range("Вратари","H",endG)+",\">0\")",
  "=AVERAGEIFS("+range("Полевые","F",endF)+","+refF+","+t+")","=AVERAGEIFS("+range("Вратари","F",endG)+","+refG+","+t+")",
  "=COUNTIFS("+refP+","+t+","+range("Потенциал","G",endP)+",\"<>0\","+range("Потенциал","R",endP)+",\"Да\")"]]
 expected.push([a.length,b.length,f.length,f.filter(x=>x.individual>0).length,sum(a.map(x=>x.overall))/a.length,sum(b.map(x=>x.overall))/b.length,
 f.filter(x=>x.id===x.rating_id&&potential.get(x.id).delta!==0).length])
}
summary.getRange("B6:E8").setNumberFormat(countFmt)
summary.getRange("F6:G8").setNumberFormat(d2)
summary.getRange("D6:D8").format.fill=ice
summary.getRange("A6:A8").format.font=font(navy,true)
summary.getRange("H6:H8").format.fill="#EEEAF8"
function section(r,v){
  summary.getRange("A"+r).values=[[v]]
  const z=summary.getRange("A"+r+":H"+r)
  z.format={font:font(navy,true,12),borders:{bottom:{style:"thin",color:blue}},verticalAlignment:"center"}
  z.format.rowHeightPx=33
}
section(10,"Источники оценок по лигам")
mhead(11,["Лига","Оценок","A. Прямые","B. Косвенные","C. Экспертные","D. Смешанные","E. Групповые","С личными данными, %"])
const expectCov=[]
for(const [i,l] of order.entries()){
 const r=12+i,t="$A"+r,rows=cov.filter(x=>x.league===l)
 summary.getRange(t.slice(1)).values=[[leagues[l]]]
 summary.getRange("B"+r+":H"+r).formulas=[[..."FJKLMN".split("").map(k=>"=SUMIFS("+range("Покрытие",k,endC)+","+refC+","+t+")"),"=SUM(C"+r+":F"+r+")/B"+r]]
 const v=codes.map(k=>sum(rows.map(z=>z["after_"+k])))
 expectCov.push([sum(v),...v,1-v[4]/sum(v)])
}
summary.getRange("B12:G14").setNumberFormat(countFmt)
summary.getRange("H12:H14").setNumberFormat(pct)
summary.getRange("A12:A14").format.font=font(navy,true)
summary.getRange("H12:H14").format.fill="#E1F1E9"
section(16,"Как читать результаты")
const notes=[
 ["Стартовая сила","Модель использует сведения до 1 августа. Указанная лига задаёт выборку. Статус регистрации приведён после навыков."],
 ["Данные","В столбце «С личными данными» учтены профили хотя бы с одним индивидуальным показателем. Доля оценок относится к ячейкам A–D."],
 ["Уверенность","Оценка надёжности признаков по шкале от 0 до 100%. Уровень по каждому навыку и его границы приведены в SkillConfidence."],
 ["Потенциал","Статистика 2026/27 меняет только скрытый потенциал с весом до 15%. Поправок у игроков — "+profiles.filter(x=>x.id===x.rating_id&&potential.get(x.id).delta!==0).length+", в профилях — "+sorted.filter(x=>potential.get(x.id).delta!==0).length+"."],
 ["Вероятность","Вероятность достижения потенциала задана моделью как ориентир. Границы показывают разброс сценариев развития."],
 ["Покрытие","Сравнение с G31 для КХЛ и ВХЛ и с NHL-Opening-v2 для НХЛ. Прежняя категория E включает навыки без отдельной статистики."],
 ["Прогноз","Проверка на сезоне 2025/26 исключает последующие данные. Игровая модель представлена статистическим блоком PlayerModel.Rate."],
 ["Поиск","Используйте фильтр по лиге, имени или ID. По ID человека справа можно сопоставить профили из разных лиг."]]
summary.getRange("A17:B24").values=notes
summary.getRange("A17:A24").format.font=font(blue,true)
summary.getRange("B17:B24").format.font=font(muted)
book.recalculate()
for(const [cells,values] of [["B6:H8",expected],["B12:H14",expectCov]]){
  const got=summary.getRange(cells).values
  got.forEach((v,i)=>v.forEach((x,j)=>assert.ok(Number.isFinite(x)&&Math.abs(x-values[i][j])<1e-6,[cells,i,j,x,values[i][j]].join(" / "))))
}
console.log((await book.inspect({kind:"table",range:"Обзор!A5:H8",include:"values,formulas",tableMaxCols:8,tableMaxRows:4,maxChars:650})).ndjson)
const errors=await book.inspect({kind:"match",searchTerm:"#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!",options:{useRegex:true,maxResults:5}})
if(/#(REF!|DIV\/0!|VALUE!|NAME\?|N\/A|NUM!|NULL!|SPILL!|CALC!)/.test(errors.ndjson))throw Error(errors.ndjson)
const previews=["A1:H24","A1:L9","A1:L9","A1:J8","A1:K9","A1:K9"]
if(!process.argv.includes("--skip-unchanged-previews"))for(const [i,s] of sheets.entries()){
 const blob=await book.render({sheetName:s.name,range:previews[i],scale:1,format:"png"})
 writeFileSync(join(work,"sheet"+i+".png"),new Uint8Array(await blob.arrayBuffer()))
}
const filename=join(out,name+".xlsx"),temporary=join(work,name+".xlsx")
const file=await SpreadsheetFile.exportXlsx(book)
await file.save(temporary)
copyFileSync(temporary,filename)
console.log(filename)
