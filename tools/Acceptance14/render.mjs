// Static Markdown plus an offline, searchable club table. No network dependencies.
import fs from 'node:fs';
import {resolve,dirname,join,relative} from 'node:path';
import {fileURLToPath} from 'node:url';
import {Script} from 'node:vm';
import assert from 'node:assert/strict';
import {read,index,sum,rowKey,unique} from './lib.mjs';
const [dir,file,data]=process.argv.slice(2);
const root=resolve(dir),input=resolve(data??join(root,'data'));
const get=k=>read(join(input,k+'.csv')),src=f=>fs.readFileSync(f,'utf8').replace(/\r/g,'');
const md=src(join(root,'Report.md')),template=src(join(dirname(fileURLToPath(import.meta.url)),'page.html'));
const flow=get('finance'),ranks=index(get('tables'),rowKey),clubs=index(get('membership'),rowKey);
const t=JSON.parse(src(join(input,'totals.json')));
const book=relative(root,resolve(file)).replaceAll('\\','/');
const escape=s=>String(s).replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const num=n=>(+n).toLocaleString('ru-RU');
const rows=flow.map(r=>{
  const k=rowKey(r),member=clubs.get(k),sport=ranks.get(k);
  assert(member&&sport&&sport.league===r.league);
  return [r.name,r.id,+r.year,r.currency,r.league,+sport.rank,+r.due,+r.paid,Math.max(0,+r.paid-r.openingArrears),
    +r.overdue,+r.lateDays,+r.cash,+r.income,+r.expense,+r.aid,+r.farmIn,member.parentName,+r.peak];
});
assert.equal(rows.length,t.clubs);assert.equal(unique(rows.map(x=>x[0])),84);
const inline=s=>escape(s).replace(/`([^`]+)`/g,'<code>$1</code>')
  .replace(/\*\*([^*]+)\*\*/g,'<strong>$1</strong>')
  .replace(/\[([^\]]+)\]\(([^)]+)\)/g,(m,l,u)=>{
    assert(/^(?:https:\/\/github\.com\/AgathF\/HockeyOffice\/|[A-Za-z0-9._/#-]+$)/.test(u),u);
    return '<a href="'+u+'">'+l+'</a>';
  });
const label=s=>s.replace(/^(P[0-3])$/,(m,p)=>'<span class="severity '+p.toLowerCase()+'">'+p+'</span>');
const parts=md.split(/^## /m).slice(1),nav=[];
const body=parts.map((part,i)=>{
  const [title,...lines]=part.trim().split('\n'),lookup=title==='Клубы и карьеры';
  const id=lookup?'lookup':'s'+(i+1),count=String(i+1).padStart(2,'0');
  nav.push('<a href="#'+id+'">'+count+'　'+escape(title)+'</a>');
  const b=['<article id="'+id+'"><h2><span>'+count+'</span>'+inline(title)+'</h2>'];
  while(lines.length){
    const l=lines.shift().trim();
    if(!l||l.startsWith('<!--'))continue;
    if(l.startsWith('### ')){b.push('<h3>'+inline(l.slice(4))+'</h3>');continue;}
    if(l.startsWith('|')){
      const cells=line=>line.trim().slice(1,-1).split('|').map(v=>v.trim());
      const head=cells(l),separator=lines.shift();assert(separator.startsWith('| ---'),title);
      b.push('<div class="scroll" tabindex="0" role="region" aria-label="'+escape(title)+'"><table><thead><tr>'+
        head.map(h=>'<th scope="col">'+inline(h)+'</th>').join('')+'</tr></thead><tbody>');
      while(lines[0]?.startsWith('|')){
        const row=cells(lines.shift());
        assert.equal(row.length,head.length,row[0]);
        b.push('<tr>'+row.map((v,j)=>'<td'+(v.length>24&&!/^[\d ,.%–-]+$/.test(v)&&j?' class="copy"':'')+'>'+label(inline(v))+'</td>').join('')+'</tr>');
      }
      b.push('</tbody></table></div>');continue;
    }
    if(l.startsWith('- ')){
      const items=[l];while(lines[0]?.startsWith('- '))items.push(lines.shift());
      b.push('<ul>'+items.map(x=>'<li>'+inline(x.slice(2))+'</li>').join('')+'</ul>');continue;
    }
    b.push('<p>'+inline(l)+'</p>');
  }
  b.push('</article>');
  return b.join('\n');
}).join('\n');
assert(nav.some(x=>x.includes('#lookup')));
const confirmed=t.confirmed;
const numbers=[[num(t.verified)+' / 9','Карьер до 2030'],[num(t.seasons)+' / 36','Сезонов карьер'],[num(t.official),'Официальных матчей'],
  [num(t.points),'Контрольных точек'],[num(confirmed),'Выходов с отказом НХЛ']].map(([n,k],i)=>
    '<div'+(i===4?' class="stop"':'')+'><strong>'+n+'</strong><span>'+k+'</span></div>').join('');
const lead=md.split('\n').find(s=>s.trim()&&!s.startsWith('#')).trim();
const fields={lead:inline(lead),numbers,body,nav:nav.join(''),book:escape(book),game:t.game,rows:JSON.stringify(rows).replaceAll('<','\\u003c')};
const html=template.replace(/@@(\w+)@@/g,(_,k)=>{assert(Object.hasOwn(fields,k));return fields[k]});
assert(!/@@\w+@@|undefined|NaN|\{\{[^}]+\}\}/.test(html));
new Script(html.split('<script>').at(-1).split('</script>')[0]);
fs.writeFileSync(join(root,'Report.html'),html);
console.log('HTML',parts.length,'sections,',rows.length,'club-years');
