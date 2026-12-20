"""Repeated home/away and previous-season NHL blocks. No new provider."""
from core import *
def run():
    p=idx(read('Profiles51'));hist=[];seen=set()
    for x in json.load(open(HOME/'Research-NHL-v3/research/nhl/sources.json',encoding='utf-8-sig')):
        if not x['file'].endswith('_skater_data.csv'):continue
        f=N.parents[1]/'v1'/x['file'];assert sha(f)==x['sha256']
        year=int(x['file'][:4]);assert 2021<=year<=2025
        for i,z in enumerate(csv.DictReader(f.open(encoding='utf-8-sig')),2):
            r='nhl'+z['PlayerID']
            if r not in p or not z['PlayerID'] or not float(z['TOI'] or 0):continue
            pos='D' if z['Position']=='D' else 'F'
            if pos!=p[r]['position']:continue
            assert (r,year) not in seen;seen.add((r,year))
            d=dict(rating_id=r,season=year,league='NHL',position=pos,clubs=z['Team'],games=int(float(z['GP'])),seconds=rnd(float(z['TOI'])*60),source_id='PS-A05',url=x['source_url']+'#L'+str(i))
            for k,field in zip('blocks wins lost hits shots goals penalties take give rush'.split(),['Shots Blocked','Faceoffs Won','Faceoffs Lost','Hits','Shots','Goals','Minor','Takeaways','Giveaways','Rush Attempts']):
                d[k]=int(float(z[field])) if z[field] not in ('','-') else None
            if d['blocks'] is not None:
                d['blocks60']=d['blocks']*3600/d['seconds'];hist.append(d)
    save('NHLSeasons',hist)
    prior={d['rating_id']:d for d in hist if d['season']==2024 and d['seconds']>=10800}
    gp=defaultdict(Counter);ref={};games=set()
    for i,x in enumerate(csv.DictReader((N/'box25.csv').open(encoding='utf-8-sig')),2):
        r='nhl'+x['playerId']
        if x['seasonIdx']!='2' or r not in p or not x['toi'] or not x['blockedShots'] or x['position']=='G':continue
        if p[r]['position']!=('D' if x['position']=='D' else 'F'):continue
        m,s=map(int,x['toi'].split(':'));sec=m*60+s
        if not sec:continue
        assert '2025-08-01'<=x['gameDate']<'2026-08-01' and (r,x['gameid']) not in games
        games.add((r,x['gameid']));loc=x['teamloc'];assert loc in ('home','away')
        gp[r,loc].update(seconds=sec,blocks=int(float(x['blockedShots'])),games=1)
        ref[r,loc]='https://api-web.nhle.com/v1/gamecenter/'+x['gameid']+'/boxscore'
    bench={}
    for pos in 'FD':
        for loc in ('home','away'):
            bench[pos,loc]=float(np.median([d['blocks']*3600/d['seconds'] for (r,t),d in gp.items() if t==loc and p[r]['position']==pos and d['seconds']>=10800]))
        bench[pos,'prior']=float(np.median([d['blocks60'] for d in prior.values() if d['position']==pos]))
    out=[];dec={key(x):x for x in read('Decisions')}
    for r in sorted(set(k for k,t in gp)):
        pos=p[r]['position'];z=dec[r,'shot_block']
        sign=z['delta'] if p[r]['league']=='NHL' else 0
        row=dict(rating_id=r,position=pos,source_id='PS-N7 PS-A05',previous_delta=sign)
        for loc in ['home','away','prior']:
            d=gp.get((r,loc)) if loc!='prior' else prior.get(r)
            med=bench[pos,loc]
            val=d['blocks']*3600/d['seconds'] if d else None
            if not d or d['seconds']<10800 or (val-med)*sign<=0:sign=0
            row.update({loc+'_seconds':d and d['seconds'],loc+'_blocks':d and d['blocks'], loc+'_rate':val,loc+'_median':med,loc+'_url':d and (d['url'] if loc=='prior' else ref[r,loc])})
        row['shot_block_sign']=sign
        row['reason']='Знак двух окон сверяется дома, в гостях и в сезоне 2024/25 при ≥180 минут в каждой выборке. '+('Подтверждён.' if sign else 'Нет трёх подтверждений или исходной поправки.')
        out.append(row)
    save('NHLContext',out);print('PS-A05',len(hist),'PS-N7',len(games),len(out),Counter(x['shot_block_sign'] for x in out))
    checkpoint('nhl_context')
if __name__=='__main__':run()
