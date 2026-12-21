using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        static readonly string[] CapPositions82={"Вратарь","Защитник","Нападающий"};
        int MaxActive82(int y)=>Date>=NhlRules82.Deadline(y)?int.MaxValue:23;
        string Valid82(NhlTotals82 v,int year)
        {
            if(v.Active>MaxActive82(year))return "В заявке больше 23 игроков. Переведите лишних в резерв.";
            if(v.Goalies<2 || v.Defenders<6 || v.Forwards<12)
                return "Для матча нужны 2 вратаря, 6 защитников и 12 нападающих. Вызовите резервиста.";
            if(v.Used>v.Limit(year))return "Превышение на "+NhlRules82.Usd(v.Used-v.Limit(year))+
                ". Переведите запасного в резерв, проведите обмен или проверьте основания LTIR.";
            if(v.Floor<NhlRules82.Lower(year))return "До пола не хватает "+NhlRules82.Usd(NhlRules82.Lower(year)-v.Floor)+
                ". Вызовите резервиста или заключите договор.";
            return null;
        }
        internal string CheckRegistration82(int team)
        {
            int y=CapYear82;
            if(!Nhl82.Is(team) || Date<NhlRules82.Filing(y) || Book82(team)==null)return null;
            if(Date>new DateTime(y+1,4,10))
                return NhlNextCup82(team)?.Day==Day+1?PlayoffIssue82(team,out _):null;
            var issue=Valid82(Count82(team,y),y);
            if(issue==null)return null;
            // Do not trap a manager on the filing date waiting for tomorrow's decision.
            var pending=Main82(team).Where(p=>p.WaiverUntil==Day+1).ToArray();
            if(pending.Length>0 && !NhlToday82().Any(g=>g.Home==team || g.Away==team) &&
                Valid82(Count82(team,y,Main82(team).Except(pending),Subs82(team).Concat(pending)),y)==null)return null;
            return issue;
        }

        // Attachment 25-B. Retain the average of charges actually incurred on
        // simulated regular season days. Prepared saves may omit earlier dates.
        long OffRoster82(int t)
        {
            long total=0;
            foreach(var a in Other82(t,CapYear82))
                if(a.Retainer==t)total+=a.Kept;
                else if(a.Kind!=null)total+=a.Cap;
                else if(!a.Medical)total+=a.Charge(true);
            return total+Subs82(t).Sum(p=>Rate82(p,CapYear82).Charge(true));
        }

        internal string PlayoffIssue82(int t,out long cost)
        {
            var b=Book82(t);
            var unit=SelectSquad(t,SystemFor(t),ManagerGoalie(t));
            cost=(b.ChargeDays>0?b.ChargeTotal/b.ChargeDays:OffRoster82(t))+
                unit.All.Sum(p=>Rate82(p,CapYear82).Net);
            if(unit.Skaters.Count()!=18 || unit.Keepers.Length!=2)
            {
                // A forced injury shortage cannot be resolved by a transaction
                // after the deadline. Keep the actual lineup and cap test. The
                // exception is unavailable for an empty contract slot, a legal
                // recall, or an incomplete selection of healthy players.
                var signed=Main82(t).Where(p=>!p.Retired).ToArray();
                foreach(var role in CapPositions82)
                {
                    int need=RoleSlots(role),selected=unit.All.Count(p=>p.Position==role);
                    if(selected>=need)continue;
                    if(signed.Count(p=>p.Position==role)<need ||
                        signed.Count(p=>p.Position==role && p.ReturnDay<=Day)!=selected ||
                        Subs82(t).Any(p=>p.Position==role && p.ReturnDay<=Day && !p.Retired && !Reserved85(p.Id)))
                        return "Плей-офф НХЛ · вызовите резервистов до полной заявки из 18 полевых и 2 вратарей.";
                }
            }
            long deficit=cost-NhlRules82.Upper(CapYear82);
            return deficit>0?"Состав плей-офф НХЛ выше потолка на "+NhlRules82.Usd(deficit)+". Измените заявку.":null;
        }

        string FilePlayoff82(int t,bool advisor)
        {
            if(advisor)
            {
                foreach(string role in CapPositions82)
                {
                    int need=RoleSlots(role)-Main82(t).Count(p=>p.Position==role && p.ReturnDay<=Day);
                    foreach(var q in Subs82(t).Where(p=>p.ReturnDay<=Day && p.Position==role && !p.Retired && !Reserved85(p.Id))
                        .OrderByDescending(p=>p.Overall).Take(Math.Max(0,need)).ToArray())SetActive82(q,true);
                }
            }
            return PlayoffIssue82(t,out _);
        }

        bool CanExempt82(int team,Player p)
        {
            if(p.ReturnDay-Day<24 || p.Team!=team)return false;
            return NhlSchedule82(CapYear82).Count(f=>(f.Home==team || f.Away==team) && f.Day>=Day && f.Day<p.ReturnDay)>=10;
        }
        bool CanSend82(Player p)=>p.WaiverUntil==0 && !Reserved85(p.Id) && p.ReturnDay<=Day && !(Rate82(p,CapYear82).Clause??"").Contains("NMC");

        // A reserve assignment changes neither the employing organization nor
        // the contract. The player exists in one collection only, never VHL.
        void SetActive82(Player p,bool active)
        {
            if(active)
            {
                Reserve82.Remove(p);
                Players.Add(p);AssignJersey(p,p.Team);
                if(p.Opening==null || p.Opening.Year!=SeasonYear)CaptureOpening(p,"Вызов из резерва НХЛ");
            }
            else
            {
                if(Club==p.Team)ForgetCombination(p);
                Mentoring.RemoveAll(m=>m.Student==p.Id || m.Mentor==p.Id);
                Players.Remove(p);Reserve82.Add(p);
                if(Club==p.Team && NextStartingGoalie==p.Id)NextStartingGoalie=null;
            }
            string club=Hockey.Clubs[p.Team],reserve="Резерв · "+club;
            Route5(p,active?"Вызов из резерва":"Перевод в резерв",p.Team,p.Team,
                active?reserve:club,active?club:reserve,History5.N,History5.N,Managed(p.Team)?"Менеджер":"ИИ");
            p.AssignedDay=Day;
            var office=Book82(p.Team);
            office.Filed=0;
            Log(Hockey.Clubs[p.Team]+" · "+p.Name+(active?" вызван из резерва.":" переведён в резерв."));
        }

        internal string LocalCap82(string action,string playerId)
        {
            var a=Decision231.Local(this,Order.Local(this,"cap82",string.IsNullOrEmpty(playerId)?null:playerId).With(arg:action));
            return a.Ok?null:a.Text;
        }

        // The menu and the host use the same test. Moving an asset always goes
        // through cap82, which rechecks the contract and roster at execution.
        internal string ReserveIssue36(Player p,bool recall)
        {
            if(p!=null && Reserved85(p.Id))return "Согласовано освобождение. Сначала отмените международную заявку.";
            if(recall)
            {
                if(p==null || p.Team!=Club || !Reserve82.Contains(p) || p.ReturnDay>Day)
                    return "Этот игрок недоступен для вызова.";
                return Main82(Club).Count()>=MaxActive82(CapYear82)
                    ? "В заявке нет места. Сначала переведите запасного в резерв." : null;
            }
            if(p==null || p.Team!=Club || !Players.Contains(p))return "Игрок отсутствует в заявке.";
            if(p.WaiverUntil>0)return "Идёт процедура отказов. Дождитесь решения "+DateOf(p.WaiverUntil)+".";
            if(p.ListedUntil42>Day)return "Сначала снимите объявление с рынка.";
            if(!CanSend82(p))return "Перемещение невозможно из-за травмы или запрета NMC.";
            var window=NorthWindow87(p);
            if(window!=null)return window;
            return Main82(Club).Count(q=>q.Position==p.Position && q.WaiverUntil==0)<=RoleSlots(p.Position)
                ? "Сначала вызовите игрока этой позиции из резерва." : null;
        }

        internal string CapOrder82(string action,string playerId)
        {
            int t=Club,y=CapYear82;
            var b=Book82(t);
            if(!Nhl82.Is(t) || b==null || b.Year!=y)return "Выберите клуб НХЛ с доступной ведомостью.";
            if(action=="claim87" || action=="unclaim87")return SetClaim87(playerId,t,action=="claim87");
            if(Date>new DateTime(y+1,4,10) && (action=="auto" || action=="register"))
                return FilePlayoff82(t,action=="auto");
            var p=Main82(t).Concat(Subs82(t)).FirstOrDefault(q=>q.Id==playerId);
            if(p!=null && Reserved85(p.Id))return "Согласовано освобождение. Сначала отмените международную заявку.";
            switch(action)
            {
                case "register":
                    var issue=Valid82(Count82(t,y),y);
                    if(issue!=null)return issue;
                    b.Filed=y;
                    return null;
                case "auto":
                    return Balance82(t,true);
                case "ltir":
                    if(string.IsNullOrEmpty(playerId) || b.Exempt.Contains(playerId))return "Нет новой заявки на LTIR.";
                    bool full=Other82(t,y).Any(a=>a.Team==t && a.LongTerm && a.Id==playerId);
                    if(!full && (p==null || !Players.Contains(p) || !CanExempt82(t,p)))
                        return "Нужно подтверждённое длительное отсутствие на 24 дня и 10 игр или допуск на сезон.";
                    b.Exempt.Add(playerId);
                    b.Filed=0;
                    return null;
                case "send":
                case "recall":
                    bool recall=action=="recall";
                    var error=ReserveIssue36(p,recall);
                    if(error!=null)return error;
                    if(!recall && !Exempt87(p,out _)){Start87(p);return null;}
                    SetActive82(p,recall);
                    return null;
                default:return "Неизвестная операция с заявкой.";
            }
        }

        // Draft a complete, legal plan before mutating any roster. A failed
        // adviser action cannot partially reassign the manager's players.
        string Balance82(int t,bool submit)
        {
            int y=CapYear82;
            var office=Book82(t);
            var active=Main82(t).ToList();
            if(active.Any(p=>p.WaiverUntil>0))return "Сначала дождитесь расчёта отказов.";
            var reserve=Subs82(t).ToList();
            var before=Count82(t,y,active,reserve);
            var eligible=Other82(t,y).Where(a=>a.Team==t && a.LongTerm && !office.Exempt.Contains(a.Id)).ToList();
            var exemptions=new List<string>();
            long benefit=0;
            if(before.Used>before.Limit(y))
                foreach(var a in eligible){benefit+=a.Net;exemptions.Add(a.Id);}
            NhlTotals82 Plan()
            {
                var v=Count82(t,y,active,reserve);
                v.Relief+=benefit;
                return v;
            }
            void Move(Player p,bool promote)
            {
                (promote?reserve:active).Remove(p);
                (promote?active:reserve).Add(p);
            }
            foreach(string role in CapPositions82)
            {
                while(active.Count(p=>p.Position==role)<RoleSlots(role))
                {
                    var q=reserve.Where(p=>p.Position==role && p.ReturnDay<=Day).OrderBy(p=>Rate82(p,y).Net)
                        .ThenByDescending(p=>p.Overall).FirstOrDefault();
                    if(q==null)return "В резерве нет доступного игрока позиции «"+role+"». Проверьте рынок.";
                    Move(q,true);
                }
            }
            for(int step=0;step<40;step++)
            {
                var v=Plan();
                if(Valid82(v,y)==null)break;
                if(v.Active>MaxActive82(y) || v.Used>v.Limit(y))
                {
                    var candidates=active.Where(p=>CanSend82(p) && p.ListedUntil42<=Day && NorthWindow87(p)==null &&
                        (!Managed(t) || Exempt87(p,out _)) && active.Count(q=>q.Position==p.Position)>RoleSlots(p.Position));
                    var down=candidates.Select(p=>new{P=p,Save=Rate82(p,y).Net-Rate82(p,y).Charge(true)})
                        .Where(x=>v.Active>MaxActive82(y) || x.Save>0)
                        .OrderBy(x=>x.P.Overall).ThenByDescending(x=>x.Save).ThenBy(x=>x.P.Id,StringComparer.Ordinal).FirstOrDefault();
                    if(down==null)
                    {
                        if(Managed(t))return "Советник не выставляет игроков на отказы без вашего согласия. Выберите игрока в ведомости и проверьте условия перевода.";
                        break;
                    }
                    Move(down.P,false);
                }
                else
                {
                    if(active.Count>=MaxActive82(y))break;
                    var up=reserve.Where(p=>p.ReturnDay<=Day).OrderByDescending(p=>Rate82(p,y).Net-Rate82(p,y).Charge(true)).FirstOrDefault();
                    if(up==null)break;
                    Move(up,true);
                }
            }
            var issue=Valid82(Plan(),y);
            if(issue!=null)return issue;
            if(active.Except(Main82(t)).Any(p=>Reserved85(p.Id)))return "Сначала завершите согласованный международный переход.";
            bool pending=false;
            foreach(var p in Main82(t).Except(active).ToArray())
            {
                if(Exempt87(p,out _))SetActive82(p,false);
                else {Start87(p);pending=true;}
            }
            foreach(var p in Subs82(t).Intersect(active).ToArray())SetActive82(p,true);
            office.Exempt.AddRange(exemptions);
            if(submit)office.Filed=pending?0:y;
            return null;
        }

        // The floor is a reason to enter the existing two-day auction. No
        // instant signing, unilateral waiver or change to a guaranteed wage.
        void PrepareMarket82(int t,int y)
        {
            if((Managed(t) && !Assisted(t)) || AgentOffers.Any(o=>o.Club==t))return;
            var v=Count82(t,y);
            // Before the filing date a club may have more than 23 candidates.
            // Leave room for the lost charge when a surplus slot goes down.
            long shortfall=NhlRules82.Lower(y)-v.Floor+Math.Max(0,v.Active-23)*NhlRules82.Buried(y);
            var needs=CapPositions82.Where(role=>Main82(t).Concat(Subs82(t))
                .Count(p=>p.Position==role && p.ReturnDay<=Day)<RoleSlots(role)).ToArray();
            if(shortfall<=0 && needs.Length==0)return;
            if(v.Active>=23)shortfall+=NhlRules82.Buried(y);
            var available=Players.Where(p=>p.Team<0 && !p.InSystem && !p.Relief && !p.Retired && !p.JuniorRights &&
                p.ReturnDay<=Day && Domestic82(t,p) && FitsRoster62(t,p) && (needs.Length==0 || needs.Contains(p.Position)));
            foreach(var p in available.OrderByDescending(p=>MarketRating36(t,p)-Math.Max(0,p.AgeIn(y)-32))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).Take(12))
            {
                int role=CredibleRole42(p,t);
                int price=Quote(p,t,false,1,role,2).Accept;
                int target=(int)Math.Ceiling(shortfall/100000m);
                int wage=Math.Max(price,Math.Min(target,price+Math.Max(1,price/10)));
                if(wage>250 || v.Used+wage*100000L>v.Limit(y))continue;
                SubmitFreeAgentOffer(p,t,wage,1,role,automatic:true);
                if(AgentOffers.Any(o=>o.Club==t))break;
            }
        }

        internal void FinanceDay82()
        {
            int y=CapYear82;
            foreach(var b in NhlPayroll82)
            {
                int t=b.Team;
                if(b.Year!=y)
                {
                    b.Year=y;b.Filed=0;b.Exempt.Clear();
                    b.LastChargeDay=-1;b.ChargeDays=0;b.ChargeTotal=0;
                    foreach(var p in Main82(t).Concat(Subs82(t)))NextDeal82(p,y);
                }
                if(b.Exempt.Count>0)b.Exempt.RemoveAll(id=>!id.StartsWith("hold:",StringComparison.Ordinal) &&
                    !Main82(t).Any(p=>p.Id==id && p.ReturnDay>Day));
                if(Date==NhlRules82.Filing(y).AddDays(-10) && Managed(t))
                    MailTo(t,"Регистратор НХЛ","Заявка до 28 сентября",CapText82(t),Day);
                if(Date<NhlRules82.Filing(y).AddDays(-2) && Date.Day%4==2)PrepareMarket82(t,y);
                if(Date==NhlRules82.Filing(y).AddDays(-1) && (!Managed(t) || Assisted(t)) && Valid82(Count82(t,y),y)!=null)
                    Balance82(t,true);
                if(Date<NhlRules82.Filing(y))continue;
                if(Date>new DateTime(y+1,4,10))
                {
                    if(NhlNextCup82(t)?.Day==Day && (!Managed(t) || Assisted(t)))FilePlayoff82(t,true);
                    continue;
                }
                if(!Managed(t) || Assisted(t))
                {
                    if(b.Filed!=y || CheckRegistration82(t)!=null)Balance82(t,true);
                    // Healthy depth is opportunistic. Never demote an injured
                    // player or waive a cap rule to create a match lineup.
                    var active=Main82(t).ToList();
                    foreach(var role in CapPositions82)
                    {
                        if(active.Count>=MaxActive82(y) || active.Count(p=>p.Position==role && p.ReturnDay<=Day)>=RoleSlots(role))continue;
                        var bench=Subs82(t).ToList();
                        var sub=bench.Where(p=>p.Position==role && p.ReturnDay<=Day && !Reserved85(p.Id)).OrderByDescending(p=>p.Overall)
                            .FirstOrDefault(p=>Valid82(Count82(t,y,active.Concat(new[]{p}),bench.Where(q=>q!=p)),y)==null);
                        if(sub!=null){SetActive82(sub,true);active.Add(sub);b.Filed=y;}
                    }
                }
                else if(b.Filed!=y && CheckRegistration82(t)==null)b.Filed=y;
                if(Date>NhlRules82.Filing(y) && b.LastChargeDay<Day)
                {
                    b.LastChargeDay=Day;b.ChargeDays++;b.ChargeTotal+=OffRoster82(t);
                }
            }
        }

        internal string CanSwap82(Player a,Player b)
        {
            int y=CapYear82;
            if(a==null || b==null || a.Team==b.Team || !Nhl82.Is(a.Team) || !Nhl82.Is(b.Team) ||
                !Players.Contains(a) || !Players.Contains(b) || a.Retired || b.Retired)return "Выберите двух игроков разных клубов НХЛ.";
            if(Date>NhlRules82.Deadline(y))return "Окно обменов НХЛ закрыто до 1 июля.";
            if(Freeze87)return FreezeNote87;
            foreach(var p in new[]{a,b})
            {
                if(Reserved85(p.Id))return "Согласовано международное освобождение. Сначала отмените запрос.";
                if(p.WaiverUntil>0)return "Отказы НХЛ · дождитесь решения.";
                if(p.ClaimedYear87==y)return "Игрок получен с отказов. Обмен станет доступен 1 июля.";
                if(p.ReturnDay>Day || p.Relief || p.JuniorRights)return "Игрок недоступен для обмена.";
                var clause=Rate82(p,y).Clause??"";
                if(clause.Contains("NTC") || clause.Contains("NMC"))return "Для обмена требуется согласие игрока по NTC или NMC.";
                var incoming=p==a?b:a;
                var before=Count82(p.Team,y);
                var after=Count82(p.Team,y,Main82(p.Team).Where(q=>q!=p).Concat(new[]{incoming}));
                if(after.Goalies<2 || after.Defenders<6 || after.Forwards<12)return "Обмен оставит клуб без полного игрового состава.";
                if(after.Used>after.Limit(y) && after.Used>=before.Used || after.Floor<NhlRules82.Lower(y) && after.Floor<before.Floor)
                    return "Обмен нарушит пределы заявки НХЛ. Проверьте ведомость обоих клубов.";
                if(Date<NhlRules82.Filing(y) && after.Low>before.Low && after.Low>NhlRules82.Upper(y)*11/10+after.Relief)
                    return "Обмен превысит летний предел НХЛ даже при минимальной оценке.";
                for(int next=y+1;next<incoming.ContractEnd41+incoming.NextTerm41;next++)
                    if(Projection82(p.Team,next,incoming,p,0,0)>10*NhlRules82.Upper(next))
                        return "Недостаточно места под потолком на будущий сезон.";
            }
            return null;
        }
        internal void MoveContracts82(Player a,Player b)
        {
            foreach(var p in new[]{a,b})
            {
                foreach(var row in NhlPayBook82.Where(x=>x.Id==p.Id && x.Year>=CapYear82))row.Team=p.Team;
                var office=Book82(p.Team);
                if(office!=null)office.Filed=0;
            }
        }
    }
}
