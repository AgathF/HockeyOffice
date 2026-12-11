// Usage: node TrackingReview.js <directory containing events.csv, track1..3.csv> <engine sample>
'use strict';
const fs=require('fs'),path=require('path');
const [dir,sample]=process.argv.slice(2);
const rows=name=>fs.readFileSync(path.join(dir,name),'utf8').trim().split(/\r?\n/).slice(1).map(l=>l.split(','));
const seconds=s=>{const [m,t]=s.split(':').map(Number);return 1200-60*m-t};
const med=a=>{const b=a.slice().sort((x,y)=>x-y);return (b[(b.length-1)>>1]+b[b.length>>1])/2};
const distance=(a,b)=>Math.hypot(a.x-b.x,a.y-b.y);
const coords=(x,y)=>({x:+x*.30+30,y:+y*(28/85)+14});
const real={entry:[],box:[],exit:[]},sim={entry:[],box:[],exit:[]};
const log=[];
const record=(o,type,num,id)=>{o[type].push(num);if(o===real)log.push({type,id,value:+num.toFixed(2)})};
const events=rows('events.csv').map(r=>({p:+r[3],time:seconds(r[4]),clock:r[4],count:[+r[5],+r[6]],side:r[9]===r[1]?0:1,id:r[10],kind:r[11],start:coords(r[12],r[13]),end:coords(r[19],r[20]),detail:r[14]}));
function nearest(point,players){return Math.min(...players.map(p=>distance(point,p)))}
function shift(players,after,dir){
 if(players.length!==4||after.length!==4||!players.every(p=>after.some(a=>a.id===p.id)))return null;
 return dir*(after.reduce((s,p)=>s+p.y,0)-players.reduce((s,p)=>s+p.y,0))/4;
}
for(let period=1;period<=3;period++){
 const times=new Map();let frame=null,last=null;
 for(const r of rows('track'+period+'.csv')){
  if(r[3]!=='Player'||r[7]===''||r[8]===''||!/^\d+$/.test(r[6]))continue;
  const t=seconds(r[2]);if(!Number.isFinite(t))continue;
  if(r[0]!==last){last=r[0];frame=[[],[]];if(!times.has(t))times.set(t,[]);times.get(t).push(frame)}
  frame[r[4]==='Home'?0:1].push({...coords(r[7],r[8]),id:r[6]});
 }
 const at=t=>{const frames=times.get(t);return frames?frames[frames.length>>1]:null};
 const periodEvents=events.filter(e=>e.p===period);
 // Check tracking versus manual event coordinates by the identified carrier before using a period.
 let orientation;
 for(const fx of [1,-1])for(const fy of [1,-1]){
  const errors=[];for(const e of periodEvents.filter(e=>e.kind==='Play')){
   const f=at(e.time);if(!f)continue;const p=f[e.side].find(p=>p.id===e.id);if(!p)continue;
   errors.push(distance({x:30+fx*(p.x-30),y:14+fy*(p.y-14)},e.start));
  }
  const error=med(errors);if(!orientation||error<orientation.error)orientation={fx,fy,error};
 }
 if(!orientation||orientation.error>5)throw new Error('Unaligned period '+period);
 const transform=f=>f&&f.map(team=>team.map(p=>({...p,x:30+orientation.fx*(p.x-30),y:14+orientation.fy*(p.y-14)})));
 const dirFor=side=>(period%2===1?1:-1)*(side===0?1:-1);
 for(let i=0;i<periodEvents.length;i++){
  const e=periodEvents[i],f=transform(at(e.time));if(!f)continue;
  const own=f[e.side],opp=f[1-e.side],who=own.find(p=>p.id===e.id),ident='P'+period+' '+e.clock+' '+(e.side?'A':'D')+' #'+e.id;
  if(!who||distance(who,e.start)>4||opp.length<2)continue;
  const depth=30+dirFor(e.side)*(e.start.x-30);
  const next=periodEvents.slice(i+1).filter(n=>n.time<=e.time+10);
  if(e.kind==='Zone Entry'&&e.detail==='Carried' && e.count.every(n=>n===5))
    record(real,'entry',nearest(e.start,opp),ident);
  if(e.kind==='Play'&&e.count[e.side]===5&&e.count[1-e.side]===4&&depth>37.5&&(e.start.y-14)*(e.end.y-14)<0&&Math.abs(e.end.y-e.start.y)>=8){
    const future=transform(at(e.time+5));
    if(!future||next.some(n=>n.time<=e.time+5&&(n.kind==='Faceoff Win'||n.kind==='Goal'||n.count[1-e.side]!==4)))continue;
    const value=shift(opp,future[1-e.side],Math.sign(e.end.y-e.start.y));if(value!==null)record(real,'box',value,ident);
  }
  if(e.kind==='Puck Recovery'&&depth<22.5&&e.count.every(n=>n===5)&&nearest(e.start,opp)<=4 && e.time<=1190){
    let exit=0;for(const n of next){
     if(n.kind==='Faceoff Win'||n.kind==='Goal')break;
     if(!['Play','Puck Recovery','Takeaway','Zone Entry','Shot'].includes(n.kind))continue;
     if(n.side!==e.side)break;
     const dest=n.kind==='Play'?n.end:n.start;
     if(30+dirFor(e.side)*(dest.x-30)>22.5){exit=1;break}
    }record(real,'exit',exit,ident);
  }
 }
 console.log('period',period,'alignment median m',orientation.error.toFixed(2));
}
const lines=fs.readFileSync(sample,'utf8').trim().split(/\r?\n/);
for(let match=0;match<lines.length;match+=2){
 const sides=lines[match].split(',').map(Number),b=Buffer.from(lines[match+1],'base64'),frames=[];
 for(let i=0;i<720;i++){
  const j=i*48,teams=[[],[]];for(let side=0;side<2;side++)for(let n=0;n<5;n++){
   const k=j+12+side*18+n*3;if(b[k]!==255)teams[side].push({id:b[k],x:b[k+1]/4,y:b[k+2]/4});
  }
  frames.push({x:b[j]/4,y:b[j+1]/4,id:b[j+2],side:sides[b[j+2]],pass:b[j+3]%16,from:b[j+4],sy:b[j+8]/4,ey:b[j+10]/4,teams});
 }
 for(let i=1;i<718;i++){
  if(i%240===0)continue;
  const a=frames[i-1],f=frames[i],s=f.side;if(s===undefined)continue;
  const depth=x=>s===0?x:60-x,opp=f.teams[1-s],even=f.teams.every(g=>g.length===5);
  if(even&&a.id===f.id&&f.pass===0&&depth(a.x)<42&&depth(f.x)>=42)record(sim,'entry',nearest(f,opp));
  if(i%240<239&&f.pass===1&&f.teams[s].length===5&&opp.length===4&&depth(f.x)>42&&(f.sy-14)*(f.ey-14)<0&&Math.abs(f.ey-f.sy)>=8){
   const value=shift(opp,frames[i+1].teams[1-s],Math.sign(f.ey-f.sy));if(value!==null)record(sim,'box',value);
  }
  if(i%240<238&&even&&a.id===255&&depth(f.x)<18&&nearest(f,opp)<=4){
   let exit=0;for(const n of frames.slice(i+1,i+3)){if(n.side!==s)break;if(depth(n.x)>18){exit=1;break}}record(sim,'exit',exit);
  }
 }
}
for(const [type,metrics] of Object.entries({real,sim}))for(const [key,values] of Object.entries(metrics)){
 console.log(type,key,'n',values.length,'mean', (values.reduce((a,b)=>a+b,0)/values.length).toFixed(3),'median',med(values).toFixed(3));
}console.log(JSON.stringify(log.filter(e=>e.type==='box').slice(0,8)));console.log(JSON.stringify(['entry','exit'].map(k=>log.find(e=>e.type===k))));
