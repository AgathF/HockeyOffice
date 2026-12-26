using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One immutable observation per stable club key and completed playing year.
    public sealed class Season72
    {
        [XmlAttribute] public int Key,Year,Rank,Teams,Played,Points,SeriesWon,Home,Graduates,Regulars,Minutes;
        [XmlAttribute] public string League;
        [XmlAttribute] public long Sales,Flow,Debt,Arrears,Rescue,Capacity,Audience;
        // A missing component is -1. Zero is a valid observation.
        public double[] Mark=Enumerable.Repeat(-1d,7).ToArray();
        internal bool Archive23;
        internal double Total => Career.Composite72(Mark);
        internal bool Distress => Mark[1]>=0 && Mark[1]<32 && Mark[2]>=0 && Mark[2]<43 && Rescue>0;
    }

    public partial class Career
    {
        public List<Season72> History72=new List<Season72>();
        public bool ShouldSerializeHistory72()=>History72.Count>0;
        internal static readonly int[] Weights72={35,20,15,10,10,5,5};
        internal static readonly string[] Names72={"Финансовая устойчивость","Спортивные результаты","Посещаемость","Инфраструктура","Коммерческие доходы","Развитие молодёжи","Регион"};
        internal static readonly string[] Help72={"Погасить просрочки и снизить долговую нагрузку","Усилить слабые позиции и проверить звенья","Пересмотреть тарифы и продажи абонементов","Обновить арену, базу и медицинскую службу","Развивать мерч, питание и спонсорство","Дать выпускникам больше игрового времени","Учитывать конкуренцию за зрителя"};
        static double Bound72(double x)=>Math.Round(Math.Max(0,Math.Min(100,x)),2);
        // A sporting observation is always 20% of the index. Only the other
        // components share the remaining 80%. Sport alone cannot grant credit.
        internal static double[] Shares23(double[] marks)
        {
            var shares=new double[Weights72.Length];
            int known=0;
            for(int i=0;i<shares.Length;i++)
                if(i!=1 && marks[i]>=0)known+=Weights72[i];
            if(known==0)return shares;
            if(marks[1]>=0)shares[1]=Weights72[1];
            for(int i=0;i<shares.Length;i++)
                if(i!=1 && marks[i]>=0)shares[i]=Weights72[i]*(100-shares[1])/known;
            return shares;
        }
        internal static double Composite72(double[] marks)
        {
            var shares=Shares23(marks);
            if(!shares.Any(w=>w>0))return -1;
            return shares.Select((w,i)=>w*marks[i]).Sum()/100;
        }

        // Keep a near miss visibly below the programme's exact cut-off.
        internal static string IndexText23(double value)=>value<0?"—":value>=74.995 && value<75?"<75":value.ToString("0.00");

        internal static double Sport23(Season72 h)=>
            Bound72(45d*(h.Teams-h.Rank)/(h.Teams-1)+45d*h.Points/(2*h.Played)+2.5*h.SeriesWon);

        internal Season72[] Window72(int t)
        {
            int first=SeasonYear-3,key=Registry7.Keys[t];
            var rows=History72.Where(h=>h.Key==key && h.Year>=first && h.Year<SeasonYear && h.Played>0)
                .GroupBy(h=>h.Year).Select(g=>g.First()).ToList();
            // Derive only the seasons still in the window. Never backfill the save.
            for(int year=first;year<Math.Min(SeasonYear,Archive22.Start);year++)
            {
                if(rows.Any(old=>old.Year==year))continue;
                var h=Archive22.Result23(t,year);
                if(h!=null)rows.Add(h);
            }
            return rows.OrderBy(h=>h.Year).ToArray();
        }

        double RegionMark23(int t)=>Bound72(27+Arena.All[t].Demand*46+
            Math.Log(1+Market6.Population(t))*4-4*Rivals63(t));

        double SiteMark23(int t)
        {
            var site=Infrastructure63(t);
            return Bound72(.5*site.Condition+18+17*site.Training+Math.Min(15,Accounts[t].Medics*3+Active63(t,Plan63.Rehab)*4));
        }

        internal double[] Average72(Verdict7 v,Season72[] rows)
        {
            var avg=Enumerable.Range(0,7).Select(i=>rows.Where(r=>r.Mark[i]>=0)
                .Select(r=>r.Mark[i]).DefaultIfEmpty(-1).Average()).ToArray();
            if(rows.Length==0 || !rows.All(h=>h.Archive23))return avg;

            // No closed club accounts yet. Use the current licence dossier once,
            // never as three fictional financial years. Test the club's own league
            // here. Admission still requires the separate three-year KHL forecast.
            int t=v.Team;
            avg[6]=RegionMark23(t);
            if(!Offices7.Contains(t))return avg;
            avg[3]=SiteMark23(t);
            var x=v.Finance16;
            if(x!=null)
            {
                long plan=v.Candidate?x.LowerPlan:v.Plan;
                long funds=v.Candidate?x.LowerFunds:v.Funds;
                if(plan>0)
                {
                    double cover=Math.Max(0,Math.Min(1,(double)funds/plan));
                    avg[0]=Bound72(85*cover-40d*(v.Debt+x.Principal)/plan-65d*Finance65[t].Drawn/plan-
                        (x.Late>0 || v.Arrears>0?25:0)-Math.Min(25,Accounts[t].RedDays/4.0));
                }
            }
            return avg;
        }

        internal static string Sources23(Season72[] rows)
        {
            if(rows.Length==0)return "Индекс появится после первого сыгранного сезона. Пропущенные годы не учитываются.";
            if(rows.All(h=>h.Archive23))return "Спорт — из архива. Остальные оценки — по текущим данным клуба и гарантиям в своей лиге.";
            if(rows.Any(h=>h.Archive23))return "Из архива до 2026/27 учтён только спорт. Остальные оценки — по завершённым сезонам карьеры.";
            return "Индекс учитывает только сыгранные сезоны за последние три года.";
        }

        internal void Close72(PeriodGame[] matches)
        {
            if(Room!=null && !World73)return;
            int y=SeasonYear;
            var top=Standings(y);
            var low=VhlTable(y);
            var players=Players.Concat(Farm).Concat(Independent41).GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>g.First());
            foreach(int t in Khl7().Concat(Vhl7()))
            {
                int key=Registry7.Keys[t],id=Registry7.VId(t);
                if(History72.Any(old=>old.Key==key && old.Year==y))continue;
                bool v=Lower7(t);
                var row=ClubRow7(t,y);
                var h=new Season72{Key=key,League=LeagueName7(t),Year=y,Teams=v?low.Length:top.Length,
                    Played=row.Played,Points=row.Points,Rank=1+(v?Array.FindIndex(low,x=>x.Id==id):Array.FindIndex(top,x=>x.Club==t))};
                h.SeriesWon=v?VhlGames.Where(g=>g.Year==y && g.Stage>0 && g.Winner==id).GroupBy(x=>x.Stage).Count(g=>g.Count()>=4)
                    :Series.Count(s=>s.Champion()==t);
                if(row.Played>0)
                {
                    h.Mark[1]=Sport23(h);
                    var use=v?VhlStats.Where(s=>s.Year==y && s.Team==id).Select(s=>new{s.Id,s.Games,s.Minutes})
                        :matches.Where(m=>m.Home==t || m.Away==t).SelectMany(m=>m.Squad.Where(p=>p.Played && m.TeamAt(p.Side)==t))
                            .Select(p=>new{p.Id,Games=1,Minutes=p.IceSeconds/60});
                    var active=use.ToArray();
                    var youth=active.Where(x=>players.ContainsKey(x.Id) && players[x.Id].AgeIn(y)<=23).ToArray();
                    h.Minutes=youth.Sum(x=>x.Minutes);
                    h.Regulars=youth.GroupBy(x=>x.Id).Count(g=>g.Sum(x=>x.Games)>=.35*h.Played);
                    h.Graduates=youth.Where(x=>players[x.Id].VhlClass41!=0 || players[x.Id].JuniorClub41>0).Select(x=>x.Id).Distinct().Count();
                    if(active.Length>0)h.Mark[5]=Bound72(10*h.Regulars+6*h.Graduates+160d*h.Minutes/Math.Max(1,active.Sum(x=>x.Minutes)));
                }
                var arena=Arena.All[t];
                h.Mark[6]=RegionMark23(t);
                if(Offices7.Contains(t))
                {
                    var a=Accounts[t];
                    h.Mark[3]=SiteMark23(t);
                    var entries=a.Journal.Where(x=>x.Day>=August(y) && x.Day<August(y+1)).ToArray();
                    var gates=entries.Where(x=>x.Capacity>0).ToArray();
                    h.Home=gates.Length;h.Capacity=gates.Sum(x=>(long)x.Capacity);h.Audience=gates.Sum(x=>(long)x.Crowd);
                    if(h.Home>0)
                    {
                        double fill=(double)h.Audience/h.Capacity;
                        var prev=History72.FirstOrDefault(x=>x.Year==y-1 && x.Key==key && x.Capacity>0);
                        double trend=prev==null?0:fill-(double)prev.Audience/prev.Capacity;
                        h.Mark[2]=Bound72(78*fill+22*Math.Min(1,h.Audience/(double)h.Home/(v?4000:8500))+15*trend);
                        h.Sales=entries.Sum(x=>x.Tickets+x.Food+x.Drinks+x.Passes+x.Merch+x.Partners);
                        h.Mark[4]=Bound72(75d*h.Sales/(h.Capacity*(double)Math.Max(1,arena.Ticket)*1.35));
                    }
                    h.Arrears=a.Unpaid73;h.Debt=a.Debt;
                    h.Rescue=entries.Sum(x=>x.Rescue73);
                    long outflow=entries.Sum(x=>Math.Max(0,-(x.Net-x.DebtFlow-x.Other)));
                    h.Flow=entries.Sum(x=>x.Net-x.DebtFlow+x.Investment-x.Other-x.Rescue73-Capital21(x));
                    if(entries.Any(x=>x.Salary>0 || x.Operations>0))
                    {
                        double scale=Math.Max(Million,(double)outflow);
                        h.Mark[0]=Bound72(85+65*h.Flow/scale-40*h.Debt/scale-65*h.Rescue/scale-
                            (h.Arrears>0?25:0)-Math.Min(25,a.RedDays/4.0));
                    }
                }
                History72.Add(h);
            }
        }

        internal void AssessHistory72(Verdict7 v,List<string> issues,List<string> advice)
        {
            var rows=Window72(v.Team);
            var avg=Average72(v,rows);
            v.Index72=Composite72(avg);v.Seasons72=rows.Length;
            if(v.Index72<0)return;
            // Keep the baseline neutral for an applicant with no history.
            v.Score+=(v.Index72-50)*.5;
            if(v.Candidate || rows.Length<2 || rows[rows.Length-2].Year!=SeasonYear-2 ||
               rows.Last().Year!=SeasonYear-1 || !rows.Skip(rows.Length-2).All(x=>x.Distress))return;
            v.Warning72=true;
            var prior=Leagues.Reviews.Find(r=>r.Year==SeasonYear-1)?.Cases.Find(x=>x.Team==v.Team);
            v.Review72=rows.Length==3 && rows.All(x=>x.Distress) && prior?.Warning72==true;
            issues.Add(v.Review72?"повторный пересмотр после предупреждения":"предупреждение за устойчивый спад, пустые трибуны и экстренную поддержку");
            advice.Add("до 15 марта представьте гарантии и исправьте слабые направления до следующего ежегодного пересмотра");
            v.Conditional=true;
        }
    }
}
