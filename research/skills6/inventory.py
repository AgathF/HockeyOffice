from core import *
UNITS="""км/ч · игры|м/с² · старты|% · повороты|м/мин · смены|% · контакты|% · силовые контакты|% · входы и обводки|% · приёмы|% · попытки паса|% · дальние броски|голы−xG · попытки|/60 мин · атаки|% · вбрасывания|/60 мин · оборона|/60 мин · угрозы|% · дуэли|% · попытки с промахами|% · эпизоды решений|% · смены в защите|/60 мин · атаки|% · рискованные пасы|% · поддержки|% · эпизоды давления|/60 мин · нарушения|% · пасы|% · забросы|% · сейвы|% · сейвы|% · размеченные руки|% · низовые броски|м · размеченные позиции|% · угрозы у штанг|% · выходы|% · попытки с промахами|% · видимые броски|% · передачи поперёк|% · серии|мс · рикошеты|м/с · перемещения|% · восстановления стойки|% · броски по периодам""".split('|')
def audit():
    g=idx(read('SkillGuide'),'skill');order=kept(g); assert len(order)==len(UNITS)==41
    eligible=idx(read('People21'))
    p=idx(x for x in read('Profiles51',P) if str(x['scope'])=='1' and x['rating_id'] in eligible); pp=idx(read('Profiles51'));pe=idx(read('People21'))
    assert p.keys()==pp.keys()==pe.keys()==idx(read('Profiles21')).keys()
    assert len(p)==2428 and sum(x['id']!=r for r,x in p.items())==15
    cells={key(x):x for x in read('Cells20')}
    assert len(cells)==65960
    for (r,k),x in cells.items():assert x['before']==int(p[r][k])==int(pp[r][k])
    for x in read('Evidence',P):
        if x['rating_id'] in p and x['id']==p[x['rating_id']]['id']:
            assert x['v51']==cells[key(x)]['before']
    out=[];by=defaultdict(set);meta=defaultdict(set)
    for name in ['FactIndex20','FactIndex21']:
        for x in read(name):
            r,k=key(x)
            if (r,k) not in cells or x.get('novelty')=='check':continue
            when=str(x.get('date') or x.get('season') or x.get('period') or '')
            assert not re.fullmatch(r'2026-0[89].*|2026-1[012].*|202[789]-.*|2026/27',when),when
            by[r,k].add(x['kind']);meta[k].add(x['source_id'])
    for s,unit in zip(order,UNITS):
        old=origins(s);a=g[old[0]];cov=[]
        for lg in ['KHL','VHL','NHL']:
            for pos in ('G' if s.startswith('g_') else 'FD'):
                ids=[r for r,d in p.items() if d['league']==lg and d['position']==pos]
                sets=[set().union(*(by[r,k] for k in old)) for r in ids]
                n=len(ids);sig=sum(bool(z-{'context'}) for z in sets)
                cov.append(f'{lg} {pos} {sig}/{n}')
                out.append(dict(skill=s,label=display(s,g),league=lg,position=pos,n=n,above_context=sig,
                  direct=sum('direct' in z for z in sets),tracking=sum('tracking' in z for z in sets),
                  proxy=sum('proxy' in z for z in sets),expert=sum('expert' in z for z in sets),
                  context_only=sets.count({'context'}),none=sets.count(set()),
                  main_E=sum(cells[r,old[0]]['grade']=='E' for r in ids)))
        method={'speed':'Только E, согласие окон и площадок, шаг до 1. Нет независимой шкалы 1–99.',
          'shot_block':'Два окна по 180 мин, клуб и амплуа, проверка устойчивости. Шаг до 1.',
          'passing':'Два окна по 400 попыток и проверка устойчивости. Шаг до 1.',
          'g_puck_freeze':'Остановка и качество фиксации различаются. Сохранить v5.1.',
          'g_hands':'Среднее прежних рук 50/50. Геометрия отдельно.'}.get(s,
          'Перенос v5.1 с проверкой дублирования признаков.' if len(old)>1 else 'Сохранить v5.1. '+a['method'])
        yield dict(skill=s,label=display(s,g),measure=' '.join(g[k]['measure'] for k in old),unit=unit,method=method,
            trust='Низкое. Две подстановки E' if s=='g_hands' else a['trust'],need=' '.join(g[k]['constraint'] for k in old),
            coverage=' · '.join(cov),sources=' '.join(sorted(set.union(*(meta[k] for k in old)))) or 'Только v5.1',
            history='Сезоны по source_id в Registry6. Окна расчёта 2024/25–2025/26.',
            check='Окна по времени, наблюдаемая единица' if s in ['speed','passing','shot_block','faceoff','g_puck_freeze','g_rebound_control'] else 'Нужна отдельная разметка')
    save('CoverageInitial',out)
if __name__=='__main__':
    save('GuideInitial',audit())
    inp=[]
    parquet={x['table']:x for x in json.loads((S/'local/parquet/manifest.json').read_text('utf8'))}
    for path in [V/(n+'.jsonl') for n in ('FactIndex20','FactIndex21','Cells20','Profiles21','People21','Registry21','Gaps21','Decisions','SkillGuide','RolePanel','SpeedPanel','SeasonPanel','NHLBlocks','PriceAudit','ProfileComparison','NewPairs','RemainingE','SpeedGames','Faceoffs')]+[P/(n+'.jsonl') for n in ('Profiles51','Evidence','Changes','Potential51')]+[N/'box25.csv',HOME/'Notes/HockeyOffice-v6-Pairs.csv']:
        m=parquet.get(path.stem) if path.parent==V else None
        if m:assert sha(S/'local/parquet'/(path.stem+'.parquet'))==m['sha256']
        inp.append(dict(path=path.relative_to(HOME).as_posix(),sha256=sha(path),parquet=m['sha256'] if m else None))
    save('Inputs',inp);checkpoint('inventory')
    print(len(inp),'inputs. 41 skill definitions. 195 coverage entries.')
