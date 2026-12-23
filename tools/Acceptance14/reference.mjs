import {join,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {digest} from '../RC12Checks/store.mjs';
import {read,home,index,rowKey,years,K,V,N,unique,sum} from './lib.mjs';
const a=resolve(home,'..','Work-042-RC13-Checks-Save/artifacts/Watch13');
export const oldFile=name=>join(a,'Export-Verified-20261223-054225',name+'.csv');
const f=resolve(home,'..','Work-042-RC14-Finance');
const sources=[
 [oldFile('Finance'),'3520a65ccb54f9cdec53fab54b8ad919ebf02436a6b2dab3277cdfb9a2ba695b'],
 [join(a,'Ledger-Final-20261223-054225','Entries.csv'),'5b284ea213085970ef143bab2110441c6f587047493227dbac7a22bf4cce720a'],
 [join(f,'artifacts/finance14-inputs/new.csv'),'37fb0f803509e20c2db0ac2ce5830355b666e4a080ba06deeb328100a6f85770'],
 [join(f,'tools/Finance14.csv'),'cb4968402223d47d2d1327bdfb292725b063775d6365e2160820c245840130d1']
];
export function reference(){
  for(const [name,sha] of Object.entries({
    ice:'b185334fb3949237407a5c7ece2581e85d5422094a608df95e90691cafbd23d4',
    post13:'f2f293179a64cb8748fd60727956e7f3c24f870507b4bbc92abee916a798b048',
    balance:'083647bd5812580a5bee8b9df160d1b226bbef81fda956567810566fa8772e1f'
  }))assert.equal(digest(oldFile(name)),sha,name);
  const [fin,book,recalc,published]=sources.map(([p,hash])=>{
    assert.equal(digest(p),hash,p);
    return read(p).filter(r=>!r.coverage||r.coverage==='full'&&years.includes(+r.year));
  });
  const bases=index(fin,rowKey),ledger=index(book,rowKey),fixed=index(recalc,rowKey);
  for(const m of [bases,ledger,fixed])assert.equal(m.size,2352);
  const out=[];
  for(const [k,r] of bases){
    const l=ledger.get(k),q=fixed.get(k);
    const scale=+r.scale,unit=n=>Math.round(n*scale),norm=n=>+n/scale;
    const prev=fixed.get(rowKey({...q,year:q.year-1}));
    const data={id:r.id,year:+r.year,slot:+r.slot,club:r.club,league:l.competition,currency:r.currency,parent:+q.parent};
    assert.equal(l.club,r.club);
    assert([K,V,N].includes(data.league));
    assert.equal(unit(r.due),+q.due);
    assert.equal(unit(r.cash),unit(l.cash));
    assert.equal(unit(r.openingArrears)+unit(r.due)-unit(r.paid),unit(r.overdue));
    assert.equal(unit(r.opening)+unit(r.income)-unit(r.expenses)+unit(r.aid),unit(r.cash));
    assert.equal(+(prev?.debt??0)+(+q.due)-q.paid,+q.debt);
    const expense=unit(r.expenses)-unit(r.paid)-unit(l.Interest)-q.oldFarm+(+q.paid)+(+q.farm)+(+q.extra);
    const income=unit(r.income)-q.oldPlan+(+q.received);
    assert.equal(+(prev?.cash??unit(r.opening))+income+(+q.aid)-expense,+q.cash);
    out.push({...data,model:'RC13',cash:+r.cash,overdue:+r.overdue,due:+r.due,paid:+r.paid,peak:+r.peakArrears,
      income:+r.income,expense:+r.expenses,aid:+r.aid,farmOut:norm(q.oldFarm),farmAidOut:0,farmDue:0});
    out.push({...data,model:'Finance',cash:norm(q.cash),overdue:norm(q.debt),due:norm(q.due),paid:norm(q.paid),
      peak:norm(q.peak),income:norm(income),expense:norm(expense),aid:norm(q.aid),
      farmOut:norm(q.farm),farmAidOut:norm(q.extra),farmDue:norm(q.reserved)});
  }
  assert.equal(unique(out.map(x=>x.id)),7);
  for(const x of published.filter(r=>r.group==='all')){
    const b=out.filter(r=>r.model===(x.model==='before'?'RC13':'Finance')&&r.league===x.league&&
      (x.period==='1-3'?r.year<2029:r.year===2025+Number(x.period)));
    assert.equal(b.length,+x.clubYears);
    assert.equal(b.filter(r=>r.paid===0&&r.due>0).length,+x.zeroPaid);
    assert.equal(b.filter(r=>r.overdue>0).length,+x.arrearsJulyCount);
    for(const [metric,field] of [['due','dueM'],['paid','paidM'],['overdue','arrearsJulyM'],['aid','aidM']])
      assert(Math.abs(sum(b,metric)/1e6-x[field])<=.000501,field);
  }
  return out;
}
if(process.argv.includes('--verify')){
  const records=reference();
  for(const model of ['RC13','Finance']){
    const b=records.filter(r=>r.model===model&&r.league===V);
    console.log(model,b.length,'farm',b.filter(r=>r.parent>=0).length,'no wages',b.filter(r=>r.paid===0&&r.due>0).length,'July arrears',b.filter(r=>r.overdue>0).length);
  }
}
