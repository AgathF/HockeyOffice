"""Dated shot sequences, tracked shifts, MoneyPuck season checks. No change to ratings."""
from core import *
import re,math,statistics
from nhl_extra import NHL
mp=('abrett99/nhl-playoff-pricing','a4f64fcb19fc858731c1778e36743dc16a62aacd','data/raw/moneypuck/goalies_2025.csv','251b6f7b246863096c00e32abd9e7f32caa24b88')
sample=('Query-farm/vgi-nhl','0766556467f22c3c0a08fef8fd0dc96e40024e1b','notebooks/fixtures/shiftcharts_2025020001.json','d2a308534ecdea84de938909131ee60aaa1f2a03')
def sec(t):
    m,s=t.split(':');return int(m)*60+int(s)
def run():
    reg={i:x['rating_id'] for x in read('Start') for i in x['aliases'].split('|') if i.startswith('nhl')}
    seasons=defaultdict(list);first=[]
    for r in read('PlayerGameStats',v3):
        if r['observedLeague']!='NHL' or r['season']!=2025 or r['stage']!='RS' or r['seconds']<=0:continue
        if r['position']=='G':seasons[r['id']].append(r)
        if str(r['game_id'])=='2025020001':first.append(r)
    facts=[];audit=[]
    mpath=get('nhl','g25.csv',*mp)
    for i,r in enumerate(rows(mpath),2):
        assert r['season']=='2025'
        h='nhl'+r['playerId'];rid=reg.get(h);b=seasons[h];gp=int(r['games_played'])
        teams=sorted({x['club'] for x in b})
        group=r['situation']
        ok=bool(rid and len(b)==gp and teams==[r['team']] and int(float(r['icetime']))==sum(x['seconds'] for x in b) and int(float(r['ongoal']))==sum(x['shots'] for x in b))
        url=f'https://github.com/{mp[0]}/blob/{mp[1]}/{mp[2]}#L{i}'
        audit.append(dict(row=i,rating_id=rid,id=h,gp=gp,club=r['team'],situation=group,teams='|'.join(teams),gp_box=len(b),on_goal=float(r['ongoal']),shots_box=sum(x['shots'] for x in b) if b else None,seconds=float(r['icetime']),box_seconds=sum(x['seconds'] for x in b) if b else None,rebounds=float(r['rebounds']),xRebounds=float(r['xRebounds']),freeze=float(r['freeze']),xFreeze=float(r['xFreeze']),usable=int(ok),url=url))
        if not ok or not float(r['ongoal']):continue
        for feat,skill in [('rebounds','g_rebound_control'),('freeze','g_puck_freeze')]:
            facts.append(dict(rating_id=rid,skill=skill,league='NHL',club=r['team'],period='2025/26',stage='REG',metric=feat,value=int(float(r[feat])),unit='events',url=url,source='N10',row=i,kind='proxy',games=gp,denominator=int(float(r['ongoal'])),expected=float(r['x'+feat.title()])))
    assert len(audit)==490
    save('MoneyPuckChecks',audit)
    print('MP eligible',sum(x['usable'] for x in audit))
    # Shift report cache. Only lines with shifts, player heading and totals, printed league report.
    sampledata=json.loads(get('nhl','shift.json',*sample).read_text(encoding='utf8'))['data']
    alias={x['id']:x['name_en'] for x in read('NhlScope',v4)}
    shifts=[];controls=0
    for side,team in [('TH','FLA'),('TV','CHI')]:
        url=f'https://www.nhl.com/scores/htmlreports/20252026/{side}020001.HTM'
        digest={'TH':'331efcbf07f7d3ff458aae68f725b8728efe35db36217cac9977d8048fefadab',
                'TV':'c3b0731bf6445ef6afd215b36970f2cad0d061f850ce4186a3c022e30d9e13b2'}
        assert filehash(local/'nhl'/(side+'.txt'))==digest[side],url
        for line in (local/'nhl'/(side+'.txt')).read_text(encoding='utf8').splitlines():
            locator,s=line.split(': ',1);a=s.split()
            if ',' in s:
                last=s.split(' ',1)[1].split(',')[0].lower()
                intervals=[];continue
            if a[0]!='TOT':
                intervals.append((int(a[0]),int(a[1]),sec(a[2]),sec(a[5]),sec(a[8]),locator))
                continue
            n=int(a[1]);toi=sec(a[3])
            assert len(intervals)==n and sum(x[4] for x in intervals)==toi and all(x[3]-x[2]==x[4] for x in intervals)
            candidates=[x for x in first if x['club']==team and x['seconds']==toi and (x.get('shifts') or n)==n]
            if len(candidates)!=1:continue
            h=candidates[0]['id'];rid=reg.get(h)
            if not alias.get(h,'').lower().endswith(last):continue
            for number,period,start,end,duration,loc in intervals:
                matches=[x for x in sampledata if x['typeCode']==517 and 'nhl'+str(x['playerId'])==h and x['shiftNumber']==number]
                if matches:
                    assert len(matches)==1 and matches[0]['duration'] and sec(matches[0]['duration'])==duration and matches[0]['period']==period
                    controls+=1
                shifts.append(dict(rating_id=rid,nhl_id=h,game='2025020001',date='2025-10-07',club=team,period=period,shift=number,start=start,end=end,duration=duration,url=url,row=loc,fixture=int(bool(matches))))
            if not rid or candidates[0]['position']=='G':continue
            rest=[y[2]-x[3] for x,y in zip(intervals,intervals[1:]) if x[1]==y[1] and y[2]>=x[3]]
            if rest:facts.append(dict(rating_id=rid,skill='recovery',league='NHL',club=team,period='2025-10-07',stage='REG',metric='between_shifts_median',value=statistics.median(rest),unit='s',url=url,source='N11',row=locator,kind='context',games=1,game='2025020001',denominator=len(rest)))
    assert controls==6
    print('shift players',len(set(x['nhl_id'] for x in shifts)),controls)
    save('NHLShifts',shifts)
    # This metric was not in v4. Do not count simple rebounds again.
    pbp=NHL/'raw/v2/skills/pbp25.csv'
    assert filehash(pbp)=='ebdfa0ea9f2f01bfca93ed113fb6ab480610ca2fbbcb672deb4c07242655c206'
    box={(x['gameid'],'nhl'+x['playerId']):x['abbrev'] for x in rows(NHL/'raw/v2/skills/box25.csv') if x['playerId']}
    pairs=[];prev=None;track=set()
    for i,x in enumerate(rows(pbp),2):
        g=x['gameid'];d=x['gameDate'];per=x['periodDescriptor.number'];ev=x['typeDescKey']
        if x['seasonIdx'] not in ['2','3'] or x['periodDescriptor.periodType']=='SO' or d>='2026-08-01':continue
        if ev not in ('shot-on-goal','goal','missed-shot','blocked-shot'):
            if ev not in ('hit',):prev=None
            continue
        old,prev=prev,None
        if ev=='blocked-shot' or not all(x['details.'+k] for k in ('goalieInNetId','xCoord','yCoord')):continue
        shooter=x['details.scoringPlayerId' if ev=='goal' else 'details.shootingPlayerId']
        if not shooter:continue
        h='nhl'+str(int(float(shooter)));k='nhl'+str(int(float(x['details.goalieInNetId'])))
        team=box.get((g,h));op=box.get((g,k))
        if not team or not op or team==op:continue
        time0=sec(x['timeInPeriod']);xx=float(x['details.xCoord']);yy=float(x['details.yCoord'])
        if not 25<=abs(xx)<89 or abs(yy)>43:continue
        angle=math.degrees(math.atan2(yy,89-abs(xx)))
        if ev=='shot-on-goal':prev=(g,per,k,team,time0,xx,angle,x['eventId'],i)
        if not old or old[:4]!=(g,per,k,team) or xx*old[5]<=0 or not 1<=time0-old[4]<=3:continue
        eid=x['eventId'];assert (g,eid) not in track;track.add((g,eid))
        diff=round(abs(angle-old[6]),3);stage='REG' if x['seasonIdx']=='2' else 'PO'
        url='https://api-web.nhle.com/v1/gamecenter/'+g+'/play-by-play'
        pairs.append(dict(game=g,stage=stage,date=d,row=i,event=eid,first_row=old[-1],first_event=old[-2],sec=time0-old[4],shooter=h,goalie=k,club=team,opponent=op,delta_deg=diff,angle=round(angle,3),prior_angle=round(old[6],3),result=ev,url=url))
        for pid,skill,club in [(k,'g_lateral',op),(h,'net_front',team)]:
            if pid not in reg or (pid==h and math.hypot(89-abs(xx),yy)>25):continue
            facts.append(dict(rating_id=reg[pid],skill=skill,league='NHL',club=club,period=d,stage=stage,metric='repeat_shot_angle_change',value=diff,unit='deg',url=url,source='N7',row=i,kind='context',games=1,game=g,event_id=eid))
    save('NHLShotPairs',pairs)
    save('NHLFacts',facts)
    print(Counter(x['source'] for x in facts))
if __name__=='__main__':run()
