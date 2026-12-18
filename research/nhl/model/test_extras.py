"""Synthetic invariants for the G8.1 context extension."""
from datetime import date
import unittest

from . import ratings
from .extras import _context, _design, _ridge, _uncertainty, build, TACTICS
from .test_ratings import player,season


def calculate(players,stats):
    return build(players,stats,*ratings.build(players,stats))


class ExtraTests(unittest.TestCase):
    def test_six_slots_unknown_defensive_side(self):
        p=[dict(player(pos='D'),shoots_catches='R'),player(2,'G')]
        slots,profiles=calculate(p,[])
        self.assertEqual(len(slots),12)
        self.assertEqual(profiles[0]['position_map'],'?????0')
        self.assertEqual(profiles[1]['position_map'],'000003')
        self.assertEqual(slots[3]['projected_grade'],slots[4]['projected_grade'])
        self.assertGreater(slots[3]['projected_grade'],0)
        self.assertIsNone(slots[0]['projected_grade'])
        self.assertEqual(profiles[0]['injury_basis'],'neutral_prior')
        self.assertEqual(profiles[0]['stability'],50)
        self.assertIsNone(profiles[1]['gar_proxy'])
        self.assertIsNone(profiles[0]['strengths'])
        self.assertEqual(profiles[1]['primary_tactic'],'balanced')
        self.assertEqual(len(TACTICS),19)

    def test_primary_alternate_and_faceoffs(self):
        p=[dict(player(pos='R'),alternate_position_observed='L')]
        slots,extra=calculate(p,[season(faceoffs=300,faceoff_wins=146)])
        self.assertEqual(extra[0]['position_map'],'113??0')
        self.assertEqual(slots[1]['basis'],'faceoff_volume')
        self.assertEqual(extra[0]['position_extra'],'LW|C')

    def test_season_cutoff_and_keys(self):
        p=[player()]
        profiles,skills=ratings.build(p,[])
        with self.assertRaises(ValueError):
            build(p,[season(yr=20262027)],profiles,skills)
        with self.assertRaises(ValueError):
            build(p,[],profiles,skills[:-1])
        with self.assertRaises(ValueError):
            build(p,[],profiles,skills+[skills[-1]])

    def test_pp_denominators_and_context(self):
        regular=[season(yr=20242025,pp_points=0,sh_points=3,toi_seconds=60000,pp_goals=0),
                 season(pp_goals=3,toi_seconds=60000,hits_taken=180,blocks=90)]
        item=calculate([player()],regular+[season(kind=3,pp_goals=5)])[1][0]
        self.assertEqual(item['pp_points'],0)
        self.assertEqual(item['sh_points'],3)
        self.assertEqual(item['pp_points_seasons'],'20242025')
        self.assertEqual(item['pp_goals'],3)
        self.assertEqual(item['deployment'],'top_six')
        self.assertTrue(50<item['injury_tendency']<=60)
        self.assertEqual(item['injury_basis'],'contact_exposure_only')

    def test_goalies_and_tactical_evidence(self):
        line=season(powerPlay_sa=100,powerPlay_saves=82,shots_against=1450,
                    saves=1320,goals_against=130,starts=46,toi_seconds=175000)
        item=calculate([player(pos='G')],[line])[1][0]
        self.assertEqual(item['goalie_pp_save_fraction'],.82)
        self.assertEqual(item['deployment'],'starter')
        self.assertIsNone(item['pp_fit'])
        self.assertNotEqual(item['primary_tactic'],'stick')
        self.assertLessEqual(item['projected_5y'],99)

    def test_context_excludes_self_and_postseason_from_fit(self):
        peers={str(i):dict(role='F',overall=x) for i,x in enumerate((99,70,80,85),1)}
        lineup=[('1','home',900,'L',2.,1,1),('2','home',1100,'R',1.,0,1),
                ('3','away',900,'C',.1,0,0),('4','away',900,'C',.5,0,0)]
        observations=[((date(2025,12,1),2,'1'),lineup),((date(2026,5,1),3,'2'),lineup)]
        self.assertEqual(len(_design(observations)),1)
        ctx=_context(observations,peers)
        self.assertEqual(ctx['1']['qot'],70)
        self.assertEqual(ctx['1']['qoc'],82.5)
        self.assertEqual(ctx['1']['post_games'],1)
        self.assertEqual(ctx['1']['games'],1)
        self.assertNotIn('wins_above',ctx['1'])

    def test_ridge_shrinks_symmetric_effect(self):
        data=[({'a':1.,'b':-1.},2.),({'a':-1.,'b':1.},-2.)]
        home,weak=_ridge(data,1.)
        _,strong=_ridge(data,20.)
        self.assertAlmostEqual(home,0)
        self.assertAlmostEqual(weak['a'],-weak['b'])
        self.assertGreater(weak['a'],strong['a'])
        self.assertGreater(strong['a'],0)

    def test_stability_caution(self):
        profile={'role':'D'}
        self.assertEqual(_uncertainty(profile,[],{'series':[0,1]})['stability'],50)
        a=_uncertainty(profile,[],{'series':[1.,1.,1.,1.]})
        b=_uncertainty(profile,[],{'series':[0.,1.,0.,1.]})
        self.assertGreater(a['stability'],b['stability'])
        self.assertEqual(a['injury_tendency'],b['injury_tendency'])


if __name__=='__main__':
    unittest.main()
