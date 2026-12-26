using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Use the positional floor already enforced for packages in LeagueMarket24.
        // RoleSlots remains the target. A short bench is different from the one goalie
        // whose minutes are recorded by FarmGame.
        internal static int MinimumSide15(string pos)=>pos=="Вратарь"?2:pos=="Защитник"?5:10;

        bool Available15(Player p)=>AvailableOn18(p,Day);
        static bool AvailableOn18(Player p,int day)=>!p.Retired && p.ReturnDay<=day && p.WaiverUntil==0 &&
            p.LastFarmGame!=day && (p.AffiliateId==0 || p.AssignedDay<day) &&
            (p.AppearanceDays.Count==0 || p.AppearanceDays.Last()!=day);

        internal Player[] LowerPool15(int t)=>Eligible73(t).Where(Available15).ToArray();
        Player[] DomesticPool15(int t)=>Lower7(t)?LowerPool15(t):
            ForeignQuota.Unique(Players.Where(p=>p.Team==t && !p.InSystem && Available15(p) && KhlAge9(t,p))).ToArray();

        static string Shortage15(Player[] pool)
        {
            var missing=FarmRoles.Select(pos=>new{Role=pos,Count=pool.Count(p=>p.Position==pos),Min=MinimumSide15(pos)})
                .Where(x=>x.Count<x.Min).Select(x=>x.Role+" "+x.Count+"/"+x.Min);
            return string.Join(", ",missing);
        }

        // A junior right isn't a loan. An AI recall must not appropriate someone's
        // active assignment or remove the last usable unit at the receiving club.
        bool RecallSafe15(Player p)
        {
            if(p.JuniorRights || p.AffiliateId<=0)return true;
            int host=Registry7.VSlot(p.AffiliateId);
            if(host<0 || !Lower7(host) || host==p.Team)return true;
            return !Managed(host) && HostCovered18(p,host,Day);
        }

        bool CanStaff15(int t)=>!Managed(t) || Assisted(t) && Date.Month>=6 && Date.Month<=8;

        // Only a regular paid entry contract or a one-year low-cost free agent can
        // fill a real vacancy under a cash squeeze. No fees, waivers, or new credit.
        internal bool Essential15(int t,Player p,Player drop,int wage,int term,int fee,long payroll)
        {
            if(!Active65 || !Lower7(t) || fee!=0 || !CanStaff15(t) || wage<1 || wage>3 ||
                p.Retired || p.Relief || p.WaiverUntil!=0 || p.ReturnDay>Day)return false;
            bool rights=drop==p && p.Team==t && p.JuniorRights && Farm.Contains(p) && wage==p.Wage && term==p.Years;
            bool agent=drop==null && p.Team<0 && !p.InSystem && !p.JuniorRights && term==1;
            if(!rights && !agent)return false;
            var pool=LowerPool15(t);
            if(pool.Count(x=>x.Position==p.Position)>=RoleSlots(p.Position))return false;
            long bids=AgentOffers.Where(o=>o.Club==t && o.PlayerId!=p.Id).Sum(o=>o.Rub29);
            long budget=LowerBudget15(t);
            if(payroll+bids<=budget)return true;
            if(agent && wage==1 && bids==0 && CashCover29(t,p.Position))return true;
            // Underfunded reserves can still convert entry rights one actual
            // vacancy at a time. Issue41 has already checked both caps.
            if(!rights || bids>0 || payroll>Cap73(t)*Million41 || payroll-AnnualWages(t)>3*Million41)return false;
            // Age and import limits can leave a signed veteran off the list.
            // Count eligible contracts (including injuries) rather than every name.
            var signed=Eligible73(t).Where(q=>q.Position==p.Position);
            return pool.Count(q=>q.Position==p.Position)<MinimumSide15(p.Position) &&
                signed.Count()<MinimumSide15(p.Position) && CanRegister(t,p);
        }

        // Paid contracts count at their full cash cost, including cap-exempt players.
        // No transfer income, relief, unsold stock or outstanding parent invoices.
        internal long LowerBudget15(int t)
        {
            var p=Terms65.All[t];
            var a=Accounts[t];
            var b=Finance65[t];
            long commitments=b.Income-b.Bills.Where(x=>x.Source=="farm" && x.Year==b.Year &&
                x.Due<=Day && x.Remaining>0).Sum(x=>x.Remaining);
            int year=Math.Max(b.Year,FinanceYear41);
            long signed=a.Retail6.Deals.Where(x=>x.Covers(year)).Sum(x=>x.Annual);
            long local=Math.Max(0,p.Reference-p.Core);
            long operations=p.Staff+p.Operations+Math.Max(162000000L,12*MonthlyUpkeep(t)+96000000L);
            long liabilities=a.Unpaid73+Math.Max(0,a.Debt-Money(t))+Reserved14(t);
            long margin=commitments+Math.Min(local,signed+local/2)-operations-liabilities;
            long ordinary=Base14.Payroll(p);
            // Reserve at most the cost of the 17 starter contracts under a workout.
            long minimum=FarmRoles.Sum(pos=>MinimumSide15(pos))*3*Million41;
            return Math.Min(ordinary,Math.Max(minimum,margin*10000/(10000+p.Bps)));
        }

        bool RenewalRoom15(Player p,int wage)
        {
            int t=p.Team;
            if(Renewal20(p,wage)!=null)return false;
            if(!Active65 || !Lower7(t))return true;
            int year=p.ContractEnd41;
            var next=ContractsOf41(t).Where(x=>x!=p && x.ContractEnd41+x.NextTerm41>year).ToArray();
            long committed=OtherPayroll[t]*Million41+next.Sum(x=>WageRub29(x,year));
            int missing=FarmRoles.Sum(pos=>Math.Max(0,(Managed(t)?MinimumSide15(pos):RoleSlots(pos))-
                next.Count(x=>x.Position==pos && !x.InSystem)-(p.Position==pos?1:0)));
            return committed+(wage+3*missing)*Million41<=LowerBudget15(t);
        }

        // Before the June roll, protect the other positions even when a cheap
        // contract carries no cap charge. Leave room for the first available rights.
        int VacancyCost15(Player[] roster,int t,Player candidate)
        {
            int amount=0;
            foreach(string pos in FarmRoles)
            {
                int have=roster.Count(p=>p.Team==t && !p.InSystem && p.Position==pos && p.ReturnDay<=Day &&
                    (p==candidate || p.ContractEnd41>SeasonYear+1));
                amount+=Math.Max(0,(Managed(t)?MinimumSide15(pos):RoleSlots(pos))-have)*3;
            }
            return amount;
        }

        IEnumerable<Player> RenewalOrder15(Player[] roster,int t)
        {
            var pending=roster.Where(q=>q.ContractEnd41<=SeasonYear+1);
            double merit(Player q)=>Rank419(q,t)+.16*ReplacementG41(q,null)+Retain64(q);
            if(!Active65 || !Lower7(t))
                return pending.OrderByDescending(merit).ThenBy(q=>q.Id,StringComparer.Ordinal);
            var keep=roster.Where(p=>p.ContractEnd41>SeasonYear+1 && !p.InSystem).ToLookup(p=>p.Position);
            return pending.GroupBy(q=>q.Position).SelectMany(g=>g.OrderBy(p=>RenewalAsk41(p,
                Managed(t)?1:Term62(t,p),RenewalRole64(p))).ThenByDescending(merit).ThenBy(p=>p.Id,StringComparer.Ordinal)
                .Select((p,i)=>new{Player=p,Index=i+keep[g.Key].Count(),Min=MinimumSide15(g.Key)}))
                .OrderBy(x=>x.Index/(double)x.Min).ThenBy(x=>x.Player.Id,StringComparer.Ordinal).Select(x=>x.Player);
        }

        Player[] FillReserve15(int t,Player[] pool,bool emergency)
        {
            if(!CanStaff15(t) && !(emergency && Order20(t)))return pool;
            foreach(string pos in FarmRoles)
            {
                int want=emergency?MinimumSide15(pos):RoleSlots(pos);
                if(pool.Count(p=>p.Position==pos)>=want)continue;
                var rights=Farm.Where(p=>p.Team==t && p.Position==pos && !p.Retired && p.WaiverUntil==0 &&
                    RecallReady18(p,Day) && RecallSafe15(p))
                    .OrderBy(p=>p.JuniorRights).ThenBy(p=>p.Wage).ThenByDescending(p=>Estimate9(t,p))
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).ToList();
                foreach(var p in rights)
                {
                    if(!CanRegister(t,p) || pool.Any(x=>ForeignQuota.Key(x)==ForeignQuota.Key(p)))continue;
                    bool urgent=emergency && p.JuniorRights && Lower7(t) && Active65 &&
                        AnnualWages(t)+p.Wage*Million41>LowerBudget15(t);
                    if(emergency && Keeper42(p) && p.JuniorRights && pool.Any(Keeper42) && TemporaryGap18(t))continue;
                    Recall(p,automatic:true);
                    if(!Players.Contains(p))continue;
                    if(urgent)Trace62(t,"Аварийный вызов из своего резерва · "+pos+" · "+p.Wage+" млн ₽ в год.");
                    pool=DomesticPool15(t);
                    if(pool.Count(q=>q.Position==pos)>=want)break;
                }
            }
            return pool;
        }

        bool LoanCover15(int t,string pos)
        {
            if(!Lower7(t) || Managed(t))return false;
            int parent=Parent14(t),id=Registry7.VId(t);
            if(parent<0 || Managed(parent) || !FarmSlot(parent,id))return false;
            var available=DomesticPool15(parent).Where(p=>p.Position==pos && !p.Relief).ToArray();
            if(available.Length<=RoleSlots(pos)+1)return false;
            foreach(var p in available.Where(p=>p.CanGoDirect && !p.JuniorRights && !Reserved85(p.Id) &&
                !p.InSystem && p.ClubEntryDay<Day && Registration73(t,p,loan:true)==null)
                .OrderBy(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal))
            {
                SendDown(p,id);
                if(Farm.Contains(p))return true;
            }
            return false;
        }

        void StaffDomestic15()
        {
            if(!Active65 || (Date.Month<6 && Date.Month!=1) || Date.Day%7!=1)return;
            foreach(int t in Playing16.Where(i=>!Nhl82.Is(i) && CanStaff15(i)))
            {
                if(Lower7(t) && !Managed(t)){StaffVhl29(t);continue;}
                var pool=DomesticPool15(t);
                if(!FarmRoles.Any(pos=>pool.Count(p=>p.Position==pos)<RoleSlots(pos)))continue;
                pool=FillReserve15(t,pool,true);
                if(Shortage15(pool)=="")pool=FillReserve15(t,pool,false);
                if(!RegistrationWindow42(t,Date.AddDays(2)) || AgentOffers.Any(o=>o.Club==t))continue;
                foreach(string pos in FarmRoles.Where(role=>pool.Count(p=>p.Position==role)<RoleSlots(role))
                    .OrderBy(role=>pool.Count(p=>p.Position==role)>=MinimumSide15(role)))
                {
                    if(pool.Count(p=>p.Position==pos)<MinimumSide15(pos) && LoanCover15(t,pos))break;
                    // Submit through the normal auction. The agent and registrar check
                    // the conditions again on the decision day.
                    var free=Players.Where(p=>p.Team<0 && p.Position==pos && !p.JuniorRights && !p.InSystem &&
                        Available15(p) && !p.Relief && !Cooling41(p) && !Reserved85(p.Id) && CanRegister(t,p))
                        .OrderBy(p=>p.Wage).ThenByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(12);
                    foreach(var p in free)
                    {
                        int ask=Quote(p,t,false,1,0,0).Ask;
                        if(ask<1 || ask>(Lower7(t)?3:6))continue;
                        SubmitFreeAgentOffer(p,t,ask,1,0,automatic:true);
                        if(AgentOffers.Any(o=>o.Club==t))break;
                    }
                    if(AgentOffers.Any(o=>o.Club==t))break;
                }
            }
        }

        // A reserve keeper can cover an injury without a new multi-year deal.
        // Keep the existing relief flag, no loan or change of employer. FarmMorning
        // sends the player back as soon as another healthy keeper is available.
        void Backup15(int t)
        {
            if(!CanStaff15(t))return;
            var p=Farm.Where(x=>x.Team==t && x.JuniorRights && Keeper42(x) && !x.Retired &&
                    RecallReady18(x,Day) &&
                    CanRegister(t,x)).OrderByDescending(x=>Estimate9(t,x)).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault();
            if(p==null)return;
            Recall(p,true);
            if(Players.Contains(p))EmergencyCalls++;
        }

        void WarnSide15()
        {
            if(!World73 || Nhl82.Is(Club))return;
            var next=NextClubGame();
            if(next==null || next.Day!=Day+1 && next.Day!=Day+3)return;
            var pool=OnDate18(Club,Roster18(Club),next.Day);
            string gap=Shortage15(pool);
            if(gap!="" || pool.Count(Keeper42)==2 && !Backups18(Club,next.Day).Any())
                Advice18(next.Day,gap);
        }

        // Gate both sides at the actual start, after pending73 and all KHL calls.
        // No simulated score, attendance or personal records for an unplayed game.
        internal string CheckSide15(int t)
        {
            var pool=DomesticPool15(t);
            if(Shortage15(pool)!="")pool=FillReserve15(t,pool,true);
            if(!pool.Any(Keeper42) && CanStaff15(t)){
                if(Lower7(t))Backup15(t);else CoverGoal(t);
                pool=DomesticPool15(t);
            }
            if(pool.Count(Keeper42)==1){Backup15(t);pool=DomesticPool15(t);}
            if(!Lower7(t))pool=SelectSquad(t,SystemFor(t),null).All.ToArray();
            string issue;
            if(Lower7(t))issue=Shortage15(pool);
            else if(!KhlLocals9(t,Players.Where(p=>p.Team==t && !p.InSystem)))
                issue="КХЛ · иностранному клубу нужны десять граждан своей страны или России в основной заявке.";
            else issue=KhlSheet9(t,pool)??"";
            if(issue=="")return null;
            if(Managed(t))MailTo(t,"Заявка","Не хватает игроков",issue+
                ". Откройте резерв, вызовите своих игроков или предложите договор свободному агенту до закрытия окна.",Day);
            return Hockey.Clubs[t]+" · "+issue;
        }

        int Technical15(int home,int away,bool cup,string a,string b,out string reason)
        {
            reason=string.Join(". ",new[]{a,b}.Where(x=>x!=null));
            if(a==null)return 0;
            if(b==null)return 1;
            if(!cup){reason+=". Обе стороны без очков.";return -1;}
            reason+=". При двойном недопуске в серии преимущество у клуба выше в регулярном чемпионате.";
            bool lower=Lower7(home);
            var order=lower?VhlTable(SeasonYear).Select(r=>Registry7.VSlot(r.Id)):Standings().Select(r=>r.Club);
            return order.First(t=>t==home || t==away)==home?0:1;
        }

        bool LowerStart15(VhlGame card)
        {
            int home=Registry7.VSlot(card.Home),away=Registry7.VSlot(card.Away);
            var a=CheckSide15(home);var b=CheckSide15(away);
            if(a==null && b==null)return true;
            int win=Technical15(home,away,card.Stage>0,a,b,out card.Reason15);
            card.Forfeit24=true;card.A=win==0?5:0;card.B=win==1?5:0;
            Log("ВХЛ · технический результат · "+card.Reason15);
            return false;
        }
    }
}
