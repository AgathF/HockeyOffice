import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
export const root=fileURLToPath(new URL('../',import.meta.url));
export const join=path.join, cut='2026-08-01', season='2026/27', L=['KHL','VHL','MHL','FA'], modes=['strict','archive'];
export const fields='LW C RW LD RD G shoots catches'.split(' '), keys='player_id season as_of'.split(' '), posCols=keys.concat(fields);
export const skCols=keys.concat(['key','value','method','confidence','source_id']),srcCols='source_id source_season observed_on precision reference basis'.split(' ');
export const text=f=>fs.readFileSync(f,'utf8').replace(/^\uFEFF/,'');
export const put=(f,s)=>{fs.mkdirSync(path.dirname(f),{recursive:true});fs.writeFileSync(f,s)};
export const sha=f=>crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
export const digest=s=>crypto.createHash('sha256').update(s).digest('hex');
export const cmp=(a,b)=>a<b?-1:a>b?1:0;
export const sorted=(a,...cols)=>[...a].sort((a,b)=>cols.reduce((d,k)=>d||cmp(a[k],b[k]),0));
export const sum=(a,f)=>a.reduce((n,x)=>n+f(x),0);
export const pick=(r,ks)=>Object.fromEntries(ks.map(k=>[k,r[k]]));
export const key=r=>keys.map(k=>r[k]).join('|');
export const sid=r=>key(r)+'|'+r.key;
export const dated=d=>/^\d{4}-\d\d-\d\d$/.test(d)&&d<cut&&new Date(d+'T00:00Z').toISOString().slice(0,10)===d;
export const row=id=>({player_id:id,season,as_of:cut});
export function idx(rows,fn=r=>r.player_id){
 let m=new Map();for(let x of rows){let k=fn(x);assert(k&&!m.has(k),'missing/duplicate '+k);m.set(k,x)}return m
}
export function csv(file,sep=',',columns){
 const s=text(file).replace(/\r\n/g,'\n').trimEnd()+'\n';let h,out=[],a=[],v='',q=false;
 for(let i=0;i<s.length;i++){
  const c=s[i];
  if(c==='"'&&(q||!v)){if(q&&s[i+1]==='"'){v+=c;i++}else q=!q}
  else if(!q&&(c===sep||c==='\n')){
   a.push(v);v='';if(c==='\n'){
    if(!h){h=a;assert.equal(new Set(h).size,h.length);if(columns)assert.deepEqual(h,columns)}
    else if(a.length>1){assert.equal(a.length,h.length,file+' line '+(out.length+2));out.push(Object.fromEntries(h.map((k,j)=>[k,a[j]])))}
    a=[];
   }
  }else v+=c
 }assert(!q&&h,file);return out
}
export function write(f,a,cols=Object.keys(a[0]||{})){
 assert(cols.length,f);let esc=v=>{let s=String(v??'');return /[",\r\n]/.test(s)?'"'+s.replaceAll('"','""')+'"':s};
 put(f,cols.join(',')+'\n'+a.map(r=>cols.map(k=>esc(r[k])).join(',')+'\n').join(''))
}
export const files=dir=>fs.readdirSync(dir,{recursive:true}).filter(x=>fs.statSync(join(dir,x)).isFile()).map(x=>x.replaceAll('\\','/')).sort();
export const manifest=(dir,name='SHA256.txt')=>put(join(dir,name),files(dir).filter(x=>x!==name).map(x=>sha(join(dir,x))+'  '+x+'\n').join(''));
export function checkManifest(dir,name='SHA256.txt',skipBuilds=false){
 const entries=text(join(dir,name)).trim().split(/\r?\n/);
 assert.deepEqual(entries.map(s=>s.slice(66)),files(dir).filter(x=>x!==name&&!(skipBuilds&&/^build-[a-zA-Z0-9_-]+\//.test(x))));
 for(let e of entries)assert.match(e,/^[a-f0-9]{64}  .+$/);
 for(let e of entries)assert.equal(sha(join(dir,e.slice(66))),e.slice(0,64),e.slice(66))
}
export function checkDate(r,mode){
 assert(['day','season'].includes(r.precision));
 assert.match(r.source_season,/^\d{4}\/\d{2}$/);
 assert(r.source_season<season);
 assert.equal((+r.source_season.slice(0,4)+1)%100,+r.source_season.slice(-2));
 if(r.precision==='day'){assert(dated(r.observed_on),JSON.stringify(r));assert(+r.source_season.slice(0,4)<=+r.observed_on.slice(0,4))}
 else {assert.equal(mode,'archive');assert(!r.observed_on&&r.source_season<season)}
}
export const base='30688a93b6e98b97177d12df86463b0df811d38b',gameBase='99f476aed20aa9a4bee7fbff5c0e63c13358d65e';
