import {createRequire} from 'node:module'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {dirname,join} from 'node:path'
import fs from 'node:fs'

const req = createRequire(import.meta.url)
const {SpreadsheetFile, Workbook} = await import(pathToFileURL(req.resolve('@oai/artifact-tool')))
const base = dirname(fileURLToPath(import.meta.url))
const work = join(base,'../local/book')
const {pages, summary} = JSON.parse(fs.readFileSync(join(work,'views.json'),'utf8'))
const w = Workbook.create(), cover = w.worksheets.add('Обзор')
const white='#FFFFFF', ink='#142C45', blue='#1A466B', sea='#006B61', accent='#155E94'
const tint='#E7F1FA', mint='#DFF4EB', soft='#F1F6FA', smoke='#3C566A'
const fmt = (color=ink,bold=false,size=10,fill) => ({
  ...(fill? {fill}:{}), font:{name:'Arial',color,bold,size},verticalAlignment:'center',wrapText:true
})
function col(i) {
    return (i<26?'':col(Math.floor(i/26)-1))+String.fromCharCode(i%26+65)
}
function line(sheet,range,label,fill,color=ink,bold=false,height=24,size=10) {
    const r=sheet.getRange(range)
    r.merge()
    r.values=[[label]]
    r.format={...fmt(color,bold,size,fill),rowHeight:height,horizontalAlignment:'left'}
}
const head=(r,fill=blue,height=38)=>{
    r.format={...fmt(white,true,10,fill),horizontalAlignment:'center',rowHeight:height,
      borders:{insideVertical:{style:'thin', color:white}}}
}
const links=[{}], regions=[]
for (const [k,p] of pages.entries()) {
    const s=w.worksheets.add(p.name), r=addr=>s.getRange(addr), ln={A1:'#Обзор'}
    s.showGridLines=false
    s.tabColor=p.type==='source'?'#7993A5':p.type==='pair'?sea:blue
    const end=p.rows.length+4, last=col(p.cols.length-1)
    let cut=0, width=0
    while (cut<p.cols.length && width<132) width+=p.cols[cut++].width
    const right=col(cut-1)
    line(s,'A1:'+right+'1','  К обзору PlayerSkills v6',soft,accent,true,21)
    line(s,'A2:'+right+'2','  '+p.title,white,ink,true,31,15)
    line(s,'A3:'+right+'3','  '+p.note,white,smoke,false,34)
    r('A4:'+last+'4').values=[p.cols.map(c=>c.title)]
    for(let i=0;i<p.rows.length;i+=320) {
        const part=p.rows.slice(i,i+320).map((row,offset)=>row.map((v,j)=>{
          if (!v && v!==0) return null
          if(p.cols[j].kind==='link' && /^https?:\/\/\S+$/.test(v)){
            ln[col(j)+(i+offset+5)]=v
            return 'Ссылка'
          }
          if(typeof v==='string' && v.startsWith('=')) return "'"+v
          return v
        }))
        r('A'+(5+i)+':'+last+(4+i+part.length)).values=part
    }
    const t=s.tables.add('A4:'+last+end,true,'SkillsView'+(k+1))
    t.style='TableStyleLight9'
    t.showFilterButton=true
    head(r('A4:'+last+'4'),p.type==='pair'?sea:blue,p.headerHeight)
    r('A5:'+last+end).format={...fmt(),rowHeight:p.height}
    for(const [j,c] of p.cols.entries()){
        const a=col(j), b=r(a+'5:'+a+end)
        r(a+'4').format.columnWidth=c.width
        if(c.format) b.setNumberFormat(c.format)
        if(c.kind==='lead'){
            b.format.fill=mint
            b.format.font=fmt(sea,true).font
        }
        if(c.kind==='key'||c.kind==='link') b.format.font=fmt(c.kind==='link'?accent:blue,true).font
    }
    for (const [j,h] of p.heights.slice(0,6).entries()) if(h!==p.height) r('A'+(j+5)).format.rowHeight=h
    s.freezePanes.freezeRows(4)
    links.push(ln)
    regions.push([p.name,'A1:'+right+Math.min(8,end)])
    console.log('Sheet',p.name,p.rows.length,p.cols.length)
}
cover.showGridLines=false
cover.tabColor=ink
const r=a=>cover.getRange(a), row=(i,label,h=27,size=10,bold=false,fill=white,color=smoke)=>
  line(cover,'A'+i+':H'+i,'  '+label,fill,color,bold,h,size)
for(let j=0;j<8;j++)r(col(j)+'1').format.columnWidth=[22,16,16,17,17,18,18,17][j]
r('A1:H1').format.rowHeight=8
row(2,'HockeyOffice. Рейтинги PlayerSkills v6',33,16,true,white,ink)
row(3,'Срез до 1 августа 2026 года, 00:00 МСК. В отдельной базе 24 навыка у полевых и 17 у вратарей. Потенциал сохранён. Прогнозы не применялись.',31)
r('A4:H4').format.rowHeight=6
r('A5:H5').values=[['Лига','Игроков','Игроков с правками','Правок по данным','Объединено оценок','Из них сменили балл','Оценок с E','Из них без подтверждения']]
head(r('A5:H5'))
for (const [j,key] of ['КХЛ','ВХЛ','НХЛ'].entries()) {
    const i=6+j
    r('A'+i).values=[[key]]
    r('B'+i+':H'+i).formulas=[summary.leagueFormulas[j]]
    r('A'+i+':H'+i).format={...fmt(ink,false,11,j%2?soft:white),rowHeight:24}
}
r('A9').values=[['Всего']]
r('B9:H9').formulas=[Array.from('BCDEFGH',c=>'=SUM('+c+'6:'+c+'8)')]
r('A9:H9').format={...fmt(ink,true,11,tint),rowHeight:27}
r('B6:H9').setNumberFormat('#,##0')
row(10,'Правки считаются от сокращённой схемы. E означает подстановку в главном компоненте навыка, для игры руками — в обоих. В последнем столбце учтены только E без дополнительных внешних признаков.',36)
r('A11:H11').format.rowHeight=6
r('A12:H12').values=[['Сходство профилей','Всего пар','Ниже 1,5','Ниже 2','Ниже 2,5','Доля ниже 2,5','Новые ниже 2,5','Вышли за порог 2,5']]
head(r('A12:H12'),sea,34)
for (const [j,key] of summary.stages.entries()) {
    const i=j+13
    r('A'+i).values=[[key]]
    r('B'+i+':H'+i).formulas=[summary.pairFormulas[j]]
    r('A'+i+':H'+i).format={...fmt(ink,j===3,11,j===3?mint:j%2?soft:white),rowHeight:24}
}
r('B13:H16').setNumberFormat('#,##0')
r('F13:F16').setNumberFormat('0.000%')
row(17,'Сравниваем одни и те же пары в своей лиге и амплуа при разнице силы v5.1 до двух баллов. Близость означает схожую форму профиля. Переходы считаются от v5.1, один хоккеист может входить в несколько пар.',36)
row(18,'Разделы книги',24,11,true,white,ink)
for (const [j,p] of pages.entries()) {
    const i=Math.floor(j/4)+19, c=(j%4)*2, a=col(c)+i
    line(cover,a+':'+col(c+1)+i,'  '+p.name,(j+i)%2?tint:soft,accent,true,25,10)
    links[0][a]='#'+p.name
}
const bottom=19+Math.ceil(pages.length/4)
row(bottom,'Источник расчётов — PlayerSkills v5.1 с дополнениями PlayerSources v2.1 и исследования v6. Полные наблюдения и расчёты ролей доступны в Parquet. Ссылки на первоисточники приведены в реестре.',35)
regions.unshift(['Обзор','A1:H'+bottom])
fs.writeFileSync(join(work,'links.json'),JSON.stringify(links))
w.recalculate()
const check=await w.inspect({kind:'table',range:'Обзор!A5:H16',include:'values,formulas',tableMaxRows:12,tableMaxCols:8,maxChars:6500})
fs.writeFileSync(join(work,'overview.txt'),check.ndjson)
const errors=await w.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:20},summary:'formula check'})
console.log(errors.ndjson.slice(0,400))
for(const [sheetName,range] of regions){
    const preview=await w.render({sheetName,range,format:'png',scale:sheetName==='Обзор'?1:0.87})
    fs.writeFileSync(join(work,sheetName+'.png'),new Uint8Array(await preview.arrayBuffer()))
}
await (await SpreadsheetFile.exportXlsx(w)).save(join(work,'rendered.xlsx'))
