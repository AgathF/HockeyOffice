// Compare the published opening cohorts. Only aggregate counts go into the report.
import assert from "node:assert/strict";
import { readFileSync, writeFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
const here=dirname(fileURLToPath(import.meta.url));
const seeds=[42191,71473,99017,183221,284113,375019,74699,186581];
const sum=xs=>xs.reduce((a,b)=>a+b,0);
const mean=xs=>sum(xs)/xs.length;
const round=n=>+n.toFixed(8);
function collect(folder,prefix=""){
    const freq=new Map(), worlds=[];
    for(const seed of seeds){
        const rows=readFileSync(resolve(folder,prefix+seed+".log"),"utf8").replace(/^\uFEFF/,"").trimEnd().split(/\r?\n/);
        assert(rows.at(-1).startsWith("TIME 08/22/2026"));
        assert.equal(rows.filter(row=>row.startsWith("O|")).length,21);
        const ids=new Set(),pairs=new Set();
        for(const row of rows.filter(row=>row.startsWith("D|"))){
            const [_,day,buyer,kind,player]=row.split("|");
            if(+buyer<1 || +buyer>21 || !["обмен","переход","свободный агент"].includes(kind))continue;
            assert(player && !ids.has(player));
            freq.set(player,(freq.get(player)??0)+1);
            ids.add(player);
            pairs.add(buyer+"/"+player);
        }
        assert(ids.size>0);
        worlds.push({ids,pairs});
    }
    const cross=[];
    const overlap=(a,b)=>[...a].filter(v=>b.has(v)).length;
    for(let i=0;i<worlds.length;i++)for(let j=i+1;j<worlds.length;j++){
        const a=worlds[i],b=worlds[j];
        cross.push([a.ids.size,b.ids.size,overlap(a.ids,b.ids),overlap(a.pairs,b.pairs)]);
    }
    return {frequencies:[...freq.values()].sort((a,b)=>b-a),cross};
}
// Probability of missing all f occurrences in a uniformly drawn subset of k of n rows.
function expected(frequencies,k) {
    const n=sum(frequencies);
    assert(Number.isInteger(k) && k>=0 && k<=n);
    return sum(frequencies.map(f=>{
        if(f>n-k)return 1;
        let miss=1;
        for(let i=0;i<f;i++)miss*=(n-k-i)/(n-i);
        return 1-miss;
    }));
}
function stats({frequencies:f,cross}){
    assert.equal(cross.length,28);
    assert(f.every(n=>Number.isInteger(n) && n>=1 && n<=8));
    assert(cross.every(([a,b,c,d])=>d>=0 && d<=c && c<=Math.min(a,b)));
    assert.equal(sum(cross.map(([a,b])=>a+b)),7*sum(f));
    assert.equal(sum(cross.map(x=>x[2])),sum(f.map(n=>n*(n-1)/2)));
    const jac=index=>round(mean(cross.map(x=>x[index]/(x[0]+x[1]-x[index]))));
    return {rows:sum(f),unique:f.length,expected60:round(expected(f,60)),all8:f.filter(x=>x===8).length,
        samePlayer:jac(2),sameBuyerAndPlayer:jac(3)};
}
assert.equal(expected([1,1,1],2),2);
assert.equal(expected([3],1),1);
assert.equal(expected([2,1],0),0);
assert(Math.abs(expected([2,1],2)-5/3)<1e-10);
const [rc16,rc17,action]=process.argv.slice(2);
const path=resolve(here,"market-counts.json");
const read=()=>JSON.parse(readFileSync(path,"utf8"));
const data=rc16?{rc16:collect(rc16,"base"),rc17:collect(rc17)}:read();
const metrics={rc16:stats(data.rc16),rc17:stats(data.rc17)};
assert.deepEqual([metrics.rc16.rows,metrics.rc16.unique,metrics.rc16.all8],[60,15,3]);
assert.deepEqual([metrics.rc17.rows,metrics.rc17.unique,metrics.rc17.all8],[83,22,2]);
if(action==="--write")writeFileSync(path,JSON.stringify(data,null,2).replace(/\[\s+(\d+),\s+(\d+),\s+(\d+),\s+(\d+)\s+\]/g,"[$1, $2, $3, $4]")+"\n");
else if(rc16)assert.deepEqual(data,read());
console.table(metrics);
console.log(rc16?"PASS two sets of eight local logs":"PASS public counts, 28 pairs per cohort and analytic examples");
