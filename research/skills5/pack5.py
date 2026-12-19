"""Two passes: freeze the baseline, then optionally transport the pre-approved delta once."""
from forecast5 import *
from contextlib import redirect_stdout
def seal(models,d,profiles,suffix):
    levels={i:int(p['overall100'])/100 for i,p in profiles.items() if i in keys_set}
    assert len(levels)==3623
    f=forecast(models,d,levels)
    dump('Frozen'+suffix,f.values())
    return sha((L/('Frozen'+suffix+'.jsonl')).read_bytes())
keys_set=set(keys)
def late():
    corrections={}
    for x in m.old('PlayerPotential'):
        r=pack[x['id']]
        assert round(x['original']*1000)==int(r[12]) and round(x['adjusted']*1000)==int(r[13])
        w=int(r[14]);delta=int(r[13])-int(r[12])
        if not w:assert not delta;continue
        assert 10000<=w<=15000 and delta>0 and round(x['delta']*1000)==delta
        k=r[2]
        row=dict(rating_id=k,weight=w/100000,delta=delta/1000,old=int(r[12])/1000,old_final=int(r[13])/1000)
        assert corrections.setdefault(k,row)==row
    assert len(corrections)==25
    dump('Late25',corrections.values())
    return corrections
def make(profiles,suffix,sealed):
    frozen=idx(saved('Frozen'+suffix),'rating_id')
    old=idx(saved('Baseline'))
    corr=late()
    result=[];canon={};count=0
    lines=[h[0][0].replace('v4','v5')+'|'+'|'.join(h[0][1:]),*['|'.join(a) for a in h[1:]]]
    for i,r in pack.items():
        j=r[2];kind=r[3];p=profiles[i];x=old[i];f=frozen[j]
        pts={k:int(p[k]) for k in fields(kind)}
        value=m.score(pts,kind)
        assert value==int(p['overall100'])==round(f['level']*100)
        rr=r.copy();rr[11]=rr[16]=str(value);rr[21]='v5'
        rr[15]=base64.b64encode(bytes(pts.values())).decode();rr[10]=p['grades']
        if suffix=='50':assert all(rr[k]==r[k] for k in (10,11,15,16))
        original=round(1000*f['base'])
        rr[12:15]=[str(original),str(original),'0']
        nofuture=rr.copy()
        if j in corr:
            rr[13]=str(min(99000,original+round(corr[j]['delta']*1000)))
            rr[14]=str(round(corr[j]['weight']*100000))
        assert rr[:13]+rr[15:]==nofuture[:13]+nofuture[15:]
        assert canon.setdefault(j,rr[10:18])==rr[10:18]
        count+=len(pts)
        before=int(r[13])-int(r[11])*10;room=int(rr[13])-value*10
        assert 0<=room and original>=value*10 and int(rr[13])<=99000
        assert all(r[k]==rr[k] for k in (*range(10),17,18,19,20,22,23,24))
        if suffix!='50':rr.append(str(age(j) or 0))
        lines.append('|'.join(rr))
        result.append(dict(**x,**{k:v for k,v in f.items() if k!='rating_id'},old_adjusted=int(r[13])/1000,
                 old_room=before/1000,old_hidden=before<0 and (int(r[13])+500)//1000==(int(r[11])+50)//100,
                 version=suffix,delta=(int(rr[13])-original)/1000,weight=int(rr[14])/100000,
                 adjusted=int(rr[13])/1000,room=room/1000,overall=(value+50)//100,
                 compare_B=round(min(99,f['level']+x['transfer']),3)))
    assert sha((L/('Frozen'+suffix+'.jsonl')).read_bytes())==sealed
    data=('\n'.join(lines)+'\n').encode()
    assert len(data)<1048576 and len(canon)==3623
    path=L/('Skills'+suffix+'.gz')
    path.write_bytes(gzip.compress(data,compresslevel=9,mtime=0))
    assert unpack(path)[0]==data
    dump('Potential'+suffix,result)
    dump('People'+suffix,(a for a in result if a['id']==a['rating_id']))
    totals=[]
    for groupname in ('KHL','VHL','NHL','UFA','archive','clubs'):
        base=[a for a in result if (active(a['league']) if groupname=='clubs' else a['league']==groupname)]
        for pos in ('all','F','D','G'):
            for ag in ('all','<20','20–22','23–25','26–29','30–33','34+','?','U23'):
                group=[a for a in base if (pos=='all' or a['position']==pos) and (ag=='all' or a['age_group']==ag or ag=='U23' and (a['age'] or 99)<23)]
                if not group:continue
                row=dict(league=groupname,position=pos,ages=ag,n=len(group))
                for k in ('v4','level','original','old_adjusted','base','adjusted','old_room','room','expected1','expected3','transfer','overall'):
                    nums=[a[k] for a in group]
                    for stat,x in zip(('min','p10','median','p90','max','mean'),[*np.percentile(nums,[0,10,50,90,100]),np.mean(nums)]):
                        row[k+'_'+stat]=pct(x)
                for k in ('old_room','room'):
                    nums=[a[k] for a in group]
                    for cat,fn in [('negative',lambda n:n<0),('zero',lambda n:n==0),('small',lambda n:0<n<1),
                            ('positive',lambda n:n>0),('deep',lambda n:n< -5)]:
                        row[k+'_'+cat]=sum(map(fn,nums))
                row.update(masked=sum(a['old_hidden'] for a in group),opened=sum(a['old_room']<0<a['room'] for a in group),
                           remained=sum(a['old_room']<0==a['room'] for a in group),n80=sum(a['overall']>=80 for a in group),
                           n85=sum(a['overall']>=85 for a in group))
                totals.append(row)
                if pos=='all' and (ag=='all' or groupname=='clubs'):print(groupname,ag,*(row[k] for k in ('n','old_room_negative','opened','remained','room_zero','room_median','room_max','expected3_mean','overall_mean','n80','n85')))
    dump('Groups'+suffix,totals)
    print(path.name,sha(data),count)
    return sha(data)
def run(suffix='50'):
    with (L/'fit.log').open('w') as f,redirect_stdout(f):models,d=train()
    if suffix=='50':profiles=prof
    else:
        from evidence5 import revise
        profiles=revise()
    sealed=seal(models,d,profiles,suffix)
    return make(profiles,suffix,sealed)
if __name__=='__main__':run(sys.argv[1] if len(sys.argv)>1 else '50')
