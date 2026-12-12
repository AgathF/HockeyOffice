const fs=require('fs'),vm=require('vm');
vm.runInThisContext(fs.readFileSync(process.argv[2]||__dirname+'/node_modules/lamejs/lame.all.js','utf8'));
const S=32000,pi=2*Math.PI;
// Initial RNG state of the original effects pass.
let seed=556147983;function rand(){seed=seed*16807%2147483647;return seed/2147483647*2-1}
function save(name,out){
 let e=new lamejs.Mp3Encoder(1,S,80),arr=[];for(let i=0;i<out.length;i+=1152)arr.push(Buffer.from(e.encodeBuffer(out.subarray(i,i+1152))));
 arr.push(Buffer.from(e.flush()));fs.writeFileSync('Sound/'+name+'.mp3',Buffer.concat(arr))
}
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