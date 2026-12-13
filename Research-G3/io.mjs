import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
process.chdir(fileURLToPath(new URL('.',import.meta.url)));
export const as_of='2026-12-13',season='2026/27',base=process.env.G3_BASE||'../HockeyOffice-Rolling';
export const read=file=>fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'');
export const json=file=>fs.existsSync('inputs/'+file+'.json')?JSON.parse(read('inputs/'+file+'.json')):[];
export const txt=(file,v)=>fs.writeFileSync(file,v,'utf8');
export function csv(file,sep=','){
 let data=read(file).trimEnd()+'\n',v='',quoted=false,row=[],rows=[],keys;
 for(let i=0;i<data.length;i++){
    let c=data[i];
    if(c==='"'&&(quoted||!v)){if(quoted&&data[i+1]==='"'){v+=c;i++}else quoted=!quoted}
    else if(!quoted&&(c===sep||c==='\n')){row.push(v);v='';if(c==='\n'){
      if(!keys)keys=row;else if(row.length>1){if(row.length!==keys.length)throw Error(file+' '+row.length+' != '+keys.length+' '+row.join(';'));rows.push(Object.fromEntries(keys.map((k,j)=>[k,row[j]])))}row=[]}}
    else if(c!=='\r')v+=c;
 } if(quoted)throw Error(file+' unclosed quote');return rows
}
export const game=f=>csv(base+'/'+f+'.csv',';');
export function write(file,rows,keys=Object.keys(rows[0]||{})){
 function escape(v){v=String(v??'');return /[",\r\n]/.test(v)?'"'+v.replace(/"/g,'""')+'"':v}
 txt(file,keys.join(',')+'\r\n'+rows.map(r=>keys.map(k=>escape(r[k])).join(',')+'\r\n').join(''))
}
export const by=(a,k='id')=>Object.fromEntries(a.map(x=>[x[k],x]));
export const keyed=id=>({player_id:id,season,as_of});
export const legacy=csv('legacy.csv').filter(p=>!p.id.startsWith('academy-'));
export const norm=s=>s.toLowerCase().replace(/ё/g,'е').replace(/ [а-я]{1,3}\. /g,' ').replace(/[^a-zа-я]/g,'');
export const type=p=>({Вратарь:'G',Защитник:'D',Нападающий:'F'})[p.position];
export const clubnames={KHL:game('LeagueClubs').map(x=>x.club),VHL:Object.fromEntries(game('VhlClubs').map(x=>[x.id,x.name])),MHL:Object.fromEntries(game('YouthClubs').map(x=>[x.id,x.name])),FA:{'-1':'Свободные агенты'}};
