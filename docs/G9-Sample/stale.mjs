// Optional stale-profile audit. Use local, authorized Research-G3/inputs only.
import { readFileSync,writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import assert from 'node:assert/strict';
const [directory,output]=process.argv.slice(2);
const hashes={
    'history-MHL':'286f218ccbb392083269884ca6c64806bc6fcaca8069c7a92a1b6e971a853b4a',
    'ep-MHL':'2f748bc27d9118568a49f7d9feae3d90f23e5379bfddb906c7482ef37c5d1a4c',
    'history-KHL':'df614586848aaa2bdace17c8a508a5eb73b70daa938dfb15cbeafc81ae7c7950',
    'ep-KHL':'adfe266347aed9cba0d3cdd449770a7fcf2a01b892cf039c6fe0bde32272d8dc'
};
function sample(key) {
    const raw=readFileSync(join(directory,key+'.json'));
    assert.equal(createHash('sha256').update(raw).digest('hex'),hashes[key]);
    const rows=JSON.parse(raw.toString()).flatMap(t=>t.players);
    const grouped=Object.groupBy(rows,([name,pos,y])=>name+'|'+pos+'|'+y);
    const result=new Map();
    for(const [id,matches] of Object.entries(grouped)) {
        if(matches.length!==1)continue;
        const [,,y,height,weight]=matches[0];
        const ft=String(height).match(/^([56])'(\d{1,2})"$/);
        const h=key.startsWith('ep-')?(ft?(+ft[1]*12+ +ft[2])*2.54:NaN):+height;
        const w=key.startsWith('ep-')?+weight*0.45359237:+weight;
        if(+y>1970 && +y<=2010 && h>=150 && h<=220 && w>=45 && w<=145)result.set(id,{h,w});
    }
    return result;
}
const totals=['league,prior_unique_valid,next_unique_valid,pairs,consistent_at_rounding,consistent_pct'];
for(const league of ['MHL','KHL']) {
    const a=sample('history-'+league), b=sample('ep-'+league);
    let same=0, pairs=0;
    for(const [id,before] of a) {
        const after=b.get(id);
        if(!after)continue;
        pairs++;
        if(Math.abs(before.h-after.h)<=1.27 && Math.abs(before.w-after.w)<=.5)same++;
    }
    totals.push([league,a.size,b.size,pairs,same,(100*same/pairs).toFixed(2)].join(','));
}
writeFileSync(join(output,'stale.csv'),totals.join('\n')+'\n');
