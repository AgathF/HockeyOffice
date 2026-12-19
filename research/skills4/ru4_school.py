"""Supplemental regional youth and Belarus history. Do not mix with domestic totals."""
from ru4 import FIELDS, LOCAL, Q, read, save, sec, ru

def main():
    players=ru._players()
    rows=[]
    for r in read(LOCAL/'ru4school.csv'):
        p=players[r['id']]
        assert p['id'] not in Q and p['position']=='G' and p['birth']==r['birth']
        assert 2019<=int(r['season'])<=2025
        assert int(r['gp'])>0 and int(r['ga'])>=0
        if r['shots']:
            assert int(r['shots'])==int(r['saves'])+int(r['ga'])
        if r['minutes']:
            assert 0<sec(r['minutes'])<=3900*int(r['gp'])
        else:
            assert r['partial']=='1'
        rows.append(dict(r,stage='ALL',role='G',against=r['ga'],observedLeague=r['competition'],
                         seconds=sec(r['minutes']) if r['minutes'] else None,novel=1))
    assert len({(d['id'],d['season'],d['competition'],d['team']) for d in rows})==len(rows)
    save('RuSchool',FIELDS+['ga','against'],rows)
    print('School history rows',len(rows))
    # Cross-check 2025/26 with BelarusHockey, July 1. Keep reported rounded rates only.
    person=players['vhl42347']
    assert person['birth']=='2002-09-25' and person['position']=='G' and person['name']=='Никита Мытник'
    by=[]
    for r in read(LOCAL/'ru4belarus.csv'):
        assert 2021<=int(r['season'])<=2025 and r['stage'] in {'REG','PO'}
        assert int(r['gp'])>=int(r['shutouts']) and 0<=float(r['pct'])<=100
        assert 0<sec(r['minutes'])<=9000*int(r['gp'])
        if r['season']=='2025':
            assert r['gp']=='17' and r['ga']=='22' and round(float(r['pct']),1)==94.7
        by.append(dict(r,role='G',id=person['id'],observedLeague='Экстралига Беларуси',
                       seconds=sec(r['minutes']),against=r['ga'],novel=1,partial=0,
                       source='https://www.forchecking.ru/player.php?id=43994'))
    assert len({(d['season'],d['stage'],d['team']) for d in by})==len(by)==10
    save('RuBelarus',FIELDS+['ga','against','pct'],by)
    print('Belarus history rows',len(by))

if __name__=='__main__':main()
