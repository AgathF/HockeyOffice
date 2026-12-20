"""Filter and trace evidence without writing player ratings."""
from base import *
import re
def parse(x):
    if x=='':return None
    if re.fullmatch(r'-?(0|[1-9]\d*)(\.\d+)?',x) and ('.' in x or len(x)<18):
        f=float(x)
        return int(f) if f.is_integer() else f
    if x in ('True','False'):return int(x=='True')
    return x
def tab(f):return [{k:parse(v) for k,v in x.items()} for x in csvin(L/(f+'.csv'))]
def registry():
    records=[];seen={}
    def add(x,mod):
        url=(x['url'] or '').strip().rstrip('/').replace('://www.', '://')
        x['module']=mod
        x['previous_url_id']=seen.get(url) if url else None
        if url:seen.setdefault(url,x['source'])
        records.append(x)
    for x in rows('Registry6'):
        add(dict(source=x['source_id'],url=x.get('url'),version=x.get('version'),access=x.get('status') or x.get('rights'),
         license=x.get('license'),unit=x.get('units'),denominator=x.get('fields'),limitation=x.get('note'),provider=x.get('provider')),'v6')
    assert len(records)==253
    facts=[]
    for mod in ['nhl','ru','goalies','growth','validation','youth']:
        for x in csvin(L/mod/'registry.csv'):
            assert all(x.get(k) for k in ('source','url','access','license','version','unit','denominator','limitation')),x
            add(x,mod)
        if (L/mod/'new.csv').exists():
            for x in tab(mod+'/new'):facts.append(dict(**x,module=mod))
    for x in csvin(L/'extra.csv'):
        add(dict(**take(x,'source url version'),access='Открытый просмотр 20.12.2026',license='Перепубликация не разрешена явно',unit='наблюдение',denominator='нет полного ряда',limitation=x['reason']),'notes')
        facts.append(dict(**take(x,'rating_id skill source reason'),kind='context',value=None,n=None,unit='наблюдение',module='notes'))
    sources=idx(records,'source')
    for x in facts:
        assert x['source'] in sources and x['kind'] in ('fact','derived','mirror','context')
        x['url']=sources[x['source']]['url']
        if x['kind'] in ('fact','derived'):
            assert isinstance(x['n'],(float,int)) and x['n']>0 and isinstance(x['value'],(int,float)) and x['unit'],x
            if x['unit'].startswith(('победы','голы /','в створ','точные пасы','сейвы')):assert 0<=x['value']<=x['n'],x
            if x['unit'].startswith('%'):assert 0<=x['value']<=100,x
        assert '2026/27' not in x['reason']
    save('Registry',records)
    print('Registry',len(records),'distinct URLs',len(seen),'observations',len(facts),Counter(x['kind'] for x in facts))
    return facts
def audit(s,p):
    nh=compact('NHLContext');ru=compact('RuPlayers')
    results=[];mapped=Counter()
    for x in rows('NewPairs'):
        k={'g_glove':'g_hands','g_blocker':'g_hands'}.get(x['skill'],x['skill'])
        i=x['rating_id']
        assert (i,k) in s and not s[i,k]['no_external6']
        mapped[i,k]+=1
    print('NewPairs',sum(mapped.values()),len(mapped),'retained, changed',sum(bool(s[k]['delta']) for k in mapped))
    for (i,k),x in s.items():
        a=x['prior_test'] or 0
        if not (a or mapped[i,k] or x['delta']):continue
        sign=(nh.get(i,{}).get('shot_block_sign') if k=='shot_block' and x['league']=='NHL' else ru.get(i,{}).get(k+'_sign')) or 0
        if a>0 and x['reduced']==99 and not x['delta']:
            why='Предел 99 после допуска' if sign else 'Предел 99 до проверки НХЛ'
        elif x['delta']:why='Изменён целый навык'
        elif sign:why='Округление'
        elif k=='g_puck_freeze' and a:why='Стиль остановок не определяет качество'
        elif a:
            why='Не допущено по объёму или устойчивости'
            if x['league']=='NHL' and k=='shot_block':
                why='Мало минут в одном из трёх окон' if min(nh.get(i,{}).get(z+'_seconds') or 0 for z in ('home','away','prior'))<10800 else 'Знак не повторился во всех окнах'
        else:why='Связь без направленной поправки'
        results.append(dict(**take(x,'rating_id name league position skill label grade prior_test reduced v6 delta note'),links21=mapped[i,k],stage=why,
            accepted=sign,card_change=int(p[i]['display_reduced']!=p[i]['overall'])))
    assert sum(bool(x['delta']) for x in results)==325 and sum(bool(x['accepted']) for x in results)==338
    assert len({x['rating_id'] for x in results if x['delta']})==298
    assert sum(x['display_reduced']!=x['overall'] for x in p.values())==12
    save('Funnel',results)
    print('Stages',Counter(x['stage'] for x in results),Counter(x['stage'] for x in results if x['prior_test']))
    print('Filters',Counter(x['module'] for x in rows('Deferred',U)))
    save('Holds',[dict(module=k,reason=r,rows=n) for (k,r),n in Counter((z['module'],z['reason']) for z in rows('Deferred',U)).most_common()])
    save('FunnelTotals',[dict(league=k,skill=j,stage=z,rows=n) for (k,j,z),n in Counter((x['league'],x['skill'],x['stage']) for x in results).most_common()])
def run():
    s=idx(rows('Skills6'),key);p=compact('Profiles6');guide=idx(rows('Guide6'),'skill')
    assert len(guide)==41
    assert set(map(key,rows('Missing6')))=={k for k,x in s.items() if x['no_external6']}
    assert sum(x['conflict6'] for x in rows('MigrationFlags'))==458
    gaps={k for k,x in s.items() if x['no_external6'] and x['gap']}
    assert Counter(p[i]['league'] for i,k in gaps)=={'VHL':7728,'KHL':3206,'NHL':1513}
    audit(s,p)
    facts=registry();hits=defaultdict(list);other=defaultdict(list)
    for x in facts:
        i,k=key(x);assert (i,k) in s,(i,k)
        x.update(**take(p[i],'league position name club'),was_gap=int((i,k) in gaps),previous_link=1-s[i,k]['no_external6'])
        (hits if x['kind'] in ('fact','derived') else other)[i,k].append(x)
    save('Evidence',facts)
    totals=defaultdict(Counter);brief=[];byplayer=defaultdict(Counter)
    labels={x['skill']:x['label'] for x in s.values()}
    for (i,k),x in s.items():
        lg,pos=x['league'],x['position'];new=hits.get((i,k),[]);old=1-x['no_external6']
        gap=(i,k) in gaps;ctx=other.get((i,k),[]);gain=bool(new) and not old
        # A link means evidence about an action, never a calibration of its skill score.
        d=dict(cells=1,linked_before=old,linked_after=int(old or bool(new)),observed=int(bool(new)),added=int(gain),E_before=int(gap),E_after=int(gap and not gain),
          E_fact=int(gap and any(t['kind']=='fact' for t in new)),E_derived=int(gap and gain and not any(t['kind']=='fact' for t in new)),
          context_only=int(gap and not gain and any(t['kind']=='context' for t in ctx)))
        for g in ((lg,pos,k),(lg,pos,'*'),(lg,'*','*'),('*','*','*')):totals[g].update(d)
        byplayer[i].update(d)
        if gap:
            z=max(new or ctx,key=lambda t:t.get('n') or 0,default={})
            brief.append(dict(**take(x,'rating_id name league position skill label v6'),club=p[i]['club'],games=p[i]['games'],
             known=z.get('reason') or 'Отдельной привязки нет. Исходная подстановка E.',unit=z.get('unit'),value=z.get('value'),n=z.get('n'),source=z.get('source'),kind=z.get('kind'),
             need=guide[k]['measure'],check=guide[k]['need'],expected=guide[k]['sources'],extra_links=len(new),remaining=int(not gain)))
    cov=[dict(league=lg,position=pos,skill=k,label=labels.get(k,'Все'),**dict(q)) for (lg,pos,k),q in sorted(totals.items())]
    for x in rows('Coverage6'):
        a=totals[x['league'],x['position'],x['skill']]
        assert a['linked_before']==x['after'] and a['cells']==x['n']
    save('Coverage',cov);save('GapMap',brief)
    save('PlayerCoverage',(dict(**take(p[i],'rating_id name league position club'),**dict(z)) for i,z in byplayer.items()))
    for x in cov:
        if x['position']=='*':print(x)
    print('Players',len({i for i,k in hits if (i,k) in gaps}),Counter(k for i,k in hits if (i,k) in gaps))
    for mod in ('goalies','nhl','ru','growth','validation'):
        for f in sorted((L/mod).glob('*.csv')):
            if f.stem in ('new','registry','input_sha','inputs','IIHFRaw') or f.stem.startswith('feed'):continue
            table=tab(mod+'/'+f.stem)
            for x in table:
                if x.get('rating_id') and mod not in ('validation',):assert x['rating_id'] in p,(mod,f.stem,x['rating_id'])
                for field in ('date','gameDate','day'):
                    if x.get(field) and re.fullmatch(r'20\d\d-\d\d-\d\d',str(x[field])):assert str(x[field])<CUTOFF[:10],(f,x)
                if isinstance(x.get('season'),int):assert x['season']<=2025
            if table:save(mod.capitalize()+f.stem[:1].upper()+f.stem[1:],table)
if __name__=='__main__':run()
