using System;
using System.Linq;

namespace HockeyOffice
{
    internal static class NhlSimulation82Checks
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("G8.2 · " + detail);
        }

        // Called by the prepared-state test immediately after the manager's
        // first regular-season game. No second date is simulated here.
        internal static void Run(Career c)
        {
            var games = c.MatchesOn(c.Day).Where(m => m.Stage == 1 && Nhl82.Is(m.Home)).ToArray();
            var managed = games.Single(m => m.Home == c.Club || m.Visitors == c.Club);
            Check(managed.Spatial && managed.FrameCount >= 720, "нет подробного матча");
            Check(games.Length == c.NhlSchedule82(c.SeasonYear).Count(f => f.Day == c.Day),
                "календарь дня не совпадает с протоколами");
            int ai = 0;
            foreach (var m in games)
            {
                string key = m.Home + "/" + m.Visitors;
                Check(m.Period == 3 && !m.Forfeit && m.Score[0] != m.Score[1], "нет результата " + key);
                Check(c.Accounts[m.Home].LastGate == c.Day, "нет расчёта кассы " + key);
                if (!c.Managed(m.Home) && !c.Managed(m.Visitors))
                {
                    Check(!m.Spatial && m.FrameCount == 0, "фоновый повтор " + key);
                    ai++;
                }
                for (int side = 0; side < 2; side++)
                {
                    var players = m.Squad.Where(p => p.Side == side && p.Played).ToArray();
                    var opposing = m.Squad.Where(p => p.Side != side && p.Goalie && p.Played).ToArray();
                    bool win = m.Score[side] > m.Score[1 - side];
                    int goals = m.Score[side] - (m.Shootout && win ? 1 : 0);
                    Check(players.Sum(p => p.Goals) == goals, "голы игроков " + key);
                    Check(players.Sum(p => p.Assists) <= 2 * goals, "передачи " + key);
                    Check(opposing.Sum(p => p.Against) + m.EmptyNetGoals[side] == goals, "пропущенные " + key);
                    Check(players.Sum(p => p.Shots) == goals + opposing.Sum(p => p.Saves), "броски в створ " + key);
                    Check(m.MatchPoints[side] == (win ? 2 : m.OvertimeSeconds > 0 ? 1 : 0), "очки " + key);
                    Check(players.Any(p => !p.Goalie && p.IceSeconds > 0), "нет игрового времени " + key);
                }
            }
            Check(ai > 0, "для проверки фона выберите день с несколькими матчами");
            Shootout();
            Console.WriteLine("NHL regular: {0}:{1}, frames {2}, compact games {3}. Scoring, gates and shootout OK.",
                managed.Score[0], managed.Score[1], managed.FrameCount, ai);
        }

        static void Shootout()
        {
            var game = new PeriodGame { Home = Nhl82.Teams[0], Away = Nhl82.Teams[1], Stage = 1,
                Rules = new State321(), OvertimeSeconds = 300 };
            foreach (int side in new[] { 0, 1 })
            {
                game.Squad.Add(new MatchPlayer { Id = "K" + side, Side = side, Goalie = true });
                for (int i = 0; i < 5; i++)
                {
                    string id = side + "-" + i;
                    game.Squad.Add(new MatchPlayer { Id = id, Side = side, Duel321 = 90 - i, Dismissed = side == 0 && i == 4 });
                    if (i < 3) game.Rules.Attempts.Add(new Attempt321 { Side = side, Series = true,
                        Shooter = id, Keeper = "K" + (1 - side), Round = i + 1 });
                }
            }
            game.BoxVisits.Add(new PenaltyVisit { Side = 0, Player = "0-3", Start = 3890, Released = 4010 });
            Check(game.Choose321(0, 3900, true, false)?.Id == "0-3", "досрочный повтор исполнителя");
            game.Shootout = true;
            game.Rules.First = 0;
            game.ResolveShootout();
            Check(game.Rules.Attempts.Last().Side == 0, "смена очерёдности после трёх раундов");
            Check(game.Choose321(0, 3900, true, false)?.Id == "0-0", "второй круг буллитов");
        }
    }
}
