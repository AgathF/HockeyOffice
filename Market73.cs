using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal sealed class Proposal73
    {
        internal Player Take,Give;
        internal int Buyer,Seller,Fee,Wage,Years,Role,ReturnWage,ReturnYears,ReturnRole;
        internal bool Rights;
    }
    internal sealed class Answer73
    {
        internal int Fee,Wage,Other;
        internal string Reason;
        internal bool Accepted=>Reason==null;
        internal Answer73 Stop(string reason){Reason=reason;return this;}
    }

    public partial class Career
    {
        internal bool Cross73(int a,int b)=>World73 && a>=0 && b>=0 && Lower7(a)!=Lower7(b);
        internal bool Desk73(int a,int b)=>World73 && a>=0 && b>=0 && (Lower7(a)||Lower7(b));
        internal bool Rights73(Player p)=>World73 && ClearYouth9(p) && p.JuniorRights && Farm.Contains(p) &&
            p.AffiliateId<0 && !p.Signed && !p.Retired && p.Team>=0 && p.AgeIn(SeasonYear)>=18 && !p.Relief && p.WaiverUntil==0;
        internal string Block73(Player p,int owner)
        {
            if(p==null || owner<0 || p.Team!=owner || !Offices7.Contains(owner))return "Клуб не владеет контрактом или правами.";
            if(p.AffiliateId>0)return "Командирован. Переход обсуждается с владельцем после отзыва.";
            if(p.Retired || p.Relief || p.WaiverUntil>0 || p.ShortUntil>Day)return "Нет допуска к постоянному переходу.";
            if(Cooling41(p))return "Пауза 28 дней после перехода.";
            if(p.Called9)return "Сначала верните игрока в МХЛ.";
            if(Rights73(p))return null;
            if(p.JuniorRights || p.InSystem || !Players.Contains(p))return "Сначала урегулируйте статус прав.";
            if(p.NextWage41>0)return "Уже подписано продление.";
            if(p.ContractEnd41<=FinanceYear41)return "Срок контракта истёк.";
            return null;
        }
        internal string Card73(Player p)
        {
            if(!World73 || p==null)return "";
            if(p.Team<0)return Domestic82(Club,p)?"Свободный агент · переговоры с игроком":"Свободный агент · проверьте права на международном рынке.";
            if(Nhl82.Is(p.Team))return "НХЛ · "+Hockey.Clubs[p.Team]+"\r\n"+(Club==p.Team?(Reserve82.Contains(p)?"Резерв организации":"Собственный игрок"):Nhl82.Is(Club)?"Обмен действующими договорами":"Международный рынок · требуется согласие клуба и игрока");
            string at=p.AffiliateId>0?Affiliate.NameOf(p.AffiliateId):Hockey.Clubs[p.Team];
            if(Nhl82.Is(Club))return (p.AffiliateId>0?"ВХЛ":LeagueName7(p.Team))+" · "+at+"\r\nПрава и условия перехода — на международном рынке.";
            string status=Block73(p,p.Team);
            if(status==null && p.Team!=Club && (!Rights73(p) || Cross73(p.Team,Club)) && !Window73(p.Team,Club))status="Окно закрыто";
            return (p.AffiliateId>0?"ВХЛ":LeagueName7(p.Team))+" · "+at+"   /   "+(p.JuniorRights?"Права":"Контракт")+" · "+
                Hockey.Clubs[p.Team]+"\r\n"+(status??(Rights73(p)?"Доступна покупка прав":p.Team==Club?"Собственный игрок":"Доступны переговоры с клубом"));
        }
        internal bool Window73(int a,int b)=>!Suspended16(a) && !Suspended16(b) && !Nhl82.Is(a) && !Nhl82.Is(b) && Date<=(Lower7(a)&&Lower7(b)?new DateTime(FinanceYear41+1,2,1):new DateTime(FinanceYear41+1,1,25));
        internal int Wage73(Player p,int buyer,int years,int role)
        {
            int age=p.AgeIn(SeasonYear),credible=Math.Min(role,CredibleRole42(p,buyer));
            int current=Math.Max(0,Array.IndexOf(Hockey.Roles,p.Role));
            double ask=Demand41(p,buyer,years,role,false);
            if(!Cross73(p.Team,buyer))return Math.Max(p.Wage,(int)Math.Ceiling(ask));
            bool down=Lower7(buyer);
            double distance=LeagueData.Distance(p.Team,buyer);
            double practice=p.AppearanceDays.Count(d=>d>=Day-40);
            double priority=Priority(p)==1?1.4:1;
            double premium=(down?.26:-.10)+.065*(current-credible)*priority+(p.TrustCoach-50)*.0015+
                (distance>3000?.035:0)+(Health.Risk(p.Id+"/move")-50)*.001;
            if(age<=24 && credible>=1 && practice<=5)premium-=.16+.04*credible;
            if(age<=24)premium-=Math.Max(-.06,Math.Min(.06,(CoachDevelopment(buyer,p)-72)*.003));
            premium+=Math.Max(-.07,Math.Min(.07,(ProfileFor(buyer).Target-ProfileFor(p.Team).Target)*.004));
            if(age>=31 && years>=2 && credible>=1)premium-=.14;
            if(down && (LinkFor73(buyer)!=null || File7(buyer).Wants))premium-=.04;
            if(down && Estimate9(buyer,p)>=81)premium+=.34;
            // The bargaining anchor excludes the former club's local share.
            // Consent73 still protects every unit of the signed guarantee.
            double basis=down?Math.Max(p.Anchor64,ask*.82):Math.Max(p.Anchor64,ask*.91);
            return Math.Max(down?1:age<=21?1:3,(int)Math.Ceiling(basis*Math.Max(.70,1+premium)));
        }
        string Consent73(Player p,int buyer,int wage,int years,int role,int ask)
        {
            if(!Cross73(p.Team,buyer) && wage==p.Wage && years==p.ContractEnd41-FinanceYear41)return null;
            long guaranteed=(long)p.Wage*Math.Max(1,p.ContractEnd41-FinanceYear41);
            // A VHL assignment still has a signed wage guarantee.
            if((long)wage*years<guaranteed && !WantsTrade42(p) && role<=Array.IndexOf(Hockey.Roles,p.Role))
                return p.Name+" не готов терять гарантированный доход действующего договора. Увеличьте срок или оклад.";
            if(Lower7(buyer) && !Lower7(p.Team) && Estimate9(buyer,p)>=81 && (role<2 || wage<p.Wage*1.50 ||
                Estimate9(buyer,p)>=85 && p.AgeIn(SeasonYear)<33 && !WantsTrade42(p)))
                return p.Name+" отказывается уходить из КХЛ. Приоритет — уровень соревнований и место в основе.";
            if(wage<ask)return (ask>Pay29.MaxWage?WageLimit(buyer,ask):p.Name+" предлагает "+ask+" млн ₽ за сезон.")+
                " Пересмотрите роль и срок.";
            return null;
        }
        // Public production is shrunk for small samples. Save rate and
        // skater scoring have separate scales. Never rescale the actual skills.
        internal double Ready73(Player p,int observer)
        {
            var view=Observation62(p,observer);
            double skills=view==null?Estimate9(observer,p):view.Min.Select((m,i)=>(m+view.Max[i])*.5).Average();
            return .8*Estimate9(observer,p)+.2*skills+Form18(p)-
                (Lower7(p.Team)&&!Lower7(observer)?2.4:0);
        }
        internal int Price73(Player p,int observer,Leg24 incoming=null)
        {
            if(Rights73(p))
            {
                var outlook=Observe41(p,observer);
                double interest=Plan419(observer).Youth;
                return Math.Max(1,(int)Math.Ceiling((Estimate9(observer,p)-62)*.55+
                    outlook.ExpectedGain*(.7+interest)+Math.Max(0,Estimate9(observer,p)-73)*.75));
            }
            double level=Ready73(p,observer);
            int age=p.AgeIn(SeasonYear),left=Math.Max(1,incoming?.Years??(p.ContractEnd41-FinanceYear41));
            double basePrice=Math.Max(1,(level-60)*.85+(left-1)*1.8+Math.Max(0,25-age)*.9-Math.Max(0,age-30)*1.4);
            // The former club's reluctance to sell is not a benefit to the new employer.
            bool key=incoming==null && Players.Count(x=>x.Team==p.Team && !x.Retired && !x.Relief && !x.InSystem && Estimate9(observer,x)>Estimate9(observer,p))<4;
            double willingness=incoming!=null ? 1 : ListedByAi62(p)||Listed42(p)?(Ad87(p)?.Percent??64)/100.0:key?1.65:1;
            double control=left==1 ? .40+.60*Remaining419() : 1;
            basePrice=basePrice*control+Observe41(p,observer).ExpectedGain*(.5+Plan419(observer).Youth)*control;
            // A costly incoming contract is charged for its full term in LeaguePrice42.
            double surplus=incoming==null ? Measurements.Bound((level-68)*1.6-ExpectedCost419(p,observer,FinanceYear41),-5,12) :
                Measurements.Bound(LeagueWage42(p,observer)-incoming.Wage,0,12);
            return (int)Math.Ceiling(Math.Max(1,(basePrice+.55*surplus)*willingness*(Lower7(p.Team)?1:1.55)));
        }

        internal Proposal73 Draft73(Player p,int buyer,Player q=null)
        {
            int seller=p.Team,role=CredibleRole42(p,buyer),back=q==null?0:CredibleRole42(q,seller);
            bool rights=Rights73(p),cross=Cross73(seller,buyer);
            int years=rights?0:cross?2:Math.Max(1,p.ContractEnd41-FinanceYear41);
            int other=q==null?0:cross?2:Math.Max(1,q.ContractEnd41-FinanceYear41);
            var offer=new Proposal73{Buyer=buyer,Seller=seller,Take=p,Give=q,Rights=rights,
                Role=role,Years=years,Wage=rights?0:cross?Wage73(p,buyer,years,role):p.Wage,
                ReturnYears=other,ReturnRole=back,ReturnWage=q==null?0:cross?Wage73(q,seller,other,back):q.Wage};
            offer.Fee=LeaguePrice42(ValueBid42(offer));
            return offer;
        }
        bool Thin73(int team,Player p,Player back)
        {
            int count=Players.Count(x=>x.Team==team && !x.Retired && x!=p && x.Position==p.Position);
            if(back!=null && back.Position==p.Position)count++;
            return count<(Keeper42(p)?2:p.Position=="Защитник"?5:10);
        }
        internal Answer73 Check73(Proposal73 d,bool ai=false)
        {
            var a=new Answer73();
            if(d!=null && (Nhl82.Is(d.Buyer)||Nhl82.Is(d.Seller)))return a.Stop("Внутри НХЛ используйте обмен контрактами. Для перехода между НХЛ и российской лигой откройте международный рынок.");
            if(d==null || !World73 || d.Buyer==d.Seller || !Offices7.Contains(d.Buyer) ||
                !Offices7.Contains(d.Seller) || d.Fee<0 || d.Fee>10000 ||
                (ai?(Managed(d.Buyer)||Managed(d.Seller)):(d.Buyer!=Club && d.Seller!=Club)))
                return a.Stop("Нет полномочий на сделку.");
            int t=d.Buyer,s=d.Seller;
            var p=d.Take;var q=d.Give;
            string issue=Block73(p,s)??(q==null?null:Block73(q,t));
            if(issue!=null)return a.Stop(issue);
            if(!Window73(t,s) && !(d.Rights && Lower7(s)==Lower7(t)))
                return a.Stop("Переходы закрыты после "+(Lower7(t)&&Lower7(s)?"1 февраля":"25 января")+" до 1 июня.");
            if(d.Rights!=Rights73(p) || q!=null && (d.Rights || Rights73(q)))
                return a.Stop("Права приобретаются отдельным соглашением.");
            if(Available14(t)<d.Fee*Million)return a.Stop(t==Club?PaymentShortage(t,"компенсацию клубу",d.Fee*Million):
                "Покупатель не может оплатить компенсацию.");
            if(Accounts[t].Unpaid73>0 && !ReducingSwap14(d))return a.Stop(t==Club?"Сначала погасите долг по зарплате.":
                "Покупатель не подтвердил оплату.");
            var package=ValueBid42(d);
            a.Fee=LeaguePrice42(package);
            if(!d.Rights)
            {
                // A relegated club may replace one player in the same position while reducing
                // both ledgers. This never removes depth or exempts the seller or the final registration.
                bool replace=ReducingSwap14(d);
                if(Thin73(s,p,q) || q!=null && !replace && Thin73(t,q,p))return a.Stop("Отказ клуба · нужен игрок взамен на дефицитную позицию.");
                string sellerIssue=SellerIssue42(package);
                if(sellerIssue!=null)return a.Stop(sellerIssue);
            }
            if(s==Club && !ai && !Managed(t) && (q!=null || d.Fee>BuyingPrice(p,t).Value))return a.Stop("Покупатель не подтверждает такую цену.");
            if(d.Fee<a.Fee && !Managed(s))return a.Stop("Клуб просит "+a.Fee+" млн ₽ с учётом глубины состава, срока договора и ценности замены.");
            if(d.Rights && Limited20(t) && Room20(t,AnnualWages(t),d.Fee*Million41,d.Fee*Million41) is string limit)
                return a.Stop(t==Club?limit:"Санация · покупка прав не согласована.");
            if(d.Rights)return a;
            bool terms(int w,int y,int r)=>w>=1 && w<=Pay29.MaxWage && y>=1 && y<=4 && r>=0 && r<=2;
            if(!terms(d.Wage,d.Years,d.Role) || q!=null && !terms(d.ReturnWage,d.ReturnYears,d.ReturnRole))return a.Stop("Проверьте срок, роль и оклад.");
            a.Wage=Wage73(p,t,d.Years,d.Role);
            if(q!=null)a.Other=Wage73(q,s,d.ReturnYears,d.ReturnRole);
            issue=Consent73(p,t,d.Wage,d.Years,d.Role,a.Wage)??(q==null?null:Consent73(q,s,d.ReturnWage,d.ReturnYears,d.ReturnRole,a.Other));
            if(issue!=null)return a.Stop("Ответ хоккеиста · "+issue);
            issue=Registration73(t,p,q)??(q==null?null:Registration73(s,q,p));
            if(issue!=null)return a.Stop(issue);
            if(!CanRegister(t,p,q) || q!=null && !CanRegister(s,q,p))return a.Stop("Лимит регистрации вратарей.");
            issue=Issue41(t,p,q,d.Wage,d.Years,fee:d.Fee,automated:ai);
            if(issue!=null)return a.Stop((t==Club?"Ваш клуб · "+issue:"Покупатель не может зарегистрировать сделку."));
            issue=Issue41(s,q,p,d.ReturnWage,d.ReturnYears,fee:-d.Fee,automated:ai);
            if(issue!=null)return a.Stop(s==Club?"Ваш клуб · "+issue:"Клуб продавца отклонил финансовые условия.");
            return a;
        }

        void Sign73(Player p,int team,int wage,int years,int role)
        {
            EndPlayerCommitments(p);MovePlayer(p,team);
            p.Wage=wage;p.Years=years;p.ContractStartSeason=FinanceYear41;p.Signed=true;
            p.Role=Hockey.Roles[role];StartContract41(p);p.ClubEntryDay=Day;p.ReviewFrom=Day;
            p.LeagueRequest7=0;p.AppearanceDays.Clear();
        }
        internal string CloseDeal73(Proposal73 d,bool ai=false,LeagueBid24 approval=null)
        {
            // A managed counterparty always requires a confirmed, host-held bid.
            if(d!=null && !ai && (d.Buyer!=Club && Managed(d.Buyer) || d.Seller!=Club && Managed(d.Seller)) &&
                (approval==null || !LeagueBids24.Contains(approval) || !approval.Approved || !approval.Matches(d)))
                return "Требуется согласие второго менеджера.";
            var answer=Check73(d,ai);
            if(!answer.Accepted)return answer.Reason;
            int t=d.Buyer,s=d.Seller;var p=d.Take;var q=d.Give;
            var record=Begin41(d.Rights?"спортивные права":q==null?"переход":"обмен",p,t,d.Fee,other:q,automatic:ai,captureIntent:false);
            if(!d.Rights)
            {
                record.Role17=d.Role;
                if(approval==null)
                {
                    record.Intent17=Purpose17(t,p,d.Wage,d.Fee,d.Role,d.Years);
                    record.Plan17=Titles17[(int)Office62(t).Course];
                }
            }
            if(d.Rights)
            {
                p.Team=t;p.AssignedDay=p.ClubEntryDay=Day;
                record.Public5.Conditions="Только спортивные права, без контракта";
            }
            else
            {
                ClearNegotiations42(q==null?new[]{p}:new[]{p,q});
                Sign73(p,t,d.Wage,d.Years,d.Role);
                if(q!=null)Sign73(q,s,d.ReturnWage,d.ReturnYears,d.ReturnRole);
                record.Public5.Conditions=(Cross73(t,s)?(q==null?"Трёхсторонний переход":"Два связанных перехода")+" · согласие получено · прежние договоры прекращены":"Новые договоры зарегистрированы")+
                    " · "+p.Name+" до мая "+p.ContractEnd41+(q==null?"":" · "+q.Name+" до мая "+q.ContractEnd41);
            }
            PayFee41(record);Finish41(record,p,hire:!ai && !d.Rights,otherHire:q);
            if(d.Rights)
            {
                var h=record.Public5;h.From=Hockey.Clubs[s];h.To=Hockey.Clubs[t];h.FromLeague=LeagueName7(s);h.ToLeague=LeagueName7(t);
                h.FromClub=s;h.ToClub=t;record.End=record.Wage=0;
            }
            if(!ai && t==Club && !d.Rights)Acquisition(p,q==null?32:34);
            string message="Зарегистрировано · "+Hockey.Clubs[t]+" получает "+(d.Rights?"права на ":"")+p.Name+
                " из «"+Hockey.Clubs[s]+"»"+(q==null?"":" в обмен на "+q.Name)+". Компенсация "+d.Fee+" млн ₽.";
            Log(message);
            if(!ai)foreach(int team in new[]{s,t})MailTo(team,"Центр регистрации","Сделка "+record.Id,message+" "+record.Public5.Conditions,Day);
            return message;
        }
    }
}
