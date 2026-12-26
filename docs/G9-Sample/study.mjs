// G9.1. Node 22+, no packages, no network. Run from source root with verified host data.
// Only aggregated descriptive tables leave memory. No game files are modified.
import { readFileSync, mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';
import { createHash } from 'node:crypto';
import assert from 'node:assert/strict';
const [source = '.', data = 'artifacts', output = 'artifacts/g9-study'] = process.argv.slice(2);
mkdirSync(output, {recursive:true});
const sha = v => createHash('sha256').update(v).digest();
function pack(name, hash) {
    const b = readFileSync(join(data, name));
    assert.equal(sha(b).toString('hex'), hash, name);
    return b;
}
const nhl = pack('Nhl82.dat','5a07b43b7c1647bfc2130af990e7e7a87d9b536a414b86afb345cf465008cfdb');
const history = pack('History51.gz','32d4edcf96fa59ee5733e84c5d0405e0ddc36ab1450a373d4f04714e05247b1f');
const facts = pack('Skills61.gz','77c67f7aee6d1fd23746f98c490c7f5f2b9d69fff3f2e5909cb578f12b45b62f');
const opening = pack('OpeningRC8.dat','97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b');
const lines = b => b.toString().trim().split(/\r?\n/);
const table = s => lines(readFileSync(join(source,s+'.csv'))).slice(1).map(l => l.split(';'));
const fixed = v => Number.isFinite(v) ? +v.toFixed(3) : '';
const group = (a,f) => Object.entries(Object.groupBy(a,f)).sort(([k],[m])=> k<m?-1:k>m?1:0);
const pct = (n,N) => fixed(100*n/N);
const sum = a => a.reduce((x,v)=>x+v,0);
const count = (a,f) => a.filter(f).length;
function q(a,p) {
    if(!a.length)return NaN;
    const b=a.slice().sort((x,y)=>x-y), i=p*(a.length-1), f=i-Math.floor(i);
    return b[Math.floor(i)]*(1-f)+b[Math.ceil(i)]*f;
}
const quantiles = a => [.05,.5,.95].map(p=>fixed(q(a,p)));
function correlation(xs,ys) {
    const x=xs.map(v=>v-sum(xs)/xs.length), y=ys.map(v=>v-sum(ys)/ys.length);
    return fixed(sum(x.map((v,i)=>v*y[i])) / Math.sqrt(sum(x.map(v=>v*v))*sum(y.map(v=>v*v))));
}
function save(name,header,rows) {
    const fields=header.split(',');
    assert(rows.every(r=>r.length===fields.length && r.every(v=>v!==undefined && !String(v).includes(','))));
    writeFileSync(join(output,name+'.csv'), [header,...rows.map(a=>a.join(','))].join('\n')+'\n');
}
const ageBand = a => a<16?'U16':a<=17?'16-17':a<=20?'18-20':a<=24?'21-24':a<=29?'25-29':'30+';
const raw = lines(gunzipSync(history)).slice(1).map(l=>l.split('\t'));
const alias = new Map(raw.filter(x=>x[0]==='@').map(([,id,canon])=>[id,canon]));
const canonical = id => alias.get(id) ?? id;
const split = id => sha('G9|'+id)[0]<64?'holdout':'train';
const position = {'Нападающий':'F','Защитник':'D','Вратарь':'G'};
const profile = new Map();
// Read only source ID, role and year of birth. No estimates.
for(const l of lines(gunzipSync(facts)).slice(3)){
    const [,,key,role,birth]=l.split('|',5);
    profile.set(canonical(key),{role,birth:+birth});
}
for(const l of lines(opening).slice(1)) {
    const [id,key,dob] = l.split('|',3), p=profile.get(canonical(key));
    if(p)profile.set(canonical(id),{role:p.role,birth:dob ? +dob.slice(0,4):p.birth});
}
// Exclude potentially duplicated youth rows rather than asserting identity by name.
const matchKey=(name,birth)=>name.toLowerCase().replaceAll('ё','е')
    .replace(/\(\d{4}\)/g,'').replace(/\s+\p{L}\./gu,' ').trim().split(/[ -]+/).sort().join(' ')+' '+birth;
const seniors=new Set([...table('VhlReserve').map(([,name,,y])=>matchKey(name,y)),
    ...table('PlayerMeasurements').map(([key,name])=>matchKey(name,profile.get(canonical(key))?.birth))]);
const people=[], quality=[];
function include(league,src,rows) {
    const unique = new Set(rows.map(r=>r.key));
    assert.equal(rows.length,unique.size);
    for(const r of rows) {
        r.id=canonical(r.key);
        r.league=league;
        r.age=2026-r.birth;
        r.measured=!!(r.h && r.w);
        r.valid=r.measured && r.h>=150 && r.h<=220 && r.w>=45 && r.w<=145;
        r.known=!!(r.birth && r.role);
        if(r.known && !profile.has(r.id))profile.set(r.id,{role:r.role,birth:r.birth});
    }
    const missing=count(rows,r=>!r.measured), bad=count(rows,r=>r.measured&&!r.valid), unknown=count(rows,r=>!r.known);
    const duplicate=rows.length-new Set(rows.map(r=>r.id)).size;
    const use=rows.filter(r=>r.known && r.valid && !r.ambiguous);
    quality.push([src,league,rows.length,duplicate,missing,pct(missing,rows.length),bad,unknown,count(rows,r=>r.ambiguous),count(rows,r=>r.ambiguous && r.valid),use.length,
        count(use,r=>split(r.id)==='train'),count(use,r=>split(r.id)==='holdout'),
        rows[0].gp==null?'':count(rows,r=>r.gp>0)]);
    people.push(...use);
}
for(const [league,sourceName] of [['MHL','YouthFull'],['VHL','VhlReserve']]){
    include(league,sourceName, table(sourceName).map(([key,name,pos,y,,h,w,gp])=>({key,
        ambiguous:league==='MHL' && seniors.has(matchKey(name,y)),role:position[pos],birth:+y,h:+h,w:+w,gp:+gp})));
}
include('KHL','PlayerMeasurements',table('PlayerMeasurements').map(([key,,h,w])=>({key,...profile.get(canonical(key)),h:+h,w:+w})));
const camp=gunzipSync(nhl.subarray(40+nhl.readInt32LE(4))).toString().split('@Camp\n')[1].split('\n@')[0];
include('NHL','Nhl82.Camp',lines(camp).slice(1).map(l=>{
    const [key,,,pos,y,h,w]=l.split('\t',7);
    return {key:'nhl'+key,role:['L','R','C'].includes(pos)?'F':pos,birth:+y,h:+h,w:+w};
}));
save('coverage','source,league,rows,duplicate_id,missing_hw,missing_hw_pct,implausible,unknown_role_or_year,possible_senior,possible_senior_measured,used,train,holdout,games25_positive',quality);
assert.equal(new Set(people.map(r=>r.league+'|'+r.id)).size,people.length);
const overlap=group(people,r=>r.id).filter(([,v])=>v.length>1).length;
console.log('Repeated canonical IDs across sources:',overlap);
for(const part of ['train','holdout']) {
    const body=[];
    for(const [league,obs] of group(people.filter(r=>split(r.id)===part),r=>r.league)){
        for(const [role,a] of [['All',obs],...group(obs,r=>r.role)]){
            for(const [age,b] of [['All',a],...group(a,r=>ageBand(r.age))]) {
                const x=b.map(r=>r.h), y=b.map(r=>r.w);
                body.push([league,role,age,b.length,...(b.length<5?Array(7).fill(''):[...quantiles(x),...quantiles(y),correlation(x,y)])]);
            }
        }
    }
    save('body-'+part,'league,position,age,n,cm05,cm50,cm95,kg05,kg50,kg95,r_cm_kg',body);
}
const translate={'КХЛ':'KHL','МХЛ':'MHL','ВХЛ':'VHL','НХЛ':'NHL'};
const regular = raw.filter(r=>r[3]==='Регулярка' && r[2] in translate && +r[1]<=2025);
const seasons=[];
for(const [,stints] of group(regular,r=>[canonical(r[0]),r[1],r[2]].join('|'))) {
    const [key,y,lg]=stints[0], id=canonical(key), p=profile.get(id);
    const league=translate[lg], gp=sum(stints.map(r=>+r[8]));
    const valid=!!p && stints.every(r=>r[6]==='0') && gp>0 && gp<=90;
    const points=valid && p.role!=='G' && stints.every(r=>r[9]!=='' && r[10]!=='')?
        sum(stints.map(r=>+r[9]+ +r[10])):null;
    const sv=valid && p.role==='G' && stints.every(r=>+r[12]>0 && r[16]!=='')?
        sum(stints.map(r=>+r[16])) / sum(stints.map(r=>+r[12])):null;
    const minutes=valid && stints.every(r=>+r[14]>0)?sum(stints.map(r=>+r[14]))/60/gp:null;
    seasons.push({id,league,year:+y,age:p?+y-p.birth:null,role:p?.role,gp,valid,points,sv,minutes});
}
const stats=[];
for(const [league,a] of group(seasons.filter(r=>r.year>=2022),r=>r.league)){
    for(const [year,b] of group(a,r=>r.year)){
        const valid=b.filter(r=>r.valid);
        const skaters=valid.filter(r=>r.role!=='G'), scorers=skaters.filter(r=>r.points!=null);
        const sv=valid.filter(r=>r.sv!=null);
        const toi=skaters.filter(r=>r.minutes!=null);
        stats.push([league,year,b.length,valid.length,b.length-valid.length,skaters.length,scorers.length,pct(skaters.length-scorers.length,skaters.length),
            fixed(sum(scorers.map(r=>r.points))/sum(scorers.map(r=>r.gp))),toi.length,fixed(q(toi.map(r=>r.minutes),.5)),valid.length-skaters.length,sv.length,fixed(q(sv.map(r=>r.sv),.5))]);
    }
}
save('seasons','league,season_start,person_seasons,usable,excluded,skaters,known_points,missing_points_pct,pts_per_game,known_toi,median_min_game,goalies,known_saves,median_save_fraction',stats);
const first=[], trends=[],routes=[];
const known=seasons.filter(r=>r.valid && r.age>=13 && r.age<=50);
for(const [league,a] of group(known,r=>r.league)){
    const profiles=group(a,r=>r.id);
    const start=profiles.map(([,v])=>v.sort((a,b)=>a.year-b.year)[0]).filter(r=>r.year>=2022);
    for(const [role,b] of [['All',start],...group(start,r=>r.role)]){
        first.push([league,role,b.length,...quantiles(b.map(r=>r.age)), count(b,r=>r.age<=17),count(b,r=>r.age<=20)]);
    }
    const pairs = [];
    for(const [,v] of profiles) for(const r of v) {
        const next=v.find(s=>s.year===r.year+1);
        if(r.year<2022 || !next || ![r,next].every(s=>s.gp>=10))continue;
        if(r.role==='G' && r.sv!=null && next.sv!=null)pairs.push({...r,change:100*(next.sv-r.sv)});
        if(r.role!=='G' && r.points!=null && next.points!=null)pairs.push({...r,change:next.points/next.gp-r.points/r.gp});
    }
    for(const [key,b] of group(pairs,r=>r.role+','+ageBand(r.age))){
        if(b.length>=5)trends.push([league,...key.split(','),b.length,...quantiles(b.map(r=>r.change))]);
    }
}
save('first-seen','league,position,n,age05,age50,age95,age17_or_less,age20_or_less',first);
save('annual-change','league,position,start_age,pairs,delta05,delta50,delta95',trends);
// One entry per identity, earliest 2022–23 MHL season, two full seasons of follow-up.
for(const [,v] of group(known,r=>r.id)) {
    const entry=v.filter(r=>r.league==='MHL' && [2022,2023].includes(r.year)).sort((a,b)=>a.year-b.year)[0];
    if(!entry)continue;
    const active=r=>['KHL','VHL','NHL'].includes(r.league);
    if(v.some(r=>r.year<entry.year && active(r)))continue;
    const reached=v.some(r=>active(r)&&r.year>=entry.year&&r.year<=entry.year+2);
    routes.push({entry,reached});
}
save('mhl-paths','position,n,observed_senior,senior_not_observed',group(routes,r=>r.entry.role)
    .map(([k,v])=>[k,v.length,count(v,r=>r.reached),count(v,r=>!r.reached)]));
if (process.argv.includes('--follow-up')) (await import('../RC19/follow-up.mjs')).follow(known, group, save);
const routeMetrics=[];
for(const [role,rows] of group(routes,r=>r.entry.role)){
    for(const seen of [false,true]){
        const v=rows.filter(r=>r.reached===seen).map(r=>r.entry);
        const observed=v.filter(r=>role==='G'?r.sv!=null:r.points!=null);
        const rate=observed.map(r=>role==='G'?r.sv:r.points/r.gp);
        routeMetrics.push([role,+seen,v.length,fixed(q(v.map(r=>r.age),.5)),fixed(q(v.map(r=>r.gp),.5)),
            observed.length,...quantiles(rate)]);
    }
}
save('mhl-entry','position,senior_seen,n,age50,games50,known_rates,rate05,rate50,rate95',routeMetrics);
