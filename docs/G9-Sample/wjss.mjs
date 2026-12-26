// Optional cross-check of repeated measurements in two USA Hockey WJSS rosters.
// Save the four linked tables as UTF-8 text with one player per line or as HTML.
import {readFileSync,writeFileSync} from 'node:fs';
import {join} from 'node:path';
import assert from 'node:assert/strict';
const [directory,output] = process.argv.slice(2);
function extract(lines) {
  const re = /([a-zA-Z.' -]+?)[ #*^]*\s+([FDG])\s+([56])-(\d+)\s*\((\d{3})\)\s*(\d{3})\s*\((\d+)\)\s*(\d{4}-\d\d-\d\d|\d+\/\d+\/\d+)/;
  const rows=[];
  for(const line of lines) {
    const m=line.match(re); if(!m) continue;
    const [,name,role,ft,inch,cm,lb,kg,dob]=m;
    const date=dob.includes('/')?dob.replace(/^(\d+)\/(\d+)\/(\d+)$/,(s,a,b,c)=>'20'+c.slice(-2)+'-'+a.padStart(2,'0')+'-'+b.padStart(2,'0')):dob;
    const id=name.replace(/\W/g,'').toLowerCase()+'-'+date;
    rows.push({id,date,role,h:+cm,w:+kg,bad:Math.abs((+ft*12 + +inch)*2.54-cm)>1 || Math.abs(lb*0.45359237-kg)>1});
  }
  return rows;
}
const table=(year,team)=>{
    const name=year+'wjssteam'+team+'roster';
    const raw=readFileSync(join(directory,name+'.txt'),'utf8');
    const text=raw.replace(/\s+/g,' '); // Keep plain text lines if no HTML table.
    const entries=/<tr\b/i.test(text)?text.replace(/<\/tr>/gi,'\n').replace(/<[^>]*>|&nbsp;|&#160;/g,' ').split('\n'):raw.split(/\r?\n/);
    const rows=extract(entries.map(x=>x.replace(/\|/g,' ').replace(/\s+/g,' ')));
    assert.equal(rows.length,({2024:{white:21,blue:24},2025:{white:21,blue:20}})[year][team],name);
    return rows;
};
const year=y=>[...table(y,'white'),...table(y,'blue')];
const a=year(2024), b=year(2025);
assert.equal(new Set(a.map(r=>r.id)).size,a.length);
assert.equal(new Set(b.map(r=>r.id)).size,b.length);
const pairs=[];
for(const u of a) {
    const v=b.find(t=>t.id===u.id && t.role===u.role);
    if(v)pairs.push({bad:u.bad||v.bad,h:v.h-u.h,w:v.w-u.w});
}
assert.equal(pairs.length,12);
function summarize(name,values) {
    const quantiles=k=>{
        const xs=values.map(x=>x[k]).sort((a,b)=>a-b);
        return [0,.05,.5,.95,1].map(p=>{
            const i=p*(xs.length-1), f=i-Math.floor(i);
            return +(xs[Math.floor(i)]*(1-f)+xs[Math.ceil(i)]*f).toFixed(2);
        });
    };
    return [name,values.length,values.filter(t=>!t.h&&!t.w).length,...quantiles('h'),...quantiles('w')].join(',');
}
const header='mode,n,both_unchanged,dh_min,dh05,dh50,dh95,dh_max,dw_min,dw05,dw50,dw95,dw_max';
const good=pairs.filter(r=>!r.bad);
assert.equal(good.length,10);
writeFileSync(join(output,'roster-change.csv'),[header,summarize('metric',pairs),summarize('units_checked',good),
    summarize('units_checked_changed',good.filter(r=>r.h||r.w))].join('\n')+'\n');
