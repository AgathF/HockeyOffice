// Read-only regression check for the three RC13 Save diagnostic copies.
// No replay is started here. No names, player IDs or event text are exported.
import {readFileSync} from 'node:fs';
import {join} from 'node:path';
import {gunzipSync,inflateRawSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
const [base,copies]=process.argv.slice(2);
assert.equal(process.argv.length,4,'node replays.mjs Matrix13 IsolatedCopies');
const hash=b=>createHash('sha256').update(b).digest('hex');
const read=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'').trimEnd();
const json=p=>JSON.parse(read(p));
const point=(dir,n)=>join(dir,'day-'+String(n).padStart(5,'0'));
function checked(dir,n){
  const at=point(dir,n),seal=read(join(at,'seal')).split(';');
  const bytes=readFileSync(join(at,'rows.csv')),slot=readFileSync(join(at,'slot.xml'));
  assert.equal(+seal[4],n);assert.equal(seal[6],hash(slot));assert.equal(seal[7],hash(bytes));
  return {seal,slot,rows:bytes.toString('utf8').replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/)};
}
// RC13 stores recent official game sheets as HS41 records with a gzip XML body.
function gameSheet(slot){
  let i=0;
  while(slot.readUInt32LE(i)===0x04034b50){
    const len=slot.readUInt32LE(i+18),n=slot.readUInt16LE(i+26);
    const start=i+30+n+slot.readUInt16LE(i+28);
    if(slot.toString('utf8',i+30,i+30+n)==='sheets.bin'){
      assert([0,8].includes(slot.readUInt16LE(i+8)));
      const b=slot.subarray(start,start+len);
      const sheets=slot.readUInt16LE(i+8)===8?inflateRawSync(b):b;
      let j=8;
      for(let g=0;g<sheets.readUInt32LE(4);g++){
        const size=sheets.readUInt32LE(j);j+=4;
        const body=sheets.subarray(j,j+size);j+=size;
        assert.equal(body.readUInt32LE(0),0x31345348);
        const xml=gunzipSync(body.subarray(12,body.readUInt32LE(8))).toString('utf8');
        if(xml.includes('<Day>861</Day>')&&xml.includes('<Home>56</Home>')&&xml.includes('<Away>67</Away>'))return xml;
      }
    }
    i=start+len;
  }
  throw Error('Missing 861 / 56 / 67');
}
function shootout(xml){
  assert(xml.includes('<Forfeit>true</Forfeit>')&&xml.includes('<Shootout>true</Shootout>'));
  const shots=[...xml.matchAll(/<Attempt321 ([^>]+)\/>/g)].map(m=>
    Object.fromEntries([...m[1].matchAll(/(\w+)="([^"]*)"/g)].map(s=>[s[1],s[2]]))).filter(s=>s.Series==='true');
  assert.deepEqual(shots.map(s=>s.Side+'/'+s.Result),['1/гол','0/ранний выход','0/ранний выход','0/присуждён гол','1/гол']);
  assert.deepEqual(shots.map(s=>+s.B-+s.A),[1,1,1,0,1]);
  const keepers=new Set(shots.filter(s=>s.Side==='0').map(s=>s.Keeper));
  assert.equal(keepers.size,1);
  const visitors=xml.match(/<MatchPlayer\b.*?<\/MatchPlayer>/g)
    .filter(p=>p.includes('<Side>1</Side>')&&p.includes('<Goalie>true</Goalie>'));
  assert.equal(visitors.length,2);
  const field=(body,key)=>body.split('<'+key+'>')[1].split('</'+key+'>')[0];
  const goalie=visitors.find(p=>keepers.has(field(p,'Id')));
  const other=visitors.find(p=>p!==goalie);
  assert.equal(field(goalie,'Dismissed'),'true');assert.equal(field(goalie,'Minutes'),'30');
  assert.equal(field(other,'Dismissed'),'false');assert.equal(field(other,'IceSeconds'),'3900');
  assert(!xml.includes('<Player>'+field(other,'Id')+'</Player>'));
  assert(xml.includes('Технический результат · нет допущенного исполнителя или вратаря'));
}
for(const [id,from,end,original,over] of [['N1',117,122,122,535333],['N3',87,106,106,242083],['N2',848,861,878,0]]){
  const a=join(base,id),b=join(copies,id);
  const run=json(join(a,'run.json')),retry=json(join(b,'run.json'));
  assert.equal(run.kind,'original');assert.equal(retry.kind,'retry');
  assert.equal(run.conf.pin.game,'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe');
  assert.equal(run.conf.pin.checks,'9248975de479b9c2770b8516b1cb4fff60a39247');
  assert.deepEqual(run.conf,retry.conf);assert.equal(retry.origin.through,from);
  const first=join(a,'segment-00001'),second=join(b,'segment-00002');
  const actual=checked(first,original),test=checked(second,end);
  for(const s of [actual.seal,test.seal]){
    assert.equal(+s[3],from);assert.equal(s[2],retry.origin.link);
  }
  assert.equal(test.seal[5],over?'blocked':'verified');
  assert.equal(json(join(second,'exit.json')).status,Number(!!over));
  const game=r=>!r.startsWith('day;')&&!r.startsWith('state;')&&+r.split(';',2)[1]<=end;
  const rows=test.rows.filter(game);
  assert(rows.length>0);assert.deepEqual(rows,actual.rows.filter(game));
  if(over){
    const state=row=>row.startsWith('state;');
    assert.equal(test.rows.filter(state).length,8);
    assert.deepEqual(test.rows.filter(state),actual.rows.filter(state));
    const error=dir=>read(join(dir,'error.txt')).split(/\r?\n/)[0];
    assert.equal(error(first),error(second));assert(error(first).replace(/\s/g,'').includes('Превышениена'+over+'$'));
  }else{
    assert(rows.some(s=>s.startsWith('game;861;НХЛ;1;56;67;4;5;1;1;')));
    shootout(gameSheet(test.slot));
  }
  console.log(id,from,end,rows.length,'rows match',test.seal[5],over||'shootout confirmed');
}
