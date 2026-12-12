using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public static class Hockey
    {
        public static readonly string[] Clubs = LeagueData.Teams.Select(r=>r[0]).ToArray();
        public static readonly string[] Coaches = LeagueData.Teams.Select(r=>r[1]).ToArray();
        public static readonly int[] CoachAdaptability = Coaches.Select(name=>CoachCard.Find(name).Flex).ToArray();
        public static readonly int[] CoachCommunication = Coaches.Select(name=>CoachCard.Find(name).Communication).ToArray();
        public static readonly int[] StartingStyle=Coaches.Select(name=>CoachCard.Find(name).Preferred).ToArray();
        public static IEnumerable<int> Teams {get{return Enumerable.Range(0,Clubs.Length);}}
        public static int DefaultOpponent(int team){return team==0?1:0;}
        public static readonly string[] Styles = { "Контроль шайбы", "Быстрый переход", "Высокий форчек", "Средняя зона" };
        public static readonly string[] Roles = { "Ротация", "Основной состав", "Ведущая роль" };
        public static readonly string[] Skills = { "Катание", "Бросок", "Пас", "Контроль шайбы", "Оборона", "Силовая борьба" };
        public static readonly string[] GoalieSkills = { "Перемещение", "Реакция", "Пас клюшкой", "Контроль отскока", "Выбор позиции", "Игра вблизи" };
        public static readonly string[] StyleDetails = {
            "Розыгрыш под контролем, короткий пас и поддержка игрока с шайбой.",
            "Быстрый выход после отбора. Длинный или диагональный пас на свободного партнёра.",
            "Давление на выход соперника из зоны. Нужны скорость и борьба у борта.",
            "Перекрыть центр и линии передач, дождаться ошибки и вернуть шайбу."
        };
        // Order matches Skills / GoalieSkills. Each role has a separate tactical profile.
        static readonly int[][] Weights={
            new[]{2,1,6,7,1,1},new[]{7,4,5,1,1,0},new[]{5,2,1,1,2,7},new[]{2,1,2,1,9,3},
            new[]{1,1,6,5,4,1},new[]{5,1,7,1,4,0},new[]{4,1,1,1,5,6},new[]{1,0,2,1,10,4},
            new[]{2,2,5,5,3,1},new[]{4,2,7,1,3,1},new[]{5,6,1,1,3,2},new[]{1,2,0,5,6,4}
        };
        static int[] Priorities(string position,int style){
            return Weights[style+(position=="Вратарь"?8:position=="Защитник"?4:0)];
        }
        public static string StyleKeys(string position,int style){
            var weights=Priorities(position,style);
            return string.Join(" + ",Enumerable.Range(0,6).OrderByDescending(i=>weights[i]).Take(2)
                .Select(i=>(position=="Вратарь"?GoalieSkills:Skills)[i].ToLowerInvariant()));
        }
        public static int Weighted(int[] skills, int[] weights)
        {
            return (int)Math.Round(skills.Select((v,i) => v * weights[i]).Sum() / (double)weights.Sum());
        }
        public static int Fit(Player p,int style){return Fit(p,style,v=>v);}
        internal static int Fit(Player p,int style,Func<int,int> estimate){
            int baseFit=Weighted(p.Attributes.Select(estimate).ToArray(),Priorities(p.Position,style));
            if(p.Position=="Вратарь")return baseFit;
            int discipline=estimate(p.Discipline),support=estimate(p.Teamwork),contact=estimate(p.Contact);
            double modifier=style==0?.09*(support-60):style==1?.04*(support-60)+.03*(discipline-60):
                style==2?.115*(contact-42)+.04*(discipline-60):.09*(discipline-60)+.05*(support-60);
            return Math.Max(1,Math.Min(99,(int)Math.Round(baseFit+modifier)));
        }
        public static int CoachSkill(int club, int style)
        {
            return CoachCard.Find(Coaches[club]).Styles[style];
        }
    }

    public partial class Player
    {
        public string Id, Name, Position, Source, Role;
        public int Team, Overall, Ceiling, Wage, Years;
        public int BirthYear,Jersey,InjuryRisk,ReturnDay;
        public int Leadership, Discipline, Teamwork, FightTendency;
        public bool Known, Signed;
        public int[] Attributes;
        public double[] Familiarity;
        public int ClubEntryDay=-1;
        public List<int> AppearanceDays=new List<int>();
        public double Morale=50;
        public int TrustOwner=50, TrustCoach=50, ReviewFrom=-1;
        public string RoleReview;
    }

    public static class People
    {
        private static Player Make(string id, string name, int club, string pos, int wage, string source,
                                   int ceiling, bool known, int[] skills, int[] character)
        {
            return new Player { Id=id, Name=name, Team=club, Position=pos, Wage=wage, Source=source,
                Ceiling=ceiling, Known=known, Attributes=skills, Overall=Rating(pos,skills),
                Leadership=character[0], Discipline=character[1], Teamwork=character[2], FightTendency=character[3] };
        }
        public static int Rating(string pos,int[] skills)
        {
            return (int)Math.Round(RawRating(pos,skills));
        }
        internal static double RawRating(string pos,int[] skills)
        {
            var weights=pos=="Защитник"?new[]{2,1,3,2,5,2}:
                pos=="Вратарь"?new[]{2,4,1,3,4,2}:new[]{3,3,3,2,1,1};
            return skills.Select((v,i)=>v*weights[i]).Sum()/(double)weights.Sum();
        }
        public static List<Player> Start()
        {
            const string se="Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна.";
            const string demo="Вымышленный свободный агент. Ориентир для переговоров задан для игры.";
            // PlayerModel supplies the evidence-based opening estimates after roster expansion.
            int[] neutral = {50,50,50,50};
            var players=new List<Player> {
                Make("aim","Данил Аймурзин",0,"Нападающий",75,se+" Также «Фонтанка».",92,true,new[]{87,85,88,86,71,70},neutral),
                Make("ata","Василий Атанасов",0,"Нападающий",50,se,91,true,new[]{91,86,81,88,69,64},neutral),
                Make("sev","Егор Савиков",0,"Защитник",15,se,89,false,new[]{79,68,78,75,82,76},neutral),
                Make("lis","Адам Лишка",1,"Нападающий",40,se+" Сумму также публиковал Sports.ru.",87,true,new[]{82,80,78,79,83,85},neutral),
                Make("sko","Александр Скоренов",1,"Нападающий",19,se,84,false,new[]{83,80,73,78,70,70},neutral),
                Make("greg","Томас Грегуар",1,"Защитник",45,se,88,true,new[]{79,81,88,84,79,72},neutral),
                Make("sam","Александр Самойлов",1,"Вратарь",20,"Оценка BelarusHockey по прежнему договору. В августе договор изменился.",88,false,new[]{84,88,64,79,83,86},neutral),
                Make("free1","Артём Вершинин",-1,"Нападающий",18,demo,87,false,new[]{88,70,77,71,66,64},new[]{51,78,83,16}),
                Make("free2","Илья Северин",-1,"Защитник",28,demo,84,false,new[]{70,62,75,69,89,91},new[]{82,66,85,61}),
                Make("free3","Марк Речкин",-1,"Нападающий",36,demo,89,false,new[]{80,86,90,88,67,59},new[]{73,88,84,12})
            };
            int[] years={2002,2002,2002,1999,1999,1998,1997,2005,2000,1991};
            for(int i=0;i<players.Count;i++)players[i].BirthYear=years[i];
            return players;
        }
    }

    public class Talk
    {
        public string PlayerId, LastReply;
        public int Round, BlockedUntil, PreviousFee, PreviousWage, PreviousYears, PreviousRole;
        public int PreviousBonus,FeeSteps,WageSteps; public int Seller=-2;
    }

    public class Report
    {
        public const string LegacyService="Служба клуба (старые задания)";
        public string PlayerId, Author;
        public int ReadyDay, Span;
        public int StartedDay=-1;
        public string PreliminaryTerms, FinalTerms;
    }

    public class ScoutProfile
    {
        public readonly string Name;
        public readonly int Days, Span, Price;
        public ScoutProfile(string name,int days,int span,int price)
        { Name=name; Days=days; Span=span; Price=price; }
        public override string ToString() {return Name;}
        public static readonly ScoutProfile[] Market={
            new ScoutProfile("Иван Круглов",2,8,1),new ScoutProfile("Анна Денисова",5,4,2),
            new ScoutProfile("Олег Нестеров",3,2,4),new ScoutProfile("Сергей Рябинин",3,4,3)
        };
    }
    public class ScoutContract { public string Name; public int ThroughDay; }

    public class NewsItem
    {
        public int Day;
        public string Text;
    }

    public class ClubMessage
    {
        public bool Seen;
        public int Day;
        public string Sender, Subject, Body, Resolution;
        public string PlayerId, OfferedId, CoachAtIssue;
    }

    public partial class Career
    {
        public bool StarterScoutGranted;
        public int Club, Day, Style, LastStyleDay=-10;
        public string CareerName, SaveLabel;
        public List<Player> Players = new List<Player>();
        public int BargainingSeed=Guid.NewGuid().GetHashCode();
        public List<Talk> Talks = new List<Talk>();
        public List<Report> Reports = new List<Report>();
        public List<string> Watchlist = new List<string>();

        public void ToggleInterest(Player player)
        {
            if(player!=null && Players.Contains(player) && !Watchlist.Remove(player.Id))
                Watchlist.Add(player.Id);
        }
        public List<ScoutContract> Scouts = new List<ScoutContract>();
        public List<string> Journal = new List<string>();
        public List<NewsItem> News = new List<NewsItem>();
        public List<ClubMessage> Inbox = new List<ClubMessage>();
        public int[] OtherPayroll, Cash;
        static Career OpeningBase(int club)
        {
            var c = new Career { HasCalendar=true, Club=club, Style=Hockey.StartingStyle[club], Players=People.Start(), OtherPayroll=new[]{660,490}, Cash=new[]{340,180} };
            PilotRoster.Expand(c);LeagueExpansion.Prepare(c);c.AssessOpeningRoster();return c;
        }
        public static Career New(int club)
        {
            var c=OpeningBase(club);
            // Keep historical IDs on load, but do not offer duplicate contracts in new careers.
            c.Players.RemoveAll(p=>ForeignQuota.Key(p)!=p.Id);
            c.ApplyPlayerModel(true);c.PrepareStyles();c.RepairNumbers();c.PrepareStaffMarket();
            foreach(var p in c.Players){p.PrepareDevelopment();p.PreparePhysique();}
            c.PrepareMarketOrigins(c);
            c.RestoreClubEntryDays();
            c.GrantStarterScout();
            c.PrepareAccounts();c.AccrueRoster();c.TrackOffice();c.CaptureSeason();
            c.Log("Открыта предсезонная подготовка клубов.");
            c.Receive(Hockey.Coaches[club],"План на сборы","Прошу оценить состав к началу сборов. В штабе можно обсудить игровую систему.",0);
            return c;
        }
        public void GrantStarterScout()
        {
            if(StarterScoutGranted)return;
            var starter=ScoutProfile.Market[Club==0?3:0];
            var contract=Scouts.Find(s=>s.Name==starter.Name);
            if(contract==null)Scouts.Add(new ScoutContract{Name=starter.Name,ThroughDay=Day+30});
            else contract.ThroughDay=Math.Max(contract.ThroughDay,Day+30);
            StarterScoutGranted=true;
        }
        public DateTime Date { get { return new DateTime(2026,8,1).AddDays(Day); } }
        internal void PaySigning(Player p,int bonus){
            if(bonus<=0)return;
            Post(p.Team,new ClubEntry{Day=Day,Bonus=bonus*Million,Signing=bonus,Description="Подписной бонус • "+p.Name});
        }
        internal int SigningCharge(int club){
            return Accounts==null?0:Accounts[club].Journal.Where(x=>x.Day>=August(SeasonYear)).Sum(x=>x.Signing);
        }
        public int Payroll(int club) { return SigningCharge(club)+OtherPayroll[club]+Players.Where(p=>p.Team==club).Sum(p=>CapCharge(p)); }
        public void Log(string message) { News.Add(new NewsItem{Day=Day,Text=message}); }
        public void Receive(string sender,string subject,string body,int day)
        { Inbox.Add(new ClubMessage{Day=day,Sender=sender,Subject=subject,Body=body}); }
        public void Resolve(ClubMessage m, string answer)
        {
            if(m!=null && Inbox.Contains(m) && string.IsNullOrEmpty(m.Resolution)) m.Resolution=answer;
        }
        public void ImportLegacyJournal()
        {
            DateTime start=new DateTime(2026,8,1), previous=start;
            foreach(var line in Journal)
            {
                var parts=line.Split(new[]{"   "},2,StringSplitOptions.None);
                int entryDay=Day; string body=line; DateTime parsed;
                if(parts.Length==2 && DateTime.TryParseExact(parts[0]+"."+previous.Year,"dd.MM.yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out parsed))
                {
                    if(parsed<previous) parsed=parsed.AddYears(1);
                    previous=parsed; entryDay=(parsed-start).Days; body=parts[1];
                }
                if(body.StartsWith("Запрос штаба:")) Receive(Hockey.Coaches[Club],"Запрос на усиление",body,entryDay);
                else if(body.StartsWith("Готов отчёт")) Receive("Скаутская служба","Отчёт готов",body,entryDay);
                else if(body.StartsWith("Тренер отказался")) Receive(Hockey.Coaches[Club],"Ответ по игровой системе",body,entryDay);
                else if(body.Contains("Клуб просит")||body.Contains("Представитель просит")) Receive("Переговоры","Ответ по предложению",body,entryDay);
                else News.Add(new NewsItem{Day=entryDay,Text=body});
            }
            Journal.Clear();
        }
        public void Advance()
        {
            AdvanceAsync(null).GetAwaiter().GetResult();
        }
        // Daily accounting precedes play. This flag also survives saving at puck drop.
        public bool PendingFixtures;
        internal void AdvanceToward(int target){
            if(Day<target)AdvanceAsync(null,Day+1==target).GetAwaiter().GetResult();
        }
        internal async System.Threading.Tasks.Task AdvanceAsync(OfficialViewer viewer,bool beforeFixtures=false)
        {
            if(PendingFixtures){
                PendingFixtures=false;
                await FinishLeagueDate(viewer);
                return;
            }
            var open=Games.FirstOrDefault(g=>g.Day==Day && g.Period<3);
            if(open!=null)while(open.Period<3)PlayPeriod(open);
            SubmitComputerResponses();
            TrainStyles();
            RecoverMorale();PracticeDay();
            Day++;
            if(Day>=August(SeasonYear+1))OpenNewSeason(true);
            AccrueRoster();FinanceDay();ReportRecoveries();ExpireStaff();TrackOffice();
            if(beforeFixtures && (Schedule(SeasonYear).Any(f=>f.Day==Day)||Series.Any(s=>s.Champion()<0 && s.NextDay()==Day))){
                PendingFixtures=true;
                return;
            }
            await FinishLeagueDate(viewer);
        }
        async System.Threading.Tasks.Task FinishLeagueDate(OfficialViewer viewer){
            await PlayLeagueDay(viewer);TrackDevelopment();CheckSeasonAwards();
            ReviewRoles();
            RunMarketDay();
            ResolveAgents();
            OpenComputerSearch();
            foreach(var r in Reports.Where(r=>r.StartedDay>=0 && r.ReadyDay>Day && r.PreliminaryTerms==null &&
                Day>=r.StartedDay+(r.ReadyDay-r.StartedDay+1)/2))
            {
                var player=Players.First(p=>p.Id==r.PlayerId);
                r.PreliminaryTerms=FinancialEstimate(player,r.Span*2);
                Receive(r.Author,"Предварительные условия",player.Name+" · "+DateOf(Day)+"\r\n"+r.PreliminaryTerms,Day);
            }
            foreach (Report r in Reports.Where(r=>r.ReadyDay==Day))
            {
                var player=Players.First(p=>p.Id==r.PlayerId);
                r.FinalTerms=FinancialEstimate(player,r.Span);
                Receive(r.Author,"Отчёт готов",player.Name+". Потенциал: "+Potential(player)+"\r\n"+r.FinalTerms,Day);
            }
            if (Day%9==3)RequestReinforcement();
        }
        Report Best(Player p)
        { return Reports.Where(r=>r.PlayerId==p.Id && r.ReadyDay<=Day).OrderBy(r=>r.Span).FirstOrDefault(); }
        public string DateOf(int day) { return new DateTime(2026,8,1).AddDays(day).ToString("dd.MM.yyyy"); }
        public int EmployedThrough(ScoutProfile s)
        { var c=Scouts.Find(x=>x.Name==s.Name); return c==null?-1:c.ThroughDay; }
        public Report Working(ScoutProfile s)
        { return Reports.FirstOrDefault(r=>r.Author==s.Name && r.ReadyDay>Day); }
        public string Hire(ScoutProfile s)
        {
            if(!ScoutProfile.Market.Contains(s))return "Выберите специалиста.";
            if(EmployedThrough(s)>Day)return "Договор уже оплачен.";
            if(Cash[Club]<s.Price)return "Недостаточно средств в бюджете клуба.";
            var c=Scouts.Find(x=>x.Name==s.Name);
            if(c==null){c=new ScoutContract{Name=s.Name};Scouts.Add(c);}
            c.ThroughDay=Day+30; Cash[Club]-=s.Price;
            return "Договор оплачен до "+DateOf(c.ThroughDay)+". Списано "+s.Price+" млн ₽.";
        }
        public string AssignmentIssue(Player p,ScoutProfile s)
        {
            if(p==null || !Players.Contains(p))return "Выберите хоккеиста.";
            if(!ScoutProfile.Market.Contains(s))return "Выберите скаута.";
            if(EmployedThrough(s)<=Day)return "Сначала наймите скаута.";
            var active=Working(s);
            if(active!=null)return "Скаут занят до "+DateOf(active.ReadyDay)+".";
            if(Reports.Any(r=>r.PlayerId==p.Id && r.ReadyDay>Day))return "По этому игроку уже готовится отчёт.";
            if(EmployedThrough(s)<Day+s.Days)return "Оставшегося срока договора недостаточно для этого задания.";
            var best=Best(p);
            return best!=null && best.Span<=s.Span && Reports.Any(r=>r.PlayerId==p.Id && r.Span<=s.Span && r.FinalTerms!=null)
                ?"В клубе уже есть отчёт такой же или большей точности.":null;
        }
        public string Assign(Player p,ScoutProfile s)
        {
            string issue=AssignmentIssue(p,s); if(issue!=null)return issue;
            Reports.Add(new Report{PlayerId=p.Id,Author=s.Name,StartedDay=Day,ReadyDay=Day+s.Days,Span=s.Span});
            return s.Name+" изучает игрока "+p.Name+". Отчёт к "+DateOf(Day+s.Days)+".";
        }
        static int Low(int value,int span) {return 1+(value-1)/span*span;}
        static int High(int value,int span) {return Math.Min(100,Low(value,span)+span-1);}
        public void RestoreClubEntryDays()
        {
            foreach(var p in Players.Where(x=>x.Team==Club && x.ClubEntryDay<0)){
                var arrival=Inbox.LastOrDefault(m=>m.Sender==p.Name && m.Subject=="После подписания");
                var news=arrival==null && p.Signed ? News.LastOrDefault(n=>n.Text.Contains("Подписан "+p.Name+":")) : null;
                p.ClubEntryDay=!p.Signed?0:arrival!=null?arrival.Day:news!=null?news.Day:Day;
            }
        }
        public void SaveFriendlyLineup(IEnumerable<string> participants)
        {
            if(Games.Any(g=>g.Day==Day))return;
            var ids=new HashSet<string>(participants);
            var roster=Players.Where(p=>p.Team==Club).ToList();
            if(!ids.IsSubsetOf(roster.Where(p=>p.ReturnDay<=Day).Select(p=>p.Id)))throw new ArgumentException("В протоколе есть игрок другого клуба.");
            if(ids.Count==0)MatchDays.Remove(Day);
            else if(!MatchDays.Contains(Day))MatchDays.Add(Day);
            foreach(var p in roster){
                if(!ids.Contains(p.Id))p.AppearanceDays.Remove(Day);
                else if(!p.AppearanceDays.Contains(Day))p.AppearanceDays.Add(Day);
            }
        }
        int ObservationPoints(Player p)
        {
            int days=Math.Max(0,Day-p.ClubEntryDay);
            return days+4*p.AppearanceDays.Count+(p.Signed?0:14);
        }
        int StaffSkillSpan(Player p)
        {
            int points=ObservationPoints(p);
            if(points>=84 && p.AppearanceDays.Count>=5)return 1;
            return points>=14?2:4;
        }
        int StaffPotentialSpan(Player p)
        {int points=ObservationPoints(p);return points>=42?2:points>=14?4:8;}
        public string ObservationSummary(Player p)
        {
            return "Наблюдения штаба · дней под наблюдением: "+Math.Max(0,Day-p.ClubEntryDay)+
                " · выходов на лёд за клуб в карьере: "+p.AppearanceDays.Count+"\r\n"+HockeyHistory.PreviousClub(p)+(p.Signed?"":" · знаком штабу к началу сборов");
        }
        int SkillSpan(Player p)
        {
            var best=Best(p);
            int span=Math.Min(p.Known?8:16,best==null?16:best.Span);
            return p.Team==Club?Math.Min(span,StaffSkillSpan(p)):span;
        }
        static string Range(int low,int high) {return low==high?low.ToString():low+"–"+high;}
        public string VisibleAttribute(Player p,int value)
        {int span=SkillSpan(p);return Range(Low(value,span),High(value,span));}
        public string Skill(Player p,int i)
        {return VisibleAttribute(p,p.Attributes[i]);}
        public string VisibleFit(Player p)
        { return VisibleFit(p,Style); }
        public string VisibleFit(Player p,int style)
        {
            int span=SkillSpan(p);
            return Range(Hockey.Fit(p,style,v=>Low(v,span)),
                Hockey.Fit(p,style,v=>High(v,span)));
        }
        int RequestedWage(Player p,int years,int role)
        {return Math.Max(1,(int)Math.Ceiling(MarketWage(p)*(p.Team<0?1:1.1))+(2-years)*(p.AgeIn(SeasonYear)>=31?3:2)+(1-role)*3+(p.Team>=0&&years>2&&p.AgeIn(SeasonYear)<24?(years-2)*4:0));}
        int ClubFee(Player p) {return p.Team<0?0:(int)Math.Ceiling(MarketWage(p)*.65)+ReplacementPremium(p);}
        static string MoneyRange(int amount,int span)
        {
            int low=Low(amount,span);
            return low+"–"+(low+span-1)+" млн ₽";
        }
        string FinancialEstimate(Player p,int span)
        {
            string current=p.Team<0?"Свободный агент. Действующего клубного оклада нет.":"Оклад в «"+Hockey.Clubs[p.Team]+"»: "+p.Wage+" млн ₽/сезон ("+(p.Signed?"игровой контракт":p.Source!=null && p.Source.StartsWith("Июльский")?"игровая оценка":"оценка прессы")+").";
            if(p.Team==Club)return current+"\r\nИгрок входит в ваш состав.";
            return current+"\r\nОриентир скаута по окладу: "+MoneyRange(RequestedWage(p,2,1),Math.Max(6,span))+" за сезон (2 года, основной состав).\r\n"+
                (p.Team<0?"Компенсация клубу: 0 ₽.":"Ориентир скаута по компенсации: "+MoneyRange(ClubFee(p),Math.Max(6,span))+" единовременно.");
        }
        public string ReportTerms(Player p)
        {
            var last=Reports.Where(r=>r.PlayerId==p.Id && (r.FinalTerms!=null||r.PreliminaryTerms!=null))
                .OrderBy(r=>r.FinalTerms!=null?r.Span:r.Span*2).ThenByDescending(r=>r.ReadyDay).FirstOrDefault();
            if(last==null)return "Для оценки финансовых условий поручите скауту наблюдение.";
            bool finished=last.FinalTerms!=null;
            return (finished?"Итоговый отчёт":"Предварительный отчёт")+" · "+last.Author+" · "+
                DateOf(finished?last.ReadyDay:last.StartedDay+(last.ReadyDay-last.StartedDay+1)/2)+"\r\n"+
                (last.FinalTerms??last.PreliminaryTerms);
        }
        public string Potential(Player p)
        {
            var report=Best(p);
            if(report!=null || p.Known || p.Team==Club){
                int span=report==null?16:report.Span;
                string source=report==null?"публичная оценка":"отчёт скаута "+report.Author;
                if(p.Team==Club && (report==null || StaffPotentialSpan(p)<span)){
                    span=StaffPotentialSpan(p);source="оценка штаба";
                }
                return Range(Math.Max(p.Overall,Low(p.Ceiling,span)),High(p.Ceiling,span))+" · "+source;
            }
            var work=Reports.Find(r=>r.PlayerId==p.Id && r.ReadyDay>Day);
            return work==null?"Неизвестен":"Отчёт к "+DateOf(work.ReadyDay);
        }
        public void ImportLegacyReports()
        {
            int next=Day;
            foreach(var r in Reports.Where(r=>string.IsNullOrEmpty(r.Author)).OrderBy(r=>r.ReadyDay))
            {
                r.Author=Report.LegacyService; r.Span=8;
                if(r.ReadyDay>Day){r.ReadyDay=next==Day?r.ReadyDay:Math.Max(r.ReadyDay,next+3);next=r.ReadyDay;}
            }
        }
        public string AskStyle(int style)
        {
            if(style==Style) return "Штаб уже использует этот стиль.";
            if(Day-LastStyleDay<3) return "Следующее обсуждение — через "+(3-Day+LastStyleDay)+" дн.";
            LastStyleDay=Day;
            int skill=HeadStyle(Club,style);
            bool accepts=skill+HeadFlex(Club)/5>=81;
            string response=accepts ? "Тренер принял предложение. Новый стиль: "+Hockey.Styles[style]+"." :
                "Тренер отказался: эта система слишком далека от его специализации.";
            if(accepts) Style=style;
            if(accepts) Log(Hockey.Clubs[Club]+" переходит на стиль «"+Hockey.Styles[style]+"».");
            Receive(HeadName(Club),"Ответ по игровой системе",response,Day); return response;
        }
        public string Offer(Player p,int wage,int years,int role,int fee,int bonus=0)
        {
            if(p==null||!Players.Contains(p))return "Выберите хоккеиста.";
            if(p.Retired)return "Игрок завершил карьеру.";
            if(p.Team==Club) return "Игрок уже в вашем клубе.";
            if(!CanRegister(Club,p))return ForeignQuota.KeeperWarning;
            if(bonus<0||bonus>30||wage<1||years<1||years>4||role<0||role>2||fee<0) return "Проверьте условия.";
            if(p.Team<0) fee=0;
            int equivalent=wage+bonus/years;
            if(Payroll(Club)+wage+bonus>SalaryCap) return "Предложение превышает потолок "+SalaryCap+" млн ₽. Раунд не потрачен.";
            if((long)fee+bonus>Cash[Club]) return "Для компенсации и бонуса недостаточно денег. Раунд не потрачен.";
            Talk talk=Talks.Find(t=>t.PlayerId==p.Id);
            if(talk==null) { talk=new Talk{PlayerId=p.Id}; Talks.Add(talk); }
            if(talk.Seller!=-2 && talk.Seller!=p.Team){Talks.Remove(talk);talk=new Talk{PlayerId=p.Id};Talks.Add(talk);}
            talk.Seller=p.Team;
            if(talk.BlockedUntil>Day) return talk.LastReply;
            if(talk.BlockedUntil>0) { talk.Round=0; talk.BlockedUntil=0;talk.WageSteps=talk.FeeSteps=talk.PreviousWage=talk.PreviousFee=0; }
            talk.Round++;
            if(talk.Round>1 && fee>talk.PreviousFee)talk.FeeSteps++;
            if(years!=talk.PreviousYears || role!=talk.PreviousRole)talk.WageSteps=0;
            else if(talk.Round>1 && equivalent>talk.PreviousWage+talk.PreviousBonus/years)talk.WageSteps++;
            talk.PreviousBonus=bonus;talk.PreviousFee=fee;talk.PreviousWage=wage;talk.PreviousYears=years;talk.PreviousRole=role;
            var agent=Quote(p,Club,false,years,role,talk.WageSteps);
            var seller=Quote(p,Club,true,years,role,talk.FeeSteps);
            string reply;
            if(p.Position=="Вратарь" && p.Team>=0 && Players.Count(x=>x.Team==p.Team && x.Position==p.Position)==1)
                reply="Клубу нужен вратарь взамен. Предложите обмен.";
            else if(fee<seller.Accept || equivalent<agent.Accept) reply=(p.Team<0?"":(fee>=seller.Accept?"Клуб согласен на компенсацию "+fee:"Встречный запрос клуба: "+seller.Ask)+" млн ₽.\r\n")+
                (equivalent>=agent.Accept?"Игрок согласен на пакет в среднем "+equivalent:"Встречный запрос агента: "+agent.Ask)+" млн ₽/сезон при предложенных сроке и роли.";
            else if(p.Team<0){
                Talks.Remove(talk);return SubmitFreeAgentOffer(p,Club,wage,years,role,bonus);
            }
            else
            {
                if(p.Team>=0) Cash[p.Team]+=fee;
                Cash[Club]-=fee;
                p.MarketAdjustmentAtSigning=MarketAdjustment(p);
                MovePlayer(p,Club); p.Wage=wage; p.Years=years;p.ContractStartSeason=Date.Month>=6 && Date.Month<8?SeasonYear+1:SeasonYear; p.Role=Hockey.Roles[role]; p.Signed=true;
                p.ClubEntryDay=Day;p.AppearanceDays.Clear();
                p.ReviewFrom=Day;
                Talks.Remove(talk);
                PaySigning(p,bonus);Acquisition(p,32,bonus);reply="Подписан "+p.Name+": "+wage+" млн ₽/сезон, срок "+years+" г., "+p.Role+"."+(bonus==0?"":" Подписной бонус "+bonus+" млн ₽.");
                Log(Hockey.Clubs[Club]+". "+reply);
                Receive(p.Name,"После подписания","Готов присоединиться к команде. Прошу подтвердить мою роль на сборах: "+p.Role+".",Day);
                return reply;
            }
            if(talk.Round>=3)
            {
                talk.BlockedUntil=Day+5;
                reply+=" Сторона завершила переговоры до "+Date.AddDays(5).ToString("dd.MM")+".";
            }
            else reply+=" Можно ответить сейчас. Осталось предложений: "+(3-talk.Round)+".";
            talk.LastReply=reply; Receive("Переговоры · "+p.Name,"Ответ по предложению",reply,Day); return reply;
        }
    }

    public static class Saves
    {
        public static string FileFor(int club)
        {
            return Path.Combine(Path.GetDirectoryName(LegacyFileFor(club)),"v0.10","club-"+club+".xml");
        }
        public static string PreviousFileFor(int club)
        {
            string path=Path.Combine(Path.GetDirectoryName(LegacyFileFor(club)),"v0.9","club-"+club+".xml");
            return File.Exists(path)?path:LegacyFileFor(club);
        }
        public static string LegacyFileFor(int club)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HockeyOfficePrototype","club-"+club+".xml");
        }
        public static void Write(Career c,string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");
            try {
                using(var f=File.Create(tmp)) new XmlSerializer(typeof(Career)).Serialize(f,c);
                if(File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
        public static Career Read(string path)
        {
            using(var f=File.OpenRead(path))
            {
                var career=(Career)new XmlSerializer(typeof(Career)).Deserialize(f);
                PilotRoster.Expand(career);LeagueExpansion.Prepare(career);career.ApplyPlayerModel();career.PrepareStyles();career.RepairNumbers();career.PrepareStaffMarket();
                career.RestoreCalendar();
                career.PrepareAccounts();
                if(career.Players.Any(p=>p.StartingMarketRating==0))career.PrepareMarketOrigins(Career.New(career.Club));
                  career.ImportLegacyJournal();
                career.RestoreClubEntryDays();
                var seed=People.Start().ToDictionary(p=>p.Id);
                foreach(var p in career.Players.Where(x=>x.BirthYear==0 && seed.ContainsKey(x.Id)))p.BirthYear=seed[p.Id].BirthYear;
                foreach(int day in career.Players.Where(p=>p.Team==career.Club).SelectMany(p=>p.AppearanceDays).Distinct())
                    if(!career.MatchDays.Contains(day))career.MatchDays.Add(day);
                foreach(var player in career.Players){player.PrepareDevelopment();player.PreparePhysique();}
                career.ImportLegacyReports();
                career.GrantStarterScout();career.RestoreProgress();
                // Older completed reports had no dated financial snapshot. Permit a new observation.
                foreach(var r in career.Reports.Where(r=>r.ReadyDay>career.Day && r.StartedDay<0))
                    r.StartedDay=career.Day;
                return career;
            }
        }
    }
}
