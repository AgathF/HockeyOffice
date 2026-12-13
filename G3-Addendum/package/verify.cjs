// Проверка дополнения G3. Только чтение, внешних модулей нет.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const home=process.cwd();
process.chdir(__dirname);
const read=file=>fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'');
function csv(file,sep=','){
 let data=read(file).trimEnd()+'\n',v='',quoted=false,row=[],rows=[],keys;
 for(let i=0;i<data.length;i++){
    let c=data[i];
    if(c==='"'&&(quoted||!v)){if(quoted&&data[i+1]==='"'){v+=c;i++}else quoted=!quoted}
    else if(!quoted&&(c===sep||c==='\n')){row.push(v);v='';if(c==='\n'){
      if(!keys)keys=row;else if(row.length>1){if(row.length!==keys.length)throw Error(file+' '+row.length+' != '+keys.length+' '+row.join(';'));rows.push(Object.fromEntries(keys.map((k,j)=>[k,row[j]])))}row=[]}}
    else if(c!=='\r')v+=c;
 } if(quoted)throw Error(file+' unclosed quote');return rows
}

const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
for(const row of read('SHA256.txt').trim().split(/\r?\n/)){
  assert.match(row,/^[0-9a-f]{64}  [\w.-]+$/);
  assert.equal(sha(row.slice(66)),row.slice(0,64),row.slice(66));
}
const cut='2026-08-01',base=o=>o.season==='2026/27'&&o.as_of===cut,unique=a=>new Set(a).size;
const all=f=>csv(f+'.csv'),D=all('defender-slots'),prev=all('defender-prior'),G=all('goalie-evidence'),cs=all('case-evidence'),ident=all('identity-review'),chg=all('changes'),sizes=all('coverage'),gstat=all('goalie-catches');
const evidence=[...D,...prev,...G],IDs=new Map(evidence.map(o=>[o.evidence_id,o]));
const day=d=>/^\d{4}-\d\d-\d\d$/.test(d)&&new Date(d).toISOString().slice(0,10)===d&&d<cut;
assert.equal(evidence.length,IDs.size);
assert.equal(unique(D.map(o=>o.player_id+'/'+o.observed_on)),D.length);
assert.ok([...D,...prev].every(o=>day(o.observed_on)&&['LD','RD'].includes(o.slot)));
assert.ok(G.every(o=>['L','R'].includes(o.value)&&(o.precision==='day'?day(o.observed_on):o.precision==='season'&&!o.observed_on&&o.source_season<'2026/27')));
assert.ok(cs.every(o=>o.precision==='day'?day(o.observed_on):o.precision==='later_day'?o.observed_on>=cut:!o.observed_on));
assert.equal(ident.length,10);
let forbidden=new Set([...ident.map(o=>o.player_id),...D.filter(o=>o.id_check==='review').map(o=>o.player_id),...G.filter(o=>o.use==='excluded').map(o=>o.player_id)]);
assert.equal(unique(chg.map(o=>o.player_id+'#'+o.field)),chg.length);
for(let c of chg){
  assert.ok(base(c)&&!forbidden.has(c.player_id)&&!c.before&&c.after);
  assert.equal(c.dated_only,c.precision==='day'?'1':'0');
  assert.equal(c.reconstruction,'1');
  let sources=c.evidence_ids.split(' | ').map(x=>IDs.get(x));
  assert.ok(sources.length&&sources.every(x=>x&&x.player_id===c.player_id&&c.urls.split(' | ').includes(x.url)));
  if(c.field==='catches'){
    assert.ok(sources.every(o=>o.field==='catches'&&o.value===c.after&&o.precision===c.precision));
  }else{
    assert.ok(['LD','RD'].includes(c.field)&&c.after==='1'&&c.confidence==='low');
    assert.ok(sources.every(o=>o.slot===c.field&&day(o.observed_on)&&o.id_check!=='review'));
    assert.ok(unique(sources.map(o=>o.observed_on))>=2);
  }
}
const fields=['LW','C','RW','LD','RD','G','shoots','catches'],key=o=>[o.player_id,o.season,o.as_of].join('/');
for(let [f,flag,view,original] of [['dated-delta','dated_only','dated','dated-only'],['reconstructed-delta','reconstruction','reconstruction','position-fit']]){
  let rows=all(f),c=chg.filter(x=>x[flag]==='1'),index=new Map(rows.map(o=>[key(o),o]));
  assert.equal(rows.length,index.size);
  assert.equal(rows.length,unique(c.map(key)));
  assert.equal(rows.reduce((n,r)=>n+fields.filter(k=>r[k]).length,0),c.length);
  for(let o of c)assert.equal(index.get(key(o))[o.field],o.after);
  const col=view==='dated'?'dated_catches':'reconstructed_catches';
  for(let o of gstat)assert.equal(o[col],index.get(key(o))?.catches||'');
  if(process.argv[2]){
    const g3=path.resolve(home,process.argv[2]),players=csv(path.join(g3,'players.csv')),before=csv(path.join(g3,'opening',original+'.csv'));
    const B=new Map(before.map(o=>[key(o),o])),valid=new Map(players.map(o=>[o.player_id,o]));
    assert.equal(B.size,2496);
    for(let o of c){
      assert.equal(B.get(key(o))[o.field],'');
      let p=valid.get(o.player_id);
      assert.ok(p.league===o.league&&p.club===o.club&&p.import_status!=='HOLD'&&+p.start_day===0);
      assert.equal(p.game_position,o.field==='catches'?'G':'D');
    }
    const has=(m,o)=>m==='LD_or_RD'?o.LD||o.RD:m==='both_sides'?o.LD&&o.RD:m==='any_role'?fields.slice(0,6).some(k=>o[k]):o[m];
    for(let stat of sizes.filter(s=>s.view===view)){
      let test=before.filter(o=>{let p=valid.get(o.player_id);return (stat.league===p.league||(stat.league==='KHL+VHL+MHL'&&p.league!=='FA'))&&(stat.metric==='any_role'||p.game_position===(stat.metric==='catches'?'G':'D'))});
      let result=test.map(o=>Object.fromEntries(fields.map(k=>[k,index.get(key(o))?.[k]||o[k]])));
      assert.equal(test.length,+stat.base_ids);
      assert.equal(test.filter(o=>has(stat.metric,o)).length,+stat.before);
      assert.equal(result.filter(o=>has(stat.metric,o)).length,+stat.after);
      assert.equal(+stat.after-Number(stat.before),+stat.gain);
    }
    let old=csv(path.join(g3,'opening','position-evidence.csv')).filter(o=>o.field==='historic_slot'&&['LD','RD'].includes(o.value));
    for(let o of prev)assert.ok(old.some(z=>z.player_id===o.player_id&&z.observed_on===o.observed_on&&z.value===o.slot&&z.url===o.url));
    assert.equal(unique(old.concat(D).map(o=>o.player_id+'#'+o.observed_on)),old.length+D.length);
    for(let stat of sizes.filter(s=>s.view==='evidence')){
      const count=a=>unique(a.filter(o=>{let lg=valid.get(o.player_id).league;return lg===stat.league||(stat.league==='KHL+VHL+MHL'&&lg!=='FA')}).map(o=>o.player_id));
      assert.equal(count(old),+stat.before);
      assert.equal(count(old.concat(D.filter(o=>stat.metric==='defenders_including_review'||o.id_check==='matched'))),+stat.after);
    }
  }
  console.log('OK',f,rows.length,'ID,',c.length,'fields');
}
console.log('OK',D.length,'new match records,',G.length,'catch records,',chg.length,'unique field updates');
if(process.argv[2])console.log('OK G3 baseline and coverage');
