"""Last stage only. No imports from this file in the rating or forecasting modules."""
from math import sqrt
from model import age, clamp, div, js

# Explicit narrow interface. Names, outcomes, transfers, awards, health and contract fields cannot be read.
ALLOW=('gp','seconds','shots','saves','assists','goals','draws','ppGoals','partnerP60','partnerCount','starts','high_danger_saves','high_danger_shots_against')
def view(row):
    return {k:row[k] for k in ALLOW if row.get(k) is not None}
def baseline(p,overall,confidence,recent,previous):
    a=age(p);g=p['position']=='G'
    peak={'F':25,'D':26,'G':27}[p['position']]
    year=a if a else peak
    runway=max(0,peak-year)
    def usage(x):
        return div(x.get('seconds'),x.get('gp'),1/60)
    t0,t1=usage(previous),usage(recent)
    # Separate actual increases in ice time from simple changes in schedule length.
    change=0 if not t0 or not t1 or min(previous['gp'],recent['gp'])<12 else clamp((t1-t0)/(10 if g else 4),-1,1)
    room=clamp((100-overall)/25,.2,1.3)
    upside=(1.1+min(14,runway*1.52)*room)*(1+.12*change)*max(.12,1-.16*max(0,year-peak))
    base=round(min(99,overall+upside),3)
    reach=clamp(.65+.25*confidence-.024*runway-.012*max(0,year-peak)+.04*change,.22,.85)
    spread=(1-confidence)*3+min(5,runway*.55)+1
    return dict(id=p['id'],original=base,reach_probability=round(reach,3),peak_age=peak,
        original_low=round(max(overall,base-spread),2),original_high=round(min(99,base+spread),2),
        minutes_trend=round(change,4),trajectory='uncertain' if not a else 'development' if runway>1 else 'plateau' if year<=peak+2 else 'decline_risk',
        as_of='2026-08-01',probability_basis='scenario_prior_not_calibrated')

def adjust(base,p,old,future):
    out={**base,'adjusted':base['original'],'delta':0.,'future_weight':0.,'original_weight':1.,
         'future_target':None,'evidence':None,'reason':'Нет сопоставимых данных 2026/27'}
    if not future:return out
    if future['season']!=2026 or future['id']!=p['id']:raise ValueError('Incorrect future key')
    if not old or old['season']!=2025 or old.get('observedLeague',p['league'])!=p['league']:return out
    x,y=view(old),view(future)
    a=age(p)
    if not a:return out
    g=p['position']=='G'
    out['evidence']=js({'before':x,'after':y,'source':future.get('source'),'baseline_source':old.get('source')})
    def skip(why):
        out['reason']=why
        return out
    if min(x.get('gp',0),y.get('gp',0))<(13 if g else 20) or min(x.get('seconds',0),y.get('seconds',0))<(36000 if g else 14400):
        return skip('Недостаточно матчей или минут для устойчивой поправки')
    t0,t1=[z['seconds']/60/z['gp'] for z in (x,y)]
    role=(t1-t0)/(10 if g else 4)
    if g:
        if min(x.get('shots',0),y.get('shots',0))<400 or any('saves' not in z for z in (x,y)):
            return skip('Нужно не менее 400 бросков в каждом периоде')
        def change(sa,sv):
            if any(z.get(sa,0)<80 or sv not in z for z in (x,y)):return None
            u,v=[z[sv]/z[sa] for z in (x,y)]
            return (v-u)/sqrt(max(.05,(1-u)*u)*(1/x[sa]+1/y[sa]))
        signal=change('shots','saves')
        hard=change('high_danger_shots_against','high_danger_saves')
        if hard is None or hard<.5 or signal<1.65 or role<-.4:
            return skip('Нет подтверждения на опасных бросках при сопоставимой нагрузке')
        evidence=.6*signal+.4*hard
        reason=f'Рост доли отражений z={signal:.2f}, опасные броски z={hard:.2f}'
        quality=min(1,y['shots']/750)
    else:
        if any(z.get('partnerCount',0)<8 or not z.get('partnerP60') for z in (x,y)):
            return skip('Нет устойчивой оценки качества партнёров')
        if any(any(k not in z for k in ('shots','assists','ppGoals')) for z in (x,y)):
            return skip('Не подтверждены броски, передачи или роль')
        def rate(z,k):return z[k]*3600/z['seconds']
        def stat(k):
            # Two-period Poisson rate difference with a half-event continuity correction.
            dif=rate(y,k)-rate(x,k)
            se=sqrt(sum((z[k]+.5)*(3600/z['seconds'])**2 for z in (x,y)))
            return dif/se
        quality=clamp(y['partnerP60']/x['partnerP60'],.6,1.7)
        shot,assist=stat('shots'),stat('assists')
        support=max(0,quality-1)*1.25
        draw_penalty=.06*abs(rate(y,'draws')-rate(x,'draws'))/10 if all('draws' in z for z in (x,y)) else .16
        usage_penalty=min(.55,.18*abs(role)+draw_penalty+
                          .12*max(0,rate(y,'ppGoals')-rate(x,'ppGoals')))
        evidence=(.68*shot+.32*assist)/sqrt(.68**2+.32**2)-support-usage_penalty
        if shot<.75 or assist<.35 or evidence<1.65 or role<-.45:
            return skip(f'Нет совместного роста бросков и передач с поправкой на роль и партнёров (z≈{evidence:.2f})')
        reason=f'Броски z={shot:.2f}, передачи z={assist:.2f}, темп партнёров ×{quality:.2f}, штраф за смену роли {usage_penalty:.2f}'
        quality=min(1,y['seconds']/30000)
    if a>25 and evidence<2.35:return skip('Для взрослого игрока недостаточно свидетельств недооценки')
    weight=round(clamp((.15 if a<=22 else .125 if a<=25 else .10)*(.7+.30*quality),.10,.15),5)
    target=round(min(99,base['original']+clamp(2+2.6*(evidence-1.65)+.6*clamp(role,-1,1),1,10)),3)
    adjusted=round((1-weight)*base['original']+weight*target,3)
    if adjusted<=base['original']:return skip('Предел шкалы')
    out.update(adjusted=adjusted,delta=round(adjusted-base['original'],3),future_weight=weight,
        original_weight=round(1-weight,5),future_target=target,reason=reason+f', мин/матч {t0:.1f} → {t1:.1f}')
    return out
