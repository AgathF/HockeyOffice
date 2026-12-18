// Real Apache Parquet with native Node Zstandard. No game runtime dependency.
import { readFileSync,writeFileSync,mkdirSync,renameSync,existsSync } from 'node:fs'
import { join,dirname } from 'node:path'
import { fileURLToPath,pathToFileURL } from 'node:url'
import { createHash } from 'node:crypto'
import { createRequire } from 'node:module'
import { zstdCompressSync,zstdDecompressSync,constants } from 'node:zlib'
const here=dirname(fileURLToPath(import.meta.url)), local=join(here,'..','local'), root=join(local,'NHL-Opening-v3')
const req=createRequire(join(local,'deps','package.json'))
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(req.resolve('hyparquet-writer')))
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(req.resolve('hyparquet')))
const hash=b=>createHash('sha256').update(b).digest('hex')
const reader={ZSTD:b=>zstdDecompressSync(b)}
const writer={ZSTD:b=>zstdCompressSync(b,{params:{[constants.ZSTD_c_compressionLevel]:5}})}
const index=JSON.parse(readFileSync(join(local,'stage3','index.json'),'utf8'))
const summary=[]
let checks=0
for(const spec of index){
  const {name,layer,fields}=spec
  if(spec.unchanged){
    const src=join(root,layer,name+'.parquet')
    const b=readFileSync(src),file=b.buffer.slice(b.byteOffset,b.byteOffset+b.length)
    const md=parquetMetadata(file)
    if(md.row_groups.some(g=>g.columns.some(c=>c.meta_data.codec!=='ZSTD'))||Number(md.num_rows)!==spec.rows||md.schema.length!==fields.length+1)throw Error(name+' metadata')
    const sample=await parquetReadObjects({file,columns:[fields[0][0]],rowStart:0,rowEnd:1,compressors:reader})
    if(sample.length!==1)throw Error(name+' read')
    summary.push({name,layer,rows:spec.rows,columns:fields.length,codec:'ZSTD',bytes:b.length,sha256:hash(b),mode:'inherited_hash_and_sample'})
    continue
  }
  const raw=readFileSync(join(local,'stage3',name+'.json'))
  const rows=JSON.parse(raw)
  if(!rows.length)throw Error('Empty dataset '+name)
  const target=join(root,layer,name+'.parquet')
  mkdirSync(dirname(target),{recursive:true})
  const typed=fields.map(([name,type],i)=>({name,type:type==='DATE'?'INT32':type,data:rows.map(r=>{
    const v=r[i]
    if(v===null)return null
    if(type==='DATE')return new Date(v+'T00:00:00Z')
    if(type==='INT64')return BigInt(v)
    return v
  })}))
  const schema=schemaFromColumnData({columnData:typed})
  fields.forEach(([,type],i)=>{if(type==='DATE')schema[i+1].converted_type='DATE'})
  const signature=hash(Buffer.concat([raw,Buffer.from(JSON.stringify(fields))]))
  let bytes
  if(existsSync(target)){
    const old=readFileSync(target)
    const md=parquetMetadata(old.buffer.slice(old.byteOffset,old.byteOffset+old.length))
    if(md.key_value_metadata?.find(x=>x.key==='source_sha256')?.value===signature)bytes=old
  }
  if(!bytes){
    const params={columnData:typed.map(({name,data})=>({name,data})),schema,codec:'ZSTD',compressors:writer,
      rowGroupSize:8192,createdBy:'HockeyOffice NHL-Opening-v3 / hyparquet-writer 0.18.10',
      kvMetadata:[{key:'schema_version',value:'3.0.0'},{key:'snapshot',value:'2026-08-01'},{key:'table',value:name},{key:'source_sha256',value:signature}]}
    bytes=Buffer.from(parquetWriteBuffer(params))
    writeFileSync(target+'.tmp',bytes)
    renameSync(target+'.tmp',target)
  }
  const b=readFileSync(target)
  const file=b.buffer.slice(b.byteOffset,b.byteOffset+b.length)
  const md=parquetMetadata(file)
  if(md.row_groups.some(g=>g.columns.some(c=>c.meta_data.codec!=='ZSTD'))||Number(md.num_rows)!==rows.length)throw Error(name+' metadata')
  const result=await parquetReadObjects({file,compressors:reader})
  if(result.length!==rows.length)throw Error(name+' count')
  for(let i=0;i<rows.length;i++){
    if(!spec.full && i>4 && i<rows.length-4 && i%127!==0)continue
    fields.forEach(([col,type],j)=>{
      const x=result[i][col]
      const actual=x instanceof Date?x.toISOString().slice(0,10):typeof x==='bigint'?Number(x):x
      if(actual!==rows[i][j])throw Error([name,i,col,'got',actual,'wanted',rows[i][j]].join(' '))
      checks++
    })
  }
  if(name==='PlayerAvailability'){
    const selected=await parquetReadObjects({file,columns:['nhl_id','club'],rowStart:2,rowEnd:6,compressors:reader})
    if(selected.length!==4||Object.keys(selected[0]).length!==2)throw Error('projection')
  }
  summary.push({name,layer,rows:rows.length,columns:fields.length,codec:'ZSTD',bytes:b.length,sha256:hash(b),mode:spec.full?'full_changed':'changed_sample'})
}
writeFileSync(join(local,'v3-parquet-check.json'),JSON.stringify({checks,summary},null,2))
console.log('Verified',summary.length,'Parquet files /',checks,'values, including NULLs and projected reads.')
