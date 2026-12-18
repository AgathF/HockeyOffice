"""Synthetic import tests. Never used as player facts."""
from pathlib import Path
import tempfile
import unittest

from .base import LOCAL, keys, read
from .export import write


class ExportTest(unittest.TestCase):
    def setUp(self):
        def sample(pid, league, pos):
            return {"id": pid, "position": pos, "league": league, "hand": "L",
                    "G" if pos == "G" else "LD" if pos == "D" else "C": 1,
                    "skills": {k: (72, "E", .20) for k in keys()[pos=="G"]}}
        self.data = [sample("aim", "KHL", "F"), sample("sam", "KHL", "G"),
                     sample("vhl40196", "VHL", "G"), sample("sim100168", "KHL", "F"),
                     sample("sim100041", "KHL", "G"), sample("nhl000", "NHL", "D")]

    def test_routes(self):
        fixture = LOCAL / "fixture"
        self.data[0].pop("C")
        self.data[0]["positionFit"] = "?2????"
        result = write(fixture, self.data)
        self.assertEqual(result["archive_players"], 4)
        self.assertEqual(result["external_players"], 2)
        rows = {r["player_id"]: r for r in read(fixture / "archive/position-fit.csv")}
        self.assertEqual(rows["sim100168"]["shoots"], "")
        self.assertEqual(rows["sam"]["catches"], "L")
        self.assertEqual(rows["aim"]["C"], "2")
        self.assertEqual(rows["sam"]["shoots"], "")
        self.assertNotIn("sim100041", rows)
        self.assertEqual(len(read(fixture / "archive/skills-start.csv")), 2*34+2*24)
        self.assertEqual(len(read(fixture / "archive/sources.csv")), 2*34+2*24)

    def test_reject(self):
        LOCAL.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=LOCAL) as tmp:
            with self.assertRaises(ValueError):
                write(Path(tmp), self.data + [self.data[0]])
            self.data[1]["LW"] = 2
            with self.assertRaises(ValueError):
                write(Path(tmp), self.data)
            self.data[0]["skills"]["passing"] = (100, "A", .9)
            with self.assertRaises(ValueError):
                write(Path(tmp), self.data[:1])


if __name__ == "__main__":
    unittest.main()
