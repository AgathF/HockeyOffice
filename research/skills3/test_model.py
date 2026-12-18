import unittest
from model import *
from build import profile, check_dates, read, RAW, L, digest, OUT
from potential import adjust, baseline
from validation import inputs
from review import one
class Boundary(unittest.TestCase):
    def setUp(self):
        self.p=dict(id='p',canonical_id='p',name='Test',league='KHL',position='F',birth='2005-01-01')
        self.past=dict(id='p',season=2025,source='test',gp=41,seconds=36000,goals=8,assists=4,shots=42,draws=14,ppGoals=1,partnerCount=18,partnerP60=1.5)
        self.after=dict(self.past,season=2026,gp=32,seconds=29500,shots=98,assists=17)
        self.base=baseline(self.p,73,.45,self.past,{})
    def test_isolation(self):
        self.assertRaises(ValueError,check_dates,self.after)
        self.assertRaises(ValueError,check_dates,dict(self.past,date='2026-08-01'))
        self.assertRaises(ValueError,inputs,self.past,2024)
        check_dates(dict(self.past,published='2026-12-18'))
    def test_short_missing_spike(self):
        for later in (None,dict(self.after,gp=6),dict(self.past,season=2026,goals=40),
                      dict(self.after,partnerCount=3),dict(self.after,shots=30)):
            a=adjust(self.base,self.p,self.past,later)
            self.assertEqual((a['delta'],a['original_weight'],a['adjusted']),(0,1,self.base['original']))
    def test_unrelated_fields(self):
        for lg in ('NHL','KHL','VHL'):
            p=dict(self.p,league=lg)
            a=adjust(self.base,p,self.past,self.after)
            b=adjust(self.base,p,self.past,dict(self.after,injury=100,award=True,club='x',retired=True,transfer=True))
            self.assertEqual(a,b)
            self.assertGreater(a['delta'],0)
            self.assertAlmostEqual(a['adjusted'],a['original_weight']*a['original']+a['future_weight']*a['future_target'],delta=.00051)
            self.assertTrue(.85<=a['original_weight']<=.9)
    def test_goalies(self):
        p=dict(self.p,position='G')
        x=dict(self.past,seconds=90000,shots=830,saves=742,high_danger_shots_against=200,high_danger_saves=134)
        y=dict(x,gp=32,season=2026,seconds=82000,saves=795,high_danger_saves=173)
        self.assertGreater(adjust(self.base,p,x,y)['delta'],0)
        self.assertEqual(adjust(self.base,p,x,dict(y,high_danger_shots_against=None))['delta'],0)
        for k,v,c,*_ in rate(p,signals(p,[('KHL',2025,features(x,p,{}),'t')],{})):
            if k in ('g_glove','g_blocker','g_pads','g_five_hole'):self.assertEqual(c,'E')
    def test_no_hash(self):
        def calc(i):return profile(dict(self.p,id=i),[('KHL',2025,features(self.past,self.p,{}),'t')],{})[2]
        self.assertEqual(calc('A'),calc('B'))
    def test_speed(self):
        values=[]
        for lg in ('NHL','KHL','VHL'):
            p=dict(self.p,league=lg)
            f=features(self.past,p,{'speed_kmh':{'value':38,'n':1}})
            values.append(profile(p,[(lg,2025,f,'t')],{})[2]['speed'])
        self.assertEqual(len(set(values)),1)

def verify():
    from collections import Counter
    import csv
    seals=json.loads((L/'historical.json').read_text())
    for k,v in seals.items():assert digest(RAW/(k+'.jsonl'))==v
    people={r['id']:r for r in read('PlayerIdentity')}
    prof={r['id']:r for r in read('OpeningProfiles')}
    base_data={r['id']:r for r in read('BaselinePotential')}
    pot=read('PlayerPotential')
    assert set(people)==set(prof)==set(base_data)=={r['id'] for r in pot}
    for r in pot:
        assert all(r[k]==v for k,v in base_data[r['id']].items())
        assert prof[r['id']]['overall']<=r['original']<=r['adjusted']<=99
        if r['delta']:
            assert r['evidence'] and .10<=r['future_weight']<=.15 and .85<=r['original_weight']<=.90
            assert abs(r['adjusted']-r['original']*r['original_weight']-r['future_target']*r['future_weight'])<.00051
        else:assert r['adjusted']==r['original'] and r['future_weight']==0
    by_slot={r['id']:r for r in pot}
    for i,p in people.items():
        rep=p['rating_id']
        assert prof[i]['overall']==prof[rep]['overall']
        assert by_slot[i]['adjusted']==by_slot[rep]['adjusted']
    values=read('PlayerSkills')+read('GoalieSkills')
    skills={(r['id'],r['skill']):r for r in values}
    assert len(skills)==len(values)==sum(24 if p['position']=='G' else 34 for p in people.values())
    for i,k in skills:
        assert k in SKILLS and k.startswith('g_')==(people[i]['position']=='G')
        assert skills[i,k]['value']==skills[people[i]['rating_id'],k]['value']
    sources=read('SkillSources')
    known={r['record_id'] for r in sources}
    assert len(known)==len(sources)
    for table in ('SkillConfidence','SkillWeights','SkillEvidence'):
        rows=read(table)
        assert len(rows)==len(skills) and {(r['id'],r['skill']) for r in rows}==skills.keys()
        for r in rows:
            v=skills[r['id'],r['skill']]
            if table=='SkillConfidence':assert 1<=r['low']<=v['value']<=r['high']<=99 and 0<=r['confidence']<=1
            if table=='SkillWeights':
                assert abs(r['individual']+r['group']-1)<1e-8 and 0<=r['individual']<=1
                assert (v['category']=='E')==(r['individual']==0)
                assert abs(v['value']-r['individual']*r['signal']-r['group']*r['prior'])<.5001
            if table=='SkillEvidence':
                assert set(json.loads(r['sources']))<=known and v['category']==r['category']
    for name in ('PlayerSeasons','PlayerTracking','PlayerGameStats'):
        for r in read(name):check_dates(r)
    for r in read('ModelValidation'):assert r['train_end']==2024 and r['test']==2025
    for i in ('aim','vhl40196','nhl8478402','nhl8471734'):
        if i not in prof:raise ValueError(i)
        res=one(i)
        assert res['baseline']==base_data[i] and res['header']['overall']==prof[i]['overall']
        for k,sc in res['skills'].items():assert sc[0]==skills[i,k]['value']
    for d in ('archive','external'):
        with (OUT/'csv'/d/'skills-start.csv').open(encoding='utf8') as f:
            for r in csv.DictReader(f):
                assert int(r['value'])==skills[r['player_id'],r['key']]['value'] and r['as_of']=='2026-08-01'
    print('Verified historical SHA-256, full joins, dates, scores, CSV, potential, four incremental profiles:',len(people),len(skills))
if __name__=='__main__':verify()
