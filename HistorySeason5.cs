using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class Season5
    {
        [XmlAttribute] public string League,Score;
        [XmlAttribute] public int Year,Day,Champion,Runner,First;
        [XmlElement("Club")] public List<Club5> Clubs=new List<Club5>();
        [XmlElement("Prize")] public List<Prize5> Prizes=new List<Prize5>();
        [XmlElement("Growth")] public List<Growth5> Development=new List<Growth5>();
        internal string Name(int t){return Clubs.FirstOrDefault(x=>x.Team==t)?.Name??History5.Missing;}
        internal string Headline {get{return Name(Champion)+"   "+Score+"   "+Name(Runner);}}
    }
    public sealed class Growth5
    {
        [XmlAttribute] public string Id,Owner,From,To;
        // Zero marks legacy rows which may contain a private exact value.
        [XmlAttribute] public int Observer9;
        public bool ShouldSerializeObserver9()=>Observer9!=0;
    }
    public sealed class Badge5
    {
        [XmlAttribute] public int Year,Number,Team;
        [XmlAttribute] public string Owner;
    }
    public sealed class Club5
    {
        [XmlAttribute] public string Name,Owner,Limits;
        [XmlAttribute] public int Team,Rank,Conference;
        [XmlAttribute] public long Wage,Cap,Cash,Debt;
    }

    internal static partial class History5
    {
        internal static string Round(YearStats5 stats,int team)
        {
            var s=stats.Series.Where(x=>x.Home==team || x.Away==team).OrderByDescending(x=>x.Stage).FirstOrDefault();
            if(s==null)return stats.Series.Count>0?"Вне плей-офф":Missing;
            if(s.Stage==5 && s.Champion()==team)return "Кубок Гагарина";
            return Career.StageName(s.Stage)+"  "+s.Wins(team)+":"+s.Wins(s.Home==team?s.Away:s.Home);
        }
        internal static string Results(YearStats5 stats,int team)
        {
            var row=stats.Table.FirstOrDefault(x=>x.Club==team);
            if(row==null)return Club(team)+(Nhl82.Is(team)?" · НХЛ":" · ВХЛ");
            return stats.Clubs[team]+" · "+(row.Played==0?"нет игр регулярки":Rank(stats,team)+" место, "+row.Points+" очк.")+
                " · "+Round(stats,team);
        }
        internal static int Rank(YearStats5 stats,int team)
        {
            return Array.FindIndex(stats.Table,x=>x.Club==team)+1;
        }
        internal static int Conference(YearStats5 stats,int team)
        {
            return stats.Table.TakeWhile(x=>x.Club!=team).Count(x=>stats.Table.First(r=>r.Club==team).West==x.West)+1;
        }
        internal static string Millions(long value){return (value/1000000.0).ToString("0.##");}
        internal static string MainMoves(Career c,int year,int day)
        {
            var moves=Moves(c,year).Where(x=>x.HasLeague(K) && x.Day>=0 && x.Day<=day && (x.Fee!=0 || x.Kind.Contains("обмен")))
                .OrderByDescending(x=>Math.Abs((long)x.Fee)).ThenByDescending(x=>x.Assets.Length).Take(3);
            return string.Join("\r\n",moves.Select(d=>d.Route+" · "+d.Side(false)+(d.Side(true)==""?"":" ⇄ "+d.Side(true))+" · "+d.Amount));
        }
        internal static string Summary(Career c,YearStats5 stats,Season5 season,int team)
        {
            var lines=new List<string>();
            lines.Add("Кубок Гагарина   ·   "+season.Headline);
            if(season.First>=0)lines.Add("Регулярный чемпионат   ·   "+season.Name(season.First));
            foreach(bool west in new[]{true,false})
            {
                var leaders=stats.Table.Where(r=>r.Played>0 && r.West==west).Take(3);
                lines.Add((west?"Запад":"Восток")+"   ·   "+string.Join("   /   ",leaders.Select(r=>season.Name(r.Club)+" "+r.Points)));
            }
            if(team>=0)lines.Add("\r\nВаш клуб   ·   "+Results(stats,team));
            foreach(int stage in new[]{1,2})
            {
                var top=stats.Leaders(stage).Take(3);
                lines.Add("\r\n"+(stage==1?"Регулярка":"Плей-офф")+"   ·   лидеры по очкам");
                lines.AddRange(top.Select(x=>x.Label));
            }
            lines.Add("\r\nНаграды   ·   выбор игровой модели");
            lines.AddRange(season.Prizes.Where(p=>p.Player && !p.Medal && p.Code!="star" || p.Code=="coach")
                .Select(p=>p.Title+(p.Additional?" (игра)":"")+"   ·   "+p.Name));
            var stars=season.Prizes.Where(x=>x.Code=="star").ToList();
            if(stars.Count>0)lines.Add("\r\nЗолотой шлем   ·   "+string.Join(", ",stars.Select(x=>x.Name)));
            var achievements=stats.Best.Where(r=>r.Title=="Очки" || r.Title=="Спасения" || r.Title=="Победы подряд");
            if(achievements.Any())lines.Add("\r\nЛучшие результаты сезона");
            lines.AddRange(achievements.Select(r=>(r.Stage==1?"РЧ":"ПО")+" · "+r.Title+" · "+r.Name+" · "+r.Result));
            string market=MainMoves(c,season.Year,season.Day);
            if(market!="")lines.Add("\r\nКрупные переходы\r\n"+market);
            if(team>=0 && season.Clubs.Any(x=>x.Team==team))lines.Add("\r\n"+season.Clubs.First(x=>x.Team==team).Limits);
            if(c.SeasonNews7(season.Year)!=null)lines.Add("\r\nДопуск на следующий сезон · "+c.SeasonNews7(season.Year));
            return string.Join("\r\n",lines);
        }
    }

    public partial class Career
    {
        [XmlArrayItem("Season")] public List<Season5> Seasons5=new List<Season5>();
        [XmlArrayItem("Badge")] public List<Badge5> DatedBadges5=new List<Badge5>();
        public int LimitNotice5;
        internal Season5 Closed5(int year,string league=History5.K)
        {
            return Seasons5.FirstOrDefault(x=>x.Year==year && x.League==league);
        }
        // Read-only integration seam. These codes do not settle bonuses, edit
        // LastHonour41, CareerCups or contracts, or re-award profile badges.
        internal string[] Achievements5(string id,int year,string league=History5.K)
        {
            var s=Closed5(year,league);
            return s==null?new string[0]:s.Prizes.Where(x=>x.Player && x.Id==id).Select(x=>x.Code).Distinct().ToArray();
        }
        internal IEnumerable<string[]> Honours5(int year,IEnumerable<PeriodGame> games)
        {
            var s=Closed5(year);
            if(s==null)return SeasonHonours.Rows(games.Where(g=>!Nhl82.Is(g.Home)));
            return s.Prizes.Where(x=>!x.Medal).Select(x=>new[]{x.Title+(x.Additional?" · игра":""),x.Name,x.Result});
        }
        internal string LimitReport5(int team,int year)
        {
            int y=year+1;
            long cap=FutureCap41(team,y),floor=0;
            foreach(var p in ContractsOf41(team).Where(x=>!x.InSystem))
            {
                int ad;
                int total=WageYear41(p,y+1,out ad);
                if(total<=0)continue;
                floor+=Math.Max(0,WageRub29(p,y)-(ad+(p.ContractEnd41>y?p.TermsG41?.Extra??0:0))*Million41);
            }
            int oldCap=KhlRules41.Ceiling(year),newCap=KhlRules41.Ceiling(y);
            int oldFloor=KhlRules41.Floor(year),newFloor=KhlRules41.Floor(y);
            string Change(int a,int b){return a+" → "+b+" ("+(b-a).ToString("+0;-0;0")+")";}
            return "С "+KhlRules41.Start(y).ToString("dd.MM.yyyy")+"   ·   млн ₽   ·   потолок "+Change(oldCap,newCap)+"   ·   пол "+Change(oldFloor,newFloor)+
                "\r\nПодписано под потолком "+History5.Millions(cap)+" · освободить "+History5.Millions(Math.Max(0,cap-newCap*Million41))+
                "\r\nЗарплаты основы ≈ "+History5.Millions(floor)+" · до пола ещё ≈ "+History5.Millions(Math.Max(0,newFloor*Million41-floor))+
                "\r\nПрогноз по текущему составу без будущих заявок. Экономика → Бюджет.";
        }
        internal void Remind5()
        {
            int y=SeasonYear;
            if(LimitNotice5>=y || Date!=KhlRules41.End(y).AddDays(-3) ||
                KhlRules41.Ceiling(y)==KhlRules41.Ceiling(y+1) && KhlRules41.Floor(y)==KhlRules41.Floor(y+1))return;
            LimitNotice5=y;
            ForManagers(()=>{if(!Nhl82.Is(Club))Receive("Финансовая служба","Новые лимиты · "+SeasonName(y+1),LimitReport5(Club,y),Day);});
        }
        internal void Close5()
        {
            if(Closed5(SeasonYear)!=null || !Series.Any(x=>x.Stage==5 && x.Champion()>=0))return;
            var stats=Stats5(SeasonYear);
            var final=stats.Final;
            int champion=final.Champion(),runner=champion==final.Home?final.Away:final.Home;
            var s=new Season5 {Year=SeasonYear,Day=Day,League=History5.K,Champion=champion,Runner=runner,
                First=stats.Table.FirstOrDefault(r=>r.Played>0)?.Club??-1,Score=final.Wins(champion)+":"+final.Wins(runner)};
            foreach(int t in Khl7())
            {
                var budget=Limits41(t);
                s.Clubs.Add(new Club5 {Team=t,Name=History5.Club(t),Rank=History5.Rank(stats,t),Conference=History5.Conference(stats,t),
                    Cap=budget.Cap,Wage=budget.Payroll,Cash=Money(t),Debt=Accounts[t].Debt});
            }
            Awards5.Grant(this,stats,s);
            ForManagers(()=>{
                if(Lower7(Club) || Nhl82.Is(Club))return;
                var club=s.Clubs.First(x=>x.Team==Club);
                club.Owner=Badges.Key;
                club.Limits=LimitReport5(Club,SeasonYear);
                foreach(var p in Players.Concat(Farm).Where(x=>x.Team==Club && !x.Retired && x.Opening?.Year==SeasonYear && x.Opening.Team==Club))
                {
                    s.Development.Add(new Growth5{Id=p.Id,Owner=Badges.Key,Observer9=Club+1,
                        From=PriorBand9(Club,p,out int start,out int lo,out int hi) && lo<hi?lo+"–"+hi:"—",To=Rating36(p)});
                }
            });
            Seasons5.Add(s);
            Log("Итоги "+SeasonName(s.Year)+"\r\n"+History5.Summary(this,stats,s,-1));
            ForManagers(()=>Receive("КХЛ","Итоги сезона · "+SeasonName(s.Year),History5.Summary(this,stats,s,Nhl82.Is(Club)?-1:Club),Day));
        }
    }
}
