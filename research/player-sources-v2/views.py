"""Build the small analyst views and keep match logs out of the workbook."""
from core import *
from g01 import base,quant
import statistics
def main():
    a={r['rating_id']:r for r in read('Players')}
    k={r['rating_id']:r for r in read('SummaryKHL')}
    starts={r['rating_id']:r for r in read('Start')}
    seasons={(r['rating_id'],r['season']):r for r in read('SeasonKHL')}
    gain={(r['league'],r['skill']):r for r in read('SkillCoverage')}
    bits=[]
    for r in read('CatalogSkills'):
        val=dict(r)
        for l in ['KHL','VHL','NHL']:
            z=gain[l,r['skill']]
            for c in ['A','E','usable','new_E','direct']:val[l+c]=z[c]
        val['applied']=' '.join(x['code'] for x in read('AppliedSources') if r['skill'] in x['skills'].split('|'))
        bits.append(val)
    save('Skills48',bits)
    proofs=[]
    notes={
        ('sim100210','topSpeed'):'Максимум матча. Медиана 68 значений за сезон равна 30,78 км/ч.',
        ('abrosimov','pp_s_g'):'Среднее время в большинстве за 64 матча. Не оценивает качество паса.',
        ('nhl8484984','topSpeed'):'Сейчас в базе MTL. Это матч СКА, а не наблюдение НХЛ.',
        ('nhl8479419','top_speed_kmh'):'Регулярка DEL, 38 игр. Частота измерений неизвестна.',
        ('vhl23250','shifts'):'За 21:08 на льду. Частота смен не измеряет скорость.',
        ('vhl19405','saves'):'Из 42 бросков в створ. Углы и помехи вратарю неизвестны.',
        ('nhl8478048','rebounds'):'MoneyPuck.com, 51 игра и 1 425 бросков в створ. Зависит от обороны.',
        ('nhl8477495','between_shifts_median'):'Медиана пауз внутри периодов. Использование зависит от тренера.',
        ('nhl8485467','faceoffs_won'):'Из 385 попыток, NCAA. Стадии не разделены.',
        ('ivanov','successfulPasses'):'Передачи за один матч. Неизвестны давление и решение о выходе.'}
    found=set()
    corrected=[]
    for r in read('FactIndex'):
        pair=r['rating_id'],r['metric']
        if pair==('sim100070','topSpeed'):corrected.append(r['value'])
        if pair==('vhl23157','successfulPasses'):
            z=k.setdefault(pair[0],dict(first_row=int(r['source_row']),attempts=0,completed=0,pass_games=0))
            z['attempts']+=r['denominator']
            z['completed']+=r['value']
            z['pass_games']+=1
            z['pct']=round(100*z['completed']/z['attempts'],2)
        if pair not in notes or pair in found:continue
        rid=pair[0]
        if pair[1]=='topSpeed' and int(r['source_row'])!=k[rid]['peak_row']:continue
        if rid=='abrosimov' and r['source_row']!='1008':continue
        if rid=='nhl8479419' and r['stage']!='REG':continue
        if rid in ['vhl19405','vhl23250'] and r['game']!='901939':continue
        if rid=='ivanov' and not (r['denominator']>=8 and r['period']>='2025-09-01'):continue
        proofs.append(dict(**r,name=a[rid]['name'],note=notes[pair]));found.add(pair)
    assert found==set(notes),set(notes)-found
    proofs.sort(key=lambda x:(x['current_league']!='KHL',x['current_league']=='NHL',x['name']))
    save('Examples',proofs)
    assert len(corrected)==114
    k['sim100070'].update(valid=len(corrected),median=quant(corrected,.5),p90=quant(corrected,.9),repeat_high=statistics.median(sorted(corrected,reverse=True)[1:6]))
    skaters=[];gks=[]
    for rid,x in starts.items():
        z=k.get(rid,{});players=a[rid]
        if x['position']=='G':
            gks.append(dict(name=x['name'],league=x['league'],club=x['club'] or None,rating_id=rid,stick=x['g_stick'],behind=x['g_behind_net'],prior=x['stick_pass_windows'],group=z.get('group'),games=z.get('pass_games'),completed=z.get('completed'),attempts=z.get('attempts'),pct=z.get('pct'),added=players['added'],check=players['check'],url=base+'player_game_stats.csv#L'+str(z['first_row']) if z.get('first_row') else None))
        elif x['league']=='KHL' or z:
            approved=max([s for y in (2024,2025) if (s:=seasons.get((rid,y))) and s['peak']],key=lambda s:s['peak'],default={})
            skaters.append(dict(name=x['name'],league=x['league'],rating_id=rid,grade=x['speed'],prior=x['latest_peak'],prior_period=x['peak_period'],games=z.get('positive'),valid=z.get('valid'),median=z.get('median'),p90=z.get('p90'),repeated=z.get('repeat_high'),peak=z.get('raw_max'),eligible=approved.get('peak'),club=approved.get('peak_club'),date=approved.get('date'),url=approved.get('url'),previous=x['peak_url'],note='Проверить спорный пик' if rid=='sim100070' else ('Малая выборка' if 0<(z.get('valid') or 0)<30 else '')))
    save('SpeedView',skaters);save('GoalieView',gks)
    missing=[r for r in a.values() if not r['usable']]
    save('NoSignal',missing)
    names=list(read('Names'))+list(read('KeeperNames'))
    for x in names:
        x['name']=a[x['rating_id']]['name']
        if not x.get('dob_url'):x['dob_url']=x.get('url')
    allrows=[list(read('LeagueCoverage')),list(a.values()),bits,list(read('SkillCoverage')),proofs,skaters,gks,list(read('GapsCheck')),missing,names,list(read('Conflicts')),sorted(read('Registry'),key=lambda x:-x['applied_rows']),list(read('CatalogUsage')),[{}]]
    (local/'views.json').write_text(enc(allrows),encoding='utf8')
if __name__=='__main__':main()
