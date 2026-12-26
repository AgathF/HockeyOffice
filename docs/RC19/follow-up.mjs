// Same person keys and verified inputs as G9-Sample. No names or individual data exported.
export function follow(known, group, save) {
    const people = group(known,r=>r.id);
    const rows=[], gaps=[];
    for (const [,v] of people) {
        const first=v.filter(r=>r.league==='MHL' && [2022,2023].includes(r.year)).sort((a,b)=>a.year-b.year)[0];
        if(first && !v.some(r=>r.year<first.year && r.league!=='MHL')){
            const adult=v.filter(r=>r.year>=first.year && r.year<=first.year+2 && r.league!=='MHL');
            const total=league=>adult.reduce((n,r)=>n+(r.league===league?r.gp:0),0);
            rows.push([1,+!!adult.length,+(total('VHL')>0),+(total('VHL')>=20),+(total('KHL')>0),+(total('KHL')>=20),+(total('NHL')>0)]);
        }
        // Exactly one starting season per person. All have the same four-season window.
        const base=v.filter(r=>r.year===2021);
        if(!base.length)continue;
        const next=v.filter(r=>r.year>2021 && r.year<=2025).sort((a,b)=>a.year-b.year)[0];
        gaps.push({band:base.every(r=>r.league==='MHL')?'MHL':base[0].age<30?'adult_u30':'adult_30plus',gap:next?next.year-2022:4});
    }
    save('follow-up','n,any_adult,vhl,vhl_20gp,khl,khl_20gp,nhl',[rows[0].map((_,i)=>rows.reduce((n,row)=>n+row[i],0))]);
    save('gaps','entry_2021,n,next_season,after_one_blank,after_two_blanks,after_three_blanks,no_return_seen',
        group(gaps,r=>r.band).map(([key,v])=>[key,v.length,...[0,1,2,3,4].map(n=>v.filter(r=>r.gap===n).length)]));
}
