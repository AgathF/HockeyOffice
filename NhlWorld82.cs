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
            if(Nhl82.Is(team) && Draft84?.Find(p.Id)?.Held==true)return false;
            return Nhl82.Is(team)==NhlMarket82(p) && !BlockMarket82(p);
        }

        internal string PublicRating82(Player p)
        {
            return Rating36(p);
        }

        internal string BudgetHeadline82()
        {
            var v=Count82(Club,CapYear82);
            return "Заявка  "+(v.Used/1e6).ToString("N2")+" / "+(v.Limit(CapYear82)/1e6).ToString("N1")+" млн $\r\n"+
                "Бюджет  "+(Money(Club)/1e7).ToString("N2")+" млн $";
        }

        internal void Welcome82()
        {
            if(!Nhl82.Is(Club))return;
            var problem=SummerIssue13(Count82(Club,CapYear82),CapYear82);
            if(problem!=null)Receive("Регистратор НХЛ","Превышен летний лимит",problem+
                " В «Заявке НХЛ» выберите недоступного игрока и «Заявить LTIR», если есть основания. Разрешение в игре моделируется.",Day);
            int k=Club-Nhl82.First;
            Receive("Правление","План подготовки · "+Hockey.Clubs[Club],
                Nhl82.Division(Club)+"  /  "+Arena.All[Club].Name+"  /  "+Arena.All[Club].Seats.ToString("N0")+" мест\r\n"+
                "Задача на регулярный чемпионат — топ-"+ProfileFor(Club).Target+". Соперник — "+NhlData82.Rivals[k]+
                ". Кубков Стэнли у организации — "+NhlData82.Cups[k]+".\r\n"+
                "В составе показан прогноз, регистрацию предстоит подтвердить. Откройте «Заявка НХЛ», проверьте резерв, обязательства и лимит перед началом сезона. "+
                "Предсезонные матчи назначены автоматически. С 29 сентября — 84 матча регулярного чемпионата.\r\n"+
                "Ведомость ведётся в USD. В общих редакторах одна расчётная единица соответствует 100 000 USD.",Day);
        }

        // A bridge is an AI fallback on 1 July, after the draft. Reserve
        // minimum salaries for the rest of the lineup, accounting for players
        // who already have a future contract and those signed earlier today.
        bool Bridge86(Player p,bool reserve,int year,int offer)
        {
            int t=p.Team;
            if(reserve && p.AgeIn(year)>=29 && !(Keeper42(p) && p.AgeIn(year)<35 &&
               Main82(t).Concat(Subs82(t)).Count(x=>Keeper42(x) && x!=p && x.ContractEnd41+x.NextTerm41>year)<3) || !reserve && ((Managed(t) && !Assisted(t)) || p.AgeIn(year)>=38))return false;
            long amount=offer*100000L;
            long charge=ExtensionRate86(p,year,offer).Charge(reserve);
            var active=Main82(t).Where(x=>x!=p && (x.ContractEnd41+x.NextTerm41>year || Known82(x,year)!=null)).ToArray();
            var bench=Subs82(t).Where(x=>x!=p && (x.ContractEnd41+x.NextTerm41>year || Known82(x,year)!=null)).ToArray();
            // Summer assistance may keep a starter for one year only at a thin position.
            // Count contracts already renewed in this loop as well as future deals.
            if(!reserve && Managed(t) && active.Concat(bench).Count(x=>x.Position==p.Position &&
                x.ReturnDay<=Day)>=RoleSlots(p.Position))return false;
            var kept=Count82(t,year,active,bench);
            int missing=CapPositions82.Sum(role=>Math.Max(0,RoleSlots(role)-active.Count(x=>x.Position==role)-
                (!reserve && p.Position==role?1:0)));
            if(kept.Used+charge+missing*NhlRules82.Minimum(year)>kept.Limit(year))return false;
            if(Managed(t) || reserve || p.AgeIn(year)<31)return true;
            if(bench.Any(x=>x.Position==p.Position && x.AgeIn(year)<=24 && x.ReturnDay<=Day &&
                Estimate9(t,x)>=Estimate9(t,p)-1 && Rate82(x,year).Net<=amount) &&
                kept.Floor+RateFloor88(year,bench,p.Position)>=NhlRules82.Lower(year))return false;
            if(kept.Floor<NhlRules82.Lower(year))return true;
            var plan=Plan419(t);
            return plan.Youth<=plan.Win || !bench.Any(x=>x.Position==p.Position && x.AgeIn(year)<=25 &&
                x.ReturnDay<=Day && Estimate9(t,x)>=Estimate9(t,p)-2 && Rate82(x,year).Net<amount);
        }

        void RenewNhl82()
        {
            int year=Date.Year;
            foreach(int team in Nhl82.Teams)
            {
                var signed=Players.Concat(Reserve82).Where(p=>p.Team==team&&!p.Retired)
                    .OrderByDescending(p=>Estimate9(team,p)+(p.ContractEnd41<=year?Retain64(p):0)).ToArray();
                foreach(var p in signed)
                {
                    if(NextDeal82(p,year))continue;
                    if(p.ContractEnd41>year){p.Years=p.ContractEnd41-year;continue;}
                    bool reserve=Reserve82.Contains(p);
                    // Bridge agreements are a simplification pending full RFA arbitration.
                    // Ordinary negotiated extensions take precedence over bridge offers.
                    int anchor=Math.Max(NhlRules82.MinOffer(year),p.Anchor64);
                    int bridge=anchor+ImportanceFor64(p).Extra(anchor);
                    if(p.NextWage41>0 || Bridge86(p,reserve,year,bridge))
                    {
                        bool negotiated=p.NextWage41>0;
                        if(negotiated)ActivateExtension64(p,year);
                        else
                        {
                            p.Wage=bridge;p.Years=1;
                            p.Signed=true;p.ContractStartSeason=year;
                            StartContract41(p,bridge-anchor);
                        }
                        Route5(p,negotiated?"Продление":"Короткий договор НХЛ",team,team,Hockey.Clubs[team],Hockey.Clubs[team],"НХЛ","НХЛ");
                        continue;
                    }
                    EndPlayerCommitments(p);
                    if(reserve){Reserve82.Remove(p);Players.Add(p);}
                    p.Signed=false;p.Team=p.LocationClub=-1;p.Years=0;p.AffiliateId=0;
                    p.Spell64=null;
                    Route5(p,"Истечение договора НХЛ",team,-1,Hockey.Clubs[team],"Свободный агент","НХЛ",null);
                    if(Managed(team))MailTo(team,"Спортивный отдел","Контракт истёк",p.Name+" вышел на рынок НХЛ.",Day);
                }
            }
        }
    }
}
