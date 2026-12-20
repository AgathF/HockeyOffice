"""NHL cohort: audit evidence only. No ratings are written."""
from pathlib import Path
import hashlib, json, unicodedata
import pandas as pd
import numpy as np

HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
N = ROOT/'Research-NHL-v3/research/nhl/local'
V = ROOT/'Research-PlayerSkills-v6/research/skills6/local/tables'
OUT = HERE/'local/nhl'
raw = N/'NHL-Opening-v3/raw/v2/skills'
def check(path,sha):
    assert hashlib.sha256(path.read_bytes()).hexdigest()==sha, path

def save(rows,name):
    pd.DataFrame(rows).to_csv(OUT/(name+'.csv'),encoding='utf-8',index=False,lineterminator='\n')

def table(name):
    return pd.read_json(V/(name+'.jsonl'),lines=True)

def norm(n):
    return ''.join(t for t in unicodedata.normalize('NFKD',n.lower()) if t.isalpha())

for file,digest in [
    ('feedECHL','bd4529c9e126b18d6fa83dc62eb611b6c0ee7d7ab7cdbd022b640369a70b719b'),
    ('feedCases','0f38b5312cb914d055db62ff573346deed2f77f10ef0fe13c4b65f1e1dd38b8b'),
    ('feedCollege','d4bdfdbb6f8094bd55b58c01166d563dbbe8d8fa2dbe1400559c8e16765b1ce3'),
    ('feedAHL','64206575e2cdd9ed8e8bc872c8fab42799fccf1beea519b7647e71be7d0840fc'),
    ('feedNotes','179254bb1c63fc688c9034e6a8d3a4e666df6df7fbd8e6673f4c97e01c35e8ce')]:
    check(OUT/(file+'.csv'),digest)
check(raw/'pbp25.csv','ebdfa0ea9f2f01bfca93ed113fb6ab480610ca2fbbcb672deb4c07242655c206')
check(raw/'box25.csv','af23fcd0a5557443fc12b2a4b564e01d0785f83be2c4dac4cda5704db4d52564')
pairs=pd.read_csv(ROOT/'Notes/HockeyOffice-v6-276-pairs.csv',sep=';',decimal=',')
pairs=pairs.loc[(pairs.iloc[:,0]=='NHL')&(pairs.iloc[:,1]!='G')]
def cohort(p):
    return set(p['rating_id А'])|set(p['rating_id Б'])
strict=cohort(pairs[pairs.iloc[:,2]<2])
extended=cohort(pairs)
risk=table('Risk6').set_index('rating_id')
ids=extended|set(risk.index)
assert len(strict)==28 and len(extended)==88 and len(risk)==75 and len(ids)==90
p=table('Profiles6').set_index('rating_id').loc[sorted(ids)]
roster={'nhl'+str(x[0]):x for x in json.load(open(N/'stage3/OpeningRosterAugust.json',encoding='utf8'))}
external=table('ProspectExternal')
assert len(external)==226
notes=pd.read_csv(OUT/'feedNotes.csv')
assert set(notes.rating_id)<=ids and notes.season.max()<2026
sources=[]
links=[]
def src(url,version,unit,den,limit):
    key='N3-'+str(len(sources)+1).zfill(3)
    sources.append(dict(source=key,url=url,version=version,access='Открытая страница / архив, сверка 20.12.2026',license='Права на выгрузку не подтверждены. Локально',unit=unit,denominator=den,limitation=limit))
    return key

def link(r,skill,value,unit,n,source,kind,reason):
    assert r in ids and n>0 and 0<=value and (value<=n or unit=='блоки / игры')
    links.append(dict(rating_id=r,skill=skill,value=int(value),unit=unit,n=int(n),source=source,kind=kind,reason=reason))

def match(name,born,pos):
    found=[i for i in ids if norm(name)==norm(roster[i][6]) and str(born)==roster[i][9][:4] and p.loc[i,'position']==('D' if pos=='D' else 'F')]
    assert len(found)==1,(name,born,pos)
    return found[0]

def season(y):
    assert 2021<=y<=2025
    return str(y)+'/'+str(y+1)[-2:]

# Team tables already include conference games. Do not combine with the conference feed.
college=pd.read_csv(OUT/'feedCollege.csv')
assert not college.duplicated(['name','season']).any()
for j,x in college.iterrows():
    r=match(x['name'],x.born,x.pos)
    assert 'collegehockeyinc.com/players/career/' in x.card and x.gp>0
    assert min(x.w,x.l)>=0 and (pd.isna(x.shots) or x.shots>=x.g>=0)
    mode='срез' if x.gp< x.career_gp else 'общий срез поставщика'
    if pd.isna(x.career_gp) or x.gp>x.career_gp: mode='командная таблица полнее карточки'
    version='NCAA '+season(x.season)+' '+x.club+' · '+mode
    key=src(x.url,version,'FOW, FOL, BLK, SOG','Все вбрасывания сводки, игры, броски в створ','Только Overall. Разные даты обновления. Проверка личности в карточке '+x.card)
    college.loc[j,['rating_id','source','scope']]=[r,key,mode]
    old=external.query('rating_id==@r and league=="NCAA" and season==@x.season')
    if x.w+x.l:
        link(r,'faceoff',x.w,'победы / вбрасывания',x.w+x.l,key,'fact',version+' · '+str(int(x.gp))+' игр. Участие в NCAA, без переноса в НХЛ.')
    if pd.notna(x.blk):
        # BLK may exceed GP, so no binomial interpretation.
        college.loc[j,'blocks_type']='mirror' if len(old) and old.blocks.notna().any() else 'fact'
        link(r,'shot_block',x.blk,'блоки / игры',x.gp,key,college.loc[j,'blocks_type'],version+' · частота, без числа доступных бросков.')
    if pd.notna(x.shots) and x.shots and (old.empty or old.shots.isna().all()):
        link(r,'finishing',x.g,'голы / броски в створ',x.shots,key,'fact',version+' · контекст завершения. Качество моментов неизвестно.')
assert college.groupby('card').rating_id.nunique().max()==1
save(college,'College')
notes['source']=[src(x.url,str(x.season)+' · '+x.topic,'контекст','см. описание',x.detail) for x in notes.itertuples()]
save(notes,'Notes')

# AHL Tracker supplies A1/A2. Verify season totals against pre-existing league records.
cache = ROOT/'Research-PlayerSources-v21/research/player-sources-v21/local/intl'
cards = [json.loads(row) for f in ('cards','extra') for row in open(cache/(f+'.jsonl'),encoding='utf8')]
card_lookup = {(int(a),year,club):(name,dob,pos,gp) for a,name,dob,pos,year,club,gp,*_ in cards}
ahl=pd.read_csv(OUT/'feedAHL.csv')
assert not ahl.duplicated(['id','season','club']).any()
for j,x in ahl.iterrows():
    current=ahl.loc[(ahl.id==x.id)&(ahl.season==2025),'pos'].iloc[0]
    r=match(x['name'],x.dob[:4],current)
    note='дата рождения, имя, амплуа и ID АХЛ'
    if (x.pos=='D')!=(current=='D'): note+=' Переход F/D, исключён из сравнения.'
    if roster[r][9]!=x.dob:
        evidence=notes[notes.rating_id==r]
        assert sum(evidence.topic=='draft')==2 and all('136' in s for s in evidence.loc[evidence.topic=='draft','detail'])
        assert any(str(x.id) in s for s in evidence.detail)
        note='Конфликт ДР. Подтверждено через выбор №136, клуб, сезон, GP и очки. ДР АХЛ исключена.'
    assert x.url.endswith('/'+str(x.id)) and x.g<=x.shots and x.gp>0 and min(x.g,x.a1,x.a2)>=0
    old=external.query('rating_id==@r and league=="AHL" and season==@x.season')
    if x.season==2025 and old.empty:
        if not any(str(x.id) in s for s in notes[notes.rating_id==r].detail):
            selected=[v for (aid,y,club),v in card_lookup.items() if aid==x.id and y==2025]
            if selected:
                assert any(v[1]==x.dob and v[3]==x.gp for v in selected)
            else:
                assert x.dob==roster[r][9]
                note+=' Только вторичная сводка. Нет карточки в архиве АХЛ.'
    same=old[(old.gp==x.gp)&(old.g.isna()|(old.g==x.g))&(old.a.isna()|(old.a==x.a1+x.a2))&(old.shots.isna()|(old.shots==x.shots))]
    use=old.empty or not same.empty
    if not use: note+=' Сводки расходятся, исключено.'
    version='AHL Tracker '+season(x.season)+' '+x.club
    key=src(x.url,version,'броски в створ, голы, A1, A2','матчи, броски в створ','Вторичная сводка. Поставщик полной разметки на About не указан. '+note)
    ahl.loc[j,['rating_id','source','status','identity']]=[r,key,'ok' if use else 'reject',note]
    if use and x.shots:
        repeat=not same.empty and same.shots.notna().any()
        link(r,'finishing',x.g,'голы / броски в створ',x.shots,key,'mirror' if repeat else 'fact',version+' · '+str(int(x.gp))+' игр. Качество попыток не установлено.')
    if use and x.a1+x.a2:
        link(r,'passing',x.a1,'первичные / все голевые передачи',x.a1+x.a2,key,'context',version+' · структура очков. Нет всех попыток передач.')
assert ahl.groupby('id').rating_id.nunique().max()==1
save(ahl,'AHL')

# Reuse two local event archives. No API requests or forecast input.
box=pd.read_csv(raw/'box25.csv',usecols='gameid seasonIdx gameDate playerId toi shifts teamloc abbrev sog hits giveaways takeaways'.split())
box['rating_id']='nhl'+box.playerId.astype(int).astype(str)
box=box[(box.seasonIdx==2)&box.rating_id.isin(ids)].copy()
assert box.gameDate.between('2025-08-01','2026-07-30').all()
assert not box.duplicated(['gameid','rating_id']).any()
box['seconds']=box.toi.map(lambda t:sum(int(v)*m for v,m in zip(t.split(':'),(60,1))))
played=box.groupby('rating_id').agg(gp=('gameid','size'),seconds=('seconds','sum'),shifts=('shifts','sum'),hits=('hits','sum'),sog=('sog','sum'),takeaways=('takeaways','sum'),giveaways=('giveaways','sum'))
assert (played.gp.reindex(p.index,fill_value=0)==p.games).all()
pbp=pd.read_csv(raw/'pbp25.csv',usecols='gameid seasonIdx gameDate eventId periodDescriptor.periodType typeDescKey details.eventOwnerTeam details.xCoord details.yCoord details.zoneCode homeTeamDefendingSide details.shootingPlayerId details.scoringPlayerId details.goalieInNetId details.shotType'.split())
pbp=pbp[(pbp.seasonIdx==2)&(pbp['periodDescriptor.periodType']!='SO')&pbp.typeDescKey.isin(['goal','shot-on-goal','missed-shot'])].copy()
pbp.columns=pbp.columns.str.replace('details.','',regex=False)
pbp['rating_id']='nhl'+pbp.scoringPlayerId.fillna(pbp.shootingPlayerId).fillna(0).astype(int).astype(str)
pbp=pbp[pbp.rating_id.isin(ids)].merge(box[['gameid','rating_id','abbrev','teamloc']],on=['rating_id','gameid'],validate='m:1',how='left')
assert (pbp.eventOwnerTeam==pbp.abbrev).all() and not pbp.duplicated(['gameid','eventId']).any()
assert pbp.gameDate.between('2025-08-01','2026-07-30').all()
pbp['eligible']=(pbp.zoneCode=='O')&pbp.goalieInNetId.notna()&pbp.homeTeamDefendingSide.isin(['left','right'])&pbp.xCoord.notna()&pbp.yCoord.notna()
goal_x=np.where((pbp.homeTeamDefendingSide=='left')==(pbp.teamloc=='home'),89,-89)
pbp['ft']=np.hypot(pbp.xCoord-goal_x,pbp.yCoord).where(pbp.eligible)
pbp['on_target']=pbp.typeDescKey!='missed-shot'
pbp['url']='https://api-web.nhle.com/v1/gamecenter/'+pbp.gameid.astype(str)+'/play-by-play'
key=src('https://github.com/justinjjlee/NHL-Analytics','PS-N7 284cd9b7beace4c5a2a9ad4c6231d06f4bac2fad','футы, попадания в створ','неблокированные броски зоны атаки с вратарём','Дистанция от точки броска до центра ворот. Нет скорости полёта или траектории катания.')
save(pbp[['rating_id','gameid','gameDate','eventId','abbrev','typeDescKey','shotType','zoneCode','xCoord','yCoord','ft','eligible','on_target','url']],'Locations')
for r,d in pbp[pbp.eligible].groupby('rating_id'):
    for skill,z,band in [('long_shot',d[d.ft>=40],'≥40 ft'),('net_front',d[d.ft<=15],'≤15 ft')]:
        if not z.empty:
            link(r,skill,z.on_target.sum(),'в створ / неблокированные попытки',len(z),key,'derived','НХЛ 2025/26 · '+band+' · только зона атаки с вратарём, без оценки качества позиции.')
# Compare observation windows, not league multipliers. Same-season AHL-NHL dual appearances.
seasonal=external[(external.league=='AHL')&(external.season==2025)].groupby('rating_id').agg(ahl_gp=('gp','sum'),ahl_goals=('g',lambda z:z.sum(min_count=len(z))),ahl_shots=('shots',lambda z:z.sum(min_count=len(z))),teams=('club',lambda z:' / '.join(z)))
for r,z in ahl[(ahl.season==2025)&(ahl.status=='ok')].groupby('rating_id'):
    if r not in seasonal.index or (pd.isna(seasonal.loc[r,'ahl_shots']) and seasonal.loc[r,'ahl_gp']==z.gp.sum()):
        seasonal.loc[r]=[z.gp.sum(),z.g.sum(),z.shots.sum(),' / '.join(z.club)]
for (aid,y,club),(name,dob,pos,gp) in card_lookup.items():
    if y!=2025: continue
    for r in extended-set(risk.index)-set(seasonal.index):
        if norm(name)==norm(roster[r][6]) and dob==roster[r][9] and p.loc[r,'position']==('D' if pos=='D' else 'F'):
            seasonal.loc[r]=[gp,np.nan,np.nan,club]
            src('https://theahl.com/stats/player/'+str(aid),'PS-N8 · АХЛ 2025/26','игры','регулярный чемпионат','Старые сведения. Нет числа бросков в этой выгрузке.')
panel=p[['name','club','position','age','role','usage','games','overall','edits','unconfirmed_E']].join(played).join(seasonal).join(risk[['other25','pp_sec_gp','pk_sec_gp','peak_kmh','seasons_before','seasons_after']])
panel['strict']=panel.index.isin(strict)
panel['extended']=panel.index.isin(extended)
panel['risk6']=panel.index.isin(risk.index)
panel['obs25']=panel.other25.notna()|panel.ahl_gp.notna()|panel.index.isin(college.loc[college.season==2025,'rating_id'])
panel['ahl_sog_gp']=panel.ahl_shots/panel.ahl_gp
panel['nhl_sog_gp']=panel.sog/panel.gp
panel['nhl_toi_gp']=panel.seconds/panel.gp/60
panel['old_links']=table('ProspectLinks').groupby('rating_id').size().reindex(panel.index,fill_value=0)
panel['new_facts']=pd.DataFrame(links).query('kind=="fact"').groupby('rating_id').size().reindex(panel.index,fill_value=0)
panel['old_AHL_GP']=risk.old_ahl_gp25
panel['partial_old']=risk.old_ahl_partial
panel['regime']=pd.cut(panel.nhl_toi_gp,[0,10,15,99],labels=['≤10','10–15','>15']).astype('string')
assert panel.loc[panel.strict,'obs25'].all()
save(panel.reset_index(),'Cohort')
cross=panel[(panel.ahl_gp>=20)&panel.ahl_shots.notna()&(panel.gp>=1)]
comp=[]
for (pos,role,load),d in cross.groupby(['position','role','regime']):
    comp.append(dict(position=pos,role=role,nhl_min_gp=load,players=len(d),ahl_gp=int(d.ahl_gp.sum()),nhl_gp=int(d.gp.sum()),median_ahl_sog_gp=d.ahl_sog_gp.median(),median_nhl_sog_gp=d.nhl_sog_gp.median(),both_10=int((d.gp>=10).sum()),limit='Нет минут АХЛ. Роль карточки, не роль АХЛ. Не переносить на шкалу НХЛ.'))
save(comp,'Overlap')
links=pd.DataFrame(links)
echl=pd.read_csv(OUT/'feedECHL.csv')
assert not echl.date.duplicated().any() and echl.date.between('2025-08-01','2026-07-30').all()
assert echl.rating_id.nunique()==1
ek=echl.rating_id.iloc[0]
original=external[(external.rating_id==ek)&(external.league=='ECHL')&(external.season==2025)].iloc[0]
assert echl.url.unique().tolist()==[original.url]
assert (len(echl),echl.goals.sum(),echl.assists.sum(),echl.shots.sum(),echl.ppg.sum())==(original.gp,original.g,original.a,original.shots,original.ppg)
echl['venue']=np.where(echl.game.str.endswith('@ IA'),'home','away')
echl['source']=src(original.url,'PS-V6-N23 · ECHL 2025/26','броски, голы, штрафные минуты, PP, PK','матчи, броски в створ','Новая детализация старой сезонной сводки. SOG — голы по буллитам, SH — броски. SOA нет.')
save(echl.groupby(['rating_id','venue','source']).agg(gp=('game','size'),g=('goals','sum'),a=('assists','sum'),shots=('shots','sum'),ppg=('ppg','sum'),pim=('pim','sum')).reset_index(),'ECHL')
for url,version,unit,limit in [
    ('https://github.com/bigdatacup/Big-Data-Cup-2025','2024-10-13','координаты и смены','Команды A/B. Номера не связываются с NHL ID.'),
    ('https://liiga.fi/fi/peli/2026/469','2026-03-14','км','Динамическая страница. Нельзя удостоверить индивидуальную дистанцию.'),
    ('https://www.ahltracker.com/about','AHL Tracker, 2026','описание','Метод расчёта Game Score упомянут, происхождение всех записей не документировано.'),
    ('https://www.hartfordwolfpack.com/assets/doc/CLT-MEDIA-GUIDE-1-28-HFD-bdefb6b950.pdf#page=11','SHL 2024/25, справочник Charlotte','игры','История SHL, без индивидуальных минут по составам.'),
    ('https://www.khl.ru/news/2023/06/01/514450.html','КХЛ 2022/23','км/ч','Лидеры сезона не подтверждают замеры всей группы.')]:
    src(url,version,unit,'не подтверждён для переноса',limit)
assert panel.loc[panel.extended & (panel.games<10),'obs25'].all()
assert len(links[links.kind=='fact'])==166 and not panel.loc[panel.strict,'edits'].sum()
cases=pd.read_csv(OUT/'feedCases.csv')
holds={frozenset(x) for x in pairs[pairs.iloc[:,2]<2][['rating_id А','rating_id Б']].values}
for j,x in cases.iterrows():
    assert frozenset([x.left,x.right]) in holds
    for side in ['left','right']:
        cases.loc[j,[side+'_name',side+'_club']]=panel.loc[x[side],['name','club']].values
save(cases,'Cases')
assert set(links.source)<=set(x['source'] for x in sources)
assert not links.duplicated(['source','skill','rating_id']).any()
save(links,'new')
save(sources,'registry')
print('Players',len(ids),'strict',len(strict),'old screen',len(strict&set(risk.index)),'extended',len(extended),'NCAA',len(college),college.rating_id.nunique(),'AHL',len(ahl),ahl.rating_id.nunique())
print('External 25/26',panel.groupby(['strict','extended','risk6']).obs25.agg(['size','sum']))
print(links.groupby(['kind','skill']).agg(rows=('source','size'),n=('n','sum'),players=('rating_id','nunique')))
print('Corroboration',panel.loc[panel.strict,['old_links','edits','new_facts']].sum())
print('Overlap',len(cross),len(cross[cross.gp>=10]),'locations',len(pbp),pbp.eligible.sum())
print('URLs',len(set(x['url'] for x in sources)))
