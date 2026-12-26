// Summarise only sealed calendar years. Keep source logs, individual deals and saves private.
import {readFileSync,writeFileSync,existsSync,mkdirSync,statSync} from "node:fs"
import {join,dirname} from "node:path"
import {fileURLToPath} from "node:url"
import assert from "node:assert/strict"
const root=process.argv[2]||"artifacts/four",dest=process.argv[3]||"artifacts/results"
const lines=f=>readFileSync(f,"utf8").replace(/^\uFEFF/,"").trim().split(/\r?\n/)
const runs=lines(join(dirname(fileURLToPath(import.meta.url)),"runs.csv")).slice(1)
const sum=arr=>arr.reduce((s,n)=>s+(+n),0)
const q=(xs,f)=>xs.slice().sort((a,b)=>a-b)[Math.ceil(xs.length*f)-1]
const results=[],risks=[],funds=[],admissions=[],status=[],failures=[]
const boundary=[0,365,731,1096,1461]
const yes=s=>s==="True"
const codes=["K","V","N","M"]
for(const row of runs){
 const [id,seed,team,dynamic]=row.split(","),folder=join(root,id)
 const csv=file=>lines(join(folder,file)).map(r=>r.split(";"))
 const log=lines(join(folder,"run.log"))
 const saves=log.filter(r=>r.startsWith("SAVE ")).map(r=>r.split(" ").slice(1).map(Number))
 const days=csv("days.csv").slice(1).map(r=>r.map(Number))
 const updates=csv("changes.csv").slice(1)
 const cohort=new Map()
 const total=days.at(-1)[0]
 assert(days.every(([day],i)=>i===day))
 const finished=log.includes("PASS 1461")
 const extra=join(folder,"next.log")
 const followup=existsSync(extra)&&lines(extra).some(s=>s.startsWith("PASS next ")&&s.includes("day=1462 "))
 assert.equal(new Set(saves.map(a=>a[0])).size,saves.length)
 status.push({id,total,finished,saves:saves.length,halt:log.some(s=>s.startsWith("FAIL")),followup})
 for(let i=1;i<=4;i++){
    const start=boundary[i-1],end=boundary[i],file="stats-"+end+".csv"
    if(!existsSync(join(folder,file)))break
    const year=2025+i,all=csv(file)
    const group=k=>all.filter(a=>a[0]===k)
    const [[,day,cyear,manager,name,random,dyn,full,kn,vn,pn]]=group("meta")
    assert.equal(+day,end)
    assert.equal(+cyear,year+1)
    assert(yes(full)&&random===seed&&yes(dyn)===(dynamic==="1"))
    assert.equal(+kn+(+vn)+(+pn),52)
    assert.equal(all.at(-1)[0],"finish")
    const clubs=new Map(group("club").map(c=>[c[1],c]))
    assert.equal(clubs.size,84)
    const data={id,year,manager:name,dynamic:+dynamic,kClubs:+kn,vClubs:+vn,paused:+pn}
    const faults=group("fault")
    for(const code of codes){
        const [,league,count,technical,regular,playoff,rt]=group("sport").find(r=>r[1]===code)
        assert(+count===(+regular)+(+playoff)&&+playoff>0)
        const schedule={K:34*kn,N:32*42,V:vn*(vn-1),M:918}
        assert.equal(+regular,schedule[code],id+" "+year+" regular "+league)
        data[code+"regular"]=+regular
        const z=faults.filter(a=>a[1]===code)
        assert.equal(z.length,+technical)
        data[code+"games"]=+count
        data[code+"tech"]=+technical
        data[code+"cupTech"]=+technical-rt
        if(league!=="M")data[code+"managed"]=z.filter(a=>a[8]===manager).length
    }
    const headers=group("headline")
    const counts=new Map()
    for(const [,code,d,stage,home,away,ga,gb,loser,note] of faults){
        const date=new Date(Date.UTC(2026,7,1+(+d))).toISOString().slice(0,10)
        const club=code==="M"?"M"+loser:clubs.get(loser)?.[2]||"both"
        const news=headers.filter(row=>row[1]===d&&row[2].includes("· "+club+" · ")).map(row=>row[2]).join(" ")
        const notes=news+" "+(note||"")
        const cause=code==="M"?"youth":code==="V"?([...new Set(notes.match(/Защитник|Нападающий|Вратарь/g))].join("/")||"roster"):
            ["лимит мест","потолок зарплат","пол зарплат","лимит договоров","заявка плей-офф","13–20 полевых","состав"].find(text=>notes.includes(text))||"other"
        const reason=cause==="13–20 полевых"?"численность заявки":cause
        const key=[code,club,reason].join("|")
        if(!counts.has(key))counts.set(key,{id,year,league:code,club,managed:+(code!=="M"&&loser===manager),cause:reason,games:0,playoff:0,dec20to28:0,first:date,last:date})
        const r=counts.get(key)
        r.games++
        if(+stage>(code==="K"||code==="N"?1:0))r.playoff++
        if(date.slice(5)>="12-20"&&date.slice(5)<="12-28")r.dec20to28++
        if(date<r.first)r.first=date
        if(date>r.last)r.last=date
    }
    failures.push(...counts.values())
    const ec=group("entry")
    data.supportRequests=ec.filter(a=>yes(a[5])).length
    data.approved=ec.filter(a=>yes(a[6])).length
    const ups=[...clubs.values()].filter(a=>a[3]==="V"&&a[4]==="K")
    data.promoted=ups.map(a=>a[2]).join(", ")
    if(ups.length>1 || ups.length>+dynamic)throw Error("promotion cap "+id)
    const wages=new Map(),stages=new Map()
    for(const [d,club,kind,value] of updates){
        if(+d<=start||+d>end)continue
        if(kind==="stage"){
            if(!stages.has(club))stages.set(club,[])
            stages.get(club).push(value)
        }else{
            if(!wages.has(club))wages.set(club,[])
            wages.get(club).push([+d,+value])
        }
    }
    for(const [t,a] of clubs){
        const [,slot,club,league,next,cash,debt,unpaid,phase]=a
        const loss=faults.filter(z=>z[1]!=="M"&&(z[8]===slot||z[8]==="-1"&&[z[4],z[5]].includes(slot)))
        const events=wages.get(t)||[],phaseLog=stages.get(t)||[]
        let chain=0,longest=0,prev=-5
        for(const [d] of events){chain=d===prev+1?chain+1:1;longest=Math.max(longest,chain);prev=d}
        const scale=league==="N"?10:1
        if(loss.length||events.length||phaseLog.length||phase||league!==next||+unpaid>0||t==="50")
            risks.push({id,year,club,league,next,manager:+(slot===manager),technical:loss.length,unpaidDays:events.length,longest,currency:scale===10?"USD":"RUB",peakUnpaid:Math.max(0,...events.map(a=>a[1]))/scale,unpaid:unpaid/scale,bank:debt/scale,cash:cash/scale,phaseLog:phaseLog.join("/"),phase})
    }
    const affected=risks.filter(a=>a.id===id && a.year===year)
    data.longDebt=affected.filter(a=>a.longest>=30).length
    data.workout=affected.filter(a=>a.phaseLog.includes("Workout")).length
    data.newPauses=affected.filter(a=>a.next==="P"&&a.league!=="P").length
    data.demoted=affected.filter(a=>a.next==="V"&&a.league==="K").length
    data.returns=affected.filter(a=>a.next!=="P"&&a.league==="P").length
    for(const [,t,issued,entry,amount,paid,late] of group("fund")){
        funds.push({id,year,club:clubs.get(t)[2],day:+issued,entry:+yes(entry),amount:+amount,paid:+paid,dueUnpaid:+late})
    }
    for(const [,t,index,offered,ready,asked,approved,decision,why,reason] of ec){
        if(!yes(asked)&&!yes(approved))continue
        admissions.push({id,year,club:clubs.get(t)[2],index:+(+index).toFixed(2),approved:+yes(approved),decision,reason:why||reason})
    }
    const events=group("market")
    for(const [field,kinds] of Object.entries({renewals:["продление"],trades:["обмен","Обмен НХЛ"],sales:["переход"],free:["свободный агент"]}))
        data[field]=sum(events.filter(a=>kinds.includes(a[1])).map(a=>a[3]))
    for(const [,ord,gp] of group("alumnus"))cohort.set(ord,(cohort.get(ord)||0)+(+gp))
    const [opening,retired,youth,retirements,pensions,graduates,certified,staffMoves,heads,freeAgents,free2,retiredHired]=group("people")[0].slice(1).map(Number)
    const khl=[...cohort.values()]
    Object.assign(data,{opening,adult:cohort.size,khl:khl.filter(n=>n>0).length,khl20:khl.filter(n=>n>=20).length,retired,youth,retirements,pensions,graduates,certified,staffMoves,heads,freeAgents,free2,retiredHired})
    assert.equal(opening,1040)
    assert(data.khl20<=data.khl && data.khl<=data.adult && data.adult<=opening)
    if(i>1){
        const prev=results.at(-1)
        assert(prev.id===id&&prev.year===year-1)
        assert.equal(prev.paused+prev.newPauses-prev.returns,data.paused)
        assert.equal(prev.kClubs+Number(!!prev.promoted)-prev.demoted,data.kClubs)
    }
    const timings=days.filter(([d])=>d>start&&d<=end).map(a=>a[2])
    assert.equal(timings.length,end-start)
    const [,bytes,writeMs,readMs,ws,peak]=saves.find(a=>a[0]===end)
    assert.equal(statSync(join(folder,end+".xml")).size,bytes)
    Object.assign(data,{days:timings.length,avgMs:Math.round(sum(timings)/timings.length),p50Ms:Math.round(q(timings,.5)),p95Ms:Math.round(q(timings,.95)),augustMs:Math.round(timings.at(-1)),bytes,writeMs,readMs,ws,peak})
    results.push(data)
 }
}
mkdirSync(dest,{recursive:true})
for(const [file,table] of Object.entries({years:results,clubs:risks,loans:funds,support:admissions,technical:failures,status})){
 if(!table.length)continue
 const keys=Object.keys(table[0])
 const esc=s=>/[",\n]/.test(String(s))?'"'+String(s).replaceAll('"','""')+'"':String(s)
 writeFileSync(join(dest,file+".csv"),[keys.join(","),...table.map(r=>keys.map(k=>esc(r[k])).join(","))].join("\n")+"\n")
}
console.log("Worlds",status.map(r=>r.id+"="+r.total+(r.halt?"!":"")).join(" "),sum(status.map(r=>r.saves)),"saves")
const stats=rows=>Object.fromEntries(["Kgames","Ktech","Kmanaged","Vgames","Vtech","Vmanaged","Ngames","Ntech","Nmanaged","Mgames","Mtech","longDebt","workout","newPauses","returns","demoted","supportRequests","approved"].map(k=>[k,sum(rows.map(r=>r[k]))]))
console.table([...new Set(results.map(r=>r.year))].map(year=>{const rows=results.filter(a=>a.year===year);return {year,n:rows.length,...stats(rows)}}))
console.log(results.length,"seasons",stats(results))
if(process.argv.includes("--complete")){
 assert.equal(results.length,36)
 assert(status.every(r=>r.finished&&r.total===1461&&!r.halt&&r.followup&&r.saves===25))
}
