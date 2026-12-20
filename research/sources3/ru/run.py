"""PlayerSources v3. Russian skaters. Run with Python 3.11+, stdlib, no web calls."""
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from statistics import median
import csv
import hashlib
import json
import math

BASE = Path(__file__).resolve().parents[1]
ROOT = BASE.parents[2]
T2 = ROOT / 'Research-PlayerSources-v2/research/player-sources-v2/local/tables'
T6 = ROOT / 'Research-PlayerSkills-v6/research/skills6/local/tables'
T3 = ROOT / 'Research-PlayerSkills-v3/research/skills3/local/stage'
OUT = BASE / 'local/ru'
OUT.mkdir(exist_ok=True, parents=True)
files = set()
reg = {}
new = []
stop = '2026-08-01'


def rows(folder, name):
    path = folder / (name + '.jsonl')
    files.add(path)
    with path.open(encoding='utf-8-sig') as f:
        yield from map(json.loads, f)


def local(name):
    path = OUT / (name + '.csv')
    files.add(path)
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def save(name, table):
    table = list(table)
    with (OUT / (name + '.csv')).open('w', encoding='utf-8', newline='') as f:
        w = csv.DictWriter(f, fieldnames=list(table[0]))
        w.writeheader()
        w.writerows(table)
    print(name, len(table))


P = {x['rating_id']:x for x in rows(T6,'Profiles6') if x['league'] in ('KHL','VHL') and x['position']!='G'}
assert len(P)==1278 and sum(r!=x['id'] for r,x in P.items())==13
B = {x['rating_id']:x['birth'] for x in rows(T3,'PlayerIdentity')
     if x['rating_id'] in P and x['league']==P[x['rating_id']]['league']}
S = {(x['rating_id'],x['skill']):x for x in rows(T6,'Skills6') if x['rating_id'] in P}
assert len(S)==1278*24
R = {x['source_id']:x for x in rows(T6,'Registry6')}
assert len(R)==253
for key, unit, denom, note in [
    ('G01','секунды','игрок и матч','Сверка привязки и сумм. Используются только регулярки с 2024 по 2025 включительно по году начала.'),
    ('G02','отборы за 60 минут','оценка секунд за все игры окна','Среднее время округлено до секунд. Нет всех попыток и разбивки отборов по составам.'),
    ('G03','доля точек, %','допущенные броски на карте','Два файла в одной версии. Срез карты неполный. Нет траектории, давления и калибровки размеров арен.'),
    ('V1','матчи с К или А','матчи в выборке протоколов','Роль в конкретной заявке. Нет измерения лидерских качеств.')]:
    v=R['PS-'+key]
    reg[key]=dict(source='RU3-'+key,url=v['url'],version=v['version'],access='Локальный снимок v2, ссылка открытая',
                  license=v['license'],unit=unit,denominator=denom,limitation=note)


def add(r, skill, value, unit, n, src, kind, reason):
    assert (r,skill) in S and n>0 and src in reg and kind in ('fact','derived','mirror','context')
    assert kind=='context' or math.isfinite(value)
    new.append(dict(rating_id=r,skill=skill,value=value,unit=unit,n=n,source=reg[src]['source'],kind=kind,reason=reason))


def age(r, day):
    if not B.get(r):
        return None
    d, b = date.fromisoformat(day), date.fromisoformat(B[r])
    return d.year-b.year-int((d.month,d.day)<(b.month,b.day))


# G01 + G03. Reopen ONLY the prior missing-ID hold, keep all other v2 exclusions.
games = {x['game']:x for x in rows(T2,'GamesKHL')}
arena_file = T2.parent / 'g01/games.csv'
files.add(arena_file)
with arena_file.open(encoding='utf-8-sig',newline='') as af:
    venues = {x['game_id']:x['arena'] for x in csv.DictReader(af)
              if x['season'] in ('2024/2025','2025/2026') and x['stage_type']=='regular'}
stats = {x['row']:x for x in rows(T2,'StatsKHL')}
rec = {x['source_row']:x['rating_id'] for x in rows(T6,'RuRecovered')}
rev = {x['khl_id']:x['rating_id'] for x in rows(T2,'IdentityReview')
       if x['decision']=='confirmed' and x['rating_id'] in P}
assert len(rec)==1403 and len(rev)==2
anchors = {}
history = defaultdict(list)
for row,x in stats.items():
    assert x['date']==games[x['game']]['date']<stop and x['season'] in (2024,2025) and x['stage']=='REG'
    if x['seconds']<=0:
        continue
    r = rec.get(row) or rev.get(x['khl_id']) or (x['rating_id'] if x['identity_ok'] else None)
    if r not in P or x['role']!={'D':'defensemen','F':'forward'}[P[r]['position']]:
        continue
    assert row not in rec or r=='vhl'+x['khl_id']
    if x['khl_id'] in rev:
        name = P[r]['name'].replace('ё','е').split()
        assert x['name'].replace('ё','е').split()[:2]==[name[-1],name[0]]
    anchors[row] = r
    history[r,x['season']].append(x)


def shots():
    seen = set()
    points, missed, tally = [], Counter(), Counter()
    base = R['PS-G03']['url'].rsplit('/',1)[0]+'/'
    for x in rows(T2,'G03Shots'):
        row = x['roster_row']
        if row not in anchors or not (row in rec or stats[row]['khl_id'] in rev):
            continue
        r = anchors[row]
        a = stats[row]
        if x['hold']!='match_no_profile':
            missed[x['hold'] or 'already']+=1
            continue
        assert x['rating_id'] is None and x['identity']=='match_no_profile' and not x['eligible']
        assert x['game']==a['game'] and x['club']==a['club'] and x['period']==a['date']<stop
        assert x['khl_id']==a['khl_id'] and x['number']==a['number'] and x['position']==P[r]['position']
        assert x['label_ok'] and x['jersey_ok'] and x['position_ok'] and x['season']==a['season']
        if not x['keep'] or x['duplicate_conflict'] or x['simultaneous'] or x['overcount']:
            missed['conflict']+=1
        elif x['goal_check'] not in ('matched','no_goal'):
            missed['outcome']+=1
        elif x['empty_net'] or x['situation']=='PS':
            missed['special']+=1
        elif x['zone']=='behind':
            missed['behind']+=1
        else:
            assert x['event_id'] not in seen and x['goal'] in (0,1)
            seen.add(x['event_id'])
            dep, lat = x['x']*.06-4, x['y']*.064-16
            assert abs(math.hypot(dep,lat)-x['distance'])<1e-4
            tally[row]+=1
            assert tally[row]<=x['player_shots']==a['shots']
            points.append(dict(rating_id=r,season=x['season'],day=x['period'],age=age(r,x['period']),
                               arena=venues[a['game_id']],away=int(x['home']!=x['club']),
                               observed='KHL',club=x['club'],game=x['game'],home=x['home'],toi_sec=a['seconds'],
                               zone=x['zone'],distance=x['distance'],depth=x['map_depth'],lateral=x['map_lateral'],
                               goal=x['goal'],roster_row=row,box_shots=a['shots'],source_row=x['row'],
                               url=base+x['file']+'#L'+str(x['row']),protocol=x['khl_protocol']))
    groups = defaultdict(list)
    for x in points:
        x['all_box_shots']=int(tally[x['roster_row']]==x['box_shots'])
        groups[x['rating_id']].append(x)
    save('map',points)
    print('excluded G03',missed,'people',len(groups),'complete points',sum(x['all_box_shots'] for x in points))
    out=[]
    for r, group in sorted(groups.items()):
        for yr in sorted({x['season'] for x in group}):
            a = [x for x in group if x['season']==yr]
            for club in sorted({x['club'] for x in a}):
                g = [x for x in a if x['club']==club]
                out.append(dict(rating_id=r,season=yr,club=club,games=len({x['game'] for x in g}),
                                arenas=len({x['arena'] for x in g}),away_points=sum(x['away'] for x in g),
                                far_away=sum(x['zone']=='far' and x['away'] for x in g),
                                near_away=sum(x['zone']=='near' and x['away'] for x in g),
                                points=len(g),complete=sum(x['all_box_shots'] for x in g),
                                far=sum(x['zone']=='far' for x in g),near=sum(x['zone']=='near' for x in g),
                                far17=sum(x['distance']>=17 for x in g),
                                near3=sum(x['depth']<=3 and abs(x['lateral'])<=2 for x in g)))
        for zone,skill in [('far','long_shot'),('near','net_front')]:
            k=sum(x['zone']==zone for x in group)
            if not k:
                continue
            names=', '.join(sorted({str(x['season'])+' '+x['club'] for x in group}))
            add(r,skill,round(100*k/len(group),4),'% точек карты',len(group),'G03','derived',
                f'КХЛ {names}. Новая привязка G01 × G03. Зона {zone}: {k}/{len(group)}, '
                'видны места бросков, полнота и качество исполнения не установлены.')
    save('zones',out)


# G02 contains simultaneous counts for different situations. Only total skater time
# denominates all-situation takeaways. A PK split is usage, never the success rate.
def actions():
    duplicate = {x['source_row'] for x in rows(T2,'G02Checks')
                 if x['window']=='same_season' and x['takeaways_diff']==0}
    out, unique, holds = [],set(),Counter()
    for x in rows(T2,'G02Seasons'):
        y, kid, line = x['season'],x['khl_id'],x['source_row']
        if y<2022 or x['takeaways'] is None:
            continue
        r = x['rating_id']
        anchor = 'v2'
        if r not in P:
            if not kid or r or not x['candidate_id'] or x['candidate_id'] not in P:
                continue
            r=x['candidate_id']
            anchor='G01+RuRecovered'
        if x['position']!=P[r]['position'] or x['gp']<1 or x['toi_s_g']<=0 or abs(x['toi_delta_s'])>2:
            holds['time/role']+=1
            continue
        if not x['usable'] or x['partial']:
            z = sorted(history[r,y],key=lambda t:t['date'])
            if not kid or len(z)<x['gp'] or (not x['partial'] and len(z)!=x['gp']):
                holds['no_unique_window']+=1
                continue
            z=z[:x['gp']]
            if not (all(t['khl_id']==kid for t in z) and any(t['number']==x['jersey'] and t['club']==x['club'] for t in z)
                    and all(sum(t[k] or 0 for t in z)==x[k] for k in ['goals','shots','draws','blocks'])
                    and sum(t['wins'] or 0 for t in z)==x['drawsWon']
                    and abs(sum(t['seconds'] for t in z)-x['gp']*x['toi_s_g'])<=x['gp']):
                holds['G01_totals']+=1
                continue
            if len({t['club'] for t in z})>1:
                holds['multi_club']+=1
                continue
            anchor+='+prefix' if x['partial'] else '+full'
            day=z[-1]['date']
        else:
            day=None
        assert (r,y) not in unique
        unique.add((r,y))
        assert 2022<=y<=2025 and (y!=2025 or x['partial'])
        sec=x['gp']*x['toi_s_g']
        out.append(dict(rating_id=r,season=y,partial=x['partial'],end_proxy=day,
                        age_oct=age(r,f'{y}-10-01'),observed='KHL',last_club=x['club'],position=x['position'],
                        current=P[r]['league'],anchor=anchor,games=x['gp'],toi_sec_g=x['toi_s_g'],
                        pp_sec_g=x['pp_s_g'],pk_sec_g=x['pk_s_g'],ev_sec_g=x['ev_s_g'],
                        seconds_est=sec,takeaways=x['takeaways'],intercepts=x['intercepts'],
                        take60=round(x['takeaways']*3600/sec,5),same_old=int(line in duplicate),
                        url=x['url']))
    # A descriptive comparison only. Keep season, position, level and sample type
    # fixed. Do not mix ages, ice time or opposing special-teams minutes without limits.
    for a in out:
        peers=[]
        if a['age_oct'] and a['seconds_est']>=10800:
            peers=[b['take60'] for b in out if b['rating_id']!=a['rating_id']
                   and all(a[k]==b[k] for k in ('season','partial','position'))
                   and b['age_oct'] and abs(b['age_oct']-a['age_oct'])<=3
                   and b['seconds_est']>=10800 and abs(a['toi_sec_g']-b['toi_sec_g'])<=120
                   and abs(a['pp_sec_g']-b['pp_sec_g'])<=60 and abs(a['pk_sec_g']-b['pk_sec_g'])<=60]
        a['peers']=len(peers)
        a['peer_median']=round(median(peers),5) if len(peers)>=5 else None
    save('roles',out)
    print('G02 checks',holds)
    groups=defaultdict(list)
    for a in out:
        if not a['partial']:
            groups[a['rating_id']].append(a)
    for r,g in sorted(groups.items()):
        sec=sum(a['seconds_est'] for a in g)
        count=sum(a['takeaways'] for a in g)
        if sec<10800:
            continue
        typ='mirror' if all(a['same_old'] for a in g) else 'derived'
        add(r,'stick_check',round(count*3600/sec,4),'отборов/60 мин',sec,'G02',typ,
            f'КХЛ {", ".join(str(a["season"]) for a in sorted(g,key=lambda z:z["season"]))}. '
            f'{int(count)} отборов, знаменатель в секундах по среднему времени. '
            'Все составы. Число попыток отбора неизвестно.')
    print('matched PK peers',sum(a['peer_median'] is not None for a in out))


def specialists():
    lost={r:x for r,x in P.items() if x['lost_special']}
    assert len(lost)==31 and all(x['lost_special']=='leadership' for x in lost.values())
    badges=defaultdict(list)
    for x in rows(T2,'VHLBox'):
        r=x['rating_id']
        if r not in lost or x['seconds']<=0 or x['role']!=P[r]['position']:
            continue
        assert x['day']<stop and x['year'] in (2023,2025)
        badges[r].append(x)
    out=[]
    for r,x in lost.items():
        a=badges[r]
        assert len(a)==len({t['game'] for t in a})
        out.append(dict(rating_id=r,name=x['name'],league=x['league'],lost=x['lost_special'],
                        n=len(a),years=' '.join(map(str,sorted({t['year'] for t in a}))),
                        regular=sum(t['stage']=='REG' for t in a),
                        playoff=sum(t['stage']=='PO' for t in a),
                        captain=sum(t['captain']=='К' for t in a) if a else None,
                        assistant=sum(t['captain']=='А' for t in a) if a else None,
                        url=next((t['url'] for t in a if t['captain']),a[0]['url'] if a else None),
                        reason='Часть заявок ВХЛ. Статус не переносится на навыки.' if a else 'Нет протокола в выборке.'))
    save('badges',out)


def outside():
    for x in local('external'):
        r=x['rating_id']
        assert P[r]['position']==x['position'] and B[r]==x['birth'] and P[r]['name']==x['name']
        src=x['source']
        reg[src]=dict(source='RU3-'+src,url=x['url'],version=x['version'],access=x['access'],
                      license='Лицензия на массив не установлена',unit=x['unit'],
                      denominator=x['denom'],limitation=x['limit'])
        if x['kind']=='context':
            add(r,x['skill'],None,x['unit'],1,src,'context',x['note'])
        else:
            assert int(x['year']) in (2021,2022) and x['stage'] in ('REG','PO')
            for skill,key,den in [('shootout','sog','soa'),('faceoff','fow','fo'),('finishing','goals','shots')]:
                if not x[den] or not int(x[den]):
                    continue
                m,n=int(x[key]),int(x[den])
                assert 0<=m<=n
                add(r,skill,round(100*m/n,4),'%',n,src,'fact',
                    f'OHL {x["year"]} {x["stage"]}, {x["club"]}, {m}/{n}. {x["note"]}')


if __name__=='__main__':
    shots()
    actions()
    specialists()
    outside()
    save('new',new)
    save('registry',reg.values())
    save('input_sha',[dict(path=str(p.relative_to(ROOT)),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in sorted(files)])
