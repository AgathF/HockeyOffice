using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Player
    {
        // Positive = season of automatic graduation, negative = manager promotion.
        [XmlAttribute] public int VhlClass41;
        public bool ShouldSerializeVhlClass41() { return VhlClass41 != 0; }
    }

    [XmlType("VhlMove")]
    public sealed class VhlMove41
    {
        [XmlAttribute] public string Id, Name;
        [XmlAttribute] public int Year, From, Parent, To, Birth, Grade, Games, Position;
        [XmlAttribute] public bool Graduate;
        [XmlAttribute] public int Day5=-1;
        [XmlAttribute] public string From5,To5;
    }

    public partial class Career
    {
        // Independent teams have no KHL payroll, roster limit, waiver rights or parent staff.
        // Never put their players into Players (free agents) or Farm (KHL rights).
        public List<Player> Independent41 = new List<Player>();
        [XmlArrayItem("M")] public List<VhlMove41> VhlMoves41 = new List<VhlMove41>();
        public int LegacyVhlYear41;
        public int LastVhlDay41 = -1;

        private static class VhlSource41
        {
            internal static readonly HashSet<string> OriginalKhl =
                new HashSet<string>(LeagueData.ReadRows("LeaguePlayers.csv").Select(r => r[0]));
            internal static readonly Dictionary<string,string[]> Audit =
                LeagueData.ReadRows("VhlAudit.csv").ToDictionary(r => r[0]);
            internal static readonly int[][] Dates =
                LeagueData.ReadRows("VhlCalendar.csv").Select(r => r.Select(v => int.Parse(v)).ToArray()).ToArray();
            internal static readonly ILookup<int,int[]> ByDay = Dates.ToLookup(r => r[0]);
            internal static readonly int[] IndependentClubs =
                Affiliate.All.Where(a => a.Parent < 0).Select(a => a.Id).ToArray();
        }

        internal static bool BirthVhl344(Player p, out DateTime birth)
        {
            birth = default(DateTime);
            return p.Id != null && p.Id.StartsWith("vhl",StringComparison.Ordinal)
                && VhlSource41.Audit.TryGetValue(p.Id,out var row)
                && DateTime.TryParseExact(row[2],"dd.MM.yyyy",System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,out birth) && birth.Year==p.BirthYear;
        }

        internal IEnumerable<Player> VhlPlayers41()
        {
            return Farm.Concat(Independent41);
        }

        private void InitVhl41(bool fresh)
        {
            if (FarmVersion >= 2) return;
            if (Independent41 == null) Independent41 = new List<Player>();
            if (!fresh && (VhlGames.Any(g => g.Year == SeasonYear) || Day > August(SeasonYear) + 32))
                LegacyVhlYear41 = SeasonYear; // finish a running season under its original schedule
            var existing = new HashSet<string>(Players.Concat(VhlPlayers41()).Select(p => p.Id));
            foreach (var row in LeagueData.ReadRows("VhlReserve.csv"))
            {
                string[] audit;
                if (!VhlSource41.Audit.TryGetValue(row[0], out audit))
                    throw new InvalidOperationException("Не найден источник ВХЛ " + row[0]);
                if (!existing.Add(row[0]) || audit[8].Length > 0) continue;
                // Old saves may have intentionally released or retired a previous reserve player.
                if (!fresh && audit.Length > 11 && audit[11] == "1") continue;
                Player p = FromVhl(row,fresh && HasSkills341);
                if (p.AgeIn(SeasonYear) >= 42) continue;
                p.Source = Affiliate.NameOf(p.AffiliateId) + " · ВХЛ · "
                    + (p.Detailed341 ? "состав из RC6, дата заявки на старт не подтверждена" :
                       audit[11] == "1" && audit[6] == "" ? "резерв 0.40" : "заявка " + audit[6])
                    + ". " + (row[7] == "0" ? "Нет игр ВХЛ в регулярном сезоне 2025/26."
                      : "2025/26 · " + row[7] + " игр · " + (p.Position == "Вратарь" ? row[8] + "% ОБ." : row[8] + " очк."))
                    + " Права и условия смоделированы.";
                int jersey;
                if (int.TryParse(audit[5], out jersey)) p.Jersey = jersey;
                AddReserve(p, p.AffiliateId);
                if (!fresh && SeasonYear > 2026)
                {
                    for (int year = 2027; year <= SeasonYear; year++)
                        p.Attributes = LegacyNextSkills41(p, year, p.Attributes);
                    p.Overall = People.Rating(p.Position, p.Attributes);
                    p.StartingMarketRating = p.Overall;
                }
            }
            FarmVersion = 2;
        }

        internal bool GraduateVhl41(Player p, int team, int affiliate = 0)
        {
            if (p == null || string.IsNullOrEmpty(p.Id) || p.Retired || p.AgeIn(SeasonYear) < 18 ||
                p.Attributes == null || p.Attributes.Length != 6 || !FarmRoles.Contains(p.Position) ||
                team < -1 || (team>=0 && !Offices7.Contains(team)) || FindPro(p.Id) != null) return false;
            if (!ClearYouth9(p) || Youth41.Contains(p) && (p.Team!=team || p.MoveDay9==Day+1 || p.LastFarmGame==Day ||
                !WindowG41(Date) || !YouthDepth9(p) || !YouthAllowed9(p)))return false;
            if (affiliate > 0 && !Farms7().Any(a => a.Id == affiliate && a.Parent == team)) return false;
            if (affiliate <= 0)
            {
                affiliate = team >= 0 ? ReserveClub(team) :
                    Independent7().OrderBy(a => Independent41.Count(x => x.AffiliateId == a && x.Position == p.Position))
                    .ThenBy(a => Independent41.Count(x => x.AffiliateId == a)).FirstOrDefault();
                if(team<0 && affiliate<=0)return false;
            }
            p.Team = team;
            p.VhlClass41 = p.AgeIn(SeasonYear) < 21 ? -SeasonYear : SeasonYear;
            p.Signed = p.Relief = false;
            p.WaiverUntil = p.ShortUntil = 0;
            p.Role = null;
            p.ReviewFrom = -1;
            // G3.3 uses one minute-credit scale across leagues. Keep the earned balance.
            p.Source = (p.Source ?? "") + " Выпуск " + SeasonYear + " · " + Affiliate.NameOf(affiliate) + ".";
            // Preserve developed skills, physique and character across the league boundary.
            p.AffiliateId = affiliate;
            p.AssignedDay = p.ClubEntryDay = Day;
            p.JuniorRights = p.TwoWay = true;
            p.Wage = p.StartingMarketWage = 3;
            p.Years = 2;
            p.StartingMarketRating = p.Overall;
            if (p.Familiarity == null || p.Familiarity.Length != 4) p.Familiarity = Enumerable.Repeat(42.0, 4).ToArray();
            if (p.Discipline <= 0) PlayerModel.Prospect(p);
            p.PrepareDevelopment();
            p.PreparePhysique();
            if (ProfileSchema31==3) p.Initialize31(Day);
            (team < 0 ? Independent41 : Farm).Add(p);
            Route5(p,"выпуск МХЛ",team,team,History5.School(p.JuniorClub41),History5.Farm(affiliate,team),History5.M,History5.V,
                p.VhlClass41<0?"менеджер":team>=0 && Managed(team)?"штаб":"ИИ");
            return true;
        }

        // Every club plays one home and one away game against each of the other 29.
        // For later seasons, retain a collision-free template, alternate home ice and
        // rotate the team slots. Leap years retain the actual month/day in March.
        private int VhlSlot41(int id, int year)
        {
            return 77 + (id - 77 + (year - 2026) * 7) % 30;
        }
        private VhlGame VhlFixture41(int[] row, int year)
        {
            int side = year % 2 == 0 ? 1 : 2;
            return new VhlGame {
                Day = August(year) + row[0] + (row[0] >= 212 && DateTime.IsLeapYear(year+1) ? 1 : 0),
                Home = VhlSlot41(row[side],year), Away = VhlSlot41(row[3-side],year), Year = year
            };
        }
        internal IEnumerable<VhlGame> VhlSchedule41(int year)
        {
            var results = VhlGames.Where(g => g.Year == year).ToArray();
            foreach (var g in results) yield return g;
            if (year != SeasonYear || year == LegacyVhlYear41) yield break;
            foreach(var next in NextCups86())yield return next;
            if(FieldFor7(year)?.Custom==true)
            {
                foreach(var g in LowerCalendar7(year))if(g.Day>=Day && g.Day>LastVhlDay41)yield return g;
                yield break;
            }
            foreach (var row in VhlSource41.Dates)
            {
                VhlGame game = VhlFixture41(row,year);
                if (game.Day >= Day && game.Day > LastVhlDay41) yield return game;
            }
        }
        private void RegularVhl41(int day)
        {
            var season=FieldFor7();
            if(season?.Custom==true)
            {
                foreach(var f in season.Lower.Where(x=>x.Day==day))FarmGame(Registry7.VId(f.Home),Registry7.VId(f.Away),0);
                return;
            }
            foreach (var row in VhlSource41.ByDay[day])
            {
                VhlGame g = VhlFixture41(row,SeasonYear);
                FarmGame(g.Home,g.Away,0);
            }
        }
        private static readonly int[] VhlRounds41 = { 233, 252, 271, 290 };
        private void VhlCup41(int day)
        {
            foreach(var game in CupPairs73(day))
                FarmGame(game.Home,game.Away,game.Stage);
        }
        // Preview only a known pairing, never assume a win in the preceding round.
        internal VhlGame NextCup73(int team)
        {
            if(!World73 || !Lower7(team))return null;
            int id=Registry7.VId(team);
            return NextCups86().FirstOrDefault(g=>g.Home==id || g.Away==id);
        }
        // The schedule belongs to the league. Every live series in the same
        // round shares its next game date, regardless of who opens the page.
        int nextDay86=-1,nextResults86,nextLast86;
        VhlGame[] nextCups86;
        internal VhlGame[] NextCups86()
        {
            if(nextCups86==null || nextDay86!=Day || nextResults86!=VhlGames.Count || nextLast86!=LastVhlDay41)
            {
                nextCups86=PendingCups86().ToArray();
                nextDay86=Day;
                nextResults86=VhlGames.Count;
                nextLast86=LastVhlDay41;
            }
            return nextCups86;
        }
        IEnumerable<VhlGame> PendingCups86()
        {
            if(!World73 || SeasonYear==LegacyVhlYear41)yield break;
            int leap=FieldFor7()?.Custom!=true && DateTime.IsLeapYear(SeasonYear+1)?1:0;
            int start=August(SeasonYear)+leap;
            if(Day-start<215 || Day-start>302)yield break;
            foreach(int first in VhlRounds41)
            for(int j=0;j<=12;j+=2)
            {
                int day=first+j;
                if(start+day<Day || start+day==Day && LastVhlDay41>=Day)continue;
                bool found=false;
                foreach(var match in CupPairs73(day))
                {
                    found=true;
                    match.Day=start+day;
                    yield return match;
                }
                if(found)yield break;
            }
        }
        private IEnumerable<VhlGame> CupPairs73(int day)
        {
            // Official competition window 22 March to 30 May. Intermediate dates simulated.
            int stage = Array.FindLastIndex(VhlRounds41, d => d <= day) + 1;
            if (stage == 0 || VhlStartDay > August(SeasonYear) + 32) yield break;
            int offset = day - VhlRounds41[stage-1];
            if (offset > 12 || offset % 2 != 0) yield break;
            VhlGame[] past = VhlGames.Where(m => m.Year == SeasonYear).ToArray();
            if (past.Count(g => g.Stage == 0) != (FieldFor7()?.Custom==true?FieldFor7().Lower.Count:VhlSource41.Dates.Length)) yield break;
            var wins = past.ToLookup(m => m.Stage, m => m.Winner);
            var seeds = VhlTable(SeasonYear).Take(16).Select(r => r.Id)
                .Where(t => stage == 1 || wins[stage-1].Count(w => w == t) == 4).ToArray();
            if (seeds.Length != (32 >> stage)) yield break;
            for (int i = 0; i < seeds.Length / 2; i++)
            {
                int a = seeds[i], b = seeds[seeds.Length-i-1];
                if (wins[stage].Count(w => w == a) == 4 || wins[stage].Count(w => w == b) == 4) continue;
                bool away = offset == 4 || offset == 6 || offset == 10;
                if(Reserved7(Registry7.VSlot(away?b:a)))away=!away;
                yield return new VhlGame{Year=SeasonYear,Stage=stage,Home=away?b:a,Away=away?a:b,Day=Day};
            }
        }

        // Index only the current season. Rebuilding it after loading keeps the save compact.
        private int vhlStatYear41;
        private Dictionary<string,VhlStat> vhlStatIndex41;
        private static string VhlKey41(string id,int team,int stage)
        {
            return team + "/" + stage + "/" + id;
        }
        private VhlStat VhlRecord41(Player p, int team, int stage)
        {
            if (vhlStatIndex41 == null || vhlStatYear41 != SeasonYear)
            {
                vhlStatYear41 = SeasonYear;
                vhlStatIndex41 = new Dictionary<string,VhlStat>();
                foreach (var s in VhlStats.Where(s => s.Year == SeasonYear))
                    vhlStatIndex41[VhlKey41(s.Id,s.Team,s.Stage)] = s;
            }
            int part = Math.Min(1,stage);
            string key = VhlKey41(p.Id,team,part);
            VhlStat result;
            if (!vhlStatIndex41.TryGetValue(key,out result))
            {
                result = new VhlStat { Id = p.Id, Name = p.Name, Position = p.Position, Team = team, Stage = part, Year = SeasonYear };
                VhlStats.Add(result);
                vhlStatIndex41.Add(key,result);
            }
            return result;
        }

        // Full rosters replace the old league-average placeholders. Give every recorded
        // goal to a real skater. Prefer finishers for goals and playmakers for assists.
        private static void AwardGoalsVhl41(Random rnd, Player[] squad, List<VhlStat> stats, int goals)
        {
            if (goals == 0 || stats.Count == 0) return;
            var skaters = squad.Where(p => p.Position != "Вратарь").ToArray();
            var shooters = skaters.Select(p => (p.Position == "Защитник" ? .40 : 1.0)
                * Math.Exp(.035 * (p.Attributes[1] - 68) + .023 * (p.Overall - 68))).ToArray();
            var passers = skaters.Select(p => (p.Position == "Защитник" ? .86 : 1.0)
                * Math.Exp(.035 * (p.Attributes[2] - 68) + .018 * (p.Overall - 68))).ToArray();
            for (int n = 0; n < goals; n++)
            {
                int scorer = PickSkater41(rnd,shooters,-1,-1);
                stats[scorer].Goals++;
                if (stats.Count < 2 || rnd.NextDouble() > .88) continue;
                int first = PickSkater41(rnd,passers,scorer,-1);
                stats[first].Assists++;
                if (stats.Count > 2 && rnd.NextDouble() < .59)
                    stats[PickSkater41(rnd,passers,scorer,first)].Assists++;
            }
        }
        private static int PickSkater41(Random rnd, double[] weights, int exclude1, int exclude2)
        {
            double total = weights.Sum();
            if (exclude1 >= 0) total -= weights[exclude1];
            if (exclude2 >= 0) total -= weights[exclude2];
            double target = rnd.NextDouble() * total;
            int last = -1;
            for (int i = 0; i < weights.Length; i++)
            {
                if (i == exclude1 || i == exclude2) continue;
                last = i;
                if ((target -= weights[i]) <= 0) break;
            }
            return last;
        }

        private void IndependentYear41(ILookup<string,VhlStat> lookup)
        {
            foreach (var p in Independent41.ToArray())
            {
                p.LastSeasonGames = lookup[p.Id].Sum(s => s.Games);
                if (FinishReserveYear41(p, Independent41)) continue;
                AgeSeason33(p);
            }
        }

        private bool FinishReserveYear41(Player p, List<Player> source)
        {
            // JuniorRights denotes unsigned KHL rights in 0.40, not an age limit.
            // Retire veterans gradually. Keep young players, including late bloomers.
            int age = p.AgeIn(SeasonYear);
            if (!p.JuniorRights || age < 25 || p.WaiverUntil > 0 || p.ShortUntil > 0 || p.Signed ||
                p.Relief || p.NextTerm41>0 || p.ContractEnd41>FinanceYear41 || p.JuniorEnd9>FinanceYear41 ||
                p.ReturnDay>Day || p.Claims.Count>0 || Committed9(p)) return false;
            Random rng = new Random(BargainingSeed ^ (SeasonYear*631) ^ StringSeed(p.Id));
            bool retire = age >= 43 || (age >= 35 && rng.NextDouble() <
                Measurements.Bound(.09 * (age - 34) + .012 * (71 - p.Overall)
                + .005 * (70 - p.NaturalFitness) + .015 * p.RecoveryLoss, .04, .86));
            // An uncontracted domestic graduate eventually needs a real offer.
            // No deadline here supersedes a registered term or an active claim.
            double estimate=MarketRating36(p.Team<0?Club:p.Team,p);
            bool spare=source.Count(x=>x.Team==p.Team && x.AffiliateId==p.AffiliateId &&
                x.Position==p.Position && !x.Retired)>RoleSlots(p.Position);
            bool market = !retire && (Alumnus9(p) ? (age>=29 || spare || World73 && p.LastSeasonGames==0) :
                age >= 27 && estimate >= 74 && p.LastSeasonGames >= 10 &&
                rng.NextDouble() < Math.Min(.5, .08 + .04 * (estimate - 74)) && spare);
            if (!retire && !market) return false;
            Route5(p,retire?"завершение карьеры":"выход на рынок",p.Team,-1,History5.Farm(p.AffiliateId,p.Team),
                retire?"Завершил карьеру":"Свободный агент",History5.V,null);
            source.Remove(p);
            p.AffiliateId = 0;
            p.JuniorRights = false;
            p.Team = -1;
            p.Signed = false;
            p.Years = 0;
            p.ClubEntryDay = -1;
            Players.Add(p);
            if (retire) RetirePro(p);
            else
            {
                AgeSeason33(p);
                if(Alumnus9(p))SetSearch9(p);
                Log(p.Name + " · вышел на рынок из ВХЛ.");
            }
            return true;
        }
        // These are development targets, not a purported VHL regulatory roster limit.
        // Experienced regulars, protected players and signed contracts may exceed them.
        private static readonly int[] ReserveCapacity41 = {4,11,18};
        private static readonly int[] InternalCapacity41 = {3,5,9};
        private static readonly int[] IndependentDepth41 = {3,8,14};
        private bool CanMoveVhl41(Player p, HashSet<string> protectedIds)
        {
            if (!p.JuniorRights || p.Signed || p.Relief || p.Retired || p.WaiverUntil != 0 ||
                p.ShortUntil != 0 || p.Claims.Count > 0 || p.ReturnDay > Day || p.RehabDays > 0 ||
                p.Opening != null || p.AppearanceDays.Count != 0 || p.CareerCups.Count != 0 ||
                p.Role != null || p.TrainingFocus >= 0 || p.VhlClass41 < 0 ||
                protectedIds.Contains(p.Id) || Committed9(p) || p.JuniorEnd9>FinanceYear41) return false;
            if (p.VhlClass41 == SeasonYear) return true;
            return p.AgeIn(SeasonYear) >= 22 && p.AssignedDay < August(SeasonYear-1)+60 &&
                   p.LastSeasonGames < (p.Position == "Вратарь" ? 4 : 9);
        }

        internal void ThinAcademy41()
        {
            // Do not touch the main roster, negotiations, active scouting, waivers,
            // rehabilitation loans or a manager's own promotion decisions.
            var protectedIds = new HashSet<string>(Watchlist);
            protectedIds.UnionWith(VhlSource41.OriginalKhl);
            protectedIds.UnionWith(Players.Select(p => p.Id));
            protectedIds.UnionWith(Reports.Select(r => r.PlayerId));
            protectedIds.UnionWith(AgentOffers.Select(a => a.PlayerId));
            protectedIds.UnionWith(Talks.Select(t => t.PlayerId));
            protectedIds.UnionWith(Mentoring.SelectMany(m => new[] {m.Mentor,m.Student}));
            var extra = new List<Player>();
            foreach (var group in VhlPlayers41().GroupBy(p => new {p.Team,p.AffiliateId,p.Position}))
            {
                int pos = Array.IndexOf(FarmRoles,group.Key.Position);
                if (pos < 0) continue;
                int capacity = (group.Key.AffiliateId > 0 ? ReserveCapacity41 : InternalCapacity41)[pos];
                int excess = group.Count() - capacity;
                if (excess < 1) continue;
                // Use the observed level and minutes. The exact ceiling is private.
                extra.AddRange(group.Where(p => CanMoveVhl41(p,protectedIds))
                    .OrderBy(p => MarketRating36(p.Team<0?Club:p.Team,p) + .35*Math.Max(0,23-p.AgeIn(SeasonYear))
                                - .40*Math.Max(0,p.AgeIn(SeasonYear)-23)
                                + .16*Math.Min(8,p.LastSeasonGames))
                    .ThenBy(p => p.Id,StringComparer.Ordinal).Take(excess));
            }
            if (extra.Count == 0) return;
            var vacancies = new List<int>[FarmRoles.Length];
            for (int role = 0; role < FarmRoles.Length; role++)
            {
                vacancies[role] = new List<int>();
                var counts = Independent41.Where(p => p.Position == FarmRoles[role])
                                          .ToLookup(p => p.AffiliateId);
                for (int depth = 1; depth <= IndependentDepth41[role]; depth++)
                    foreach (var id in Independent7())
                        if (counts[id].Count() < depth) vacancies[role].Add(id);
            }
            int ours = 0, moved = 0;
            foreach (var p in extra.OrderByDescending(x => MarketRating36(x.Team<0?Club:x.Team,x)).ThenBy(x=>x.Id,StringComparer.Ordinal))
            {
                int pos = Array.IndexOf(FarmRoles,p.Position);
                int destination = vacancies[pos].FirstOrDefault();
                if (destination<=0) {
                    if(p.Team>=0)continue; // retained rights stay with the organization
                    Independent41.Remove(p);
                    Free9(p,-1,History5.Farm(p.AffiliateId,p.Team),History5.V);
                    continue;
                }
                if (destination > 0) vacancies[pos].RemoveAt(0);
                if (p.Team == Club)
                {
                    ours++;
                    if (destination > 0) moved++;
                }
                VhlMoves41.Add(new VhlMove41 { Id=p.Id, Name=p.Name, From=p.AffiliateId, Parent=p.Team,
                    Day5=Day,From5=History5.Farm(p.AffiliateId,p.Team),To5=destination>0?Affiliate.NameOf(destination):"Вне лиг",
                    Year=SeasonYear, To=destination, Birth=p.BirthYear, Position=pos, Grade=p.Overall,
                    Games=p.LastSeasonGames, Graduate=p.VhlClass41==SeasonYear });
                (p.Team < 0 ? Independent41 : Farm).Remove(p);
                if (destination > 0)
                {
                    p.Team = -1;
                    p.AffiliateId = destination;
                    p.AssignedDay = p.ClubEntryDay = Day;
                    Independent41.Add(p);
                }
                // Without a vacancy the player went to the market above or retained his rights.
            }
            if (ours > 0)
                Receive("Академия", "Состав резерва", "После оценки глубины состава " + ours +
                    " игроков без договора КХЛ сменили команду. В самостоятельные клубы ВХЛ перешли " +
                    moved + ", за пределы моделируемых лиг — " + (ours-moved) +
                    ". Подробности и причины можно посмотреть в разделе «ВХЛ и резерв» → «Переходы».", Day);
        }
    }
}
