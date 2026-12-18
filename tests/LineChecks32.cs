using System;
using System.IO;
using System.Linq;
using System.Text;
using HockeyOffice;
using static OpeningTrial;

internal static class LineChecks32
{
    private static string[] Group(MatchSelection s, bool defence, int n)
    {
        int width = defence ? 2 : 3;
        return (defence ? s.Defenders : s.Forwards).Skip((n - 1) * width).Take(width).Select(p => p.Id).ToArray();
    }

    private static void AllTeams(string control)
    {
        var baseline = File.ReadAllLines(control);
        int checks = 0, trials = 0;
        foreach (int team in Hockey.Teams)
        {
            var c = Career.New(team, 42191);
            string start = Digest(c);
            var s = c.ClubSelection();
            foreach (bool d in new[] { false, true })
            {
                for (int n = 1; n <= (d ? 3 : 4); n++)
                {
                    var ids = Group(s, d, n);
                    var current = LineAdvice32.Review(c, s, d, n, ids);
                    Require(current != null && current.Ids.SequenceEqual(ids), "wrong initial proposal");
                    for (int mask = 0; mask < (1 << ids.Length); mask++)
                    {
                        bool[] pins = ids.Select((x, i) => (mask & (1 << i)) != 0).ToArray();
                        var pick = LineAdvice32.Review(c, s, d, n, ids, pins);
                        int free = pins.Count(x => !x);
                        Require(pick.Trials == (free == 3 ? 6 : free == 2 ? 2 : 1), "permutation count");
                        Require(pick.Ids.OrderBy(x => x).SequenceEqual(ids.OrderBy(x => x)) &&
                            pins.Select((fixedSlot, i) => !fixedSlot || ids[i] == pick.Ids[i]).All(x => x), "lost partner/pin");
                        Require(pick.Chemistry == current.Chemistry, "chemistry moved");
                        Require(LineAdvice32.Review(c, s, d, n, pick.Ids, pins).Ids.SequenceEqual(pick.Ids), "unstable pick");
                        checks++;
                        trials += pick.Trials;
                    }
                }
            }
            Require(Digest(c) == start && c.ForwardLine == null && c.DefencePair == null, "preview changed career " + team);
            Require(baseline[team + 1] == LineControl32.Row(c), "roster or game drift " + team);
        }
        Require(baseline.Length == 23, "missing reference team");
        Console.WriteLine("PASS 22 clubs / 154 units, {0} pin masks, {1} permutations, identical full state / squads / packed games", checks, trials);
    }

    private static void Examples(string file)
    {
        using (var csv = new StreamWriter(file, false, new UTF8Encoding(true)))
        {
            csv.WriteLine("Клуб;Группа;Вариант;Место;Хоккеист;Хват;Освоение;Позиции;Задача;Сравнение");
            foreach (int team in new[] { 0, 1 })
            {
                var c = Career.New(team, 42191);
                var squad = c.ClubSelection();
                foreach (bool d in new[] { false, true })
                {
                    int n = 1;
                    var ids = Group(squad, d, n);
                    var before = LineAdvice32.Review(c, squad, d, n, ids);
                    var after = LineAdvice32.Review(c, squad, d, n, ids.Reverse().ToArray());
                    var best = LineAdvice32.Review(c, squad, d, n, ids, new bool[ids.Length]);
                    foreach (var a in new[] { before, after, best })
                        for (int i = 0; i < ids.Length; i++)
                        {
                            var f = a.Fits[i];
                            csv.WriteLine(string.Join(";", Hockey.Clubs[team], Career.CombinationName(d, n),
                                a == before ? "Тренер" : a == after ? "Обмен краёв" : "Подбор", f.Place, f.Name,
                                f.Hand, f.Suitability, f.Positions, f.Job, a.Delta(before)));
                        }
                }
            }
        }
    }

    private static void Projection()
    {
        var c = Career.New(0, 42191);
        var s = c.ClubSelection();
        var ids = Group(s, true, 1);
        var p = s.Defenders[0];
        var q = s.Defenders[1];
        p.Profile31.Map = q.Profile31.Map = "???11?";
        p.Profile31.Shoots = q.Profile31.Shoots = "L";
        p.Attributes = Enumerable.Repeat(76, 6).ToArray();
        q.Attributes = Enumerable.Repeat(76, 6).ToArray();
        var pins = new bool[2];
        var review = new Func<LineAdvice32>(() => LineAdvice32.Review(c, s, true, 1, ids, pins));
        var both = review();
        Require(both.Ids.SequenceEqual(ids) && both.Fits.All(f => f.Hand.Contains("левый") &&
            f.Positions.Contains("ЛЗ / ПЗ")), "left grips on both sides");
        Require(LineAdvice32.Review(c, s, true, 1, ids.Reverse().ToArray(), pins).Ids.SequenceEqual(ids.Reverse()), "tie");
        q.Profile31.Shoots = "R";
        Require(review().Ids.SequenceEqual(ids), "hand bonus");
        p.Attributes[2] = 75; q.Attributes[2] = 76;
        Require(c.Skill(p, 2) == c.Skill(q, 2) && review().Ids.SequenceEqual(ids), "hidden precision " + c.Skill(p,2) + "/" + c.Skill(q,2));
        p.Attributes[2] = 50;
        Require(review().Ids.SequenceEqual(ids.Reverse()), "visible task comparison");
        p.Profile31.Map = "???30?";
        q.Profile31.Map = "???03?";
        Require(review().Ids.SequenceEqual(ids), "explicit bad slot");
        p.Profile31.Map = q.Profile31.Map = "???1??";
        Require(review().Fits.Count(f => f.Level == -1) == 1, "two left defenders");
        var bond = c.Bond(p.Id, q.Id, true);
        bond.Value = 7;
        Require(review().Chemistry.Contains("57/100"), "relationship");
        p.Profile31.Map = "??????";
        p.Profile31.Shoots = null;
        p.Id = "synthetic-no-record";
        ids[0] = p.Id;
        var unknown = review().Fits.Single(f => f.Name == p.Name);
        Require(unknown.Hand.Contains("нет данных") && unknown.Estimate && unknown.Positions.Contains("ЛЗ / ПЗ"), "unknown side");
        p.Profile31.Shoots = "R";
        Require(review().Fits.Single(f => f.Name == p.Name).Positions == unknown.Positions, "inferred from grip");
        p.Profile31 = null;
        Require(review().Fits.Single(f => f.Name == p.Name).Level == -1, "missing profile");
        var visitor = c.Players.First(x => x.Team == 1 && x.Position == "Защитник");
        Require(LineAdvice32.Review(c, s, true, 1, new[] { ids[0], visitor.Id }) == null, "visitor");
        bool blocked = false;
        try { new LineFit32(c, visitor, true, 1, 0); } catch (ArgumentException) { blocked = true; }
        Require(blocked, "private projection");
        Console.WriteLine("PASS ties / visible bands / role / two L grips / two LD / utility / unknown / 0 / chemistry / privacy");
    }

    private static void Deployment(Career c, int side, int number)
    {
        int a = c.Club, b = 1 - a;
        int home = side == 0 ? a : b, away = side == 0 ? b : a;
        var match = c.CreateMatch(home, away, new[] { c.SystemFor(home), c.SystemFor(away) }, new Player[2], true, 42191);
        var skaters = match.Squad.Where(p => p.Side == side && !p.Goalie).ToArray();
        var rotation = new ShiftRotation(skaters, match.BenchProfile[side], match.Systems[side],
            match.BenchSkill[side], match.Flexibility[side]);
        var first = rotation.OnIce(0, 0, 0, null);
        Require(first.Length == 5 && first.Distinct().Count() == 5, "invalid five");
        var expected = new[] { false, true }.SelectMany(d => {
            var ids = c.CurrentAgreement(d).Ids;
            Require(Group(c.ClubSelection(), d, number).SequenceEqual(ids), "not in squad");
            return side == 0 ? ids : ids.Reverse();
        }).ToArray();
        Require(first.Select(x => x.Id).SequenceEqual(expected), "wrong opening shift " + a + "/" + side);
        while (match.NextPeriod()) {}
        int offset = 12 + side * 18;
        Func<int, int, string> at = (frame, i) => {
            int k = match.FrameValue(frame, offset + 3 * i);
            return k == 255 ? "" : match.Squad[k].Id;
        };
        Func<int, int, int> y = (frame, i) => match.FrameValue(frame, offset + 3 * i + 2);
        Require(Enumerable.Range(0, 5).Select(i => at(0, i)).SequenceEqual(expected), "actual first frame");
        Require(y(0, 3) < y(0, 4), "defender lane");
        for (int period = 0; period < 3; period++)
        {
            var frames = Enumerable.Range(240 * period, 240);
            // RinkBoard reflects X only. The normalized Y lanes stay fixed.
            Require(frames.Any(t => at(t, 3) == expected[3] && at(t, 4) == expected[4] && y(t, 3) < y(t, 4)),
                "defenders missing in period " + period);
            Require(frames.Any(t => at(t, 0) == expected[0] && at(t, 1) == expected[1] && at(t, 2) == expected[2] &&
                y(t, 0) < y(t, 1) && y(t, 1) < y(t, 2)), "attack lanes in period " + period);
        }
        Console.WriteLine("PASS club {0}, side {1}, group {2}, roster / rotation / actual frame / lanes across periods 1-3", a, side, number);
    }

    private static void EveryShift()
    {
        int count = 0;
        foreach (int team in new[] { 0, 1 })
        {
            var c = Career.New(team, 42191);
            foreach (bool d in new[] { false, true })
            for (int n = 1; n <= (d ? 3 : 4); n++)
            {
                var ids = Group(c.ClubSelection(), d, n).Reverse().ToArray();
                var result = c.ProposeLine(d, n, ids);
                Require(c.CurrentAgreement(d)?.Accepted == true, result);
                foreach (int side in new[] { 0, 1 })
                {
                    int h = side == 0 ? team : 1 - team;
                    var m = c.CreateMatch(h, 1-h, new[] { c.SystemFor(h), c.SystemFor(1-h) }, new Player[2], true, 42191);
                    var skaters = m.Squad.Where(p => p.Side == side && !p.Goalie).ToArray();
                    var rotation = new ShiftRotation(skaters, m.BenchProfile[side], m.Systems[side], m.BenchSkill[side], m.Flexibility[side]);
                    var unit = side == 0 ? ids : ids.Reverse().ToArray();
                    Require(Enumerable.Range(0, 8).Any(i => rotation.OnIce(i * 45, 0, 0, null)
                        .Where(p => p.Defender == d).Select(p => p.Id).SequenceEqual(unit)), "shift " + n);
                    m.NextPeriod();
                    Require(Enumerable.Range(0, 8).Any(i => unit.Select((id, k) => {
                        int slot = m.FrameValue(9 * i, 12 + side * 18 + (k + (d ? 3 : 0)) * 3);
                        return slot < m.Squad.Count && m.Squad[slot].Id == id;
                    }).All(x => x)), "live shift " + team + "/" + side + "/" + d + "/" + n);
                    count++;
                }
                c.WithdrawLine(d);
            }
        }
        Console.WriteLine("PASS {0} accepted substitutions at actual shift boundaries, all group numbers home and away", count);
    }

    private static void Agreement(int team, string dir)
    {
        var c = Career.New(team, 42191);
        int n = c.HeadProfile(team) == 1 ? 2 : 1;
        var s = c.ClubSelection();
        foreach (bool d in new[] { team == 1, team != 1 })
        {
            var ids = Group(s, d, n).Reverse().ToArray();
            string response = c.ProposeLine(d, n, ids);
            Require(c.CurrentAgreement(d)?.Accepted == true, "not accepted " + team + " " + response);
            Require(c.CurrentAgreement(d).Priority == (d == (team == 1) ? 0 : 1), "priority");
        }
        var path = Path.Combine(dir, team + ".xml");
        Saves.Write(c, path);
        var loaded = Saves.Read(path);
        foreach (bool d in new[] { false, true })
        {
            var plan = loaded.CurrentAgreement(d);
            Require(plan.Accepted && plan.Until == 7 && plan.Priority == c.CurrentAgreement(d).Priority &&
                plan.Ids.SequenceEqual(c.CurrentAgreement(d).Ids), "saved plan");
        }
        Deployment(loaded, 0, n);
        Deployment(loaded, 1, n);
        string digest = Digest(loaded);
        LineAdvice32.Review(loaded, loaded.ClubSelection(), false, n, loaded.ForwardLine.Ids, new bool[3]);
        Require(Digest(loaded) == digest, "changed active plan");
        loaded.Advance();
        Require(loaded.Day == 1 && loaded.CurrentAgreement(false) != null && loaded.CurrentAgreement(true) != null,
            "after advancing");
        loaded.Day = 6;
        Require(loaded.CurrentAgreement(true) != null && loaded.CurrentAgreement(false) != null, "early expiration");
        loaded.Day = 7;
        Require(loaded.CurrentAgreement(true) == null && loaded.CurrentAgreement(false) == null, "expired");
        var p = c.FindPro(c.ForwardLine.Ids[0]);
        p.ReturnDay = 2;
        Require(c.LineStatus(false, c.ClubSelection()).Contains("восстанавливается") &&
            !c.ClubSelection().All.Contains(p), "injury");
        p.ReturnDay = 0;
        Require(Group(c.ClubSelection(), false, n).Contains(p.Id), "return");
        c.MovePlayer(p, 1 - team);
        Require(c.LineStatus(false, c.ClubSelection()).Contains("выбыл") && !c.ClubSelection().All.Contains(p), "transfer");
        c = Saves.Read(path);
        var coach = Career.Candidates.First(x => x.Role == 0 && x.Native == 1 - team);
        c.Cash[team] = 100000;
        string old = c.HeadName(team);
        c.TransferStaff(coach, 1 - team, Career.FeeMax232 + 1, Math.Max(1, coach.Price));
        Require(c.HeadName(team) == old, "reject excessive compensation");
        string result = c.TransferStaff(coach, 1 - team, Career.FeeMax232, Math.Max(1, coach.Price));
        Require(c.HeadName(team) != old && c.ForwardLine == null && c.DefencePair == null, "staff replacement " + result);
        Console.WriteLine("PASS day / save / order / expiry / injury / return / transfer / coach {0}", team);
    }

    private static void Limits(bool defenceFirst)
    {
        var c = Career.New(0, 42191);
        // Controlled depth. Three protected imports, two reserves and a fourth
        // automatic import promoted later. No changes to the quota code.
        var pool = c.Players.Where(p => p.Team >= 0 && !p.InSystem && !p.Retired).ToArray();
        Func<string, bool, int, Player[]> take = (pos, foreign, count) =>
            pool.Where(p => p.Position == pos && c.IsForeign(p) == foreign).Take(count).ToArray();
        var domesticF = take("Нападающий", false, 9);
        var domesticD = take("Защитник", false, 5);
        var imports = take("Нападающий", true, 4);
        var defence = take("Защитник", true, 2);
        var extra = take("Защитник", false, 6).Last();
        var candidates = domesticF.Concat(domesticD).Concat(imports).Concat(defence).Concat(new[] { extra })
            .Concat(take("Вратарь", false, 2)).ToArray();
        foreach (var p in pool.Where(p => p.Team == 0)) p.Team = -1;
        foreach (var p in candidates)
        {
            p.Team = 0;
            p.ReturnDay = 0;
            p.Overall = 80;
            p.Attributes = Enumerable.Repeat(80, 6).ToArray();
            p.Fatigue = 0;
            p.Morale = 50;
            p.Familiarity[c.Style] = 65;
        }
        foreach (var p in imports.Take(3)) p.Overall = 98;
        imports[3].Overall = defence[1].Overall = 72;
        defence[0].ReturnDay = 1;
        var s = c.ClubSelection();
        Require(s.All.Count(c.IsForeign) == 3 && !s.All.Contains(imports[3]) && !s.All.Contains(defence[1]), "initial imports");
        foreach (bool d in new[] { defenceFirst, !defenceFirst })
        {
            int number = d ? 3 : 4;
            var ids = Group(s, d, number);
            ids[0] = d ? defence[1].Id : imports[3].Id;
            string result = c.ProposeLine(d, number, ids);
            Require(c.CurrentAgreement(d)?.Accepted == true, "import plan " + result);
        }
        Require(c.ClubSelection().All.Count(c.IsForeign) == 5, "two reserves");
        defence[0].Overall = 99;
        defence[0].ReturnDay = 0;
        s = c.ClubSelection();
        Require(s.All.Count(c.IsForeign) == 5 && s.All.Distinct().Count() == 20 &&
            s.All.Contains(defenceFirst ? defence[1] : imports[3]) && !s.All.Contains(defenceFirst ? imports[3] : defence[1]) &&
            c.LineStatus(!defenceFirst, s).Contains("легионеров"), "earlier priority");
        c.WithdrawLine(!defenceFirst);
        var invalid = Group(s, !defenceFirst, defenceFirst ? 4 : 3);
        invalid[0] = defenceFirst ? imports[3].Id : defence[1].Id;
        Require(c.ProposeLine(!defenceFirst, defenceFirst ? 4 : 3, invalid).Contains("легионеров") &&
            c.CurrentAgreement(!defenceFirst) == null, "quota consumed discussion");
        c.WithdrawLine(defenceFirst);
        foreach (var p in candidates.Where(x => x.Position == "Защитник").Skip(1)) p.ReturnDay = 1;
        var shortRoster = c.ClubSelection();
        Require(shortRoster.Defenders.Length == 1 && shortRoster.All.Distinct().Count() == shortRoster.All.Count(), "short unit");
        Require(c.ProposeLine(true, 3, new[] { domesticD[0].Id, domesticD[1].Id }).Contains("восстанавливается"), "injury validation");
        domesticD[1].ReturnDay = 0;
        Require(c.ProposeLine(true, 3, new[] { domesticD[0].Id, domesticD[1].Id }).Contains("не хватает") &&
            c.CurrentAgreement(true) == null, "incomplete group");
        Console.WriteLine("PASS quota conflict, first plan protected, no duplicates, shortage, defence first=" + defenceFirst);
    }

    [STAThread] public static void Main(string[] args)
    {
        string dir = Directory.CreateDirectory(args[0]).FullName;
        try
        {
            AllTeams(args[1]);
            var c = Career.New(0, 42191);
            Require(OpeningControl.Match(c) == File.ReadAllLines(args[2])[1], "Opening v2 control");
            Console.WriteLine("PASS 42191 / 2:1 / 742 frames / packed protocol identical");
            if (args.Length > 3)
                foreach (string mode in new[] { "none", "strict", "archive" })
                {
                    var legacy = Saves.Read(Path.Combine(args[3], mode + ".xml"));
                    string hash = mode == "none" ? null : mode == "strict" ? Career.Dated31 : Career.Archive31;
                    Require(legacy.OpeningHash31 == hash, "legacy mode");
                    var s = legacy.ClubSelection();
                    Require(LineAdvice32.Review(legacy, s, false, 1, Group(s, false, 1), new bool[3]) != null, "legacy advice");
                    legacy.Advance();
                    string path = Path.Combine(dir, mode + ".xml");
                    Saves.Write(legacy, path);
                    Require(Saves.Read(path).OpeningHash31 == hash && legacy.Day == 1, "legacy save");
                    Console.WriteLine("PASS previous build / advice / day / reload " + mode);
                }
            Examples(Path.Combine(dir, "examples.csv"));
            Projection();
            EveryShift();
            Agreement(0, dir);
            Agreement(1, dir);
            Limits(false);
            Limits(true);
            Console.WriteLine("PASS Lines 0.41.6");
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
    }
}
