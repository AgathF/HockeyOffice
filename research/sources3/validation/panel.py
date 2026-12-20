"""Separate retrospective availability and discrepancy audit. No model evaluation."""
from blocks import *
from collections import defaultdict
def items(path):
    with path.open(encoding='utf-8-sig') as f:
        for line in f:
            yield json.loads(line)

def rows(name):
    return items(SIX/(name+'.jsonl'))

def audit():
    prof={r['rating_id']:r for r in rows('Profiles6')}
    base={(r['rating_id'],r['season']):r for r in rows('NHLSeasons') if 2021<=r['season']<=2023}
    samples=defaultdict(list)
    for x in items(HERE.parents[3]/'Research-PlayerSkills-v4/research/skills4/local/FeatureSamples.jsonl'):
        if x['metric']=='blocks60':
            samples[x['rating_id']].append(x)
    skill={r['rating_id']:r for r in rows('Skills6') if r['skill']=='shot_block'}
    obs,eligible,source,scans,summary,shifts,clubdata=[],[],[],[],[],[],[]
    for year,sha in SHAS.items():
        sid='PS3-MP-'+str(year)
        url=BASE+f'skaters_{year}.csv'
        source.append(dict(source=sid,url=url,version=REF+' / '+sha,access='Открытый архив, all, регулярка НХЛ, 20.12.2026',
            license='MoneyPuck.com • https://www.moneypuck.com/data.htm • некоммерческое исследование с атрибуцией, без перепубликации выгрузки',
            unit='личные блоки, с, попытки',denominator='все попытки соперника при игроке, включая блоки',
            limitation='Нет положения игрока и траектории. Данные основаны на тех же протоколах НХЛ. '+('Проверка вне v6' if year<2021 else 'Сверка с PS-A05')))
        if year<2021:continue
        mp,stats=data(year)
        scans.append(stats)
        cohort={k:x for (k,y),x in base.items() if y==year}
        # Test exact source order, not the filtered list of game players.
        file=HERE.parents[3]/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/raw/v1'/f'{year}-{year+1}_skater_data.csv'
        with file.open(encoding='utf-8-sig') as f:raw=list(csv.DictReader(f))
        club=defaultdict(list)
        for rid,x in cohort.items():
            b=mp.get(rid[3:])
            if not b:continue
            i=int(x['url'].rsplit('#L',1)[1])-2
            assert 'nhl'+raw[i]['PlayerID']==rid and int(float(raw[i]['Shots Blocked']))==x['blocks']
            same=x['games']==b['gp']
            ok=same and x['clubs']==b['team'] and x['position']==b['pos']
            timing=abs(x['seconds']-b['sec'])<=max(30,b['gp'])
            match=x['blocks']==b['blocks']
            trace=next((v for v in samples[rid] if v['lg']=='NHL' and v['year']==year),None)
            assert trace and 'blocks60' in skill[rid]['features51']
            used=abs(trace['value']*trace['n']/60-x['blocks'])<.0001
            assert used
            row=dict(rating_id=rid,season=year,club=b['team'],position=b['pos'],gp_ice=x['games'],gp_mp=b['gp'],
                sec_ice=x['seconds'],sec_mp=b['sec'],blocks_ice=x['blocks'],blocks_mp=b['blocks'],
                shots_against=b['attempts'],team_blocks=b['team_blocks'],blocks_per100=round(b['per100'],4),
                gp_match=int(same),club_pos_gp=int(ok),time_ok=int(timing),count_ok=int(match),used_ice=int(used),sample_seconds=round(trace['n']*60),
                mp_source=sid,mp_url=url+'#L'+str(b['line']),old_url=x['url'])
            obs.append(row)
            if ok and timing and b['minutes']>=180:
                if b['blocks']>=20:club[b['team']].append(x['blocks']/b['blocks'])
                eligible.append(dict(rating_id=rid,skill='shot_block',value=b['attempts'],unit='бросковые попытки соперника при игроке',
                    n=b['sec'],source=sid,kind='fact',reason=f'НХЛ {year}/{str(year+1)[-2:]}. Знаменатель в секундах. Присутствие при броске не означает возможность блока. '+
                       ('Личные блоки совпадают с PS-A05.' if match else 'Расхождение личных блоков с PS-A05, разбирать отдельно.')))
        for name,v in sorted(club.items()):
            clubdata.append(dict(season=year,club=name,n=len(v),median_ice_over_mp=round(float(np.median(v)),4)))
        current=[r for r in obs if r['season']==year]
        for group,mask in [('ID',lambda r:True),('GP',lambda r:r['gp_match']),('GP+club+position',lambda r:r['club_pos_gp']),
                           ('GP+club+position+TOI',lambda r:r['club_pos_gp'] and r['time_ok'])]:
            q=[r for r in current if mask(r)]
            summary.append(dict(season=year,criteria=group,ps_a05=len(cohort),joined=len(q),
                differences=sum(not r['count_ok'] for r in q),less=sum(r['blocks_ice']<r['blocks_mp'] for r in q),
                more=sum(r['blocks_ice']>r['blocks_mp'] for r in q),used_differences=sum(r['used_ice'] and not r['count_ok'] for r in q),
                total_ice=sum(r['blocks_ice'] for r in q),total_mp=sum(r['blocks_mp'] for r in q)))
        for lag in range(-5,6):
            dif=[]
            for r in current:
                if not r['club_pos_gp']:continue
                j=int(r['old_url'].rsplit('#L',1)[1])-2+lag
                if 0<=j<len(raw) and raw[j]['Shots Blocked'] not in ('','-'):
                    dif.append(abs(r['blocks_mp']-int(float(raw[j]['Shots Blocked']))))
            shifts.append(dict(season=year,lag=lag,n=len(dif),exact=dif.count(0),mae=round(float(np.mean(dif)),5)))
    write(OUT/'comparison.csv',obs)
    write(OUT/'summary.csv',summary)
    write(OUT/'offset.csv',shifts)
    write(OUT/'clubs.csv',clubdata)
    write(OUT/'mpAudit.csv',scans)
    # One row per ID in the cross-module coverage table. All seasons retained in comparison.csv.
    one={x['rating_id']:x for x in eligible}
    write(OUT/'new.csv',sorted(one.values(),key=lambda x:x['rating_id']))
    print('exposure',len(eligible),len(one),Counter((prof[i]['league'],prof[i]['position']) for i in one))
    with (RAW/'checks.csv').open(encoding='utf-8-sig') as f:manual=list(csv.DictReader(f))
    wt={r['role']:json.loads(r['new']).get('shot_block',0)/r['den'] for r in rows('Weights6')}
    scores={(r['rating_id'],r['role']):r for r in rows('Roles6')}
    cases=[]
    for check in manual:
        rid=check['rating_id'];year=int(check['season'])
        r=next(x for x in obs if x['rating_id']==rid and x['season']==year)
        assert r['used_ice'] and r['time_ok'] and r['club_pos_gp'] and not r['count_ok']
        assert r['blocks_mp']==int(check['blocks']) and r['gp_mp']==int(check['games']) and rid[3:] in check['url']
        source.append(dict(source=check['source'],url=check['url'],version='2022/23 · строка карьеры, 20.12.2026',access='Открытая карточка',
            license='Лицензия на распространение не установлена',unit='личные блоки',denominator='игры регулярки',
            limitation='Контроль другим отображением статистики лиги, не новое наблюдение события'))
        q=prof[rid];s=skill[rid];old=s['v6']
        signal=next(v for v in samples[rid] if v['lg']=='NHL' and v['year']==year)
        z=round(min(2.7,max(-2.7,(r['blocks_mp']*3600/r['sec_ice']-signal['mu'])/signal['sd'])),5)
        den=145+sum(v['eff'] for v in samples[rid])
        assert abs(signal['n']*60-r['sec_ice'])<.01 and q['position']=='D'
        assert abs(85.4+12.8*sum(a['z']*a['eff'] for a in samples[rid])/den-s['raw51'])<1e-8
        step=12.8*(z-signal['z'])*signal['eff']/den
        assert s['features51']=='blocks60' and s['raw6']<99 and s['raw6']>1
        new=min(99,max(1,math.floor(s['raw6']+step+.5)))
        rr=scores[rid,q['role']]
        overall=scores[rid,q['position']]['v6']
        strength=round(overall+(new-old)*wt[q['position']],2)
        assert abs(s['weight']-wt[q['position']])<1e-8
        cases.append(dict(rating_id=rid,name=q['name'],club=q['club'],skill='shot_block',season=year,games=r['gp_mp'],
            old_blocks=r['blocks_ice'],observed_blocks=r['blocks_mp'],before=old,variant=new,raw_delta=round(step,4),
            role=rr['label'],role_before=rr['v6'],role_after=round(rr['v6']+(new-old)*wt[q['role']],4),
            overall_before=q['exact6'],overall_after=strength,card_before=q['overall'],card_after=math.floor(strength+.5),
            confidence='Среднее по факту, низкое по баллу',basis=r['mp_source']+' + '+check['source'],
            reason='Два отображения сезона совпадают по ID, GP и BLK. Изолированная замена числителя 2022/23, прежние нормы, роли и поправка v6 фиксированы. До общей сверки не применять.'))
    write(OUT/'review.csv',cases)
    source.append(dict(source='PS3-MP-2024',url=BASE+'skaters_2024.csv',version=REF+' / ea9c39991f59326971b4a7138c315132312d0067',access='Открытый архив, 20.12.2026',
        license='MoneyPuck.com • https://www.moneypuck.com/data.htm • некоммерческое исследование с атрибуцией',
        unit='матчи',denominator='максимум 70 игр',limitation='Неполная регулярка 2024/25, отклонено до сопоставления'))
    write(OUT/'registry.csv',source)
    print(cases)
if __name__=='__main__':audit()
