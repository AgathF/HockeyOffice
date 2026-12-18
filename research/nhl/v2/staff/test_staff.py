"""Lightweight tests for G8.1.2 coach inference. Run with python -B v2/staff/test_staff.py."""
import unittest
from pathlib import Path
from unittest.mock import patch

import build as b


class CoachChecks(unittest.TestCase):
    def test_repeat_player_is_one_sample(self):
        pairs = [("1", s, "A", 2., 1.) for s in b.SEASONS]
        score, n, _, _ = b.summarize("youth", pairs)
        self.assertIsNone(score)
        self.assertEqual(n, 1.)

    def test_small_group_does_not_get_full_weight(self):
        pairs = [(str(i), b.SEASONS[1], "A", 1., 1.) for i in range(2)]
        estimate, _, _, shrink = b.summarize("stars", pairs)
        secondary, _, _, weight = b.summarize("stars", pairs, usage=True)
        self.assertLess(weight, shrink)
        self.assertLess(secondary, estimate)

    def test_no_assignment_to_a_partial_term(self):
        data = {(f"id{i}", b.SEASONS[0]): dict(age=21, gp=50, role="F", club=f"C{i}",
                                                minutes=12+i/3) for i in range(20)}
        # Only C0 has a known 82-game coach.
        bycoach = b.deployment(data, {}, {("C0", b.SEASONS[0]): "coach"})
        self.assertEqual(set(bycoach), {("coach", "youth")})

    def test_low_goalie_coverage_rules_out_context(self):
        row = dict(same_single_club_share=.50, skater_prior_coverage=.99,
                   goalie_prior_coverage=.30, rush_suppression_z=None)
        for k in ("neutralZone", "adaptability"):
            self.assertIsNone(b.team_signal(k,[row],300)[0])

    def test_constant_features_only_intercept(self):
        rows = [dict(prior_xgf_pct=50., prior_gsax60=0., pp_pct=20., pk_pct=80., points_pct=.5)
                for _ in range(31)]
        self.assertEqual(b.regress(rows,rows[0]), (.5,0.,0.))

    def test_no_double_counting_reports(self):
        note = {"event_date":"2026-02-01","evidence_type":"player"}
        self.assertEqual(b.report_delta([note]*5),b.report_delta([note]))
        self.assertIsNone(b.report_delta([]))

    def test_only_regular_nhl_seasons(self):
        seasons = [{"game_type":g,"season":s,"league":lg} for g in ("2","3")
                   for lg in ("NHL","AHL") for s in ("20252026","20262027")]
        with patch.object(b,"read",return_value=seasons):
            self.assertEqual(b.regular(Path("."),"SeasonStats"), [seasons[0]])


if __name__ == "__main__":
    unittest.main()
