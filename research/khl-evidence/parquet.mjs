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
 const dir=join(local,'cache'), src=join(home,'Research-PlayerSkills-v5/research/skills5/local/parquet')
 fs.mkdirSync(dir,{recursive:true})
 const m=json(join(src,'manifest.json'))
 const cacheIndex={}
 for(const t of 'Profiles51 Evidence Inventory NewSources MissingSkills MissingSeasons People51'.split(' ')){
   const f=m.files.find(r=>r.table===t),b=fs.readFileSync(join(src,t+'.parquet'))
   check(hash(b)===f.sha256,t+' modified')
   const data=await read(b)
   check(data.length===f.rows,t+' rows')
   const text=data.map(r=>JSON.stringify(r)).join('\n')+'\n'
   save(join(dir,t+'.jsonl'),text)
   cacheIndex[t]=[hash(b),hash(text)]
   console.log(t,data.length)
 }
 save(join(dir,'cache.json'),JSON.stringify(cacheIndex))
}else if(process.argv[2]==='outputs'){
 const dir=join(local,'parquet')
 fs.mkdirSync(dir,{recursive:true})
 const files=[]
 for(const t of Object.keys(json(join(local,'tables.json')))){
   const b=fs.readFileSync(join(local,'tables',t+'.jsonl')),rows=b.toString().trimEnd().split('\n').map(l=>JSON.parse(l))
   const names=Object.keys(rows[0]),columns=names.map(name=>{
     const data=rows.map(r=>r[name]??null),nums=data.filter(v=>v!==null)
     let type='STRING'
     if(nums.length&&nums.every(v=>typeof v==='number'))type=nums.every(v=>Number.isInteger(v)&&Math.abs(v)<2**31)?'INT32':'DOUBLE'
     if(type==='STRING')for(let i=0;i<data.length;i++) if(data[i]!=null)data[i]=String(data[i])
     return {name,data,nullable:true,type}
   })
   const bytes=Buffer.from(parquetWriteBuffer({columnData:columns.map(({name,data})=>({name,data})),schema:schemaFromColumnData({columnData:columns}),
     rowGroupSize:8192,codec:'ZSTD',compressors:{ZSTD:b=>zstdCompressSync(b)},createdBy:'HockeyOffice KHL Evidence v1',
     kvMetadata:[{key:'cutoff_exclusive',value:'2026-08-01T00:00:00+03:00'},{key:'input_sha256',value:hash(b)}]}))
   const back=await read(bytes)
   check(back.length===rows.length,t)
   for(const c of columns)for(let i=0;i<rows.length;i++)check(back[i][c.name]===c.data[i],[t,c.name,i].join('/'))
   save(join(dir,t+'.parquet'),bytes)
   files.push({table:t,rows:rows.length,codec:'ZSTD',sha256:hash(bytes),fields:Object.fromEntries(columns.map(c=>[c.name,c.type]))})
   console.log(t,rows.length)
 }
 save(join(dir,'manifest.json'),JSON.stringify(files,null,2))
}else throw Error('use inputs or outputs')
