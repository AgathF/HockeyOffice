using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Terminal records have no mutable profile, salary or scouting payload.
    public sealed class Exit9
    {
        [XmlAttribute] public string Id, Name, Position;
        [XmlAttribute] public int Year, Day, School, BirthYear, BirthMD;
        [XmlAttribute,DefaultValue(false)] public bool ModelBirth;
    }

    public partial class Player
    {
        [ScriptIgnore,XmlAttribute,DefaultValue(0)] public int SearchStop9, BreakUntil9, Returns9;
    }

    public partial class Career
    {
        [ScriptIgnore] public List<Player> Outside9=new List<Player>();
        [ScriptIgnore] public List<Exit9> Exits9=new List<Exit9>();
        public bool ShouldSerializeOutside9()=>Outside9.Count!=0;
        public bool ShouldSerializeExits9()=>Exits9.Count!=0;

        internal void ValidateExits9()
        {
            if(Outside9.Count+Exits9.Count==0)return;
            var ids=new HashSet<string>(Everyone31().Concat(Reserve82).Concat(DeferredAgents84).Select(p=>p.Id));
            if(Draft84!=null)ids.UnionWith(Draft84.Unsigned.Select(p=>p.Id));
            foreach(var p in Outside9)
            {
                if(p==null || string.IsNullOrEmpty(p.Id) || !ids.Add(p.Id) || p.Retired || p.Signed || p.JuniorRights || p.Holder9>0 ||
                    p.Team>=0 || p.InSystem || p.BreakUntil9<=0 || p.Search9!=0 || p.AssignedDay>Day ||
                    Draft84?.Find(p.Id)?.Held==true)
                    throw new InvalidDataException("Проверьте статус игрока вне лиг.");
                p.Profile31?.Check(p,Day);
                p.Progress33?.Check(Day);
            }
            foreach(var p in Exits9)
                if(p==null || string.IsNullOrEmpty(p.Id) || !ids.Add(p.Id) || p.Day>Day || p.Year>SeasonYear)
                    throw new InvalidDataException("Повтор ID или неверная дата выбытия.");
        }

        static bool Alumnus9(Player p)=>p.School9 || p.JuniorClub41>0 || p.VhlClass41!=0 ||
            p.Id.StartsWith("intake-",StringComparison.Ordinal) || p.Id.StartsWith("academy-",StringComparison.Ordinal) ||
            p.Id.StartsWith("rookie-",StringComparison.Ordinal);

        bool Committed9(Player p)=>p.Holder9>0 || PendingYouth9(p.Id) || Reserved85(p.Id) || RightsPending85(p.Id) ||
            Draft84?.Find(p.Id)?.Held==true || Draft84?.Pool.Contains(p.Id)==true ||
            AgentOffers.Any(o=>o.PlayerId==p.Id && o.Due>=Day) ||
            InternationalBids85.Any(b=>b.Player==p.Id && (b.Until>=Day || b.Due>=Day)) ||
            LeagueBids24.Any(b=>b.Until>=Day && b.All.Any(x=>x.Id==p.Id));

        // Use the nearest available labour market as a proxy for interest. Do
        // not let the choice of user-controlled club choose the observer.
        int ReachExit9(Player p)
        {
            var clubs=Playing16.Where(t=>!Nhl82.Is(t)).OrderBy(t=>t).ToArray();
            int team=clubs.Length==0?0:clubs[Health.Risk(p.Id+"/exit-market")%clubs.Length];
            int need=Players.Count(q=>q.Team==team && !q.Retired && q.Position==p.Position)<RoleSlots(p.Position)?9:0;
            int games=Math.Max(PublicGames36(p),p.Progress33?.Appearances??0);
            double merit=(MarketRating36(team,p)-55)*1.6 + Math.Min(18,games*.65) +
                Math.Min(12,p.CareerCups.Count*4) + need - Math.Max(0,p.AgeIn(SeasonYear)-24)*2.5 -
                Math.Min(19,Math.Max(0,p.ReturnDay-Day)*.20 + p.RecoveryLoss*1.5);
            return (int)Measurements.Bound(23+merit,4,94);
        }

        int OpenMarketDay9(int day)
        {
            var date=Fixture.Start.AddDays(day);
            // Defer a closed-window return until negotiations can lead to a contract.
            return (date.Month==1 && date.Day>25 || date.Month>1 && date.Month<6) ? (new DateTime(date.Year,6,1)-Fixture.Start).Days : day;
        }

        void SetSearch9(Player p)
        {
            if(p.Search9==0)p.Search9=Day+1;
            int days=36+ReachExit9(p)+(int)(40*Development33.Sample(p.Id,BargainingSeed+p.Search9,"search"));
            p.SearchStop9=OpenMarketDay9(p.Search9-1)+days;
        }

        void CloseSearch9(Player p)
        {
            p.Search9=p.SearchStop9=p.BreakUntil9=0;
            if(AgentOffers.Any(o=>o.PlayerId==p.Id))
                NotifyBidders(AgentOffers.Where(o=>o.PlayerId==p.Id).ToArray(),p,"Срок предложения истёк.");
            ForManagers(()=>{ClearNegotiations42(new[]{p});Watchlist.Remove(p.Id);});
            LeagueBids24.RemoveAll(b=>b.Until<Day && b.All.Any(x=>x.Id==p.Id));
            InternationalBids85.RemoveAll(b=>b.Player==p.Id && b.Until<Day && b.Due<Day);
            EndPlayerCommitments(p);
        }

        void ArchiveExit9(Player p,bool away)
        {
            if(away)Route5(p,"завершение карьеры",-1,-1,"Вне лиг","Завершил карьеру",null,null,"Игрок");
            RetirePro(p);
            // Keep the full retired player available for a trainee's career card.
            if(Graduates.Any(x=>x.FromId==p.Id))
            {
                if(!Players.Contains(p))Players.Add(p);
                return;
            }
            Players.Remove(p);
            Exits9.Add(new Exit9{Id=p.Id,Name=p.Name,Position=p.Position,School=p.JuniorClub41,
                Year=SeasonYear,Day=Day,BirthYear=p.BirthYear,BirthMD=p.BirthMD9,ModelBirth=p.ModelBirth9});
        }

        internal void SearchDay9()
        {
            foreach(var p in Players.Where(x=>x.Search9>0).ToArray())
            {
                if(p.Team>=0 || p.Signed || p.JuniorRights || p.InSystem || p.Retired)
                {
                    p.Search9=p.SearchStop9=p.Returns9=0;
                    continue;
                }
                if(p.SearchStop9==0)SetSearch9(p); // published G9.1/2 searches
                if(Day<p.SearchStop9 || p.ContractEnd41>FinanceYear41 || p.NextTerm41>0 || p.WaiverUntil>0 ||
                    p.Relief || p.ShortUntil>0 || p.AppearanceDays.Contains(Day) || p.LastFarmGame==Day ||
                    BlockMarket82(p) || Committed9(p))continue;
                int demand=ReachExit9(p);
                double draw=Development33.Sample(p.Id,BargainingSeed+p.Search9,"outside");
                CloseSearch9(p);
                if(p.Returns9>0 || p.AgeIn(SeasonYear)>=36 || draw>.48+.005*demand)
                {
                    ArchiveExit9(p,false);
                    continue;
                }
                Players.Remove(p);
                p.AssignedDay=Day;
                p.BreakUntil9=OpenMarketDay9(Day+350-2*demand);
                Outside9.Add(p);
                Route5(p,"Пауза вне лиг",-1,-1,"Свободный агент","Вне лиг",null,null,"Игрок");
            }
            foreach(var p in Outside9.ToArray())
            {
                if(p.BodyYear9<SeasonYear && p.AssignedDay<August(SeasonYear))
                {
                    p.Body9(SeasonYear);
                    AgeSeason33(p);
                }
                if(Day<p.BreakUntil9)continue;
                int days=Math.Max(0,Day-Math.Max(p.ReturnDay,p.AssignedDay));
                if(days>0 && p.AgeIn(SeasonYear)<=25)Earn33(p,false,18*Math.Min(1,days/365.0));
                Outside9.Remove(p);
                int demand=ReachExit9(p);
                bool returns=p.ReturnDay<=Day && Development33.Sample(p.Id,BargainingSeed+p.AssignedDay,"comeback")<.10+.007*demand;
                p.BreakUntil9=0;
                if(!returns){ArchiveExit9(p,true);continue;}
                p.Returns9++;
                p.AssignedDay=Day;
                Players.Add(p);
                SetSearch9(p);
                Route5(p,"Возврат на рынок",-1,-1,"Вне лиг","Свободный агент",null,null,"Игрок");
            }
        }
    }
}
