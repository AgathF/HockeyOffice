from unittest import TestCase
from . import adjacent, estimate, load, same_season


class Checks(TestCase):
    @classmethod
    def setUpClass(cls):
        cls.rows = load()
        cls.by_key = {(r["panel"], r["reference"], r["comparison"], r["subgroup"], r["metric"]): r
                      for r in cls.rows}

    def test_population(self):
        same = list(same_season())
        direct = list(adjacent())
        self.assertEqual(len({x[0] for x in same}), 89)
        self.assertEqual(len(direct), 81)
        self.assertEqual(len({x[0] for x in direct}), 59)
        self.assertEqual(len(self.rows), len(self.by_key))
        self.assertTrue(all(r["max_season"] <= 2025 for r in self.rows))
        self.assertFalse(any({r["reference"], r["comparison"]} == {"VHL", "NHL"} for r in self.rows))
        self.assertEqual(self.by_key["same", "VHL", "KHL", "S", "toi"]["players"], 54)
        self.assertEqual(self.by_key["adjacent", "KHL", "NHL", "S", "toi"]["players"], 23)

    def test_decomposition(self):
        for (*keys, metric), row in self.by_key.items():
            if metric == "ppg_with_toi":
                usage = self.by_key[(*keys, "ppg_usage")]["delta"]
                rate = self.by_key[(*keys, "ppg_rate")]["delta"]
                self.assertAlmostEqual(row["delta"], usage + rate, delta=0.000003)
        self.assertLess(self.by_key["adjacent", "KHL", "NHL", "S", "toi"]["delta"], -3)
        self.assertLess(self.by_key["same", "VHL", "KHL", "S", "toi"]["delta"], -5)

    def test_player_weight_and_uncertainty(self):
        samples = [("a", 9, 1, 2022, 2023), ("a", 1, 1, 2023, 2024), ("b", 1, 1, 2022, 2023)]
        self.assertEqual(estimate(samples)["delta"], 3.0)
        for row in self.rows:
            self.assertLessEqual(row["effective_n"], row["players"])
            self.assertLessEqual(row["players"], row["pairs"])
            if row["support"] == "limited":
                self.assertIsNone(row["lower95"])
                self.assertIsNone(row["upper95"])
            else:
                self.assertLessEqual(row["lower95"], row["delta"])
                self.assertGreaterEqual(row["upper95"], row["delta"])

    def test_prospects(self):
        from .prospects import load as prospects, candidates
        people = candidates()
        obs = prospects()
        index = {x["id"]: x for x in obs}
        self.assertEqual(len(obs), len(index))
        self.assertEqual((len(people), len(obs)), (823, 724))
        first = {"nhl"+k for k, v in people.items() if int(v["overall"]) <= 32}
        self.assertEqual(len(first), 80)
        self.assertTrue(first <= index.keys())
        self.assertEqual(sum("goals" in x for x in obs), 647)
        self.assertEqual(sum("seconds" in x for x in obs), 77)
        self.assertEqual(sum("savePct" in x for x in obs), 75)
        self.assertNotIn("savePct", index["nhl8485018"])
        self.assertNotIn("gaa", index["nhl8485018"])
        self.assertEqual(index["nhl8485560"]["savePct"], .942)
        self.assertEqual([index["nhl8486067"][k] for k in ("gp","goals","assists")], [35,15,36])
        for row in obs:
            self.assertLessEqual(row["season"], 2025)
            self.assertLess(row["published"], "2026-08-01")
            self.assertNotEqual(row["observedLeague"], "NHL")
            self.assertGreater(row["gp"], 0)
            self.assertNotIn("saves", row)
            self.assertNotIn("shots", row)
