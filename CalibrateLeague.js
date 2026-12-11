// Refit the 60-minute team model from the frozen scores and prematch 1-X-2 prices.
// Run with Node.js in the release directory. All inputs are local.
const fs = require('fs');
const path = require('path');
const read = f => fs.readFileSync(path.join(__dirname, f), 'utf8').trim().split(/\r?\n/).slice(1).map(l => l.split(';'));
const write = (f, rows) => fs.writeFileSync(path.join(__dirname,f), rows.map(r => r.join(';')).join('\n')+'\n');
const clubs = read('LeagueClubs.csv').map(r => r[0]);
const aliases = {'Динамо М':'Динамо Москва','Динамо Мн':'Динамо Минск','Металлург Мг':'Металлург','ХК Сочи':'Сочи'};
function team(name) {
    const index=clubs.indexOf(aliases[name] || name);
    if(index<0) throw Error('Unknown club '+name);
    return index;
}
const dateKey = s => s.split('.').reverse().join('-');
const scores=read('LeagueScores_2026-12-06.csv').map(r => ({date:dateKey(r[1]), h:team(r[2]), a:team(r[3]), x:+r[7], y:+r[8]}));
function probabilities(h,a) {
    const bins = rate => {
        let p=[Math.exp(-rate)];
        for(let i=1;i<=28;i++)p.push(p[i-1]*rate/i);
        return p;
    };
    let q=[0,0,0], hp=bins(h), ap=bins(a);
    hp.forEach((v,i)=>ap.forEach((w,j)=>{q[i>j?0:i===j?1:2]+=v*w;}));
    return q;
}
let markets=new Map();
for(const [date,home,away,book,h,d,a,url,sheet,stamp,start] of read('MarketLines.csv')){
    if(stamp && (!start || stamp>=start))throw Error('Quote must precede faceoff: '+url);
    let key=[date,home,away].join(';');
    if(!markets.has(key))markets.set(key,{date:dateKey(date), h:team(home),a:team(away), lines:[]});
    let inv=[1/h,1/d,1/a], sum=inv.reduce((x,y)=>x+y);
    markets.get(key).lines.push(inv.map(x=>x/sum));
}
for(const m of markets.values()){
    m.q=[0,1,2].map(i=>m.lines.reduce((a,line)=>a+line[i],0)/m.lines.length);
    // Translate the direction of the market into a goal differential at a common total.
    let lo=-1.7,hi=1.7;
    for(let i=0;i<32;i++){
        let delta=(lo+hi)/2, q=probabilities(2.5+delta,2.5-delta);
        if(q[0]-q[2]<m.q[0]-m.q[2])lo=delta;else hi=delta;
    }
    m.x=2.5+(lo+hi)/2;m.y=5-m.x;
}
function fit(before){
    const games=scores.filter(g=>g.date<before), prices=[...markets.values()].filter(g=>g.date<before);
    const n=clubs.length, att=Array(n).fill(0), allowed=Array(n).fill(0);
    let base=Math.log(2.5), home=.045;
    // Penalized Poisson likelihood; two equivalent games per independent fixture consensus.
    for(let iter=0;iter<240;iter++){
        let da=att.map(x=>-24*x), dd=allowed.map(x=>-24*x);
        let db=15*(Math.log(2.5)-base),dh=30*(.045-home);
        let mass=Array(n).fill(24);
        function observe(g,w){
            const eh=Math.exp(base+home+att[g.h]+allowed[g.a]),ea=Math.exp(base-home+att[g.a]+allowed[g.h]);
            let h=w*(g.x-eh),a=w*(g.y-ea);
            da[g.h]+=h;dd[g.a]+=h;da[g.a]+=a;dd[g.h]+=a;db+=h+a;dh+=h-a;
            mass[g.h]+=w*3;mass[g.a]+=w*3;
        }
        games.forEach(g=>observe(g,1));prices.forEach(g=>observe(g,2));
        for(let t=0;t<n;t++){att[t]+=.28*da[t]/mass[t];allowed[t]+=.28*dd[t]/mass[t];}
        let gamesMass=6*(games.length+2*prices.length);
        base+=.28*db/(15+gamesMass);home+=.28*dh/(30+gamesMass);
    }
    return {base,home,att,allowed};
}
function lateOutcome(h,a,pace){
    // 50 minutes of independent scoring, then 20 half-minute steps. A tie slows the last ten minutes.
    const size=65, mid=32, dist=new Float64Array(size);
    let hp=Math.exp(-h*5/6);
    for(let i=0;i<30;i++){
        let ap=Math.exp(-a*5/6);
        for(let j=0;j<30;j++){dist[mid+i-j]+=hp*ap;ap*=a*5/6/(j+1);}
        hp*=h*5/6/(i+1);
    }
    let next=new Float64Array(size);
    for(let tick=0;tick<20;tick++){
        next.fill(0);
        for(let k=1;k+1<size;k++){
            let scale=(k===mid?pace:1)/120;
            next[k]+=dist[k]*(1-(h+a)*scale);next[k+1]+=dist[k]*h*scale;next[k-1]+=dist[k]*a*scale;
        }
        dist.set(next);
    }
    let home=0,away=0;for(let i=0;i<mid;i++){away+=dist[i];home+=dist[mid+i+1];}
    return [home,dist[mid],away];
}
function goalRates(m,g){
    return [Math.exp(m.base+m.home+m.att[g.h]+m.allowed[g.a]),Math.exp(m.base-m.home+m.att[g.a]+m.allowed[g.h])];
}
function fitPace(m,prior){
    if(prior.length<30)return .80;
    const rates=prior.map(g=>goalRates(m,g));
    const ties=prior.filter(g=>g.x===g.y).length;
    const target=(ties+16*.20)/(prior.length+16);
    let lo=.35,hi=1;
    for(let round=0;round<7;round++){
        const pace=(lo+hi)/2;
        const freq=rates.reduce((s,r)=>s+lateOutcome(r[0],r[1],pace)[1],0)/rates.length;
        if(freq>target)lo=pace;else hi=pace;
    }
    return (lo+hi)/2;
}
const cached=new Map();
function fitted(before){
    if(!cached.has(before)){
        let m=fit(before);m.pace=fitPace(m,scores.filter(g=>g.date<before));cached.set(before,m);
    }
    return cached.get(before);
}
function estimate(m,g){
    const rates=goalRates(m,g);
    return lateOutcome(rates[0],rates[1],m.pace);
}
const brier=(q,g)=>q.reduce((s,v,i)=>s+(v-(i===(g.x>g.y?0:g.x===g.y?1:2)?1:0))**2,0);
const cutoff='2026-11-25', train=scores.filter(g=>g.date<cutoff), test=scores.filter(g=>g.date>=cutoff);
const model=fitted(cutoff), baseQ=[0,1,2].map(i=>train.filter(g=>(g.x>g.y?0:g.x===g.y?1:2)===i).length/train.length);
console.log('Holdout',train.length,test.length,'Brier model/base',test.reduce((s,g)=>s+brier(estimate(model,g),g),0)/test.length,test.reduce((s,g)=>s+brier(baseQ,g),0)/test.length);
let report=[['date','home','away','modelHome','modelDraw','modelAway','marketHome','marketDraw','marketAway','home60','away60']];
let errors=0;
for(const m of markets.values()){
    const s=scores.find(g=>g.date===m.date&&g.h===m.h&&g.a===m.a);
    if(!s)throw Error('Missing fixture '+m.date+' '+clubs[m.h]);
    let q=estimate(fitted(m.date),m);
    errors+=q.reduce((sum,p,i)=>sum+Math.abs(p-m.q[i]),0)/3;
    report.push([m.date,clubs[m.h],clubs[m.a],...q.map(p=>p.toFixed(5)),...m.q.map(p=>p.toFixed(5)),s.x,s.y]);
}
console.log('Market fixtures',markets.size,'MAE',errors/markets.size);
write('MarketValidation.csv',report);
const full=fitted('9999'), reference=read('BaseProfiles.csv');
write('TeamCalibration.csv',[['club','base','homeLog','attackLog','concedeLog','attack','defence','goalie','tempo','PP','PK','lateTiedPace'],...clubs.map((c,i)=>[c,full.base,full.home,full.att[i],full.allowed[i],...reference[i].slice(1,7),full.pace])]);
console.log('Season dates',scores[0].date,scores[scores.length-1].date,'total',scores.length);