// Instrumental guitars, bass and kit. Run from repository root with path to lame.all.js.
const fs=require('fs'),vm=require('vm');
vm.runInThisContext(fs.readFileSync(process.argv[2]||__dirname+'/node_modules/lamejs/lame.all.js','utf8'));
const S=32000,tau=Math.PI*2,sin=Math.sin,exp=Math.exp;
let seed=93217;
const random=()=>((seed=seed*16807%2147483647)/2147483647),noise=()=>random()*2-1;
function play(title,tempo,sequence,lead,hard,b){
 const long=title.endsWith('3');
 const bars=sequence.length,beat=60/tempo,N=Math.round(S*beat*bars*4);
 const audio=()=>new Float32Array(N);
 const left=audio(),right=audio(),room=audio(),leadTrack=audio(),lowEnd=audio(),wall=[audio(),audio()],clean=[audio(),audio()];
 const midi=m=>440*Math.pow(2,(m-69)/12);
 // Delayed pluck excitation, separate pick and pickup combs, pitch drift and loss on each round trip.
 function string(bus,pos,m,duration,level,style,tuning=0,bend=0){
  let hz=midi(m+tuning+.018*noise()),period=S/hz;
  let start=Math.round((pos*beat+noise()*.004)*S)+N,samples=Math.floor(duration*beat*S);
  let length=2*Math.ceil(period+16),ring=new Float32Array(length),pick=.09+.21*random(),index=0;
  let smooth=0,prev=0;
  for(let i=0;i<period;i++){
   let x=i/period;
   smooth+=.52*(noise()-smooth);
   ring[length-1-i]=.56*smooth+.77*((x<pick?x/pick:(1-x)/(1-pick))-.5);
  }
  let damping=style=='mute'?.44:style=='bass'?.36:.20;
  let decay=style=='mute'?19:style=='lead'?1.1:style=='bass'?2.15:1.55;
  const feedback=exp(-decay/hz),pickup=Math.round(period*(style=='bass'?.26:.18));
  for(let i=0;i<samples;i++){
   let t=i/S;
   let pitch=.004*exp(-34*t)+(style=='lead'?.004*sin(tau*5.2*t)*Math.min(1,t*3)+bend*.056*Math.min(1,t*5):0);
   let delay=period*(1-pitch)-damping,j=Math.floor(delay),frac=delay-j;
   let k=(index+length-j)%length;
   let value=(1-frac)*ring[k]+frac*ring[(k+length-1)%length];
   ring[index]=feedback*((1-damping)*value+damping*prev);prev=value;
   let tone=value-.81*ring[(index+length-pickup)%length];
   tone+=.18*noise()*exp(-240*t);
   if(style=='bass')tone+=.49*sin(tau*hz*t)*exp(-1.65*t);
   bus[(start+i)%N]+=tone*level*Math.min(1,i/55,(samples-i)/Math.min(1200,samples*.3));
   index=(index+1)%length;
  }
 }
 // Speaker roll-off, midrange resonance, soft clipping, left/right tracking and room sends.
 function amp(bus,gain,level,pan,top,cut,send,mid){
  let lo=0,lp=0,lp2=0,l=0,h=0,dc=0;
  for(let i=0;i<N;i++){
   let x=bus[i];lo+=cut*(x-lo);
   let driven=Math.tanh((x-lo)*gain+.07)-.069886;
   lp+=top*(driven-lp);lp2+=top*(lp-lp2);
   l+=.073*(lp2-l);h+=.28*(lp2-h);
   let y=(lp2+mid*(h-l))*level;
   dc+=.006*(y-dc);y-=dc;
   left[i]+=y*(1-pan);right[i]+=y*(1+pan);room[i]+=send*y;
  }
 }
 function hit(kind,at,level,pan=0){
  const n=Math.floor(S*({kick:.43,snare:.46,hat:.11,open:.46,crash:2.4,tom:.65})[kind]);
  let start=N+Math.round((at*beat+noise()*.005)*S);
  let low=0,hi=0,body=0,slow=0;
  for(let i=0;i<n;i++){
   let t=i/S,r=noise(),x=0;
   low+=.35*(r-low);hi+=.69*(r-hi);slow+=.17*(r-slow);
   if(kind=='kick'){
    let phase=tau*(53*t+1.94*(1-exp(-48*t))+.42*(1-exp(-240*t)));
    x=1.28*sin(phase)*exp(-13*t)+.85*hi*exp(-180*t)+.23*sin(2*phase)*exp(-24*t);
   }else if(kind=='snare'){
    let phase=tau*(184*t+.95*(1-exp(-64*t)));
    x=(.71*sin(phase)+.27*sin(1.59*phase)+.19*sin(2.27*phase))*exp(-22*t)+
        (1.3*(low-slow)+.62*(r-low))*(exp(-13*t)+.9*exp(-95*t))+.4*r*exp(-330*t);
   }else if(kind=='tom'){
    let phase=tau*((111+pan*55)*t+.66*(1-exp(-43*t)));
    x=(sin(phase)+.30*sin(phase*1.52))*exp(-7*t)+.52*low*exp(-48*t);
   }else{
    let crash=kind=='crash',metal=sin(tau*4721*t)*sin(tau*8521*t)+sin(tau*6153*t)*sin(tau*11137*t);
    x=(r-hi+.094*metal*(.33+noise())+(hi-low)*.24)*exp(-(crash?2.45:kind=='hat'?38:11)*t);
   }
   let k=(start+i)%N;yMix(k,x*level*Math.min(1,i/16,(n-i)/100),pan,kind=='kick'?.07:kind=='snare'?.42:.19);
  }
 }
 function yMix(k,y,pan,send){left[k]+=y*(1-pan);right[k]+=y*(1+pan);room[k]+=send*y;}
 for(let bar=0;bar<bars;bar++){
  let t=4*bar,chord=sequence[bar],root=Math.abs(chord),minor=chord<0;
  let part=Math.floor(bar/4),fill=bar%4==3,peak=part%2==1||bar>=bars-4;
  const section=Math.floor(bar/8);
  const sparse=long&&(section===0||section===3||section===6);
  if(long)peak=section===2||section===5||section===7;
  let base=root<34?root+12:root;
  let third=minor?3:4;
  let voicing=[base,base+7,base+12,base+12+third,base+19,base+24];
  if(!hard||part==2||sparse){
   let arp=b?[0,2,3,4,1,3,4,2]:[0,1,2,4,3,2,1,3];
   if(long&&bar%2)arp=[0,2,4,3,5,4,2,1];
   arp.forEach((v,j)=>{if(!long||sparse||j%2===0)string(clean[0],t+j*.5,voicing[v],1.7,.84+.1*noise(),'clean');});
   [0,2.5].forEach((dt,k)=>voicing.slice(1,5).forEach((m,j)=>string(clean[1],t+dt+j*.023,m,k?1.4:2.4,.53,'clean',.064)));
  }
  let pattern=hard?(b?[0,.5,1.25,1.5,2,2.75,3,3.5]:[0,.5,.75,1,1.75,2,2.5,3,3.5]):[0,1.5,2.5];
  if(hard&&!peak&&part==2)pattern=[0,2.5];
  if(long)pattern=sparse?[0,2.5]:peak?[0,1.5,2,2.75,3.5]:bar%2?[0,.75,1,1.5,2.5,3.5]:[0,.5,1.5,2,3,3.5];
  for(let side=0;side<2;side++)pattern.forEach((dt,i)=>{
   let mute=hard&&dt!=0&&dt!=2&&dt!=1.25&&dt!=1.75&&dt!=3;
   let dur=(pattern[i+1]||4)-dt;
   let r=root+(fill&&dt>=3.5?2:0);
   let notes=mute?[r]:[r,r+7,r+12];
   let lvl=long?(sparse?.12:peak?.95:.64):hard?1:peak?.8:.26;
   if(!hard&&!peak&&i>0&&!long)return;
   notes.forEach((m,j)=>string(wall[side],t+dt+.012*j+.007*side,m,mute?dur*.79:hard||peak?dur*.99:3.85,lvl*(j==2?.59:.9),mute?'mute':'open',side?.045:-.043));
  });
  let bass=hard?[0,.5,1,1.5,2,2.5,3,3.5]:b?[0,.75,1.5,2,3,3.5]:[0,1.5,2,2.75,3.5];
  if(long)bass=sparse?[0,2,3.5]:bar%2?[0,.75,1.5,2,3,3.5]:[0,.5,1.5,2,2.5,3.5];
  bass.forEach((d,i)=>string(lowEnd,t+d,root-12+(i==bass.length-1?(fill?7:12):0),((bass[i+1]||4)-d)*.98,1,'bass'));
  let kicks=hard?(b?[0,.5,1.5,2,2.75,3.5]:[0,.75,1.5,2,2.5]):b?[0,1.5,2,2.75]:[0,1.5,2.5];
  if(long)kicks=sparse?[0,2.5]:bar%2?[0,.75,1.5,2,3.5]:[0,1.5,2,2.75];
  if(long&&bar<4)continue;
  kicks.forEach(d=>hit('kick',t+d,.62));
  hit('snare',t+1.018,sparse?.24:.58);if(!fill)hit('snare',t+3.015,sparse?.32:.65);
  if(bar%2==1)hit('snare',t+2.72,.13);
  if(bar%4==0)hit('crash',t,.5,part%2?.37:-.35);
  for(let k=0;k<8;k++)if(!fill||k<6)hit(k==7&&peak?'open':'hat',t+k/2,(k%2==0?.33:.20)+.025*noise(),-.27);
  if(fill){hit('snare',t+3,.6);hit('snare',t+3.25,.36);hit('tom',t+3.5,.51,.4);hit('tom',t+3.75,.6,-.46);}
  if(long){
   // Chord-tone responses and held bends alternate with a rhythm-only verse.
   if([1,2,4,5,7].includes(section)){
    let m=root+24;
    if(bar%4===0)string(leadTrack,t+.5,m+7,2.95,.58,'lead',.01,1);
    if(bar%4===1){string(leadTrack,t,m+third,1.4,.51,'lead');string(leadTrack,t+1.5,m,2.2,.65,'lead');}
    if(bar%4===2){string(leadTrack,t+.75,m+12,1.1,.48,'lead');string(leadTrack,t+2,m+7,1.65,.53,'lead');}
    if(peak&&bar%4===3)string(leadTrack,t,m+5,3.35,.56,'lead',0,2);
   }
  }else if(bar>=2&&(!hard||peak||part==2)){
   let melody=lead[bar%lead.length];
   for(let [offset,note,len,bend] of melody)string(leadTrack,t+offset,note,len,.78,'lead',.02,bend||0);
  }
 }
 amp(lowEnd,1.7,.49,0,.18,.002,.025,.05);
 for(let j=0;j<2;j++){
  amp(clean[j],1.85,.215,j?.48:-.5,.58,.019,.36,.33);
  amp(wall[j],long?(hard?9:5.8):hard?16:3.3,long?(hard?.20:.165):hard?.255:.137,j?.76:-.77,.44,.037,.14,.56);
 }
 amp(leadTrack,hard?9:4,.234,.025,.45,.025,.65,.41);
 for(let i=0;i<N;i++){
  let j=(i+Math.round(beat*.75*S))%N;
  left[j]+=room[i]*.15;right[(j+591)%N]+=room[i]*.14;
 }
 for(let d of [941,1387,1711,2001,2257,3139,3547,4657,5981]){
  let tail=0;
  for(let i=0;i<N;i++){
   let read=(i+d)%N;tail+=.35*(room[i]-tail);
   let wet=.10*tail;
   if(d%3==1)left[read]+=wet;else right[read]+=wet*.8;
   room[read]+=.07*tail;
  }
 }
 const l=new Int16Array(N),r=new Int16Array(N);
 let sq=0;
 for(let i=0;i<N;i++){
  l[i]=28600*Math.tanh(left[i]*1.26);r[i]=28600*Math.tanh(right[i]*1.26);
  sq+=l[i]*l[i]+r[i]*r[i];
 }
 // Preserve the random stream for the rink tracks, but never overwrite the menu masters.
 if(title.startsWith('lobby'))return;
 let e=new lamejs.Mp3Encoder(2,S,112),arr=[];
 for(let i=0;i<N;i+=1152)arr.push(Buffer.from(e.encodeBuffer(l.subarray(i,i+1152),r.subarray(i,i+1152))));
 arr.push(Buffer.from(e.flush()));fs.mkdirSync('build/legacy-audio',{recursive:true});
 fs.writeFileSync('build/legacy-audio/'+title+'.mp3',Buffer.concat(arr));
 console.log(title,N/S,10*Math.log10(sq/(2*N*32768**2)));
}
const slow=[[[0,59,1.4],[1.5,62,.44],[2,64,1.95]],[[.5,67,1],[1.5,64,.4],[2,62,1.7]],[[0,57,.67],[1,60,1.2],[2.5,64,1.4]],[[0,62,2],[2.5,57,.45],[3,59,.95]]];
const bright=[[[0,64,1.2],[1.5,69,2.45]],[[0,67,1],[1,64,.95],[2,60,1.9]],[[.5,62,.5],[1,64,1.35],[2.5,69,.9],[3.5,67,.4]],[[0,62,2.3],[2.5,64,1.4]]];
const drive=[[[0,64,1.8],[2,67,.9],[3,69,.8]],[[0,69,1.6,2],[1.75,67,.7],[2.5,64,1.4]],[[0,59,.9],[1,62,.45],[1.5,64,.8],[2.5,62,1.4]],[[0,57,1.45],[1.5,59,.44],[2,62,1.85]]];
const heavy=[[[0,62,.8],[1,65,1.8],[3,69,.8]],[[0,67,1.25],[1.5,65,.4],[2,62,1.9]],[[.5,60,.75],[1.5,62,.4],[2,65,1.75]],[[0,64,2,1],[2.5,62,1.35]]];
if(!process.argv.includes('--long-only')){
play('lobby1',82,[-40,31,-33,38,-40,31,36,38,-40,31,-33,38,36,31,-33,38],slow,false,false);
play('lobby2',98,[-33,36,41,31,-33,36,41,31,-33,36,-38,40,41,36,-38,40],bright,false,true);
play('ice1',134,[-28,31,36,38,-28,31,36,38,-28,31,36,38,-28,31,36,38,36,31,-33,38,-28,31,36,38],drive,true,false);
play('ice2',154,[-26,29,34,36,-26,29,34,36,38,41,34,36,-26,29,34,36,34,36,29,33,-26,29,34,36],heavy,true,true);
}
const verse=[-40,36,31,38,-40,36,-33,38],lift=[36,38,-40,31,36,-33,38,38],hook=[31,38,-40,36,31,38,36,36];
play('lobby3',88,[...verse,...lift,...hook,-33,36,31,38,-33,36,38,38,...verse,...hook],[],false,true);
const low=[-28,-28,31,33,-28,31,36,38],high=[36,31,38,-28,36,31,33,38],turn=[-33,36,-28,-28,-33,31,36,38];
play('ice3',122,[...low,...turn,...high,...turn,...low,...high,...low,...high],[],true,false);
