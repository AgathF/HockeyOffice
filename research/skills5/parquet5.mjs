import {readFileSync,writeFileSync,mkdirSync,renameSync,existsSync} from "node:fs"
import {join,dirname} from "node:path"
import {fileURLToPath,pathToFileURL} from "node:url"
import {createHash} from "node:crypto"
import {createRequire} from "node:module"
import {zstdCompressSync,zstdDecompressSync} from "node:zlib"
const root=dirname(fileURLToPath(import.meta.url)), local=join(root,"local")
const deps=process.env.HO_PARQUET_DEPS || root
const require=createRequire(join(deps,"package.json"))
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(require.resolve("hyparquet-writer")))
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(require.resolve("hyparquet")))
const sha=x=>createHash("sha256").update(x).digest("hex")
const dir=join(local,"parquet")
mkdirSync(dir,{recursive:true})
const manifest=JSON.parse(readFileSync(join(local,"tables5.json"),"utf8"))
const files=[]
let checked=0
const prior=readFileSync(join(root,'../../../Research-PlayerSkills-v4/research/skills4/local/parquet/Profiles.parquet'))
const archive=await parquetReadObjects({file:prior.buffer.slice(prior.byteOffset,prior.byteOffset+prior.length),compressors:{ZSTD:b=>zstdDecompressSync(b)}})
const old=new Map(archive.map(x=>[x.id,x]))
if(old.size!==3760)throw Error('prior register size')

for(const table of Object.keys(manifest).sort()){
  const filename=join(dir,table+".parquet"),raw=readFileSync(join(local,manifest[table]))
  const checksum=sha(raw)

  const rows=raw.toString().trimEnd().split("\n").map(line=>JSON.parse(line))
  if(table==='Potential51')for(const x of rows){
    const p=old.get(x.id)
    if(!p||p.rating_id!==x.rating_id||Number(p.overall100)!==Math.round(x.v4*100))throw Error('input drift '+x.id)
  }
  const names=new Set()
  for(const row of rows)for(const k of Object.keys(row))names.add(k)
  const columns=[...names].map(name=>{
    let type="INT32",num=false,flag=false,txt=false
    const data=rows.map(r=>{
      const v=r[name]??null
      if(typeof v==="string")txt=true
      if(typeof v==="boolean")flag=true
      if(typeof v==="number"){
        num=true
        if(!Number.isInteger(v)||v>2147483647||v< -2147483648)type="DOUBLE"
      }
      if(v!==null && typeof v==="object")throw Error("Nested value "+table+"/"+name)
      return v
    })
    if(txt||(!num&&!flag))type="STRING"
    else if(flag&&!num)type="BOOLEAN"
    for(let i=0;i<data.length;i++)if(data[i]!=null){
      if(type==="STRING")data[i]=String(data[i])
      else if(flag&&num)data[i]=Number(data[i])
    }
    return {name,data,type,nullable:true}
  })
  const schema=schemaFromColumnData({columnData:columns})
  let bytes
  if(existsSync(filename)){
    const b=readFileSync(filename)
    const md=parquetMetadata(b.buffer.slice(b.byteOffset,b.byteOffset+b.length))
    if(md.key_value_metadata?.some(k=>k.key==="source_sha256"&&k.value===checksum))bytes=b
  }
  if(!bytes){
    const params={columnData:columns.map(({name,data})=>({name,data})),schema,
      codec:"ZSTD",compressors:{ZSTD:b=>zstdCompressSync(b)},rowGroupSize:8192,
      createdBy:"HockeyOffice G3.4.3 / hyparquet-writer",kvMetadata:[
        {key:"source_sha256",value:checksum},{key:"opening_date",value:"2026-08-01"},
        {key:"purpose",value:table.startsWith("Price")?"independent_price_audit":"research_v5"}]}
    bytes=Buffer.from(parquetWriteBuffer(params))
    writeFileSync(filename+".tmp",bytes)
    renameSync(filename+".tmp",filename)
  }
  const b=readFileSync(filename),file=b.buffer.slice(b.byteOffset,b.byteOffset+b.length)
  const md=parquetMetadata(file)
  if(Number(md.num_rows)!==rows.length||md.row_groups.some(g=>g.columns.some(c=>c.meta_data.codec!=="ZSTD")))throw Error(table)
  const back=await parquetReadObjects({file,compressors:{ZSTD:b=>zstdDecompressSync(b)}})
  if(back.length!==rows.length)throw Error("Row count "+table)
  for(const {name,data} of columns)for(let i=0;i<rows.length;i++){
    if(back[i][name]!==data[i])throw Error([table,i,name,data[i],back[i][name]].join(" "))
    checked++
  }
  files.push({table,rows:rows.length,codec:"ZSTD",bytes:b.length,sha256:sha(b),
    source_sha256:checksum,columns:Object.fromEntries(columns.map(c=>[c.name,c.type]))})
  console.log(table,rows.length,b.length)
}
writeFileSync(join(dir,"manifest.json"),JSON.stringify({checked,files},null,2))
console.log("Round-trip",files.length,checked)
