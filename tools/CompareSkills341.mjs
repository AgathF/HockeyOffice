// Optional private review workbook. Requires @oai/artifact-tool on the research workstation.
import {readFileSync as read, writeFileSync as write, mkdirSync} from "node:fs"
import {join,dirname,resolve} from "node:path"
import {createRequire} from "node:module"
import {fileURLToPath,pathToFileURL} from "node:url"
import {homedir} from "node:os"
import assert from "node:assert/strict"

const home=process.env.HO_OFFICE_DEPS || join(homedir(),".cache/codex-runtimes/codex-primary-runtime/dependencies/node")
const require=createRequire(join(home,"package.json"))
const {SpreadsheetFile,Workbook}=await import(pathToFileURL(require.resolve("@oai/artifact-tool")))
const dir=resolve(dirname(fileURLToPath(import.meta.url)),"../artifacts")
const dest=join(dir,"outputs/g341")
mkdirSync(dest,{recursive:true})
const book=Workbook.create()
function source(file,count) {
  const [head,...lines]=read(join(dir,file),"utf8").replace(/^\uFEFF/,"").trimEnd().split(/\r?\n/)
  const keys=head.split(";")
  assert.equal(lines.length,count)
  return lines.map(line=>{
    const f=line.split(";")
    assert.equal(f.length,keys.length)
    return Object.fromEntries(keys.map((k,i)=>[k,f[i]]))
  })
}
const ru=source("comparison341.csv",1432).sort((a,b)=>Math.abs(+b.delta)-Math.abs(+a.delta)||+b.personal- +a.personal)
const us=source("nhl-comparison341.csv",2328).sort((a,b)=>+b.ps_overall- +a.ps_overall)
const title="#142E49",teal="#00665F",ink="#17324F"
function make(name,headers,widths,items,tableName) {
  const s=book.worksheets.add(name)
  s.showGridLines=false
  const last=items.length+8, range=a=>s.getRange(a)
  const cols="ABCDEFGHIJK"
  widths.forEach((v,i)=>{range(cols[i]+"1").format.columnWidthPx=v})
  range("A1:K"+last).format.font={name:"Calibri",size:11,color:ink}
  range("A1:K"+last).format.verticalAlignment="center"
  const bar=(n,txt,color,fg,size,px,bold=false)=>{
    const row=range("A"+n+":K"+n)
    row.merge()
    row.values=[[txt]]
    row.format.fill=color
    row.format.font={name:"Calibri",size,bold,color:fg}
    row.format.rowHeightPx=px
    row.format.horizontalAlignment="left"
  }
  range("A8:K8").values=[headers]
  range("A9:K"+last).values=items
  range("A9:K"+last).format.rowHeightPx=23
  const table=s.tables.add("A8:K"+last,true,tableName)
  table.style="TableStyleLight1";table.showFilterButton=true
  const head=range("A8:K8")
  head.format.fill=teal;head.format.font={name:"Calibri",size:11,color:"#FFFFFF",bold:true}
  head.format.rowHeightPx=34
  s.freezePanes.freezeRows(8)
  return {s,last,range,bar}
}
{
  const {last,range,bar}=make("КХЛ и ВХЛ",
    ["Хоккеист","Лига","Амплуа","G4.2","G3.4.1","Сдвиг","Сила v3","Игр 25/26","Личные","Группа","Игровой ID"],
    [278,82,142,78,88,84,96,110,95,95,145],
    ru.map(x=>[x.name,x.league==="KHL"?"КХЛ":"ВХЛ",x.position,+x.old,+x.new,null,+x.v3,+x.games25,+x.personal,+x.group,x.id]),"RussianRatings")
  bar(1,"  HockeyOffice     /     Стартовые рейтинги КХЛ и ВХЛ     ·     1 августа 2026",title,"#FFFFFF",16,42,true)
  bar(2,"  Сравнение новых карьер G4.2 и G3.4.1 по игровому ID. Сначала показаны самые крупные изменения. В столбце «Сила v3» сохранено значение до округления.","#EAF1F7",ink,11,30)
  range("A3:K3").values=[["Весь реестр","Игроков",null,"G4.2","G3.4.1","Сдвиг","Рост","Без сдвига","Спад","Личные","Группа"]]
  range("C3").values=[["Средние оценки →"]]
  range("A3:K3").format.font={name:"Calibri",size:10,color:"#46657D",bold:true}
  range("A4:A5").values=[["КХЛ"],["ВХЛ"]]
  range("A4:K5").format.fill="#EDF8F5"
  range("A4:K5").format.font={name:"Calibri",size:12,bold:true,color:teal}
  range("A3:K5").format.rowHeightPx=26
  const group="$B$9:$B$"+last,change="$F$9:$F$"+last
  for (const n of [4,5]){
    const target=group+",$A"+n
    range("B"+n).formulas=[["=COUNTIFS("+target+")"]]
    range("D"+n+":K"+n).formulas=[[...["D","E","F"].map(c=>"=AVERAGEIFS($"+c+"$9:$"+c+"$"+last+","+target+")"),
      ...[">0","=0","<0"].map(op=>'=COUNTIFS('+target+','+change+',"'+op+'")'),
      ...["I","J"].map(c=>"=SUMIFS($"+c+"$9:$"+c+"$"+last+","+target+")")]]
  }
  range("D4:F5").setNumberFormat("0.00")
  range("I4:K5").setNumberFormat("#,##0")
  range("F9:F"+last).formulas=ru.map((x,i)=>["=E"+(i+9)+"-D"+(i+9)])
  range("F9:F"+last).setNumberFormat("+0;-0;0")
  range("G9:G"+last).setNumberFormat("0.00")
  range("E9:F"+last).format.font={name:"Calibri",size:11,color:teal,bold:true}
  bar(6,"  «Личные» — число навыков с индивидуальными данными. «Группа» — ориентиры по возрасту и амплуа. У полевого 34 навыка, у вратаря 24. Игры указаны по лиге реестра.","#FFFFFF",ink,10,26)
  bar(7,"  Источники   /   G4.2 (9bd1c1c) и новая карьера G3.4.1. PlayerSkills v3 (8cfa5fa) · OpeningProfiles, PlayerSkills, GoalieSkills. Только для внутренней проверки.","#F3F6F9","#476479",10,24)
}
{
  const {last,range,bar}=make("Сверка НХЛ",
    ["Хоккеист","NHL ID","Амплуа","Opening","Сила v3","Разница","Опора НХЛ","Личн. НХЛ","Личн. v3","Вбрасывания","rating_id"],
    [272,102,92,95,95,102,126,108,100,154,158],
    us.map(x=>[x.name,x.id.slice(3),x.position,+x.nhl_overall,+x.ps_overall,null,
       ({insufficient:"Малая",medium:"Средняя",low:"Низкая"})[x.nhl_confidence],+x.nhl_supported- +x.nhl_tentative,+x.ps_individual,
       x.position==="G"?"—":x.skill_source?"NHL-Opening":"PlayerSkills",x.rating_id]),"NhlRatings")
  bar(1,"  НХЛ     /     Сопоставление моделей на 1 августа 2026",title,"#FFFFFF",16,42,true)
  bar(2,"  Весь исследовательский реестр, включая проспектов и архивных хоккеистов. Наличие профиля не подтверждает регистрацию в клубе.","#EAF1F7",ink,11,30)
  bar(3,"  Общая сила и основные навыки взяты из PlayerSkills v3. Разница показывает, на сколько баллов эта оценка выше или ниже NHL-Opening-v3.","#FFFFFF",ink,11,26)
  bar(4,"  Вбрасывания взяты из NHL-Opening только для форвардов с достаточной выборкой и средней уверенностью. Эта замена не меняет общий рейтинг нападающего.","#EDF8F5",teal,11,27,true)
  bar(5,"  «Опора НХЛ» — уверенность в общем рейтинге NHL-Opening. В двух следующих столбцах указано число навыков с индивидуальной опорой. В NHL-Opening исключены особо слабые признаки.","#FFFFFF",ink,10,26)
  bar(6,"  F — нападающий, D — защитник, G — вратарь. У одного человека возможны разные игровые ID. Ключ rating_id связывает одинаковые профили между лигами.","#FFFFFF",ink,10,26)
  bar(7,"  Источники   /   NHL-Opening-v3 · PlayerProfileV3, SkillEvidence, SkillValidation. PlayerSkills v3 · OpeningProfiles и PlayerIdentity. Только для внутренней проверки.","#F3F6F9","#476479",10,24)
  range("F9:F"+last).formulas=us.map((x,i)=>["=E"+(i+9)+"-D"+(i+9)])
  range("E9:E"+last).setNumberFormat("0.00")
  range("F9:F"+last).setNumberFormat("+0.00;-0.00;0.00")
  range("E9:F"+last).format.font={name:"Calibri",size:11,color:teal,bold:true}
}
for(const [i,sheet] of ["КХЛ и ВХЛ","Сверка НХЛ"].entries()){
  const png=await book.render({sheetName:sheet,range:"A1:K15",scale:1,format:"png"})
  write(join(dir,"comparison"+i+".png"),new Uint8Array(await png.arrayBuffer()))
}
console.log((await book.inspect({kind:"region",sheetId:"КХЛ и ВХЛ",range:"A3:K5",maxChars:580})).ndjson)
await (await SpreadsheetFile.exportXlsx(book)).save(join(dest,"HockeyOffice-G341-Ratings.xlsx"))
