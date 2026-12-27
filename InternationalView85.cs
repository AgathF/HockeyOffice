using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class InternationalView85
    {
        public bool Nhl;
        public MarketRow85[] Players,Inbox;
    }
    internal sealed class MarketRow85
    {
        public string Id,Name,Position,League,Club,Rights,Status,Detail,Ref;
        public string Rating422,Pay422;
        public int Age,Wage,Years,Role,Fee;
        public string Block36;
        internal static string Issue36(MarketRow85 row) => row==null
            ? "Игрока нет на международном рынке. Обновите список и проверьте его клуб и права."
            : row.CanOffer || row.CanRights ? null : row.Block36;
        internal string Caption36 => CanRights ? "Приобрести права НХЛ" : "Международные переговоры";
        public bool CanOffer,CanRights,CanAccept,CanCancel,Entry;
    }
    internal sealed partial class Overview { public InternationalView85 International85; }

    internal static partial class Projection
    {
        internal static InternationalView85 International85(Career c,int team)=>
            c.Club==team && c.Managed(team) && c.HasNhl82 && c.Draft84!=null?c.InternationalDesk85():null;
    }

    public partial class Career
    {
        static string Salary85(int t,int wage)=>Nhl82.Is(t)?NhlRules82.Usd(100000L*wage):wage+" млн ₽";
        static string Compensation85(int fee)=>fee+" млн RUB ("+NhlRules82.Usd(10000L*fee)+")";
        string Contract85(Player p)
        {
            if(p.Team<0)return "Без действующего договора.";
            string end=p.ContractEnd41>0?(Nhl82.Is(p.Team)?"30.06.":"31.05.")+p.ContractEnd41:"уточняется";
            return "Договор до "+end+". До освобождения игрок остаётся в клубе.";
        }

        // Use the same eligibility and visible reason for the menu, market and guest.
        internal bool OnInternationalMarket85(Player p,int team)
        {
            if(!HasNhl82 || Draft84==null || p==null || p.Retired || p.Team==team)return false;
            if(Nhl82.Is(team) && Draft84.Unsigned.Contains(p))
                return Holder85(p)>=0 && Holder85(p)!=team;
            return Outside85(p,team) && (Players.Contains(p) || (Nhl82.Is(team)?Farm:Reserve82).Contains(p));
        }

        internal MarketRow85 InternationalRow85(Player p,int t)
        {
            var r=Draft84.Find(p.Id);
            bool right=Nhl82.Is(t) && r?.Held==true && r.Owner!=t;
            bool free=p.Team<0, reserve=Reserve82.Contains(p);
            string reason=CanNegotiate85(p,t);
            string access=right?CanNegotiate85(p,t,true):null;
            bool entry=Entry85(p,t);
            int years=entry?EntryYears84(r.Age(CapYear82)):p.AgeIn(SeasonYear)>=33?1:2;
            int role=entry?0:1;
            int wage=reason==null?Ask85(p,t,years,role):0;
            int fee=reason==null || right?Price85(p,right):0;
            if(reason==null)reason=Timing85(p,t,false,Date.AddDays(2));
            if(reason==null && Nhl82.Is(t))
            {
                int count=Main82(t).Count();
                if(count+Subs82(t).Count()>=50)reason="В НХЛ уже 50 договоров. Освободите место в организации.";
                else if(Count82(t,CapYear82).Active>=MaxActive82(CapYear82) && !entry)reason="В заявке уже 23 игрока. Сначала переведите запасного в резерв.";
            }
            if(reason==null && !Nhl82.Is(t) && !Quota85(t,p))reason=Registration73(t,p)??ForeignQuota.KeeperWarning;
            if(reason==null && wage>Pay29.MaxWage)
                reason=WageLimit(t,wage)+(free?" Проверьте запрос позже.":" Вернитесь к переговорам после окончания договора.");
            if(right && access==null)access=Timing85(p,t,true,Date.AddDays(2));
            if(reason!=null && (!right || access!=null)){wage=0;fee=0;}
            string owner=r?.Held==true?(r.Review?"≈ ":"")+Hockey.Clubs[r.Owner]+" до 01.06."+r.End:"—";
            string detail=MarketCountry64(p,t)+". "+Contract85(p)+(reason==null?" ":"\r\nКонтракт недоступен. ")+(reason??("Ориентир агента · "+Salary85(t,wage)+
                " за сезон. "+(free?"Выбор через два дня.":"Требуется согласие клуба и игрока.")));
            if(right && access!=null)detail+=" "+access;
            if(right && access==null)detail+=" Передаются только права. Клуб, регистрация и договор не меняются.";
            if(!right && reason==null && !free)detail+=" Для перехода нужны освобождение и отдельный договор.";
            if(fee>0)detail+=" "+(right?"За права":"За освобождение")+" · "+Compensation85(fee)+".";
            if(r?.Review==true && r.Held)detail+=" ≈ Владелец и срок оценочные.";
            if(entry)detail+=" Первый договор НХЛ. Минимальная роль — резерв с отдельной ставкой, другие роли требуют места в заявке.";
            return new MarketRow85{Id=p.Id,Name=p.Name,Position=p.Position,Age=p.DisplayAge344(Date),
                League=free?(Draft84.Unsigned.Contains(p)?"Новичок":NhlMarket82(p)?"НСА НХЛ":"НСА России"):p.AffiliateId>0?"ВХЛ":LeagueName7(p.Team),
                Club=free?"Без клуба":(reserve?"Резерв · ":p.AffiliateId>0?"Аренда · ":"")+
                    (p.AffiliateId>0?Affiliate.NameOf(p.AffiliateId):Hockey.Clubs[p.Team]),
                Rights=owner,Detail=detail,Entry=entry,Wage=wage,Years=years,Role=role,Fee=fee,
                Status=right && access==null?"Покупка прав":reason!=null?"Ограничение":free?"Свободный агент":"Запрос клубу",
                Block36=right && access!=null?reason+" "+access:reason,CanOffer=reason==null,CanRights=right && access==null};
        }

        internal InternationalView85 InternationalDesk85()
        {
            bool nhl=Nhl82.Is(Club);
            var pool=Players.Concat(nhl?Farm:Reserve82);
            if(nhl)pool=pool.Concat(Draft84.Unsigned);
            pool=pool.Where(p=>OnInternationalMarket85(p,Club));
            var rows=pool.Select(p=>{
                var row=InternationalRow85(p,Club);
                row.Rating422=Rating36(p);
                row.Pay422=MarketPay14(p);
                return row;
            }).OrderByDescending(x=>x.CanOffer)
                .ThenByDescending(x=>x.CanRights).ThenBy(x=>x.Name).ToArray();
            var inbox=new List<MarketRow85>();
            foreach(var b in InternationalBids85.Where(x=>x.Party(Club)))
            {
                var p=Person85(b.Player);
                bool buying=Club==b.Buyer;
                int partner=buying?b.Seller:b.Buyer;
                string status=b.Approved?"Решение "+DateOf(b.Due):"Ответ до "+DateOf(b.Until);
                string detail=Hockey.Clubs[b.Buyer]+" → "+Hockey.Clubs[b.Seller]+" · "+Compensation85(b.Fee)+". ";
                if(b.Rights)detail+="Передаются только права НХЛ. Клуб, регистрация и срок прав сохраняются.";
                else if(buying)detail+=Salary85(Club,b.Wage)+" за сезон · "+b.Years+" г. · "+Hockey.Roles[b.Role]+".";
                else detail+="Освобождение вступает в силу только после согласия игрока и проверки регистрации.";
                inbox.Add(new MarketRow85{Id=b.Player,Ref=b.Id,Name=p?.Name??"Нет в заявке",Age=p?.DisplayAge344(Date)??0,
                    Position=p?.Position,League=LeagueName7(partner),Club=Hockey.Clubs[partner],Rights=b.Rights?"Права НХЛ":"Освобождение",
                    Status=(buying?"Исходящее · ":"Входящее · ")+status,Detail=detail,CanCancel=true,
                    CanAccept=!buying && !b.Approved && b.Until>=Day,Fee=b.Fee,Wage=buying?b.Wage:0,
                    Years=buying?b.Years:0,Role=buying?b.Role:0});
            }
            foreach(var a in AgentOffers.Where(x=>x.Club==Club && x.Cross85))
            {
                var p=FindPro(a.PlayerId);
                if(p==null)continue;
                inbox.Add(new MarketRow85{Id=p.Id,Ref=a.BidId,Name=p.Name,Position=p.Position,Age=p.DisplayAge344(Date),
                    League=nhl?"НСА России":"НСА НХЛ",Club="Свободный агент",Rights="—",Wage=a.Wage,Years=a.Years,Role=a.Role,
                    CanCancel=true,Status="Выбор "+DateOf(a.Due),Detail=Salary85(Club,a.Wage)+" за сезон · "+a.Years+
                    " г. · "+Hockey.Roles[a.Role]+". Изменение условий не сдвигает дату выбора."});
            }
            return new InternationalView85{Nhl=nhl,Players=rows,Inbox=inbox.ToArray()};
        }
    }
}
