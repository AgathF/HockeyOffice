"""Invariants and sanity checks for G8.1. Run from research/nhl."""
import unittest
from . import calibrate as c


class CalibrationTests(unittest.TestCase):
    def test_dates_and_age(self):
        self.assertEqual(c.age_on("2000-08-01", 2025), 25)
        self.assertEqual(c.age_on("2000-08-02", 2025), 24)
        self.assertEqual([c.band(n) for n in [22,23,26,27,30,31]],
                         ["18-22","23-26","23-26","27-30","27-30","31+"])
        with self.assertRaises(ValueError):
            c.create("1", 2026, "KHL", "D", 21, 60, 1, 5, None, None, "test")
        self.assertIsNone(c.create("1", 2025, "NHL", "F", 17, 25, 3, 10, None, None, "test"))
        self.assertIsNone(c.create("1", 2025, "AHL", "G", 22, 9, None, None, 450, .9, "test"))

    def test_pair_direction(self):
        a = c.create("1", 2023, "KHL", "F", 25, 60, 20, 40, 900, None, "test")
        b = c.create("1", 2024, "NHL", "F", 26, 60, 10, 20, 900, None, "test")
        contrasts,_ = c.fit([(a,b)]*10)
        reverse,_ = c.fit([(b,a)]*10)
        self.assertGreater(contrasts["KHL"], 0)
        self.assertAlmostEqual(contrasts["KHL"], reverse["KHL"])
        self.assertAlmostEqual(c.project(a, contrasts["KHL"]), c.project(b,0), delta=.015)
        self.assertEqual(c.dataset({("1",2023):a,("2",2024):b}), [])
        self.assertEqual(c.dataset({("1",2023):a,("1",2025):b}), [])

    def test_goalies(self):
        a = c.create("1", 2023, "AHL", "G", 23, 30, None, None, 1500, .92, "test")
        b = c.create("1", 2024, "NHL", "G", 24, 30, None, None, 1500, .90, "test")
        contrasts,_ = c.fit([(a,b)]*10)
        self.assertAlmostEqual(contrasts["AHL"], .02, delta=.001)
        self.assertAlmostEqual(c.project(a,.02), .898)
        self.assertAlmostEqual(c.weight(a,b), 1)
        self.assertEqual(c.response(a), .92)

    def test_public_inputs_and_pairs(self):
        people = c.read(c.HERE/"careers.csv")
        panel = c.read(c.HERE/"observations.csv")
        people_by_id = {r["nhl_id"]:r for r in people}
        self.assertEqual(len(people_by_id), len(people))
        keys = {(r["nhl_id"], int(r["year"])):r["league"] for r in panel}
        self.assertEqual(len(keys), len(panel))
        self.assertTrue(all(2013 <= year <= 2025 and i in people_by_id for i,year in keys))
        expected = {(i,y) for (i,y),l in keys.items() if (i,y-1) in keys and keys[i,y-1]!=l}
        pairs = c.read(c.HERE/"pairs.csv")
        self.assertEqual(expected,{(r["nhl_id"],int(r["year_to"])) for r in pairs})
        self.assertEqual(len(expected),len(pairs))
        for r in pairs:
            i,y = r["nhl_id"],int(r["year_to"])
            self.assertEqual(y-1,int(r["year_from"]))
            self.assertEqual(keys[i,y-1],r["league_from"])
            self.assertEqual(keys[i,y],r["league_to"])
            self.assertEqual(c.age_on(people_by_id[i]["birth_date"],y),int(r["age_at_transition"]))
            self.assertTrue(0 < float(r["weight"]) <= 1)
            if r["position"]=="G":
                self.assertTrue(r["sv_to"] and r["sv_from"] and not r["goals_from"])
            else:
                self.assertTrue(r["goals_to"] and r["goals_from"] and not r["sv_to"])

    def test_distributions_and_support(self):
        for r in c.read(c.HERE/"factors.csv"):
            self.assertEqual(r["estimate"]=="", r["support"]=="insufficient")
            if r["league"]=="NHL":
                self.assertEqual(float(r["estimate"]), 0 if r["group"]=="G" else 1)
        rows = [r for r in c.read(c.HERE/"distribution.csv") if r["scope"]=="season_2025"]
        for pos in c.ROLES:
            for league in ("KHL","NHL"):
                group = [r for r in rows if r["position"]==pos and r["league"]==league]
                total, = [r for r in group if r["age_group"]=="all"]
                n = sum(int(r["player_seasons"]) for r in group if r["age_group"]!="all")
                self.assertEqual(int(total["player_seasons"]),n)
                self.assertTrue(0 < int(total["above_reference"]) < n)
                self.assertTrue(1 <= float(total["p10"]) <= float(total["p50"]) <= float(total["p90"]) <= 99)


if __name__=="__main__":
    unittest.main()
