// Make a standalone comparison from the published CSVs. No connection or game data is needed.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {resolve,join} from 'node:path';
import vm from 'node:vm';
import {read,index,rowKey,unique,sum} from '../Acceptance14/lib.mjs';
const [folder,target]=process.argv.slice(2);
const dir=resolve(folder);
const get=name=>read(join(dir,name+'.csv'));
const careers=get('careers'),books=get('accounts'),decisions=index(get('strategy'),rowKey);
const names=new Map(books.map(x=>[+x.slot,x.club]));
assert.equal(names.size,84);
const clubs=[...names].sort(([ia,a],[ib,b])=>a.localeCompare(b,'ru')||ia-ib);
const fields='id year slot dynamic human league closed cash bank fund negativeDays july peak tail ageJuly next currency income sponsors expense due projects priorApproved applied issued returned subsequentApplication'.split(' ');
const extra='rank target reached cup push before after decision retainedAfterSearch reviews warnings early'.split(' ');
const cell=v=>v===''||v==null?null:Number.isFinite(+v)?+v:v;
const values=books.map(x=>{
  const d=decisions.get(rowKey(x));
  assert.equal(!!d,!!+x.closed&&x.league!=='Приостановлен');
  return [...fields.map(k=>cell(x[k])),...extra.map(k=>cell(d?.[k]))];
});
const payload=JSON.stringify({columns:fields.concat(extra),values,clubs,total:careers.length,finished:sum(careers,'endVerified')})
  .replaceAll('<','\\u003c').replaceAll('>','\\u003e').replaceAll('&','\\u0026');
const html=fs.readFileSync(new URL('ClubReport.html',import.meta.url),'utf8').replace('@@DATA@@',()=>payload);
assert(!html.includes('@@DATA@@')&&!/https?:|fetch\(|innerHTML|eval\(/i.test(html));
// Exercise all menus, including seasons with no survivors for a mode.
const elements=new Map();
class Element {
  constructor(){this.children=[];this.value='all';}
  add(o){this.children.push(o);}
  append(o){this.children.push(o);}
  replaceChildren(){this.children=[];}
  addEventListener(type,fn){assert.equal(type,'change');this.draw=fn;}
}
for(const [,id] of html.matchAll(/ id="(\w+)"/g))elements.set(id,new Element());
const el=id=>elements.get(id);
el('facts').textContent=html.match(/id="facts">([^<]+)<\/script>/)[1];
const sandbox={document:{createElement:()=>new Element(),getElementById:el},Option:class{constructor(label,id){this.label=label;this.value=id;}}};
vm.runInNewContext(html.match(/<script>([\s\S]+?)<\/script>/)[1],sandbox,{timeout:8000});
assert.equal(el('team').children.length,84);
let checked=0;
for(const [id,title] of clubs)for(const y of el('year').children)for(const flag of ['all','1','0']){
  el('team').value=String(id);el('year').value=String(y.value);el('mode').value=flag;
  el(['team','year','mode'][checked%3]).draw();
  const expected=books.filter(x=>+x.slot===id&&x.year===String(y.value)&&(flag==='all'||x.dynamic===flag));
  assert(el('headline').textContent.includes(title));
  for(const name of ['cash','flow','board']){
    const rows=el(name).children;
    assert.equal(rows.length,expected.length||1);
    for(const [i,x] of rows.entries()){
      assert(x.children.every(c=>!String(c.textContent).match(/undefined|NaN/)));
      if(expected.length)assert(x.children[0].textContent.startsWith(expected[i].id));
    }
  }
  checked++;
}
assert.equal(checked,3*84*unique(books.map(x=>x.year)));
fs.writeFileSync(resolve(target),html);
console.log('PASS',checked,'club, year and league mode selections, bytes',Buffer.byteLength(html));
