using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class GoalieExit88
    {
        [XmlAttribute] public string Id;
        [XmlAttribute] public int Second;
        [XmlAttribute] public bool PlayedThrough;
    }

    public partial class Career
    {
        static bool IsEbug88(string id)=>id!=null && id.StartsWith("ebug88-",StringComparison.Ordinal);
        internal string Standby88(int t,int stage)
        {
            if(stage!=1 || !Nhl82.Is(t))return null;
            var b=Book82(t);
            var e=b?.Emergency88;
            if(e==null || !e.Eligible(Day) || e.UsedLast || e.LastGame==Day)return null;
            var goals=Main82(t).Where(Keeper42).ToArray();
            if(goals.Count(p=>p.ReturnDay<=Day)>=2 || !goals.Any(p=>p.ReturnDay>Day))return null;
            if(Late88(t,Net88))return "поздняя травма, вызов не успевает к игре";
            if(e.ShortLast)return null;
            var v=Count82(t,b.Year);
            long room=v.Limit(b.Year)-v.Used;
            if(room<0 || room>=NhlRules82.Buried(b.Year))return null;
            if(Main82(t).Any(p=>!b.Exempt.Contains(p.Id) && CanExempt82(t,p)) ||
               Other82(t,b.Year).Any(a=>a.Team==t && a.LongTerm && !b.Exempt.Contains(a.Id)))return null;
            if(Subs82(t).Any(p=>Keeper42(p) && Ready88(p) &&
                Rate82(p,b.Year).Net-Rate82(p,b.Year).Charge(true)<=room))return null;
            if(room>=NhlRules82.Minimum(b.Year) && Players.Any(p=>p.Team<0 && Keeper42(p) && Ready88(p) &&
                Domestic82(t,p) && !p.InSystem && Quote(p,t,false,1,0,0).Ask*100000L<=room))return null;
            return "не хватает места под потолком, вызов по 50.10(e) ещё недоступен";
        }

        // No insertion into Players, Reserve82, draft rights or the trading pool.
        // This scope covers constructing an official lineup only, never the viewer.
        Player[] starting88;
        bool EmergencyStart88(int t)=>starting88!=null && starting88.Any(p=>p.Team==t);
        internal PeriodGame OfficialLine88(int home,int away,int[] styles,Player[] starters,int seed,int stage)
        {
            if(!HasNhl82 || !Nhl82.Is(home) || stage==0)
            {
                var old=CreateMatch(home,away,styles,starters,true,seed);
                old.Stage=stage;
                return old;
            }
            var spares=new List<Player>();
            foreach(int t in new[]{home,away})
                if(!Main82(t).Any(p=>Keeper42(p) && p.ReturnDay<=Day) && Standby88(t,stage)!=null)
                    spares.Add(Book82(t).Emergency88.Emergency());
            PeriodGame g;
            try
            {
                starting88=spares.Count==0?null:spares.ToArray();
                g=CreateMatch(home,away,styles,starters,true,seed);
            }
            finally {starting88=null;}
            g.Stage=stage;
            ArmGoalies88(g);
            return g;
        }
        internal void ArmGoalies88(PeriodGame g)
        {
            g.Bench88=new Player[2];
            g.Dressed88=new bool[2];
            g.Unfit88=new Dictionary<string,int>(StringComparer.Ordinal);
            for(int side=0;side<2;side++)
            {
                int t=g.TeamAt(side);
                var b=Book82(t);
                var e=b.Emergency88;
                var pair=g.Squad.Where(p=>p.Side==side && p.Goalie && !IsEbug88(p.Id)).ToList();
                string reason=Standby88(t,g.Stage);
                g.Dressed88[side]=reason!=null;
                if(reason!=null)g.Events.Add(Hockey.Clubs[t]+" · допуск EBUG №00 · "+reason);
                if(pair.Count==0)continue;
                // Draw a time-to-injury on the same exposure curve as Health.Draw.
                // No advance of the play-by-play RNG, no second draw after the horn.
                foreach(var sk in pair)
                {
                    var p=Players.Find(x=>x.Id==sk.Id);
                    int risk=Development33.MatchRisk(p,g.Day,Active63(t,Plan63.Monitor));
                    double u=Development33.Sample(sk.Id,g.Seed,"goalie-exposure-88");
                    double exposure=Math.Log(Math.Max(1e-12,1-u))/Math.Log(.9938)*3600/(.5+risk/100.0);
                    g.Unfit88.Add(sk.Id,Math.Max(5,(int)Math.Ceiling(exposure/5)*5));
                }
                if(g.Stage==1 && e.Eligible(g.Day) && (pair.Count==2 || reason!=null))
                    g.Bench88[side]=e.Emergency();
                if(g.Stage>1)
                {
                    // In the playoffs use only a contracted, dressed-cap eligible substitute.
                    long cost=PlayoffIssue82(t,out long value)==null?value:long.MaxValue;
                    g.Bench88[side]=Main82(t).Concat(Subs82(t)).Where(p=>Keeper42(p) && Ready88(p) &&
                        !pair.Any(x=>x.Id==p.Id) && Rate82(p,b.Year).Net<=NhlRules82.Upper(b.Year)-e.Carry-cost+
                        pair.Min(x=>Rate82(Players.Find(z=>z.Id==x.Id),b.Year).Net))
                        .OrderByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                }
            }
        }

        bool CanStart88(int t,int stage)
        {
            if(stage>0 && Nhl82.Is(t) && Main82(t).Any(p=>p.WaiverUntil>0))
            {
                var fit=Main82(t).Where(p=>p.ReturnDay<=Day && p.WaiverUntil==0).ToArray();
                return (fit.Any(Keeper42) || Standby88(t,stage)!=null) &&
                    fit.Where(x=>!Keeper42(x)).Select(ForeignQuota.Key).Distinct().Take(2).Count()==2;
            }
            if(EligibleOfficial(t))return true;
            return Standby88(t,stage)!=null && Main82(t).Where(x=>!Keeper42(x) && x.ReturnDay<=Day)
                .Select(ForeignQuota.Key).Distinct().Take(2).Count()==2;
        }
        internal void BeforeGame88(int t,int stage,int seed)
        {
            if(!HasNhl82 || !Nhl82.Is(t) || stage<=0)return;
            var b=Book82(t);
            if(stage>1)
            {
                if(Help88(t))FilePlayoff82(t,true);
                return;
            }
            if(Help88(t) && MatchIssue15(t,stage)!=null)RepairRegistration15(b,true);
            // Warm-up comes after normal travel and roster calls.
            Cover88(b,true,true);
            var keeper=Main82(t).Where(p=>Keeper42(p) && p.ReturnDay<=Day)
                .OrderBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
            if(keeper!=null && Development33.Sample(keeper.Id,seed,"warmup88")<.00028)
            {
                var random=new Random(seed^t^8807);
                var injury=Health.Diagnose(random,keeper.Id,Day);
                injury.Source="Разминка НХЛ";
                RegisterInjury(keeper,injury,random);
                Notice88(t,"Травма на разминке",keeper.Name+" · "+injury.Description);
            }
            ChargeDay88(b,true);
        }

        void RegisterPlayoffSub88(PeriodGame g)
        {
            if(!HasNhl82 || !Nhl82.Is(g.Home) || g.Stage<=1)return;
            foreach(var k in g.Squad.Where(x=>x.Goalie && x.Played))
            {
                var p=Reserve82.FirstOrDefault(x=>x.Id==k.Id && x.Team==g.TeamAt(k.Side));
                if(p==null)continue;
                Change88(p,true);
                Book82(p.Team).Emergency88.Calls.Add(new Call88{Id=p.Id,Role=Net88,Since=Day});
                Notice88(p.Team,"Замена в плей-офф",p.Name+" вошёл в заявку по действующему договору.");
            }
        }

        internal void Complete88(PeriodGame g)
        {
            if(!HasNhl82 || !Nhl82.Is(g.Home) || g.Stage<=0)return;
            for(int side=0;side<2;side++)
            {
                int t=g.TeamAt(side);
                var b=Book82(t);
                var e=b.Emergency88;
                if(e.LastGame==g.Day)continue;
                var own=g.Squad.Where(x=>x.Side==side).ToArray();
                var spc=own.Where(p=>p.Goalie && !IsEbug88(p.Id)).ToArray();
                var sub=own.FirstOrDefault(x=>IsEbug88(x.Id) && x.Played);
                bool bench=g.Stage==1 && !g.Forfeit && spc.Length<2 && g.Dressed88?[side]==true;
                e.UsedLast=bench || sub!=null;
                e.ShortLast=g.Stage==1 && !g.Forfeit && (spc.Length<2 || own.Count(x=>!x.Goalie)<18);
                e.LastGame=g.Day;
                if(sub!=null)e.Appearances++;
                if(e.UsedLast || e.ShortLast || g.Forfeit || g.Exits88!=null && g.Exits88.Any(i=>spc.Any(x=>x.Id==i.Id)))
                {
                    string msg=sub!=null?sub.Name+" · на льду "+MatchPlayer.Clock(sub.IceSeconds)+
                        ", сейвы "+sub.Saves+", пропущено "+sub.Against:
                        bench?"EBUG №00 в запасе, на лёд не выходил.":g.Forfeit?"Технический результат.":"Требуется восстановить состав.";
                    if(e.UsedLast)msg+=" К следующему матчу нужны два штатных вратаря.";
                    Notice88(t,"Вратарская бригада · "+Hockey.Clubs[t],msg);
                    g.Events.Add(Hockey.Clubs[t]+" · "+msg);
                }
            }
            g.Bench88=null;g.Unfit88=null;
        }
        void RecordShortage88(PeriodGame g)
        {
            foreach(var t in new[]{g.Home,g.Away})
            {
                if(!Nhl82.Is(t) || !HasNhl82 || CanStart88(t,g.Stage))continue;
                var a=Main82(t).ToArray();
                var b=Book82(t);var e=b.Emergency88;
                var v=Count82(t,b.Year);
                var goalies=Subs82(t).Where(Keeper42).ToArray();
                e.Reason=DateOf(Day)+" · "+Nhl82.Stage(g.Stage)+" · "+Hockey.Clubs[t]+
                    " · здоровы В "+a.Count(p=>Keeper42(p) && p.ReturnDay<=Day)+", полевых "+a.Count(p=>!Keeper42(p) && p.ReturnDay<=Day)+
                    ", травмы "+string.Join(", ",a.Where(p=>p.ReturnDay>Day).Select(p=>p.Id+" до "+DateOf(p.ReturnDay)))+
                    ", резерв В "+goalies.Count(Ready88)+"/"+goalies.Length+", мест занято "+v.Active+
                    ", под потолком "+NhlRules82.Usd(v.Limit(b.Year)-v.Used)+", заявок на рынке "+
                    AgentOffers.Count(o=>o.Club==t)+", "+(Date>NhlRules82.Deadline(b.Year)?"окно закрыто":"окно открыто")+
                    ", 50.10(e) "+(e.ShortLast?"проверено":"нет предыдущей неполной игры")+
                    ", EBUG "+(g.Stage!=1?"вне регулярки":e.UsedLast?"повтор запрещён":!e.Eligible(Day)?"нет допуска":"нет основания")+
                    ", "+(Valid82(v,b.Year)??"заявка зарегистрирована");
                // Do not publish private contract or medical details in a shared replay.
                Notice88(t,"Разбор допуска к матчу",e.Reason);
                Trace62(t,e.Reason);
            }
        }
    }

    public partial class PeriodGame
    {
        internal bool[] Dressed88;
        internal Player[] Bench88;
        internal Dictionary<string,int> Unfit88;
        [XmlElement("GoalieExit88")] public List<GoalieExit88> Exits88;
        internal bool Out88(string id)=>Exits88!=null && Exits88.Any(x=>x.Id==id && !x.PlayedThrough);

        // Only a goalie who actually enters is added to the match sheet.
        void ChangeInjured88(int time,MatchPlayer[] playing)
        {
            if(Unfit88==null)return;
            for(int s=0;s<2;s++)
            {
                var old=playing[s];
                if(EmptyNet[s] || !Unfit88.TryGetValue(old.Id,out int limit) || old.IceSeconds<limit)continue;
                var next=Squad.FirstOrDefault(x=>x.Side==s && x.Goalie && x!=old && !Out88(x.Id));
                if(next==null && Bench88[s]!=null)
                {
                    var p=Bench88[s]; Bench88[s]=null;
                    var a=p.Attributes;
                    next=new MatchPlayer{Id=p.Id,Name=p.Name,Side=s,Goalie=true,Jersey=p.Jersey,SocialSlot=Squad.Count,
                        Order=Squad.Count,Fit418=1,KeeperRating=p.Overall,Skating=a[0],Release=a[1],PuckControl=a[3],
                        Positioning=a[4],Strength=a[5],Duel321=p.Profile31.Mark("g_shootout"),Read321=p.Profile31.Mark("g_breakaway"),
                        Grip321=p.Profile31.Catches,Support=p.Teamwork,Discipline=p.Discipline,PassSkill=1+a[2]};
                    Squad.Add(next);
                    if(Live418!=null)
                    {
                        var v=new LiveSkill418{Id=p.Id,Map="000003",Schema344=EpisodeSkills32.Schema344,
                            Recovery344=p.Profile31.Recovery344,Points=(byte[])p.Profile31.Points.Clone(),
                            Prior=p.Profile31.Missing341,Fit=1,Initiative342=p.Profile31.Decisiveness342};
                        Live418=Live418.Concat(new[]{v}).ToArray();
                        Episodes32?.AddKeeper88(next,v);
                    }
                }
                if(Exits88==null)Exits88=new List<GoalieExit88>();
                if(next==null)
                {
                    // There is no authorized substitution. Preserve a post-match medical
                    // review for the last goalie instead of silently cancelling the injury.
                    Unfit88.Remove(old.Id);
                    Exits88.Add(new GoalieExit88{Id=old.Id,Second=time,PlayedThrough=true});
                    Event(time,Club(s)+" · "+old.Name+" доигрывает с повреждением, доступной замены нет");
                    continue;
                }
                Exits88.Add(new GoalieExit88{Id=old.Id,Second=time});
                next.Played=true;playing[s]=next;
                if(Spatial)MoveSkater(next,old.X,old.Y,time);
                Event(time,Club(s)+" · травма вратаря · "+old.Name+" → "+next.Name);
            }
        }
    }
}
