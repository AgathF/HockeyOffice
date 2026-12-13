import {csv,by,txt} from './io.mjs';
import {skills} from './model.mjs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
const fit=by(csv('position-fit.csv'),'player_id'),profiles=by(csv('profiles.csv'),'player_id'),rate=by(csv('ratings.csv'),'player_id');
const evidence=Object.groupBy(csv('position-evidence.csv').filter(x=>!['game_position','line','faceoffs','usual_line'].includes(x.field)&&x.url.startsWith('http')),x=>x.player_id);
const proxy=Object.groupBy(csv('skill-estimates.csv').filter(x=>x.method==='stat_proxy'),x=>x.player_id);
const slots=['LW','C','RW','LD','RD','G'];
let records=csv('players.csv').map(p=>{
 let id=p.player_id,a=fit[id],r=rate[id],s=profiles[id],date=p.birth_source_raw||p.birth_year_game;
 return {id,n:p.name,l:p.league,c:p.club,role:p.game_position,profile:p.source_profile||p.game_position,d:date,hand:a.shoots||a.catches||'',line:p.usual_line,freq:p.line_counts,total:p.line_sample,slots:slots.map(k=>a[k]),score:r?.ovr,ratings:r?[r.PP,r.PK,r.shutdown,r.finisher,r.G_PK,r.G_solo]:[],skills:s?skills.map(x=>s[x.key]||''):[],proxy:(proxy[id]||[]).map(x=>x.key),e:(evidence[id]||[]).map(x=>[x.field,x.value,x.observed_on,x.confidence,x.url,x.kind])}
});
let dict=skills.map(s=>[s.key,s.name,s.meaning,s.group]);
let style=`*{box-sizing:border-box}body{margin:0;background:#f0f3f5;color:#182b3b;font:15px/1.45 'Segoe UI',sans-serif}header{background:#102d40;color:white;padding:25px max(5vw,16px)}header small{color:#7be3ca;letter-spacing:2px;font-weight:650}h1{font-size:clamp(23px,3vw,34px);line-height:1.15;margin:6px 0 10px}p{margin:6px 0}main{max-width:1450px;margin:auto;padding:20px 4vw}input,select,button{background:white;color:inherit;font:inherit;border:1px solid #c1ced5;border-radius:6px;padding:9px 12px;max-width:100%}input{flex:1;min-width:170px}button,select{cursor:pointer}.filters{display:flex;gap:8px;flex-wrap:wrap}a{color:#006452}small,.sub{color:#4a6474;font-size:13px}.grid{display:grid;grid-template-columns: minmax(300px,38%) minmax(0,1fr);gap:18px;margin-top:12px}article,aside{background:white;border:1px solid #dde4ea;border-radius:10px;padding:19px;min-width:0}aside{padding:10px;max-height:73vh;overflow:auto;position:sticky;top:10px}button{width:100%;text-align:left;display:block;border:0;border-bottom:1px solid #e8edef}button:hover,button[aria-pressed=true]{background:#e2f5ef;color:#084f43}b{font-weight:650}h2{font-size:24px;margin:0}h3{font-size:16px;margin:20px 0 8px}#count{margin:12px 0 5px}#count strong{font-size:18px}.tag{display:inline-block;background:#e9f1f5;padding:6px 10px;border-radius:5px;margin:5px 3px 4px 0}em{font-style:normal;color:#09644f;font-weight:700}.cols{display:grid;grid-template-columns:repeat(6,1fr);gap:4px;text-align:center}.pos{padding:9px 2px;background:#f2f5f7;border:1px dashed #b6c4cd;border-radius:5px}.pos b{display:block;font-size:19px}.p1{background:#daf1dc;border:1px solid #8ccf99}.p2{background:#91d6b1;border:1px solid #63b58c}.p3{background:#04634f;color:white;border:1px solid #045443}.items{display:grid;grid-template-columns:1fr 1fr;gap:0 20px}.row{display:flex;justify-content:space-between;border-bottom:1px solid #e3eaed;gap:10px;padding:6px 0}.row b{font-variant-numeric:tabular-nums}summary{cursor:pointer;font-weight:600}details{margin-top:16px;overflow-wrap:anywhere}ul{padding-left:20px}li{margin-bottom:5px}.warning{padding:8px;background:#fff0d9;color:#73460d}#detail{overflow-wrap:anywhere}@media(max-width:820px){.grid{grid-template-columns:1fr}aside{position:static;max-height:245px}.items{grid-template-columns:1fr}main{padding:12px}article{padding:13px}}`;
let code=`
const $=s=>document.getElementById(s);
const esc=s=>String(s??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;');
const norm=x=>x.toLowerCase().replaceAll('ё','е');
const lg={KHL:'КХЛ',VHL:'ВХЛ',MHL:'МХЛ',FA:'Агенты'},role={F:'Нападающий',D:'Защитник',G:'Вратарь'};
const labels=['ЛН','ЦН','ПН','ЛЗ','ПЗ','ВР'];
function render(p){
 if(!p){$('detail').innerHTML='Измените запрос или фильтр.';return}
 for(let b of $('list').querySelectorAll('button'))b.setAttribute('aria-pressed',String(b.value===p.id));
 let unknown=p.id==='sim100168'?'У клуба и лиги расходятся сведения о хвате.':!p.score?'Импорт приостановлен. В игре вратарь, по официальному профилю МХЛ защитник.':'';
 let h='<small>'+lg[p.l]+' · '+esc(p.c)+' &nbsp; / &nbsp; '+p.id+'</small><h2>'+esc(p.n)+'</h2><p>'+role[p.role]+' в игре · '+esc(p.d)+' · Профиль '+esc(p.profile)+'</p>';
 if(unknown)h+='<p class="warning">'+unknown+'</p>';
 h+='<div class="tag">'+(p.role==='G'?'Ловушка':'Хват')+' <b>'+({L:'Л',R:'П'}[p.hand]||'?')+'</b></div>';
 if(p.score)h+='<span class="tag">Рейтинг модели <b>'+p.score+'</b></span>';
 if(+p.total)h+='<span class="tag">Обычное звено <b>'+(p.line||'не определено')+'</b></span><p class="sub">Заявок в лиге '+p.total+' · номер звена × число заявок &nbsp; '+esc(p.freq)+'</p>';
 h+='<h3>Освоение позиций</h3><div class="cols">'+p.slots.map((v,i)=>'<div class="pos p'+v+'">'+labels[i]+'<b>'+(v===''?'?':v)+'</b></div>').join('')+'</div><p class="sub">3 — природная · 2 — уверенно · 1 — хорошо · 0 — не играет · ? — нет данных. Уровень — модельная оценка.</p>';
 if(p.score){
 h+='<h3>Роли</h3>'+p.ratings.map((v,i)=>v?'<span class="tag">'+['Большинство','Меньшинство','Сдерживание','Завершение','Меньшинство','Один на один'][i]+' <b>'+v+'</b></span>':'').join('');
 h+='<h3>Модельные навыки</h3><p class="sub">Звёздочкой обозначен расчёт по статистическому признаку. Остальные значения опираются на старый игровой профиль или групповой ориентир. Наведите курсор для определения.</p>';
 for(let [group,title] of [['technical','Техника'],['mental','Психология'],['physical','Физика']]){
 h+='<h3>'+title+'</h3><div class="items">'+D.map(([k,n,def,g],i)=>p.skills[i]&&g===group?'<span class="row" title="'+esc(def)+'">'+esc(n)+'<b>'+p.skills[i]+(p.proxy.includes(k)?'<em> *</em>':'')+'</b></span>':'').join('')+'</div>'}
 }
 h+='<details><summary>Источники и оценки · '+p.e.length+'</summary><ul>'+p.e.map(([k,v,d,c,url,kind])=>'<li>'+esc(k)+' '+esc(v)+' · '+(kind==='estimate'?'оценка':'сведения')+' · '+({high:'высокая',medium:'средняя',low:'низкая'}[c]||c)+' · <a target="_blank" rel="noopener noreferrer" href="'+esc(url)+'">'+d+'</a></li>').join('')+'</ul></details>';
 $('detail').innerHTML=h
}
function search(){
 let q=norm($('q').value.trim()),a=R.filter(p=>(!$('lg').value||$('lg').value===p.l)&&(!$('role').value||$('role').value===p.role)&&(!q||norm(p.n+' '+p.c+' '+p.id).includes(q)));
 $('count').innerHTML='Найдено <strong>'+a.length+'</strong> из '+R.length;
 $('list').innerHTML=a.map(p=>'<button type="button" value="'+p.id+'"><b>'+esc(p.n)+'</b><br><small>'+lg[p.l]+' · '+esc(p.c)+' · '+esc(p.profile)+'</small></button>').join('');
 $('list').scrollTop=0;render(a.find(p=>p.id==='aim')||a[0])
}
$('list').onclick=e=>{let b=e.target.closest('button');if(b)render(R.find(p=>p.id===b.value))};
for(let id of ['q','lg','role'])$(id).oninput=search;search();
`;
let page='<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>HockeyOffice · Каталог G3</title><style>'+style+'</style><header><small>HOCKEYOFFICE &nbsp; / &nbsp; G3 &nbsp; / &nbsp; 13.12.2026</small><h1>Профили хоккеистов</h1><p>КХЛ, ВХЛ, МХЛ и свободные агенты игры 0.41.3. Исследовательский срез, значения навыков условные.</p></header><main><div class="filters"><input type="search" aria-label="Поиск" id="q" placeholder="Игрок, клуб или ID"><select id="lg" aria-label="Лига"><option value="">Все лиги</option><option value="KHL">КХЛ</option><option value="VHL">ВХЛ</option><option value="MHL">МХЛ</option><option value="FA">Агенты</option></select><select id="role" aria-label="Амплуа"><option value="">Все амплуа</option><option value="F">Нападающие</option><option value="D">Защитники</option><option value="G">Вратари</option></select></div><div id="count" aria-live="polite"></div><div class="grid"><aside id="list"></aside><article id="detail"></article></div></main><script>const [R,D]='+JSON.stringify([records,dict]).replaceAll('<','\\u003c')+';'+code+'</script></html>';
const dom=Object.fromEntries(['list','detail','count','q','lg','role'].map(k=>[k,{value:'',querySelectorAll:()=>[]}]));
let ctx=vm.createContext({document:{getElementById:k=>dom[k]}});
vm.runInContext(page.split('<script>')[1].split('</script>')[0],ctx);
assert.ok(dom.detail.innerHTML.includes('Аймурзин'));dom.q.value='mhl1073868196';dom.q.oninput();assert.ok(dom.detail.innerHTML.includes('приостановлен'));
dom.q.value='';dom.lg.value='MHL';dom.role.value='G';dom.role.oninput();assert.ok(dom.count.innerHTML.includes('112'));
dom.q.value='xxx-no-record';dom.q.oninput();assert.ok(dom.detail.innerHTML.includes('Измените'));
txt('HockeyOffice-G3.html',page);console.log('catalog smoke OK',records.length);
