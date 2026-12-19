/**
 * Generate an anonymous draft prior from existing local NHL-Opening v3 and
 * PlayerSkills 5.1 parquet snapshots. The game compiles only DraftWeights84.cs.
 * With no arguments this script verifies the committed aggregate and C#.
 */
import assert from "node:assert/strict";
import {createHash} from "node:crypto";
import {readFileSync,writeFileSync,mkdirSync} from "node:fs";
import {join,resolve,dirname} from "node:path";
import {fileURLToPath,pathToFileURL} from "node:url";
import {createRequire} from "node:module";
import {zstdCompressSync,zstdDecompressSync} from "node:zlib";

const root=resolve(dirname(fileURLToPath(import.meta.url)),"..");
const args=process.argv.slice(2);
assert(args.length===0 || (args[0]==="--build" && args.length===3),
       "node tools/DraftWeights84.mjs [--build NHL-Opening-v3 skills5/local/parquet]");
const require=createRequire(join(resolve(process.env.HO_PARQUET_DEPS||root),"package.json"));
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(require.resolve("hyparquet")));
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(require.resolve("hyparquet-writer")));
const aggregate=join(root,"research","g84","DraftWeights84.parquet");
const source=join(root,"DraftWeights84.cs");
const cutoff="2026-08-01";
const sha=bytes=>createHash("sha256").update(bytes).digest("hex");
const sum=values=>values.reduce((a,b)=>a+b,0);
const roles=["F","D","G"];
const positions=["C","L","R","D","G"];
const ages=[17,18,19,20,21];
const labels=["0","1-49","50-199","200+"];
const rounds=[1,2,3,4,5,6,7];
const samples=["p10","p50","p90"];
const nhlRevision="812124d529b0f6588c8912b027feb5b540139790";
const skillsRevision="de7601da82b420c93eae58d286f0cca9782f7704";
const inputs={};
async function read(path,tag,columns){
    const bytes=readFileSync(path);
    const file=bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength);
    const meta=parquetMetadata(file);
    const fields=Object.fromEntries(meta.key_value_metadata.map(x=>[x.key,x.value]));
    assert.equal(fields.snapshot||fields.opening_date,cutoff);
    if(tag) inputs[tag]=sha(bytes);
    else {
        assert(meta.row_groups.every(g=>g.columns.every(c=>c.meta_data.codec==="ZSTD")));
        assert.equal(fields.nhl_revision,nhlRevision);
        assert.equal(fields.skills_revision,skillsRevision);
        assert.equal(Object.keys(JSON.parse(fields.input_sha256)).length,5);
    }
    const rows=await parquetReadObjects({file,columns,compressors:{ZSTD:b=>zstdDecompressSync(b)}});
    assert.equal(rows.length,Number(meta.num_rows));
    return rows;
}
async function calculate(nhl,skills){
    const load=(path,columns)=>read(join(nhl,path+".parquet"),path,columns.split(" "));
    const draft=await load("normalized/Draft","year overall round nhl_id event_date birth_date position shoots_catches");
    const players=await load("normalized/Players","nhl_id nationality_reported");
    const styles=await load("game_ready_v3/PlayerProfileV3","role primary_tactic tactic_basis rating_confidence");
    const entry=await load("derived/DraftModelEntry","dimension bucket picks reached_7 p50gp_7 p200gp_7");
    const profiles=await read(join(skills,"Profiles51.parquet"),"Profiles51",["id","overall100"]);
    assert.equal(profiles.length,3760);
    assert.equal(players.length,2328);
    assert.equal(styles.length,2328);
    const nations=new Map(players.map(p=>[p.nhl_id,p.nationality_reported]));
    const level=new Map(profiles.map(p=>[p.id,Number(p.overall100)]));
    assert.equal(new Set(draft.map(p=>p.year+"-"+p.overall)).size,896);
    assert.equal(new Set(draft.map(p=>p.nhl_id)).size,895);
    assert.deepEqual([2023,2024,2025,2026].map(y=>draft.filter(d=>d.year===y).length),[224,225,224,223]);
    assert(!draft.some(d=>d.year===2026&&d.overall===63));
    for(const d of draft){
        assert(d.event_date.toISOString().slice(0,10)<cutoff);
        assert(level.has("nhl"+d.nhl_id)&&nations.has(d.nhl_id));
        assert(positions.includes(d.position)&&["R","L"].includes(d.shoots_catches));
        d.country=nations.get(d.nhl_id);
        d.role=["D","G"].includes(d.position)?d.position:"F";
        const born=d.birth_date.toISOString().slice(0,10);
        d.age=d.year-Number(born.slice(0,4))-Number(born.slice(5)>"09-15");
        assert(d.age>=18&&d.age<=21);
    }
    const rows=[];
    function append(dimension,group,bucket,count,denominator,unit,origin,period){
        assert(Number.isInteger(count)&&count>=0 && denominator>0);
        rows.push({dimension,group:String(group),bucket:String(bucket),count,denominator,unit,origin,period});
    }
    function counts(rows,key,group,keys,origin="Draft",period="2023-2026"){
        for(const k of keys) append(key,group,k,rows.filter(p=>p[key]===k).length,rows.length,"count",origin,period);
    }
    // A repeat selection counts twice in pick frequencies, once per attempt.
    const known=draft.filter(p=>p.country);
    assert.equal(known.length,894);
    counts(known,"country","all",[...new Set(known.map(p=>p.country))].sort(),"Draft+Players");
    counts(draft,"position","all",positions);
    for(const role of roles){
        const picks=draft.filter(p=>p.role===role);
        counts(picks,"age",role,ages);
        counts(picks,"shoots_catches",role,["L","R"]);
        const supported=styles.filter(p=>p.role===role && p.tactic_basis==="supported_projection" &&
                                      ["low","medium"].includes(p.rating_confidence));
        counts(supported,"primary_tactic",role,[...new Set(supported.map(p=>p.primary_tactic))].sort(),
               "PlayerProfileV3",cutoff);
    }
    for(const r of rounds){
        const row=entry.find(e=>e.dimension==="round" && e.bucket===String(r));
        // Recover integer counts from probabilities stored to five decimals.
        const recover=p=>{
            const n=Math.round(row.picks*p);
            assert(Math.abs(n/row.picks-p)<=0.0000051);
            return n;
        };
        const ge50=recover(row.p50gp_7), ge200=recover(row.p200gp_7);
        const bins=[row.picks-row.reached_7,row.reached_7-ge50,ge50-ge200,ge200];
        bins.forEach((v,i)=>append("games7",r,labels[i],v,row.picks,"count","DraftModelEntry","2008-2019"));
        const marks=draft.filter(d=>d.year===2026 && d.round===r)
            .map(d=>level.get("nhl"+d.nhl_id)).sort((a,b)=>a-b);
        [0.1,0.5,0.9].forEach((q,i)=>{
            const index=q*(marks.length-1),lo=Math.floor(index),high=Math.ceil(index);
            const value=Math.round(marks[lo]+(index-lo)*(marks[high]-marks[lo]));
            append("scale100",r,samples[i],value,marks.length,"score_x100","Draft+Profiles51","2026");
        });
    }
    return rows;
}
function serialize(rows){
    const columns=Object.keys(rows[0]).map(name=>({
        name,data:rows.map(r=>r[name]),type:typeof rows[0][name]==="number"?"INT32":"STRING",nullable:false
    }));
    const metadata={snapshot:cutoff,nhl_revision:nhlRevision,skills_revision:skillsRevision,
        input_sha256:JSON.stringify(inputs),sources:"docs/DraftWeights84.md",
        modern_coverage:"896 picks / 895 people / 894 reported countries",
        age_convention:"completed years on 15 September of draft year"};
    const bytes=Buffer.from(parquetWriteBuffer({
        schema:schemaFromColumnData({columnData:columns}),
        columnData:columns.map(({name,data})=>({name,data})),
        codec:"ZSTD",compressors:{ZSTD:b=>zstdCompressSync(b)},
        createdBy:"HockeyOffice G8.4 / hyparquet-writer",
        kvMetadata:Object.entries(metadata).map(([key,value])=>({key,value}))
    }));
    mkdirSync(dirname(aggregate),{recursive:true});
    writeFileSync(aggregate,bytes);
}
function report(rows){
    const block=(dimension,group="all")=>rows.filter(r=>r.dimension===dimension&&r.group===String(group));
    const weights=(dimension,group,keys)=>{
        const b=block(dimension,group);
        if(keys) assert.deepEqual(b.map(r=>r.bucket),keys.map(String));
        assert(b.length>0&&b.every(r=>r.denominator===b[0].denominator));
        const values=b.map(r=>r.count);
        if(dimension!=="scale100") assert.equal(sum(values),b[0].denominator);
        return values;
    };
    const countries=block("country").map(r=>r.bucket);
    assert(countries.every(s=>/^[A-Z]{3}$/.test(s)));
    const country=weights("country"), position=weights("position","all",positions);
    const age=roles.map(r=>weights("age",r,ages));
    const right=roles.map((r,i)=>{
        const side=weights("shoots_catches",r,["L","R"]);
        assert.equal(sum(side),sum(age[i]));
        return Math.round(10000*side[1]/sum(side));
    });
    const styles=roles.map(r=>block("primary_tactic",r).map(x=>x.bucket));
    const style=roles.map(r=>weights("primary_tactic",r));
    const quality=rounds.map(r=>weights("games7",r,labels));
    const scale=rounds.map(r=>weights("scale100",r,samples));
    assert.deepEqual(position,[240,122,139,289,106]);
    assert.equal(sum(country),894);
    assert.deepEqual(age.map(sum),[501,289,106]);
    assert(age.every(row=>row[0]===0));
    assert.equal(sum(quality.flat()),2546);
    assert.equal(sum(quality.map(b=>b[0])),1280);
    assert(scale.every(v=>v[0]<=v[1]&&v[1]<=v[2]&&v[0]>=100&&v[2]<=9900));
    assert(style.flat().every(x=>x>0)&&styles.flat().every(s=>/^[a-zA-Z]+$/.test(s)));
    const arr=v=>"{ "+v.map(x=>JSON.stringify(x)).join(", ")+" }";
    const emit=(type,name,v)=>"        internal static readonly "+type+"[] "+name+" = "+arr(v)+";";
    const grid=(type,name,values)=>"        internal static readonly "+type+"[][] "+name+" = {\n"+
        values.map(v=>"            new "+type+"[] "+arr(v)).join(",\n")+"\n        };";
    return [
        "// Generated by tools/DraftWeights84.mjs. See docs/DraftWeights84.md.",
        "namespace HockeyOffice","{","    internal static class DraftWeights84","    {",
        emit("string","Countries",countries),emit("int","Country",country),
        "        // C, L, R, D, G.", emit("int","Position",position),
        "        // Rows F, D, G. Age columns 17..21 on 15 September. Right in basis points.",
        grid("int","Age",age),emit("int","Right",right),grid("string","Styles",styles),grid("int","Style",style),
        "        // Rows 1..7. Games over seven seasons: 0, 1..49, 50..199, 200+.",
        grid("int","Quality",quality),
        "        // P10, P50, P90 of opening strength x 100 by 2026 draft round.",
        grid("int","Scale100",scale),"    }","}",""
    ].join("\n");
}
if(args.length){
    const original=await calculate(args[1],args[2]);
    report(original);
    serialize(original);
    const checked=await read(aggregate);
    assert.deepEqual(checked,original);
    writeFileSync(source,report(checked));
}
const rows=await read(aggregate);
assert.equal(readFileSync(source,"utf8").replaceAll("\r\n","\n"),report(rows));
console.log("DraftWeights84 OK",rows.length,"rows, ZSTD, aggregate SHA-256",sha(readFileSync(aggregate)));
