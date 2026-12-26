using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        bool TransferredRight85(Claim84 right,int original)
        {
            // Trace a chain instead of rewriting the historical draft pick.
            int holder=original;
            foreach(var d in Transactions41.Where(x=>x.Kind=="права НХЛ" && x.Player==right.Id &&
                Fixture.Start.AddDays(x.Day)>=new DateTime(right.Year,6,27)))
            {
                if(d.Seller!=holder || !Nhl82.Is(d.Buyer))return false;
                holder=d.Buyer;
            }
            return holder==right.Owner;
        }

        void CompareSalary85(Player p,OfferEvaluation e)
        {
            // Only a mixed auction needs a common currency. Keep minutes, trust, coaching,
            // contender and development components of the G4.2 model for every bidder.
            var o=e.Offer;
            int age=p.AgeIn(SeasonYear);
            double season=(Rubles85(o.Club,o.Wage)-o.Cut29/10.0)/Math.Max(12,Math.Max(MarketWage(p),CurrentRubles85(p)));
            double original=(o.Rub29/1e6)/Math.Max(1,MarketWage(p));
            e.Money=(Priority(p)==0?155:100)*Math.Log(1+season);
            e.Term+=(age>=31?8:age<=23?2:5)*(Math.Log(1+season*(o.Years-1))-Math.Log(1+original*(o.Years-1)));
            if(Nhl82.Is(o.Club))e.Ambition+=age<26?8:3;
            else if(p.NhlCountry82=="RUS" || p.NhlCountry82=="BLR")e.Fit+=age>=28?12:5;
        }

        double Preference85(Player p,InternationalBid85 b)
        {
            if(b.Rights)return b.Fee;
            var e=EvaluateOffer(p,new AgentOffer{PlayerId=p.Id,Club=b.Buyer,Wage=b.Wage,Years=b.Years,Role=b.Role});
            CompareSalary85(p,e);
            return e.Total;
        }

        // Must be invoked after the original employer's accrual and after all games of the day.
        void Register85(Player p,int from,int to)
        {
            bool nhl=Nhl82.Is(to),entry=Entry85(p,to);
            // A transfer of rights alone never reaches registration. Keep completed
            // reports (private forecast), retire only the new owner's redundant tasks.
            Acquired36(p,to);
            p.LastMarket85=nhl?2:1;
            p.LocationClub=to;p.AssignedDay=p.ClubEntryDay=p.ReviewFrom=Day;
            p.AffiliateId=p.ShortUntil=p.WaiverUntil=p.LeagueRequest7=0;
            p.Claims.Clear();p.AppearanceDays.Clear();p.RehabFor=-1;
            p.StartingMarketWage=p.Wage;p.StartingMarketRating=p.Overall;
            p.MarketAdjustmentAtSigning=0;
            if(Nhl82.Is(from))Book82(from).Filed=0;
            if(nhl)
            {
                Book82(to).Filed=0;
                p.TwoWay=entry;
                Draft84.Pool.Remove(p.Id);
                var r=Draft84.Find(p.Id);
                if(r!=null)
                {
                    if(entry)
                    {
                        r.Entry=CapYear82;
                        if(p.Role==Hockey.Roles[0])
                        {
                            Players.Remove(p);Reserve82.Add(p);p.Jersey=0;
                        }
                    }
                    r.Owner=-1;r.Passed=r.End=0;r.Basis="signed";r.Review=false;
                    r.Blocked=true;
                }
            }
            NhlOffers82.RemoveAll(x=>x.Give==p.Id || x.Take==p.Id);
            Room?.Requests.RemoveAll(x=>x.Includes23(p.Id));
            LeagueBids24.RemoveAll(x=>x.All.Any(l=>l.Id==p.Id));
        }

        void Commit85(Player p,InternationalBid85 b)
        {
            int from=b.Seller,to=b.Buyer;
            var row=Begin41(b.Rights?"права НХЛ":"переход",p,to,b.Fee,automatic:!Managed(to) && !Managed(from),captureIntent:false);
            row.Intent17=b.Intent17;row.Plan17=b.Plan17;row.Role17=b.Role;
            if(b.Rights)
            {
                var r=Draft84.Find(p.Id);
                row.Seller=from;row.Previous=0;row.SellerBefore=Limits41(from).Cap;row.SellerCashBefore=Money(from);
                row.Public5.From=Hockey.Clubs[from];row.Public5.FromClub=from;row.Public5.FromLeague=History5.N;
                row.Public5.Conditions="Только права на переговоры в НХЛ до 01.06."+r.End+". Договор и регистрация сохранены.";
                r.Owner=to;r.Passed=0;
            }
            else
            {
                if(Nhl82.Is(from))
                {
                    p.ReturnCap85=Rate82(p,CapYear82).Net;
                    p.ReturnUntil85=Math.Max(p.ReturnUntil85,p.ContractEnd41);
                }
                if(Room==null || !Managed(from))EndPlayerCommitments(p);
                if(Reserve82.Remove(p))Players.Add(p);
                MovePlayer(p,to,b.Id);
                p.Wage=b.Wage;p.Years=b.Years;p.Role=Hockey.Roles[b.Role];p.Signed=true;
                p.ContractStartSeason=Nhl82.Is(to)?CapYear82:FinanceYear41;
                StartContract41(p);
                Register85(p,from,to);
                row.Public5.Conditions="Согласованное освобождение и регистрация. Новый договор до "+
                    (Nhl82.Is(to)?"30.06.":"31.05.")+p.ContractEnd41+".";
                ClearNegotiations42(new[]{p});
            }
            if(b.Fee>0)
            {
                string note=(b.Rights?"Права НХЛ":"Освобождение")+" · "+p.Name+" · "+row.Id;
                Post(to,new ClubEntry{Day=Day,Other=-Cost85(to,b.Fee),Description=note});
                Post(from,new ClubEntry{Day=Day,Other=Cost85(from,b.Fee),Description=note});
            }
            Finish41(row,p,hire:!b.Rights);
            row.Public5.Currency="RUB";
            if(!b.Rights && Reserve82.Contains(p))row.Public5.To="Резерв · "+Hockey.Clubs[to];
            if(b.Rights)
            {
                row.Wage=row.End=0;
                row.Public5.ToClub=to;row.Public5.ToLeague=History5.N;row.Public5.To=Hockey.Clubs[to];
            }
            string news=(b.Rights?"Права НХЛ · ":"Международный переход · ")+p.Name+" · "+Hockey.Clubs[from]+" → "+Hockey.Clubs[to]+
                ". Компенсация "+Compensation85(b.Fee)+".";
            Log(news);
            foreach(int t in new[]{to,from}.Where(Managed))
                MailTo(t,"Международный рынок",p.Name+" · зарегистрировано",news+" "+row.Public5.Conditions,Day);
            if(!b.Rights && Managed(to))AsManager(to,()=>Acquisition(p,32));
        }

        internal void ResolveInternational85()
        {
            if(!HasNhl82 || InternationalBids85.Count==0)return;
            foreach(var b in InternationalBids85.Where(x=>!x.Approved && x.Until<Day).ToArray())
                CloseRequest85(b,"Срок согласия истёк. Запросите условия заново.");
            var due=InternationalBids85.Where(x=>x.Approved && x.Due<=Day).Select(x=>x.Player)
                .Distinct().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            foreach(string id in due)
            {
                var p=Person85(id);
                var valid=new List<InternationalBid85>();
                foreach(var b in InternationalBids85.Where(x=>x.Player==id && x.Approved && x.Due<=Day).ToArray())
                {
                    string issue=b.Due==Day?Recheck85(b,p,Date):"Срок регистрации истёк.";
                    if(issue==null)valid.Add(b);
                    else
                    {
                        InternationalBids85.Remove(b);
                        Declined17(b.Buyer,id);
                        if(Managed(b.Buyer))MailTo(b.Buyer,"Международный рынок",p?.Name??"Отказ",issue,Day);
                        if(Managed(b.Seller))MailTo(b.Seller,"Международный рынок",p?.Name??"Отказ",
                            "Не пройдена итоговая регистрация. Договор, права и деньги остались без изменений.",Day);
                    }
                }
                var winner=valid.OrderByDescending(x=>Preference85(p,x)).ThenByDescending(x=>x.Fee)
                    .ThenBy(x=>StringSeed(id+"/"+Day+"/"+x.Buyer)).ThenBy(x=>x.Buyer).FirstOrDefault();
                if(winner==null)continue;
                Commit85(p,winner);
                foreach(var b in InternationalBids85.Where(x=>x.Player==id && x!=winner).ToArray())
                    CloseRequest85(b,"Выбраны другие условия. Выплат по вашей заявке нет.");
                InternationalBids85.Remove(winner);
            }
        }
    }
}
