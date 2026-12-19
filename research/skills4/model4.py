"""PlayerSkills v4. Independent skills first. Overall is an integer dot product only."""
from signals4 import *
import sys
import random
keys=(GAME/'SkillKeys31.cs').read_text(encoding='utf-8-sig')
labels=dict(re.findall(r'new Skill31\(\d+, "([^"]+)", "([^"]+)"',keys))
ROLES={k:dict((s,int(w)) for s,w in re.findall(r'(\w+)=(\d+)',spec)) for k,spec in re.findall(r'new Role31\("(\w+)", "[^"]+", "([^"]+)"',keys)}
SK=[k for k in labels if not k.startswith('g_')];GK=[k for k in labels if k.startswith('g_')]
assert (len(SK),len(GK))==(28,20) and all(sum(d.values())==100 for d in ROLES.values())
# Coefficients relative within an action. Comma separates mutually exclusive observations.
SPEC={
'dribbling':'5:control 3:rush 2:-loss 2:pdrawn',
'reception':'4:-loss 1:accuracy 1:pass_slot',
'passing':'5:accuracy,pass_leader 6:map_pass60,a1,a,assists_game,dev_assists_gp,junior_a 2:pass_rate 1:pass_slot',
'long_shot':'5:power 4:long 2:map_aim 2:map_point60,point_share',
'finishing':'4:finish_xg,conversion 4:g,goals_game,dev_goals_gp,junior_g 1:map_aim 1:ixg',
'net_front':'4:traffic,tip 4:map_crease60,inner,high_share,danger 3:map_rebound60,rebound_created 1:duels',
'faceoff':'1:fo,mhl_fo','stick_check':'5:take,mhl_take 4:intercept','shot_block':'1:blocks60,mhl_blocks',
'shootout':'1:so,mhl_so','hockey_sense':'4:pass_slot,a1,a,assists_game,dev_assists_gp,junior_a 3:intercept,take 2:xgf 1:ice',
'positioning':'4:-xga 3:intercept 3:ice 2:differential 1:blocks60',
'off_puck':'5:ixg,danger,sog,mhl_shots 2:oz 2:ice 1:high_share',
'creativity':'5:pass_slot,a1,a,assists_game 2:control 2:rush 1:pp',
'teamwork':'3:xgf 3:pass_rate 2:accuracy 1:differential',
'concentration':'4:-loss 1:shift_use','composure':'3:so 1:accuracy',
'discipline':'1:-minor60,-pim60,-junior_pim','leadership':'1:captain',
'speed':'6:speed,expert_speed 2:edge_repeated_speed',
'acceleration':'4:accel,combine_acceleration,expert_acceleration 3:bursts 2:repeat22',
'agility':'5:combine_agility,expert_agility 3:control 2:rush',
'balance':'4:duels 2:build 1:hits_taken','strength':'5:mass 3:combine_strength 2:hits60,mhl_hits 2:duels',
'endurance':'4:dist 3:ice 2:shifts 1:combine_endurance 1:pk_dist','recovery':'1:rest_skater',
'coordination':'4:map_aim,long 2:tip 2:accuracy','puck_battle':'5:duels 3:hits60,mhl_hits 2:hits_taken 1:build',
'g_glove':'1:glove_target','g_blocker':'1:blocker_target','g_pads':'1:pad_target',
'g_stick':'4:goalie_pass_pct 2:stick','g_behind_net':'1:behind_play',
'g_rebound_control':'4:-rebound 1:freeze','g_puck_freeze':'1:freeze',
'g_positioning':'4:gsax60,map_sva 3:sv,dev_save_pct,junior_sv 3:sharp,side 2:mid 1:deep',
'g_post':'4:near,close 2:side,sharp','g_breakaway':'1:solo_saves',
'g_shootout':'1:g_so,g_mhl_so','g_shot_read':'4:snap 2:deep 2:gsax60,map_sva 3:sv,dev_save_pct,junior_sv',
'g_pass_read':'5:lateral 2:pk','g_concentration':'3:idle 2:heavy,heavy_save 1:shut',
'g_composure':'3:pk 1:g_so','g_reaction':'4:deflect 3:repeat 2:g_danger,near,close',
'g_lateral':'5:lateral,combine_g_lateral 1:repeat','g_balance':'1:stance_test',
'g_endurance':'4:heavy,heavy_save 2:starts,goaltime 1:pressure 1:combine_g_endurance','g_recovery':'4:b2b 1:streak'
}
assert set(SPEC)==set(labels)
DIRECT={'speed','faceoff','shootout','g_shootout','g_puck_freeze','shot_block'}
def parse(s):
    return [(int(w),alt.split(',')) for w,alt in (t.split(':') for t in s.split())]
RULES={k:parse(v)for k,v in SPEC.items()}
def mix(metrics,rule):
    selected={}
    for weight,options in rule:
        best=max((metrics[x.lstrip('-')][1] for x in options if x.lstrip('-') in metrics),default=0)
        for x in options:
            f=x.lstrip('-')
            if f not in metrics or (metrics[f][1]<best*.68 and f!='speed'):continue
            z,q,r=metrics[f]
            selected[f]=(weight*(-1 if x.startswith('-') else 1),z,q,r);break
    if not selected:return 0.,0.,{}
    den=sum(abs(a[0]) for a in selected.values())
    return (sum(w*z*q for w,z,q,r in selected.values())/den,
        sum(abs(w)*q for w,z,q,r in selected.values())/den,selected)
def score(points,pos):return sum(points[k]*w for k,w in ROLES[pos].items())
def integer(v):return int(max(1,min(99,math.floor(v+.5))))
def context(i,ss):
    p=people[i];lg=p['league'];pos=p['position']
    d=defaultdict(float);gp=0;min25=None;latest=None
    for a in ss:
        y=a['season'];l=a['observedLeague']
        if a.get('junior') or l not in ('KHL','NHL','VHL'):continue
        n=a.get('gp') or 0
        if n>0:latest=max(y,latest or y)
        if y==2025 and l==lg:
            gp=n
            if a.get('seconds') and n:min25=a['seconds']/60/n
        d[l]+=min(65,n)*.38**(2025-y)
    # Schedules, survivor effects and the league-change cohorts set tier spacing.
    # No per-person overall or prior overall. Limited exposure reduces confidence in a starting role.
    tier={'KHL':77.6,'VHL':69.3,'NHL':82.4}
    n=sum(d.values())
    base=(sum(tier[l]*v for l,v in d.items())+tier[lg]*12)/(n+12)
    if n<27:base-=min(8.5, (27-n)*.32)
    if not n and lg=='NHL':base-=4
    if not n and ss and not any(a['observedLeague'] in ('AHL','Liiga','DEL') for a in ss):base-=1
    return base,gp,min25,latest
def latent(metrics,pos):
    # No scoring, size, age, minutes or league ranking as a speed predictor.
    def m(s):return mix(metrics,parse(s))[0]
    if pos=='G':
        quality=m('4:gsax60,map_sva 4:sv,dev_save_pct,junior_sv 1:goaltime')
        return dict(stop=quality,read=m('2:near,close 2:sharp,side 1:lateral'),work=m('3:starts,goaltime 1:heavy,heavy_save'))
    return dict(passplay=m('4:map_pass60,a1,a,assists_game,dev_assists_gp,junior_a 1:accuracy 1:xgf'),
        attack=m('3:g,goals_game,dev_goals_gp,junior_g 2:sog,mhl_shots 1:ixg'),
        defense=m('2:take,intercept,mhl_take 2:blocks60,mhl_blocks 1:-xga 1:differential'),
        contact=m('3:duels,hits60,mhl_hits 1:hits_taken 1:build'),work=m('4:ice 1:shifts'),
        skate=m('3:speed,expert_speed 2:bursts,combine_acceleration 1:control,rush'))
def reconstruction(z,pos,rng):
    # Bounded common factors. Draws belong to one person and are held fixed across ablations.
    a,b,c,d,e,f,g,h=[clamp(rng.gauss(0,1),1.85) for _ in range(8)]
    if pos=='G':
        q=clamp(z['stop'],1.65)*8.8;r=z['read']*3;work=z['work']*4.5
        v=[q+3*a+2*c,q+3*a-2*c,q-3*a+2*b,4*e+2*d,3*e-3*d,q-3*b+2*c,q+3*c+2*b,
           q+r+3*d,q+r+3*b,q+4*a-2*b,6*f,q+r+4*d,q+r-3*d,q+work+3*h,q+3*h-2*d,
           q+4*a,q+4*b,3*b+2*g,work+4*g,work+4*g-2*h]
        return dict(zip(GK,v))
    pas=z['passplay']*7;att=z['attack']*7;de=z['defense']*6;body=z['contact']*5
    feet=z['skate']*5;work=z['work']*4
    v=[pas+3*a+2*d,pas+2*a+2*h,pas+4*d,att+4*c,att+3*c+2*h,.5*att+body-3*c+3*e,
       4*e+3*h,de+4*b,de-3*b+2*e,att+4*a+2*c,pas+3*d,de+work+3*b,att+work+2*c,
       pas+4*a,work+4*d,work+3*g,3*g+3*h,4*g-2*e,3*d+3*g,feet+6*f+2*c,
       feet+4*f+4*a,feet+2*f+5*a-2*c,body+3*e+2*b,body+4*e,work+3*g+2*f,
       4*g+2*f,pas*.4+3*a+3*h,body+4*e+3*b]
    return dict(zip(SK,v))
def classify(k,chosen):
    if not chosen:return 'E'
    if all(f.startswith('expert')for f in chosen):return 'C'
    if k in DIRECT and not any(f.startswith(('expert','combine','mhl_'))for f in chosen):return 'A'
    return 'B' if len(chosen)==1 else 'D'
def estimate(i,m,ss,rng):
    p=people[i];pos=p['position'];g=pos=='G';keys=GK if g else SK
    base,gp,minutes,latest=context(i,ss)
    z=latent(m,pos);draw=reconstruction(z,pos,rng)
    marks={};trace={};grades=[];obs={};new=0
    for k in keys:
        value,confidence,chosen=mix(m,RULES[k])
        grade=classify(k,chosen);grades.append(grade)
        # Missingness is a research null. A supported observation is never jittered.
        neutral=base
        if k in ('speed','acceleration','agility'):neutral={'KHL':75,'VHL':71,'NHL':77}[p['league']]
        if k in ('faceoff','shootout','g_shootout','strength','discipline','leadership'):neutral=71
        if k in ('g_stick','g_behind_net'):neutral=70
        if pos=='D' and k in ('finishing','net_front','faceoff','dribbling'):neutral-=5
        if pos=='D' and k in ('long_shot','positioning','shot_block'):neutral+=3
        if pos=='F' and k in ('stick_check','positioning','shot_block'):neutral-=2
        if k=='faceoff' and not chosen and p.get('position_raw')!='C':neutral-=9
        if k in ('speed','acceleration','agility') and chosen:neutral=75
        if not chosen:
            raw=neutral+draw[k]
        else:
            amp=11.6
            if k in ('faceoff','shot_block','stick_check','speed','leadership','puck_battle'):amp=12.8
            if k in ('teamwork','concentration','balance','composure','discipline','recovery','coordination'):amp=8
            if g:
                if k in ('g_positioning','g_shot_read','g_reaction','g_concentration','g_post'):amp=12
                else:amp=9
            raw=neutral+amp*value
            if k in ('passing','finishing','long_shot','hockey_sense','off_puck','creativity','positioning','stick_check','reception'):
                # Small context adjustment to an observed action, no global performance offset.
                if 'ice' not in chosen:raw+=2.6*z['work']
            if g and k in ('g_concentration','g_reaction','g_post','g_lateral','g_rebound_control','g_puck_freeze','g_pass_read'):
                raw+=3*z['stop']
            if k=='leadership':raw=71+min(15,9*value)
        val=integer(raw);marks[k]=val
        if chosen:obs[k]=val
        fresh=any(r['new'] for w,zz,q,rows in chosen.values() for r in rows)
        new+=int(fresh)
        trace[k]=(grade,raw,round(confidence,4),fresh,','.join(chosen),round(neutral,3))
    a=50 if g else integer(42+16*z['contact']);b=50 if g else integer(50+11*z['attack']-5*z['passplay'])
    current=score(marks,pos)
    top=lambda sort:'|'.join(sorted(obs,key=obs.get,reverse=sort)[:3])
    return dict(rating_id=i,position=pos,overall=(current+50)//100,overall100=current,
        personal=len(obs),synthetic=int(not obs),new_cells=new,grades=''.join(grades),
        contact=a,decisiveness=b,latest=latest,gp25=int(gp),toi25=round(minutes,2) if minutes else None,
        strengths=top(True),relative_lows=top(False) if len(obs)>=6 else '',missing='|'.join(k for k in keys if k not in obs),**marks),trace
def run(extended=True,seed=34228):
    raw,urls,ss=collect(extended);m=aggregate(raw)
    by=defaultdict(list)
    for (i,y,lg),s in ss.items():by[i].append(s)
    rng=random.Random(seed)
    pred={};traces={}
    for i in sorted(set(map(rid,people))):
        result,trace=estimate(i,m[i],by[i],rng);pred[i]=result;traces[i]=trace
    nh=index(load(L/'NhlScope.csv'))
    rows=[]
    for i,p in people.items():
        lg=p['league'];r=pred[rid(i)]
        rows.append(dict(id=i,league=lg,name=p['name'],club=nh.get(i,{}).get('club') or p.get('club'),
           status=nh.get(i,{}).get('status') or p.get('registrationStatus'),scope=int(nh.get(i,{}).get('scope',1)),**r))
    k=[x for x in rows[0] if x not in labels]+SK+GK
    csvout('Profiles' if extended else 'Control',rows,k)
    if extended:
        rng2=random.Random(seed)
        pure={}
        for i in sorted(pred):
            mm={k:v for k,v in m[i].items() if not k.startswith('map_')}
            pure[i]=estimate(i,mm,by[i],rng2)[0]
        csvout('WithoutMaps',(dict(id=i,**pure[rid(i)])for i in people),[x for x in k if x not in ('league','club','name','scope','status')])
        dump('Profiles',rows)
        dump('ActionMetrics',(dict(rating_id=i,metric=f,z=round(z,5),reliability=round(q,5),samples=js(data),fresh=any(a['new']for a in data))
            for i,metrics in m.items() for f,(z,q,data) in metrics.items()))
        dump('Sources4',(dict(record_id=k,source=v)for k,v in sorted(urls.items())))
        dump('SkillTrace',(dict(rating_id=i,skill=k,label=labels[k],grade=g,raw=rawscore,reliability=q,
             new_input=fresh,features=ff,base=base,observed_only=pred[i][k] if g!='E' else None,game=pred[i][k],
             low=max(1,pred[i][k]-round(15-11*q)),high=min(99,pred[i][k]+round(15-11*q)))
            for i,t in traces.items() for k,(g,rawscore,q,fresh,ff,base) in t.items()))
        dump('SkillRules',(dict(key=k,label=labels[k],formula=s,weights=js({r:w[k] for r,w in ROLES.items() if k in w}))for k,s in SPEC.items()))
        extras=[]
        for i in sorted(pred)[::5]:
            variants=[estimate(i,m[i],by[i],random.Random(j))[0]['overall'] for j in range(11,17)]
            extras.append(dict(rating_id=i,min=min(variants),max=max(variants),range=max(variants)-min(variants)))
        csvout('Sensitivity',extras)
    for lg in ['KHL','VHL','NHL']:
        for pos in 'FDG':
            d=[r for r in rows if r['league']==lg and r['position']==pos and r['scope']]
            vals=[r['overall']for r in d]
            print(lg,pos,len(d),min(vals),round(statistics.mean(vals),2),max(vals),round(statistics.pstdev(vals),2),sum(x>=85 for x in vals),'synthetic',sum(r['synthetic']for r in d))
    print([(r['name'],r['overall']) for r in rows if r['league']=='KHL' and any(t in r['name'] for t in ('Шарипзянов','Радулов','Даниил А. Исаев','Спронг','Голдобин'))])
    return rows
if __name__=='__main__':run('--control' not in sys.argv)
