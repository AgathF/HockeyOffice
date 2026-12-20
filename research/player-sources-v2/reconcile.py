"""Apply later identity decisions and keep the raw layer and official disagreements intact."""
from core import *
from g01 import quant,base
import statistics
def late_ids():
    active={x['rating_id'] for x in read('Start')}
    extra={r['khl_id']:r['rating_id'] for r in read('ValidationKHL') if r['local_id_check'] and r['rating_id'] in active}
    assert len(extra)==4
    # A fifth match outside the 20-name gap cohort, independent of the starting club.
    person,=[x for x in read('PlayerIdentity',v3) if x['id']=='sim100390']
    assert filehash(v3/'PlayerIdentity.jsonl')=='1b6eca85e614a84ef8a6c49fb5e0a86dfb13267f502fe46dea35a1c6e3e8507e'
    assert person['birth'] and person['position']=='F' and person['name'].replace('ё','е')=='Артем Набиев'
    assert person['rating_id'] in active
    extra['41187']=person['rating_id']
    return extra
def main():
    prof={r['rating_id']:r for r in read('Start')}
    extra=late_ids()
    save('IdentityReview',(dict(khl_id=k,rating_id=r,name=prof[r]['name'],decision='confirmed',url='https://mhl.khl.ru/players/'+k+'/',other='https://vhlru.ru/players/41187/' if k=='41187' else None) for k,r in sorted(extra.items())))
    hold={71948:'Зернов, расходится с итогом лиги'}
    series=defaultdict(list);notes=[]
    for i,r in enumerate(read('StatsKHL'),1):
        p=extra.get(r['khl_id'],r['rating_id'])
        if not (p and (r['identity_ok'] or r['khl_id'] in extra)):continue
        assert p in prof
        if not r['seconds']:continue
        series[p,r['season']].append(r)
    results=[]
    for (rid,season),seq in sorted(series.items()):
        skater=prof[rid]['position']!='G'
        valid=[r for r in seq if r['speed_ok'] and r['row'] not in hold]
        vals=[r['topSpeed'] for r in valid]
        peak=max(valid,key=lambda x:x['topSpeed']) if vals else {}
        att=sum(r['attempts'] or 0 for r in seq);ok=sum(r['completed'] or 0 for r in seq)
        results.append(dict(rating_id=rid,league=prof[rid]['league'],name=prof[rid]['name'],season=season,stage='REG',clubs=' | '.join(sorted(set(x['club'] for x in seq))),games=len(seq),pass_games=sum(bool(r['attempts']) for r in seq),attempts=att or None,completed=ok if att else None,pct=round(100*ok/att,2) if att else None,speed_n=len(vals),median=quant(vals,.5),p90=quant(vals,.9) if len(vals)>=10 else None,repeat_high=statistics.median(sorted(vals,reverse=True)[1:6]) if len(vals)>=6 else None,peak=peak.get('topSpeed'),peak_club=peak.get('club'),date=peak.get('date'),row=peak.get('row'),game=peak.get('game'),seconds=sum(r['seconds'] for r in seq),url=base+'player_game_stats.csv#L'+str(peak.get('row',seq[0]['row'])),identity='DOB' if seq[0]['khl_id'] in extra else 'IdentityKHL'))
    save('SeasonKHL',results)
    for r in read('ValidationKHL'):
        if r['status']!='review':continue
        notes.append(dict(rating_id=r['rating_id'],name=r['name'],period=r['period'],metric=r['metric'],ref=r['official'],test=r['observed'],unit=r['unit'],source='G01',url=r['url'],other=r['source_url'],note='Пик исключён из указателя' if r['rating_id']=='sim100070' and r['metric']=='speed_max' else 'Сохранить обе версии, проверить дату и определение'))
    for r in read('Names'):
        if r['match_conflict']:notes.append(dict(rating_id=r['rating_id'],name=r['name'],period=r['event_date'],metric='number',ref=r['checked_number'],test=r['number'],unit='№',source='G01',url=r['match_url'],other=r['source_url'],note='Время совпало, отдельно сверить ассист'))
    for x in read('MoneyPuckChecks'):
        if x['situation']=='all' and x['rating_id'] and not x['usable']:
            notes.append(dict(rating_id=x['rating_id'],name=prof[x['rating_id']]['name'],period='2025/26',metric='on_goal',ref=x['shots_box'],test=x['on_goal'],unit='shots',source='N10',url=x['url'],other=None,note='Нет полной сверки игр, клуба, времени и бросков. Исключено'))
    for x in read('VHLRechecks'):
        if x['diff']:
            rid=x['rating_id']
            notes.append(dict(rating_id=rid,name=prof.get(rid,{}).get('name',x['player']),period=x['day'],metric=x['diff'],ref=None,test=None,unit=None,source='V1',url=x['url'],other=x['previous'],note='Разница с G31. Сверить протокол'))
    save('Conflicts',notes)
    save('PreviousFacts',evidence('Facts'))
    save('PreviousConflicts',evidence('Conflicts'))
    save('PreviousSources',evidence('Sources'))
    save('PreviousSpeed',evidence('Speed425'))
    save('PreviousGoalies',evidence('Goalies56'))
    save('PreviousLinks',evidence('OtherLeagues'))
    print('KHL seasons',Counter((x['league'],x['season']) for x in results))
if __name__=='__main__':main()
