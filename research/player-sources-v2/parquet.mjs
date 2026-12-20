// Private Parquet inputs and outputs, no network or application dependencies.
import fs from 'node:fs'
import {join,dirname,resolve} from 'node:path'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {createHash} from 'node:crypto'
import {createRequire} from 'node:module'
import {zstdCompressSync,zstdDecompressSync} from 'node:zlib'
const here=dirname(fileURLToPath(import.meta.url)), home=resolve(here,'../../..'), local=join(here,'local')
const require=createRequire(join(process.env.HO_PARQUET_DEPS||join(home,'Research-NHL-v3/research/nhl/local/deps'),'package.json'))
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(require.resolve('hyparquet-writer')))
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(require.resolve('hyparquet')))
const hash=b=>createHash("sha256").update(b).digest("hex")
const check=(x,msg)=>{if(!x)throw Error(msg)}
const read=async buf=>{
 const file=buf.buffer.slice(buf.byteOffset,buf.byteOffset+buf.length)
 const m=parquetMetadata(file)
 check(m.row_groups.every(g=>g.columns.every(c=>c.meta_data.codec==='ZSTD')),'codec')
 return parquetReadObjects({file,compressors:{ZSTD:b=>zstdDecompressSync(b)}})
}
const json=f=>JSON.parse(fs.readFileSync(f,'utf8'))
const save=(f,s)=>{fs.writeFileSync(f+'.tmp',s);fs.renameSync(f+'.tmp',f)}
fs.mkdirSync(local,{recursive:true})
if(process.argv[2]==='inputs'){
 const dir=join(local,'evidence'),src=join(home,'Research-KHL-Evidence-v1/research/khl-evidence/local/parquet')
 fs.mkdirSync(dir,{recursive:true})
 for(const {table:t,sha256,rows} of json(join(src,'manifest.json'))){
   const b=fs.readFileSync(join(src,t+'.parquet'));check(hash(b)===sha256,t)
   const data=await read(b);check(data.length===rows,t)
   save(join(dir,t+'.jsonl'),data.map(x=>JSON.stringify(x)).join('\n')+'\n')
 }
}else if(process.argv[2]==='outputs'){
 const dir=join(local,'parquet')
 fs.mkdirSync(dir,{recursive:true})
 const files=[]
 for(const t of fs.readdirSync(join(local,'tables')).filter(x=>x.endsWith('.jsonl')&&fs.statSync(join(local,'tables',x)).size).sort().map(x=>x.slice(0,-6))){
   const b=fs.readFileSync(join(local,'tables',t+'.jsonl')),rows=b.toString().trimEnd().split('\n').map(l=>JSON.parse(l))
   const dest=join(dir,t+'.parquet'), stamp=join(dir,t+'.verified.json')
   if(fs.existsSync(stamp)&&fs.existsSync(dest)){
     const prior=json(stamp)
     if(prior.input===hash(b)&&hash(fs.readFileSync(dest))===prior.file.sha256){files.push(prior.file);continue}
   }
   const names=[...new Set(rows.flatMap(r=>Object.keys(r)))],columns=names.map(name=>{
     const data=rows.map(r=>r[name]??null),nums=data.filter(v=>v!==null)
     let type='STRING'
     if(nums.length&&nums.every(v=>typeof v==='number'))type=nums.every(v=>Number.isInteger(v)&&Math.abs(v)<2**31)?'INT32':'DOUBLE'
     if(type==='STRING')for(let i=0;i<data.length;i++) if(data[i]!=null)data[i]=String(data[i])
     return {name,data,nullable:true,type}
   })
   const bytes=Buffer.from(parquetWriteBuffer({columnData:columns.map(({name,data})=>({name,data})),schema:schemaFromColumnData({columnData:columns}),
     rowGroupSize:8192,codec:'ZSTD',compressors:{ZSTD:b=>zstdCompressSync(b)},createdBy:'HockeyOffice PlayerSources v2',
     kvMetadata:[{key:'cutoff_exclusive',value:'2026-08-01T00:00:00+03:00'},{key:'input_sha256',value:hash(b)}]}))
   const back=await read(bytes)
   check(back.length===rows.length,t)
   for(const c of columns)for(let i=0;i<rows.length;i++)check(back[i][c.name]===c.data[i],[t,c.name,i].join('/'))
   save(join(dir,t+'.parquet'),bytes)
   files.push({table:t,rows:rows.length,codec:'ZSTD',sha256:hash(bytes),fields:Object.fromEntries(columns.map(c=>[c.name,c.type]))})
   save(stamp,JSON.stringify({input:hash(b),file:files.at(-1)})); console.log(t,rows.length)
 }
 save(join(dir,'manifest.json'),JSON.stringify(files,null,2))
}else throw Error('use inputs or outputs')
