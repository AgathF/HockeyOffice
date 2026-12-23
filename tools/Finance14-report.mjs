// Public output contains aggregates only. Run after Finance14 fixed from source root.
import fs from 'node:fs';
import assert from 'node:assert/strict';
import path from 'node:path';

function csv(file) {
    // The verified input is restricted to regular columns without quoted separators.
    const [header,...body]=fs.readFileSync(file,'utf8').trim().split(/\r?\n/).map(line=>line.replaceAll('"','').split(','));
    return body.map(row=>{
        assert.equal(row.length,header.length);
        return Object.fromEntries(header.map((k,i)=>[k,row[i]]));
    });
}
const key=r=>[r.id,r.year,r.slot].join('/');
const full=r=>r.coverage==='full' && +r.year>=2026 && +r.year<=2029;
const data=(name,file)=>csv(path.join(process.argv[2],'Watch13',name+'-20261223-054225',file+'.csv')).filter(full);
const finance=data('Export-Verified','Finance');
const books=new Map(data('Ledger-Final','Entries').map(r=>[key(r),r]));
const fixed=new Map(csv('artifacts/finance14-inputs/new.csv').map(r=>[key(r),r]));
const terms=csv('ClubFinance65.csv');
const parents=new Set([...fixed.values()].filter(r=>+r.parent>=0).map(r=>r.parent));
assert.equal(finance.length,2352);
assert.equal(books.size,finance.length);
assert.equal(fixed.size,finance.length);
assert.equal(parents.size,9);
const rows=finance.map(b=>{
    const j=books.get(key(b)), n=fixed.get(key(b)), p=terms.find(x=>x.slot===b.slot);
    const prev=fixed.get(key({...b,year:b.year-1}));
    const unit=x=>Math.round(x*b.scale);
    assert.equal(b.club,j.club);
    assert.equal(b.club,p.id);
    assert.equal(unit(b.due),+n.due);
    assert.equal(unit(b.openingArrears)+unit(b.due)-unit(b.paid),unit(b.overdue));
    assert.equal(+(prev?.debt??0)+(+n.due)-n.paid,+n.debt);
    assert.equal(unit(j.Founder)+unit(j.Region),+n.oldPlan);
    // Independent cash bridge, including the constructor's opening expenses exactly once.
    const oldCosts=unit(b.expenses);
    const costs=oldCosts-unit(b.paid)-unit(j.Interest)-n.oldFarm+(+n.paid)+(+n.farm)+(+n.extra);
    const opening=+(prev?.cash??unit(b.opening));
    const income=unit(b.income)-n.oldPlan+(+n.received);
    assert.equal(opening+income+(+n.aid)-costs,+n.cash,key(b));
    const farm=+n.parent>=0;
    if(+p.transfer>0)assert.equal('K'+n.parent.padStart(2,'0'),p.parent);
    if(farm)assert.equal(j.competition,'ВХЛ');
    const type=j.competition!=='ВХЛ'?(parents.has(b.slot)?'parent':'other'):
        farm?(+p.transfer>0?'farm-CF1':'farm-other'):'independent';
    return {league:j.competition,type,year:+b.year,slot:b.slot,club:b.club,currency:b.currency,scale:+b.scale,
        due:+n.due,
        before:{plan:+n.oldPlan+unit(j.League),paid:unit(b.paid),debt:unit(b.overdue),peak:unit(b.peakArrears),
            aid:unit(b.aid),farm:+n.oldFarm,extra:0,costs:oldCosts,cash:unit(b.cash),lateFarm:0},
        after:{plan:+n.plan+unit(j.League),paid:+n.paid,debt:+n.debt,peak:+n.peak,aid:+n.aid,farm:+n.farm,
            extra:+n.extra,costs,cash:+n.cash,lateFarm:+n.reserved}};
});
const v=rows.filter(x=>x.league==='ВХЛ');
assert.equal(v.length,840);
assert.equal(new Set(v.map(r=>r.club)).size,30);
const zeros=a=>a.filter(r=>r.due>0 && !r.before.paid);
assert.deepEqual([2026,2027,2028,2029].map(y=>zeros(v.filter(r=>r.year===y)).length),[0,1,41,44]);
console.log('PASS 2352 cash bridges, wages and verified plans. 840 VHL, '+new Set(zeros(v).map(x=>x.club)).size+' clubs without a payment at least once.');
const output=['period,league,group,model,currency,clubYears,planMeanM,dueM,paidM,zeroPaid,arrearsJulyCount,arrearsJulyM,maxArrearsM,anyArrears,aidM,farmM,farmAidM,farmPct,unpaidFarmM,cashMeanM'];
for(const [period,years] of [['1-3',[2026,2027,2028]],['1',[2026]],['2',[2027]],['3',[2028]],['4',[2029]]]){
    for(const league of ['ВХЛ','КХЛ','НХЛ']){
        const all=rows.filter(r=>years.includes(r.year)&&r.league===league);
        const groups=league==='ВХЛ'?['all','farm','farm-CF1','farm-other','independent']:
            league==='КХЛ'?['all','parent','other']:['all'];
        for(const group of groups){
            const a=all.filter(x=>group==='all'||group===x.type||group==='farm'&&x.type.startsWith('farm-'));
            for(const model of ['before','after']){
                const sum=k=>a.reduce((s,x)=>s+x[model][k],0);
                const m=n=>(n/a[0].scale/1e6).toFixed(3);
                const z=a.filter(r=>r.due>0 && r[model].paid===0).length;
                const count=a.filter(r=>r[model].debt>0).length;
                const peak=Math.max(...a.map(r=>r[model].peak));
                const ratio=((sum('farm')+sum('extra'))*100/sum('costs')).toFixed(2);
                output.push([period,league,group,model,a[0].currency,a.length,m(sum('plan')/a.length),
                    m(a.reduce((s,x)=>s+x.due,0)),m(sum('paid')),z,count,m(sum('debt')),m(peak),
                    a.filter(r=>r[model].peak>0).length,m(sum('aid')),m(sum('farm')),m(sum('extra')),ratio,
                    m(sum('lateFarm')),m(sum('cash')/a.length)].join(','));
            }
        }
    }
}
fs.writeFileSync('tools/Finance14.csv',output.join('\n')+'\n');
