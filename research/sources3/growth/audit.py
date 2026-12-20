"""Age, forecast resolution and observed timing. No fitting and no game writes."""
from pathlib import Path
import numpy as np
import pandas as pd

HERE = Path(__file__).resolve().parent
K = HERE.parents[3]
L = HERE.parent / 'local/growth'
V = K/'Research-PlayerSkills-v6/research/skills6/local/tables'
F = K/'Research-PlayerSkills-v5/research/skills5/local'
P = K/'Research-PlayerSkills-v3/research/skills3'
N = K/'Research-NHL-v3/research/nhl/local/NHL-Opening-v3/exports/csv'
def read(p):
    return pd.read_json(p, lines=True)
def write(t, name):
    t.to_csv(L/f'{name}.csv', index=False, lineterminator='\n', float_format='%.6f')

def players():
    a = read(V/'Profiles6.jsonl')
    b = read(F/'Potential51.jsonl')
    key = ['id','rating_id','league','position']
    d = a.merge(b, on=key, suffixes=('','_51'), validate='1:1')
    assert d.rating_id.nunique()==len(d)==len(a)==2428 and d.id.ne(d.rating_id).sum()==15
    assert (d.age.fillna(-1)==d.age_51.fillna(-1)).all() and (d.exact6==d.overall100/100).all()
    assert d.peak.eq(d.position.map({'F':25,'D':26,'G':27})).all() and d.level.eq(d.overall51).all()
    ident = read(P/'local/stage/PlayerIdentity.jsonl')[key+['birth','source','identityStatus']]
    d=d.merge(ident, on=key, validate='1:1')
    ru=pd.read_csv(K/'Data-G31-v2/private/verified/inputs/people.csv',usecols=['player_id','birth_source_raw'])
    birth=pd.to_datetime(ru.set_index('player_id').birth_source_raw,format='%d.%m.%Y',errors='coerce')
    nh=pd.read_csv(N/'Players.csv',sep=';',usecols=['nhl_id','birth_date','bio_source_url'])
    nh.index='nhl'+nh.nhl_id.astype(str)
    d['g31_dob']=d.id.map(birth.dt.strftime('%Y-%m-%d'))
    d['nh_dob']=d.rating_id.map(nh.birth_date)
    # Restrict the RC6 extract to immutable identity fields. No December roster attributes.
    ra=pd.read_csv(K/'Work-042-RC6-Staff/VhlAudit.csv',sep=';',usecols=['id','khlId','birth','profileUrl'])
    ra.index=ra.khlId.fillna(ra.id)
    assert ra.index.is_unique and ra.profileUrl.str.extract(r'/players/(\d+)/',expand=False).radd('vhl').eq(ra.id).all()
    d['vhl_dob']=d.id.map(pd.to_datetime(ra.birth,format='%d.%m.%Y').dt.strftime('%Y-%m-%d'))
    d['vhl_url']=d.id.map(ra.profileUrl)
    assert d.vhl_dob.notna().sum()==909
    cards=read(P/'vhl/local/cards.jsonl')
    cards.columns=range(len(cards.columns))
    days=pd.to_datetime(cards.set_index(0)[2],format='%d.%m.%Y',errors='coerce')
    days.index='vhl'+days.index.astype(str)
    d['old_card']=d.id.map(days.dt.strftime('%Y-%m-%d'))
    ext=pd.read_csv(L/'BirthChecks.csv')
    bad=ext.match.str.startswith('Карантин')
    assert bad.sum()==4 and ext.rating_id.isin(d.rating_id).all()
    good=ext[~bad].drop_duplicates('rating_id').set_index('rating_id')
    d['card_dob']=d.rating_id.map(good.observed_dob)
    d['card_url']=d.rating_id.map(good.url)
    d['card_match']=d.rating_id.map(good.match)
    d['conflict']=d.rating_id.map(ext[bad].set_index('rating_id').url)
    d['birth_checked']=d.g31_dob.fillna(d.nh_dob)
    assert len(d)==2428 and d.birth_checked.notna().all()
    assert ext.observed_dob.ne(ext.rating_id.map(d.set_index('rating_id').birth_checked)).eq(bad).all()
    for col in ['card_dob','nh_dob','vhl_dob','old_card']:
        assert (d[col].isna() | d[col].eq(d.birth_checked)).all(),col
    birth=pd.to_datetime(d.birth_checked)
    d['age_checked']=2026-birth.dt.year-((birth.dt.month>8)|((birth.dt.month==8)&(birth.dt.day>1))).astype(int)
    missing=d.age.isna()
    assert missing.sum()==1 and d[missing].age_checked.item()==36
    assert d[~missing].age.eq(d[~missing].age_checked).all() and d[~missing].birth.eq(d[~missing].birth_checked).all()
    d['evidence']=np.select([d.identityStatus.str.contains('PAIR_REVIEW',na=False),d.conflict.notna(),d.card_dob.notna(),d.old_card.notna(),d.vhl_url.notna()],
        ['Риск дубля · личность открыта','Спорная карточка в карантине','Проверена индивидуальная публикация','Архив карточки ВХЛ','Архив VhlAudit и указатель на профиль'],default='Сверка архивов без свежей первичной проверки')
    d['model']=np.select([missing,d.reason.isin(['JUNIOR_OR_GAP','NO_VERIFIED_SEASON']),d.latest.eq(2024)],
        ['нет даты','только возраст и амплуа','история до 2024/25'],default='история до 2025/26')
    flag=d.model.eq('только возраст и амплуа')
    assert flag.sum()==186 and d[flag].groupby(['age','position'])[['expected1','expected3']].nunique().max().max()==1
    assert d[flag].latest.fillna(0).lt(2024).all() and d[~flag&~missing].latest.ge(2024).all()
    d['headroom6']=(d.adjusted-d.exact6).clip(lower=0).round(3)
    d['over_51']=(d.level+d.expected3-d.adjusted).clip(lower=0).round(4)
    d['over_6']=(d.expected3-d.headroom6).clip(lower=0).round(4)
    d['level3_51']=(d.level+d.expected3).round(4)
    d['no_trend']=d.trend.isna().astype(int)
    d['thin_latest']=(d.games_51.lt(10)&d.latest.ge(2024)).astype(int)
    d['gap_6']=(d.exact6>d.base).astype(int)
    assert d.gap_6.eq(d.rating_id.map(read(V/'MigrationFlags.jsonl').set_index('rating_id').conflict6)).all()
    # A missing birthdate in v5.1 produced placeholder zeroes. Exclude from peer comparisons.
    d.loc[missing,['expected1','expected3','p20','p80','level3_51','over_6','over_51']]=np.nan
    assert d.gap_6.sum()==458
    out=['rating_id','name','league','position','id','age','age_checked','birth','birth_checked','model','expected1','expected3','p20','level3_51','p80','peak','base','adjusted','room','headroom6','over_51','over_6','level','exact6','overall','role','usage','latest','history_gp','games_51','years','thin_latest','no_trend','reason','confidence','gap_6','evidence','card_url','card_match','conflict','vhl_url','g31_dob','nh_dob','vhl_dob','old_card','source','identityStatus']
    write(d[out], 'Growth')
    print(d.groupby(['league','model']).size(), d.evidence.value_counts())
    print('age, over, flags',d.age.count(),d.over_51.gt(0).sum(),d.over_6.gt(0).sum(),d.thin_latest.sum(),d.no_trend.sum())
    print('over by >0.5',d.over_51.gt(.5).sum(),d.over_6.gt(.5).sum())
    return d

def peer_table(d):
    # Each pair appears only once per slice. Thresholds inclusive, original precision.
    d=d[d.age.notna()].reset_index(drop=True)
    a,b=np.hstack([ix[np.array(np.triu_indices(len(ix),k=1))] for ix in d.groupby('age').indices.values()])
    x,y=d.iloc[a].reset_index(drop=True),d.iloc[b].reset_index(drop=True)
    pos=x.position.eq(y.position)
    lg=x.league.eq(y.league)
    rating=x.overall.eq(y.overall)
    use=x.usage.eq(y.usage)&x.usage.ne('missing')
    prior=x.model.eq('только возраст и амплуа')&y.model.eq(x.model)
    observed=~(x.model.eq('только возраст и амплуа')|y.model.eq('только возраст и амплуа'))
    rows=[]
    def record(mask,label,group):
        indices=np.flatnonzero(mask)
        if not len(indices):return
        n=len(indices)
        nperson=len(np.unique(np.r_[a[indices],b[indices]]))
        for lim in [.5,1.]:
            ok={k:delta[k][indices]<=lim for k in delta}
            joint=ok['expected3']&ok['headroom6']
            j=indices[joint]
            nhit=len(np.unique(np.r_[a[j],b[j]]))
            rows.append(dict(group=group,condition=label,limit=lim,pairs=n,people=nperson,both_n=len(j),both_pct=round(100*len(j)/n,3),people_both_n=nhit,people_both_pct=round(100*nhit/nperson,3),**{k+'_pct':round(100*v.mean(),3) for k,v in ok.items()},all3_pct=round(100*(joint&ok['expected1']).mean(),3)))
    delta={k:(x[k]-y[k]).abs().round(4).to_numpy() for k in ('expected1','expected3','headroom6','adjusted','room')}
    for key,mask in [('все',np.ones(len(x),bool)),('внутри лиг',lg)]+[(s,lg&x.league.eq(s)) for s in ('KHL','VHL','NHL')]+[(s,lg&pos&x.position.eq(s)) for s in ('F','D','G')]:
        for label,flt in [('ровесники',True),('рейтинг',rating),('амплуа',pos),('нагрузка',use),('рейтинг + амплуа',rating&pos),('рейтинг + амплуа + нагрузка',rating&pos&use),('рейтинг + амплуа + нагрузка + роль',rating&pos&use&x.role.eq(y.role)),('амплуа + оба без модели истории',pos&prior),('амплуа + оба с моделью истории',pos&observed),('рейтинг + амплуа + нагрузка + положительный запас у обоих',rating&pos&use&x.headroom6.gt(0)&y.headroom6.gt(0))]:
            record(mask&flt,label,key)
    pairs_path=K/'Notes/HockeyOffice-v6-276-pairs.csv'
    if pairs_path.exists():
        r=pd.read_csv(pairs_path,sep=';',decimal=',')
        people=set(r['rating_id А']) | set(r['rating_id Б'])
        assert len(people)==190 and people.issubset(set(d.loc[d.card_url.notna(),'rating_id']))
        ids=d.set_index('rating_id').index
        lookup={(min(i,j),max(i,j)):k for k,(i,j) in enumerate(zip(a,b))}
        for tag,sub in [('ближе 2,5',r),('ближе 2',r[r.iloc[:,2]<2])]:
            keep=np.zeros(len(a),bool)
            for i,j in zip(ids.get_indexer(sub['rating_id А']),ids.get_indexer(sub['rating_id Б'])):
                idx=lookup.get((min(i,j),max(i,j)))
                if idx is not None:keep[idx]=True
            record(keep,'ровесники',tag)
            record(keep&rating&pos&use,'рейтинг + амплуа + нагрузка',tag)
    tab=pd.DataFrame(rows)
    write(tab,'Peers')
    print(tab[(tab.group.isin(['все','внутри лиг','ближе 2,5','ближе 2']))&tab.condition.isin(['ровесники','рейтинг + амплуа + нагрузка','амплуа + оба без модели истории'])].to_string(index=False))



def history(d):
    # A season ends before Aug 1 of the following year. Unobserved rows stay missing.
    h=pd.read_csv(K/'Research-PlayerSkills-v4/research/skills4/local/History.csv',low_memory=False)
    h=h[h.rating_id.isin(d.rating_id)&h.stage.eq('Регулярка')&h.partial.eq(0)&h.gp.gt(0)]
    assert h.season.max()==2025
    h=h.merge(d[['rating_id','age_checked','position','peak','identityStatus']],on='rating_id',validate='m:1')
    h=h[~h.identityStatus.str.contains('PAIR_REVIEW',na=False)]
    h['age_at_end']=h.age_checked-2025+h.season
    other=set(zip(h.rating_id,h.age_at_end))
    h=h[h.league.isin(['КХЛ','ВХЛ','НХЛ'])].copy()
    h['league']=h.league.map({'КХЛ':'KHL','ВХЛ':'VHL','НХЛ':'NHL'})
    group=h.groupby(['rating_id','age_at_end','league'])
    panel=group[['goals','assists','shots','saves','seconds','gp']].sum(min_count=1)
    for k in ['goals','assists','shots','saves','seconds']:
        partial=group[k].count()!=group.size()
        panel.loc[partial,k]=np.nan
        if 'stage_'+k in h:
            one=group['stage_'+k].nunique()==1
            panel.loc[partial&one,k]=group['stage_'+k].first()
    panel['refs']=group['source'].agg(lambda s:' | '.join(sorted(set(s.dropna()))))
    panel['season']=group['season'].first()
    panel['position']=group['position'].first()
    panel=panel.reset_index()
    panel['minutes']=panel.seconds/60/panel.gp
    gk=panel.position.eq('G')
    panel['rate']=np.where(gk,100*panel.saves/panel.shots,3600*panel.shots/panel.seconds)
    panel['pts60']=np.where(gk,np.nan,3600*(panel.goals+panel.assists)/panel.seconds)
    # Approximate counting noise only. The actual effective uncertainty can be larger.
    panel['se']=np.where(gk,np.sqrt(panel.rate*(100-panel.rate)/panel.shots),3600*np.sqrt(panel.shots)/panel.seconds)
    panel['denom_ok']=np.where(gk,panel.shots.ge(400),panel.gp.ge(20)&panel.seconds.ge(14400))
    panel['valid']=panel.rate.notna()&panel.minutes.between(0.01,70)&panel.rate.between(0,100)&panel.gp.le(84)
    panel['main']=~panel.duplicated(['rating_id','age_at_end'],keep=False)
    byid={(r.rating_id,r.age_at_end):r for r in panel.itertuples() if r.main}
    dual=set(zip(panel.loc[~panel.main,'rating_id'],panel.loc[~panel.main,'age_at_end']))
    rows=[]
    for player in d.itertuples():
        i,p,a,pos=player.rating_id,player.peak,player.age_checked,player.position
        for radius in (1,2):
            ages=list(range(p-radius,p+radius+1))
            window=[byid.get((i,t)) for t in ages]
            row=dict(rating_id=i,league=player.league,position=pos,model_peak=p,window=len(ages),age_checked=a,
                     observed_lg='',status='',units='SV%' if pos=='G' else 'SOG/60',peak_age_obs=None,
                     best_pts_age=None,center=None,best=None,excess=None,signal_noise=None,sustained_drop=None,spread_toi=None)
            rows.append(row)
            if 'PAIR_REVIEW' in str(player.identityStatus):row['status']='проверка ID'
            elif a<ages[-1]:row['status']='конец наблюдения до закрытия окна'
            elif any((i,t) in dual for t in ages):row['status']='несколько лиг в сезоне'
            elif any(r is None and (i,t) in other for r,t in zip(window,ages)):row['status']='есть другая лига'
            elif any(r is None for r in window):row['status']='неполная история'
            elif len({r.league for r in window})>1:row['status']='переход между лигами'
            elif any(not r.valid for r in window):row['status']='нет числителя или знаменателя'
            elif any(not r.denom_ok for r in window):row['status']='малая выборка'
            else:
                row['observed_lg']=window[0].league
                row['spread_toi']=np.ptp([r.minutes for r in window])
                if row['spread_toi']>(8 if pos=='G' else 3):
                    row['status']='изменилась нагрузка'
                    continue
                row['status']='сопоставимо'
                rates=np.array([r.rate for r in window])
                best=window[np.argmax(rates)]
                center=window[radius]
                row['center'],row['best']=center.rate,best.rate
                row['excess']=best.rate-center.rate
                if np.sum(rates==best.rate)==1:
                    row['peak_age_obs']=best.age_at_end
                if best!=center and (noise:=np.hypot(center.se,best.se))>0:
                    row['signal_noise']=row['excess']/noise
                if radius==2:
                    row['sustained_drop']=int(rates[2]>rates[3]>rates[4])
                if pos!='G' and all(np.isfinite(r.pts60) for r in window):
                    pts=np.array([r.pts60 for r in window])
                    if np.sum(pts==pts.max())==1:row['best_pts_age']=window[np.argmax(pts)].age_at_end
                for off,r in enumerate(window):
                    row['measure_'+str(off+1)]=round(r.rate,5)
    tab=pd.DataFrame(rows)
    write(tab,'Windows')
    complete=tab[tab.status=='сопоставимо']
    write(panel[panel.rating_id.isin(complete.rating_id)&panel.age_at_end.between(23,29)],'Seasons')
    print(tab.groupby(['window','status']).size())
    stats=[]
    for (n,pos,lg),w in complete.groupby(['window','position','observed_lg']):
        paired=w[w.best_pts_age.notna()&w.peak_age_obs.notna()]
        stats.append(dict(window=n,pos=pos,league=lg,n=len(w),before=(w.peak_age_obs<w.model_peak).sum(),
            at=(w.peak_age_obs==w.model_peak).sum(),after=(w.peak_age_obs>w.model_peak).sum(),ties=w.peak_age_obs.isna().sum(),
            snr_3=w.signal_noise.gt(3).sum(),pts_available=len(paired),pts_agree=paired.peak_age_obs.eq(paired.best_pts_age).sum(),
            fall2=w.sustained_drop.sum() if n==5 else None))
    stats=pd.DataFrame(stats)
    write(stats,'Peak')
    print(stats.to_string(index=False))
    print(stats.groupby('window').sum(numeric_only=True))
    print('Excluded after denominator screen',panel.loc[panel.denom_ok&~panel.valid].shape)

def iihf(d):
    raw=pd.read_csv(L/'IIHFRaw.csv')
    nh=pd.read_csv(N/'Players.csv',sep=';',usecols=['nhl_id','first_name','last_name'])
    names=(nh.first_name+' '+nh.last_name).set_axis('nhl'+nh.nhl_id.astype(str))
    assert raw.rating_id.map(names).eq(raw.name_en).all()
    z=raw.merge(d[['rating_id','name','position','birth_checked']],on='rating_id',validate='m:1')
    assert len(z)==len(raw)==22 and z.observed_dob.eq(z.birth_checked).all() and z.url.is_unique
    z['event_id']=z.url.str.split('/').str[-1].astype(int)
    z['person_iihf']=z.url.str.split('/').str[-2]
    assert z.groupby('rating_id').person_iihf.nunique().max()==z.groupby('person_iihf').rating_id.nunique().max()==1
    assert z.competition.str[:4].astype(int).between(2019,2025).all()
    z['seconds']=z.toi.map(lambda v:sum(int(n)*mult for n,mult in zip(v.split(':'),[60,1])) if pd.notna(v) else np.nan)
    z['sec_per_shift']=z.seconds/z.shifts
    z['sec_per_game']=z.seconds/z.games
    z['same_position']=z.observed_position.str[0].eq(z.position)
    z['scope']=np.select([z.event_id.eq(750),~z.same_position,z.position.eq('G'),z.shifts.isna()],
            ['Отменённый турнир · хранить отдельно','Смена амплуа · не переносить','Мало бросков','Смен и минут нет'],default='Историческая нагрузка, без переноса в НХЛ')
    assert z.games.gt(0).all() and z.shifts.dropna().gt(0).all() and z.sec_per_shift.dropna().between(10,100).all()
    assert z.loc[z.faced.notna(),'faced'].ge(z.saves.dropna()).all()
    assert z.loc[z.shots.notna(),'shots'].ge(z.goals.dropna()).all()
    assert z.loc[z.event_id.eq(750)].shape[0]==3
    write(z,'IIHF')
    valid=z[(z.event_id!=750)&z.same_position&z.shifts.notna()]
    print('IIHF',z.rating_id.nunique(),len(z),len(valid),valid.rating_id.nunique(),valid.shifts.sum(),valid.games.sum())
    bio=pd.read_csv(L/'BirthChecks.csv')
    reg=[]
    def add(key,url,ver,unit,den,lim):
        reg.append(dict(source=key,url=url,version=ver,access=('Архив G31, 13.12.2026' if 'cases-34' in lim else 'Открытый просмотр, 20.12.2026'),license='Открытая лицензия на выгрузку не установлена',unit=unit,denominator=den,limitation=lim))
    for j,r in enumerate(bio.itertuples(),1):
        add('G3-DOB-%03d'%j,r.url,'Проверка личности','дата рождения','1 карточка',r.match+' · только дата рождения')
    for j,r in enumerate(z.itertuples(),1):
        add('G3-IIHF-%03d'%j,r.url,r.competition,'секунды, смены, броски','матчи, смены и броски по турниру',r.scope)
    add('G3-IIHF-STOP','https://www.iihf.com/en/events/2022/wm20/news/37276/world_juniors_moved_to_august','2022','статус турнира','два отдельных окна','Декабрь 2021 и август 2022 не складывать')
    write(pd.DataFrame(reg),'registry')

if __name__=='__main__':
    data=players()
    peer_table(data)
    history(data)
    iihf(data)
