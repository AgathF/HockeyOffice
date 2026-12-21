"""Choose totals from complete, identified NHL regular-season game records only."""
from audit import L, indexed, csvrows, output, reconcile, pair, Counter

def decisions():
    rows=reconcile()
    pbp=indexed(csvrows(L/'events/audit.csv'),pair)
    assert len(pbp)==len(rows)
    for r in rows:
        k=r['season'],r['rating_id'][3:]
        p=pbp[k]
        total=r['box_blocks']
        assert total==int(p['blockedShots'])
        r['event_blocks']=int(p['pbp_blocks'])
        r['checked_games']=int(p['equal_blocks'])
        r['source']+=' PBP'
        old=r['old_blocks']
        ok=(r['checked_games']==r['gp_box']+r['gp_zero'] and total==r['event_blocks'])
        memo=[]
        if old is None:
            decision='Нет исходной связи'
            memo.append('В PS-A05 числитель отделён от ID. Нет в исходной формуле.')
        elif r['gp_ice']!=r['gp_box'] or r['original_club'] not in r['clubs'].split('|'):
            decision='Проверить охват'
            memo.append('Набор матчей не подтверждён.')
        elif not ok:
            decision='Конфликт'
            memo.append('Расхождение событий и протокола. Оставить прежнее.')
        else:
            if total==old:
                decision='Сохранить'
                memo.append('Протоколы и события подтверждают прежнее значение.')
            else:
                r['confirmed']=1
                r['new_blocks']=total
                decision='Исправить' if r['model_id'] else 'Вне расчёта'
                memo.append('Совпали все матчи и события. Пропущено по реконструкции '+str(r['missed_blocks'])+'.')
            if r['residual']:
                memo.append('Ещё один блок не объяснён пропуском матча. Подтверждён и сезонной сводкой.')
        if r['gp_mp']!=r['gp_box']:
            memo.append('У MoneyPuck.com другой GP или нет строки. В расчёт не взят.')
        elif r['mp_blocks']!=total:
            memo.append('При равном GP у MoneyPuck.com иной итог. Взяты данные протоколов НХЛ.')
        if r['gp_zero']:memo.append('Строка 0:00 без смен сохранена, исключена из GP.')
        if r['trade']:memo.append('Сумма по клубам без дубля общего итога.')
        if r['sec_ice'] and abs(r['sec_ice']-r['sec_box'])>max(30,r['gp_box']):
            memo.append('Время расходится. Сохранён исходный знаменатель.')
        r.update(decision=decision,reason=' '.join(memo))
    assert sum(r['risk'] for r in rows)==909
    print(Counter((r['decision'],r['risk']) for r in rows))
    for label,group in [('risk',[r for r in rows if r['risk']]),('all',rows),('formula',[r for r in rows if r['model_id']])]:
        fix=[r for r in group if r['confirmed']]
        print(label,len(fix),len({r['rating_id'] for r in fix}),sum(r['new_blocks']-r['old_blocks'] for r in fix))
    output('corrections',rows)
    output('exceptions',(r for r in rows if r['gp_box']!=r['gp_mp'] or r['gp_zero'] or r['box_blocks']!=r['mp_blocks']
                        or r['residual'] or r['decision'] in ('Нет исходной связи','Проверить охват','Конфликт')))
if __name__=='__main__':decisions()
