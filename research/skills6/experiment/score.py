"""One final evaluation after the design and predictions are locked."""
from fit import *
def rank(a):
    s=np.argsort(a);y=np.empty(len(a));i=0
    while i<len(a):
        j=i+1
        while j<len(a) and a[s[i]]==a[s[j]]:j+=1
        y[s[i:j]]=(i+j-1)/2;i=j
    return y
def corr(a,b):
    if min(np.std(a),np.std(b))<1e-10:return None
    return float(np.corrcoef(rank(a),rank(b))[0,1])
def describe(y,p,w,prob):
    err=p-y;d=100 if prob else 1
    def pct(q):return float(np.percentile(q,10)),float(np.percentile(q,90))
    lo,hi=pct(y)
    metrics=dict(loss=loss(y,p,w,prob),mae=float(np.mean(abs(err))*d),rmse=float(np.sqrt(np.mean(err**2))*d),spearman=corr(y,p),bias=float(np.mean(err)*d),
       brier=loss(y,p,w,prob) if prob else None,sd_truth=float(y.std()*d),sd_prediction=float(p.std()*d))
    for label,q in [('low',y<=lo),('high',y>=hi)]:
        metrics.update({label+'_mae':float(np.mean(abs(err[q]))*d),label+'_bias':float(np.mean(err[q])*d),label+'_count':int(sum(q))})
    for name,q in [('actual',y),('estimate',p)]:
        for i in [1,50,90,99]:metrics[name+'_p'+str(i)]=float(np.percentile(q,i)*d)
    return metrics
def vector(y,p,prob):return y*(1-p)**2+(1-y)*p**2 if prob else abs(y-p)
def evaluate():
    trained=json.loads((WORK/'trained.json').read_text('utf8'))
    assert sha(WORK/'LockedPredictions.jsonl')==trained['predictions']
    assert sha(H/'models.py')==trained['models'] and sha(H/'fit.py')==trained['fit']
    test=WORK/'Labels_test.jsonl'
    assert sha(test)==json.loads((WORK/'lock.json').read_text('utf8'))[str(test.relative_to(H))]
    assert not (WORK/'evaluated.json').exists(),'Use an isolated copy for reproduction'
    answers=idx(lines(test),'row');groups=defaultdict(list)
    for x in read('LockedPredictions',WORK):
        answers[x['row']]['r']=x['r'];groups[canonical(x)].append(x)
    assert all(x['part']=='test' and x['r'] for x in answers.values())
    hist=idx(read('ProfileComparison'))
    results=[];cal=[];sub=[];examples=[];winners=[];perf={};rep=[]
    design={canonical(z):z for z in read('Design',DATA)}
    for k,ls in sorted(groups.items()):
        meta=pick(design[k],'task league pos metric mask');met=k[3];prob=met in BINARY
        r=[v['r'] for v in ls];assert len(r)==len(set(r))==design[k]['test']
        y=np.array([answers[z['row']]['y'] for z in ls]);n=np.array([answers[z['row']]['n'] for z in ls])
        w=n if prob else np.ones(len(r));ctrl=ls[0]['control'];chosen=ls[0]['chosen']
        pred={m:np.array([z['pred'][m] for z in ls]) for m in ls[0]['pred']}
        units='п.п.' if prob else 'км/ч' if met in ('peak','speed') else 'блоков/60'
        meta.update(players=len(r),exposure=int(sum(n)),denominator='attempts' if prob else 'seconds' if met=='blocks' else 'games',unit=units,control=ctrl,selected=chosen)
        simple=[m for m in pred if not m.startswith(('linear','mlp','catboost'))]
        oracle=min(simple,key=lambda m:loss(y,pred[m],w,prob))
        rg=np.random.default_rng(12026)
        res=rg.integers(0,len(r),size=(2000,len(r)))
        scale=100 if prob else 1
        methods=[m for m in pred if not m.endswith(('_0','_1','_2'))]
        for j,rid in enumerate(r):
            examples.append({**pick(design[k],'task league pos metric mask'),'rating_id':rid,'name':hist[rid]['name'],'opportunities':int(n[j]),'actual':float(y[j]),'control_method':ctrl,'control':float(pred[ctrl][j]),'chosen':chosen,**{('p_'+m):float(pred[m][j]) for m in methods}})
        for m in methods:
            p=pred[m];q=describe(y,p,w,prob);perf[k,m]=q['loss']
            diff=vector(y,pred[ctrl],prob)-vector(y,p,prob)
            vals=np.average(diff[res],weights=w[res],axis=1)
            lo,hi=map(float,np.quantile(vals,[.025,.975]));gain=float(np.average(diff,weights=w))
            best=loss(y,pred[oracle],w,prob)
            crit=bool(lo>0 and gain/(gain+q['loss']+1e-15)>=(.001 if prob else .02) and len(r)>=30 and m not in simple)
            runs=[loss(y,pred[h],w,prob) for h in pred if h.startswith(m+'_')]
            results.append({**meta,'method':m,'control_method':int(m in simple),'retrospective_control':oracle,'retrospective_loss':best,'gain_vs_best_test':best-q['loss'],'gain':gain,'lower95':lo,'upper95':hi,'repeat_candidate':int(crit),'seed_range':max(runs)-min(runs) if runs else None,**q})
            if prob:
                for i,chunk in enumerate(np.array_split(np.argsort(p,kind='stable'),min(5,max(1,len(r)//10)))):
                    cal.append({**pick(design[k],'task league pos metric mask'),'method':m,'bin':i+1,'players':len(chunk),'n':int(sum(w[chunk])),'forecast':float(np.average(p[chunk],weights=w[chunk])),'observed':float(np.average(y[chunk],weights=w[chunk]))})
            if m not in {ctrl,'linear','mlp','catboost'}:continue
            for label,idxs in [('specialist',[hist[i]['specialist'] for i in r]),('lower',[hist[i]['usage']=='lower' and hist[i]['position']!='G' for i in r]),('top5',[hist[i]['leader'] for i in r])]+[('role_'+role,[hist[i]['role']==role for i in r]) for role in sorted({hist[i]['role'] for i in r})]:
                sel=np.asarray(idxs,dtype=bool)
                if sum(sel)<2:continue
                sub.append({**pick(design[k],'task league pos metric mask'),'method':m,'group':label,'players':int(sum(sel)),'sd_actual':float(y[sel].std()*scale),'sd_predicted':float(p[sel].std()*scale),'bias':float((p[sel]-y[sel]).mean()*scale),'mae':float(np.mean(np.abs(p[sel]-y[sel]))*scale)})
        if 'past' in pred:rep.append({**meta,'rank_repeat':corr(y,pred['past']),'previous_loss':perf[k,'past'],'role_loss':perf[k,'mean']})
        win=min(methods,key=lambda j:perf[k,j])
        winners.append({**meta,'best_test':win,'control_loss':perf[k,ctrl],'best_control_test':oracle,'best_control_loss':perf[k,oracle],'linear':perf[k,'linear'],'mlp':perf[k,'mlp'],'catboost':perf.get((k,'catboost')),'selected_loss':perf[k,chosen],'delta_selected':perf[k,ctrl]-perf[k,chosen]})
    for z in results:
        k=canonical(z);m=z['method'];base=perf.get((k[:-1]+('base',),m))
        z['gain_over_base_mask']=base-z['loss'] if base!=None else None
    for name,rows in [('Metrics',results),('Calibration',cal),('Subgroups',sub),('Examples',examples),('Comparison',winners),('Repeatability',rep)]:
        save(name,rows,DATA)
        if name in ['Metrics','Comparison','Repeatability']:csvout(H/(name.lower()+'.csv'),rows)
    after=pinned();assert after==trained['package']
    checked=dict(before=trained['package'],after=after,test_rows=len(answers),comparisons=len(winners),trials=len(results),catboost=HAS_CAT,locked=trained['predictions'])
    (WORK/'evaluated.json').write_text(enc(checked),encoding='utf8')
    print(enc(checked))
if __name__=='__main__':evaluate()
