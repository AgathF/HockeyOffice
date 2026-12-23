// Run from the source root. Read only confirmed slots and logs, never launch the controller.
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
import path from 'node:path';

import {inflateRawSync} from 'node:zlib';
const cf=new Map(fs.readFileSync('ClubFinance65.csv','utf8').trim().split(/\r?\n/).slice(1).map(l=>[l.split(',')[1],+l.split(',')[3]]));
const base=process.argv[2], out='artifacts/finance14-inputs';
const hash=bytes=>createHash('sha256').update(bytes).digest('hex');
fs.mkdirSync(out,{recursive:true});
const days={V1:[91,731], K1:[183,456,730], K2:[1461]};
for(const id of ['K1','K2','K3','V1','V2','V3','N2']) {
    const run=path.join(base,'Matrix13',id), points=[];
    for(const dir of fs.readdirSync(run).filter(k=>/^segment-\d+$/.test(k)).sort()){
        for(const name of fs.readdirSync(path.join(run,dir)).filter(k=>/^day-\d+$/.test(k)).sort()){
            const day=+name.slice(4);
            if(day>1461) break;
            const source=path.join(run,dir,name);
            const seal=fs.readFileSync(path.join(source,'seal'));
            const s=seal.toString().trim().split(';');
            assert(['opening','annual','verified'].includes(s[5]));
            assert.equal(+s[4],day);
            assert.equal(+s[3],points.at(-1)?.day??-1);
            assert.equal(s[2],points.at(-1)?.key??'root');
            points.push({source,s,day,key:hash(seal)});
        }
    }
    assert.equal(points.at(-1).day,1461);
    const copies=new Set([1461,...(days[id]??[]).map(d=>points.filter(x=>x.day<d).at(-1).day)]);
    for(const {source,s,day} of points){
        if(!copies.has(day))continue;
        const dst=out+'/'+id+'-'+day+'.xml';
        fs.copyFileSync(path.join(source,'slot.xml'),dst);
        assert.equal(hash(fs.readFileSync(dst)),s[6]);
        console.log('verified copy',id,day);
    }
    events(id,points);
}

// Process the exact XML journal by append cursor. A posting's value date may precede the current day.
function journal(file){
    const b=fs.readFileSync(file);
    for(let i=0;b.readUInt32LE(i)===0x04034b50;){
        const n=b.readUInt16LE(i+26), len=b.readUInt32LE(i+18), offset=i+30+n+b.readUInt16LE(i+28);
        if(b.toString('utf8',i+30,i+30+n)==='career.xml'){
            assert.equal(b.readUInt16LE(i+8),8);
            return inflateRawSync(b.subarray(offset,offset+len),{maxOutputLength:512*1024*1024});
        }
        i=offset+len;
    }
    throw Error('No career.xml');
}
function events(id,points){
    const xml=journal(out+'/'+id+'-1461.xml');
    const start=xml.indexOf('<Seasons>'), end=xml.indexOf('</Seasons>',start);
    assert(start>=0&&end>start);
    const fields=xml.toString('utf8',start,end);
    const links=[];
    for(const [,year,body] of fields.matchAll(/<Field7 Year="(202[6-9])"[^>]*>([\s\S]*?)<\/Field7>/g)){
        const khl=body.match(/<K>(.*?)<\/K>/)[1], vhl=body.match(/<V>(.*?)<\/V>/)[1];
        const members=[...vhl.matchAll(/<int>(\d+)<\/int>/g)].map(m=>+m[1]);
        assert.equal(members.length,30);
        for(const [,parent,key,through] of body.matchAll(/<Link7 Parent="(\d+)" Affiliate="(\d+)" Limit="\d+" Through="(\d+)" Dependent="true"/g)){
            assert(+through>=+year&&khl.includes('<int>'+parent+'</int>'));
            assert(members.includes(cf.get('V'+key)));
            links.push([year,'V'+key,parent].join(','));
        }
    }
    assert.equal(links.length,44);
    fs.writeFileSync(out+'/'+id+'.links',links.join('\n')+'\n');
    const ledger=[], cursors=Array(84).fill(0);
    let pos=xml.indexOf('<Accounts>');
    const planned=new Set(['owner','region','farm','staff','operations','league','national','local','other','pay','charge']);
    for(let t=0;t<84;t++){
        const next=xml.indexOf('</ClubAccount>',pos);
        assert(next>pos);
        const entries=[];
        for(const [,entry] of xml.toString('utf8',pos,next).matchAll(/<ClubEntry>(.*?)<\/ClubEntry>/gs)){
            const [,source,amount]=entry.match(/<Trace65 [^>]*Source="([^"]*)"[^>]* Paid="(-?\d+)"/);
            const exclude=planned.has(source)||/<Rescue73>[1-9]|<Interest>[1-9]/.test(entry);
            const purchase=entry.includes('<Other>-')&&source!=='Сделки, штаб и скауты';
            entries.push([+amount,exclude?0:+amount,purchase,source==='farm'?+amount:0,source==='owner'?+amount:0]);
        }
        ledger.push(entries);
        pos=next+14;
    }
    const result=[];
    for(const {source,s} of points){
        const block=fs.readFileSync(path.join(source,'rows.csv'));
        assert.equal(hash(block),s[7]);
        for(const l of block.toString('utf8').trim().split(/\r?\n/)){
            if(!l.startsWith('cash;'))continue;
            const x=l.split(';'), day=+x[1],t=+x[2];
            if(day>=1461)continue;
            assert.equal(+x[8],0,'credit requires a separate schedule');
            let net=0,fixed=0,purchase=0,farm=0,owner=0;
            while(cursors[t]<+x[30]){
                const [amount,keep,buy,transfer,ext]=ledger[t][cursors[t]++];
                net+=amount;fixed+=keep;purchase|=buy;farm+=transfer;owner+=ext;
            }
            assert.equal(net,+x[21],id+' '+day+'/'+t);
            if(fixed||+x[18]||farm||owner||purchase)
                result.push([day,t,fixed,x[18],purchase,farm,owner].join(','));
        }
    }
    fs.writeFileSync(out+'/'+id+'.events',result.join('\n')+'\n');
    console.log(id,links.length,'dependent links,',result.length,'nonempty daily rows');
}
