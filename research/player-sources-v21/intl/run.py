"""Private, offline reconstruction of the international supplement for PlayerSources 2.1."""
from collections import Counter, defaultdict
from datetime import date
import hashlib
import json
from pathlib import Path
import re
import unicodedata

BASE = Path(__file__).resolve().parents[1]
ROOT = BASE.parents[2]
LOCAL = BASE / "local/intl"
V2 = ROOT / "Research-PlayerSources-v2/research/player-sources-v2/local/tables"
V3 = ROOT / "Research-PlayerSkills-v3/research/skills3/local/stage"
NHL = ROOT / "Research-NHL-v3/research/nhl/local/stage3/PlayerAvailability.json"
DIGEST = {
    'net':'115e5d3d81ba225d9122b4cb3aec8b6e078c7f1800d71337422f5757ce71b46a',
    'extra':'3177cb59f708bd0b47d7585532fca23076bcb6e04e431e645a8f8d16c895ee41',
    'cards': '9aa47d8c87191cede057fbcaa4d9addbcffb0d66949b1658219afed72cdd40b1',
    'games': 'db1a728e46a99541bdf1ec6d6ecaac2e1c1485061f2ed0dcd768fd3d8f24dacf',
    'europe': '0e1cfcde5ccd5bbfdb5f1dca6eb191bd8caa9d5611567bb0c38f13b90df299cd',
}
AHL = 'https://theahl.com/stats/'
DEL = 'https://www.penny-del.org/statistik/saison-'
PAGES = {
    'PS-N8': ('АХЛ · индивидуальные буллиты', AHL+'player/9127', 'AHL', '2022–25', 'голы, попытки, %',
              'SOG, SOA, SO%, GP', 'shootout', 'Клуб и сезон отдельно. Один поставщик с V8 и I01. Выборка карточек неполная.'),
    'PS-V21-I01': ('АХЛ · протоколы серий', AHL+'game-center/1028135', 'AHL', '2022–25', 'попытки, без гола',
                   'Goal?, Skater, SOL/W, OT', 'g_shootout', 'Пропуск, промах и сейв по отдельности не определены. Для полевых используем только N8.'),
    'PS-D5': ('DEL · передачи', DEL+'2025-26/hauptrunde/playerstats/paesse', 'DEL', '2024–25', 'передачи, попытки',
              'Passes, Pass%', 'passing', 'Нет давления, направления отдельных передач и принимающего.'),
    'PS-D10': ('DEL · оборона', DEL+'2025-26/hauptrunde/playerstats/verteidigung', 'DEL', '2024–25', 'блоки, события',
               'BKS, PCW, PCW%', 'shot_block puck_battle', 'PCW оставлен контекстом до подтверждения кодировки борьбы. Нет общего числа возможностей блока.'),
    'PS-D7': ('DEL · сила броска', DEL+'2025-26/hauptrunde/playerstats/schuesse', 'DEL', '2024–25', 'км/ч',
              'Top Shot, Shots', 'long_shot', 'Скорость шайбы, дистанция не установлена. Для дальнего броска признак косвенный.'),
    'PS-V21-I02': ('Jukurit · оценка катания', 'https://jukurit.fi/fi-fi/article/uutiset/tim-lovell-jatkaa-jukureissa/5266/', 'Liiga', '2024', 'мнение',
                   'катание на рёбрах', 'agility', 'Клуб на испытательном отрезке. Перепечатку Liiga не прибавляем.'),
    'PS-W04': ('Tout sur le Hockey · гид 2025', 'https://toutsurlehockey.com/wp-content/uploads/2025/06/tshl-espoirs-le-guide-2025.pdf#page=28',
               'MHL', '2024', 'мнение', 'перемещения, отскок, клюшка', 'g_lateral g_rebound_control g_stick',
               'Один эксперт, 18 просмотров. Запись W04 ранее была в каталоге, аналитика TSLH связана.'),
    'PS-V21-I03': ('Frölunda HC · отчёт матча', 'https://www.frolundahockey.com/article/mqkaski-24601/view',
                   'SHL', '2024', 'эпизод', 'вход, передача, партнёры', 'passing', 'Только траектория создания одного гола, без доли успешных передач.'),
    'PS-V21-I04': ('Český hokej · сборная', 'https://ceskyhokej.cz/novinky/6490-a-tym-pro-kazdeho-je-sen-si-zahrat-za-narodni-tym-zaril-david-spacek-kodytka-dva-goly-potesily',
                   'INT', '2023', 'эпизод', 'открывание', 'off_puck', 'Проиндексированный отчёт. Отдельный успешный эпизод товарищеской игры.'),
    'PS-L3': ('IIHF · групповой этап ЧМ', 'https://www.iihf.com/pdf/905/ihm9050cze_83_8_0#page=1',
              'IIHF', '2024', 'смены', 'Shifts, TOI, GP', 'endurance', 'Нагрузка только по семи играм, отдельно от плей-офф.'),
}


def rows(table, folder=V2):
    path = folder / (table + '.jsonl')
    if table in DIGEST:
        assert hashlib.sha256(path.read_bytes()).hexdigest() == DIGEST[table], table
    with path.open(encoding='utf-8-sig') as file:
        yield from map(json.loads, file)


def save(table, seq):
    path = LOCAL / (table + '.jsonl')
    with path.with_suffix('.tmp').open('w', encoding='utf-8', newline='\n') as f:
        for record in seq:
            print(json.dumps(record, ensure_ascii=False, allow_nan=False, separators=(',', ':')), file=f)
    path.with_suffix('.tmp').replace(path)


def key(name):
    return re.sub('[^a-z]', '', unicodedata.normalize('NFKD', name.lower().replace("ø", "o")))


players = {i['rating_id']: i for i in rows('Players')}
people = {i['rating_id']: i for i in rows('PlayerIdentity', V3) if i['rating_id'] in players
          and i['id'] == players[i['rating_id']]['id']}
assert len(people) == len(players) == 2428
covered = {(i['rating_id'], i['skill'], int(i['period'][:4]), i['club']) for i in rows('VHLFacts')
           if i['league'] == 'AHL' and i['skill'] in ('shootout', 'g_shootout')}
aliases = defaultdict(set)
links = {str(i['nhl_id']): t for t, i in people.items() if i['nhl_id']}
for i in json.loads(NHL.read_text(encoding="utf-8-sig")):
    p = links.get(str(i[0]))
    if p and i[9] == people[p]['birth']:
        aliases[key(i[6])].add(p)
# Explicit transliterations. The AHL DOB and role are still checked separately.
for name, p in [('Maxim Pavlenko','vhl35181'),('Vyacheslav Peksa','vhl35416'),('Vadim Zherenko','vhl31508'),
                ('Amir Miftakhov','sim100415'),('Ben King','sim100319'),('Matvey Petrov','vhl34916'),
                ('Matthew Villalta','nhl8480191'),('Danny Zhilkin','nhl8483526'),('Georgii Romanov','nhl8484312'),
                ('Maxence Guenette','nhl8481679'),('Daniil Chayka','vhl34643')]:
    aliases[key(name)].add(p)

facts, review = [], []
clubs = defaultdict(set)
totals = defaultdict(lambda: [0, 0])
matched = {}
cards = list(rows('cards', LOCAL)) + list(rows('extra', LOCAL))
games = list(rows('games', LOCAL))
assert len({(i[0], i[4], i[5]) for i in cards}) == len(cards)
assert len({i['id'] for i in games}) == len(games)
for aid, name, dob, pos, y, club, gp, goals, n, pct in cards:
    assert 2022 <= y <= 2025 and 0 < gp <= 72
    role = pos if pos in ('G', 'D') else 'F'
    if role == 'G':
        assert goals is n is pct is None
    else:
        assert 0 <= goals <= n and abs((100 * goals/n if n else 0)-pct) <= 0.050001
    candidates = aliases[key(name)]
    if not candidates:
        continue
    ids = [p for p in candidates if people[p]['birth'] == dob and people[p]['position'] == role]
    if len(ids) != 1:
        review.append(dict(name=name, season=y, club=club, reason='birth, position or namesake',
                           candidates='|'.join(sorted(candidates)), url=AHL+'player/'+aid))
        continue
    p, url = ids[0], AHL+'player/'+aid
    assert matched.setdefault(aid, p) == p
    clubs[key(name), y, club].add((p, url))
    if not n or (p, 'shootout', y, club) in covered:
        continue
    totals[p, y][0] += goals
    totals[p, y][1] += n
    facts.append(dict(rating_id=p, skill='shootout', source_id='PS-N8', observed_league='AHL',
                      club=club, season=y, stage='REG', date=None, game=None, metric='shootout_goals',
                      value=goals, unit='goals', denominator=n, kind='direct', url=url,
                      source_row=f'{name} · {y} REG · {club} · SOG/SOA',
                      identity='AHL ID + name + DOB + role + season/team', confidence='high', novelty='new',
                      event_id=f'AHL/{aid}/{y}/{club}/shootout', games=gp,
                      note='Только попытки после овертайма. Доверие к счёту, без автоматического изменения навыка.'))

# Dated roster alternative when the player card is unavailable.
eu = list(rows('europe', LOCAL))
for p, birth, role in eu[-2:]:
    assert people[p]['birth'] == birth and people[p]['position'] == role
clubs[key('Vadim Zherenko'), 2024, 'Springfield Thunderbirds'].add(('vhl31508', AHL+'roster/411/86'))
seen_events = set()
for g in games:
    d = date.fromisoformat(g['date'])
    y = d.year - (d.month < 7)
    assert 2022 <= y <= 2025 and (d.month >= 10 or d.month <= 4) and len(g['t']) == 2
    assert g['t'][0]['club'] != g['t'][1]['club']
    assert abs(len(g['t'][0]['so']) - len(g['t'][1]['so'])) <= 1
    url = AHL+'game-center/'+g['id']
    for i, t in enumerate(g['t']):
        opp = g['t'][1-i]
        assert t['won'] == int(t['scored'] > opp['scored']) and t['scored'] != opp['scored']
        assert t['scored'] == sum(x[2] for x in t['so'])
        assert all(x[2] in (0, 1) and x[1] for x in t['so'])
        ids = clubs[key(t['g']), y, t['club']]
        if len(ids) != 1 or not t['ot']:
            if aliases[key(t['g'])]:
                review.append(dict(name=t['g'], season=y, club=t['club'], reason='goalie confirmation or affiliation',
                                   candidates='|'.join(sorted(aliases[key(t['g'])])), url=url))
            continue
        p, check = next(iter(ids))
        assert people[p]['position'] == 'G' and (p, 'g_shootout', y, t['club']) not in covered
        for slot, (jersey, shooter, goal) in enumerate(opp['so'], 1):
            ev = f"AHL/{g['id']}/SO/{1-i}/{slot}"
            assert ev not in seen_events
            seen_events.add(ev)
            facts.append(dict(rating_id=p, skill='g_shootout', source_id='PS-V21-I01', observed_league='AHL',
                              club=t['club'], season=y, stage='REG', date=g['date'], game=g['id'],
                              metric='shootout_no_goal', value=1-goal, unit='no_goal', denominator=1,
                              kind='direct', url=url, source_row=f"{opp['club']} · SO {slot} · #{jersey} {shooter}",
                              identity='name + DOB + goalie + team/season + W/SOL + OT or attempt log',
                              confidence='high', novelty='new', event_id=ev, check_url=check, opponent=opp['club'],
                              note='1 означает отсутствие гола, включая промах. Та же попытка может войти в итог полевого.'))
gaps = {(i['rating_id'],i['season'],i['stage']):i for i in rows('GapsFacts') if i['skill']=='speed'}
assert people['nhl8483766']['position']=='D'
assert gaps['sim100196',2024,'REG']['club'] == 'Jukurit'
for row in eu[:-2]:
    if row[0] in ('nhl8479419','sim100285'):
        p,y,stage,passed,attempts,pct,won,contests,pctw,blocked,shots,peak = row
        assert abs(100*passed/attempts-pct)<.00501 and abs(100*won/contests-pctw)<.00501
        assert 0 < peak < 200 and 0 <= blocked and 0 < shots
        gap=gaps[p,y,stage]
        for src,skill,metric,value,unit,den,kind,path,field in [
            ('PS-D5','passing','successful_passes',passed,'passes',attempts,'direct','paesse','Passes'),
            ('PS-D10','shot_block','blocks',blocked,'blocks',None,'direct','verteidigung','BKS'),
            ('PS-D10','puck_battle','pcw',won,'PCW',contests,'context','verteidigung','PCW'),
            ('PS-D7','long_shot','top_shot_kmh',peak,'km/h',None,'proxy','schuesse','Top Shot')]:
            facts.append(dict(rating_id=p,skill=skill,source_id=src,observed_league='DEL',club=gap['club'],
                              season=y,stage=stage,date=None,game=None,metric=metric,value=value,unit=unit,
                              denominator=den,kind=kind,url=gap['url'].rsplit('/',1)[0]+'/'+path,
                              source_row=gap['locator'].split(' ·')[0]+' · '+field,identity='GapsFacts '+gap['fact_id'],
                              confidence='medium' if kind=='direct' else 'low',novelty='new',
                              event_id=f'DEL/{y}/{stage}/{p}/{field}',games=gap['gp'],
                              note=PAGES[src][-1]+(f' Бросков по таблице {shots}, число замеров неизвестно.' if src=='PS-D7' else '')))
    else:
        p,y,stage,league,club,src,skill,kind,day,game,value,loc,note = row
        facts.append(dict(rating_id=p,skill=skill,source_id=src,observed_league=league,club=club,season=y,
                          stage=stage,date=day,game=game,metric={'context':'shifts','proxy':'reported_play','expert':'scouting'}[kind],
                          value=value,unit='shifts' if src=='PS-L3' else 'text',denominator=7 if src=='PS-L3' else None,
                          kind=kind,url=PAGES[src][1],source_row=loc,identity={'PS-W04':'name + DOB + role + club',
                          'PS-V21-I02':'GapsFacts + team + NCAA history','PS-V21-I03':'name + team + season + Rochester'}.get(src,'name + role + national team'),
                          confidence='low' if kind!='context' else 'medium',novelty='new',event_id=f'{src}/{p}/{y}/{loc}',note=note))

# Season totals are cumulative. Only output the non-overlapping remainder.
network = {
    'HER':'Hershey Bears','TEX':'Texas Stars','PRO':'Providence Bruins','ABB':'Abbotsford Canucks',
    'HFD':'Hartford Wolf Pack','COL':'Colorado Eagles','CHI':'Chicago Wolves','MB':'Manitoba Moose',
    'IA':'Iowa Wild','WBS':'Wilkes-Barre/Scranton Penguins','MIL':'Milwaukee Admirals','GR':'Grand Rapids Griffins',
    'ROC':'Rochester Americans','ONT':'Ontario Reign','BAK':'Bakersfield Condors','CV':'Coachella Valley Firebirds',
    'BEL':'Belleville Senators','TOR':'Toronto Marlies','TUC':'Tucson Roadrunners','CLE':'Cleveland Monsters',
    'CLT':'Charlotte Checkers','LAV':'Laval Rocket','SYR':'Syracuse Crunch','RFD':'Rockford IceHogs',
    'SPR':'Springfield Thunderbirds','HSK':'Henderson Silver Knights',
    'BRI':'Bridgeport Islanders','UTC':'Utica Comets','CGY':'Calgary Wranglers'
}
roster = {(a,y,t):(name,gp) for a,name,b,pos,y,t,gp,*_ in cards if pos=='G' and a in matched}
netchecked = used = 0
for row in rows('net', LOCAL):
    if len(row) == 8:
        y,stage,gp,ga,xga,diff,screen,lateral=row
        p='sim100350'
        assert abs(xga-ga-diff)<1e-6
        ref=next(x for x in rows('GapsFacts') if (x['rating_id'],x['season'],x['stage']) == (p,y,stage))
        assert gp==ref['gp']
        for field,sk,val in [('Screened','g_shot_read',screen),('Lateral','g_lateral',lateral)]:
            facts.append(dict(rating_id=p,skill=sk,source_id='PS-D3',observed_league='DEL',club=ref['club'],
                  season=y,stage=stage,date=None,game=None,metric='xg_diff_'+field.lower(),value=val,unit='goals',
                  denominator=None,kind='proxy',url=ref['url'].rsplit('/',1)[0]+'/xg',
                  source_row='Haukeland, Henrik · xG Diff '+field,identity='GapsFacts '+ref['fact_id'],
                  confidence='low',novelty='new',event_id=f'DEL/{y}/{stage}/{p}/xG',games=gp,
                  note=f'{gp} игр. Вся стадия xGA {xga}, пропущено {ga}. Подгруппы могут пересекаться, число попыток неизвестно.'))
        continue
    y,url,aid,name,abbr,gp,attempts,conceded,rate=row
    club=network[abbr]
    assert 0<=conceded<=attempts and abs(1-conceded/attempts-rate)<.000501
    if (aid,y,club) not in roster:
        if aliases[key(name)]:
            review.append(dict(name=name, season=y, club=club, reason='season total without verified AHL player card',
                               candidates='|'.join(sorted(aliases[key(name)])), url=url))
        continue
    who,gp_card = roster[aid,y,club]
    p=matched[aid]
    assert gp==gp_card and (key(name)==key(who) or (aid,name,who)==('9102','Matthew Murray','Matt Murray'))
    netchecked+=1
    subset=[i for i in facts if i['source_id']=='PS-V21-I01' and (i['rating_id'],i['season'],i['club'])==(p,y,club)]
    n=attempts-len(subset)
    nong=attempts-conceded-sum(i['value'] for i in subset)
    assert 0<=nong<=n, (p,club,attempts,nong,n)
    used+=len(subset)
    if n:
        facts.append(dict(rating_id=p,skill='g_shootout',source_id='PS-V21-I05',observed_league='AHL',
                  club=club,season=y,stage='REG',date=None,game=None,metric='shootout_no_goal_remainder',
                  value=nong,unit='no_goal',denominator=n,kind='direct',url=url,
                  source_row=f'{name} · {abbr} · SOA/SOGA · {aid}',identity='AHL ID + DOB + name + goalie + team/year + GP',
                  confidence='medium',novelty='new',event_id=f'AHL/{aid}/{y}/{club}/remainder',games=gp,
                  note=f'Из {attempts} попыток и {conceded} голов вычтено {len(subset)} попыток по I01. Первая страница квалифицированных вратарей.'))
print('goalie rows confirmed, attempts removed, additional attempts',netchecked,used,sum(i['denominator'] for i in facts if i['source_id']=='PS-V21-I05'))

PAGES['PS-V21-I05']=('АХЛ · сводки вратарей',AHL+'goalie-stats/all-teams/90','AHL','2022–25','попытки, голы',
                  'SOA, SOGA, SO%, GP','g_shootout','Остаток сезонной сводки после исключения I01. Смещение первой страницы рейтинга.')
PAGES['PS-D3']=('DEL · xG вратаря',DEL+'2025-26/hauptrunde/goaliestats/xg','DEL','2022–25','голы',
                  'xG Diff Screened, xG Diff Lateral','g_shot_read g_lateral','Знак сверен с xGA минус GA. Неизвестны частоты подгрупп.')

sources=[]
for src,(name,url,league,years,unit,fields,skills,note) in PAGES.items():
    sources.append(dict(source_id=src,name=name,url=url,provider={'AHL':'American Hockey League','DEL':'PENNY DEL',
                  'INT':'Český hokej','SHL':'Frölunda HC','Liiga':'Jukurit','MHL':'Tout sur le Hockey','IIHF':'IIHF'}[league],
                  version=years+' · снимок 2026-12-20',license='All rights reserved' if league=='AHL' else 'Открытая лицензия не установлена',
                  rights='Только внутреннее исследование. Массовое распространение и коммерческое применение не подтверждены.',
                  league=league,seasons=years,units=unit,fields=fields,
                  identity='Имя, дата рождения, амплуа и клуб' if league in ('AHL','MHL') else 'Имя, сезон, команда и роль',
                  skills=skills,status='добавлен',note=note))

# Compare a fixed pooled prior and a smoothed player mean on observed attempts.
train = defaultdict(lambda: [0,0])
for (p,y),(g,n) in totals.items():
    if y < 2025:
        train[p][0]+=g
        train[p][1]+=n
assert train
mean = sum(g for g,n in train.values()) / sum(n for g,n in train.values())
test = []
for (p,y),(g,n) in totals.items():
    if y==2025 and p in train:
        a,b=train[p]
        pred = (a+10*mean)/(b+10)
        def loss(prob):
            return g*(1-prob)**2 + (n-g)*prob**2
        test.append((p,n,g,loss(mean),loss(pred)))
assert len({(i['event_id'],i['skill']) for i in facts}) == len(facts)
assert len(facts)==661 and len({(i['rating_id'],i['skill']) for i in facts if i['kind']!='context' and i['skill'] in players[i['rating_id']]['missing_keys'].split('|')})==190
assert len(test)==75 and sum(i[1] for i in test)==214
print('players, facts, E, new players')
for league in ['KHL','VHL','NHL','ALL']:
    group=[i for i in facts if league=='ALL' or players[i['rating_id']]['league']==league]
    ids={i['rating_id'] for i in group if i['kind']!='context'}
    print(league,len(ids),len(group),len({(i['rating_id'],i['skill']) for i in group if i['skill'] in players[i['rating_id']]['missing_keys'].split('|') and i['kind']!='context'}),len([p for p in ids if not players[p]['usable']]))
print('cards, IDs, accepted, review', len(cards),len(set(i[0] for i in cards)),len(matched),len(review))
print('series',len(games),len({t['club']for g in games for t in g['t']}))
print('goalies',len({i['rating_id'] for i in facts if i['skill']=='g_shootout'}),len({(i['rating_id'],i['game']) for i in facts if i['source_id']=='PS-V21-I01'}))
print('sources',Counter(i['source_id'] for i in facts))
print('shootout attempts',sum(i['denominator'] for i in facts if i['skill']=='shootout'))
print('validation',mean,len(test),sum(t[1] for t in test),sum(t[2] for t in test),*[sum(t[j] for t in test)/sum(t[1] for t in test) for j in [3,4]])
# Leave-one-player-out uncertainty for paired loss differences on held-out attempts.
from statistics import mean as average
den = sum(i[1] for i in test)
delta = sum(i[4]-i[3] for i in test)
jack = [(delta-i[4]+i[3])/(den-i[1]) for i in test]
mid = average(jack)
se = ((len(test)-1)/len(test)*sum((x-mid)**2 for x in jack))**.5
print('delta + 95% jackknife interval',delta/den,delta/den-1.96*se,delta/den+1.96*se)
save('sources',sources)
save('facts',facts)
save('review',review)
