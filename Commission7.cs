using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Career
    {
        internal void Commission7()
        {
            if(!Dynamic7 || Day<=Leagues.LastCheck)return;
            Leagues.LastCheck=Day;
            int y=SeasonYear+1;
            var dates=new[]{new DateTime(y,1,15),new DateTime(y,3,1),Deadline7,new DateTime(y,4,15)};
            if(Date<dates[0])return;
            // Do not turn a late opt-in into four backdated, irreversible hearings.
            if(Date>dates[1] && Review7Now==null)return;
            var review=Review7Now;
            if(review==null)
            {
                review=new Review7{Year=SeasonYear};
                Leagues.Reviews.Add(review);
            }
            while(review.Stage<dates.Length && Date>=dates[review.Stage])
            {
                review.Stage++;
                var ranks=Standings().Select((x,i)=>new{t=x.Club,rank=i+1})
                    .Concat(VhlTable(SeasonYear).Select((x,i)=>new{t=Registry7.VSlot(x.Id),rank=i+1}))
                    .ToDictionary(x=>x.t,x=>x.rank);
                review.Cases=Khl7().Concat(Vhl7()).Select(t=>Assess7(t,ranks[t])).ToList();

                string phase=new[]{"Предварительная оценка","Срок исправления","Повторная проверка","Решение комиссии"}[review.Stage-1];

                if(review.Stage<=2)
                {
                    var risks=review.Cases.Where(v=>!v.Candidate && (v.Hard || v.Review72)).ToArray();
                    var fresh=risks.Where(v=>!review.Warned.Contains(v.Team)).ToArray();
                    if(fresh.Any())Log("Лицензирование · до 15 марта ждут план оздоровления от клубов: "+
                        string.Join(", ",fresh.Select(v=>Hockey.Clubs[v.Team]))+".");
                    review.Warned=review.Warned.Concat(risks.Select(v=>v.Team)).Distinct().ToArray();
                    if(review.Stage==2)
                        foreach(var crisis in risks.Where(v=>!Managed(v.Team)))AutoRelief7(crisis);
                }
                if(review.Stage==4)Decide7(review);
                string deadline=review.Stage<=2?"До "+Deadline7.ToString("dd.MM.yyyy")+" подтвердите ресурсы и исправьте замечания.":
                    review.Stage==3?"Совет рассмотрит итоговые документы 15 апреля.":review.Summary;
                ForManagers(()=>{
                    // The Russian commission has no case for an NHL manager in a mixed world.
                    if(Nhl82.Is(Club))return;
                    var mine=review.Cases.Single(x=>x.Team==Club);
                    if(review.Stage==1 && mine.Candidate)Receive("Комиссия КХЛ","Заявки до 1 марта","Подайте заявку в разделе лицензирования. "+mine.Reason,Day);
                    Receive("Финансовая комиссия",phase+" · "+SeasonName(y),mine.Decision+". "+mine.Reason+
                    ".\r\nПокрытие "+Amount41(mine.Funds)+" / "+Amount41(mine.Plan)+" млн ₽. "+deadline+
                    "\r\nФинансовый директор · "+mine.Advice+"\r\nКарьера → Лицензирование.",Day);
                });
            }
        }

        void AutoRelief7(Verdict7 v)
        {
            // No cash injection. Existing contracts, debt and cap charges survive.
            int t=v.Team;
            var f=File7(t); var actor=Computer232(t);
            Relief232(actor,f,"economy",true);
            var best=Offers6(t).Where(x=>x.Covers(SeasonYear+1)).OrderByDescending(x=>x.Annual).FirstOrDefault();
            if(best!=null)Sponsor232(actor,best,true);
            if((v.Seats<v.MinSeats || v.Condition<55 || !f.Venue) && Money(t)>90*Million && !f.Rented)
            {
                Relief232(actor,f,"rent",true);
            }
        }

        Field7 BuildField7(int[] outgoing,int[] incoming,out string issue,bool freeze=false,Func<int,int,bool> blocked=null)
        {
            var old=FieldFor7();
            var k=Khl7().Except(outgoing).Concat(incoming).OrderBy(t=>t).ToArray();
            var v=Vhl7().Except(incoming).Concat(outgoing).ToArray();
            var s=new Field7{Year=SeasonYear+1,K=k,V=v};
            s.Alternative=freeze?(old?.Alternative??new int[0]):k.Concat(v).Where(t=>
            {
                var f=File7(t);
                return f.Rented || (f.OfferedSeats>0 && k.Contains(t));
            }).ToArray();
            s.Separate=Offices7.Where(t=>t==21 && !Shared63(t)).ToArray();
            var closed=Offices7.Where(t=>!Nhl82.Is(t) && Building(t).Site63.Closed>0 && Available63(t,August(s.Year))<=0)
                .ToDictionary(t=>t,t=>Building(t).Completion-August(s.Year));
            if(World73)
            {
                s.ManagedLinks=true;
                foreach(var link in old.Links.Where(x=>k.Contains(x.Parent) && v.Contains(Registry7.VSlot(x.Affiliate)) &&
                    (x.Through>=s.Year || x.Dependent)))
                    s.Links.Add(new Link7{Parent=link.Parent,Affiliate=link.Affiliate,Limit=link.Limit,
                        Through=Math.Max(link.Through,s.Year),Dependent=link.Dependent});
            }
            if(!closed.Any() && blocked==null && !outgoing.Any() && !incoming.Any() && old?.Custom!=true && !s.Alternative.Any())
            {
                s.K=Registry7.Opening;s.V=Registry7.Lower;s.West=Fixture.West.ToArray();issue=null;
                return s;
            }
            s.Custom=true;
            if(!World73)foreach(var a in Farms7().Where(a=>a.Parent>=0 && k.Contains(a.Parent) && v.Contains(Registry7.VSlot(a.Id))))
                s.Links.Add(new Link7{Parent=a.Parent,Affiliate=a.Id,Limit=a.Limit});
            // Only independent partners with their own roster can provide a new
            // loan destination. A previously controlled pro club is never a farm.
            foreach(int up in incoming.Where(t=>!s.Links.Any(x=>x.Parent==t)))
            {
                int partner=v.Where(t=>!Offices7.Contains(t) && !s.Links.Any(x=>x.Affiliate==Registry7.VId(t)) &&
                    !File7(t).Wants && File7(t).Independent).OrderBy(t=>LeagueData.Distance(t,up)).DefaultIfEmpty(-1).First();
                if(partner>=0)s.Links.Add(new Link7{Parent=up,Affiliate=Registry7.VId(partner),Limit=10});
            }
            return Calendar7.Build(s,out issue,(venue,d)=>(blocked!=null && blocked(venue,d)) ||
                (closed.ContainsKey(venue) && d<closed[venue]))?s:null;
        }

        internal void Decide7(Review7 r,Func<int,int,bool> blocked=null)
        {
            var exits=r.Cases.Where(v=>!v.Candidate && (v.Hard || v.Review72) && v.CanV && r.Warned.Contains(v.Team)).OrderBy(v=>v.Score).ToArray();
            var eligible=r.Cases.Where(v=>v.Candidate && v.Ready && v.Offered).OrderByDescending(v=>v.Score).ToArray();
            int slots=Math.Max(0,Khl7().Length-Calendar7.MinK);
            int[] down=exits.Take(slots+eligible.Length).Select(v=>v.Team).ToArray();
            bool canExpand=Khl7().Length<Calendar7.MaxK && eligible.Length>0;
            int limit=down.Length+(canExpand && down.Length==0?1:0);
            int[] up=eligible.Take(limit).Select(v=>v.Team).ToArray();
            string issue;
            r.Plan=BuildField7(down,up,out issue,false,blocked);
            if(r.Plan==null){down=new int[0];up=new int[0];}
            foreach(var v in r.Cases)
            {
                int t=v.Team;
                if(down.Contains(t))
                {
                    v.Decision="Отказ КХЛ · допуск в ВХЛ";
                    if(Active65 && Managed(t))MailTo(t,"Бухгалтерия","Подготовка к переходу в ВХЛ",LowerWarning14(t,r.Year+1),Day);
                }
                else if(up.Contains(t))v.Decision="Принят в КХЛ";
                else if(v.Candidate && v.Offered && v.Ready)v.Decision="Резерв · нет места";
                else if(!v.Candidate && (v.Hard || v.Review72))
                {
                    v.Decision="Оздоровление под контролем";
                    v.Reason+=!r.Warned.Contains(t)?" · новое замечание, нужен срок исправления":v.CanV?" · нет допустимого формата перехода":" · нет допуска ВХЛ";
                }
                else if(!v.Candidate && r.Warned.Contains(t))v.Decision="Оздоровление пройдено";
            }
            string news="Состав лиг сохранён.";
            if(issue!=null)news+=" "+issue;
            if(down.Any() || up.Any())
            {
                news=string.Join("   ",down.Select(t=>Hockey.Clubs[t]+" · КХЛ → ВХЛ").
                    Concat(up.Select(t=>Hockey.Clubs[t]+" · ВХЛ → КХЛ")))+".";
                if(down.Length>up.Length)news+=" Подходящей замены нет.";
                news+=" КХЛ — "+r.Plan.K.Length+", ВХЛ — "+r.Plan.V.Length+".";
            }
            r.Summary=news;
            if(r.Plan!=null)r.Plan.News=news;
            Log("Совет лиги · "+SeasonName(r.Year+1)+" · "+news);
        }

        // Called before incrementing SeasonYear. The previous calendar and all
        // rosters stay live until two complete fixture lists have been accepted.
        Field7 Approved7()
        {
            if(Leagues==null || (Room!=null && !World73))return null;
            var r=Review7Now;
            var next=Dynamic7?r?.Plan:null;
            string issue=null;
            if(next!=null)
            {
                if(!Calendar7.Validate(next,out issue))next=null;
                else if(next.K.Except(Khl7()).Any(t=>Offices7.Contains(t)?!IndependentReady73(t):!CanOpen7(t)))
                {issue="Кандидат утратил собственный состав или самостоятельность.";next=null;}
            }
            if(next==null)
            {
                string fallback;
                next=BuildField7(new int[0],new int[0],out fallback,true);
                if(next==null)throw new InvalidOperationException("Не восстановлен календарь: "+fallback);
                next.News=issue!=null?"Состав сохранён. "+issue:Dynamic7?(r?.Summary??"Состав сохранён. Проверка не завершена."):"Состав заморожен.";
                if(issue!=null)Log(next.News);
            }
            if(r!=null){r.Plan=null;r.Summary=next.News;}
            return next;
        }

        bool IndependentReady73(int t)
        {
            var own=Players.Where(p=>p.Team==t && !p.Retired && !p.Relief).ToArray();
            return !Farms7().Any(a=>a.Id==Registry7.VId(t) && a.Parent>=0) && own.Count(Keeper42)>=2 &&
                own.Count(p=>!Keeper42(p))>=16 && own.Count(p=>p.Position=="Защитник")>=4 && Accounts[t].Unpaid73==0;
        }

        bool CanOpen7(int t)
        {
            int id=Registry7.VId(t);
            var team=Independent41.Where(p=>p.AffiliateId==id && !p.Retired).ToArray();
            return Farms7().Any(a=>a.Id==id && a.Parent<0) && team.Count(p=>p.Position=="Вратарь")>=2 &&
                team.Count(p=>p.Position!="Вратарь")>=16 && team.Count(p=>p.Position=="Защитник")>=4 &&
                team.All(p=>Players.Concat(Farm).All(x=>x.Id!=p.Id));
        }

        internal void ApplyField7(Field7 next)
        {
            if(next==null)return;
            var old=Khl7(SeasonYear-1);
            var prior=Farms7(SeasonYear-1);
            var incoming=next.K.Except(old).ToArray();
            var outgoing=old.Except(next.K).ToArray();
            next.Manager=Club;
            Leagues.Seasons.Add(next);
            Notice73();
            cachedCalendarYear=0;cachedCalendar=null;tableCount41=-1;
            foreach(var link in prior.Where(x=>x.Parent>=0 && !Farms7().Any(a=>a.Id==x.Id && a.Parent==x.Parent)))
            {
                // Parent keeps every contract and youth right. Rights do not
                // transfer to the former partner when its agreement expires.
                foreach(var p in Farm.Where(p=>p.AffiliateId==link.Id && p.Team==link.Parent && !p.JuniorRights).ToArray())
                {
                    LeaveAffiliate24(p);p.AffiliateId=-1;
                    p.AssignedDay=Day;
                }
                Log("Соглашение завершено · "+Hockey.Clubs[link.Parent]+" и "+link.Name+". Командированные вернулись в резерв. Молодёжные права сохранены.");
            }
            foreach(int t in incoming.Where(t=>!Offices7.Contains(t)))OpenOffice7(t);
            foreach(int t in next.Alternative.Where(t=>Offices7.Contains(t)))
            {
                var a=Leagues.Files.Find(x=>x.Year==SeasonYear-1 && x.Team==t);
                if(a==null || !a.Rented)
                    Post(t,new ClubEntry{Day=Day,Rent=45*Million,Description="Договор резервной арены на сезон"});
            }
            foreach(var link in next.Links.Where(l=>!prior.Any(a=>a.Id==l.Affiliate && a.Parent==l.Parent)))
                Log("Новый партнёр · "+Hockey.Clubs[link.Parent]+" и "+Affiliate.NameOf(link.Affiliate)+".");
            foreach(int t in outgoing)
            {
                foreach(var p in Players.Where(p=>p.Team==t && !p.Retired && p.Overall>=81))
                {
                    p.LeagueRequest7=t+1;p.Morale=Math.Max(0,p.Morale-4);
                }
                if(Active65 && Managed(t))MailTo(t,"Бухгалтерия","Лимит после перехода в ВХЛ",LowerWarning14(t,SeasonYear),Day);
                if(Managed(t))
                    MailTo(t,"Агенты","Запросы на переход в КХЛ",string.Join(", ",Players.Where(p=>p.Team==t && p.LeagueRequest7==t+1)
                        .Select(p=>p.Name).DefaultIfEmpty("Пока запросов нет"))+". Действующие контракты сохранены. Рассмотрите предложения на рынке.",Day);
            }
            foreach(var p in Players.Where(p=>incoming.Contains(p.Team)))p.LeagueRequest7=0;
            if(incoming.Any()||outgoing.Any())
            {
                PreviousRanks=(PreviousRanks??new int[0]).Intersect(next.K).Concat(incoming).Distinct().ToArray();
                Log("Новый сезон · "+next.News);
                ForManagers(()=>Receive("Совет лиги","Состав утверждён · "+SeasonName(SeasonYear),next.News+
                    "\r\nВаш клуб · "+LeagueName7(Club)+". Управление и все обязательства сохраняются.",Day));
            }
            if(Room==null && outgoing.Contains(Club))OfferJobs7();
        }

        void OpenOffice7(int t)
        {
            int n=Hockey.Clubs.Length;
            int before=Accounts.Length;
            Array.Resize(ref Accounts,n);Array.Resize(ref Staff,n);Array.Resize(ref Cash,n);
            Array.Resize(ref OtherPayroll,n);Array.Resize(ref PracticePlan,n);
            Array.Resize(ref WagePlans41,n);Array.Resize(ref SchoolSpent41,n);
            for(int i=before;i<n;i++)
            {
                PracticePlan[i]=-1;
                Accounts[i]=new ClubAccount{Ticket=Arena.All[i].Ticket,Condition=Arena.All[i].Condition,BaseFunding=Registry7.Budget(i)};
                Staff[i]=new ClubStaff{PowerPlay=72,PenaltyKill=72,Goalkeeping=72,Psychology=72};
            }
            Leagues.Promoted.Add(t);
            Office62(t);
            SiteData63(t);
            // Cash is a draw from the guaranteed annual commitment. The first
            // twelve monthly payments are reduced by the same amount.
            Accounts[t].Started=true;Accounts[t].Opened=Day;
            if(!Starting65)Post(t,new ClubEntry{Day=Day,Founder=120*Million,Description="Аванс из годового финансирования"});
            foreach(var p in Independent41.Where(p=>p.AffiliateId==Registry7.VId(t)).ToArray())
            {
                Independent41.Remove(p);
                p.Team=t;p.AffiliateId=0;p.ClubEntryDay=Day;p.LocationClub=t;
                if(p.JuniorRights || p.ContractEnd41<=SeasonYear)
                {
                    p.JuniorRights=false;p.Signed=true;p.ContractStartSeason=SeasonYear;
                    p.Years=Math.Max(1,p.Years);p.Wage=Math.Max(3,p.Wage);
                    p.Role=p.Role??Hockey.Roles[0];StartContract41(p);
                }
                Players.Add(p);AssignJersey(p,t);
            }
            for(int role=0;role<5;role++)
            {
                string name=role==0?Hockey.Coaches[t]:StaffCandidate.Roles[role]+" · "+Hockey.Clubs[t];
                var coach=new StaffCandidate(name,role,72,8,1){ReadyYear=SeasonYear,Native=t};
                Graduates.Add(coach);
                StaffDeals.Add(new StaffContract{Name=name,Club=t,Role=role,Until=Day+365,Previous=70});
            }
            RefreshShop6(t);
        }
    }

    public partial class Player
    {
        [XmlAttribute] public int LeagueRequest7;
        public bool ShouldSerializeLeagueRequest7() => LeagueRequest7!=0;
    }
}
