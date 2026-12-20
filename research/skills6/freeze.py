"""Lock the observation inventory before computing any new marks."""
from core import *
def registry():
    base=list(read('Registry21'));assert len(base)==182
    ids=idx(base,'source_id');urls={x['url'].rstrip('/'):x['source_id'] for x in base if x.get('url')}
    for fold in ['goalies','skaters','nhlrisk']:
        f=HERE/fold/'sources.csv'
        with f.open(encoding='utf-8-sig') as file:
            delim=';' if ';' in file.readline() else ','
            file.seek(0)
            for x in csv.DictReader(file,delimiter=delim):
                if not x.get('source_id'):raise ValueError(x)
                s=x['source_id'];url=x.get('url','').rstrip('/')
                if s in ids:continue
                if url and url in urls:
                    ids[urls[url]]['aliases6']=(ids[urls[url]].get('aliases6','')+' '+s).strip()
                    continue
                x['origin']='6';base.append(x);ids[s]=x
                if url:urls[url]=s
    save('Registry6',base)
def run():
    registry()
    p=idx(read('Profiles51'));g=list(read('GuideInitial',T))
    tt=defaultdict(set);sources=defaultdict(set)
    for x in read('Cells20'):
        if x['signal20']:tt[key(x)].add('21')
    for x in read('NewPairs'):tt[key(x)].add('21')
    def extra(r,k,kind,src):
        if r not in p:return
        tt[r,k].add(kind);sources[k].add(src)
    for x in read('skaters/recovered',L):
        for k,field,kind in [('speed','kmh','tracking'),('shot_block','seconds','direct'),('passing','attempts','direct'),('faceoff','draws','direct')]:
            if x[field]:extra(x['rating_id'],k,kind,'PS-G01')
    for table in ('goalies/links','skaters/external','nhlrisk/links'):
        for x in read(table,L):extra(x['rating_id'],x['skill'],x['kind'],x['source_id'])
    for x in read('goalies/shootout',L):
        extra(x['skater'],'shootout','direct','PS-N7')
        extra(x['rating_id'],'g_shootout','direct' if x['outcome'] in ('goal','shot-on-goal') else 'context','PS-N7')
    for x in read('NHLEdge',T):
        for k,f,t in [('speed','peak_kmh','tracking'),('long_shot','point_sog','proxy'),('net_front','crease_sog','proxy')]:
            if x.get(f):extra(x['rating_id'],k,t,x.get('source_id','PS-A03') if k=='speed' else 'PS-A03')
    for x in read('NHLSeasons',T):
        r=x['rating_id']
        if x['seconds']>0:extra(r,'shot_block','direct','PS-A05')
        if x['wins'] or x['lost']:extra(r,'faceoff','direct','PS-A05')
    rows=[];guide=idx(g,'skill')
    for x in read('CoverageInitial',T):
        k=x['skill'];ids=[r for r,z in p.items() if z['league']==x['league'] and z['position']==x['position']]
        sets=[set().union(*(tt[r,s] for s in set(origins(k)+[k]))) for r in ids]
        old=sum('21' in q for q in sets)
        assert old==x['above_context'],(k,x['league'],x['position'],old,x['above_context'])
        n=sum(bool(q-{'context'}) for q in sets)
        rows.append(dict(**x,after=n,gained=n-old,with_new_slice=sum(bool(q-{'21','context'}) for q in sets),
           **{'added_'+kind:sum(kind in q and '21' not in q for q in sets) for kind in ['tracking','direct','proxy','expert']}))
    for k,x in guide.items():
        x['coverage']=' · '.join(f"{z['league']} {z['position']} {z['above_context']}→{z['after']}/{z['n']}" for z in rows if z['skill']==k)
        x['sources']=' '.join(sorted(set(x['sources'].split()).union(sources[k]))) if x['sources']!='Только v5.1' or not sources[k] else ' '.join(sorted(sources[k]))
    save('Coverage6',rows);save('Guide6',g);csvout(HERE/'coverage.csv',rows)
    # Include the exact input rows of the conversion in the private package.
    for name in ['Profiles51','People21','RolePanel','SpeedPanel','SeasonPanel','NHLBlocks','Gaps21','NewPairs','SpeedGames','Faceoffs','Proposals']:
        save(name,read(name))
    for fold,prefix in [('skaters','Ru'),('goalies','Net'),('nhlrisk','Prospect')]:
        for f in sorted((L/fold).glob('*.jsonl')):
            if f.stat().st_size:
                save(prefix+f.stem.title().replace('_',''),({k:enc(v) if isinstance(v,(dict,list)) else v for k,v in x.items()} for x in lines(f)))
    save('ExtraInputHashes',({'name':f.relative_to(HOME).as_posix(),'sha256':sha(f)} for f in [RC/'PublicPositions32.csv',N.parents[2]/'exports/csv/Players.csv',N.parents[2]/'exports/csv/TrackingStats.csv',*sorted((N.parents[1]/'v1').glob('*_skater_data.csv'))]))
    save('Missing6', (dict(rating_id=r,skill=s) for r,z in p.items() for s in guide if (z['position']=='G')==s.startswith('g_') and not set().union(*(tt[r,k] for k in origins(s)+[s]))-{'context'}))
    paths=[*sorted((L/'skaters').glob('*.jsonl')),*sorted((L/'goalies').glob('*.jsonl')),*sorted((L/'nhlrisk').glob('*.jsonl'))]
    paths.extend(T/(k+'.jsonl') for k in ['Inputs','ExtraInputHashes','Missing6','GuideInitial','CoverageInitial','NHLSeasons','NHLContext','NHLEdge','Registry6','Guide6','Coverage6'])
    assert all((L/fold/'players.jsonl') in paths for fold in ['skaters','nhlrisk','goalies'])
    fingerprint={p.relative_to(HERE).as_posix():sha(p) for p in paths}
    (L/'source-lock.json').write_text(enc(fingerprint),encoding='utf8')
    print('Locked',len(paths),'files',len(list(read('Registry6',T))),'sources',sum(z['gained'] for z in rows),'additional links')
    checkpoint('sources_locked')
if __name__=='__main__':run()
