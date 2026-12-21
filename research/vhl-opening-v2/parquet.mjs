// Read back every cell, including empty strings. No internet access.
import fs from 'node:fs'
import {join,dirname,resolve} from 'node:path'
import {fileURLToPath,pathToFileURL} from 'node:url'
import {createHash} from 'node:crypto'
import {createRequire} from 'node:module'
import {zstdCompressSync,zstdDecompressSync} from 'node:zlib'
const here=dirname(fileURLToPath(import.meta.url)), dir=resolve(here,'../../artifacts/vhl2'), dst=join(dir,'package')
const req=createRequire(join(process.env.HO_PARQUET_DEPS||resolve(here,'../../../Research-NHL-v3/research/nhl/local/deps'),'package.json'))
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(req.resolve('hyparquet-writer')))
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(req.resolve('hyparquet')))
const hash=b=>createHash("sha256").update(b).digest("hex")
const check=(x,msg)=>{if(!x)throw Error(msg)}
const manifest=[]
for(const [name,rows] of Object.entries(JSON.parse(fs.readFileSync(join(dir,'tables.json'),'utf8')))){
 const cols=Object.keys(rows[0]).map(field=>{
   const data=rows.map(r=>r[field])
   const type=data.every(Number.isInteger)?'INT32':'STRING'
   check(type==='INT32'||data.every(v=>typeof v==='string'),name+' '+field)
   return {name:field,data,type,nullable:true}
 })
 const buf=Buffer.from(parquetWriteBuffer({columnData:cols.map(({name,data})=>({name,data})),
  schema:schemaFromColumnData({columnData:cols}),rowGroupSize:8192,codec:'ZSTD',compressors:{ZSTD:b=>zstdCompressSync(b)},
  createdBy:'HockeyOffice VHL Opening v2',kvMetadata:[{key:'cutoff_exclusive',value:'2026-08-01T00:00:00+03:00'},
    {key:'csv_sha256',value:hash(fs.readFileSync(join(dst,name+'.csv')))}]}))
 const path=join(dst,name+'.parquet')
 fs.writeFileSync(path,buf)
 const b=fs.readFileSync(path),file=b.buffer.slice(b.byteOffset,b.byteOffset+b.byteLength)
 const m=parquetMetadata(file)
 check(m.row_groups.every(g=>g.columns.every(c=>c.meta_data.codec==='ZSTD')),name)
 const back=await parquetReadObjects({file,compressors:{ZSTD:b=>zstdDecompressSync(b)}})
 check(back.length===rows.length,name)
 for(const c of cols)for(let i=0;i<rows.length;i++)check(back[i][c.name]===c.data[i],[name,c.name,i].join('/'))
 manifest.push({table:name,rows:rows.length,codec:'ZSTD',sha256:hash(b),fields:Object.fromEntries(cols.map(c=>[c.name,c.type]))})
}
fs.writeFileSync(join(dst,'parquet.json'),JSON.stringify(manifest,null,2))
console.log('Verified',manifest.length,'ZSTD tables, cells',manifest.reduce((n,t)=>n+t.rows*Object.keys(t.fields).length,0))
