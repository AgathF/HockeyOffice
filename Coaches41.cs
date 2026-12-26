using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class StaffCandidate
    {
        // Keep the market's static candidate immutable across careers and clubs.
        internal StaffCandidate ActingHeadV2()
        {
            var head=(StaffCandidate)MemberwiseClone();
            head.Role=0;
            return head;
        }
    }

    public partial class Career
    {
        // Specialties are game parameters. An alumnus carries his strongest positional
        // skill into coaching. Existing contracts keep their saved profile.
        private static int AlumniProfile41(Player p)
        {
            if (p.Position == "Вратарь") return p.Attributes[4] > p.Attributes[3] ? 1 : 0;
            if (p.Position == "Защитник") return p.Attributes[5] > p.Attributes[4] ? 1 : 0;
            return p.Attributes[2] > p.Attributes[1] ? 1 : 0;
        }

        private static int SpecialtySkill41(StaffCandidate c)
        {
            if (c == null || c.Name.Contains(" · ")) return -1;
            switch (c.Role)
            {
                case 1: return c.Profile == 0 ? 1 : 2;
                case 2: return c.Profile == 0 ? 4 : 5;
                case 3: return c.Profile == 0 ? 3 : 4;
                default: return -1;
            }
        }

        private static int Preferred41(StaffCandidate c)
        {
            CoachCard card = CoachCard.Find(c.Name);
            return card != null ? card.Preferred : (c.Profile == 0 ? 0 : 1);
        }

        internal static string Specialty41(StaffCandidate c)
        {
            if (c == null || (c.Role != 5 && c.Name.Contains(" · "))) return "Общая подготовка";
            if (c.Role == 0) return Hockey.Styles[Preferred41(c)];
            if (c.Role == 4) return c.Profile == 0 ? "Адаптация" : "Устойчивость";
            if (c.Role == 5) return "Финансы";
            int index = SpecialtySkill41(c);
            if (index < 0) return "Общая подготовка";
            return (c.Role == 3 ? Hockey.GoalieSkills : Hockey.Skills)[index];
        }

        private static class StaffLookup41
        {
            internal static readonly Dictionary<string, StaffCandidate> ByName = Candidates
                .GroupBy(c => c.Name).ToDictionary(g => g.Key, g => g.First());
        }

        private StaffCandidate NamedStaff41(string name)
        {
            if(Promoted18.Count>0)
            {
                var promoted=Promoted18.Find(x=>x.Name==name);
                if(promoted!=null)return promoted;
            }
            StaffCandidate c;
            if (StaffLookup41.ByName.TryGetValue(name, out c)) return c;
            return Graduates.Find(g => g.Name == name && g.ReadyYear <= SeasonYear);
        }

        private StaffCandidate StaffAtPostV2(StaffContract deal)
        {
            var candidate=NamedStaff41(deal.Name);
            return deal.Role==0 && (candidate?.Role==1 || candidate?.Role==2)
                ? candidate.ActingHeadV2() : candidate;
        }

        private StaffCandidate CurrentStaff41(int team, int role)
        {
            foreach (var d in StaffDeals)
                if (d.Club == team && d.Role == role && d.Until > Day) return StaffAtPostV2(d);
            return null;
        }

        private struct Teaching41
        {
            internal double Head;
            internal int Power, Kill, Goalie;
            internal int Psych;
            internal ClubStaff Ratings;
        }

        // Resolve the staff once for an entire practice session. This is intentionally
        // short-lived so that hiring, expiry and changes of system apply immediately.
        private Teaching41 TeachingStaff41(int team)
        {
            if (Staff == null || team < 0 || team >= Staff.Length || Staff[team] == null)
                return new Teaching41 {
                    Ratings = new ClubStaff { PowerPlay = 70, PenaltyKill = 70, Goalkeeping = 70, Psychology = 70 },
                    Head = 70, Power = -1, Kill = -1, Goalie = -1, Psych = -1
                };
            StaffCandidate head = null;
            var t = new Teaching41 { Ratings = Staff[team], Power = -1, Kill = -1, Goalie = -1, Psych = -1 };
            foreach (var deal in StaffDeals)
            {
                if (deal.Club != team || deal.Until <= Day || deal.Role > 4) continue;
                var c = StaffAtPostV2(deal);
                if (c == null || deal.Role != 0 && c.Name.Contains(" · ")) continue;
                switch (deal.Role)
                {
                    case 0: head = c; break;
                    case 1: t.Power = SpecialtySkill41(c); break;
                    case 2: t.Kill = SpecialtySkill41(c); break;
                    case 3: t.Goalie = SpecialtySkill41(c); break;
                    case 4: t.Psych = c.Profile; break;
                }
            }
            var card = head == null ? null : CoachCard.Find(head.Name);
            t.Head = card != null ? card.Youth + ChangeOf(head.Name) : head != null ? Grade(head) : 67;
            if (head != null && team == Club && Preferred41(head) != Style)
                t.Head -= Measurements.Bound((head.StyleRating(Preferred41(head)) - head.StyleRating(Style)) * 0.18, 0, 3.5);
            return t;
        }

        private static double PowerShare41(Player p)
        {
            // A puck-moving defenceman gets more time with the power-play coach.
            // A checking forward benefits more from the penalty-kill coach.
            var a = p.Attributes;
            double balance = (a[1] + a[2] - a[4] - a[5]) * 0.5;
            double focus = p.TrainingFocus == 1 || p.TrainingFocus == 2 ? 0.10 :
                p.TrainingFocus == 4 || p.TrainingFocus == 5 ? -0.10 : 0;
            return Measurements.Bound((p.Position == "Защитник" ? 0.25 : 0.78)
                + Measurements.Bound(balance * 0.009, -0.13, 0.13) + focus, 0.12, 0.90);
        }

        private static double IndividualFit41(Player p, int skill)
        {
            if (skill < 0) return 0;
            // Help with a weak area and a matching individual training plan.
            return Measurements.Bound((p.Overall - p.Attributes[skill]) * 0.20, -1.5, 1.5)
                + (p.TrainingFocus == skill ? 3.5 : 0.0);
        }

        private double TeachingGrade41(Teaching41 staff, Player p)
        {
            ClubStaff s = staff.Ratings;
            double specialist;
            if (p.Position == "Вратарь")
                specialist = s.Goalkeeping + IndividualFit41(p, staff.Goalie);
            else
            {
                double share = PowerShare41(p);
                specialist = share * (s.PowerPlay + IndividualFit41(p, staff.Power))
                    + (1 - share) * (s.PenaltyKill + IndividualFit41(p, staff.Kill));
            }
            double support = s.Psychology;
            if (staff.Psych == 0 && p.AgeIn(SeasonYear) <= 21) support += 2.5;
            if (staff.Psych == 1 && p.Morale < 45) support += 2.5;
            return Measurements.Bound(0.39 * staff.Head + 0.41 * specialist + 0.20 * support, 0, 100);
        }

        private double PracticeSpeed41(Teaching41 staff, Player p)
        {
            return p.AgeIn(SeasonYear) > 25 ? 1.0 :
                Measurements.Bound(1 + 0.018 * (TeachingGrade41(staff, p) - 75), 0.60, 1.42);
        }

        private static double FarmSpeed41(double score)
        {
            return Measurements.Bound(0.96 + (score - 74) * 0.021, 0.52, 1.50);
        }

        private static int SpecialtyFor41(Teaching41 staff, Player p)
        {
            if (p.Position == "Вратарь") return staff.Goalie;
            if (p.TrainingFocus == 1 || p.TrainingFocus == 2) return staff.Power;
            if (p.TrainingFocus == 4 || p.TrainingFocus == 5) return staff.Kill;
            return PowerShare41(p) >= 0.5 ? staff.Power : staff.Kill;
        }

        private int CoachedSkill41(Teaching41 staff, Player p, int fallback, int year)
        {
            if (p.TrainingFocus == fallback || p.AgeIn(SeasonYear) > 26) return fallback;
            int skill = SpecialtyFor41(staff, p);
            if (skill < 0 || (!p.Uses343 && p.Attributes[skill] >= Math.Min(99, p.Ceiling + 3)) ||
                !p.CanTrainSkill(year, skill)) return fallback;
            // Reallocate part of the existing improvement chance, never grant extra points.
            // A separate deterministic roll keeps the match and injury sequences intact.
            double chance = Measurements.Bound(0.15 + 0.003 * (TeachingGrade41(staff, p) - 75), 0.06, 0.22);
            int roll = Health.Risk(p.Id + "/skill/" + Day) - 15; // Risk returns 15..85
            return roll < Math.Round(chance * 71) ? skill : fallback;
        }

        private double LearningBonus41(int team)
        {
            var c = CurrentStaff41(team, 4);
            return c != null && c.Profile == 0 && !c.Name.Contains(" · ") ? 0.025 : 0.0;
        }

        private double ResilienceBonus41(int team)
        {
            var c = CurrentStaff41(team, 4);
            return c != null && c.Profile == 1 && !c.Name.Contains(" · ") ? 0.02 : 0.0;
        }

        private static string RateText41(double rate)
        {
            int pct = (int)Math.Round((rate - 1) * 100);
            return pct.ToString("+0;−0;0") + "%";
        }

        internal string StaffImpact41(Player p)
        {
            if (p == null || p.Retired) return "";
            int team = Club;
            var t = TeachingStaff41(team);
            int skill = SpecialtyFor41(t, p);
            string focus = skill < 0 ? "общая подготовка" :
                (p.Position == "Вратарь" ? Hockey.GoalieSkills : Hockey.Skills)[skill].ToLowerInvariant();
            string label = p.Team == team ? "Штаб" : "Прогноз в вашем клубе";
            double learn = StyleLearning(team);
            string line = label + " · освоение стиля " + RateText41(learn);
            if (team>=0 && p.Team==team && !Outlook8.Possible(p,SeasonYear)) return line + " · цель занятий — поддержание формы.";
            double score = TeachingGrade41(t, p);
            if (p.Team == team && p.InSystem)
                return line + (p.AgeIn(SeasonYear) > 26 ? " · с возрастом темп роста за минуты снижается." :
                    "\r\nПодготовка в резерве " + score.ToString("F0") + "/100 · " + focus + ".");
            double practice = Development33.Teaching42(PracticeSpeed41(t,p),GroupEffect(HeadCard(team),p,SeasonYear)*.009,facility:Practice63(p));
            return line + " · темп занятий " + RateText41(practice) +
                (p.AgeIn(SeasonYear) <= 26 ? "\r\nПрофиль занятий · " + focus + "." : ".");
        }

        internal static string SpecialtyNote41(StaffCandidate p)
        {
            if (p == null || p.Role == 5) return "";
            string title = "Игровой профиль · " + Specialty41(p) + ". ";
            switch (p.Role)
            {
                case 0: return title + "В привычной схеме тренер лучше готовит молодёжь. Рейтинг стиля влияет на атаку и оборону, общая оценка — на смены и решения в концовке.";
                case 4: return title + (p.Profile == 0 ?
                    "Ускоряет освоение стиля и помогает игрокам до 21 года включительно." :
                    "Смягчает потерю настроения и помогает тренироваться игрокам с низкой моралью.");
                default: return title + "При совпадении с личным планом растёт темп подготовки молодёжи. На занятиях чаще улучшается профильный навык.";
            }
        }

        internal string StaffRoles41()
        {
            string[] notes = { "", "розыгрыш и броски при численном преимуществе",
                "защита в меньшинстве", "готовность вратарей к матчу", "настроение и освоение стиля",
                "оценка контрактов и цен на билеты" };
            var rows = new List<string>();
            for (int role = 1; role <= 5; role++)
            {
                var c = CurrentStaff41(Club, role);
                if (role == 5 && c == null) continue;
                string person = c == null || c.Name.Contains(" · ") ? "Штатный специалист" : c.Name;
                string grade = (role == 5 ? Grade(c) : StaffValue(role, Club)) + "/100";
                string focus = role == 5 || c == null || c.Name.Contains(" · ") ? "" : " · " + Specialty41(c);
                rows.Add(StaffCandidate.Roles[role] + "  " + grade + " · " + person + focus + " · " + notes[role]);
            }
            rows.Add("Профили игровые. Вклад штаба в темп занятий указан в карточке хоккеиста.");
            return string.Join("\r\n", rows);
        }
    }
}
