using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One row is a request for permission, never a second Player or an employment contract.
    public sealed class InternationalBid85
    {
        [XmlAttribute] public string Id, Player;
        [XmlAttribute] public string Intent17,Plan17;
        [XmlAttribute] public int Buyer, Seller, Employer, Owner, End, Pay, Created, Until, Due, Fee, Wage, Years, Role;
        [XmlAttribute] public bool Rights, Reserve, Approved, HumanSeller;
        internal bool Party(int t)=>Buyer==t || Seller==t;
    }

    public partial class Player
    {
        // Source IDs are immutable. After a move the last registration governs the domestic FA pool.
        [XmlAttribute,DefaultValue(0)] public int LastMarket85; // 1 Russia, 2 North America
        [XmlAttribute,DefaultValue(0)] public int ReturnUntil85;
        [XmlAttribute,DefaultValue(0L)] public long ReturnCap85;
    }

    internal static partial class Rules23
    {
        static void RegisterInternational85()
        {
            bool Price(Order o)=>o.Fee>=0 && o.Fee<=500;
            Add("intl85",o=>Only(o,"twyrf") && Price(o) && o.Amount>=1 && o.Amount<=Pay29.MaxWage &&
                o.Years>=1 && o.Years<=4 && o.Role>=0 && o.Role<=2,d=>d.International85());
            Add("rights85",o=>Only(o,"tf") && Price(o),d=>d.International85());
            foreach(var k in new[]{"accept85","cancel85"})
                Add(k,o=>Only(o,"t") && Id(o.Target),d=>d.International85());
        }
    }

    internal sealed partial class Session
    {
        // A private bid must invalidate its counterparty's desk even when the
        // public league version did not change. Do not wake unrelated managers.
        Manager Partner85(Order order)
        {
            InternationalBid85 bid;
            switch(order.Kind)
            {
                case "intl85": case "rights85":
                    bid=game.InternationalBids85.FirstOrDefault(b=>b.Player==order.Target &&
                        b.Buyer==order.Club && b.Rights==(order.Kind=="rights85"));
                    break;
                case "accept85": case "cancel85":
                    bid=game.InternationalBids85.FirstOrDefault(b=>b.Id==order.Target && b.Party(order.Club));
                    break;
                default: return null;
            }
            return bid==null?null:Data.Members.FirstOrDefault(m=>m.Club!=order.Club && bid.Party(m.Club));
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer International85()=>game.InternationalDecision85(o);
    }

    public partial class Career
    {
        public List<InternationalBid85> InternationalBids85=new List<InternationalBid85>();
        public bool ShouldSerializeInternationalBids85()=>InternationalBids85.Count!=0;
        internal bool Reserved85(string id)=>InternationalBids85.Any(b=>b.Player==id && !b.Rights && b.Approved && b.Due>=Day);
        internal bool RightsPending85(string id)=>InternationalBids85.Any(b=>b.Player==id && b.Rights && b.Approved && b.Due>=Day);
        Player Person85(string id)=>FindPro(id)??Draft84?.Unsigned.Find(p=>p.Id==id);
        internal bool Outside85(Player p,int t)=>Nhl82.Is(t)!=(p.Team>=0?Nhl82.Is(p.Team):NhlMarket82(p));
        bool Entry85(Player p,int t)
        {
            var r=Draft84.Find(p.Id);
            return Nhl82.Is(t) && r!=null && r.Held && r.Owner==t && r.Age(CapYear82)>=18 && r.Age(CapYear82)<=24;
        }
        // Fixed game exchange rate: USD 1 = RUB 100. No floating point arithmetic for payments.
        internal static long Cost85(int team,int millions)=>checked((long)millions*(Nhl82.Is(team)?100000L:1000000L));
        static int Rubles85(int team,int wage)=>Nhl82.Is(team)?10*wage:wage;
        int CurrentRubles85(Player p)
        {
            // This is a negotiating reference only. Never reduce the actual
            // guarantee, the two-way minor salary or the acquiring club's ledger.
            if(p.Team<0)return NhlMarket82(p)?p.Anchor64*10:p.Anchor64;
            if(!Nhl82.Is(p.Team))return p.Anchor64;
            var rate=Rate82(p,CapYear82);
            bool reserve=Reserve82.Contains(p);
            long included=reserve && rate.TwoWay && !rate.Medical?0:100000L*p.Included64;
            return (int)Math.Ceiling(Math.Max(0,rate.Cost(reserve)-included)/10000m);
        }

        // A scout can see the agent's demand, not the current private payroll or a latent skill.
        int Ask85(Player p,int team,int years,int role)
        {
            if(Entry85(p,team))return 10;
            bool nhl=Nhl82.Is(team);
            int age=p.AgeIn(SeasonYear);
            double market=MarketWage(p),income=CurrentRubles85(p);
            bool depth=Reserve82.Contains(p);
            int realistic=CredibleRole42(p,team);
            double opportunity=1-.04*Math.Min(role,realistic)+
                .05*Math.Max(0,role-realistic)+(Priority(p)==0?.06:0);
            double term=(years-1)*(age<=23?.035:age>=31?-.025:0);
            double home=(p.NhlCountry82=="RUS" || p.NhlCountry82=="BLR")?.9:1;
            // Going to a first team may be attractive even after a salary cut in reserve.
            double basePay=nhl?Math.Max(90,market*2.35):market*(Lower7(team)?.69:1);
            double floor=income*(p.Team<0?.46:depth?.58:nhl?.93:.79);
            if(!nhl && p.Team<0 && IsForeign(p))
            {
                // A free agent initially still expects an offer closer to his old league.
                int wait=Math.Max(0,Day-p.ClubEntryDay);
                double interest=Math.Max(0,1.0-wait/100.0);
                basePay*=1+interest*(Lower7(team)?.85:.18);
            }
            if(!nhl && depth && !Refuses42(p) && p.ListedUntil42<=Day)
            {
                // Waiving a two-way contract also forfeits the prospect of a call-up.
                var rate=Rate82(p,CapYear82);
                double recall=(Lower7(team)?.54:.20)+.055*Math.Max(0,27-age);
                floor=Math.Max(floor,(Math.Max(rate.Due,rate.Net)-100000L*p.Included64)/10000.0*Math.Min(.95,recall));
            }
            if(!nhl && p.Team>=0 && !depth && !Refuses42(p) && p.ListedUntil42<=Day)
            {
                // A regular NHL shift and a developing player's remaining years have a price.
                // A player returning to a familiar office can accept a smaller premium.
                bool returnHome=ByPlayer21(p).Any(x=>x.Player==p.Id && x.Seller==team && x.Kind=="переход");
                int standing=Roster21(p.Team).Count(x=>x.Team==p.Team && !x.Retired && x.Position==p.Position && Estimate9(team,x)>Estimate9(team,p));
                double security=standing<RoleSlots(p.Position)?1:.35;
                double career=(Lower7(team)?1.05:.24)+.055*Math.Max(0,26-age)+.09*Math.Min(3,Math.Max(0,p.Years-1));
                floor+=income*security*career*(returnHome?.12:1);
            }
            int amount=(int)Math.Ceiling(Math.Max(basePay,floor)*(opportunity+term)*(nhl?1:home)/(nhl?10:1));
            return Math.Max(nhl?NhlRules82.MinOffer(CapYear82+years-1):!Lower7(team) && age>=22?3:1,amount);
        }

        // A quick resale cannot create a profit, including a trip via an intermediate club.
        // Cost basis is the last paid fee, never the annual salary or a converted AAV.
        int Resale85(Player p,bool rights)
        {
            int seller=rights?Holder85(p):p.Team;
            var paid=ByPlayer21(p).LastOrDefault(x=>x.Buyer==seller && x.Player==p.Id &&
                Day-x.Day<365 && (rights?x.Kind=="права НХЛ":x.Kind=="переход" || x.Kind=="свободный агент"));
            return paid==null?500:Math.Max(0,Math.Min(500,paid.Fee));
        }

        int Price85(Player p,bool rights)=>Math.Min(Resale85(p,rights),Valuation85(p,rights));
        int Valuation85(Player p,bool rights)
        {
            int age=p.AgeIn(SeasonYear);
            double value=MarketWage(p);
            if(rights)return Math.Max(1,Math.Min(125,(int)Math.Ceiling(.45*value+Math.Max(0,24-age)*1.5)));
            if(p.Team<0)return 0;
            double years=Math.Min(3,Math.Max(1,p.Years));
            double share=Reserve82.Contains(p)?.15:.38+.15*years;
            if(p.ListedUntil42>Day || Refuses42(p))share*=(Ad87(p)?.Percent??65)/100.0;
            else if(Reserve82.Contains(p) && age<=24)
            {
                // A rebuilding organization loses both cheap depth and years of team control.
                var gm=Office62(p.Team).Manager;
                double upside=Math.Max(0,Observe41(p,p.Team).ExpectedGain);
                share+=Math.Min(.95,(25-age+upside)*(.04+.0008*gm.Youth)+.06*years);
            }
            return Math.Max(1,Math.Min(500,(int)Math.Ceiling(share*value+Math.Max(0,24-age)*1.6)));
        }

        string Timing85(Player p,int buyer,bool rights,DateTime day)
        {
            var r=Draft84.Find(p.Id);
            if((Nhl82.Is(buyer) || rights) && r?.Held==true && day>new DateTime(r.End,6,1))
                return "Права истекут до регистрации. После 1 июня проверьте владельца.";
            if(!rights && p.Team>=0 && (Nhl82.Is(p.Team) || Nhl82.Is(buyer)) && TransferFreeze87(day))return FreezeNote87;
            if(!RegistrationWindow42(buyer,day) || (!rights && p.Team>=0 && !RegistrationWindow42(p.Team,day)))
                return "К регистрации окно будет закрыто. Повторите после "+(rights || Nhl82.Is(buyer) || Nhl82.Is(p.Team)?"1 июля.":"1 июня.");
            if(!rights && p.Team>=0 && p.ContractEnd41>0 && day>=new DateTime(p.ContractEnd41,Nhl82.Is(p.Team)?7:6,1))
                return "К этой дате договор закончится. Проверьте продление или предложите контракт свободному агенту.";
            return null;
        }

        // Read-only eligibility shared with the international desk, the GM and G3.6.
        internal string CanNegotiate85(Player p,int buyer,bool rights=false)
            =>CheckNegotiation85(p,buyer,rights,null);

        // Only a synchronous shortlist can reuse a snapshot of membership.
        // Every command and settlement rechecks the live collections.
        string CheckNegotiation85(Player p,int buyer,bool rights,HashSet<Player> shortlist)
        {
            if(!HasNhl82 || Draft84==null || !Offices7.Contains(buyer))return "В этой карьере нет международного рынка.";
            if(p==null || p.Retired || p.Profile31==null || p.Team==buyer)return "Игрок недоступен. Обновите рынок.";
            var r=Draft84.Find(p.Id);
            if(rights)
            {
                if(!Nhl82.Is(buyer) || r==null || !r.Held || r.Owner==buyer || r.Entry!=0)
                    return "Нет чужих прав НХЛ. Проверьте реестр драфта.";
                if(r.Basis=="qualifying_offer")return "RFA. Дождитесь решения по квалификационному предложению.";
                if(ByPlayer21(p).Any(x=>x.Kind=="права НХЛ" && x.Player==p.Id && Day-x.Day<28))
                    return "Повторная продажа прав доступна через 28 дней после сделки.";
                if(Reserved85(p.Id))return "Уже согласовано освобождение. Дождитесь решения игрока.";
                return null;
            }
            if(!Outside85(p,buyer))return "Используйте внутренний рынок или обмен своей лиги.";
            if(shortlist!=null?!shortlist.Contains(p):!Players.Contains(p) && !Reserve82.Contains(p))
                return p.AffiliateId>0?"Аренда или командировка. Дождитесь отзыва владельцем.":"Сначала владелец должен зарегистрировать взрослый договор.";
            if(p.AgeIn(SeasonYear)<18)return "Международная регистрация доступна с 18 лет.";
            if(p.InSystem || p.Relief || p.ShortUntil>Day || p.WaiverUntil>0 || p.JuniorRights)
                return "Дождитесь окончания командировки, подмены или процедуры отказов.";
            if(p.NextWage41>0 || p.NextTerm41>0)return "Уже подписано продление. Вернитесь после начала нового договора.";
            var a=Identity82(p.NhlId82);
            if(p.LastMarket85==0 && a!=null && (a.Loan!=null || a.External) && (a.End>0?a.End:2027)>SeasonYear)
                return "Внешний договор или аренда. Сначала дождитесь освобождения и подтверждения регистрации.";
            if(p.LastMarket85==0 && !string.IsNullOrEmpty(p.NhlId82) &&
                Obligation82("hold:"+p.NhlId82,true))
                return "Есть внешнее обязательство НХЛ. Дождитесь окончания договора.";
            if(p.LastMarket85==0 && (r?.Basis=="pair_review" || r?.Basis=="hold" || (a?.Held==true || a?.AgentStatus=="RFA" && p.Team<0) && r?.Held!=true && SeasonYear==2026))
                return "Регистрация не подтверждена. Нужна сверка личности или прав.";
            if(Nhl82.Is(buyer))
            {
                if(r?.Held==true)
                {
                    if(r.Owner!=buyer)return "Права НХЛ у «"+Hockey.Clubs[r.Owner]+"». Сначала приобретите права или дождитесь 01.06."+r.End+".";
                    if(r.Basis=="qualifying_offer")return "RFA. Дождитесь окончания квалификационного предложения.";
                    if(CapYear82<r.Year || r.Age(CapYear82)<18)return "Первый договор доступен с 1 июля года допуска.";
                    if(RightsPending85(p.Id))return "Согласована передача прав. Сначала отмените её.";
                }
                else if(Draft84.Pool.Contains(p.Id) || r?.Eligible(Draft84.Year)==true && !r.Blocked)
                    return "Хоккеист доступен для драфта. Дождитесь выбора 27 июня.";
            }
            if(p.Team>=0)
            {
                if(!Offices7.Contains(p.Team))return "Прежний клуб не зарегистрирован. Проверьте состав лиг.";
                if(Nhl82.Is(p.Team))
                {
                    if(OnCall88(p))return "Дождитесь окончания экстренного вызова.";
                    var rate=Rate82(p,CapYear82);
                    if(rate.Medical || Book82(p.Team).Exempt.Contains(p.Id))return "Сначала урегулируйте медицинское исключение НХЛ.";
                    if((rate.Clause??"").Contains("NMC") || (rate.Clause??"").Contains("NTC"))
                        return "Есть NMC/NTC. Дождитесь окончания ограничения.";
                    if(p.LastMarket85==0 && Obligation82(p.Id,false))
                        return "Есть удержание третьего клуба. Дождитесь завершения обязательства.";
                }
                if(LeagueBids24.Any(x=>x.Approved && x.All.Any(l=>l.Id==p.Id)))
                    return "Согласована другая сделка. Дождитесь регистрации или отмены.";
            }
            if(Cooling41(p))return "После перехода действует пауза 28 дней. Вернитесь по её окончании.";
            return null;
        }
    }
}
