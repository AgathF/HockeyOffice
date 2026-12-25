// Club AI v1. Offline analysis. Node 20+, built-ins only.
import assert from "node:assert/strict";
import { readFileSync, writeFileSync } from "node:fs";
import { createHash } from "node:crypto";
import { resolve, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const seasons = [2023, 2024, 2025];
const clubs = [23, 23, 22];
const sizes = [782, 782, 748];
// Number of club games played before the original head coach stopped leading matches.
// Documentation links for these changes are listed in README.md. Includes interim successors.
const exits = {
    2023: {"Витязь":13,"Трактор":15,"Барыс":15,"Сибирь":40},
    2024: {"Лада":24,"Амур":20,"Авангард":31,"Барыс":7},
};
const keys = "year;club;coach68;streak5;low7;either;kind;next6;strict;adjusted;adjusted6;first18;next18;exitAfter;streakAtExit;last10AtExit;windows6;windows7".split(";");
const order = (x,y) => x < y ? -1 : x > y ? 1 : 0;
const sum = a => a.reduce((x,y) => x + y, 0);
const read = f => readFileSync(f,"utf8").replace(/^\uFEFF/,"").replace(/\r/g,"").trimEnd();
const lines = f => read(f).split("\n").map(x => x.split(";"));
const encode = rows => [keys.join(";"), ...rows.map(r => keys.map(k=>r[k]??"").join(";"))].join("\n");
const sha = s => createHash("sha256").update(s).digest("hex");

// Team points per game. 2 = win, 1 = overtime/shootout loss, 0 = regulation loss.
// Only the first crossing is used. Do not select on recovery or playoff entry.
function first(points, streak = 5, maxPoints = 7, earliest = 1) {
    let a = 0, b = 0;
    for (let i=earliest; i<=points.length; i++) {
        if (!a && i>=streak && points.slice(i-streak,i).every(p=>p<2)) a=i;
        if (!b && i>=10 && sum(points.slice(i-10,i))<=maxPoints) b=i;
    }
    const hit = a && b ? Math.min(a,b) : a || b;
    return {a, b, hit, kind: !hit ? "-" : a===b ? "both" : hit===a ? "streak" : "points",
        next: hit && hit+6<=points.length ? sum(points.slice(hit,hit+6)) : null};
}
function windows(points, cutoff) {
    let count=0;
    for(let i=6;i<=points.length;i++) if(sum(points.slice(i-6,i))>=cutoff) count++;
    return count;
}
function selftest() {
    assert.equal(windows([0,2,2,2,0,0,2],7),1);
    assert.equal(windows(Array(68).fill(1),6),63);
    assert.equal(windows(Array(68).fill(1),7),0);
    assert.equal(first([1,0,1,1]).hit,0);
    assert.deepEqual(first([1,1,1,1,1,2,2,2,2,2,2]),{a:5,b:0,hit:5,kind:"streak",next:12});
    assert.equal(first([2,0,0,2,0,0,2,0,0,1]).hit,10);
    assert.equal(first([2,0,0,2,0,0,2,0,0,2]).hit,0);
    assert.equal(first([2,0,0,1,2,0,0,0,1,1]).kind,"both");
    assert.equal(first([0,0,0,0,0,0,0,0,0,0]).next,null);
    assert.equal(first(Array(11).fill(0)).next,0);
    assert.equal(first(Array(20).fill(0),5,7,18).hit,18);
    assert.equal(first(Array(68).fill(2)).hit,0);
}
function reduceSeason(year, games, checks) {
    const n=seasons.indexOf(year);
    assert.equal(games.length,sizes[n]);
    assert.equal(checks.length,clubs[n]);
    const sorted=games.slice().sort((x,y)=>order(x.join(";"),y.join(";")));
    const rows = new Map(checks.map(([y,t,p,c])=>[t, {year,club:t,points:Number(p),coach68:c,onIce:[],adjusted:[],dates:[]}]));
    assert.equal(rows.size,clubs[n]);
    const adjustedDates=[];
    for (const game of sorted) {
        const [date,h,a,gh,ga,finish]=game;
        assert.equal(game.length,6);
        assert.equal(new Date(date).toISOString().slice(0,10),date);
        assert(date>=year+"-09-01" && date<(year+1)+"-04-01");
        assert(h!==a && rows.has(h) && rows.has(a),h+" / "+a);
        assert(/^\d+$/.test(gh) && /^\d+$/.test(ga) && +gh!==+ga);
        assert(["60","ОТ","Б"].includes(finish));
        if (finish!=="60") assert.equal(Math.abs(+gh- +ga),1);
        const changed = year===2023 && ["2023-09-04","2023-09-07"].includes(date)
            && [h,a].includes("Сибирь") && [h,a].includes("Барыс");
        if (changed) adjustedDates.push(date);
        for (const [t,won] of [[h,+gh>+ga],[a,+ga>+gh]]) {
            const row=rows.get(t);
            assert(!row.dates.includes(date),date+" duplicate "+t);
            row.dates.push(date);
            const pts=won?2:finish==="60"?0:1;
            row.onIce.push(pts);
            if(changed) assert.equal(pts,t==="Барыс"?1:2);
            row.adjusted.push(changed ? (t==="Барыс"?2:0) : pts);
        }
    }
    assert.equal(adjustedDates.length,year===2023?2:0);
    const digest=sha(sorted.map(x=>x.join(";")).join("\n")+"\n");
    const result=[];
    for (const {club,coach68,points,onIce,adjusted,dates} of rows.values()) {
        assert.equal(onIce.length,68);
        assert.equal(sum(adjusted),points,year+" "+club);
        const normal=first(onIce), strict=first(onIce,6,6), alt=first(adjusted), late=first(onIce,5,7,18);
        const exitAfter=exits[year]?.[club]??null;
        const before=exitAfter?onIce.slice(0,exitAfter):[];
        const streakAtExit=exitAfter?exitAfter-1-before.lastIndexOf(2):null;
        const last10AtExit=exitAfter>=10?sum(before.slice(-10)):null;
        result.push({year,club,coach68,streak5:normal.a,low7:normal.b,either:normal.hit,kind:normal.kind,next6:normal.next,
            strict:strict.hit,adjusted:alt.hit,adjusted6:alt.next,first18:late.hit,next18:late.next,
            exitAfter,streakAtExit,last10AtExit,windows6:windows(onIce,6),windows7:windows(onIce,7)});
        if(process.argv.includes("--detail")) {
            console.log(year,club,"first",normal.hit,dates[normal.hit-1],normal.kind,normal.next);
            for (const [y,t,d] of [[2025,"Динамо М","2025-11-17"],[2024,"Лада","2024-11-15"],
                [2024,"Авангард","2024-12-04"],[2024,"Барыс","2024-09-24"]]) {
                if(year===y && club===t){
                    const count=dates.filter(x=>x<d).length;
                    const run=onIce.slice(0,count);
                    console.log("CASE",club,d,count,sum(run),run.slice(-10).join(","),sum(run.slice(-10)),run.slice(-5).every(p=>p<2));
                }
            }
        }
    }
    result.sort((a,b)=>order(a.club,b.club));
    return {digest, result};
}

function summarize(rows) {
    const report=[];
    for(const [sample,rs] of [...seasons.map(y=>[String(y),rows.filter(x=>+x.year===y)]),
        ["all",rows],["coach68",rows.filter(x=>x.coach68==="1")]]) {
        const cnt=f=>rs.filter(f).length;
        const val=(x,k)=>x[k]!=="" && x[k]!=null;
        const hits=k=>cnt(x=>+x[k]>0);
        const recover=(k,n)=>cnt(x=>val(x,k)&& +x[k]>=n);
        const complete=rs.filter(x=>val(x,"next6"));
        report.push({sample,teams:rs.length,streak:hits("streak5"),low:hits("low7"),either:hits("either"),
            before18:cnt(x=>+x.either>0&&+x.either<18),before24:cnt(x=>+x.either>0&&+x.either<24),
            follow:recover("next6",0),six:recover("next6",6),seven:recover("next6",7),
            windows:complete.length*63,sixBase:sum(complete.map(x=>+x.windows6)),sevenBase:sum(complete.map(x=>+x.windows7)),
            strict:hits("strict"),changed:cnt(x=>+x.either!==+x.adjusted || x.next6!==x.adjusted6),
            after18:hits("first18"),follow18:recover("next18",0),six18:recover("next18",6)});
    }
    return report;
}
selftest();
const [input,...options]=process.argv.slice(2);
const published=resolve(here,"club-seasons.csv");
let rows;
if(input) {
    const checks=lines(resolve(input,"check.csv"));
    assert.equal(checks.length,68);
    rows=[];
    const digests={};
    for (const year of seasons) {
        const games=lines(resolve(input,year+".csv"));
        const teams=checks.filter(q=>+q[0]===year);
        const data=reduceSeason(year,games,teams);
        if (!options.includes("--detail")) assert.deepEqual(reduceSeason(year,games.reverse(),teams).result,data.result);
        rows.push(...data.result);
        digests[year]=data.digest;
    }
    const hashes=resolve(here,"inputs.json");
    if(options.includes("--write")) {
        writeFileSync(published,encode(rows)+"\n");
        writeFileSync(hashes,JSON.stringify(digests,null,2)+"\n");
    } else {
        assert.deepEqual(digests,JSON.parse(read(hashes)));
        assert.equal(encode(rows),read(published));
    }
} else {
    const [names,...body]=lines(published);
    assert.deepEqual(names,keys);
    rows=body.map(line=>Object.fromEntries(keys.map((k,i)=>[k,line[i]])));
}
for(const year of seasons) {
    const teams=rows.filter(x=>+x.year===year);
    assert.equal(teams.length,clubs[seasons.indexOf(year)]);
    assert.equal(new Set(teams.map(x=>x.club)).size,teams.length);
    assert.equal(teams.filter(x=>x.coach68==="1").length,year===2025?0:19);
    for(const r of teams) {
        assert(year===2025?r.coach68==="":["1","0"].includes(r.coach68));
        assert.equal(+r.exitAfter, exits[year]?.[r.club]??0);
        assert(Number.isInteger(+r.windows6) && Number.isInteger(+r.windows7));
        assert(+r.windows7>=0 && +r.windows7<=+r.windows6 && +r.windows6<=63);
        assert.equal(r.coach68==="0",+r.exitAfter>0);
        for(const k of ["streak5","low7","either","strict","adjusted","first18"])
            assert(Number.isInteger(+r[k]) && +r[k]>=0 && +r[k]<=68);
        const firstHit=Math.min(+r.streak5||99,+r.low7||99);
        assert.equal(+r.either,firstHit===99?0:firstHit);
        assert.equal(r.kind, !+r.either?"-":+r.streak5===+r.low7?"both":+r.streak5===+r.either?"streak":"points");
        assert(!+r.strict || +r.strict>=+r.either && +r.either>0);
        assert(!+r.first18 || +r.first18>=18);
        for(const [hit,next] of [["either","next6"],["first18","next18"],["adjusted","adjusted6"]]){
            assert.equal(r[next]!=null && r[next]!=="",+r[hit]>0 && +r[hit]<=62);
            if(r[next]!==null && r[next]!=="") assert(Number.isInteger(+r[next]) && +r[next]>=0 && +r[next]<=12);
        }
    }
}
const summary=summarize(rows);
console.table(summary);
const changes=rows.filter(x=>+x.exitAfter>0);
const before24=changes.filter(x=>+x.exitAfter<24).length;
const signal=changes.filter(x=>+x.streakAtExit>=5 || +x.exitAfter>=10 && +x.last10AtExit<=7).length;
const during=changes.filter(x=>+x.either>0 && +x.either<=+x.exitAfter).length;
assert.deepEqual([changes.length,before24,signal,during],[8,5,3,6]);
console.log("First coach changes",changes.length,"before 24",before24,"result signal at departure",signal,"during first tenure",during);
if(!options.includes("--write"))assert.deepEqual(summary,JSON.parse(read(resolve(here,"summary.json"))));
else writeFileSync(resolve(here,"summary.json"),JSON.stringify(summary,null,2)+"\n");
console.log(input?"PASS 2312 games, 68 standings totals, episodes and summary":"PASS synthetic checks, 68 club-seasons and summary (aggregates only)");
