"""Targeted data checks, no simulated seasons or connections."""
from collections import Counter
import os
import sys
import unittest

import nhl
from nhl.events import game_context


class Historical(unittest.TestCase):
    def test_denies_future(self):
        for season in ('20262027','20252027','2026','20262025'):
            with self.assertRaises(ValueError):
                nhl.season(dict(season=season))
        self.assertEqual(nhl.season(dict(season='20252026')),2025)

    def test_snapshots_and_crosswalk(self):
        nhl.pinned()
        players=nhl.people()
        self.assertEqual(len(players),2328)
        self.assertEqual(sum(bool(p['existing_id']) for p in players.values()),173)
        self.assertEqual(sum(p['weight'] is None for p in players.values()),217)
        self.assertEqual(sum(bool(p['club']) for p in players.values()),1294)
        counts=Counter()
        for row in nhl.read(nhl.O2/'SkillCoverage.csv'):
            counts.update({k:int(row[k]) for k in ('direct','proxy','age','group')})
        self.assertEqual(dict(counts),dict(direct=5723,proxy=18977,age=26256,group=25436))

    def test_game_context(self):
        def calc(points):
            games={g:[dict(id=p,club=c,goals=points if p==1 else 0,assists=0,position='F',seconds=600)
                      for p,c in ((1,'a'),(2,'a'),(3,'b'),(4,'b'))] for g in (1,2)}
            seasons={(p,2025):{} for p in (1,2,3,4)}
            game_context(games,seasons,2025)
            return seasons
        a,b=calc(0),calc(5)
        self.assertEqual(a[1,2025]['partnerCount'],1)
        self.assertEqual(a[1,2025]['partnerP60'],b[1,2025]['partnerP60'])
        self.assertGreater(b[2,2025]['partnerP60'],a[2,2025]['partnerP60'])

    def test_ledger(self):
        self.assertNotIn('nhl.future',sys.modules)
        players,seasons,tracking,games=nhl.load()
        self.assertEqual(tuple(map(len,(players,seasons,tracking,games))),(2328,4887,56920,56077))
        self.assertEqual(len({(r['id'],r['game_id']) for r in games}),len(games))
        self.assertEqual(len({(r['id'],r['season']) for r in seasons}),len(seasons))
        self.assertTrue(all(r['season']<=2025 for table in (seasons,games,tracking) for r in table))
        self.assertTrue(all(r['date']<nhl.CUTOFF for r in games))
        self.assertTrue(all(not p['club'] or (p['contract_published'] and p['contract_published']<=nhl.CUTOFF)
                            for p in players))
        self.assertTrue(all('gsax' not in r for r in seasons if r.get('sa_balance')))
        self.assertEqual(sum(bool(r.get('sa_balance')) for r in seasons),62)
        self.assertEqual(sum('partnerP60' in r for r in seasons),1038)
        self.assertLess(nhl.load.audit['brier'],nhl.load.audit['brier_mean'])
        for r in seasons:
            for k in ('sharp','near','snap','lateral'):
                if k+'_sa' in r:
                    n=r[k+'_sa']
                    self.assertTrue(0<=r[k+'_saves']<=n and 0<=r[k+'_expected_saves']<=n)
        if 'v3_5v5' in nhl.load.audit:
            self.assertEqual(nhl.load.audit['v3_5v5'],2175)
            self.assertEqual(sum(bool(p['club']) for p in players),1297)
        self.assertNotIn('nhl.future',sys.modules)
        # Only after the closed historical stage.
        from nhl import future
        current=future.load()
        if current:
            self.assertEqual(len(current),909)
            self.assertEqual(len(future.goalie_before()),95)
            self.assertEqual(len(set(r['id'] for r in current)&set(p['id'] for p in players)),897)
            self.assertTrue(all(set(r)<=future.KEYS and r['season']==2026 for r in current))
            self.assertEqual(sum(r.get('draws',0) for r in current),62680)
            self.assertEqual(len({r['id'] for r in current}),909)
            self.assertFalse(any('club' in r or 'contract' in r for r in current))
        print(nhl.load.audit)


if __name__=='__main__':
    unittest.main()
