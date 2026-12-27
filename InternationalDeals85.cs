using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace HockeyOffice
{
    public partial class Career
    {
        int Holder85(Player p)=>Draft84.Find(p.Id)?.Owner??-1;

        string SellerIssue85(Player p,int seller)
        {
            if(seller<0)return null;
            if(Nhl82.Is(seller))
            {
                var left=Count82(seller,CapYear82,Main82(seller).Where(x=>x!=p),Subs82(seller).Where(x=>x!=p));
                if(left.Goalies<2 || left.Defenders<6 || left.Forwards<12)
                    return "Прежнему клубу нужна замена для полной заявки. Дождитесь пополнения.";
                if(left.Floor<NhlRules82.Lower(CapYear82) && left.Floor<Count82(seller,CapYear82).Floor)
                    return "Прежний клуб не пройдёт проверку пола зарплат НХЛ. Дождитесь изменения состава.";
            }
            else
            {
                var pool=Lower7(seller)?Eligible73(seller):Players.Where(x=>x.Team==seller && !x.Retired && !x.Relief);
                if(pool.Count(x=>x!=p && x.Position==p.Position && x.ReturnDay<=Day)<RoleSlots(p.Position))
                    return "Клубу не хватает замены на этой позиции. Вернитесь после пополнения.";
                if(Issue41(seller,null,p,international:true)!=null)return "Освобождение нарушит лимиты прежнего клуба. Дождитесь изменения ведомости.";
            }
            return null;
        }

        string BuyerIssue85(Player p,int t,int fee,int wage,int years,int role,bool rights)
        {
            if(fee<0 || fee>500 || (p.Team<0 && !rights && fee!=0))return "Проверьте компенсацию. За свободного агента она не взимается.";
            if(fee>Resale85(p,rights))return "Перепродажа в первый год. Максимум "+Resale85(p,rights)+" млн RUB. Уменьшите компенсацию.";
            if(fee>0 && Accounts[t].Unpaid73>0)return "Сначала погасите задержанные зарплаты.";
            if(fee>0 && Available14(t)<Cost85(t,fee))return PaymentShortage(t,"компенсацию клубу",Cost85(t,fee));
            if(rights)return Limited20(t)?Room20(t,AnnualWages(t),Cost85(t,fee),Cost85(t,fee)):null;
            if(years<1 || years>4 || wage<1 || wage>Pay29.MaxWage || role<0 || role>2)return "Проверьте оклад, срок и роль.";
            if(Entry85(p,t) && (wage!=10 || years!=EntryYears84(Draft84.Find(p.Id).Age(CapYear82))))
                return "Для первого договора действуют фиксированные срок и оклад. Запросите условия ещё раз.";
            if(Nhl82.Is(t))
            {
                if(Main82(t).Count()+Subs82(t).Count()>=50)return "В НХЛ заняты 50 договоров. Освободите место в организации.";
                // As in G8.4, role 0 on a first contract is a two-way reserve assignment.
                // The minor salary is below the buried threshold, with zero active charge.
                if(Entry85(p,t) && role==0)
                    return Money(t)-Cost85(t,fee)<925000L?"Оставьте средства на ставку резерва.":null;
                if(Count82(t,CapYear82).Active>=MaxActive82(CapYear82))return "Заняты 23 места НХЛ. Переведите игрока в резерв.";
            }
            else
            {
                if(!Quota85(t,p))return Registration73(t,p)??ForeignQuota.KeeperWarning;
                // KHL skaters count on the match sheet. Quota85 checks keepers and VHL registration.
            }
            string issue=Issue41(t,p,null,wage,years,fee:Nhl82.Is(t)?0:fee,automated:!Managed(t),international:true);
            if(issue!=null)return issue;
            if(!Managed(t) && Money(t)-Cost85(t,fee)<wage*Million41/12)
                return "Штаб не подтверждает расход. Нужен запас на выплату зарплаты.";
            return null;
        }

        // All fallible business checks precede any roster, history or journal write.
        internal string CanClose85(Player p,int t,int fee,int wage,int years,int role,bool rights,DateTime registration)
        {
            string reason=CanNegotiate85(p,t,rights);
            if(reason!=null)return reason;
            reason=Timing85(p,t,rights,registration)??BuyerIssue85(p,t,fee,wage,years,role,rights);
            if(reason!=null)return reason;
            if(!rights)
            {
                reason=SellerIssue85(p,p.Team);
                if(reason!=null)return reason;
                int ask=Ask85(p,t,years,role);
                if(wage<Math.Ceiling(ask*.88))return ask>Pay29.MaxWage?WageLimit(t,ask)+" Пересмотрите срок и роль.":
                    "Игрок отказался. Ориентир за сезон · "+Salary85(t,ask)+". Пересмотрите оклад и роль.";
            }
            int seller=rights?Holder85(p):p.Team;
            if(seller>=0 && !Managed(seller))
            {
                int price=Price85(p,rights);
                if(price<Valuation85(p,rights) && !Refuses42(p) && p.ListedUntil42<=Day)
                    return "Клуб отказывается перепродавать игрока с убытком. Вернитесь через сезон.";
                if(fee<price)return "Клуб просит "+price+" млн ₽. Пересмотрите компенсацию.";
                if(!rights && p.ListedUntil42<=Day && !Refuses42(p) && !Reserve82.Contains(p) &&
                    p.Years>1 && Estimate9(seller,p)>=83 && Players.Count(x=>x.Team==seller && Estimate9(seller,x)>Estimate9(seller,p))<3 &&
                    fee<Math.Ceiling(price*1.65))
                    return "Клуб рассчитывает на лидера. Нужна компенсация от "+Math.Ceiling(price*1.65)+" млн ₽ или окончание договора.";
            }
            return null;
        }

        internal Answer InternationalDecision85(Order o)
        {
            if(o==null || !HasNhl82 || Draft84==null || !Managed(Club) || o.Club!=Club || Day!=o.Day ||
                !Rules23.Allowed(o,Room!=null,"act"))return Answer.No("Обновите рынок и проверьте полномочия.");
            if(o.Kind=="accept85" || o.Kind=="cancel85")
            {
                var b=InternationalBids85.SingleOrDefault(x=>x.Id==o.Target && x.Party(Club));
                if(o.Kind=="cancel85")
                {
                    if(b==null)
                    {
                        if(AgentOffers.RemoveAll(a=>a.Cross85 && a.Club==Club && a.BidId==o.Target)>0)
                            return Answer.Yes("Предложение агенту отозвано.");
                        return Answer.No("Действующая заявка не найдена.");
                    }
                    CloseRequest85(b,Club==b.Seller?"Прежний клуб отклонил запрос.":"Покупатель отозвал запрос.");
                    return Answer.Yes("Заявка закрыта. Расчётов нет.");
                }
                if(b==null || b.Seller!=Club || b.Approved || !b.HumanSeller || b.Until<Day)
                    return Answer.No("Нужен действующий запрос вашему клубу.");
                var p=Person85(b.Player);
                string issue=Recheck85(b,p,Fixture.Start.AddDays(DecisionDay85(b)));
                if(issue!=null)return Answer.No("Условия больше не действуют. Отклоните запрос и согласуйте новый.");
                Approve85(b);
                MailTo(b.Buyer,"Международный рынок",p.Name+" · согласие клуба","Решение "+DateOf(b.Due)+". До регистрации договор и права сохраняются.",Day);
                return Answer.Yes("Согласие записано. Проверка и решение "+DateOf(b.Due)+".");
            }
            if(o.Kind!="intl85" && o.Kind!="rights85")return Answer.No("Неизвестное действие.");
            return Submit85(Person85(o.Target),Club,o.Fee,o.Amount,o.Years,o.Role,o.Kind=="rights85");
        }

        int DecisionDay85(InternationalBid85 b)=>InternationalBids85
            .Where(x=>x!=b && x.Player==b.Player && x.Rights==b.Rights && x.Approved)
            .Select(x=>x.Due).DefaultIfEmpty(Day+2).Min();

        void Approve85(InternationalBid85 b)
        {
            b.Approved=true;
            b.Due=DecisionDay85(b);
        }

        Answer Submit85(Player p,int team,int fee,int wage,int years,int role,bool rights)
        {
            if(p==null)return Answer.No("Хоккеист не найден. Обновите список.");
            int seller=rights?Holder85(p):p.Team;
            var old=InternationalBids85.Find(x=>x.Player==p.Id && x.Buyer==team && x.Rights==rights);
            bool human=seller>=0 && Managed(seller);
            int due=Day+2;
            if(p.Team<0 && !rights)
                due=AgentOffers.Where(x=>x.PlayerId==p.Id).Select(x=>x.Due).DefaultIfEmpty(due).Min();
            else if(!human || (old?.Approved==true && old.Fee==fee))
                due=InternationalBids85.Where(x=>x.Player==p.Id && x.Approved && x.Rights==rights).Select(x=>x.Due).DefaultIfEmpty(due).Min();
            string issue=CanClose85(p,team,fee,wage,years,role,rights,Fixture.Start.AddDays(due));
            if(issue!=null)return Answer.No(issue);
            if(p.Team<0 && !rights)
            {
                if(due<=Day)return Answer.No("Агент уже принимает решение.");
                AgentOffers.RemoveAll(x=>x.PlayerId==p.Id && x.Club==team);
                AgentOffers.Add(new AgentOffer{PlayerId=p.Id,Club=team,Due=due,Wage=wage,Years=years,Role=role,
                    Intent17=Purpose17(team,p,wage,fee,role,years),Plan17=Titles17[(int)Office62(team).Course],
                    Automatic41=!Managed(team),BidId=Wire.NewId(),Cross85=true});
                Changed62(team);
                return Answer.Yes("Предложение агенту записано. Выбор "+DateOf(due)+".");
            }
            if(old==null && InternationalBids85.Count(x=>x.Buyer==team)>=12)
                return Answer.No("Открыты 12 запросов. Закройте один из них.");
            var b=new InternationalBid85{Intent17=rights?null:Purpose17(team,p,wage,fee,role,years),Plan17=Titles17[(int)Office62(team).Course],
                Id=Wire.NewId(),Player=p.Id,Buyer=team,Seller=seller,Employer=p.Team,Owner=Holder85(p),
                End=p.ContractEnd41,Pay=p.Wage,Reserve=Reserve82.Contains(p),Created=Day,Until=Day+5,Fee=fee,Wage=wage,
                Years=years,Role=role,Rights=rights,HumanSeller=human};
            // Repricing the release invalidates consent. Salary revisions alone keep the original deadline.
            bool keep=old!=null && old.Approved && old.Fee==fee && old.Seller==seller && old.Employer==p.Team &&
                old.End==p.ContractEnd41 && old.Pay==p.Wage && old.Owner==b.Owner && old.Reserve==b.Reserve && old.HumanSeller==human;
            if(keep || !human){b.Approved=true;b.Due=due;}
            if(old!=null)InternationalBids85.Remove(old);
            InternationalBids85.Add(b);
            Changed62(team);
            if(human && !keep)MailTo(seller,"Международный рынок",p.Name+" · "+(rights?"права НХЛ":"запрос на освобождение"),
                Hockey.Clubs[team]+" предлагает "+Compensation85(fee)+". Откройте международный рынок до "+DateOf(b.Until)+".",Day);
            return Answer.Yes(b.Approved?"Клуб согласен. Окончательное решение "+DateOf(b.Due)+".":"Запрос отправлен клубу. Дождитесь согласия.");
        }

        string Recheck85(InternationalBid85 b,Player p,DateTime registration)
        {
            if(p==null || p.Team!=b.Employer || Holder85(p)!=b.Owner || (b.Rights?b.Owner:p.Team)!=b.Seller ||
                b.HumanSeller!=Managed(b.Seller) || p.ContractEnd41!=b.End || p.Wage!=b.Pay || b.Reserve!=Reserve82.Contains(p))
                return "Клуб, регистрация, права или договор изменились. Запросите условия ещё раз.";
            return CanClose85(p,b.Buyer,b.Fee,b.Wage,b.Years,b.Role,b.Rights,registration);
        }

        void CloseRequest85(InternationalBid85 b,string why)
        {
            InternationalBids85.Remove(b);
            Declined17(b.Buyer,b.Player);
            foreach(int t in new[]{b.Buyer,b.Seller}.Where(Managed))
                MailTo(t,"Международный рынок",Person85(b.Player)?.Name??"Заявка",why,Day);
        }

        internal void ValidateInternational85()
        {
            var ids=new HashSet<string>();
            var bids=new HashSet<string>();
            foreach(var b in InternationalBids85)
                if(!HasNhl82 || b==null || !Guid.TryParseExact(b.Id,"N",out _) || !ids.Add(b.Id) || !Rules23.Token(b.Player) ||
                    !bids.Add(b.Player+"/"+b.Buyer+"/"+b.Rights) || b.Seller==b.Buyer || !Offices7.Contains(b.Seller) ||
                    !Offices7.Contains(b.Buyer) || b.Fee<0 || b.Fee>500 || b.Created<0 || b.Created>Day || b.Until!=b.Created+5 ||
                    (b.Approved?(b.Due<b.Created || b.Due>b.Until+2):(!b.HumanSeller || b.Due!=0)) ||
                    (b.Rights?b.Years!=0 || b.Role!=0 || b.Wage!=0 || !Nhl82.Is(b.Buyer) || !Nhl82.Is(b.Seller):
                     b.Years<1 || b.Years>4 || b.Role<0 || b.Role>2 || b.Wage<1 || b.Wage>250 || Nhl82.Is(b.Buyer)==Nhl82.Is(b.Seller)))
                    throw new InvalidDataException("Неверная запись переговоров G8.5.");
            if(HasNhl82 && Players.Concat(Reserve82).Any(p=>p.LastMarket85<0 || p.LastMarket85>2 ||
                p.ReturnCap85<0 || p.ReturnCap85>100000000 || p.ReturnUntil85<0 || p.ReturnUntil85>9999))
                throw new InvalidDataException("Проверьте валюту и обязательства G8.5.");
            foreach(var a in AgentOffers.Where(x=>x.Cross85))
                if(!HasNhl82 || !Guid.TryParseExact(a.BidId,"N",out _) || !ids.Add(a.BidId) || !Rules23.Token(a.PlayerId) ||
                    !Offices7.Contains(a.Club) || a.Wage<1 || a.Wage>250 || a.Role<0 || a.Role>2 || a.Years<1 || a.Years>4 ||
                    a.Signing!=0 || a.Due>Day+2 || AgentOffers.Count(x=>x.PlayerId==a.PlayerId && x.Club==a.Club)!=1)
                    throw new InvalidDataException("Неверная заявка свободному агенту G8.5.");
        }
    }
}
