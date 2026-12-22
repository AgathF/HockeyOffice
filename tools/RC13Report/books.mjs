// Read the journal embedded in an already hash-checked RC13 Save slot. No extraction to disk.
// Only the local, non-ZIP64 layout and plain numeric elements produced by this serializer are accepted.
import fs from 'node:fs';
import {createInflateRaw} from 'node:zlib';
import {Readable} from 'node:stream';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';

function career(file,sha) {
  const b=fs.readFileSync(file);
  assert.equal(createHash('sha256').update(b).digest('hex'),sha);
  let i=0;
  while(b.readUInt32LE(i)===0x04034b50) {
    const n=b.readUInt16LE(i+26), len=b.readUInt32LE(i+18);
    assert.equal(b.readUInt16LE(i+6),0);
    const start=i+30+n+b.readUInt16LE(i+28);
    if(b.toString('utf8',i+30,i+30+n)==='career.xml') {
      assert.equal(b.readUInt16LE(i+8),8);
      assert(start+len<=b.length && b.readUInt32LE(i+22)<2**31);
      return Readable.from((function*(){
        for(let k=0;k<len;k+=131072) yield b.subarray(start+k,start+Math.min(k+131072,len));
      })()).pipe(createInflateRaw({chunkSize:131072})).setEncoding('utf8');
    }
    i=start+len;
  }
  throw Error('Missing career.xml');
}

const revenue='Founder Region League Events Passes Tickets Food Drinks Merch Parking Partners OtherIncome'.split(' ');
const spending='Operations Rent Settlement StaffCost Lodging Camp Interest Bonus Insurance Costs Salary Travel Investment OtherCosts'.split(' ');
const fields=[...revenue,...spending,'Rescue73','Due73','DebtFlow','Crowd','Capacity'];
const total=(o,ks)=>ks.reduce((s,k)=>s+o[k],0);

// Cut by the actual append cursor, since a few entries carry the previous day's value date.
export async function books(file,sha,cuts,finance) {
  const result=[];
  let text='',inside=false,t=0;
  for await (const chunk of career(file,sha)) {
    text+=chunk;
    if(!inside) {
      const i=text.indexOf('<Accounts>');
      if(i<0){ text=text.slice(-16);continue; }
      inside=true;text=text.slice(i+10);
    }
    let j;
    while((j=text.indexOf('</ClubAccount>'))>=0) {
      const part=text.slice(0,j);
      text=text.slice(j+14);
      assert(part.includes('<ClubAccount>')&&part.includes('<Journal>'));
      const slot=t++;
      if(!cuts.has(slot))continue;
      const items=part.matchAll(/<ClubEntry>([\s\S]*?)<\/ClubEntry>/g);
      let cursor=0;
      for(const {year,end} of cuts.get(slot)){
        const f=finance.find(x=>+x.slot===slot&&+x.year===year);
        assert(f&&end>=cursor);
        const row=Object.fromEntries(fields.map(k=>[k,0]));
        const count=end-cursor;
        for(;cursor<end;cursor++){
          const entry=items.next().value?.[1];assert(entry);
          const numbers=Object.fromEntries([...entry.matchAll(/<(\w+)>(-?\d+)<\/\1>/g)].map(([,k,v])=>[k,+v]));
          numbers.OtherIncome=Math.max(numbers.Other,0);numbers.OtherCosts=Math.max(-numbers.Other,0);
          numbers.Founder-=numbers.Rescue73??0;
          for(const k of fields){
            const value=numbers[k]??0;
            assert(Number.isSafeInteger(value));
            row[k]+=value;
          }
        }
        const scale=+f.scale;
        for(const [a,b] of [[total(row,revenue),'income'],[total(row,spending),'expenses'],[row.Rescue73,'aid'],
                            [row.Due73,'due'],[row.Salary,'paid']])
          assert.equal(a,Math.round(scale*f[b]),f.club+' '+year+' '+b);
        assert.equal(row.DebtFlow,Math.round(scale*(f.borrowed-f.repaid)));
        result.push({year,slot,club:f.club,currency:f.currency,coverage:f.coverage,entries:count,
          ...Object.fromEntries(fields.map(k=>[k,row[k]/(['Crowd','Capacity'].includes(k)?1:scale)]))});
      }
      assert(items.next().done);
    }
    if(text.includes('</Accounts>'))break;
    assert(text.length<80e6);
  }
  assert.equal(t,84);
  assert.equal(result.length,[...cuts.values()].flat().length);
  return result;
}
