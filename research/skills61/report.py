"""Write the owner's private offline review from verified tables. No local paths in the HTML."""
from html import escape as esc
import subprocess
from audit import csvrows, L, ROOT, Counter

OUT=ROOT/'outputs'
OUT.mkdir(exist_ok=True)
def fmt(x,n=None):
    if n is not None:return f'{float(x):.{n}f}'.replace('.',',')
    return esc(str(x))
def jump(a,b,n=None):
    if a==b:return fmt(b,n)
    sign='pos' if float(b)>float(a) else 'neg'
    return f'{fmt(a,n)} → <strong class="{sign}">{fmt(b,n)}</strong>'
def table(headers,rows):
    return '<div class="scroll"><table><thead><tr>'+''.join('<th>'+v+'</th>' for v in headers.split('|'))+'</tr></thead><tbody>'+''.join('<tr>'+''.join('<td>'+str(c)+'</td>' for c in r)+'</tr>' for r in rows)+'</tbody></table></div>'
def card(a):
    jump0=lambda k,n=None:jump(a[k+'_base'],a[k+'_full'],n)
    tact=esc(a['tactic_full']) if a['tactic_base']==a['tactic_full'] else esc(a['tactic_base']+' → '+a['tactic_full'])
    return [f"<b>{esc(a['name'])}</b><small>{esc(a['club'])} · {a['position']} · {esc(a['rating_id'])}</small>",
            jump0('block'),jump0('positioning'),jump0('exact',2),jump0('overall'),tact,jump0('score',2),jump0('room',3),jump0('market')]
def generate(commit):
    assert len(commit)==40
    base={x['rating_id']:x for x in csvrows(L/'pathways.csv')}
    data=[x for x in base.values() if int(x['changed'])]
    assert len(data)==396
    data.sort(key=lambda x:(-int(x['overall_changed']),-abs(int(x['block_full'])-int(x['block_base'])),-float(x['exact_base']),x['name']))
    khl=list(csvrows(L/'impact/ImpactKHL.csv'))
    show=[base[rid] for rid in ('nhl8474563','nhl8478399')]+[next(x for x in data if int(x['block_full'])-int(x['block_base'])==12)]
    triple=table('Игрок|Навык блокирования|Сила до сотых|Карточка|Роль до и после|Запас роста',
         [[esc(a['name']),*((' → '.join(fmt(a[k+'_'+s],n) for s in ('base','fixed','full'))) for k,n in [('block',None),('exact',2),('overall',None)]),
           jump(a['score_base'],a['score_full'],2),jump(a['room_base'],a['room_full'],3)] for a in show])
    khltable=table('Игрок|Блоки|Сила|Рейтинг|Остаток',[[card(a)[k] for k in (0,1,3,4,7)] for a in khl])
    headers='Игрок и клуб|Блоки|Позиция¹|Сила|Рейтинг|Тактика|Роль²|Запас|Рынок³'
    view=table(headers,[card(x) for x in data])
    flags=[]
    for a in data:
        flags.append(' '.join(t for t,v in dict(rating=a['overall_changed']=='1',tactic=a['tactic_changed']=='1',
              high=a['high_base']=='1' or a['high_full']=='1',growth=a['closed']=='1' or a['opened']=='1',
              indirect=a['direct']=='0',khl=a['league']=='KHL').items() if v))
    assert Counter(' '.join(flags).split())==dict(rating=31,tactic=14,high=269,growth=38,indirect=41,khl=24)
    parts=view.split('<tr>')
    view=parts[0]+'<tr>'+parts[1]+''.join('<tr data-group="'+g+'">'+row for g,row in zip(flags,parts[2:],strict=True))
    template=(ROOT/'report.html.in').read_text('utf8')
    m=show[-1]
    leader=f"Наибольший прирост получил {esc(m['name'])} (+12). Ведущая тактика изменилась с «{esc(m['tactic_base'])}» на «{esc(m['tactic_full'])}»."
    cl,op,unchanged=(next(x for x in khl if x[k]==v) for k,v in [('overall_changed','1'),('opened','1'),('changed','0')])
    note=f"Из этой восьмёрки только {esc(cl['name'])} пересёк границу целого рейтинга. {esc(op['name'])} получил запас {fmt(op['room_full'],3)}. {esc(unchanged['name'])} после исправления числителей имел бы {unchanged['block_fixed']} при старых нормах. Пересчёт вернул балл к {unchanged['block_full']}."
    short=next(x for x in data if x['opened']=='1' and x['canpay_full']=='0')
    enough=next(x for x in data if x['opened']=='0' and x['canpay_opened']=='1')
    room=f"{esc(short['name'])} получил {fmt(short['room_full'],3)} при цене шага {fmt(short['eligible_step_full'],3)}. {esc(enough['name'])} теперь может оплатить первый шаг за счёт увеличившегося остатка."
    for k,s in [('MEGNA',leader),('KHLNOTES',note),('ROOM',room),('EXAMPLES',triple),('PLAYERS',view),('KHL',khltable),('COMMIT',commit)]:
        assert '@@'+k+'@@' in template
        template=template.replace('@@'+k+'@@',s)
    assert '@@' not in template
    file=OUT/'HockeyOffice-PlayerSkills-v61.html'
    file.write_text(template,encoding='utf8')
    print(file.name, len(data),'changes')
if __name__=='__main__':generate(subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip())
