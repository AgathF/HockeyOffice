from core import *
from nhl import mp,sample
def link(t):return f'https://github.com/{t[0]}/blob/{t[1]}/{t[2]}'
def main():
    catalog={x['code']:x for x in read('Catalog')}
    used={x['code']:x for x in read('AppliedSources')}
    items={}
    def new(code,name,author,provider,url,ref='2026-12-20',lic='Свободная лицензия данных не установлена',quality='Проверены строки',kind='сводка',related='',caution='Только исследовательское применение',league=None):
        items[code]=dict(code=code,source_id='PS-'+code,dataset_id='DS-'+code,name=name,author=author,provider=provider,url=url,version=ref,license=lic,quality=quality,kind=kind,related=related,caution=caution,league=league,access='Открытый URL',availability='Локальный проверенный снимок' if code in used else 'Справка',publication='Ссылка и методика')
    for s in read('ReserveSources'):
        new(s['source'],s['name'],s['author'],s['provider'],s['url'],s['version'],s['license'],s['quality'],'архив')
    for x in read('VHLSources'):
        k=x['code']
        if k not in catalog and k not in items:
            new(k,{'V5':'Плей-офф ВХЛ','V6':'Роли в протоколах G31','V7':'Карточки молодёжных лиг','V8':'Резерв в Северной Америке','V9':'Prospect Scraper','V10':'Тесты скорости и ускорения','V11':'Полухин про Вышку','V12':'Клубные и лиговые сообщения'}[k],x['provider'],{'V7':'МХЛ / НМХЛ','V8':'AHL / ECHL'}.get(k,x['provider']),x['url'],x['version'],x['rights'],x['status'],'переиспользование' if k in ('V6','V7') else 'сводка',league=x['league'] or 'ВХЛ')
    new('N10','MoneyPuck · вратари','abrett99','MoneyPuck.com',link(mp),mp[1],'Для некоммерческого использования с указанием MoneyPuck.com. Для другого использования запросить разрешение','Сверка с протоколами NHL','зеркало','N3 N7','Полные итоги all не складывать с ситуациями')
    items['N10']['license_url']='https://www.moneypuck.com/data.htm'
    new('N11','Смены CHI – FLA','NHL','NHL','https://www.nhl.com/scores/htmlreports/20252026/TH020001.HTM',quality='Обе команды и контроль шести смен',kind='протокол',related='N12',caution='Одна игра, пауза зависит от тренера')
    items['N11']['url2']='https://www.nhl.com/scores/htmlreports/20252026/TV020001.HTM'
    new('N12','Проверка смен Маршана','Query Farm','NHL',link(sample),sample[1],'MIT для кода, права на данные NHL отдельно','Проверено шесть смен','повтор','N11','Контроль, исключён из прироста','NHL')
    items['N12']['license_url']=link(sample).split('/notebooks')[0]+'/LICENSE'
    new('N13','Темп и владение','arXiv 1902.02020','Авторы исследования','https://arxiv.org/abs/1902.02020',ref='1902.02020',quality='Методика',kind='исследование',caution='Темп команды не устанавливает скорость игрока',league='NHL')
    new('K24','Сравнение игровых действий нападающих','Интерактив плюс','Авторы исследования','https://interactive-plus.ru/e-articles/342/Action342-118656.pdf',quality='Методика',kind='исследование',caution='Различия состава и роли нельзя переносить на игрока',league='KHL / VHL')
    new('K25','Геометрия трекинга','arXiv 2205.10949','Авторы исследования','https://arxiv.org/abs/2205.10949',ref='2205.10949',quality='Методика',kind='исследование',caution='Ошибки идентификации и потеря видимости',league='Хоккей')
    for k in ['MHL-ROSTER','VHL-ROSTER','BCHL','YALE','ECHL','KHL-NEWS','HERSHEY','MHL-NEWS']:
        r=next(x for x in read('GapsFacts') if x['source_code']==k)
        new(k,k,r['url'].split('/')[2],r['observed_league'],r['url'],quality='Контроль пробела',kind='карточка / сообщение',caution='Другие показатели, повтор или отдельная реплика',league=r['observed_league'])
    catalog.update(items)
    assert set(used)<=set(catalog),set(used)-set(catalog)
    for k,r in catalog.items():
        a=used.get(k,{})
        r['applied_rows']=a.get('n',0);r['applied_skills']=a.get('skills')
        r['observed_leagues']=a.get('league');r['verified_url']=a.get('example') or r['url']
        r['status_v2']='Обработан' if a else 'Проверка' if k in items or k in ('N2','L1','L2','V3','V2','N1','K3','K5','K20') else 'История' if r.get('usage_count') else 'Каталог'
        if a:
            r.update(stage=a['stage'],units=a['units'],period=str(a['start'])+'–'+str(a['end']+1),availability='Локальная нормализация')
            if not r.get('league'):r['league']=a['league']
        for field in ('league','stage','units','period','license','version'):
            if not r.get(field):r[field]='Не определено'
    save('Registry',catalog.values())
    print('Registry',len(catalog),len({x['dataset_id'] for x in catalog.values()}),len(used))
if __name__=='__main__':main()
