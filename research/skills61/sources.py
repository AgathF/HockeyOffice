"""Receipts for private research. Local files are never published by this program."""
from audit import ROOT,L,V3,csvrows,jsonrows,output
from events.protocol import HASHES,REV
from urllib.parse import quote

def registry():
    records=[]
    def add(source,url,version,unit,rights,use,extracted='2026-12-21'):
        records.append(dict(source=source,url=url,version=version,extracted=extracted,unit=unit,rights=rights,use=use))
    nhl='Условия НХЛ. Проверка для владельца. Разрешение на распространение не установлено.'
    for y in (2021,2022):
        for kind,name,path,unit in [('b','BOX',f'box/{y}_box_player.csv','BLK, секунды, выходы, матч, клуб'),
                                    ('p','PBP',f'play/{y}_playbyplay.csv','blocked-shot по blockingPlayerId, один эпизод')]:
            add(f'{name}-{y}',f'https://github.com/justinjjlee/NHL-Analytics/blob/{REV}/latest/{path}',REV+' / '+HASHES[kind,y],
                unit,'MIT репозитория не подтверждает прав на статистику НХЛ.',
                'Регулярный чемпионат, все составы. Протоколы и события одной лиги, сверять без сложения.')
        ref='81d6b9503aaa62951945556da28a04b41f3adbec'
        add('ARENA-'+str(y),f'https://github.com/Eric-DuBose/fineprintsports/blob/{ref}/nhl/game/data/games_{y}{y+1}.csv',ref,
            'game_id, арена, дата, хозяева, гости',nhl,'Только сверка календаря и площадок.')
        row=next(x for x in jsonrows(V3/'tables/Registry.jsonl') if x['source']==f'PS3-MP-{y}')
        add('MP-'+str(y),row['url'],row['version'],'shotsBlockedByPlayer, all, секунды',row['license'],
            'MoneyPuck.com. Исходная проверка риска. Не источник замены или дополнительное наблюдение.','2026-12-20')
    ref='b09557f64b8e1328d59ccd010b589af0362620bc'
    add('REAL',f'https://github.com/owenmcfadden2/nhl-player-style/blob/{ref}/data/player_seasons.csv',ref+' / 83404c7e6d763950b5d688256ea06af56b86b980',
        'NHL summary + realtime. blockedShots, shotAttemptsBlocked, GP',nhl,
        '951 полевой в 2022/23. Проверка контрольной строки 2023/24 без правки.')
    add('NHL-MCN','https://www.nhl.com/stats/skaters?filter=gamesPlayed%2Cgte%2C1&gameType=2&page=0&pageSize=50&report=realtime&reportType=season&seasonFrom=20222023&seasonTo=20222023&sort=hits',
        '2022/23','BLK и GP',nhl,'Макнэбб, 198 за 82.')
    for id_,url,unit in [
        ('MCAVOY','https://www.edgehalla.com/nhl/players/charlie-mcavoy-8479325/game-log/2021-22','Макэвой, 130 за 78'),
        ('PEZZETTA','https://www.statmuse.com/nhl/player/michael-pezzetta-8427/career-stats','Пеццетта, 8 за 51'),
        ('POEHLING','https://www.statmuse.com/nhl/player/ryan-poehling-9184/career-stats','Пилинг, 28 за 57')]:
        add(id_,url,'2021/22','BLK и GP','Просмотр сводки. Без перепубликации.',unit+'. Дополнительное представление той же статистики.')
    for x in csvrows(V3/'validation/raw/checks.csv'):
        add(x['source'],x['url'],'2022/23','BLK и GP','Ранее выполненная точечная сверка.','Edgehalla, без удвоения наблюдения.','2026-12-20')
    for x in csvrows(ROOT/'origin/sources.csv'):
        source=x['source'].replace('ORIG-CSV-3-', 'PS-A05-')
        add(source,x['url'],x['version'],x['unit'],x['license'],x['limitation'],'2026-12-18' if source.startswith('PS-A05-') else x['access'])
    for rep in ('PL020336','ES020690','ES020439','ES020382'):
        add(rep,'https://www.nhl.com/scores/htmlreports/20222023/'+rep+'.HTM','2022/23','Личный блок и попытка',nhl,'Проверка полей, состава и номера действия.')
    add('PL-MARK','https://www.nhl.com/scores/htmlreports/20212022/PL020189.HTM','2021/22','Блок вратаря',nhl,'Проверка исключённого события.')
    assert len(records)==len({x['source'] for x in records})
    output('sources',records)
    print(len(records),'sources')

if __name__=='__main__':registry()
