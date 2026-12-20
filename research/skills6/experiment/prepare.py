from pathlib import Path
import sys,os
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from core import *
import net
H=HERE/'experiment'
WORK=H/'local'
DATA=WORK/'tables'
DATA.mkdir(parents=True,exist_ok=True)
PACK=O/'HockeyOffice-PlayerSkills-v6.zip'
V2=HOME/'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
V3=HOME/'Research-PlayerSkills-v3/research/skills3/local/stage'
def pinned():
    h=sha(PACK)
    assert h==(HERE/'release.sha256').read_text('utf8').split()[0]=='831558dbaf23f4700da4329c5caf06a882f6e87196130ff2bc0cf86ef8158fe0'
    return h
def commit_split():
    ids=idx(pick(z,'rating_id id position league') for z in read('Profiles51',T))
    aliases={k:r for r,x in ids.items() for k in (x['id'],r)}
    assert len(aliases)==2443
    split={}
    for lg in ['KHL','VHL','NHL']:
        for pos in 'FDG':
            rs=sorted([r for r,z in ids.items() if z['league']==lg and z['position']==pos],key=lambda r:hashlib.sha256(('skills6-A-01/'+r).encode()).hexdigest())
            for i,r in enumerate(rs):split[r]='train' if i<round(.60*len(rs)) else 'val' if i<round(.80*len(rs)) else 'test'
    assert len(split)==2428
    save('Split',({**ids[r],'part':s} for r,s in split.items()),DATA)
    print(Counter(split.values()))
    return ids,aliases,split
def rawgames(ids,aliases):
    by=defaultdict(list)
    def add(lg,r,y,date,game,sec,shots,goals,shifts,blocks,draws=0,wins=0,attempts=0,complete=0):
        if r not in ids or ids[r]['position']=='G' or not sec:return
        assert date<'2026-08-01' and y<=2025
        row=dict(game=str(game),date=date,seconds=sec,shots=shots,goals=goals,shifts=shifts,blocks=blocks,draws=draws,wins=wins,attempts=attempts,complete=complete)
        by[lg,r,y].append(row)
    extra={z['khl_id']:z['rating_id'] for z in read('IdentityReview',V2) if z['decision']=='confirmed'}
    for z in read('StatsKHL',V2):
        r=extra.get(z['khl_id'],z['rating_id'] if z['identity_ok'] else None)
        if r not in ids or ids[r]['position']!={'goaltender':'G','defensemen':'D','forward':'F'}[z['role']]:continue
        add('KHL',r,z['season'],z['date'],z['game'],z['seconds'],z['shots'],z['goals'],z['shifts'],z['blocks'],z['draws'],z['wins'],z['attempts'],z['completed'])
    for z in read('PlayerGameStats',V3):
        if z['observedLeague']!='VHL' or z['season']!=2025 or z['stage']!='RS':continue
        r=aliases.get(z['id'])
        if r not in ids or z.get('role',ids[r]['position'])!=ids[r]['position'] or z.get('role')=='G' or not z.get('seconds'):continue
        add('VHL',r,2025,z['date'],z['game'],z['seconds'],z.get('shots'),z.get('goals'),z.get('shifts'),z.get('blocks'),z.get('draws'),z.get('drawsWon'))
    for z in csv.DictReader((N/'box25.csv').open(encoding='utf-8-sig')):
        r='nhl'+z['playerId']
        if r not in ids or z['seasonIdx']!='2' or z['position']=='G' or not z['toi'] or ids[r]['position']!=('D' if z['position']=='D' else 'F'):continue
        m,s=map(int,z['toi'].split(':'))
        a=[int(float(z[k])) if z[k] else None for k in ('sog','goals','shifts','blockedShots')]
        add('NHL',r,2025,z['gameDate'],z['gameid'],60*m+s,*a)
    for k,v in by.items():
        v.sort(key=lambda t:(t['date'],t['game']))
        assert len(set(z['game'] for z in v))==len(v),k
    return by
def totals(rows):
    z=dict(games=len(rows))
    for k in ['seconds','shots','goals','shifts','blocks','draws','wins','attempts','complete']:
        z[k]=sum(t[k] for t in rows if t.get(k)!=None) if all(t.get(k)!=None for t in rows) else None
    return z
def obs(z,k):
    if k=='speed' or k=='peak':return z[k],z['games']
    if k=='blocks':return z['blocks']*3600/(z.get('block_seconds') or z['seconds']),int(z.get('block_seconds') or z['seconds'])
    if k=='pass':return z['complete']/z['attempts'],z['attempts']
    if k=='draw':return z['wins']/z['draws'],z['draws']
    raise KeyError(k)
def ok(z,k):
    if not z or not z.get('seconds'):return False
    if k in ('speed','peak'):return z.get(k)!=None and z['games']>=30
    if k=='blocks':return z.get(k)!=None and z.get('block_seconds',z['seconds'])>=10800
    if k=='pass':return (z.get('attempts') or 0)>=400 and z.get('complete')!=None
    return (z.get('draws') or 0)>=100 and z.get('wins')!=None
def feats(z,met,rich,detail=False):
    sec=z['seconds'];d=dict(games=z['games'],minutes=sec/60/z['games'])
    if rich:
        for k in ['blocks','draws']+(['shots','goals','shifts'] if detail else []):
            if k==met or k=='draws' and met=='draw':continue
            if z.get(k)!=None:
                d[k+'60']=z[k]*3600/sec
    return d
def faceoffs(ids,split):
    # A keeps a single direction by event hash. An event never appears in another partition.
    a=defaultdict(Counter);b=defaultdict(list);seen=set()
    for z in read('Faceoffs',T):
        if z['stage']!='REG':continue
        assert z['event_id'] not in seen;seen.add(z['event_id'])
        pa,pb=z['winner_nhl'],z['loser_nhl']
        side=int(hashlib.sha256(z['event_id'].encode()).hexdigest(),16)%2
        for r,q,w in [(pa,pb,1),(pb,pa,0)]:
            if r==sorted([pa,pb])[side]:a[r].update(draws=1,wins=w)
            b[r].append((z['date'],q,w))
    # Opponent success against others exclusively in past. No future opponent schedule.
    res={}
    for cutoff,begin,end,part in [('2025-12-01','2025-10-01','2026-01-01','early'),('2026-01-01','2025-10-01','2026-05-01','late')]:
        h={r:[(q,w) for t,q,w in v if begin<=t<cutoff] for r,v in b.items()}
        for r,history in h.items():
            future=[w for t,q,w in b[r] if cutoff<=t<end and (part=='late' or (split.get(q)=='val')==(split.get(r)=='val'))]
            if len(history)<(60 if part=='early' else 100) or len(future)<(25 if part=='early' else 100):continue
            opponents=Counter(q for q,w in history);adj=0.
            for q,cnt in opponents.items():
                tmp=[w for k,w in h[q] if k!=r]
                adj+=cnt*((sum(tmp)+100)/(len(tmp)+200)-.5)
            res[r,part]=(sum(w for q,w in history)/len(history),len(history),sum(future)/len(future),len(future),adj/len(history))
    return a,res
def canonical(row):
    return tuple(row[k] for k in ('task','league','pos','metric','mask'))
def generate(ids,aliases,split):
    games=rawgames(ids,aliases);events,draws=faceoffs(ids,split)
    panel={};speeds=defaultdict(list)
    for z in read('SpeedGames',T):speeds[z['rating_id'],z['season']].append(z)
    for seq in speeds.values():seq.sort(key=lambda z:z['date'])
    ages=defaultdict(set)
    for z in read('SeasonPanel',T):
        if z['position']!='G':
            panel[z['league'],z['rating_id'],z['season']]=z
    for z in read('NHLSeasons',T):
        z['draws']=z['wins']+z['lost'] if z['lost']!=None and z['wins']!=None else 0
        panel['NHL',z['rating_id'],z['season']]=z
    for z in read('NHLEdge',T):
        k=('NHL',z['rating_id'],z['season'])
        if k in panel and z.get('peak_kmh'):panel[k]['peak']=z['peak_kmh']
    for k,z in panel.items():
        lg,r,year=k
        if lg=='KHL' and (r,year) in speeds:
            q=speeds[r,year]
            z['speed']=float(np.percentile([x['kmh'] for x in q],90));z['speed_n']=len(q)
        ages[r,year].add(lg)
    def make(task,lg,r,met,mask,part,y,n,x,period,past=None,count=0,**more):
        assert np.isfinite(list(x.values())).all() and np.isfinite(y) and n>0
        if task=='A':assert split[r]==part and past==None
        if past!=None:x.update(past_rate=past,past_n=count)
        return dict(task=task,league=lg,pos=ids[r]['position'],metric=met,mask=mask,part=part,r=r,y=y,n=n,x=x,past_y=past,past_n=count,period=period,**more)
    movements=[]
    for (lg,r,t),z in sorted(panel.items()):
        pos=ids[r]['position'];prev=panel.get((lg,r,t-1));gp=games.get((lg,r,t))
        for met in ['blocks','pass','draw','peak','speed']:
            if met=='draw' and pos!='F':continue
            if met=='speed' and z.get('speed_n',0)<30:continue
            if met=='pass' and lg!='KHL':continue
            cur=z
            if lg=='NHL' and t==2025 and met=='blocks':
                if not gp:continue
                cur=totals(gp)
            if not ok(cur,met):continue
            y,n=obs(cur,met)
            if met=='speed':n=z['speed_n']
            if t==2025 and lg==ids[r]['league'] and gp:
                a=y;m=n
                if lg=='NHL' and met=='draw':
                    m=events[r]['draws']
                    if m<100:continue
                    a=events[r]['wins']/m
                for mask,limit in [('base',None),('rich',None),('first5',5),('first1',1)]:
                    f=feats(totals(gp[:limit]),met,mask!='base',True)
                    if lg=='NHL':f.pop('draws60',None)
                    yield make('A',lg,r,met,mask,split[r],a,m,f,'2025/26')
            if t==2025 and not prev and (set(ages.get((r,t-1),()))-{lg}):
                for prior_lg in sorted(ages[r,t-1]-{lg}):
                    other=panel[prior_lg,r,t-1]
                    if ok(other,met) and met in ('blocks','draw','pass'):
                        a0,n0=obs(other,met);movements.append(dict(rating_id=r,position=pos,source=prior_lg,destination=lg,metric=met,before=a0,after=y,n0=n0,n=n))
            if met=='speed' or not ok(prev,met):continue
            a0,n0=obs(prev,met)
            for mask in ['base','rich']:
                f=feats(prev,met,mask=='rich',lg=='NHL')
                if lg=='NHL':f.pop('shifts60',None)
                if lg=='VHL' and met=='draw':f.pop('blocks60',None)
                part='test' if t==2025 else 'val' if t==2024 else 'train'
                if lg=='VHL' and met=='blocks' and t==2024:part='val' if split[r]=='val' else 'train'
                yield make('B',lg,r,met,mask,part,y,n,f,f'{t-1}→{t}',a0,n0)
    save('Transfers',movements,DATA)
    so=list(read('NetShootout',T)); attempts=[]
    for field in ('skater','rating_id'):
        for r in sorted(set(z[field] for z in so if z[field])):
            q=[v for v in so if v[field]==r]
            attempts.append(dict(rating_id=r,role=field,first=sum(v['date']<'2026-01-01' for v in q),second=sum(v['date']>='2026-01-01' for v in q),
              goals=sum(v['outcome']=='goal' for v in q),missed=sum(v['outcome']=='missed-shot' for v in q),failed=sum(v['outcome']=='failed-shot-attempt' for v in q),opponents=len(set(v['goalie' if field=='skater' else 'shooter'] for v in q))))
    assert not any(min(z['first'],z['second'])>=20 for z in attempts)
    save('ShootoutAudit',attempts,DATA)
    for (r,year),v in sorted(speeds.items()):
        if year!=2024 or len(v)<30:continue
        for past,answer,part,period in [(v[:len(v)//2],v[len(v)//2:],'val' if split[r]=='val' else 'train','2024/25 halves'),(v,speeds.get((r,2025),[]),'test','2024→2025')]:
            if len(answer)<(30 if part=='test' else 15):continue
            assert max(z['date'] for z in past)<min(z['date'] for z in answer)
            kmh=[z['kmh'] for z in past];m=float(np.percentile(kmh,90))
            y=float(np.percentile([z['kmh'] for z in answer],90))
            for mask in ['base','rich','first5']:
                seq=past[:5] if mask=='first5' else past
                f=feats(totals(seq),'speed',False)
                if mask!='base':f.update(median=float(np.median([z['kmh'] for z in seq])),shifts=sum(z['shifts'] for z in seq)/len(seq),away=sum(z['away'] for z in seq)/len(seq))
                yield make('B','KHL',r,'speed',mask,part,y,len(answer),f,period,float(np.percentile([z['kmh'] for z in seq],90)),len(seq))
    for (lg,r,t),rows in sorted(games.items()):
        if lg!='NHL':continue
        for part,end,finish in [('early','2025-12-01','2026-01-01'),('late','2026-01-01','2026-05-01')]:
            past=[z for z in rows if z['date']<end];answer=[z for z in rows if end<=z['date']<finish]
            if not past or not answer:continue
            a=totals(past);b=totals(answer)
            subset='test' if part=='late' else 'val' if split[r]=='val' else 'train'
            for met in ['blocks','draw']:
                if met=='blocks':
                    if a['blocks']==None or b['blocks']==None or min(a['seconds'],b['seconds'])<(5400 if part=='early' else 10800):continue
                    old,n0=obs(a,'blocks');y,n=obs(b,'blocks');adj=0
                else:
                    if ids[r]['position']!='F' or (r,part) not in draws:continue
                    old,n0,y,n,adj=draws[r,part]
                for mask in ['base','rich']:
                    f=feats(a,met,mask=='rich',True);f.pop('draws60',None)
                    if met=='draw':f['opposition']=adj
                    yield make('B_half',lg,r,met,mask,subset,y,n,f,part,old,n0,adj=adj)
    yield from net.datasets(split,T)
def main():
    before=pinned();ids,aliases,split=commit_split()
    groups=defaultdict(list)
    for row in generate(ids,aliases,split):groups[canonical(row)].append(row)
    masks=[];folds=[];features=[];labels=[];selection=[]
    for k,ls in list(groups.items()):
        task,lg,pos,met,mask=k
        if task=='A' and mask=='rich' and pos!='G':
            low,high=np.quantile([z['x']['minutes'] for z in ls if z['part']=='train'],[1/3,2/3])
            lookup={m:{v['r']:v for v in groups[k[:-1]+(m,)]} for m in ['first1','first5','rich']}
            groups[k[:-1]+('skew',)]=[{**lookup['first1' if z['x']['minutes']<=low else 'first5' if z['x']['minutes']<=high else 'rich'][z['r']],'mask':'skew'} for z in ls]
    for k,ls in sorted(groups.items()):
        fields=sorted(set.intersection(*(set(z['x']) for z in ls if z['part']=='train'))) if any(z['part']=='train' for z in ls) else []
        assert not any('rating' in s or 'name' in s or 'id'==s or 'salary' in s for s in fields)
        if k[0]=='A':
            assert not set(fields)&{'past_n','past_rate','speed','peak','distance','wins','completed','kmh','freeze','repeat'}
            assert len(ls)==len(set(z['r'] for z in ls))
            assert not (k[3]=='blocks' and 'blocks60' in fields)
            assert not (k[3]=='draw' and 'draws60' in fields)
        counts=[len(set(z['r'] for z in ls if z['part']==f)) for f in ('train','val','test')]
        use=all(n>=v for n,v in zip(counts,[25,6,6]))
        meta=dict(zip(('task','league','pos','metric','mask'),k))
        masks.append({**meta,'train':counts[0],'val':counts[1],'test':counts[2],'eligible':int(use),'fields':' '.join(fields)})
        if k[0]=='A' and k[-1]=='base':
            complete={z['r'] for z in ls}
            all_ids=[r for r,x in ids.items() if x['league']==k[1] and x['position']==k[2]]
            stats=idx(read('ProfileComparison'))
            for tag,sub in [('eligible',sorted(complete)),('incomplete',sorted(set(all_ids)-complete))]:
                if not sub:continue
                selection.append({**meta,'group':tag,'n':len(sub),'games':float(np.median([stats[r]['games'] or 0 for r in sub])),'no_minutes':sum(stats[r]['usage']=='missing' for r in sub),'lower':sum(stats[r]['usage']=='lower' for r in sub),'short':sum(stats[r]['usage']=='short' for r in sub)})
        if not use:continue
        for z in ls:
            num=len(features)
            assert all(q in z['x'] for q in fields),(k,z['r'],fields,z['x'])
            features.append({**meta,'row':num,'r':z['r'],'part':z['part'],'period':z['period'],'past_y':z['past_y'],'past_n':z['past_n'],'x':[z['x'][q] for q in fields]})
            labels.append(dict(row=num,part=z['part'],y=z['y'],n=z['n']))
    save('Inputs',features,WORK)
    for part in ('train','val','test'):save('Labels_'+part,(z for z in labels if z['part']==part),WORK)
    save('Design',masks,DATA);save('Selection',selection,DATA)
    csvout(H/'design.csv',masks);csvout(H/'selection.csv',selection)
    files=[H/'PLAN.md',H/'prepare.py',DATA/'Split.jsonl',DATA/'Design.jsonl',WORK/'Inputs.jsonl',*sorted(WORK.glob('Labels*.jsonl'))]
    lock={str(p.relative_to(H)):sha(p) for p in files}
    (WORK/'lock.json').write_text(enc(lock),encoding='utf8')
    (H/'preregistration.json').write_text(enc(dict(parent='08443ab389b0d097742ffa2543800e54598c2fbf',package=before,files=lock))+'\n',encoding='utf8')
    print(len(features),'observations across masks,',len(masks),'tasks,',sum(x['eligible'] for x in masks),'eligible')
if __name__=='__main__':main()
