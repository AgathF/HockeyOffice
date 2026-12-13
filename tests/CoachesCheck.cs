using System;
using System.Linq;
using HockeyOffice;

internal static class TestCoaches
{
    public static void Main()
    {
        Career.New(0).RunCoachChecks41();
    }
}

namespace HockeyOffice
{
    public partial class Career
    {
        private static void CoachCheck41(bool ok, string detail)
        {
            if (!ok) throw new Exception(detail);
        }

        internal void RunCoachChecks41()
        {
            var junior = Farm.First(p => p.Team == 0 && p.Position == "Вратарь");
            junior.Ceiling = 95;
            junior.BirthYear = SeasonYear - 20;
            junior.Overall = 72;
            junior.Attributes = Enumerable.Repeat(72, 6).ToArray();
            junior.TrainingFocus = 3;
            CoachCheck41(Math.Abs(CoachDevelopment(-1, junior)-70.0)<1e-8, "independent club rating");
            junior.Team = -1;
            FarmGrowth(junior, 10, true);
            CoachCheck41(junior.MinutesCredit > 0, "independent team development");
            junior.Team = Club;
            junior.MinutesCredit = 0;
            var goalie = StaffDeals.Single(d => d.Club == Club && d.Role == 3);
            goalie.Name = Candidates.First(c => c.Role == 3 && c.Profile == 0 && !c.Name.Contains(" · ")).Name;
            double matching = CoachDevelopment(0, junior);
            string forecast = StaffImpact41(junior);
            CoachCheck41(forecast.Contains("контроль отскока"), "goalie specialty missing");
            var forward = Players.First(p => p.Team == Club && p.Position == "Нападающий");
            double forwardMark = CoachDevelopment(0, forward);
            goalie.Name = Candidates.First(c => c.Role == 3 && c.Profile == 1 && !c.Name.Contains(" · ")).Name;
            double other = CoachDevelopment(0, junior);
            CoachCheck41(matching > other && matching - other < 2, "individual fit");
            CoachCheck41(Math.Abs(CoachDevelopment(0, forward) - forwardMark) < 1e-8, "wrong position affected");
            Staff[Club].Goalkeeping = Staff[Club].Psychology = 50;
            var low = StyleLearning(0);
            FarmGrowth(junior, 0, true);
            CoachCheck41(junior.MinutesCredit == 0, "bench growth");
            FarmGrowth(junior, 60, true);
            double credit = junior.MinutesCredit;
            Staff[Club].Goalkeeping = Staff[Club].Psychology = 95;
            FarmGrowth(junior, 60, true);
            CoachCheck41(junior.MinutesCredit > credit * 2 && StyleLearning(0) > low, "farm speed and adaptation");
            var setup = TeachingStaff41(Club);
            int switched = 0;
            int day = Day;
            for (int i = 0; i < 1000; i++)
            {
                Day = i;
                if (CoachedSkill41(setup, junior, 2, SeasonYear) == 4) switched++;
                CoachCheck41(CoachedSkill41(setup, junior, 3, SeasonYear) == 3, "personal plan bypassed");
            }
            Day = day;
            CoachCheck41(switched > 65 && switched < 260, "specialist choice frequency");
            junior.Attributes[4] = 92;
            CoachCheck41(AlumniProfile41(junior) == 1, "graduate specialization");
            var psych = StaffDeals.Single(d => d.Club == Club && d.Role == 4);
            psych.Name = Candidates.First(c => c.Role == 4 && c.Profile == 0 && !c.Name.Contains(" · ")).Name;
            double learning = StyleLearning(Club);
            double loss = MoraleLossFactor(Club);
            psych.Name = Candidates.First(c => c.Role == 4 && c.Profile == 1 && !c.Name.Contains(" · ")).Name;
            CoachCheck41(StyleLearning(Club) < learning && MoraleLossFactor(Club) < loss, "psychologist profiles");
            Console.WriteLine("OK. Development {0:F2} vs {1:F2}, specialist choices {2}/1000.", matching, other, switched);
        }
    }
}
