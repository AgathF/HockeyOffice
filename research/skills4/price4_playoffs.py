"""Private 2025/26 playoff tables for factual history and independent usage checks."""
from collections import Counter, defaultdict
import os
import csv
import re
from inputs4 import L, ROOT, Q, people, load, csvout

DATA=L/'price4input'
URL='https://www.sport-express.net/hockey/L/khl/2025-2026/statistic/players/?isMobile=false&role='
VHL='https://www.vhlru.ru/stats/players/1375/'
ROLES={'D':'defenses','F':'forwards','G':'goalkeepers'}

def translit(s):
    return re.sub(r'\b[а-я]\. |\(\d+\)', '',s.lower().replace('ё','е')).strip()

def seconds(s):
    m,s=map(int,s.split(':'))
    assert 0<=s<60
    return m*60+s

def build():
    anchors=defaultdict(set)
    for o in load(os.environ['HO_SEASON_EVENTS']):
        if o['feed'] not in ('K25','S25') or o['source_season']!='2025/26': continue
        pid=o['player_id']
        if pid not in people or pid in Q or people[pid]['position']!=o['role']: continue
        name=translit(people[pid]['name'])
        # Explicit transliteration of Mitchell Miller, anchored to team, position and regular season.
        if pid=='khl43519':name='митчелл миллер'
        if pid=='sim100042':name='закари фукале'
        if pid=='sim100129':name='бобби нарделла'
        if o['feed']=='S25':
            name=' '.join(name.split()[::-1])
        anchors[o['league'],o['role'],o['team'],o['jersey'],name].add(pid)
    out=[];gaps=[]
    for league,file in [('KHL','khl.tsv'),('VHL','1375.tsv')]:
        with (DATA/file).open(encoding='utf-8-sig',newline='') as fp:
            for z in csv.reader(fp,delimiter='\t'):
                pos,name=z[:2]
                if league=='VHL':
                    no,club=z[2:4];gp=int(z[4]);src=VHL
                    identity=translit(' '.join(name.split()[:2]))
                else:
                    no,club='',z[2];gp=int(z[3]);src=URL+ROLES[pos]
                    identity=translit(name)
                ids=anchors[league,pos,club,no,identity]
                if len(ids)!=1:
                    gaps.append(dict(league=league,position=pos,team=club,name=name,number=no,
                                     gp=gp,matches=len(ids),source=src))
                    continue
                pid=next(iter(ids))
                a=dict(id=pid,season=2025,league=league,stage='PO',team=club,position=pos,gp=gp,
                       goals=None,assists=None,pim=None,shots=None,plusMinus=None,seconds=None,
                       starts=None,shotsAgainst=None,saves=None,ga=None,shutouts=None,hits=None,
                       blocks=None,draws=None,drawsWon=None,ppGoals=None,shGoals=None,source=src,
                       retrieved='2026-12-19',published=None,
                       match='G31 regular season ID + full name + position + team'+(' + jersey' if no else ''))
                if pos=='G':
                    if league=='VHL':
                        a.update(shotsAgainst=int(z[8]),saves=int(z[10]),ga=int(z[9]),
                                 shutouts=int(z[15]),pim=int(z[16]),seconds=seconds(z[17]))
                    else:
                        a.update(shotsAgainst=int(z[5]),saves=int(z[6]),ga=int(z[8]),shutouts=int(z[10]))
                    assert a['ga']+a['saves']==a['shotsAgainst']
                elif league=='VHL':
                    a.update(goals=int(z[5]),assists=int(z[6]),plusMinus=int(z[8]),pim=int(z[11]),
                             shots=int(z[18]),seconds=seconds(z[24])*gp,hits=int(z[26]),blocks=int(z[27]),
                             draws=int(z[21]),drawsWon=int(z[22]),ppGoals=int(z[13]),shGoals=int(z[14]))
                    assert a['goals']+a['assists']==int(z[7])
                else:
                    a.update(goals=int(z[4]),assists=int(z[5]),plusMinus=int(z[7]),pim=int(z[8]),
                             shots=int(z[10]),seconds=seconds(z[9])*gp)
                    assert a['goals']+a['assists']==int(z[6])
                assert gp>0 and (a['seconds'] is None or a['seconds']>0)
                a.update(observedLeague=league,role=pos,partial=0,against=a['ga'])
                if pos=='G':a['shots']=a['shotsAgainst']
                out.append(a)
    assert len({(o['id'],o['league'])for o in out})==len(out)
    csvout('PricePlayoffs',out);csvout('PricePlayoffsUnlinked',gaps)
    print('Linked:',Counter(a['league']for a in out),'Unlinked:',Counter(a['league']for a in gaps))

if __name__=='__main__':build()
