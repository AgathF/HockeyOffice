using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class Nhl82
    {
        internal const int First=52;
        internal static readonly int[] Teams=Enumerable.Range(First,32).ToArray();
        internal static bool Is(int team)=>team>=First && team<First+32;
        internal static bool West(int team)=>NhlCalendar82.West(team);
        internal static string Stage(int stage)=>stage==0?"Предсезонка НХЛ":stage==1?"НХЛ":"Кубок Стэнли";
        internal static string Division(int team)=>(West(team)?"Запад":"Восток")+" · "+NhlCalendar82.Division(team);
        internal static string[] OfficeRow(int t,string[] r,string kind)
        {
            // Legacy office accounts have integer units. In NHL offices one
            // million game units is $100,000. The CBA ledger stores full dollars.
            string k=t.ToString();
            if(kind=="arena")return new[]{k,r[1],NhlData82.Arenas[t-First],r[5],r[4],"1250",
                (int.Parse(r[7])/100.0).ToString(CultureInfo.InvariantCulture),"88","38"};
            if(kind=="profile")return new[]{k,"Аренда арены · игровая модель","Бюджет собственника · модель НХЛ",
                "1",r[6],"0","1050","18",r[8],r[7],"84"};
            return new[]{k,"Партнёр клуба","Игровая оценка",r[7]};
        }
    }

    public partial class Career
    {
        [XmlAttribute] public bool HasNhl82;
        public bool ShouldSerializeHasNhl82()=>HasNhl82;
        void OpenNhl82(int selected)
        {
            if(!NhlData82.Available)
            {
                if(HasSkills341 || Nhl82.Is(selected))
                    throw new InvalidDataException("Для новой карьеры трёх лиг на хосте нужен локальный пакет Nhl82.dat.");
                return;
            }
            HasNhl82=true;
            foreach(int team in Nhl82.Teams)
            {
                OpenOffice7(team);
                Accounts[team].LastDay=Day;
            }
            LoadNhl82();
            var unique=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in Everyone31().Concat(Reserve82).Concat(DeferredAgents84))
                if(!unique.Add(p.Id))throw new InvalidDataException("Повтор ID при загрузке заявки НХЛ · "+p.Id);
        }

        // Old worlds keep their own offices, rights, accounts and calendar.
        void ExpandLegacy82()
        {
            int n=Hockey.Clubs.Length;
            if(Staff.Length!=Nhl82.First || Cash.Length!=Nhl82.First || OtherPayroll.Length!=Nhl82.First ||
               PracticePlan.Length!=Nhl82.First)throw new InvalidDataException("Нарушена размерность офисов G7.");
            Array.Resize(ref Accounts,n);Array.Resize(ref Staff,n);Array.Resize(ref Cash,n);
            Array.Resize(ref OtherPayroll,n);Array.Resize(ref PracticePlan,n);
            Array.Resize(ref WagePlans41,n);Array.Resize(ref SchoolSpent41,n);
            foreach(int i in Nhl82.Teams){PracticePlan[i]=-1;Accounts[i]=new ClubAccount();Staff[i]=new ClubStaff();}
        }

        [XmlIgnore] Dictionary<int,Fixture[]> dates82=new Dictionary<int,Fixture[]>();
        internal Fixture[] Fixtures82(int team,int year)
        {
            int key=year*100+team;
            Fixture[] result;
            if(!dates82.TryGetValue(key,out result))
                dates82[key]=result=NhlPreseason82(year).Concat(NhlSchedule82(year))
                    .Where(f=>f.Home==team || f.Away==team).OrderBy(f=>f.Day).ToArray();
            return result;
        }

        internal bool Domestic82(int team,Player p)
        {
            if(p==null)return false;
            if(!HasNhl82)return !Nhl82.Is(team);
            if(p.Team>=0)return Nhl82.Is(p.Team)==Nhl82.Is(team);
            return Nhl82.Is(team)==NhlMarket82(p) && !BlockMarket82(p);
        }

        internal string PublicRating82(Player p)
        {
            if(p.Team==Club || !(Nhl82.Is(p.Team) || NhlMarket82(p)))return p.Overall.ToString();
            if(Best(p)==null)return "—";
            int span=SkillSpan(p);
            return Range(Low(p.Overall,span),High(p.Overall,span));
        }

        internal string BudgetHeadline82()
        {
            var v=Count82(Club,CapYear82);
            return "Заявка  "+(v.Used/1e6).ToString("N2")+" / "+(v.Limit(CapYear82)/1e6).ToString("N1")+" млн $\r\n"+
                "Касса  "+(Money(Club)/1e7).ToString("N2")+" млн $";
        }

        internal void Welcome82()
        {
            if(!Nhl82.Is(Club))return;
            int k=Club-Nhl82.First;
            Receive("Правление","План подготовки · "+Hockey.Clubs[Club],
                Nhl82.Division(Club)+"  /  "+Arena.All[Club].Name+"  /  "+Arena.All[Club].Seats.ToString("N0")+" мест\r\n"+
                "Задача на регулярный чемпионат — топ-"+ProfileFor(Club).Target+". Соперник — "+NhlData82.Rivals[k]+
                ". Кубков Стэнли у организации — "+NhlData82.Cups[k]+".\r\n"+
                "В составе показан прогноз, регистрацию предстоит подтвердить. Откройте «Заявка НХЛ», проверьте резерв, обязательства и лимит перед началом сезона. "+
                "Предсезонные матчи назначены автоматически. С 29 сентября — 84 матча регулярного чемпионата.\r\n"+
                "Ведомость ведётся в USD. В общих редакторах одна расчётная единица соответствует 100 000 USD.",Day);
        }

        void DevelopReserve82()
        {
            foreach(var p in Reserve82.Where(p=>!p.Retired))
            {
                p.LastSeasonGames=0;
                AgeSeason33(p);
                if(p.AgeIn(SeasonYear)<24 && p.Overall<p.Ceiling)
                    p.MinutesCredit=Math.Min(104,p.MinutesCredit+8);
            }
        }

        void RenewNhl82()
        {
            int year=Date.Year;
            foreach(int team in Nhl82.Teams)
            {
                var signed=Players.Concat(Reserve82).Where(p=>p.Team==team&&!p.Retired).OrderByDescending(p=>p.Overall).ToArray();
                foreach(var p in signed)
                {
                    if(NextDeal82(p,year))continue;
                    if(p.ContractEnd41>year){p.Years=p.ContractEnd41-year;continue;}
                    bool reserve=Reserve82.Contains(p);
                    // The initial game has no complete RFA arbitration or draft.
                    // Ordinary negotiated extensions take precedence over bridge offers.
                    if(p.NextWage41>0 || (!Managed(team) && !reserve && p.AgeIn(year)<38) ||
                       (reserve && p.AgeIn(year)<29))
                    {
                        bool negotiated=p.NextWage41>0;
                        if(negotiated){p.Wage=p.NextWage41;p.Role=Hockey.Roles[p.NextRole41];}
                        else p.Wage=Math.Max(NhlRules82.MinOffer(year),p.Wage);
                        p.Years=negotiated?Math.Max(1,p.NextTerm41):1;
                        p.Signed=true;p.ContractStartSeason=year;
                        StartContract41(p);
                        Route5(p,negotiated?"Продление":"Короткий договор НХЛ",team,team,Hockey.Clubs[team],Hockey.Clubs[team],"НХЛ","НХЛ");
                        continue;
                    }
                    EndPlayerCommitments(p);
                    if(reserve){Reserve82.Remove(p);Players.Add(p);}
                    p.Signed=false;p.Team=-1;p.Years=0;p.AffiliateId=0;
                    Route5(p,"Истечение договора НХЛ",team,-1,Hockey.Clubs[team],"Свободный агент","НХЛ",null);
                    if(Managed(team))MailTo(team,"Спортивный отдел","Контракт истёк",p.Name+" вышел на рынок НХЛ.",Day);
                }
            }
        }
    }
}
