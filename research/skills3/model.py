"""HockeyOffice G3.4. One observable per family and season, no player-ID effects."""
from pathlib import Path
import math, re, statistics, json
from collections import defaultdict
from datetime import date

HERE=Path(__file__).resolve().parent
PROJECT=HERE.parents[1]
KHL=PROJECT.parent
KEYS=(PROJECT/"SkillKeys31.cs").read_text(encoding="utf-8-sig")
SKILLS={k:(int(i),name,g) for i,k,name,g in re.findall(r'new Skill31\((\d+), "([^"]+)", "([^"]+)", "([^"]+)"',KEYS)}
ROLES={k:(name,dict((s,int(w)) for s,w in re.findall(r'(\w+)=(\d+)',spec))) for k,name,spec in re.findall(r'new Role31\("(\w+)", "([^"]+)", "([^"]+)"',KEYS)}
assert len(SKILLS)==58 and all(sum(d.values())==100 for n,d in ROLES.values())
def clamp(v,a,b):return max(a,min(b,v))
def age(p,y=2026):
    birth=str(p.get('birth') or '')
    if len(birth)==10 and birth[4]=='-':
        d=date.fromisoformat(birth)
        return y-d.year-int((d.month,d.day)>(8,1))
    if birth[:4].isdigit():return y-int(birth[:4])
def div(x,y,scale=1):
    if x is not None and y and y>0:return x*scale/y
def delta(x,y):
    if x is not None and y is not None:return x-y
def js(o):return json.dumps(o,ensure_ascii=False,separators=(',',':'),sort_keys=True,allow_nan=False)
def league(r,p):return r.get('observedLeague') or p['league']
# input, centre, scale, half-reliability exposure, evidence quality. "fixed" ignores selected leader distributions
REF={}
def ref(key,center,spread,k,q,units='min',fixed=False):
    REF[key]=(center,spread,k,q,units,fixed)
for spec in [
 ('ice',15,4,16,.72,'gp'),('goaltime',49,9,16,.65,'gp'),('games',40,19,24,.46,'gp'),
 ('shifts',20,4,19,.55,'gp'),('shift_sec',45,6,320,.47,'shifts'),('g',.7,.48,470,.70),
 ('a',1,.6,350,.76),('a1',.58,.40,340,.84),('sog',6.6,2.4,235,.83),
 ('pp',.19,.25,480,.46),('conversion',.105,.055,127,.77,'shots'),
 ('finish_xg',0,.038,112,.88,'shots'),('danger',2,1.35,330,.8),('ixg',.66,.35,300,.81),
 ('blocks60',2.6,1.9,220,.93),('hits60',4,3.8,235,.87),('pim60',1.8,1.5,340,.79),
 ('minor60',.6,.47,340,.86),('pdrawn',.85,.56,370,.6),('take',1.2,.7,280,.82),
 ('intercept',1.5,.9,290,.77),('loss',2,1.1,350,.55),('fo',.50,.061,115,.99,'draws',True),
 ('so',.32,.19,13,.95,'attempts',True),('tip',.55,.56,300,.78),('long',.58,.15,45,.84,'attempts'),
 ('traffic',4,3.2,450,.64,'min',True),('inner',1.5,1.1,310,.79),('rush',1,.8,360,.61),
 ('xgf',.50,.065,430,.51),('xga',2.65,.45,500,.49),('pass_slot',.25,.25,450,.72),
 ('speed',35.7,1.65,9,.98,'gp',True),('power',144,13,16,.88,'gp',True),
 ('bursts',3.3,2.8,280,.84,'min',True),('dist',15.3,1.65,290,.73,'min',True),
 ('accel',42,17,360,.61,'min',True),('control',.68,.37,310,.68,'min',True),
 ('accuracy',82,5,275,.89,'passes',True),('pass_rate',72,35,350,.68,'min',True),
 ('duels',15,9,300,.70,'min',True),('captain',0,.58,.9,.51,'appointments',True),
 ('mass',88,8,.3,.56,'measurement',True),('build',25.7,1.9,.45,.44,'measurement',True),
 ('reach',188,6,.45,.38,'measurement',True),('sv',.91,.016,820,.58,'shots'),
 ('gsax60',0,.42,720,.81,'shots',True),('g_danger',.81,.052,165,.72,'shots'),
 ('pk',.868,.044,220,.68,'shots'),('rebound',.135,.045,540,.75,'shots'),
 ('freeze',.22,.065,420,.82,'shots'),('g_so',.68,.20,15,.9,'attempts',True),
 ('stick',3,2,500,.55),('starts',29,17,18,.62,'gp'),('streak',.50,.27,20,.43,'starts'),
 ('pressure',29,5,630,.42,'shots'),('b2b',.91,.045,105,.51,'shots'),
 ('close',.84,.045,210,.67,'shots'),('side',.94,.035,225,.69,'shots'),
 ('deep',.962,.026,245,.56,'shots'),('mid',.91,.035,240,.6,'shots'),
 ('rest',0,.04,140,.42,'shots',True),('work',0,.035,175,.49,'shots',True),
 ('shut',.055,.046,55,.34,'gp'),('points_game',.4,.28,32,.37,'gp'),
 ('junior_g',.34,.24,35,.44,'gp'),('junior_a',.52,.31,35,.45,'gp'),
 ('goals_game',.17,.155,32,.61,'gp'),('assists_game',.26,.19,32,.62,'gp'),
 ('junior_sv',.905,.023,38,.36,'gp'),('oz',.415,.055,360,.47,'min'),
 ('junior_pim',.7,.58,41,.37,'gp'),('rest_skater',0,.23,11,.45,'back_to_backs')]:
    ref(*spec)
for k,n,sd in [('repeat',150,.060),('lateral',65,.093),('sharp',185,.031),('near',230,.044),
               ('snap',290,.031),('deflect',88,.07),('heavy',170,.041),('idle',220,.033)]:
    ref(k,0,sd,n,.76,'shots',True)
# family weights with alternatives ordered by specificity. A missing family cannot raise confidence.
SPEC={
'dribbling':'5:control 2:rush 1:-loss',
'skating':'4:dist 3:bursts 2:speed 1:accel',
'reception':'4:-loss 2:pass_slot 1:accuracy',
'passing':'4:accuracy 5:a1,a,assists_game,junior_a 2:pass_rate 1:pass_slot',
'long_shot':'5:long 3:power 2:sog',
'finishing':'6:finish_xg,conversion,g,goals_game,junior_g 3:ixg,danger,sog',
'net_front':'4:tip,traffic 3:inner,danger 1:duels',
'faceoff':'1:fo','stick_check':'6:take,intercept 1:-minor60',
'shot_block':'1:blocks60','shootout':'1:so',
'aggression':'6:hits60 2:duels 1:pdrawn',
'hockey_sense':'3:xgf 3:pass_slot,a1,a 2:ice 2:-loss',
'positioning':'4:-xga 3:ice 2:intercept 1:blocks60',
'off_puck':'4:ixg,danger,sog 2:inner 1:oz,ice',
'creativity':'4:pass_slot,a1 2:rush 1:control',
'anticipation':'4:intercept,take 1:xgf',
'teamwork':'3:pass_rate 3:xgf 1:accuracy',
'concentration':'3:-loss 2:-minor60',
'leadership':'1:captain','decisiveness':'3:rush 1:sog',
'composure':'3:-minor60 1:so',
'discipline':'1:-minor60,-pim60,-junior_pim',
'speed':'1:speed','acceleration':'5:accel 3:bursts',
'agility':'4:control 2:bursts 1:rush','balance':'3:duels 1:build',
'strength':'4:mass 2:hits60 3:duels',
'endurance':'4:dist 3:ice 2:shifts',
'recovery':'1:rest_skater','dexterity':'3:tip 1:control',
'coordination':'4:long 2:accuracy 1:tip',
'puck_battle':'5:duels 2:hits60 1:build','natural_fitness':'1:fitness_test',
'g_glove':'1:glove_target','g_blocker':'1:blocker_target','g_pads':'1:pad_target',
'g_stick':'1:stick','g_five_hole':'1:five_target',
'g_rebound_control':'4:-rebound 1:freeze','g_puck_freeze':'1:freeze',
'g_angle':'4:sharp,side 2:mid 1:reach','g_post':'4:side,sharp 1:near,close',
'g_breakaway':'1:solo_saves','g_behind_net':'1:behind_play',
'g_shootout':'1:g_so','g_shot_read':'4:snap 2:deep 3:gsax60,sv',
'g_pass_read':'3:lateral 1:pk','g_positioning':'4:gsax60,sv,junior_sv 2:near,close 2:mid 1:side',
'g_concentration':'3:idle 2:heavy 1:shut','g_composure':'3:pk 2:g_so',
'g_communication':'1:defense_communication','g_reaction':'4:deflect 3:repeat 2:g_danger,near,close',
'g_lateral':'5:lateral 1:repeat','g_flexibility':'1:mobility_test','g_balance':'1:stance_test',
'g_endurance':'3:heavy 2:starts,goaltime 1:pressure',
'g_recovery':'4:b2b 1:streak'
}
assert set(SKILLS)==set(SPEC)
DIRECT={'speed','faceoff','shootout','g_shootout','g_puck_freeze'}
WEAK=set('dribbling reception creativity anticipation concentration decisiveness composure agility balance dexterity coordination g_composure g_post g_pass_read g_concentration g_recovery'.split())
def features(r,p,tr):
    """No season-wide constant substitutes for a missing event or attempt denominator."""
    d={k:v for k,v in r.items() if isinstance(v,(float,int)) and math.isfinite(v)}
    d.update({k:v['value'] for k,v in tr.items()})
    gp=d.get('gp',0); sec=d.get('seconds',0); minutes=sec/60; sa=d.get('shots')
    out={}
    def add(k,v,n=None):
        if n is None:n=minutes
        if n and n>0 and v is not None and math.isfinite(v):
            out[k]=(float(v),float(n))
    def ratio(key,a,b):
        x,y=d.get(a),d.get(b)
        if x is not None and y and 0<=x<=y:add(key,x/y,y)
    def per(k,a):
        t=d.get(a+'Seconds',sec)
        add(k,div(d.get(a),t,3600),t/60)
    def adj(k,f):
        total=d.get(f+'_sa')
        if total:add(k,div(delta(d.get(f+'_saves'),d.get(f+'_expected_saves')),total),total)
    g=p['position']=='G'
    if r.get('junior'):
        if g and d.get('savePct') and 0<d['savePct']<=1:add('junior_sv',d['savePct'],gp)
        if not g:
            for f,m in [('junior_a','assists'),('junior_g','goals'),('junior_pim','pim')]:add(f,div(d.get(m),gp),gp)
        return out
    add('goaltime' if g else 'ice',div(minutes,gp),gp)
    if g:
        ratio('sv','saves','shots')
        if 'sv' not in out and d.get('svPct') and 0<d['svPct']<=1:add('sv',d['svPct'],gp*15)
        if sa:
            add('gsax60',div(d.get('gsax'),sec,3600),sa)
            add('pressure',div(sa,sec,3600),sa)
        ratio('g_danger','high_danger_saves','high_danger_shots_against')
        ratio('rebound','rebound_attempts_against','shots')
        ratio('pk','pk_saves','pk_sa')
        ratio('freeze','freezes','shots')
        ratio('g_so','so_saves','so_sa')
        ratio('g_so','shootoutWon','shootoutAttempts')
        ratio('b2b','b2b_saves','b2b_sa')
        ratio('shut','shutouts','gp')
        ratio('streak','repeated_starts','starts')
        add('starts',d.get('starts'),gp)
        per('stick','stick_plays')
        for k in ('repeat','near','sharp','lateral','snap','heavy','idle','tip'):
            adj('deflect' if k=='tip' else k,k)
        for k,m in [('close','near'),('side','sharp'),('deep','point'),('mid','mid')]:
            ratio(k,'g_'+m+'_saves','g_'+m+'_sa')
    else:
        for k,a in [('g','goals'),('a','assists'),('a1','primary_assists'),('sog','shots'),('pp','ppGoals'),
            ('danger','high_danger_chances'),('blocks60','blocks'),('hits60','hits'),('take','takeaways'),
            ('pim60','pim'),('minor60','minor'),('pdrawn','penalties_drawn'),('intercept','intercepts'),
            ('loss','giveaways'),('tip','tip_attempts'),('inner','crease_sog'),('rush','rush_attempts'),
            ('traffic','screens'),('pass_slot','near_first_assists'),('bursts','bursts32'),('bursts','bursts_20plus'),
            ('accel','accelerations'),('pass_rate','passes'),('duels','battles_won')]:
            per(k,a)
        if sec and d.get('carrying_m') is not None:add('control',d['carrying_m']*3.6/sec)
        if d.get('distance_m') and sec:add('dist',d['distance_m']*3.6/sec)
        elif d.get('distance_km60'):add('dist',d['distance_km60'])
        if not sec:
            add('goals_game',div(d.get('goals'),gp),gp)
            add('assists_game',div(d.get('assists'),gp),gp)
        add('shifts',div(d.get('shifts'),gp),gp)
        add('shift_sec',div(sec,d.get('shifts')),d.get('shifts',0))
        for k,f,lo,hi in [('speed','speed_kmh',20,48),('power','shot_kmh',90,200)]:
            if lo<=d.get(f,0)<=hi:add(k,d[f],gp or tr[f].get('n',1))
        add('oz',d.get('oz_time_ev'))
        if d.get('captain') or d.get('alternate'):add('captain',1 if d.get('captain') else .55,1)
        if d.get('pass_pct'):add('accuracy',d['pass_pct'],tr['pass_pct'].get('n',1))
        add('rest_skater',d.get('shortRestRate'),d.get('shortRestGP',0))
        xg=d.get('ixg',d.get('xg'))
        add('ixg',div(xg,sec,3600))
        if sa:add('finish_xg',div(delta(d.get('goals'),xg),sa),sa)
        ratio('conversion','goals','shots');ratio('fo','drawsWon','draws')
        ratio('so','so_goals','so_attempts');ratio('so','shootoutWon','shootoutAttempts')
        ratio('long','long_target','long_attempts')
        if d.get('xgf_pct5v5') is not None and d.get('seconds5v5',0)>=12000:
            x=d['xgf_pct5v5']
            add('xgf',x/(100 if x>1 else 1),d['seconds5v5']/60)
        elif d.get('xgf_pct') is not None:add('xgf',d['xgf_pct']/(100 if d['xgf_pct']>1 else 1))
        add('xga',d.get('xga60'))
        # Context proxy, not a shift-level RAPM. Lower team support increases playmaking residual.
        mate=d.get('teammates_p60',d.get('partnerP60'))
        opp=d.get('opponents_p60')
        if mate is not None and .3<mate<4:
            for f in ('a1','a'):
                if f in out:
                    x,n=out[f]
                    out[f]=(x*clamp((1.5/mate)**.32,.82,1.18),n)
        if opp is not None and .3<opp<4 and 'xga' in out:
            x,n=out['xga']
            out['xga']=(x*clamp((1.5/opp)**.24,.88,1.12),n)
    return out

def body(p):
    h,w=p.get('height'),p.get('weight')
    b={}
    if w and 50<w<145:b['mass']=(w,1)
    if h and 145<h<225:
        b['reach']=(h,1)
        if 'mass' in b:b['build']=(w*10000/h**2,1)
    return b
def curves(k,pos):
    group=SKILLS[k][2]
    peak={'F':25,'D':26,'G':27}[pos]
    slope=.35
    if group=='Физика':peak-=2;slope=.68
    if group=='Психология':peak+=3;slope=.21
    if k in ('strength','balance','g_balance','puck_battle'):peak+=3
    if k in ('leadership','g_communication'):peak+=3
    return peak,slope
def prior(p,k):
    pos=p['position'];lg=p['league'];a=age(p)
    peak,slope=curves(k,pos)
    group=SKILLS[k][2]
    if group=='Физика':mu=73
    elif group=='Психология':mu=71
    elif pos=='G':mu={'NHL':75,'KHL':73,'VHL':71}[lg]
    elif k in ('stick_check','shot_block'):mu={'NHL':74,'KHL':73,'VHL':71}[lg]+(2 if pos=='D' else -2)
    else:mu={'NHL':77,'KHL':72,'VHL':68}[lg]
    if pos=='D' and k in ('finishing','net_front','shootout','faceoff','dribbling'):mu-=4
    if pos=='D' and k in ('long_shot','positioning'):mu+=2
    if a:
        mu-=min(7,max(0,peak-a-2)*(.61 if group!='Физика' else .32))
        mu-=min(8,max(0,a-peak-3)*slope)
    return round(mu,3)

def standards(samples):
    """Shrink the centre and dispersion toward fixed reference values when coverage is low."""
    bins=defaultdict(list)
    for (lg,pos,year),feats in samples:
        for k,(x,n) in feats.items():
            if n>=.45*REF[k][2]:bins[lg,pos,year,k].append(x)
    out={}
    for key,v in bins.items():
        c,s,_,_,_,fixed=REF[key[-1]]
        if fixed or len(v)<15 or (key[0]=='KHL' and key[-1] in ('ixg','finish_xg')):continue
        lo,_,hi=statistics.quantiles(v,n=4)
        scale=clamp((hi-lo)/1.349,.55*s,1.85*s)
        w=len(v)/(len(v)+18)
        out[key]=(round(c+(statistics.median(v)-c)*w,6),round(s+(scale-s)*w,6),len(v))
    return out

def signals(p,records,norm):
    """Exposures from independent seasons accumulate once. Body measurements enter only once."""
    chunks=defaultdict(list)
    for lg,y,featureset,key in records+[(p['league'],2025,body(p),'physical:'+p['id'])]:
        for f,(x,n) in featureset.items():
            c,s,h,q,u,fixed=REF[f]
            c,s,_=norm.get((lg,p['position'],y,f),(c,s,0))
            z=clamp((x-c)/s,-2.65,2.65)
            t=n*.60**(2025-y)
            chunks[f].append([key,round(x,6),round(n,3),round(c,6),round(s,6),round(t,4),round(z,6)])
    out={}
    for k,v in chunks.items():
        total=sum(a[5] for a in v)
        if total<=0:continue
        z=sum(a[5]*a[6] for a in v)/total
        h,q=REF[k][2:4]
        out[k]=(z,total/(total+h)*q,v)
    return out

def rate(p,metrics):
    for k,spec in SPEC.items():
        if k.startswith('g_')!=(p['position']=='G'):continue
        mu=prior(p,k)
        chosen={};denom=0
        for term in spec.split():
            wt,alternatives=term.split(':');wt=int(wt);denom+=wt
            for token in alternatives.split(','):
                f=token.lstrip('-')
                if f in metrics:
                    z,rel,obs=metrics[f]
                    chosen[f]=[wt*(-1 if token.startswith('-') else 1),z,rel,obs]
                    break
        # The strength of a partially observed specification is limited by its observed mass.
        mass=sum(abs(v[0]) for v in chosen.values())
        w=sum(abs(v[0])*v[2] for v in chosen.values())/math.sqrt(max(1,mass*denom))
        if k in WEAK:w*=.69
        if k=='leadership':w=min(.3,w)
        z=sum(v[0]*v[1]*v[2] for v in chosen.values())/max(1e-8,sum(abs(v[0])*v[2] for v in chosen.values()))
        if w<.04:chosen={};z=w=0
        cat='E' if not chosen else 'A' if k in DIRECT else 'D' if len(chosen)>1 else 'B'
        # Absolute sensor and attempt scales are independent of league and of the age prior.
        ref=73 if k in DIRECT else mu
        target=clamp(ref+z*(10 if k in DIRECT else 12),35,99)
        value=round(mu+(target-mu)*w)
        conf=min(.96,.12+w*(.95 if cat=='A' else .80))
        span=round(4+13*(1-conf))
        yield k,value,cat,round(conf,5),max(1,value-span),min(99,value+span),round(w,6),mu,round(target,6),chosen
