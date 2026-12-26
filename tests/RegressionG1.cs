using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class RegressionG1
    {
        internal static void Require(bool ok, string issue)
        {
            if (!ok) throw new InvalidDataException(issue);
        }

        [STAThread] public static void Main()
        {
            var c = Career.New(0, 42191);
            c.SearchRegressionG1();
            c.CalendarRegressionG1();
            var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                using (var office = new Office(i => Path.Combine(dir.FullName, i + ".xml")))
                {
                    office.Show();
                    Application.DoEvents();
                    office.CheckFeedG1();
                    office.Close();
                }
            }
            finally { dir.Delete(true); }
            Console.WriteLine("OK G1: market depth and competing offers, calendar boundaries and long linked news");
        }
    }

    public partial class Career
    {
        // Reference evaluation intentionally repeats the old per-player queries.
        internal void SearchRegressionG1()
        {
            var free = Players.Where(p => !p.Retired && p.Team < 0).ToArray();
            RegressionG1.Require(free.Length > 0, "free agents");
            AgentOffers.Add(new AgentOffer { PlayerId = free[0].Id, Club = 1, Due = Day + 1, Wage = 12 });
            int checkedOffers = 0;
            foreach (int buyer in Hockey.Teams.Where(t => t != Club))
            {
                var actual = EvaluateFreeAgents(buyer, free).ToDictionary(b => b.Player);
                foreach (var p in free)
                {
                    var all = Players.Where(x => x.Team == buyer && x.Position == p.Position)
                        .OrderByDescending(x => RecruitmentValue(x, buyer)).ToArray();
                    int need = RoleSlots(p.Position);
                    bool improves = all.Length < need || (all.Length < need + 4 &&
                        RecruitmentValue(p,buyer) > RecruitmentValue(all[need-1],buyer) + 1.0);
                    int wage = ComputerWage(p,buyer,all.Count(x => x.ReturnDay <= Day),Payroll(buyer),RequestedWage(p,2,1));
                    bool expected = CanRegister(buyer,p) && improves && Cash[buyer] >= ProtectedFunds(buyer) &&
                        wage <= AiLimit41(buyer) - Payroll(buyer) && !AgentOffers.Any(o => o.PlayerId == p.Id && o.Club == buyer);
                    RegressionG1.Require(expected == actual.ContainsKey(p), "changed interest " + p.Id);
                    if (!expected) continue;
                    checkedOffers++;
                    RegressionG1.Require(actual[p].Wage == wage && actual[p].Value == RecruitmentValue(p,buyer), "bid " + p.Id);
                }
            }
            RegressionG1.Require(checkedOffers > 0, "no offers checked");
        }

        internal void CalendarRegressionG1()
        {
            int boundary = August(2027);
            foreach (int day in new[] {0, 4, 4, boundary-1, boundary, boundary+5, 1})
            {
                Games.Add(new PeriodGame { Day = day });
                foreach (int d in new[] {0,1,2,4, boundary-1, boundary, boundary+1})
                    RegressionG1.Require(MatchesOn(d).SequenceEqual(Games.Where(m => m.Day == d)), "calendar day");
                foreach (int y in new[] {2026,2027})
                    RegressionG1.Require(SeasonMatches(y).SequenceEqual(Games.Where(m => m.Day >= August(y) &&
                        m.Day < August(y+1))), "calendar season");
            }
            Games = Games.OrderBy(g => g.Day).ToList();
            RegressionG1.Require(MatchesOn(4).Count() == 2, "calendar after restore");
        }
    }

    internal partial class Office
    {
        internal void CheckFeedG1()
        {
            pages.SelectedTab=journal.FindPage26();
            foreach (string separator in new[] { " ", "\r\n\r\n" })
            {
                string news = string.Join(separator, Enumerable.Repeat(Hockey.Clubs[0], 119));
                SetLinkedText(journal, news);
                foreach (int index in new[] { 0, 1, 2, 3 })
                {
                    zoom.SelectedIndex = index;
                    Application.DoEvents();
                    var blocks = journal.Parent.Controls.OfType<LinkLabel>().ToArray();
                    RegressionG1.Require(blocks.All(b => b.Links.Count <= 30) &&
                        blocks.Sum(b => b.Links.Count) == 119 &&
                        string.Concat(blocks.Select(x => x.Text)) == news, "news text or links");
                    foreach (var block in blocks)
                        foreach (LinkLabel.Link link in block.Links)
                            RegressionG1.Require((int)link.LinkData == 0 &&
                                block.Text.Substring(link.Start,link.Length) == Hockey.Clubs[0], "link target");
                }
            }
            SetLinkedText(journal, "Короткая заметка", false);
            RegressionG1.Require(journal.Parent.Controls.Count == 1 && journal.Links.Count == 0, "obsolete news");
        }
    }
}
