import fs from 'node:fs';
import {join,dirname,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
import {date,august} from '../RC12Checks/store.mjs';
export const home=resolve(dirname(fileURLToPath(import.meta.url)),'../..');
export const K='КХЛ',V='ВХЛ',N='НХЛ',leagues=[K,V,N],years=[2026,2027,2028,2029];
export const season=d=>d<365?2026:d<731?2027:d<1096?2028:d<1461?2029:2030;
export const days=y=>august(y+1)-august(y);
export const key=(...v)=>v.join('/');
export const rowKey=r=>key(r.id,r.year,r.slot);
export const sum=(a,f)=>a.reduce((s,x)=>s+Number(typeof f==='function'?f(x):x[f]),0);
export const mean=(a,f)=>a.length?sum(a,f)/a.length:null;
export const ratio=(n,d)=>d?n/d:null;
export const round=(n,p=6)=>n==null?null:Math.round(n*10**p)/10**p;
export const pct=(n,d)=>d?round(100*n/d,3):null;
export const unique=a=>new Set(a).size;
export const groups=(a,f)=>Map.groupBy(a,typeof f==='function'?f:x=>x[f]);
export function get(map,k,make=()=>[]){if(!map.has(k))map.set(k,make());return map.get(k);}
export function index(a,f){const m=new Map(a.map(r=>[f(r),r]));assert.equal(m.size,a.length,'Duplicate key');return m;}
export function read(file){
  const parse=line=>[...line.matchAll(/(?:^|,)(?:"((?:[^"]|"")*)"|([^,]*))/g)].map(x=>x[1]?.replaceAll('""','"')??x[2]);
  const [header,...body]=fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/);
  const fields=parse(header);
  return body.map(line=>{
    const row=parse(line);
    assert.equal(row.length,fields.length,file+' columns');
    return Object.fromEntries(fields.map((f,i)=>[f,row[i]]));
  });
}
export function csv(dir,name,a,fields){
  fields??=[...new Set(a.flatMap(r=>Object.keys(r)))];
  assert(fields.length,name);
  const enc=x=>{
    if(x===null||x===undefined)return '';
    if(typeof x==='number'){assert(Number.isFinite(x),name);return String(round(x,6));}
    if(typeof x==='boolean')return +x;
    assert(typeof x==='string' && !/[\n\r]/.test(x),name);
    assert(!/^[=@+]/.test(x),'Bad spreadsheet value');
    return '"'+x.replaceAll('"','""')+'"';
  };
  fs.writeFileSync(join(dir,name+'.csv'),'\ufeff'+[fields,...a.map(r=>fields.map(f=>r[f]))].map(r=>r.map(enc).join(',')).join('\r\n')+'\r\n');
}
export const checkpoint=(points,d)=>date(points.findLast(p=>p.to<d)?.to??0);
export {date,august,key as idKey};
