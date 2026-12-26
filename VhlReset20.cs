using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Promotion still requires a genuine G7 licence. A sanction is mandatory
        // in either setting, but takes effect only at the August barrier.
        Field7 Field20(Field7 next)
        {
            if(!Active65)return next;
            var old=FieldFor7();
            var returning=old.Paused16.Where(t=>Case20(t)?.Phase==Phase20.Paused).ToArray();
            var drop=old.K.Where(t=>Case20(t)?.Phase==Phase20.Demotion).OrderBy(t=>Case20(t).Since).ThenBy(t=>t).ToArray();
            var stop=old.V.Where(t=>Case20(t)?.Phase==Phase20.Finish).OrderBy(t=>Case20(t).Since).ThenBy(t=>t).ToArray();
            var barred=next.K.Except(old.K).Where(t=>Case20(t)!=null).ToArray();
            if(returning.Length+drop.Length+stop.Length+barred.Length==0)return next;
            if(returning.All(next.V.Contains) && drop.All(next.V.Contains) && stop.All(next.Paused16.Contains) && barred.Length==0)
                return next;
            var up=next.K.Except(old.K).Except(barred).ToArray();
            var other=old.K.Except(next.K).Except(drop).ToArray();
            var idle=next.Paused16.Except(returning).Except(drop).Except(stop).ToArray();
            var back=old.Paused16.Except(idle).ToArray();
            // The calendar cannot sacrifice the minimum number of playoff teams.
            // In a mass crisis process the oldest cases first, retaining the others.
            int maxDrop=Math.Min(drop.Length,Math.Max(0,old.K.Length-other.Length+up.Length-Calendar7.MinK));
            string issue=null;
            for(int n=maxDrop;n>=0;n--)
            {
                var outTeams=other.Concat(drop.Take(n)).ToArray();
                int free=Nhl82.First-(old.K.Length+up.Length-outTeams.Length)-idle.Length-Competition7.V.Playoff;
                for(int m=Math.Min(stop.Length,free);m>=0;m--)
                {
                    var pauses=idle.Concat(stop.Take(m)).ToArray();
                    var field=BuildField7(outTeams,up,out issue,false,null,pauses,back);
                    if(field==null)continue;
                    field.News=FieldNews16(field);
                    if(n<drop.Length || m<stop.Length)field.News+=" Часть решений отложена из-за ограничений календаря. Контроль продолжается.";
                    return field;
                }
            }
            throw new InvalidOperationException("Не согласован календарь оздоровления · "+issue);
        }

        void NewYear20()
        {
            if(!Active65)return;
            foreach(int t in Offices7.Where(i=>Case20(i)!=null).ToArray())
            {
                var x=Case20(t);
                if(x.Phase==Phase20.Paused && Lower7(t))
                {
                    var office=Office62(t);
                    office.Manager=Manager62.Create(unchecked(BargainingSeed+SeasonYear),t,ProfileFor(t));
                    office.Course=Direction62.Recovery;office.Since=-1;office.Review=-100;
                    Accounts[t].Trust=55;
                    Begin20(t,"комплектование команды",owner:true);
                }
                else if(x.Phase==Phase20.Finish && Suspended16(t))CloseClub20(t);
                else if(x.Phase==Phase20.Demotion && Lower7(t))Begin20(t,"провал плана в КХЛ",strict:true);
                else if(Suspended16(t) && x.Phase!=Phase20.Paused)
                    Finance65[t].Control=null; // unrelated non-financial G7 suspension
            }
        }

        long Settlement20(Player p)
        {
            long cost=0;
            for(int year=SeasonYear;year<p.ContractEnd41+p.NextTerm41;year++)
                cost+=Math.Max(0,WageAt41(p,year))*Million41/(year==SeasonYear?4:5);
            return cost;
        }

        void CloseClub20(int t)
        {
            var office=Office62(t);
            office.Board17=null;
            office.Manager=null;
            office.Deferred=office.DeferredPlayer=null;
            var roster=ContractsOf41(t).ToArray();
            var staff=StaffDeals.Where(d=>d.Club==t).ToArray();
            var others=Players.Where(p=>p.Team==t && p.Relief).ToArray();
            LeagueBids24.RemoveAll(b=>b.Has(t));
            Listings87.RemoveAll(a=>a.Owner==t);
            foreach(var a in Listings87)a.Bids.RemoveAll(b=>b.Buyer==t);
            YouthOffers9.RemoveAll(b=>b.Owner==t || b.Buyer==t);
            InternationalBids85.RemoveAll(b=>b.Party(t));
            StaffBids23.RemoveAll(b=>b.Team==t || b.Seller==t);
            AgentOffers.RemoveAll(b=>b.Club==t);
            foreach(var p in Players.Concat(Farm))p.Claims.Remove(t);
            ClearNegotiations42(roster);
            long players=roster.Where(p=>!p.Called9).Sum(Settlement20);
            long salaries=staff.Sum(d=>(long)Severance62(d))*Million41;
            Capitalise20(t,players+salaries,"Гарантия расчёта при банкротстве");
            if(players+salaries>0)Post(t,new ClubEntry{Day=Day,Settlement=players,StaffCost=salaries,
                Description="Банкротство · расчёт с игроками и штабом"});
            foreach(var d in staff)RemoveStaff232(d);
            foreach(var p in others)
            {
                EndPlayerCommitments(p);
                Players.Remove(p);p.Relief=false;p.AffiliateId=-1;
                if(!Farm.Contains(p))Farm.Add(p);
            }
            foreach(var p in roster)
            {
                EndPlayerCommitments(p);
                if(p.Called9)
                {
                    Players.Remove(p);p.Called9=p.Signed=false;p.JuniorRights=true;
                    p.AffiliateId=1000+p.JuniorClub41;p.Role=null;
                    Youth41.Add(p);
                    continue;
                }
                int wage=MarketWage(p);
                if(Farm.Remove(p)) {LeaveAffiliate24(p);Players.Add(p);}
                p.AffiliateId=0;p.LocationClub=-1;p.LeagueRequest7=0;
                ClearContract20(p,wage);
                p.Search9=Day+1;p.FreeFrom19=Day;
                if(!ConfirmRelease5("B20-"+Day+"-"+t+"-"+p.Id,p,t,"банкротство"))
                    throw new InvalidOperationException("Не подтверждено расторжение при банкротстве.");
            }
            OtherPayroll[t]=0;
            Finance65[t].Control=new Control20{Year=SeasonYear,Since=Day,Phase=Phase20.Paused};
            Notify20(t,"Банкротство · сезон вне соревнований");
            if(Managed(t))MailTo(t,"Совет лиги","Расчёт завершён",roster.Length+" игроков, "+staff.Length+
                " сотрудников. "+Status20(t)+(Room==null?" В разделе «Состав лиг» доступны вакансии.":""),Day);
        }
    }
}
