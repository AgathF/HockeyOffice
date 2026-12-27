using System;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Career
    {
        public bool World73;
        public bool ShouldSerializeWorld73()=>World73;
        public int Opened73=-1;
        public bool ShouldSerializeOpened73()=>Opened73>=0;

        // Only a new world can assign ownership for the undifferentiated
        // junior-rights records in VhlReserve. Never reinterpret a saved player's rights.
        void StartWorld73(int selected)
        {
            World73=true;
            Starting65=HasSkills341 && Snapshots11.FinanceStart;
            Enable7(true);
            var field=FieldFor7();
            field.ManagedLinks=true;
            field.Manager=selected;
            foreach(var a in Affiliate.All.Where(x=>x.Parent>=0))
                field.Links.Add(new Link7{Parent=a.Parent,Affiliate=a.Id,Limit=a.Limit,Through=SeasonYear+1,Dependent=a.Limit==40});
            Enable7(false);
            foreach(int t in Vhl7())
            {
                int id=Registry7.VId(t);
                var a=Affiliate.All.Single(x=>x.Id==id);
                var roster=VhlPlayers41().Where(p=>p.AffiliateId==id && p.JuniorRights).ToArray();
                var sent=roster.Where(p=>p.Position=="Нападающий").OrderBy(p=>p.BirthYear).Reverse()
                    .Take(a.Parent<0?0:Math.Min(a.Limit==40?3:1,Math.Max(0,roster.Count(p=>p.Position=="Нападающий")-12))).ToArray();
                foreach(var p in roster)
                {
                    bool loan=sent.Contains(p);
                    p.Team=loan?a.Parent:t;
                    if(!loan)
                    {
                        Farm.Remove(p);
                        if(!Independent41.Contains(p))Independent41.Add(p);
                    }
                    p.JuniorRights=false;p.Signed=true;p.Years=1+Health.Risk(p.Id+"term")%3;
                    if(HasSkills341 && p.Detailed341) OpeningSkills341.VhlTerms(p);
                    else
                    {
                        p.Wage=p.StartingMarketWage=loan?3:Math.Max(1,Math.Min(12,2+(Estimate9(-1,p)-66)/2));
                        p.Role=Hockey.Roles[Estimate9(-1,p)>=76?2:Estimate9(-1,p)>=70?1:0];
                    }
                    p.ContractStartSeason=SeasonYear;
                    StartContract41(p);p.TwoWay=loan;
                    p.Source+=" Принадлежность и оклад на старте RC2 рассчитаны.";
                }
            }
            if(HasSkills341)ApplyOpening8();
            StartFarmRoles427();
            foreach(int t in Vhl7())
            {
                OpenOffice7(t);
                Accounts[t].LastDay=Day;
                AddClass(t,true);
                // Replace a genuine opening data gap only with named academy graduates.
                foreach(string pos in FarmRoles)
                {
                    int missing=RoleSlots(pos)-Players.Count(p=>p.Team==t && p.Position==pos);
                    foreach(var p in Farm.Where(p=>p.Team==t && p.JuniorRights && p.Position==pos).Take(missing).ToArray())
                    {
                        Farm.Remove(p);p.AffiliateId=0;p.Signed=true;p.JuniorRights=false;
                        p.ContractStartSeason=SeasonYear;p.Role=Hockey.Roles[0];StartContract41(p);
                        Players.Add(p);AssignJersey(p,t);
                    }
                }
            }
            OpenNhl82(selected);
            OpeningStaff18();
            OpenPool18();
            Club=selected;Style=ClubStyle(selected);StarterScoutGranted=false;Scouts.Clear();GrantStarterScout();
            Inbox.Clear();
            InitBusiness();
            // All opening rights, graduates and offices must exist before installing the ledgers.
            StartFinance65();
            if(Starting65)throw new System.IO.InvalidDataException("Не удалось открыть все клубные бюджеты. Проверьте комплект RC13.");
            TakeOffice232(selected);
            if(HasNhl82)OpeningRelief13();
            Notice73();
        }

        internal int Cap73(int t,int year=0)
        {
            if(Nhl82.Is(t))
            {
                int y=year==0?CapYear82:year;
                long upper=NhlRules82.Upper(y);
                return (int)((year==0 && Date<NhlRules82.Filing(y)?upper*11/10:upper)/100000);
            }
            if(!Lower7(t))return KhlRules41.Ceiling(year==0?FinanceYear41:year);
            // Club approval ceiling, not a league-wide salary floor or cap.
            return LowerLimit14(t);
        }
        internal string BudgetLabel73(int t)=>Nhl82.Is(t)?"Потолок НХЛ":Lower7(t)?"Лимит клуба":"Потолок КХЛ";
        internal string PayInfo73(int t)
        {
            var a=Accounts[t];
            if(Nhl82.Is(t))return "С начала учёта · начислено "+ClubMoney86.Cash(t,a.Accrued73)+
                " · выплачено "+ClubMoney86.Cash(t,a.Paid73)+" · к сроку "+ClubMoney86.Cash(t,a.Accrued)+
                " · просрочено "+ClubMoney86.Cash(t,a.Unpaid73);
            return "С начала учёта, млн ₽    •    начислено "+Amount41(a.Accrued73)+"    •    выплачено "+Amount41(a.Paid73)+
                "    •    к сроку "+Amount41(a.Accrued)+"    •    просрочено "+Amount41(a.Unpaid73);
        }
        internal void PayDue73(int t,bool current)
        {
            if(Active65){PayWages65(t,current);return;}
            var a=Accounts[t];
            long due=current?a.Accrued:0;
            long total=due+a.Unpaid73;
            if(total==0)return;
            long paid=DuePayment232(t,due,Money(t));
            if(paid>0 || due>0)
                Post(t,new ClubEntry{Day=Day,Salary=paid,Due73=due,Insurance=due*14/100,
                    Description=current?"Зарплата по ведомости и страхование":"Погашение задолженности игрокам"});
            a.Accrued-=due;a.Paid73+=paid;a.Unpaid73=total-paid;
            if(Leagues!=null)File7(t).WageArrears=a.Unpaid73;
            if(current && a.Unpaid73>0 && Managed(t))MailTo(t,"Бухгалтерия","Задержка зарплаты",PayInfo73(t)+
                ". Пополните бюджет. Погашение из доступных средств идёт ежедневно.",Day);
        }
        internal string Rescue73(int t) => Support232(Legacy232(t),true).Text;

        internal void Notice73()
        {
            if(!World73 || Opened73==SeasonYear)return;
            Opened73=SeasonYear;
            ForManagers(()=>{if(!Nhl82.Is(Club))Receive("Совет лиги","Приём заявок на сезон "+SeasonName(SeasonYear+1),
                "Карьера → Лицензирование. "+(Dynamic7?"":"Для участия включите динамический состав до 1 марта. ")+
                "Заявки принимаются по 1 марта, исправления до 15 марта, решение 15 апреля. Нужны независимость, подтверждённое финансирование, арена, школа и состав. "+
                "Расширение возможно без исключения, до 24 участников КХЛ. "+(Lower7(Club)?Status73(Club):""),Day);});
        }

        internal Link7 LinkFor73(int team)=>FieldFor7()?.Links.FirstOrDefault(x=>x.Affiliate==Registry7.VId(team));
        internal string Status73(int t)
        {
            if(Nhl82.Is(t))return "НХЛ · "+Nhl82.Division(t);
            if(Suspended16(t))return "Спортивная деятельность приостановлена";
            if(!Lower7(t))return "КХЛ · "+string.Join(", ",Farms7().Where(x=>x.Parent==t).Select(x=>x.Name).DefaultIfEmpty("без партнёра"));
            var link=LinkFor73(t);
            return link==null?"Самостоятельный клуб":(link.Dependent?"Фарм-клуб":"Партнёр")+" · "+Hockey.Clubs[link.Parent]+
                "   /   до июля "+(link.Through+1)+"   /   до "+link.Limit+" командированных";
        }
        internal int[] Partners73(int t)=>Khl7().Where(k=>!Farms7().Any(x=>x.Parent==k && x.Id!=Registry7.VId(t)))
            .OrderBy(k=>LeagueData.Distance(t,k)).ToArray();
        internal string Agreement73(int parent,int limit,int years,bool end,bool preview=false)
        {
            if(!World73 || !Lower7(Club))return "Условия меняет менеджер клуба ВХЛ.";
            if(Review7Now?.Stage==4)return "Следующий состав уже утверждён. Новые условия доступны 1 августа.";
            var s=FieldFor7();var old=LinkFor73(Club);int id=Registry7.VId(Club);
            var loans=Farm.Where(p=>p.AffiliateId==id && !p.JuniorRights).ToArray();
            if(end)
            {
                if(old==null)return "Клуб уже самостоятелен.";
                var own=Players.Where(p=>p.Team==Club && !p.Retired && !p.Relief).ToArray();
                if(AnnualSupport(Club)+AdvanceDeduction7(Club)<200*Million || Accounts[Club].Unpaid73>0 || Money(Club)<0 ||
                   own.Count(Keeper42)<2 || own.Count(p=>p.Position=="Защитник")<4 || own.Count(p=>!Keeper42(p))<16)
                    return "Для самостоятельной заявки нужны гарантии 200 млн ₽, отсутствие дефицита и просрочек, два своих вратаря и 16 полевых, включая четырёх защитников.";
                if(preview)return null;
                EndFunding14(Club,old.Parent);
                foreach(var p in loans){LeaveAffiliate24(p);p.AffiliateId=-1;p.AssignedDay=Day;}
                s.Links.Remove(old);File7(Club).Independent=true;
                Log(Hockey.Clubs[Club]+" прекращает соглашение с клубом «"+Hockey.Clubs[old.Parent]+"». Права сохранены у владельцев.");
                return "Самостоятельность подтверждена. Командированные возвращены. Можно подать заявку в КХЛ.";
            }
            if(old!=null && old.Parent!=parent)return "Сначала завершите действующее соглашение.";
            if(old==null && !Partners73(Club).Contains(parent))return "У этого клуба уже есть соглашение.";
            if(old!=null && old.Through+years>SeasonYear+3)return "Нельзя продлить соглашение более чем на три будущих сезона.";
            if(years<1 || years>3 || limit<loans.Length || limit<1 || limit>(old?.Dependent==true?40:10))
                return "Проверьте срок (1–3 сезона), число занятых мест и лимит 10 для партнёров или 40 для фарма.";
            int min=Math.Min(8,3+years+Health.Risk(parent+"/"+id)%3);
            if(limit<min && !Managed(parent))return "Встречное условие клуба «"+Hockey.Clubs[parent]+"» — не менее "+min+" мест.";
            if(preview)return null;
            var link=old??new Link7{Parent=parent,Affiliate=id};
            link.Limit=limit;link.Through=Math.Max(SeasonYear,link.Through)+years;
            if(old==null)s.Links.Add(link);
            var f=File7(Club);f.Independent=false;f.Wants=f.Support21=false;
            Log(Hockey.Clubs[Club]+" · "+Status73(Club));
            return "Соглашение зарегистрировано. "+Status73(Club);
        }
    }
}
