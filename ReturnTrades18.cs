using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private receipt on an executed leg only. No reports or offers enter PublicDeal5.
    public sealed class ExchangeView18
    {
        [XmlAttribute] public string Counter;
        [XmlAttribute] public int Role,Depth,End,Grade;
        [XmlAttribute] public long Wage;
    }

    public partial class Career
    {
        ExchangeView18 View18(int t,Player held,Player other)
        {
            var peers=Main82(t).Where(p=>p!=held && p.Position==held.Position && Ready88(p)).ToArray();
            return new ExchangeView18 {
                Counter=other.Id,Role=peers.Count(p=>Estimate9(t,p)>Estimate9(t,held)),
                Depth=peers.Length+Subs82(t).Count(p=>p.Position==held.Position && Ready88(p)),
                End=held.ContractEnd41+held.NextTerm41,Wage=Rate82(held,CapYear82).Net,
                Grade=(int)Math.Round(2*MarketRating36(t,other))
            };
        }

        // Match BOTH reciprocal receipts. Neither an unaccepted offer nor one
        // returning player from a larger, different package identifies this swap.
        internal bool RepeatAllowed18(Player a,Player b,bool compliance=false)
        {
            if(Managed(a.Team) && Managed(b.Team))return true;
            bool Leg(Decision41 d,Player incoming,Player outgoing)=>
                d.Player==incoming.Id && d.Buyer==incoming.Team && d.Seller==outgoing.Team &&
                d.Kind=="Обмен НХЛ" && d.Fee==0 && string.IsNullOrEmpty(d.Other) &&
                !(d.Public5?.Extra?.Count>0) && (d.Exchange18==null || d.Exchange18.Counter==outgoing.Id);
            var prior=Transactions41.FindLast(d=>Leg(d,a,b));
            if(prior==null)return true;
            var back=Transactions41.FindLast(d=>d.Day==prior.Day && Leg(d,b,a));
            if(back==null)return true;
            if(prior.Exchange18==null && Transactions41.Count(d=>d.Day==prior.Day && d.Kind=="Обмен НХЛ" &&
                (d.Buyer==a.Team && d.Seller==b.Team || d.Buyer==b.Team && d.Seller==a.Team))!=2)return true;

            bool Changed(Player mine,Player other,ExchangeView18 old)
            {
                int t=mine.Team;
                var now=View18(t,mine,other);
                var v=Count82(t,CapYear82);
                long delta=Rate82(other,CapYear82).Net-now.Wage;
                bool relief=(delta<0 && v.Limit(CapYear82)-v.Used<NhlRules82.Minimum(CapYear82)) ||
                    (delta>0 && v.Floor-NhlRules82.Lower(CapYear82)<NhlRules82.Minimum(CapYear82));
                bool shortRole=mine.Position!=other.Position && Main82(t).Count(p=>p.Position==other.Position && Ready88(p))<RoleSlots(other.Position);
                if(shortRole || relief && (v.Floor<NhlRules82.Lower(CapYear82) || v.Used>v.Limit(CapYear82)))return true;
                // Old saves lack a scouting baseline. Use a real extension or
                // an active injury in a position being acquired, never elapsed days.
                if(old==null)return mine.ContractStartSeason>Fixture.Start.AddDays(prior.Day).Year ||
                    mine.NextTerm41>0 && Transactions41.Any(d=>d.Player==mine.Id && d.Day>prior.Day && d.Kind=="продление") ||
                    mine.Position!=other.Position && Injuries.Any(i=>i.Day>prior.Day && i.ReturnDay>Day &&
                        Main82(t).Any(p=>p.Id==i.PlayerId && p.Position==other.Position));
                return (old.End!=now.End || Math.Abs(now.Wage-old.Wage)>=NhlRules82.Minimum(CapYear82)/2) &&
                        (relief || Math.Abs(delta)>=NhlRules82.Minimum(CapYear82)/2 ||
                         old.End!=now.End && Math.Abs(now.Wage-old.Wage)>=NhlRules82.Minimum(CapYear82)/2) ||
                    now.Role>=RoleSlots(mine.Position) && old.Role<RoleSlots(mine.Position) ||
                    now.Depth>old.Depth && mine.Position!=other.Position ||
                    now.Grade-old.Grade>=4 && AiReport36(t,other)!=null;
            }
            // Only TradeLimit15 supplies a proved shortfall, a strictly
            // improving delta and the independent partner/cash checks.
            return compliance || Changed(a,b,prior.Exchange18) || Changed(b,a,back.Exchange18);
        }

        bool IncomingRoom18(int t,Player p,int wage)
        {
            if(!Freeze87 && !TransferFreeze87(Date.AddDays(1)))return true;
            var b=Book82(t);
            foreach(int day in ReturnDays15(b).Where(d=>d<=Day+28-Date.Day))
            {
                ReturnTotals14(b,day,out var a,out var r,out _,out _);
                a.Add(p);
                var v=Count82(t,b.Year,a,r,p,wage,asOf:day);
                if(v.Active>MaxActive82(b.Year,day) || v.Used>v.Limit(b.Year))return false;
            }
            return true;
        }
    }
}
