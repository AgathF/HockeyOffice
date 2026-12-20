using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal void Start87(Player p)
        {
            bool nhl=Nhl82.Is(p.Team);
            p.WaiverUntil=Day+(nhl?1:2);
            p.WaiverRanks=Priority87(nhl);
            p.Claims.Clear();
            p.ListedUntil42=0;
            WaiversFiled++;
            string league=nhl?History5.N:History5.V;
            Route5(p,"список отказов",p.Team,p.Team,Hockey.Clubs[p.Team],"Список отказов",league,league,Managed(p.Team)?"Менеджер":"ИИ");
            if(!nhl)Transactions41.Last().Public5.FromClub=Transactions41.Last().Public5.ToClub=Registry7.VId(p.Team);
            string message=p.Name+" · "+Hockey.Clubs[p.Team]+" · до "+DateOf(p.WaiverUntil)+
                (nhl?". Заявки в ведомости НХЛ.":". Заявки в разделе «ВХЛ и резерв».");
            Log(league+" · "+message);
            foreach(var t in nhl?Nhl82.Teams:Vhl7())
                MailTo(t,"Лига","Список отказов · "+league,message,Day,p.Id);
            foreach(var o in NhlOffers82.Where(o=>o.Give==p.Id || o.Take==p.Id).ToArray())
            {
                NhlOffers82.Remove(o);
                foreach(int t in new[]{o.From,o.To})MailTo(t,"Лига","Пересмотрите обмен",
                    p.Name+" в списке отказов. После расчёта проверьте владельца договора.",Day,p.Id);
            }
        }

        internal string SetClaim87(string id,int t,bool submit)
        {
            var p=WaiverPool87(t).FirstOrDefault(q=>q.Id==id && q.Team!=t);
            if(p==null || p.Claims.Contains(t)==submit)return "Список отказов изменился. Обновите заявку.";
            if(!submit){p.Claims.Remove(t);return null;}
            string error=ClaimIssue87(p,t);
            if(error!=null)return error;
            p.Claims.Add(t);
            return null;
        }

        bool Interested87(Player p,int t)
        {
            bool nhl=Nhl82.Is(t);
            var position=Players.Where(q=>q.Team==t && q.Position==p.Position && !q.Retired && q.ReturnDay<=Day && q.WaiverUntil==0);
            int depth=position.Count(),need=RoleSlots(p.Position);
            if(depth>need || Money(t)<=0)return false;
            double talent=MarketRating36(t,p);
            double charge=nhl?Rate82(p,CapYear82).Net/1000000.0:p.Wage/4.0;
            double threshold=(nhl?73:62)+(depth>=need?4:0)+charge*.7+Math.Max(0,p.AgeIn(SeasonYear)-30)*.4;
            return talent>=threshold;
        }

        // Used before daily payroll accrual. Repeated mornings skip settled rows.
        internal void ResolveWaivers87()
        {
            if(HasNhl82)foreach(var p in Players.Where(p=>Nhl82.Is(p.Team) &&
                p.ClearedYear87==CapYear82 && p.LastCount87<Day))
            {
                p.ActiveDays87++;
                p.LastCount87=Day;
            }
            foreach(var p in Players.Where(p=>p.WaiverUntil>0 && p.WaiverUntil<=Day &&
                (Nhl82.Is(p.Team) || World73 && Lower7(p.Team))).OrderBy(p=>p.Id,StringComparer.Ordinal).ToArray())
            {
                int from=p.Team;
                bool nhl=Nhl82.Is(from);
                int[] clubs=nhl?Nhl82.Teams:Vhl7();
                var priority=p.WaiverRanks??Priority87(nhl);
                foreach(int t in clubs.Where(t=>t!=from && !Managed(t) && !p.Claims.Contains(t)))
                    if(Interested87(p,t) && ClaimIssue87(p,t)==null)p.Claims.Add(t);

                // Recheck claims after any earlier award that could consume a slot.
                var order=p.Claims.Except(priority).Concat(priority.Where(p.Claims.Contains)).Where(clubs.Contains).Distinct().ToArray();
                var valid=order.Where(t=>ClaimIssue87(p,t)==null).ToArray();
                int to=valid.FirstOrDefault();
                foreach(int t in order.Except(valid))
                    MailTo(t,"Лига","Отказы · заявка недействительна",p.Name+" · "+ClaimIssue87(p,t),Day,p.Id);
                foreach(int t in valid.Skip(1))
                    MailTo(t,"Лига","Отказы · приоритет другого клуба",p.Name+" → "+Hockey.Clubs[to]+". Списания нет.",Day,p.Id);

                p.WaiverUntil=0;
                p.Claims.Clear();
                p.WaiverRanks=null;
                string result;
                if(valid.Length==0)
                {
                    bool assign=nhl && CanSend82(p);
                    if(assign)
                    {
                        p.ClearedYear87=CapYear82;
                        Service87(p,out p.GamesAtClear87,out _);
                        p.ActiveDays87=0;
                        p.LastCount87=Day;
                        if(Managed(from))AsManager(from,()=>SetActive82(p,false));
                        else SetActive82(p,false);
                    }
                    else
                    {
                        string league=nhl?History5.N:History5.V;
                        Route5(p,"отказы без перехода",from,from,"Список отказов",Hockey.Clubs[from],league,league,"Лига");
                        if(!nhl)Transactions41.Last().Public5.FromClub=Transactions41.Last().Public5.ToClub=Registry7.VId(from);
                    }
                    result=p.Name+(order.Length>0?" · нет действительных заявок. ":" · заявок нет. ")+
                        (assign?"Направлен в резерв.":nhl?"Перевод недоступен. Остался в заявке.":"Остаётся в клубе.")+" Договор сохранён.";
                }
                else
                {
                    WaiversWon++;
                    long fee=nhl?WaiverFee87(p):0;
                    var record=nhl?null:Begin41("отказы",p,to,automatic:!Managed(to));
                    if(Room==null || !Managed(from))EndPlayerCommitments(p);
                    MovePlayer(p,to);
                    p.ClubEntryDay=p.ReviewFrom=p.AssignedDay=Day;
                    p.LocationClub=to;
                    p.AppearanceDays.Clear();
                    p.LeagueRequest7=0;
                    Acquired36(p,to);
                    if(nhl)
                    {
                        // The original SPC, retention and cash schedule follow the player.
                        foreach(var a in NhlPayBook82.Where(a=>a.Id==p.Id && a.Year>=CapYear82))a.Team=to;
                        Book82(from).Filed=Book82(to).Filed=0;
                        p.ClaimedYear87=CapYear82;
                        p.ClearedYear87=0;
                        string note="Тариф за отказы НХЛ · "+p.Name;
                        Post(to,new ClubEntry{Day=Day,Other=-10L*fee,Description=note});
                        Post(from,new ClubEntry{Day=Day,Other=10L*fee,Description=note});
                        Route5(p,"отказы",from,to,Hockey.Clubs[from],Hockey.Clubs[to],History5.N,History5.N,"Лига");
                        Transactions41.Last().Public5.Conditions="Сохранён договор. Тариф ≈ "+NhlRules82.Usd(fee);
                    }
                    else
                    {
                        Finish41(record,p);
                        var route=record.Public5;
                        route.FromLeague=route.ToLeague=History5.V;
                        route.FromClub=Registry7.VId(from);
                        route.ToClub=Registry7.VId(to);
                    }
                    Room?.Requests.RemoveAll(x=>x.Includes23(p.Id));
                    LeagueBids24.RemoveAll(x=>x.All.Any(l=>l.Id==p.Id));
                    result=p.Name+" → "+Hockey.Clubs[to]+". Договор сохранён. "+
                        (nhl?"Тариф ≈ "+NhlRules82.Usd(fee):"Без компенсации.");
                    MailTo(to,"Лига","Успешная заявка с отказов",result,Day,p.Id);
                    Changed62(to,true);
                }
                Changed62(from,true);
                Log("Отказы · "+result);
                MailTo(from,"Лига","Результат отказов",result,Day,p.Id);
            }
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer VhlWaiver87()
        {
            string issue=game.VhlIssue87(p,club);
            if(issue!=null)return Answer.No(issue);
            game.Start87(p);
            return Answer.Yes("ВХЛ · "+p.Name+" в списке отказов до "+game.DateOf(p.WaiverUntil)+".");
        }
    }
}
