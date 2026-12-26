using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // A ready check only prices a plan. The transition re-reads both the
        // mandate and the roster, including slots saved before the RC15 morning.
        internal string RegistrationForAdvance15(int t)
        {
            string issue=CheckRegistration82(t);
            if(issue==null || !Help88(t) || Date<=new DateTime(CapYear82+1,4,10))return issue;
            return PlanCup15(t,out _);
        }

        void PrepareAdvance15()
        {
            if(Date<=new DateTime(CapYear82+1,4,10))
            {
                // A saved evening may be the last opportunity to start waivers.
                if(Date>=NhlRules82.Filing(CapYear82) && !Freeze87 && Date<=NhlRules82.Deadline(CapYear82))
                    foreach(var b in NhlPayroll82)
                    {
                        if(Managed(b.Team))continue;
                        if(b.Emergency88.Ir.Count>0 && Main82(b.Team).Any(p=>
                            p.ReturnDay==Day+1 && b.Emergency88.Ir.Contains(p.Id)))PlanWindow15(b);
                        // Fix a pre-existing excess while a 24h waiver can
                        // still finish before tomorrow's match.
                        if(Main82(b.Team).Count()>23 && Count82(b.Team,b.Year).Active>MaxActive82(b.Year) &&
                            !Main82(b.Team).Any(p=>p.WaiverUntil>0))RepairRegistration15(b,false);
                    }
                return;
            }
            var plans=new List<Player>();
            foreach(var b in NhlPayroll82.Where(x=>Managed(x.Team) && NhlNextCup82(x.Team)?.Day==Day+1))
            {
                if(!Assisted(b.Team))
                {
                    var issue=PlayoffIssue82(b.Team,out _);
                    if(issue!=null)throw new InvalidOperationException(issue);
                    continue;
                }
                var error=PlanCup15(b.Team,out var recalls);
                if(error!=null)throw new InvalidOperationException(error);
                plans.AddRange(recalls);
            }
            foreach(var p in plans)Change88(p,true);
        }

        internal string PlayoffIssue82(int t,out long cost)
            => CupIssue15(t,SelectSquad(t,SystemFor(t),ManagerGoalie(t)).All.ToArray(),Array.Empty<Player>(),out cost);

        string CupIssue15(int t,Player[] unit,Player[] extra,out long cost)
        {
            var b=Book82(t);
            long off=b.ChargeDays>0?b.ChargeTotal/b.ChargeDays:
                OffRoster82(t)-extra.Sum(p=>Rate82(p,CapYear82).Charge(true));
            cost=off+unit.Sum(p=>Rate82(p,CapYear82).Net);
            var signed=Main82(t).Concat(extra).ToArray();
            foreach(string role in CapPositions82)
            {
                int need=RoleSlots(role),selected=unit.Count(p=>p.Position==role);
                if(selected==need)continue;
                // Preserve RC14's injury exception only when all healthy players
                // are dressed, enough contracts exist and no legal recall is left.
                if(selected>need || signed.Count(p=>p.Position==role)<need ||
                    signed.Count(p=>p.Position==role && p.ReturnDay<=Day)!=selected ||
                    Subs82(t).Except(extra).Any(p=>p.Position==role && Ready88(p)))
                    return "Плей-офф НХЛ · вызовите резервистов до полной заявки из 18 полевых и 2 вратарей. Проверьте позицию «"+role+"».";
            }
            long deficit=cost-NhlRules82.Upper(CapYear82)+Carry88(t,CapYear82);
            return deficit>0?"Состав плей-офф НХЛ выше потолка на "+NhlRules82.Usd(deficit)+". Измените заявку.":null;
        }

        string PlanCup15(int t,out Player[] plan)
        {
            var active=Main82(t).Where(Ready88).ToArray();
            var reserve=Subs82(t).Where(Ready88).ToArray();
            var b=Book82(t);
            long Price(Player p)=>Rate82(p,b.Year).Net-(b.ChargeDays==0?Rate82(p,b.Year).Charge(true):0);
            Player[] Choose(bool cheapest)=>CapPositions82.SelectMany(role=>reserve.Where(p=>p.Position==role)
                .OrderBy(p=>cheapest?Price(p):-Estimate9(t,p)).ThenBy(Price).ThenBy(p=>p.Id,StringComparer.Ordinal)
                .Take(Math.Max(0,RoleSlots(role)-active.Count(p=>p.Position==role)))).ToArray();
            string Validate(Player[] a)=>CupIssue15(t,SelectPool15(t,SystemFor(t),ManagerGoalie(t),a).All.ToArray(),a,out _);
            plan=Choose(false);
            string issue=Validate(plan);
            if(issue==null || plan.Length==0)return issue;
            plan=Choose(true);
            return Validate(plan);
        }

        string FilePlayoff82(int t,bool advisor)
        {
            if(!advisor)return PlayoffIssue82(t,out _);
            string issue=PlanCup15(t,out var plan);
            if(issue!=null)return issue;
            foreach(var p in plan)Change88(p,true);
            return PlayoffIssue82(t,out _);
        }

        // Match admission never uses the off-day waiver grace, yesterday's
        // Filed marker or the regular-season limits for a playoff game.
        string MatchIssue15(int t,int stage,PeriodGame sheet=null)
        {
            if(!HasNhl82 || !Nhl82.Is(t) || stage==0)return null;
            var b=Book82(t);
            if(b==null || b.Year!=CapYear82)return "Нет ведомости текущего сезона.";
            var main=Main82(t).ToArray();
            var bench=Subs82(t).ToArray();
            if(main.Length+bench.Length>50)return "Превышен лимит 50 договоров.";
            if(stage==1)
            {
                string issue=Valid82(Count82(t,b.Year,main,bench),b.Year);
                if(issue!=null)return issue;
            }
            if(sheet==null)return stage==1?null:PlayoffIssue82(t,out _);
            int side=sheet.Home==t?0:1;
            var dressed=sheet.Squad.Where(p=>p.Side==side).ToArray();
            var ids=new HashSet<string>(dressed.Select(p=>p.Id));
            var unit=main.Where(p=>ids.Contains(p.Id) && p.ReturnDay<=Day && p.WaiverUntil==0).ToArray();
            int spare=stage==1 && Standby88(t,stage)!=null?dressed.Count(p=>p.Goalie && IsEbug88(p.Id)):0;
            if(spare>1 || unit.Length+spare!=dressed.Length)return "В протоколе есть недоступный игрок.";
            return stage==1?null:CupIssue15(t,unit,Array.Empty<Player>(),out _);
        }

        void Denied15(PeriodGame g,int team,string reason)
        {
            if(!HasNhl82 || !Nhl82.Is(team))return;
            var b=Book82(team);
            string text=reason??"Недостаточно доступных игроков.";
            var v=Count82(team,b.Year);
            string kind=g.Stage>1?"заявка плей-офф":v.Active>MaxActive82(b.Year)?"лимит мест":
                v.Used>v.Limit(b.Year)?"потолок зарплат":v.Floor<NhlRules82.Lower(b.Year)?"пол зарплат":
                Main82(team).Count()+Subs82(team).Count()>50?"лимит договоров":"состав";
            string result="Отказ в допуске НХЛ · "+Hockey.Clubs[team]+" · "+kind+
                ". Технический результат "+g.Score[0]+":"+g.Score[1]+", очки "+g.MatchPoints[0]+":"+g.MatchPoints[1]+".";
            g.Events.Add(result);
            Log(result);
            string prior=reason==null?b.Emergency88.Reason:null;
            b.Emergency88.Reason=(prior??(DateOf(Day)+" · "+text))+" "+result;
            Trace62(team,b.Emergency88.Reason);
            Notice88(team,"Отказ в допуске",b.Emergency88.Reason);
        }
    }
}
