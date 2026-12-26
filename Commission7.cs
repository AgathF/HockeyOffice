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
            if(Leagues==null || (!Dynamic7 && !Active65) || Day<=Leagues.LastCheck)return;
            Leagues.LastCheck=Day;
            int y=SeasonYear+1;
            var dates=new[]{new DateTime(y,1,15),new DateTime(y,3,1),Deadline7,new DateTime(y,4,15)};
            if(Date<dates[0])return;
            var r=Review7Now;
            if(r?.Stage==4 || (Date>dates[1] && r==null))return;
            if(r==null){r=new Review7{Year=SeasonYear};Leagues.Reviews.Add(r);}
            int stage=dates.Count(d=>Date>=d);
            if(stage<=r.Stage)
            {
                if(Active65)
                {
                    // New risks between hearings. Managed teams get daily changes.
                    foreach(int t in Khl7().Where(t=>Managed(t) || Day%7==t%7))
                        Observe16(r,Evaluate7(t),true);
                }
                return;
            }
            r.Stage=stage;
            var ranks=Standings().Select((x,i)=>new{t=x.Club,rank=i+1})
                .Concat(VhlTable(SeasonYear).Select((x,i)=>new{t=Registry7.VSlot(x.Id),rank=i+1}))
                .ToDictionary(x=>x.t,x=>x.rank);
            if(stage<=2)foreach(int t in Vhl7())ApplyAI21(t);
            r.Cases=Khl7().Concat(Vhl7()).Concat(FieldFor7()?.Paused16??Array.Empty<int>())
                .Select(t=>Assess7(t,ranks.TryGetValue(t,out int rank)?rank:0)).ToList();
            if(stage<4)
            {
                foreach(var v in r.Cases.Where(v=>!v.Candidate))Observe16(r,v,false);
                foreach(var v in r.Cases.Where(v=>!Managed(v.Team) && (!v.Candidate || Suspended16(v.Team)) &&
                    (v.Hard || v.Review72 || v.Finance16?.Material==true || v.Finance16?.PlanOk==false || v.Arrears>0)))
                    if(stage==2 || Active65 && stage==3)AutoRelief7(v);
            }
            else Decide7(r);
            string phase=new[]{"Предварительная оценка","Контроль заявок и плана","Проверка документов и погашений","Решение комиссии"}[stage-1];
            ForManagers(()=>{
                if(Nhl82.Is(Club))return;
                var mine=r.Cases.Single(x=>x.Team==Club);
                string application=stage==1 && mine.Candidate && Dynamic7?"Подайте заявку до 1 марта. ":"";
                Receive("Финансовая комиссия",phase+" · "+SeasonName(y),application+CaseText16(mine)+
                    (stage==4?"\r\n"+r.Summary:"")+"\r\nКарьера → Лицензирование.",Day);
            });
        }

        void Observe16(Review7 r,Verdict7 v,bool between)
        {
            int t=v.Team;
            var f=File7(t);var x=v.Finance16;
            int flags=x==null?0:(x.Late>0?1:0)|(x.Missing>0?2:0)|(!x.PlanOk?4:0)|(x.Persistent?8:0);
            bool ground=x?.Sporting==true || v.Review72;
            if(ground && f.Ground16<0)f.Ground16=Day;
            if(x!=null)
            {
                if(x.Material && f.Notice16<0)f.Notice16=Day;
                if(x.Crisis && Case20(t)==null)Warning20(t,LicenceRisk20);
                if(!x.Material)f.Short16=-1;
                else if(f.Short16<0)f.Short16=Day;
            }
            if((v.Hard || v.Review72 || x?.Material==true) && !r.Warned.Contains(t))
                r.Warned=r.Warned.Concat(new[]{t}).ToArray();
            if(between && Managed(t) && ((flags & ~f.Flag16)!=0 || f.Ground16==Day || x?.Used>f.Control16))
                MailTo(t,"Финансовая комиссия","Изменились условия допуска",CaseText16(v),Day);
            f.Control16=x?.Used??0;f.Flag16=flags;
        }

        bool Refuse16(Review7 r,Verdict7 v)
        {
            if(v.Candidate || !r.Warned.Contains(v.Team) || (!v.Hard && !v.Review72))return false;
            if(v.Finance16==null)return true;
            if(Case20(v.Team)!=null || v.Finance16.Crisis)return false;
            var f=File7(v.Team);
            return (v.Finance16.Sporting || v.Review72) && f.Ground16>=0 && Day-f.Ground16>=14;
        }

        void AutoRelief7(Verdict7 v)
        {
            // No cash injection. Existing contracts, debt and cap charges survive.
            int t=v.Team;
            var f=File7(t); var actor=Computer232(t);
            if(Member16(t) && !Economy16(t))Economy16(actor,true);
            if(!f.Economy)Relief232(actor,f,"economy",true);
            if(Active65 && TrancheText16(t)!=null)Accelerate16(actor,true);
            if(v.Debt>0 && v.Finance16?.Material==true)Relief232(actor,f,"reschedule",true);
            if(Suspended16(t))return;
            var best=Offers6(t).Where(x=>x.Covers(SeasonYear+1)).OrderByDescending(x=>x.Annual).FirstOrDefault();
            if(best!=null)Sponsor232(actor,best,true);
            if((v.Seats<v.MinSeats || v.Condition<55 || !f.Venue) && Money(t)>90*Million && !f.Rented)
            {
                Relief232(actor,f,"rent",true);
            }
        }

        Field7 BuildField7(int[] outgoing,int[] incoming,out string issue,bool freeze=false,Func<int,int,bool> blocked=null,int[] paused=null,int[] returning=null)
        {
            var old=FieldFor7();
            var k=Khl7().Except(outgoing).Concat(incoming).OrderBy(t=>t).ToArray();
            var idle=paused??old?.Paused16??Array.Empty<int>();
            var v=Vhl7().Except(incoming).Concat(outgoing).Concat(returning??Array.Empty<int>()).Except(idle).ToArray();
            var s=new Field7{Year=SeasonYear+1,K=k,V=v,Paused16=idle};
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
            if(!idle.Any() && !closed.Any() && blocked==null && !outgoing.Any() && !incoming.Any() && old?.Custom!=true && !s.Alternative.Any())
            {
                s.K=Registry7.Opening;s.V=Registry7.Lower;s.West=Fixture.West.ToArray();
                return Calendar7.Validate(s,out issue)?s:null;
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
            if(r.Plan!=null || r.Summary!=null)return;
            if(!Dynamic7)
            {
                foreach(var c in r.Cases)
                    c.Decision=Case20(c.Team)?.Phase==Phase20.Demotion?"Усиленная санация в ВХЛ":
                        Case20(c.Team)?.Phase==Phase20.Finish?"Банкротство и год паузы":
                        Case20(c.Team)?.Phase==Phase20.Paused?"Возвращение в ВХЛ с новым владельцем":
                        Refuse16(r,c)?"Финансовый контроль · лицензия под угрозой":c.Candidate?"Без перехода":c.Decision;
                r.Summary="Приём в КХЛ выключен. Санкции за провал санации действуют.";
                Log("Совет лиги · "+r.Summary);
                return;
            }
            var exits=r.Cases.Where(c=>Khl7().Contains(c.Team) && (Refuse16(r,c) || Case20(c.Team)?.Phase==Phase20.Demotion)).OrderBy(v=>v.Score).ToArray();
            var eligible=r.Cases.Where(v=>v.Candidate && v.Ready && v.Offered && Case20(v.Team)==null && Vhl7().Contains(v.Team) &&
                !Farms7().Any(a=>a.Id==Registry7.VId(v.Team) && a.Parent>=0)).OrderByDescending(v=>v.Index72).ThenByDescending(v=>v.Score)
                .ThenBy(v=>Registry7.Keys[v.Team]).ToArray();
            int[] down=exits.Select(v=>v.Team).ToArray();
            var back=r.Cases.Where(c=>Suspended16(c.Team) && (Case20(c.Team)?.Phase==Phase20.Paused || c.Offered && c.CanV)).Select(c=>c.Team).ToArray();
            var paused=FieldFor7().Paused16.Except(back).Concat(exits.Where(v=>!v.CanV && Case20(v.Team)?.Phase!=Phase20.Demotion).Select(v=>v.Team)).ToArray();
            int limit=Khl7().Length-down.Length<Calendar7.MaxK?1:0;
            int[] up=eligible.Take(limit).Select(v=>v.Team).ToArray();
            r.Plan=BuildField7(down,up,out string issue,false,blocked,paused,back);
            // A candidate or arena must not veto an otherwise feasible refusal.
            while(r.Plan==null && up.Length>0)
            {
                up=up.Take(up.Length-1).ToArray();
                r.Plan=BuildField7(down,up,out issue,false,blocked,paused,back);
            }
            if(r.Plan==null)
            {
                r.Summary="Не утверждён формат перехода. "+issue+" Текущий состав остаётся до проверки календаря.";
                foreach(var v in exits)v.Decision="Пересмотр календаря · "+issue;
                Log("Совет лиги · "+r.Summary);
                return;
            }
            foreach(var v in r.Cases)
            {
                int t=v.Team;
                if(Case20(t)?.Phase==Phase20.Finish)v.Decision="Банкротство с 1 августа · год паузы";
                else if(down.Contains(t))
                {
                    v.Decision=paused.Contains(t)?"Отказ обеих лиг · приостановка с 1 августа":"Отказ КХЛ · допуск в ВХЛ";
                    if(Active65 && Managed(t))MailTo(t,"Бухгалтерия",v.Decision,paused.Contains(t)?
                        "Договоры и долги сохранятся. В разделе «Состав лиг» с 1 августа можно выбрать новый клуб или готовить возвращение в ВХЛ.":LowerWarning14(t,r.Year+1),Day);
                }
                else if(back.Contains(t))v.Decision="Восстановление в ВХЛ";
                else if(up.Contains(t))v.Decision="Принят в КХЛ";
                else if(v.Candidate && v.Offered && v.Ready)v.Decision="Резерв · нет места";
                else if(!v.Candidate && (v.Hard || v.Review72))
                {
                    v.Decision="Оздоровление под контролем";
                    v.Reason+=" · для нового замечания нужен срок исправления";
                }
                else if(!v.Candidate && r.Warned.Contains(t))v.Decision="Оздоровление пройдено";
            }
            if(blocked==null)r.Plan=Field20(r.Plan);
            r.Summary=r.Plan.News=FieldNews16(r.Plan);
            Log("Совет лиги · "+SeasonName(r.Year+1)+" · "+r.Summary);
        }

        string FieldNews16(Field7 field)
        {
            var changes=Khl7().Except(field.K).Select(t=>Hockey.Clubs[t]+(field.V.Contains(t)?" · КХЛ → ВХЛ":" · приостановка"))
                .Concat(field.K.Except(Khl7()).Select(t=>Hockey.Clubs[t]+" · ВХЛ → КХЛ"))
                .Concat(Vhl7().Intersect(field.Paused16).Select(t=>Hockey.Clubs[t]+" · банкротство, год паузы"))
                .Concat(FieldFor7().Paused16.Except(field.Paused16).Select(t=>Hockey.Clubs[t]+" · возвращение в ВХЛ")).ToArray();
            return (changes.Length==0?"Состав лиг сохранён.":string.Join(". ",changes)+".")+
                " КХЛ — "+field.K.Length+", ВХЛ — "+field.V.Length+", вне соревнований — "+field.Paused16.Length+".";
        }

        // Called before incrementing SeasonYear, with the old field still live.
        Field7 Approved7()
        {
            if(Leagues==null || (Room!=null && !World73))return null;
            var r=Review7Now;
            var next=Dynamic7?r?.Plan:null;
            string issue=null;
            if(next!=null)
            {
                if(!Calendar7.Validate(next,out issue))throw new InvalidOperationException("Ошибка календаря · "+issue);
                int[] up=next.K.Except(Khl7()).ToArray();
                var valid=up.OrderByDescending(t=>r.Cases.FirstOrDefault(c=>c.Team==t)?.Index72??-1)
                    .ThenBy(t=>Registry7.Keys[t]).Where(t=>(Offices7.Contains(t)?IndependentReady73(t):CanOpen7(t)) &&
                        Confirm21(r,t)).Take(1).ToArray();
                if(valid.Length!=up.Length)
                {
                    var rebuilt=BuildField7(Khl7().Except(next.K).ToArray(),valid,out issue,false,null,next.Paused16,
                        FieldFor7().Paused16.Except(next.Paused16).ToArray());
                    if(rebuilt==null)throw new InvalidOperationException("Изменение заявки · "+issue);
                    next=rebuilt;
                    next.News=FieldNews16(next)+" Заявка не прошла итоговую проверку состава, финансирования или лимита одного повышения.";
                    foreach(var c in r.Cases.Where(c=>up.Except(valid).Contains(c.Team)))c.Decision="Заявка на повышение отозвана";
                }
            }
            if(next==null)
            {
                next=BuildField7(Array.Empty<int>(),Array.Empty<int>(),out issue,true);
                if(next==null)throw new InvalidOperationException("Не восстановлен календарь · "+issue);
                next.News=Dynamic7?(r?.Summary??"Состав сохранён. Проверка не завершена."):"Состав заморожен.";
            }
            next=Field20(next);
            if(next.Year!=SeasonYear+1 || !Calendar7.Validate(next,out issue))
                throw new InvalidOperationException("Состав лиг не прошёл проверку · "+issue);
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
            if(next==null || FieldFor7()!=null)return;
            if(next.Year!=SeasonYear || !Calendar7.Validate(next,out _))throw new InvalidOperationException("Не утверждены календари сезона.");
            var completed=Leagues.Reviews.Find(r=>r.Year==SeasonYear-1);
            if(completed!=null){completed.Plan=null;completed.Summary=next.News;}
            var old=Khl7(SeasonYear-1);
            var prior=Farms7(SeasonYear-1);
            var incoming=next.K.Except(old).ToArray();
            var outgoing=old.Except(next.K).ToArray();
            next.Manager=Club;
            Leagues.Seasons.Add(next);
            foreach(int t in incoming)Register21(t,completed);
            ClosePausedAdsV2();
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
                foreach(var p in Players.Where(p=>p.Team==t && !p.Retired && Estimate9(t,p)>=81))
                {
                    p.LeagueRequest7=t+1;p.Morale=Math.Max(0,p.Morale-4);
                }
                if(next.Paused16.Contains(t))continue;
                if(Active65 && Managed(t))MailTo(t,"Бухгалтерия","Лимит после перехода в ВХЛ",LowerWarning14(t,SeasonYear),Day);
                if(Managed(t))
                    MailTo(t,"Агенты","Запросы на переход в КХЛ",string.Join(", ",Players.Where(p=>p.Team==t && p.LeagueRequest7==t+1)
                        .Select(p=>p.Name).DefaultIfEmpty("Пока запросов нет"))+". Действующие контракты сохранены. Рассмотрите предложения на рынке.",Day);
            }
            foreach(var p in Players.Where(p=>incoming.Contains(p.Team)))p.LeagueRequest7=0;
            if(incoming.Any() || outgoing.Any() || !next.Paused16.OrderBy(i=>i).SequenceEqual((FieldFor7(SeasonYear-1)?.Paused16??Array.Empty<int>()).OrderBy(i=>i)))
            {
                PreviousRanks=(PreviousRanks??new int[0]).Intersect(next.K).Concat(incoming).Distinct().ToArray();
                Log("Новый сезон · "+next.News);
                ForManagers(()=>Receive("Совет лиги","Состав утверждён · "+SeasonName(SeasonYear),next.News+
                    "\r\nВаш клуб · "+LeagueName7(Club)+". Сведения о санкциях доступны в разделе «Лицензирование».",Day));
            }
            foreach(int t in next.Paused16)
            {
                Accounts[t].PassCount=0;
                if(Case20(t)?.Phase==Phase20.Finish)continue;
                if(Managed(t))MailTo(t,"Совет лиги","Спортивная деятельность приостановлена",
                    "Нет матчей и выплат лиги. Счета, права и действующие договоры сохранены. Для возврата в ВХЛ подайте заявку до 1 марта. "+
                    "Карьера → Лицензирование → Состав лиг позволяет принять вакансию без потери этого сохранения.",Day);
            }
            if(Room==null && (outgoing.Contains(Club) || Suspended16(Club)))OfferJobs7();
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
