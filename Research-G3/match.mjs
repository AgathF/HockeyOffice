import {legacy,by,norm,type,game,json,write,clubnames} from './io.mjs';
let k=by(game('LeaguePlayers')),ev=by(game('PlayerEvidence')),au=by(game('VhlAudit')),vhl=by(game('VhlReserve')),mhl=by(game('YouthFull'));
let dict=Object.fromEntries([...'абвгдеёжзийклмнопрстуфхцчшщъыьэюя'].map((l,i)=>[l,'a b v g d e e zh z i i k l m n o p r s t u f kh ts ch sh shch _ y _ e yu ya'.split(' ')[i]]));
function tr(s){return norm(s).split('').map(l=>dict[l]||l).join('').replace(/_/g,'').normalize('NFD').replace(/[^a-z]/g,'').replace(/ks/g,'x').replace(/kh/g,'h').replace(/ye/g,'e').replace(/([iy])([iy])$/,'i').replace(/y/g,'i').replace(/io/g,'e').replace(/(.)\1/g,'$1').replace(/^e(v|g)/,'e$1').replace(/iu/g,'u').replace(/ei$/,'ey')}
function dist(s,t){let a=[...Array(t.length+1).keys()];for(let c of s){let z=[a[0]+1];for(let i=1;i<=t.length;i++)z.push(Math.min(z[i-1]+1,a[i]+1,a[i-1]+(c!=t[i-1])));a=z}return a.at(-1)}
const epdata=lg=>json('ep-'+lg).flatMap(({club,url,players,season})=>players.map(([name,pos,birth,height,weight,hand,no,link])=>({club,url,name,pos,birth,height,weight,hand,no,link,season})));
const star=json('star').flatMap(({url,m,c})=>m.map(([name,pos,age,height,weight,hand,no])=>({url,name,pos,age,height,weight,hand:pos==='G'&&!c?'':({Левый:'L',Правый:'R'})[hand],no})));
function epmatch(p,q){
 let fr=p.name.split(' '),en=q.name.split(' '),s=tr(fr.at(-1)),t=tr(en.at(-1).normalize('NFD').replace(/\p{M}/gu,'')),d=dist(s,t),df=dist(tr(fr[0]),tr(en[0].normalize('NFD').replace(/\p{M}/gu,'')));
 let b=p.birth>0?Math.abs(p.birth-q.birth):99,cm=q.height.includes("'")?Math.round((parseInt(q.height)*12+parseInt(q.height.split("'")[1]))*2.54):+q.height,h=Math.abs(cm-p.height),no=(k[p.id]?.jersey||au[p.id]?.jersey||'')===q.no&&q.no!=='';
 let same=+q.club===+(k[p.id]?.club??p.club);
 let ok=same&&((b===0&&d===0&&df<=2)||(b<=1&&d<=1&&df<=1&&(h<=2||no))||(b===0&&d<=1&&df<=2&&s.length>=5)||(d===0&&df===0&&(no||h<=2)&&b<=1));
 if(p.league==='VHL'||p.league==='MHL')ok=ok&&b===0;
 if(d===0&&df===0&&b===0&&h<=1&&s.length>=5&&p.league==='KHL')ok=true;
 return {q,d,df,b,h,no,same,ok,score:d*3+df*1.6+Math.min(b,3)*2+Math.min(h,5)*0.4-no*2-same*2};
}
function starMatch(p){
 let e=star.filter(q=>norm(p.name)===norm(q.name)&&q.pos===type(p));
 let ok=e.filter(q=>(q.url===ev[p.id]?.source||q.no===k[p.id]?.jersey||Math.abs(2026-p.birth-q.age)<=1&&Math.abs(q.height-p.height)<=2));
 return ok.length===1?ok[0]:null;
}
export function generate(lg,debug=false){
 const eps=epdata(lg),manual=by(json('mapping-'+lg).map(([id,name,club])=>({id,name,club})));
 let all=legacy.filter(p=>p.league===lg),review=[],used=new Set();
 let out=all.map(p=>{
 let star=k[p.id]?starMatch(p):null,ep=null;
 let pool=eps.filter(q=>type(p)==='G'?q.pos==='G':type(p)==='D'?q.pos.includes('D'):q.pos!=='G'&&q.pos!=='D')
 .filter(q=>+q.club===+(k[p.id]?.club??p.club)||Math.abs(q.birth-p.birth)<=1&&tr(q.name.split(' ').at(-1)).slice(0,2)===tr(p.name.split(' ').at(-1)).slice(0,2))
 .map(q=>epmatch(p,q)).sort((a,b)=>a.score-b.score);
 let ok=pool.filter(x=>x.ok),m=manual[p.id];
 if(m){ep=eps.find(q=>q.name===m.name&&q.club===m.club);if(m.name&&!ep)throw Error('mapping '+p.id)}
 else if(ok.length===1)ep=ok[0].q;
 if(ep){let key=ep.url+'|'+ep.name;if(used.has(key))throw Error('Duplicate '+key);used.add(key)}
 let show=pool.slice(0,2).map(o=>[o.q.name,o.q.pos,o.q.birth,o.q.club,o.q.no,o.q.height].join('/')).join(' | ');
 let v=au[p.id]||{};
 if(!ep||star&&star.hand!==ep.hand||ep&&+ep.birth!==+p.birth)review.push({id:p.id,name:p.name,club:p.club,birth:p.birth,no:k[p.id]?.jersey||v.jersey||'',cm:p.height,pos:type(p),star:star?.hand||'',ep:ep?.name||'',options:show});
 return {p,star,ep}
 });
 if(debug){
 write('review-'+lg+'.csv',review);console.log(lg,all.length,'ep',out.filter(x=>x.ep).length,'star',out.filter(x=>x.star).length,'review',review.length,'goalies missing catches',out.filter(x=>type(x.p)==='G'&&!x.star).length);
 console.log('unused',eps.filter(q=>!used.has(q.url+'|'+q.name)).length);
 }
 return out
}
for(let lg of process.argv.slice(2).filter(s=>['KHL','VHL','MHL','FA'].includes(s)))if(process.argv[1].endsWith('match.mjs'))generate(lg,true)


