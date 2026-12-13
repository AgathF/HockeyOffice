import {csv,game,legacy,by,write,keyed,type,txt} from './io.mjs';
import fs from 'node:fs';
import assert from 'node:assert/strict';
export const S=csv('skaters.csv'),G=csv('goalies.csv'),skills=[...S,...G];
export const registry=by(skills,'key');
export let clamp=(v,l=1,r=99)=>Math.max(l,Math.min(v,r)), mean=x=>x.reduce((a,b)=>a+b,0)/x.length;
const roles={
 F:'skating:10 acceleration:6 dribbling:7 passing:12 reception:7 finishing:12 long_shot:5 net_front:4 hockey_sense:8 off_puck:7 positioning:4 stick_check:4 puck_battle:6 strength:3 speed:5',
 D:'skating:8 speed:4 passing:12 reception:6 long_shot:4 stick_check:12 shot_block:10 positioning:14 anticipation:7 balance:5 strength:6 puck_battle:8 hockey_sense:4',
 C:'faceoff:12 passing:15 reception:8 hockey_sense:16 teamwork:8 skating:8 off_puck:8 positioning:8 stick_check:7 puck_battle:10',
 wing:'speed:12 acceleration:8 off_puck:12 finishing:14 dribbling:9 net_front:8 reception:9 skating:10 passing:9 puck_battle:9',
 PP:'passing:16 reception:13 hockey_sense:15 off_puck:10 creativity:8 long_shot:10 finishing:10 net_front:6 coordination:6 decisiveness:6',
 PK:'positioning:19 anticipation:15 stick_check:11 shot_block:11 skating:9 acceleration:6 concentration:9 endurance:8 teamwork:7 discipline:5',
 shutdown:'positioning:15 stick_check:13 shot_block:8 puck_battle:12 anticipation:10 balance:8 strength:7 discipline:8 teamwork:9 endurance:5 recovery:5',
 finisher:'finishing:24 net_front:15 off_puck:15 reception:12 coordination:10 decisiveness:7 composure:7 long_shot:5 dexterity:5',
 transition:'passing:18 skating:13 reception:11 hockey_sense:12 speed:8 acceleration:6 agility:7 balance:5 dribbling:7 anticipation:8 teamwork:5',
 point:'long_shot:20 passing:17 hockey_sense:14 reception:11 coordination:8 positioning:8 anticipation:7 composure:7 skating:8',
 shootout:'shootout:65 composure:15 creativity:10 dexterity:10',
 captain:'leadership:50 teamwork:20 composure:15 discipline:15',
 load:'natural_fitness:40 recovery:30 endurance:30',
 forecheck:'aggression:10 acceleration:15 speed:10 stick_check:17 puck_battle:14 positioning:10 agility:8 endurance:8 discipline:8',
 G:'g_glove:6 g_blocker:6 g_pads:7 g_stick:3 g_five_hole:4 g_rebound_control:7 g_puck_freeze:4 g_angle:7 g_post:5 g_breakaway:4 g_behind_net:2 g_shot_read:7 g_pass_read:5 g_positioning:9 g_concentration:4 g_composure:2 g_communication:2 g_reaction:7 g_lateral:5 g_flexibility:2 g_balance:2',
 G_PK:'g_lateral:18 g_pass_read:14 g_positioning:11 g_rebound_control:14 g_shot_read:10 g_angle:9 g_reaction:8 g_post:6 g_pads:6 g_concentration:4',
 G_solo:'g_breakaway:22 g_shootout:20 g_balance:12 g_flexibility:10 g_reaction:10 g_five_hole:10 g_pads:8 g_composure:8',
 G_load:'g_endurance:42 g_recovery:38 g_concentration:20'
};
export const weights=Object.fromEntries(Object.entries(roles).map(([role,desc])=>[role,Object.fromEntries(desc.split(' ').map(item=>{let [k,w]=item.split(':');assert.ok(registry[k]);return [k,+w]}))]));
export function rating(s,r){let rows=Object.entries(weights[r]);return rows.reduce((a,[k,w])=>a+w*s[k],0)/rows.reduce((a,[,w])=>a+w,0)}
// Source features are names, never offsets into a new profile.
export const map={
 dribbling:'a3 a3 a0',skating:'a0',reception:'a3 a3 a2',passing:'a2',long_shot:'a1',finishing:'a1 a1 a3',net_front:'a3 a5 a1',faceoff:'faceoff',stick_check:'a4 a4 a3',shot_block:'a4 a4 a5',shootout:'a1 a3',aggression:'contact',hockey_sense:'hockey_sense',positioning:'a4',off_puck:'a0 a2 a1',creativity:'a2 a3',anticipation:'a4 a2',teamwork:'teamwork',concentration:'a4 a3',leadership:'leadership',decisiveness:'a2 a0 a3',composure:'a1 a2 a4',discipline:'discipline',speed:'a0',acceleration:'a0 a0 a5',agility:'a0 a0 a3',balance:'a0 a5',strength:'a5',endurance:'a0 a5',recovery:'a0 a5 a4',dexterity:'a3 a3 a0',coordination:'a3 a0 a2',puck_battle:'a5 a5 a3',natural_fitness:'natural_fitness',
 g_glove:'a1',g_blocker:'a1',g_pads:'a1 a0',g_stick:'a2',g_five_hole:'a5',g_rebound_control:'a3',g_puck_freeze:'a3 a3 a1',g_angle:'a4',g_post:'a4 a5',g_breakaway:'a5 a4 a1',g_behind_net:'a2 a0',g_shootout:'a5 a1',g_shot_read:'a4 a1',g_pass_read:'a4 a0',g_positioning:'a4',g_concentration:'a4 a3',g_composure:'a4 a5 a3',g_communication:'teamwork',g_reaction:'a1',g_lateral:'a0',g_flexibility:'a0 a5',g_balance:'a0 a4',g_endurance:'a0 a5',g_recovery:'a0 a3'
};
export const projection=(p,k)=>mean(map[k].split(' ').map(f=>+p[f]));
export const goalie=p=>type(p)==='G';
export function migrate(p){
 if(p.schema===1){assert.equal(Object.keys(p.skills).length,goalie(p)?24:34);for(let {key} of goalie(p)?G:S)assert.ok(Number.isInteger(p.skills[key])&&p.skills[key]>=1&&p.skills[key]<=99);return p}
 if(p.schema!==undefined&&p.schema!==0)throw Error('Unsupported profile schema');
 if(!type(p))throw Error('Unknown position');
 let skills={};
 for(let {key:k} of goalie(p)?G:S){
 let x=projection(p,k);
 if(k==='faceoff'&&!(x>0))x=75;
 assert.ok(x>0&&x<=100,k);skills[k]=clamp(Math.round(x))}
 return {...p,schema:1,skills}
}
const cohort=p=>p.league+'-'+type(p);
const stats=game('PlayerRates').filter(r=>r.season==='2025'),rate=by(stats);
const players=by(legacy);
const junior={};
for(let lg of ['VHL','MHL']){
 let file='lines-'+lg.toLowerCase()+'/stats.csv';
 if(!fs.existsSync(file))continue;
 let rows=csv(file).filter(x=>/^\d+$/.test(x.faceoffs)&&/^\d+$/.test(x.won)&&+x.won<=+x.faceoffs&&players[x.player_id]?.league===lg);
 let sum=(a,f)=>a.reduce((s,x)=>s+Number(x[f]),0),mu=sum(rows,'won')/sum(rows,'faceoffs');
 for(let [id,a] of Object.entries(Object.groupBy(rows,x=>x.player_id))){
 let y=sum(a,'won'),n=sum(a,'faceoffs'),K=80;
 if(n)junior[id]={y,n,mu,K,slope:115,den:'draws',delta:(y+K*mu)/(n+K)-mu,rel:n/(n+K),source:file+'#'+id}
 }
}
const feats={
 faceoff:['drawsWon','draws',80,115],
 shot_block:['blocks','min',360,2.4],
 aggression:['hits','min',360,3],
 discipline:['minor','min',520,-20],
 passing:['assists','min',720,7]
};
function stat(r,num,den){if(!r||r[num]==='')return null;let n=den==='min'?r.seconds/60:+r[den];return n>0?{n,y:+r[num]}:null}
function feature(p,k){
 if(k==='faceoff'&&junior[p.id])return junior[p.id];
 if(!feats[k]||p.league!=='KHL')return null;
 let [num,den,K,slope]=feats[k],x=stat(rate[p.id],num,den);
 if(!x)return null;
 let a=stats.filter(r=>players[r.id]&&!goalie(players[r.id])&&(den==='draws'||type(players[r.id])===type(p))).map(r=>stat(r,num,den)).filter(Boolean);
 let mu=a.reduce((s,z)=>s+z.y,0)/a.reduce((s,z)=>s+z.n,0);
 let factor=den==='min'?60:1,delta=factor*((x.y+K*mu)/(x.n+K)-mu);
 return {...x,mu:mu*factor,K,slope,delta,rel:x.n/(x.n+K),num,den}
}
export const round=(n,d=3)=>+n.toFixed(d);
function main(){
 let views=by(csv('players.csv'),'player_id'),estimates=[],wide=[],out=[],params=[],roleRows=[],cohortRows=[];
 for(let [role,ws] of Object.entries(weights))for(let [k,w] of Object.entries(ws))roleRows.push({role,key:k,weight:w,total:Object.values(ws).reduce((a,b)=>a+b,0)});
 write('role-weights.csv',roleRows);
 for(let {key:k} of skills){assert.ok(roleRows.some(x=>x.key===k),k);let [num='',den='',K='',slope='']=feats[k]||[];params.push({key:k,legacy_features:map[k],metric:num,exposure:den,k:K,slope,unit:'points_1_99'})}
 write('skill-parameters.csv',params);
 let valid=legacy.filter(p=>views[p.id].import_status!=='HOLD');
 let groups=Object.groupBy(valid,cohort);
 let prior={};for(let [group,ps] of Object.entries(groups)){
 for(let {key:k} of goalie(ps[0])?G:S){
 let a=ps.map(p=>projection(p,k)).filter(x=>x>0);
 let value=k==='faceoff'?75:mean(a);prior[group+k]=value;cohortRows.push({group,key:k,prior:round(value,6),n:k==='faceoff'?0:a.length})
 }}
 write('cohorts.csv',cohortRows);
 for(let p of valid){
 let s={},context=keyed(p.id),group=cohort(p);
 for(let {key:k} of goalie(p)?G:S){
 let mu=prior[group+k],base=projection(p,k),f=feature(p,k),specific=['discipline','leadership','teamwork','natural_fitness','hockey_sense'].includes(k);
 let scenario=k==='faceoff'?mu:mu+(base-mu)*(specific?1:0.80);
 let mode=k==='faceoff'?'neutral_prior':'legacy_prior',conf='low';
 if(f){scenario=mu+clamp(f.delta*f.slope,-16,16);mode='stat_proxy';if(f.rel>=.5&&k!=='passing')conf='medium'}
 let value=clamp(Math.round(scenario));s[k]=value;
 estimates.push({...context,key:k,value,method:mode,confidence:conf,group,source_season:f&&!f.source?'2025/26':'2026/27',source:f?.source|| (f?'HockeyOffice-Rolling/PlayerRates.csv#'+p.id+'-2025':'legacy.csv#'+p.id),observed:f?.y,exposure:f?round(f.n,4):'',group_rate:f?round(f.mu,6):'',weight:f?round(f.rel,5):'',prior:round(mu,5),legacy_projection:k==='faceoff'?'':round(base,3),raw:round(scenario,5)})
 }
 wide.push({...context,...s});
 let rr={...context,league:p.league,name:p.name,position:type(p),legacy_ovr:p.overall};
 for(let r in weights)if(r.startsWith('G')===goalie(p))rr[r]=round(rating(s,r),2);
 rr.ovr=Math.round(rr[type(p)]);rr.delta=rr.ovr-p.overall;out.push(rr)
 }
 write('skill-estimates.csv',estimates);write('profiles.csv',wide,['player_id','season','as_of',...skills.map(s=>s.key)]);
 write('ratings.csv',out,['player_id','season','as_of','league','name','position','legacy_ovr','ovr','delta',...Object.keys(weights)]);
 let aggs=[];for(let [g,a] of Object.entries(Object.groupBy(out,x=>x.league+'-'+x.position))){
 let vals=a.map(x=>+x.ovr);aggs.push({group:g,n:a.length,old_mean:round(mean(a.map(x=>+x.legacy_ovr))),new_mean:round(mean(vals)),min:Math.min(...vals),max:Math.max(...vals),mae:round(mean(a.map(x=>Math.abs(x.delta)))),max_abs_delta:Math.max(...a.map(x=>Math.abs(x.delta)))})}
 write('model-coverage.csv',aggs);
 let pair=out.filter(x=>x.league==='KHL'&&x.position==='F').flatMap((a,i,x)=>x.slice(i+1).filter(b=>a.ovr===b.ovr).map(b=>[a,b])).sort(([a,b],[c,d])=>((d.finisher-d.shutdown)-(c.finisher-c.shutdown))-((b.finisher-b.shutdown)-(a.finisher-a.shutdown)));
 write('same-overall.csv',pair[0]);console.log('profiles',wide.length,'cells',estimates.length,'proxy',estimates.filter(x=>x.method==='stat_proxy').length)
}
if(process.argv[1].endsWith('model.mjs'))main();
