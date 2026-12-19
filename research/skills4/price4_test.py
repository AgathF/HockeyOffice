"""Short offline acceptance checks, no game simulation or network."""
from collections import Counter
import unittest
from inputs4 import load,L,index
from price4 import comparable, cost, external, rank, different_usage, margin
from price4_sources import pre
from price4_capture import khl,vhl

class PriceChecks(unittest.TestCase):
    def setUp(self):
        self.x=dict(id='first',rating_id='one',position='F',regular_gp='40',age='30',rs_seconds_per_game='900',
                    role='C',kind='standard',series='',playoff_seconds_per_game='900',confirmed='1',
                    value='1100000',medical_hold='0',one_way='1',end_year='2027',rights='UFA',age_at_signing='27',
                    draws_per_game='12')
        self.y=dict(self.x,id='second',rating_id='two',playoff_seconds_per_game='840',value='1000000',draws_per_game='2')
    def test_capture(self):
        k="L100: 1  | | flag | игрок  | команда | 11 | 0 | 1 | 1 | 0 | 0 | 12:00 | 8"
        v="L100: игрок | 1 | команда | 1 | 0 | 0 | 0 | 6 | 1 | 5 | 83.3 | 1.0 | 0 | 0 | 0 | 0 | 60:00"
        self.assertEqual(list(khl([k],"D"))[0][9],"12:00")
        self.assertEqual(list(vhl(["## Вратари",v]))[0][8],"6")
    def test_strict_cutoff(self):
        self.assertTrue(pre('2026-07-31'))
        self.assertFalse(pre('2026-08-01'))
        self.assertFalse(pre(None))
    def test_identity_role(self):
        self.assertTrue(comparable(self.x,self.y))
        self.assertTrue(different_usage(self.x,self.y))
        for kw in [dict(rating_id='one'),dict(role='LW'),dict(regular_gp='19'),dict(age='37')]:
            self.assertFalse(comparable(self.x,dict(self.y,**kw)))
    def test_signal(self):
        self.assertEqual(external(self.x,self.y),'playoff_seconds_per_game')
        self.assertIsNone(external(self.x,dict(self.y,playoff_seconds_per_game='841')))
        self.assertIsNone(external(self.x,dict(self.y,playoff_seconds_per_game='')))
        section=dict(series='PHWA',nomination='CENTER')
        self.assertEqual(external(dict(self.x,**section,votes='20'),dict(self.y,**section,votes='10')),'votes')
        self.assertIsNone(external(dict(self.x,**section,votes='10'),dict(self.y,**section,votes='10')))
        self.assertEqual(margin(self.x),2)
        self.assertEqual(margin(dict(self.x,regular_gp='39')),4)
    def test_cost(self):
        self.assertEqual(cost(self.x,self.y),'agrees')
        self.assertEqual(cost(self.y,self.x),'opposite')
        for key,val,reason in [('value','','missing'),('value','1000001','close'),('kind','ELC','status'),
                               ('rights','RFA','rights'),('end_year','2031','term'),('one_way','0','two_way'),
                               ('medical_hold','1','status'),('age_at_signing','20','age_at_signing')]:
            self.assertEqual(cost(self.x,dict(self.y,**{key:val})),reason)
    def test_ties(self):
        data=[dict(a=v) for v in ['1','4','4','','2']]
        rank(data,'a')
        self.assertEqual([x.get('a_rank')for x in data],[4,1.5,1.5,None,3])
    def test_evidence(self):
        if not (L/'PriceEvidence.csv').exists():self.skipTest('local input unavailable')
        ev=index(load(L/'PriceEvidence.csv'))
        self.assertEqual(len(ev),3760)
        self.assertEqual(Counter((a['league'],a['status']) for a in ev.values() if a['value']),
                         {('KHL','media'):15,('NHL','club'):18,('NHL','media'):99})
        self.assertTrue(all(pre(a['date_claim']) and int(a['value'])>0 for a in ev.values()if a['value']))
        self.assertFalse(ev['vhl40381']['value'])
        self.assertTrue(ev['vhl40381']['press_estimate_rub'])
        self.assertEqual(len({(v['rating_id'],v['group']) for v in ev.values()}),3623)
        if (L/'PriceInitialPairs.csv').exists():
            for pair in load(L/'PriceInitialPairs.csv'):
                self.assertEqual((ev[pair['first']]['group'],ev[pair['second']]['group']),('audit','audit'))

if __name__=='__main__':unittest.main()
