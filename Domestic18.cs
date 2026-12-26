using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Outlook41.Free is a display value clipped at zero. Retain the sign
        // of a shortfall when comparing two plans before committing wages.
        static long Headroom18(Outlook41 plan)=>plan.Low-plan.Conditional-plan.Bids;

        IEnumerable<Player> Roster18(int t)=>Lower7(t)?LowerRoster7(Registry7.VId(t)):
            Players.Where(p=>p.Team==t && !p.InSystem && !p.Retired);

        // A forecast for a particular date, independent of today's minutes.
        // Count eligible spares too, not just the two goalies selected to dress.
        Player[] OnDate18(int t,IEnumerable<Player> roster,int day)
        {
            if(Lower7(t))return EligibleOn18(t,roster,day).Where(p=>AvailableOn18(p,day)).ToArray();
            var ready=ForeignQuota.Unique(roster.Where(p=>AvailableOn18(p,day))).ToArray();
            if(!ForeignQuota.Applies(t))return ready;
            var imports=ready.Where(p=>CountsAt64(t,p)).ToArray();
            if(imports.Length<=ForeignQuota.Limit && imports.Count(Keeper42)<=1)return ready;
            var group=ready.Except(imports).ToList();
            int left=ForeignQuota.Limit;
            foreach(string role in FarmRoles.OrderByDescending(r=>r==Net88))
                foreach(var p in imports.Where(x=>x.Position==role).OrderByDescending(x=>Estimate9(t,x))
                    .Take(Math.Min(left,Math.Max(0,MinimumSide15(role)-group.Count(x=>x.Position==role))))
                    .Take(role==Net88?1:ForeignQuota.Limit))
                {group.Add(p);left--;}
            var extras=imports.Except(group).Where(p=>!Keeper42(p) || !group.Any(q=>Keeper42(q) && CountsAt64(t,q)))
                .OrderByDescending(p=>Estimate9(t,p)).Take(left).ToArray();
            return group.Concat(extras.Where(p=>!Keeper42(p))).Concat(extras.Where(Keeper42).Take(1)).ToArray();
        }

        bool HostCovered18(Player p,int host,int day)
        {
            var rest=Roster18(host).Where(x=>x!=p).ToArray();
            return OnDate18(host,rest,day).Count(x=>x.Position==p.Position && !x.Relief)>=MinimumSide15(p.Position);
        }

        bool RecallReady18(Player p,int day)
        {
            if(!ClearYouth9(p) || p.Retired || p.Team<0 || p.Relief || p.ReturnDay>day || p.WaiverUntil!=0 ||
                p.LastFarmGame==day || p.AppearanceDays.Count!=0 && p.AppearanceDays.Last()==day || Reserved85(p.Id) ||
                p.JuniorRights && p.AgeIn(SeasonYear)<18)return false;
            if(p.AffiliateId<=0 || p.JuniorRights)return true;
            int host=Registry7.VSlot(p.AffiliateId);
            return p.AssignedDay<day && host>=0 && Lower7(host) && Loan24(p,host) &&
                p.ContractEnd41+p.NextTerm41>FinanceYear41 &&
                Farms7().Any(a=>a.Id==p.AffiliateId && a.Parent==p.Team);
        }

        IEnumerable<Player> Backups18(int t,int day)
        {
            foreach(var p in Farm.Where(x=>x.Team==t && Keeper42(x) && RecallReady18(x,day) && CanRegister(t,x)))
            {
                if(!p.JuniorRights && p.AffiliateId>0)
                {
                    int host=Registry7.VSlot(p.AffiliateId);
                    if(Managed(host) || !HostCovered18(p,host,day))continue;
                }
                if(!p.JuniorRights && Issue41(t,p,p,0,p.Years,automated:true)!=null)continue;
                yield return p;
            }
        }

        bool TemporaryGap18(int t)
        {
            var signed=Roster18(t).Where(p=>Keeper42(p) && !p.Relief && !p.JuniorRights && p.WaiverUntil==0).ToArray();
            if(!signed.Any(p=>p.ReturnDay>Day))return false;
            return OnDate18(t,Roster18(t).Where(p=>!p.Relief && !p.JuniorRights),signed.Max(x=>x.ReturnDay)+1)
                .Count(Keeper42)>=2;
        }

        string ReleaseKeeper18(int t,Player[] leaving,Player[] joining)
        {
            if(!World73 || Managed(t) || Nhl82.Is(t) || !leaving.Any(Keeper42))return null;
            var roster=Roster18(t).Where(p=>!p.Relief && !p.JuniorRights).ToArray();
            var after=roster.Except(leaving).Concat(joining).ToArray();
            int before=OnDate18(t,roster,Day+1).Count(Keeper42);
            int next=OnDate18(t,after,Day+1).Count(Keeper42);
            if(next<before && (next<2 || next<3 && !Backups18(t,Day+1).Any()))
                return "Прежнему клубу нужен доступный вратарь взамен.";
            if(LowerSoon18(t) && after.Count(p=>LowerKeeper18(t,p))<Math.Min(2,roster.Count(p=>LowerKeeper18(t,p))))
                return "Нельзя лишиться пары перед переходом в ВХЛ.";
            return null;
        }

        bool HoldCover18(Player p)=>World73 && Keeper42(p) && TemporaryGap18(p.Team) &&
            OnDate18(p.Team,Roster18(p.Team).Where(x=>x!=p),Day).Count(Keeper42)<2;

        Player Junior18(int t)
        {
            var students=Youth41.Where(x=>x.Team==t && !x.Retired && Keeper42(x) && x.ReturnDay<=Day).ToArray();
            if(students.Length<2)return null;
            return students.Where(p=>ClearYouth9(p) && YouthAllowed9(p) && YouthDepth9(p) && p.AgeIn(SeasonYear)>=18 && p.LastFarmGame!=Day && p.WaiverUntil==0 &&
                p.Attributes?.Length==6 && !Reserved85(p.Id) && CanRegister(t,p) && FindPro(p.Id)==null)
                .OrderByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
        }

        bool LowerSoon18(int t)=>Dynamic7 && !Lower7(t) && Review7Now?.Plan?.V.Contains(t)==true;
        bool LowerKeeper18(int t,Player p)=>Keeper42(p) && !p.Relief &&
            (!ForeignQuota.Applies(t) || !ForeignQuota.CountsFor(t,p,SeasonYear+1,true));

        void PrepareLower18()
        {
            if(!World73 || !Dynamic7 || Review7Now?.Plan==null || Date.Month<6 || Date.Month>7)return;
            foreach(int t in Khl7().Where(LowerSoon18))
            {
                if(Players.Count(x=>x.Team==t && !x.Retired && LowerKeeper18(t,x) && x.ReturnDay<=August(SeasonYear+1))>=2)continue;
                var p=Backups18(t,Day).Where(x=>LowerKeeper18(t,x)).OrderBy(x=>x.JuniorRights)
                    .ThenBy(x=>x.Wage).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault();
                if(p==null)continue;
                string reason=Issue41(t,p,p,p.JuniorRights?p.Wage:0,p.Years,automated:true);
                if(p.JuniorRights && (Accounts[t].Unpaid73>0 || !RosterRoom18(t,p,p.Wage,p.Years,true) || Available14(t)<p.Wage*Million41/12 ||
                    Headroom18(Forecast41(t,p.Wage*Million41))<0))reason="нет покрытия оклада";
                if(Managed(t)){
                    if(Date.Day==1 || Day==August(SeasonYear+1)-1)
                        MailTo(t,"Заявка","Переход в ВХЛ",p.Name+" · "+p.Wage+" млн ₽ в год · "+
                            (reason??"Вызовите через «ВХЛ и резерв» до "+DateOf(August(SeasonYear+1)-1))+".",Day,p.Id);
                }
                else if(reason==null)Recall(p,automatic:true);
                else if(Date.Day%7==1 || Day==August(SeasonYear+1)-1)
                    Trace62(t,"Генменеджер · ВХЛ · "+p.Name+" · "+reason+" · пересмотр "+DateOf(Day+1));
            }
        }

        // Last four weeks of the KHL market. Protect a short blue line with a
        // low-cost contract when relying on unsigned rights would require a
        // new financial decision after the window. No borrowing or free player.
        void PrepareDefense18(int t)
        {
            if(Managed(t) || Lower7(t) || !WindowG41(Date) || WindowG41(Date.AddDays(28)) ||
                Accounts[t].Unpaid73>0 || Available14(t)<=0)return;
            const string role="Защитник";
            int target=RoleSlots(role)+2;
            int n=Roster18(t).Count(p=>p.Position==role && Available15(p) && !Reserved85(p.Id));
            if(n>=target)return;
            var options=Farm.Where(p=>p.Team==t && p.Position==role && RecallReady18(p,Day) &&
                RecallSafe15(p) && CanRegister(t,p)).ToList();
            n+=options.Count(p=>!p.JuniorRights && Issue41(t,p,p,0,p.Years,automated:true)==null);
            if(n>=target)return;
            foreach(var p in options.Where(p=>p.JuniorRights && p.Wage<=3).OrderByDescending(p=>Estimate9(t,p))
                .ThenBy(p=>p.Id,StringComparer.Ordinal)){
                if(!RosterRoom18(t,p,p.Wage,p.Years,n<MinimumSide15(role)) ||
                    Headroom18(Forecast41(t,p.Wage*Million41))<0)break;
                Recall(p,automatic:true);
                if(Players.Contains(p)){
                    Trace62(t,"Запас защитников до закрытия · "+p.Name+" · "+p.Wage+" млн ₽.");
                    break;
                }
            }
        }

        void PrepareRosters18()
        {
            if(!World73 || Date.Month==6 || Date.Month==7)return;
            var owned=Players.Where(p=>p.Team>=0 && Keeper42(p) && !p.Retired).ToLookup(x=>x.Team);
            foreach(int t in Playing16.Where(i=>!Nhl82.Is(i) && CanStaff15(i)))
            {
                PrepareDefense18(t);
                var ready=Lower7(t)?DomesticPool15(t).Where(Keeper42).ToArray():OnDate18(t,owned[t],Day);
                int active=ready.Count(x=>!x.Relief);
                if(active>=3 && !Deadline62)continue;
                if(active<2 && !Managed(t) && !Lower7(t))
                {
                    var readyJunior=Youth41.FirstOrDefault(x=>x.Team==t && Keeper42(x) && YouthDepth9(x) && Movement9(t,x,true)==null);
                    if(readyJunior!=null && Move9(t,readyJunior,true).Ok && ++active>=2)continue;
                }
                var backup=Backups18(t,Day).OrderBy(p=>p.JuniorRights).ThenByDescending(p=>Estimate9(t,p))
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).ToList();
                bool temporary=TemporaryGap18(t);
                int target=!Lower7(t) && Deadline62 && (temporary || active+backup.Count==3)?4:3;
                // Graduate a real eligible prospect before the window closes.
                // This transfers rights only. A regular call still requires a contract.
                if(active+backup.Count<target && RegistrationWindow42(t,Date) && !Managed(t) &&
                    (active<2 || !Lower7(t) || backup.Count==0) && !backup.Any(p=>p.JuniorRights))
                {
                    var child=Junior18(t);
                    if(child!=null && GraduateVhl41(child,t)){
                        Youth41.Remove(child);
                        backup.Add(child);
                        Trace62(t,"Резерв из МХЛ · "+child.Name+" · права, оклад при оформлении "+child.Wage+" млн ₽.");
                    }
                }
                if(active>=2 || ready.Any(p=>p.Relief))continue;
                string why="нет доступного резервиста";
                foreach(var p in backup)
                {
                    if(p.JuniorRights && temporary)continue; // protected at the gate, only if still needed
                    why=Recall(p,automatic:true);
                    if(Players.Contains(p) && ++active>=2)break;
                }
                if(active<2 && !temporary && Date.Day%7==1)
                    Trace62(t,"Генменеджер · нет штатной пары · "+why+" Повтор "+DateOf(Day+1)+".");
            }
        }

        internal Player YouthKeeper9(int t)
        {
            if(Lower7(t) || Nhl82.Is(t))return null;
            return Youth41.Where(x=>x.Team==t && Keeper42(x) && Movement9(t,x,true)==null)
                .OrderByDescending(x=>MarketRating36(t,x)+YouthTrust9(x)).ThenBy(x=>x.Id,StringComparer.Ordinal)
                .FirstOrDefault();
        }

        void Advice18(int day,string gap)
        {
            if(gap!="" && !gap.Contains(Net88)){
                Receive("Заявка","Состав на "+DateOf(day),gap+". Проверьте раздел «ВХЛ и резерв» до "+DateOf(day-1)+".",Day);
                return;
            }
            var p=Backups18(Club,Day).FirstOrDefault(x=>(!x.JuniorRights || RegistrationWindow42(Club,Date)) &&
                Issue41(Club,x,x,x.JuniorRights?x.Wage:0,x.Years)==null);
            string action=null;
            var junior=YouthKeeper9(Club);
            if(junior!=null)action="«Рынок молодёжи» · "+junior.Name+
                " · доступен вызов из МХЛ без перевода в резерв. Ставка основы 1 млн ₽ в год. Возврат возможен со следующего дня.";
            else if(p!=null)action="«ВХЛ и резерв» · вызовите "+p.Name+" сегодня. "+
                (p.JuniorRights?"Договор "+p.Wage+" млн ₽ × "+p.Years+".":"Сохраняется оклад "+p.Wage+" млн ₽.");
            else if(RegistrationWindow42(Club,Date)){
                var child=Junior18(Club);
                if(child!=null && Issue41(Club,child,null,3,2)==null)
                    action="«МХЛ» · переведите в резерв "+child.Name+", затем «ВХЛ и резерв» · вызов. Договор 3 млн ₽ × 2.";
            }
            int last=(new DateTime(FinanceYear41+1,Lower7(Club)?2:1,Lower7(Club)?1:25)-Fixture.Start).Days;
            if(action==null && Math.Min(last,day-1)>=Day+2)
            {
                foreach(var f in Players.Where(x=>x.Team<0 && Keeper42(x) && Ready88(x) && !x.InSystem && CanRegister(Club,x))
                    .OrderBy(x=>x.Wage).ThenBy(x=>x.Id,StringComparer.Ordinal)){
                    int wage=Quote(f,Club,false,1,0,0).Ask;
                    if(wage>250 || wage<MinimumOffer41(f,Club,1,0) || BidIssue41(f,Club,wage,1,0)!=null)continue;
                    action="Свободный агент "+f.Name+" · "+wage+" млн ₽ × 1. Предложите до "+DateOf(Math.Min(last,day-1)-2)+
                        ". Решение через два дня, согласие не гарантировано.";break;
                }
            }
            if(action==null && Day<day && WindowG41(Date)){
                var option=Players.Where(x=>Keeper42(x) && Open18(x) && Cross73(x.Team,Club))
                    .Select(x=>Draft73(x,Club)).OrderBy(x=>x.Wage+x.Fee).ThenBy(x=>x.Take.Id,StringComparer.Ordinal)
                    .FirstOrDefault(d=>Check73(d).Accepted);
                if(option!=null)action="«Рынок» · "+option.Take.Name+" · компенсация "+option.Fee+
                    " млн ₽, оклад "+option.Wage+" млн ₽ × "+option.Years+". Подайте сегодня, до перехода дня. Возможна конкуренция.";
            }
            Receive("Заявка","Состав на "+DateOf(day),(gap==""?"Два вратаря без доступной замены":gap)+". "+
                (action??(Day>last?"Окно закрыто. ":"Агент может не успеть. ")+"Нет подтверждённого вызова. Возможен недопуск.")+
                " Последний полный день до игры · "+DateOf(day-1)+".",Day);
        }
    }
}
