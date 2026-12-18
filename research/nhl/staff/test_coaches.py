"""Behavioral checks for the coach research model. Run directly under Python 3.10+."""
import unittest

from coaches import YEARS, contrasts, eligible, estimate, paired_samples, render


class CoachModelTests(unittest.TestCase):
    def test_only_completed_regular_seasons(self):
        bios = {"1": dict(position="D", birth_date="2003-08-01")}
        row = dict(nhl_id="1", clubs="UTA", game_type="2", season="20252026", gp="40",
                   toi_seconds="42000", cf_pct="47", rush_attempts="0", points="14")
        alternatives = [dict(game_type="3"), dict(season="20262027"), dict(clubs="UTA|BOS"),
                        dict(gp="19"), dict(toi_seconds="11999"), dict(cf_pct=""), dict(nhl_id="2")]
        results = eligible(bios, [row] + [dict(row, **change) for change in alternatives])
        self.assertEqual(list(results), [("1", "20252026")])
        self.assertEqual(results["1", "20252026"]["age"], 22)
        self.assertEqual(results["1", "20252026"]["transition"], 0)

    def test_prior_scoring_and_age_groups(self):
        data = {}
        for i in range(20):
            for j, y in enumerate(YEARS[:2]):
                data[i, y] = dict(club="BOS", position="D", gp=50, toi=40000,
                    age=21+i+j, control=50, transition=0.1, minutes=18, rate=i if j == 0 else 20-i)
        pairs = paired_samples(data)
        members = lambda key: {p[1] for p in pairs[YEARS[1], "D", key]}
        self.assertEqual(members("youth"), {0})
        self.assertEqual(members("veterans"), set(range(10, 20)))
        self.assertEqual(members("stars"), {17, 18, 19})

    def test_no_assignment_to_partial_coach(self):
        group = {(YEARS[-1], "F", "control"):
                 [("BOS", "a", 9, 1)] + [("DAL", i, i%3, 1) for i in range(24)]}
        self.assertFalse(contrasts(group, {}))
        assigned = contrasts(group, {("BOS", YEARS[-1]): "coach"})
        self.assertEqual(assigned["coach", "control"][0][3], 2.0)
        self.assertIsNone(estimate("control", assigned["coach", "control"])[0])

    def test_repeated_player_does_not_double_effective_sample(self):
        sample = [(i, s, "DAL", .4, 1) for i in range(10) for s in YEARS[1:]]
        a = estimate("transition", sample)
        b = estimate("transition", sample[::2])
        self.assertEqual(a[:2], b[:2])
        self.assertEqual(a[1], 10)
        self.assertIsNone(estimate("stars", [sample[0], sample[1]])[0])

    def test_dialogue_requires_a_manager_source(self):
        notes = [dict(staff_id="id", topics="player_interaction", evidence_type="coach")]
        rows, _ = render({"id"}, {}, notes, {})
        self.assertIsNone(rows[0]["dialogue"])
        self.assertEqual(rows[0]["estimated_keys"], 0)
        self.assertEqual(rows[0]["player_interaction"], 77)


if __name__ == "__main__":
    unittest.main()
