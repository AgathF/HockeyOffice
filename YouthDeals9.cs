using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.ComponentModel;

namespace HockeyOffice
{
    public sealed class YouthOffer9
    {
        [XmlAttribute] public string Id;
        [XmlAttribute] public int Buyer, Owner, Day, Until, Fee;
        [XmlAttribute] public bool Trial;
    }
    public partial class Player
    {
        // The acquiring club can hold rights while the participant is still on the same roster.
        [XmlAttribute,DefaultValue(0)] public int Holder9, HeldUntil9;
        [XmlAttribute,DefaultValue(false)] public bool PaidCoaches9;
        internal int Owner9=>Holder9>0?Holder9-1:Team;
    }

    internal static partial class Rules23
    {
        static void RegisterYouthMarket9()
        {
            foreach(string k in new[]{"youthBid","youthTrial","youthSign","youthDrop","youthAccept"})
                Add(k,o=>Only(o,"t"),d=>d.Youth9(),k=="youthSign" || k=="youthDrop"?Impact231.Roster:k=="youthAccept"?Impact231.Public:Impact231.Private);
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Youth9()=>game.YDecision9(club,o.Target,o.Kind);
    }

    public partial class Career
    {
        public List<YouthOffer9> YouthOffers9=new List<YouthOffer9>();
        internal bool PendingYouth9(string id)=>YouthOffers9.Any(x=>x.Id==id && x.Until>=Day);
        internal IEnumerable<Player> YouthMarket9()=>Youth41.Concat(Farm).Concat(Independent41)
            .Concat(Players.Where(x=>x.Called9 || x.Team<0 && x.Search9>0 || x.AgeIn(SeasonYear)<=21))
            .Where(x=>!x.Retired && x.AgeIn(SeasonYear)<=23).Distinct();
        internal string YouthIssue9(Player p,string kind)=>YIssue9(Club,p,kind);
        bool ClearYouth9(Player p)=>p!=null && p.Holder9==0 && !PendingYouth9(p.Id);
        int YouthYears9(Player p)=>Math.Max(3,20-p.AgeIn(FinanceYear41));
        int YouthCost9(Player p)=>Math.Max(1,1+(int)Math.Round(Math.Max(0,YouthTrust9(p)))+
            (p.AgeIn(SeasonYear)<=18?1:0));
        internal string YouthTerms9(Player p)
        {
            if(p==null)return "Выберите игрока.";
            int owner=p.Owner9;
            var bid=YouthOffers9.FirstOrDefault(b=>b.Id==p.Id && b.Buyer==Club && b.Until>=Day);
            string source=p.JuniorClub41>0?History5.School(p.JuniorClub41):"Резерв";
            string rights=owner>=0?History5.Club(owner):Youth41.Contains(p)?"самостоятельная МХЛ · "+source:"свободный агент";
            if(owner<0 && Youth41.Contains(p) && !p.Registered9)rights="независимая школа · "+source;
            int end=p.Holder9>0?p.HeldUntil9:p.JuniorEnd9;
            int rate=YouthTenths29(Club,p),w=(rate+9)/10,cut=w*10-rate;
            string terms=owner==Club?"Первый договор "+Pay29.Text(w,cut)+" млн ₽ × "+YouthYears9(p)+" г. · тренерам "+Amount41(TutorPay9(p,w,YouthYears9(p),cut))+" млн ₽":
                "Права "+YouthCost9(p)+" млн ₽ · срок ответа до 7 дней";
            return "Права · "+rights+(end>FinanceYear41?" до 31.05."+end:"")+" · "+source+"\r\n"+
                terms+(bid==null?"":" · "+(bid.Trial?"просмотр":"предложение")+" до "+DateOf(bid.Until))+
                (owner==Club?" · входящих "+YouthOffers9.Count(x=>x.Owner==Club && x.Id==p.Id && !x.Trial):"");
        }

        string YIssue9(int t,Player p,string kind)
        {
            if(t<0 || !Offices7.Contains(t) || Suspended16(t) || Nhl82.Is(t))
                return "Для НХЛ используйте драфт и международные переговоры.";
            if(p==null || p.Retired || p.Called9 || p.Relief || p.WaiverUntil!=0 || Reserved85(p.Id))
                return "Сначала завершите действующее перемещение.";
            bool young=Youth41.Contains(p);
            if(!young && !(Farm.Contains(p) && p.JuniorRights && !p.Signed && p.AffiliateId<0))
                return "Доступен общий рынок договоров.";
            int owner=p.Owner9,age=p.AgeIn(SeasonYear);
            if(age>23 || owner>=0 && Suspended16(owner))return "Недоступный владелец или возраст.";
            if(kind=="youthDrop")return owner!=t || p.MoveDay9==Day+1 || p.LastFarmGame==Day ||
                p.AppearanceDays.Contains(Day) || p.Signed?"Отказ недоступен.":null;
            if(kind=="youthAccept")return owner==t && BestYouth9(p)!=null?null:"Нет подтверждённых встречных условий.";
            if(kind=="youthTrial")
            {
                if(YouthOffers9.Any(b=>b.Id==p.Id && b.Trial && b.Until>=Day))return "Уже проходит просмотр.";
                if(owner>=0 && owner!=t || !young)return "Нужно согласие владельца. Сначала запросите права.";
                if(Date.Month!=8 || Date.Day>23)return "Просмотр в школе доступен 1–23 августа.";
                if(p.ReturnDay>Day)return "Дождитесь восстановления.";
                return null;
            }
            if(age<17 || age<18 && (Lower7(t) || owner!=t))return "Прямой вызов с 17 лет доступен только в своей системе КХЛ.";
            if(kind=="youthBid")
            {
                if(owner==t || p.Holder9!=0 || YouthOffers9.Any(b=>!b.Trial && b.Buyer==t && b.Id==p.Id && b.Until>=Day))
                    return "Права уже закреплены или заявка подана.";
                if(young && p.Registered9 && (!WindowG41(Date.AddDays(1)) || Date.Month==1 && Date.Day>=25))
                    return "Для действующей заявки МХЛ окно закрыто до 1 июня.";
                if(p.MoveDay9==Day+1)return "Дождитесь следующего дня.";
                return YouthMoney9(t,YouthCost9(p)*Million41);
            }
            if(kind!="youthSign" || owner!=t || !p.JuniorRights || p.Signed)
                return "Нужно сначала приобрести права и согласовать условия.";
            if(p.MoveDay9==Day+1 || p.LastFarmGame==Day || p.AppearanceDays.Contains(Day) || p.ReturnDay>Day)
                return "Сегодня участие или переход недоступны.";
            if(!RegistrationWindow42(t,Date) || young && !WindowG41(Date))return "Окно закрыто до 1 июня.";
            if(!ConsentYouth9(t,p))return "Игрок отклонил условия. Следующий пересмотр через месяц.";
            if(young && p.Registered9 && !YouthDepth9(p))return "У молодёжной команды не останется смены.";
            if(!CanRegister(t,p))return "Не проходит регистрацию.";
            int years=YouthYears9(p),rate=YouthTenths29(t,p),w=(rate+9)/10,cut=w*10-rate;
            return YouthMoney9(t,TutorPay9(p,w,years,cut)+Million41/4) ?? Registration73(t,p) ??
                Issue41(t,p,p.Team==t?p:null,w,years,automated:!Managed(t),cut29:cut);
        }

        // A private decision by the player. The draw is stable for the whole negotiating month.
        bool ConsentYouth9(int t,Player p)=>Development33.Sample(p.Id,BargainingSeed+t*1117+Date.Year*12+Date.Month,"consent")<
            (p.Team==t?.94:Lower7(t)?.74:.83);
        string YouthMoney9(int t,long cost)
        {
            if(Limited20(t) && Room20(t,AnnualWages(t),cost,cost) is string issue)return issue;
            if(Accounts[t].Unpaid73>0)return "Сначала погасите долг по зарплате.";
            if(Available14(t)<cost)return PaymentShortage(t,"оформление",cost);
            if(Active65 && !Managed(t) && YouthRoom9(t)<cost)
                return "Нет свободных средств после обязательных платежей.";
            return null;
        }
        long YouthRoom9(int t)
        {
            var days=Calendar18(t);
            return Math.Max(days.Free,Math.Min(Available14(t)/20,days.Low35-Math.Max(5*Million41,days.HeadPlan)));
        }
        YouthOffer9 BestYouth9(Player p)
        {
            return YouthOffers9.Where(x=>x.Id==p.Id && !x.Trial && x.Owner==p.Owner9 && x.Until>=Day && x.Day<Day &&
                !Suspended16(x.Buyer) && ConsentYouth9(x.Buyer,p) && YouthMoney9(x.Buyer,x.Fee*Million41)==null)
                .OrderByDescending(x=>x.Fee).ThenByDescending(x=>Development33.Sample(x.Id,x.Buyer+BargainingSeed,"choice")).FirstOrDefault();
        }
        internal long TutorPay9(Player p,int wage,int years,int cut29=0)=>p.PaidCoaches9 || !p.JuniorRights?0:Pay29.Rub(wage,cut29)*years/20;
        internal void PayTutors9(int t,Player p,int wage,int years,int cut29=0)
        {
            long cost=TutorPay9(p,wage,years,cut29);
            if(cost==0)return;
            Post(t,new ClubEntry{Day=Day,Investment=cost,Description="Наставники · первый договор · "+p.Name});
            p.PaidCoaches9=true;
        }
        Answer BuyYouth9(Player p,YouthOffer9 bid)
        {
            if(bid==null || p.Owner9!=bid.Owner || p.Holder9>0 || p.Signed || !p.JuniorRights ||
               p.MoveDay9==Day+1 || !YouthOffers9.Contains(bid) || bid.Until<Day || bid.Day>=Day ||
               !Youth41.Contains(p) && !Farm.Contains(p) || Youth41.Contains(p) && p.Registered9 && !WindowG41(Date) ||
               bid.Owner>=0 && Suspended16(bid.Owner))return Answer.No("Условия перехода изменились.");
            int t=bid.Buyer;
            long total=bid.Fee*Million41;
            if(Suspended16(t) || YouthMoney9(t,total)!=null || !ConsentYouth9(t,p))return Answer.No("Сделка отклонена.");
            long coaches=p.JuniorClub41>0 && FinanceYear41-p.BirthYear<22?total/5:0;
            Post(t,new ClubEntry{Day=Day,Investment=total-coaches,Description="Права · "+p.Name});
            if(coaches>0)Post(t,new ClubEntry{Day=Day,Investment=coaches,Description="20% наставникам школы · "+p.Name});
            if(bid.Owner>=0)Post(bid.Owner,new ClubEntry{Day=Day,Other=total-coaches,Description="Компенсация за подготовку · "+p.Name});
            p.Holder9=t+1;
            p.HeldUntil9=Math.Max(FinanceYear41+YouthYears9(p),p.JuniorEnd9);
            p.MoveDay9=Day+1;
            YouthOffers9.RemoveAll(x=>x.Id==p.Id);
            Route5(p,"Права на выпускника",bid.Owner,t,bid.Owner<0?History5.School(p.JuniorClub41):History5.Club(bid.Owner),
                History5.Club(t),null,null,Managed(t)?"менеджер":"ИИ");
            Changed62(t);if(bid.Owner>=0)Changed62(bid.Owner);
            if(Managed(t))MailTo(t,"Школа","Приобретены права",p.Name+" · место выступления сохранено. Договор оформляется отдельно.",Day,p.Id);
            return Answer.Yes("Права приобретены. Состав не изменился.");
        }

        internal Answer YDecision9(int t,string id,string kind)
        {
            var p=ScoutTarget36(id);
            string issue=YIssue9(t,p,kind);
            if(issue!=null)return Answer.No(issue);
            if(kind=="youthAccept")return BuyYouth9(p,BestYouth9(p));
            if(kind=="youthBid" || kind=="youthTrial")
            {
                bool trial=kind=="youthTrial";
                YouthOffers9.Add(new YouthOffer9{Id=id,Day=Day,Until=Day+(trial?5:7),Buyer=t,Owner=p.Owner9,
                    Fee=trial?0:YouthCost9(p),Trial=trial});
                return Answer.Yes(trial?"Просмотр на занятиях школы, пять дней. Регистрация не меняется.":"Предложение подано. Ожидается согласие игрока и владельца.");
            }
            YouthOffers9.RemoveAll(x=>x.Id==id);
            if(kind=="youthDrop")
            {
                int former=p.Owner9;
                p.Holder9=p.HeldUntil9=0;
                p.MoveDay9=Day+1;
                if(Youth41.Contains(p))
                {
                    p.Team=-1;
                    p.JuniorDeal9=JuniorDeal9.YouthOnly;
                    Route5(p,"Отказ от прав",former,-1,History5.Club(former),History5.School(p.JuniorClub41),null,History5.M,"менеджер");
                }
                else{Farm.Remove(p);Free9(p,former,History5.Club(former),History5.V);}
                return Answer.Yes("Права освобождены.");
            }
            int term=YouthYears9(p);
            var d=Begin41("первый договор",p,t,automatic:!Managed(t));
            if(Youth41.Contains(p))
            {
                d.Public5.From=History5.School(p.JuniorClub41);
                d.Public5.FromLeague=History5.M;
                d.Public5.FromClub=p.JuniorClub41;
            }
            int rate=YouthTenths29(t,p),w=(rate+9)/10,cut=w*10-rate;
            PayTutors9(t,p,w,term,cut);
            Youth41.Remove(p);Farm.Remove(p);
            p.Team=p.LocationClub=t;
            p.JuniorRights=p.Registered9=p.Called9=false;
            p.AffiliateId=p.Holder9=p.HeldUntil9=p.Search9=0;
            p.AssignedDay=p.ClubEntryDay=Day;
            p.MoveDay9=Day+1;
            p.Wage=p.StartingMarketWage=w;
            p.Signed=true;p.Years=term;p.ContractStartSeason=FinanceYear41;
            p.Role=Hockey.Roles[0];
            StartContract41(p,cut29:cut);Players.Add(p);AssignJersey(p,t);
            CaptureOpening(p,"Первый договор");
            Finish41(d,p,hire:true);
            return Answer.Yes(p.Name+" · первый договор, "+term+" г. · "+Pay29.Text(w,cut)+" млн ₽/сезон.");
        }

        internal void YouthDayMarket9()
        {
            YouthOffers9.RemoveAll(x=>x.Until<Day || Suspended16(x.Buyer));
            foreach(string id in YouthOffers9.Where(x=>!x.Trial && x.Day<Day && (x.Owner<0 || !Managed(x.Owner)))
                .Select(x=>x.Id).Distinct().ToArray())
            {
                var p=ScoutTarget36(id);
                if(p==null || !p.JuniorRights || p.Retired){YouthOffers9.RemoveAll(x=>x.Id==id);continue;}
                var win=BestYouth9(p);
                if(win!=null && (p.Owner9<0 || MarketRating36(p.Owner9,p)<72 && YouthDepth9(p)))BuyYouth9(p,win);
            }
            foreach(var p in Youth41.Concat(Farm).Where(x=>x.Holder9>0).ToArray())
            {
                if(p.HeldUntil9<=FinanceYear41){p.Holder9=p.HeldUntil9=0;continue;}
                if(!Managed(p.Owner9) && p.MoveDay9<Day+1 && (Day%7==p.Owner9%7 || Lower7(p.Owner9) && p.MoveDay9==Day))YDecision9(p.Owner9,p.Id,"youthSign");
            }
            if(!World73 || Date.Day!=8 || !WindowG41(Date))return;
            var eligible=Youth41.Where(x=>x.Owner9<0 && x.Registered9 && x.AgeIn(SeasonYear)>=18 && YouthDepth9(x)).ToArray();
            foreach(int t in Playing16.Where(x=>!Nhl82.Is(x) && !Managed(x) && !Suspended16(x) && Accounts[x].Unpaid73==0))
            {
                if(YouthOffers9.Any(b=>b.Buyer==t) || Active65 && YouthRoom9(t)<2*Million41)continue;
                var needs=FarmRoles.Where(pos=>Players.Count(q=>q.Team==t && q.Position==pos)<RoleSlots(pos)+1).ToArray();
                var p=eligible.Where(x=>!PendingYouth9(x.Id) && needs.Contains(x.Position))
                    .OrderByDescending(x=>MarketRating36(t,x)+YouthTrust9(x)).FirstOrDefault();
                if(p!=null && MarketRating36(t,p)+YouthTrust9(p)>=67 &&
                    (!Active65 || !Lower7(t) || FundYouth29(t,p)))YDecision9(t,p.Id,"youthBid");
            }
        }
    }
}
