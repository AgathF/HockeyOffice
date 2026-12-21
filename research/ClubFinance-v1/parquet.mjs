import fs from 'node:fs'
import {join,resolve} from 'node:path'
import {createRequire} from 'node:module'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {zstdCompressSync,zstdDecompressSync} from 'node:zlib'
import {createHash} from 'node:crypto'
import assert from 'node:assert/strict'
const dir=fileURLToPath(new URL('.',import.meta.url))
const dep=process.env.HO_PARQUET_DEPS||resolve(dir,'../../../Research-NHL-v3/research/nhl/local/deps')
const requireFrom=createRequire(join(fs.existsSync(dep)?dep:dir,'package.json'))
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(requireFrom.resolve('hyparquet-writer')))
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(requireFrom.resolve('hyparquet')))
const hash=b=>createHash('sha256').update(b).digest('hex')
const read=name=>JSON.parse(fs.readFileSync(join(dir,'local',name+'.json'),'utf8'))
const out=join(dir,'outputs','clubfinance-v1','parquet')
fs.mkdirSync(out,{recursive:true})
const manifest=[]
for(const name of read('index')){
 const rows=read(name)
 const columns=[...new Set(rows.flatMap(r=>Object.keys(r)))].map(name=>{
   const data=rows.map(r=>r[name]??null),values=data.filter(x=>x!=null)
   const number=values.length&&values.every(x=>typeof x==='number')
   let type=number?(values.every(x=>Number.isInteger(x)&&Math.abs(x)<2147483648)?'INT32':'DOUBLE'):'STRING'
   if(['amount','low','high','cash','arrears','emergency','net','revenue','expenses'].includes(name)&&number)type='DOUBLE'
   if(type==='STRING')for(let j=0;j<data.length;j++)if(data[j]!==null)data[j]=String(data[j])
   return {name,data,type,nullable:true}
 })
 const buf=Buffer.from(parquetWriteBuffer({columnData:columns.map(({name,data})=>({name,data})),schema:schemaFromColumnData({columnData:columns}),
    rowGroupSize:4096,codec:'ZSTD',compressors:{ZSTD:b=>zstdCompressSync(b)},createdBy:'HockeyOffice ClubFinance v1',
    kvMetadata:[{key:'cutoff_exclusive',value:'2026-08-01T00:00:00+03:00'}]}))
 const path=join(out,name+'.parquet')
 fs.writeFileSync(path,buf)
 const b=fs.readFileSync(path),file=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)
 assert.ok(parquetMetadata(file).row_groups.every(g=>g.columns.every(c=>c.meta_data.codec==='ZSTD')))
 const back=await parquetReadObjects({file,compressors:{ZSTD:b=>zstdDecompressSync(b)}})
 assert.equal(back.length,rows.length)
 for(const c of columns)for(let i=0;i<back.length;i++)assert.equal(back[i][c.name],c.data[i],name+'.'+c.name+':'+i)
 manifest.push({table:name,rows:rows.length,sha256:hash(b),types:Object.fromEntries(columns.map(c=>[c.name,c.type]))})
}
fs.writeFileSync(join(out,'manifest.json'),JSON.stringify(manifest,null,2))
console.log('Full round trip:',manifest.length,'tables,',manifest.reduce((n,f)=>n+f.rows,0),'rows')
