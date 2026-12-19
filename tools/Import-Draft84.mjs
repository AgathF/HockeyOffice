import assert from "node:assert/strict";
import {createHash} from "node:crypto";
import {mkdirSync,readFileSync,writeFileSync} from "node:fs";
import {join,resolve,dirname} from "node:path";
import {fileURLToPath} from "node:url";
import {gunzipSync,gzipSync} from "node:zlib";

// Manual preparation for the host only. No dependencies outside Node, no downloads.
const root=resolve(dirname(fileURLToPath(import.meta.url)),"..");
const db=resolve(process.argv[2]||join(root,"..","Research-NHL-v3","research","nhl","local","NHL-Opening-v3"));
const g3=resolve(process.argv[3]||join(root,"..","Research-G3"));
const manifest=JSON.parse(readFileSync(join(db,"manifest.json"),"utf8").replace(/^\uFEFF/,""));
const cutoff="2026-08-01";
assert.equal(manifest.package,"NHL-Opening-v3");
assert.equal(manifest.schema_version,"3.0.0");
assert.equal(manifest.cutoff,cutoff);
assert.equal(manifest.automatic_import,false);

const sha=bytes=>createHash("sha256").update(bytes).digest("hex");
function csv(file,expected,separator,fields){
    const raw=readFileSync(file);
    assert.equal(sha(raw),expected,"Unexpected input digest for "+file);
    const text=raw.toString("utf8").replace(/^\uFEFF/,"");
    const result=[];
    let keys,row=[],field="",quoted=false;
    for(let i=0;i<=text.length;i++){
        const c=text[i]??"\n";
        if(c==='"'&&(quoted||!field.length)){
            if(quoted && text[i+1]==='"'){field+='"'; i++;}
            else quoted=!quoted;
        }else if(!quoted && (c===separator || c==="\n" || c==="\r")){
            if(c!==separator&&!row.length&&!field)continue;
            row.push(field);field="";
            if(c===separator)continue;
            if(!keys){
                keys=row;
                assert(fields.every(k=>keys.includes(k)),"Missing columns in "+file);
            }else{
                assert.equal(row.length,keys.length);
                result.push(Object.fromEntries(fields.map(k=>[k,row[keys.indexOf(k)]])));
            }
            row=[];
        }else field+=c;
    }
    assert(!quoted);
    return result;
}
function table(name,fields){
    const meta=manifest.tables.find(t=>t.name===name);
    const rows=csv(join(db,"exports","csv",name+".csv"),meta.csv_sha256,";",fields.split(" "));
    assert.equal(rows.length,meta.rows);
    return rows;
}
function index(rows,key="nhl_id"){
    const byId=new Map(rows.map(d=>[d[key],d]));
    assert.equal(byId.size,rows.length);
    return byId;
}
function date(v){
    assert(/^\d{4}-\d{2}-\d{2}$/.test(v)&&v<=cutoff);
    assert.equal(new Date(v+"T00:00:00Z").toISOString().slice(0,10),v);
    return v;
}
// Project G3 collected these dates after opening. Only the immutable date of
// birth and identity blocks are used, never a later roster, result or contract.
const birthRows=csv(join(g3,"players.csv"),
    "8b2ac808888c1b7966622c6c4ff0a994934ac3cc9df7b6edc4632cc2fb4d5fab",",",
    ["player_id","birth_source_raw","birth_url","import_status"]);
const flags=csv(join(g3,"identity-links.csv"),
    "3f1d799957400285a796c0cbb3e76e182176d5c8a9ba813eed4162b453677968",",",
    ["player_id","possible_same_player"]);
const local=index(birthRows,"player_id");
assert.equal(local.size,2496);
for(const row of birthRows){
    assert(row.birth_url);
    row.birth=date(row.birth_source_raw.split(".").reverse().join("-"));
}
const blocked=new Set();
for(const link of flags){
    const a=local.get(link.player_id),b=local.get(link.possible_same_player);
    assert(a&&b&&a.birth===b.birth);
    if(a.player_id.startsWith("mhl"))blocked.add(a.player_id);
}
assert.equal(blocked.size,4);
const byPerson=index(table("Players","nhl_id birth_date draft_year draft_round draft_pick draft_club"));
const byLocal=index(table("PlayerIdentities","nhl_id existing_id status"));
const access=index(table("PlayerAvailability","nhl_id as_of rights_owner"));
const rights=index(table("AugustRights","nhl_id as_of rights_owner rights_basis review_club rights_event_date last_trade_to last_trade_date draft_date"));
const club=new Set(table("CareerReadiness","club").map(x=>x.club));
assert.equal(club.size,32);
assert.equal(byPerson.size,2328);
const history=table("Draft","nhl_id year overall round club event_date birth_date");
assert.equal(history.length,896);
assert.equal(new Set(history.map(p=>p.year+"-"+p.overall)).size,896);
assert.equal(history.filter(d=>d.year==="2026").length,223);
assert(!history.some(d=>d.year==="2026"&&d.overall==="63"));
const attempts=new Map();
for(const d of history){
    assert.equal(date(d.event_date).slice(0,4),d.year);
    assert.equal(date(d.birth_date),byPerson.get(d.nhl_id).birth_date);
    if(!attempts.has(d.nhl_id))attempts.set(d.nhl_id,[]);
    attempts.get(d.nhl_id).push(d);
}
assert.equal(attempts.size,895);
const source=["G84\t1\t2026-08-01\thost-only"];
function row(fields){
    assert.equal(fields.length,13);
    for(const f of fields)assert(typeof f==="string"&&/^[a-zA-Z0-9._-]*$/.test(f));
    source.push(fields.join("\t"));
}
const seen=new Set(),counts={};
for(const [id,p] of byPerson){
    assert(/^\d+$/.test(id));
    const key=byLocal.get(id),a=access.get(id),r=rights.get(id);
    assert.equal(a.as_of,cutoff);
    assert.equal(a.rights_owner,r?.rights_owner||"");
    const linked=key.existing_id;
    if(linked){
        assert(key.status==="matched"&&local.has(linked)&&!seen.has(linked)&&!blocked.has(linked));
        assert.equal(local.get(linked).birth,p.birth_date);
        seen.add(linked);
    }
    const picks=(attempts.get(id)||[]).sort((a,b)=>a.year.localeCompare(b.year));
    assert(picks.length<=2);
    const last=picks.at(-1),prior=picks.at(-2);
    if(last){
        assert.equal(last.year,p.draft_year);
        assert.equal(last.round,p.draft_round);
        assert.equal(last.overall,p.draft_pick);
        assert.equal(last.club,p.draft_club);
    }else assert(!p.draft_year || p.draft_year<"2023");
    if(p.draft_year)assert(/^\d{4}$/.test(p.draft_year)&&p.draft_year<="2026"&&
        /^[1-7]$/.test(p.draft_round)&&/^\d+$/.test(p.draft_pick)&&/^[A-Z]{3}$/.test(p.draft_club));
    else assert(!p.draft_round&&!p.draft_pick&&!p.draft_club);
    if(r){
        assert.equal(r.as_of,cutoff);
        for(const v of [r.rights_event_date,r.last_trade_date,r.draft_date]) if(v)date(v);
        if(r.rights_owner)assert(club.has(r.rights_owner)&&["active_spc","qualifying_offer"].includes(r.rights_basis));
        if(r.review_club)assert(club.has(r.review_club));
        if(r.rights_basis.endsWith("_review"))assert(!r.rights_owner&&r.review_club&&last);
        if(r.rights_basis==="prior_trade_review")assert(r.last_trade_date && r.last_trade_to===r.review_club);
        counts[r.rights_basis]=(counts[r.rights_basis]||0)+1;
    }
    row([id,linked,date(p.birth_date),p.draft_year,p.draft_round,p.draft_pick,p.draft_club,
         r?.rights_owner||"",r?.review_club||"",r?.rights_basis||"",
         prior?.year||"",prior?.overall||"",prior?.club||""]);
}
assert.equal(seen.size,173);
assert.equal(counts.draft_review,609);
assert.equal(counts.prior_trade_review,7);
for(const [id,p] of local){
    if(seen.has(id))continue;
    const flag=blocked.has(id)?"pair_review":p.import_status==="HOLD"?"hold":"";
    row(["",id,p.birth,"","","","","","",flag,"","",""]);
}
assert.equal(source.length,4652);
const bytes=Buffer.from(source.join("\n")+"\n","utf8");
const out=join(root,"artifacts","Draft84.dat");
mkdirSync(dirname(out),{recursive:true});
writeFileSync(out,gzipSync(bytes,{level:9}));
const saved=readFileSync(out);
assert(gunzipSync(saved).equals(bytes));
console.log("Draft84.dat",source.length-1,"rows,",seen.size,"legacy links,",attempts.size,"recent draftees");
console.log("Host file SHA-256",sha(saved));
console.log("Uncompressed TSV SHA-256",sha(bytes));
console.log(counts);
