const fs=require('fs'),vm=require('vm');
vm.runInThisContext(fs.readFileSync(process.argv[2]||__dirname+'/node_modules/lamejs/lame.all.js','utf8'));
const S=32000,pi=2*Math.PI;
let seed=31048;function rand(){seed=seed*16807%2147483647;return seed/2147483647*2-1}
function track(name,bpm,roots,mel,hard,alt){
 let beat=60/bpm,N=Math.round(S*beat*64),mix=new Float32Array(N);
 function render(start,dur,fn,gain){
  let j=Math.round(start*beat*S)+N;
  for(let i=0;i<dur*S;i++)mix[(j+i)%N]+=gain*fn(i/S,i)
 }
 function pick(n,at,beats,gain,type){
  let hz=440*2**((n-69)/12)*(1+rand()*.0016),len=beats*beat,lp=0,lp2=0;
  render(at,len,(t,i)=>{
    let a=pi*hz*t+.038*Math.sin(32*t)*(type===2?3:1),dec=Math.exp(-t*(type===0?1.75:1.04));
    let raw=Math.sin(a)+.46*Math.sin(2*a+.13)+.29*Math.sin(3.002*a+.48)+.17*Math.sin(4.01*a)+.11*Math.sin(5.016*a)+.047*Math.sin(7.034*a);
    let wave=type===1?.7*Math.sin(a)+.21*Math.sin(a*2)+.08*Math.sin(a*3):Math.tanh(raw*dec*(type===3?4:type===2?1.5:.85)+.05)*.89;
    lp+=.36*(wave-lp);lp2+=.4*(lp-lp2);
    return lp2*dec*Math.min(1,t*260,(len-t)*24)
  },gain)
 }
 function drums(at,type,g){
  let d=[.32,.24,.093,1.35][type],last=0,lp=0;
  render(at,d,t=>{let noise=rand(),hp=noise-last;last=noise;lp+=.39*(noise-lp);
   return type===0?(Math.sin(pi*(51*t+2.55*(1-Math.exp(-45*t))))+.3*noise*Math.exp(-300*t))*Math.exp(-14*t):
   type===1?(.63*Math.sin(pi*188*t)*Math.exp(-26*t)+1.2*lp+.2*hp)*Math.exp(-16*t):
   hp*Math.exp(-(type===2?39:4.7)*t)*(.58+.16*Math.sin(82*t))
  },g)
 }
 for(let bar=0;bar<16;bar++){
  let start=bar*4,r=roots[bar%roots.length],big=bar%8>=4;
  for(let j=0;j<8;j++){
    let t=start+j/2+rand()*.005;
    if(bar%4===0&&j===0)drums(t,3,hard?.115:.06)
    drums(t,2,(j%2?.052:.09)*(hard?1:.64));
    if((hard?[0,3,4,6]:[0,4,7]).includes(j))drums(t,0,.52);
    if(j==2||j==6)drums(t,1,hard?.34:.24);
    if(bar%4==3&&j>=6){drums(t+.25,1,.18);if(hard)drums(t,0,.4)}
    if(j%2==0||hard)pick(r+(j==7?7:0),t,hard?.52:.99,.255,1);
    if(hard){
      if((alt?[0,1,3,4,6,7]:[0,2,3,4,5,7]).includes(j)){
       let dur=j==0||j==4?.87:.30;
       [12,19,24].forEach((n,k)=>pick(r+n+(j==7&&big?2:0),t+k*.007,dur,k===0?.178:.119,3))
      }
    }else{
      let notes=[12,19,24,31,26,24,19,26];pick(r+notes[j],t,1.6,.105,0);
      if(j==0||j==4)[12,19,24].forEach((n,k)=>pick(r+n,t+k*.018,1.98,.065,0))
    }
    let note=mel[(bar%4)*8+j];
    if(note>0){
      let len=mel[(bar%4)*8+j+1]>0?.48:1.18;
      pick(note+(big&&bar%4==3?12:0),t,len,hard?.142:.14,2);
      pick(note,t+.75,len,.036,0);pick(note,t+1.5,len,.015,0);
    }
  }
 }
 let out=new Int16Array(N),last=0;
 for(let j=0;j<N;j++){last+=.009*(mix[j]-last);out[j]=Math.tanh((mix[j]-last)*1.45)*25500}
 save(name,out)
}
function save(name,out){
 // Preserve the random stream for the rink tracks, but never overwrite the menu masters.
 if(name.startsWith('lobby'))return;
 let e=new lamejs.Mp3Encoder(1,S,80),arr=[];for(let i=0;i<out.length;i+=1152)arr.push(Buffer.from(e.encodeBuffer(out.subarray(i,i+1152))));
 arr.push(Buffer.from(e.flush()));fs.writeFileSync('Sound/'+name+'.mp3',Buffer.concat(arr))
}
track('lobby1',84,[40,36,31,38,33,36,31,38],[71,0,0,67,0,64,0,0,67,0,64,0,62,0,0,0,59,0,62,0,67,0,69,0,66,0,0,62,0,0,0,0],false,false);
track('lobby2',96,[33,29,36,31,33,29,38,31],[64,0,69,0,72,0,0,71,69,0,65,0,0,0,0,0,64,0,67,0,72,0,0,0,71,0,67,0,62,0,64,0],false,true);
track('ice1',152,[28,28,31,33,36,31,38,35],[64,0,0,0,67,66,64,0,59,0,0,0,62,0,59,0,67,0,71,0,74,0,71,0,69,0,67,66,64,0,0,0],true,false);
track('ice2',168,[26,29,31,33,34,29,36,33],[62,0,65,0,69,0,67,65,60,0,0,0,65,0,64,0,67,0,0,0,70,0,69,0,64,0,61,0,57,0,0,0],true,true);
for(let [n,d,ns] of [['click',.08,[870,1160]],['close',.21,[610,408]],['sign',.62,[392,494,587,784]],['goal',1.8,[220,277,330]],['whistle',.38,[2160,2280]],['shot',.17,[170,130]]]){
 let out=new Int16Array(Math.round(S*d)),lp=0;
 for(let i=0;i<out.length;i++){
 let t=i/S,v=0;lp+=.47*(rand()-lp);
 ns.forEach((f,j)=>{let x=t-(n==='sign'?.112:n==='close'?.075:0)*j;if(x<0)return;
 let a=pi*f*x;
 v+=n==='goal'?Math.tanh(2.4*Math.sin(a+.18*Math.sin(t*35)))*Math.min(1,x*15)*(.72+.18*Math.cos(8*x)):n==='whistle'?Math.sin(a+1.25*Math.sin(t*113))*Math.min(1,x*48):Math.sin(a)*Math.exp(-x*(n==='sign'?9:37))});
 if(n==='goal')v+=1.2*lp;if(n==='shot')v+=3.8*lp*Math.exp(-42*t);
 out[i]=Math.min(1,Math.max(-1,v*.36))*23500*Math.min(1,(d-t)*8,t*900);
 }save(n,out)
}