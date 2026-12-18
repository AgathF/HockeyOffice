"""Run from research/nhl with python -m unittest model.test_ratings."""
import unittest
from .ratings import build, KEYS, ROLES
from .validation import compare


def player(i=1, pos='C', dob='2003-08-01'):
    return dict(nhl_id=i,position=pos,birth_date=dob)


def season(i=1, yr=20252026, kind=2, gp=60, **kwargs):
    return dict(nhl_id=i,season=yr,game_type=kind,gp=gp,**kwargs)


class ModelTests(unittest.TestCase):
    def test_dictionary_project_and_no_stats(self):
        profiles,skills=build([player(),player(2,'G'),player(3,'')],[])
        self.assertEqual(len(profiles),2)
        self.assertEqual(len(skills),58)
        self.assertEqual(len(ROLES),18)
        for profile in profiles:
            group = 'G' if profile['role']=='G' else 'S'
            self.assertEqual(profile['prior_mask'],(1<<len(KEYS[group]))-1)
            self.assertEqual(profile['method'],'prior')
            self.assertEqual(profile['age'],23)
            self.assertGreaterEqual(profile['potential'],profile['overall'])
            self.assertEqual([s['skill'] for s in skills if s['nhl_id']==profile['nhl_id']],KEYS[group])
        self.assertTrue(all(1 <= s['value'] <= 99 for s in skills))

    def test_split_reproducibility(self):
        a,b = season(club='NYR',gp=30,goals=15),season(club='DET',gp=30,goals=10)
        post = season(kind=3,gp=11,goals=4)
        one = build([player()],[a,b,post])
        two = build([player()],[post,b,a])
        self.assertEqual(one,two)
        self.assertEqual(one,build([player()],[season(goals=25),post]))
        self.assertEqual(one[0][0]['playoff_gp'],11)
        self.assertEqual(one[0][0]['regular_gp'],60)
        self.assertTrue(any(s['method']=='game_proxy' for s in one[1]))

    def test_cutoff_duplicate_and_consistency(self):
        for rows in ([season(yr=20262027)], [season(kind=1)],
                     [season(event_date='2026-08-02')], [season(league='AHL')],
                     [season(),season()], [season(club='DET'),season(club='TOT')],
                     [season(faceoffs=19,faceoff_wins=20)], [season(shots=8,goals=10)],
                     [season(saves=11,shots_against=10,goals_against=2)], [season(hits='nan')]):
            with self.assertRaises(ValueError):
                build([player()],rows)
        with self.assertRaises(ValueError):
            build([player(),player('1')],[])
        with self.assertRaises(ValueError):
            build([player()],[season(2)])

    def test_age_hidden_inputs_do_not_leak(self):
        p = player(dob='2003-08-02')
        profile = build([p],[])[0][0]
        self.assertEqual(profile['age'],22)
        p.update(salary=1e7,number=8,club='WSH',injury='test',draft_rank=1,career_points=1200)
        self.assertEqual(profile,build([p],[])[0][0])
        self.assertIsNone(build([player(dob=None)],[])[0][0]['potential'])
        self.assertGreater(profile['potential'],build([player(dob='1990-04-04')],[])[0][0]['potential'])

    def test_draft_only_prior_excludes_future(self):
        young = player(dob='2008-07-01')
        first = dict(young,draft_year='2026',draft_pick='1')
        late = dict(young,draft_year=2026,draft_pick=203)
        a = build([first],[])[0][0]
        b = build([late],[])[0][0]
        self.assertEqual(a['prior_basis'],'draft_age')
        self.assertEqual(a['method'],'prior')
        self.assertGreater(a['overall'],b['overall'])
        self.assertGreater(a['potential'],b['potential'])
        self.assertEqual(build([dict(first,draft_year=2027)],[]),build([young],[]))
        self.assertEqual(build([first],[season(goals=4)]),build([late],[season(goals=4)]))

    def test_faceoffs_and_missing_denominator(self):
        def draw(wins,attempts):
            skill = build([player()],[season(faceoffs=attempts,faceoff_wins=wins)])[1]
            return next(s for s in skill if s['skill']=='faceoff')
        self.assertEqual(draw(0,0)['method'],'prior')
        self.assertEqual(draw(0,10)['method'],'stat_proxy')
        self.assertGreater(draw(60,100)['value'],draw(6,10)['value'])
        self.assertEqual(draw(0,10000)['value'],59)

    def test_goalies_share_evidence(self):
        def goalie(xga):
            return build([player(1,'G')],[season(shots_against=1300,goals_against=122,saves=1178,
                         high_danger_saves=305,high_danger_shots_against=380,xg_against=xga)])
        a,b = goalie(105),goalie(145)
        self.assertLess(a[0][0]['overall'],b[0][0]['overall'])
        keys = {s['skill']:s for s in b[1]}
        self.assertEqual(keys['g_glove']['value'],keys['g_blocker']['value'])
        self.assertEqual(keys['g_glove']['method'],'level_prior')
        self.assertIn('hd_sv',keys['g_reaction']['signal'])
        self.assertEqual(keys['g_stick']['method'],'prior')

    def test_matching_xga_scale(self):
        players=[player(i,'G') for i in range(1,31)]
        a=[season(i,saves=900,shots_against=1000,goals_against=100,xg_against=110)
           for i in range(1,31)]
        b=[dict(row,xg_against=100) for row in a]
        self.assertEqual(build(players,a),build(players,b))

    def test_rebound_denominator(self):
        def rebound(n):
            line = season(shots_against=1600, saves=1450, goals_against=150,
                          rebound_attempts_against=n)
            rows = build([player(pos='G')],[line])[1]
            return next(s for s in rows if s['skill']=='g_rebound_control')
        self.assertGreater(rebound(160)['value'],rebound(360)['value'])
        self.assertEqual(rebound(None)['method'],'prior')

    def test_dictionary_aligned(self):
        import csv
        from pathlib import Path
        from .ratings import BLEND
        with Path(__file__).with_name('dictionary.csv').open(encoding='utf-8') as f:
            rows = list(csv.DictReader(f))
        self.assertEqual([r['skill'] for r in rows],KEYS['S'] + KEYS['G'])
        for row in rows:
            key=row['skill']
            if key in BLEND:
                self.assertEqual(row['signals'],'|'.join(f'{k}={w}' for k,w in BLEND[key].items()))
            self.assertEqual(row['roles'],'|'.join(
                f'{name}={terms[key]}' for name,terms in ROLES.items() if key in terms))

    def test_goalie_discrepancy(self):
        p = player(pos='G')
        records = [season(saves=1426,shots_against=1571,goals_against=146)]
        profile = build([p],records)[0][0]
        self.assertEqual(profile['goalie_discrepancies'],1)
        self.assertIn('sv',profile['signals'])
        self.assertEqual(records[0]['shots_against'],1571)

    def test_role_scores_and_observed_signals(self):
        rows = [season(goals=25,shots=191,assists=48,primary_assists=40,ixg=27,
                       toi_seconds=61200,takeaways=30,giveaways=50,blocks=45,hits=105,
                       minor_penalties=6,rush_attempts=10,xgf_pct=57,cf_pct=52)]
        prof,skills = build([player()],rows)
        bykey = {s['skill']:s for s in skills}
        self.assertIn('above_xg',bykey['finishing']['signal'])
        self.assertIn('primary_assists',bykey['passing']['signal'])
        self.assertEqual(bykey['leadership']['method'],'prior')
        for role in ('F','PP','PK'):
            self.assertEqual(prof[0]['role_'+role],
                             sum(bykey[k]['value']*w for k,w in ROLES[role].items())/100)
        self.assertIsNone(prof[0]['role_G'])

    def test_holdout_one_pair(self):
        obs = [season(yr=20242025,toi_seconds=3600,goals=3),
               season(toi_seconds=3600,goals=2),season(kind=3,toi_seconds=3600,goals=18)]
        self.assertEqual(compare([player()],obs)[0]['mae_shrunk'],1)
        self.assertEqual(compare([player()],obs[:1]),[])


if __name__ == '__main__':
    unittest.main()
