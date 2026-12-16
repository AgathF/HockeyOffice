using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Decision42
    {
        internal Tactic42 Current, Advice;
        internal string Unit, Reason;
        internal bool Pinned;
    }

    // One deterministic assignment for a unit. Recompute on a lineup change, not per frame.
    internal sealed class UnitRoles42
    {
        internal readonly Player[] Members;
        readonly Tactic42[] roles;
        readonly int phase,style;
        readonly Brigade418 brigade;
        internal double Balance, Lane, Grade;
        internal Tactic42 Get(Player p) => roles[Array.IndexOf(Members,p)];
        internal bool Has(Player p) => Array.IndexOf(Members,p)>=0;

        static double Preference(Tactic42 r,int system)
        {
            switch(system)
            {
                case 0:return .35*r.Make+.10*r.Net-.14*r.Risk;
                case 1:return .34*r.Join+.31*r.Make+.23*r.Shoot;
                case 2:return .45*r.Press+.32*r.Battle;
                default:return .48*r.Cover-.23*r.Risk;
            }
        }

        // Try the same functional preferences both for human-controlled clubs and for the AI.
        // No bonus is awarded in the engine for the assignment score.
        internal static double Job(Tactic42 r,Brigade418 b,int slot)
        {
            if(b==null || slot<0)return 0;
            if(b.Ids.Length==4)
                return slot<2 ? .6*r.Press+.24*r.Cover : .55*r.Cover+.22*r.Battle;
            if(slot==4) return .38*r.Make+.38*r.Shoot+.27*r.Cover;
            if(slot==(b.Alternate?1:3))return .7*r.Net+.24*r.Battle;
            if(slot==(b.Alternate?0:1))return .77*r.Make;
            return b.Alternate && slot==3?.6*r.Make:.64*r.Shoot+.15*r.Join;
        }

        // Coach's existing job for this lane is a preference. It constrains neither pins nor the play.
        static double LaneJob(Tactic42 r,string job)
        {
            switch(job)
            {
                case "Завершение":return .72*r.Shoot+.10*r.Net;
                case "Последний пас":return .53*r.Make+.14*r.Cover;
                case "Первый пас":return .48*r.Make+.28*r.Join;
                case "Скорость":return .42*r.Press+.32*r.Shoot;
                case "Давление":return .73*r.Press+.25*r.Battle;
                case "Отбор":return .32*r.Press+.47*r.Battle+.19*r.Cover;
                case "Страховка":return .69*r.Cover-.13*r.Risk;
                default:return 0;
            }
        }

        static double LaneChoice(Tactic42 r,string hand,int i)
        {
            if(hand!="L" && hand!="R" || i==1)return 0;
            bool natural=(hand=="L")==(i==0 || i==3);
            // Forehand near the boards or off-wing for a release. No blanket pair bonus.
            return (natural?1:-1)*(.18*r.Battle+.14*r.Make-.26*r.Shoot);
        }

        // Saturation: only unmet needs matter. A specialist can still beat a balanced combination.
        double Coverage()
        {
            if(roles.Length<2)return 0;
            double finish=0,make=0,board=0,protect=0,pressure=0,join=0,slot=0,handlers=0;
            foreach(var r in roles)
            {
                finish+=Math.Max(0,r.Shoot)+.18*r.Net;
                if(r.Net>=2)slot++;
                if(r.Make>=3)handlers++;
                make+=Math.Max(0,r.Make);
                board+=r.Battle;protect+=r.Cover;pressure+=Math.Max(0,r.Press);join+=Math.Max(0,r.Join);
            }
            double Need(double total,double target) => Math.Min(1,total/target);
            double overlap=.94*Math.Max(0,slot-1)+(style==0?.48:.76)*Math.Max(0,handlers-1);
            if(phase==2)return 1.7*Need(protect,5)+Need(pressure,3)+.8*Need(board,3);
            if(phase==1)return 1.8*Need(finish,4)+1.8*Need(make,4)+Need(board,3)+.7*Need(protect,2)-.60*overlap;
            if(Members[0].Position=="Защитник")
                return (style==1?1.5:1)*Need(make,2)+(style==3?2.2:1.55)*Need(protect,3)
                    +.65*Need(board,2)+(style==3?.35:.95)*Need(join,2);
            return (style==0?2.1:1.45)*Need(make,3)+1.5*Need(finish,3)
                +(style==2?1.55:.85)*Need(board,3)+(style==3?1.8:1)*Need(protect,3)-overlap;
        }

        internal UnitRoles42(Career game,Player[] players,int system,int state,Brigade418 group=null,Player unlock=null,int line=0)
        {
            Members=players;style=system;phase=state;brigade=group;
            roles=new Tactic42[players.Length];
            if(players.Length==0)return;
            int team=players[0].Team,profile=game.HeadProfile(team);
            int favourite=Enumerable.Range(0,4).OrderByDescending(i=>game.HeadStyle(team,i)).ThenBy(i=>i==style?0:1).First();
            var scores=new double[players.Length][];
            var grades=new double[players.Length][];
            var fixedRole=new bool[players.Length];
            var hands=new string[players.Length];
            for(int i=0;i<players.Length;i++)
            {
                var p=players[i];
                var options=Tactic42.For(p.Position);
                var pin=p==unlock?null:Tactic42.Find(p.Position,p.Order42(state));
                fixedRole[i]=pin!=null;
                int spot=group==null?-1:Array.IndexOf(group.Ids,p.Id);
                hands[i]=PublicPositions32.Hand(game,p);
                var values=game.StaffVector42(p);
                string job=state==0 && line>0?Career.Assignment(profile,p.Position,(line-1)*(p.Position=="Защитник"?2:3)+i):null;
                scores[i]=new double[options.Length];grades[i]=new double[options.Length];
                double high=double.MinValue;
                for(int j=0;j<options.Length;j++)
                {
                    var r=options[j];
                    double grade=values==null?70:r.Grade.Score(values)/100.0;
                    grades[i][j]=grade;
                    double score=grade+.72*Preference(r,style)+.28*Preference(r,favourite)
                        + (profile==0?.14*r.Make:.11*r.Battle)
                        -Math.Max(0,p.Fatigue-28)*Math.Max(0,r.Work)/170;
                    if(p.Position=="Вратарь")
                    {
                        if(r.Key=="balanced")score+=1.2;
                        if(r.Key=="stick" && (style==1 || style==0))score+=1;
                        if(r.Key=="challenge" && style==2)score+=1;
                        if(r.Key=="deep" && (state==2 || style==3))score+=1.2;
                        if(r.Key=="safe" && state==2)score+=1;
                    }
                    else if(state==0)
                    {
                        if(players.Length>1)
                        {
                            int lane=p.Position=="Защитник"?i+3:i;
                            score+=LaneChoice(r,hands[i],lane)+LaneJob(r,job);
                            if(lane==1)score+=.25*r.Make+.15*r.Cover;
                        }
                    }
                    else
                    {
                        score+=Job(r,group,spot);
                        score+=state==1?.38*r.Shoot+.45*r.Make+.26*r.Net+.18*r.Join:
                            .63*r.Cover+.23*r.Press+.23*r.Battle-.33*r.Risk;
                    }
                    scores[i][j]=score;
                    if(score>high) { high=score;roles[i]=r; }
                }
                if(pin!=null)roles[i]=pin;
            }
            // Coordinate ascent avoids a full Cartesian search in every projected squad.
            for(int round=0;round<3 && players.Length>1;round++)
            {
                bool changed=false;
                for(int i=0;i<players.Length;i++)
                {
                    if(fixedRole[i]) continue;
                    var options=Tactic42.For(players[i].Position);
                    var old=roles[i];var best=old;
                    double high=scores[i][Array.IndexOf(options,old)]+Coverage()*1.7;
                    for(int j=0;j<options.Length;j++)
                    {
                        roles[i]=options[j];
                        double value=scores[i][j]+Coverage()*1.7;
                        if(value>high+1e-8) {high=value;best=roles[i];}
                    }
                    roles[i]=best;changed|=old!=best;
                }
                if(!changed)break;
            }
            Balance=Coverage();
            for(int i=0;i<players.Length;i++)
            {
                var p=players[i];var r=roles[i];
                Grade+=grades[i][Array.IndexOf(Tactic42.For(p.Position),r)]/players.Length;
                if(state==0 && players.Length>1) Lane+=LaneChoice(r,hands[i],p.Position=="Защитник"?i+3:i);
            }
        }

        internal string Summary
        {
            get
            {
                if(roles.Length==0)return "Нет состава.";
                var good=new List<string>();var risks=new List<string>();
                bool back=Members[0].Position=="Защитник" && phase==0;
                if(back)
                {
                    if(roles.Sum(r=>r.Join)>=4)good.Add("два варианта подключения");
                    if(roles.Sum(r=>r.Make)>0)good.Add("первый пас");
                    else risks.Add("труднее начать атаку пасом");
                    if(roles.All(r=>r.Join<=0))risks.Add("мало подключений");
                }
                else
                {
                    if(roles.Sum(r=>Math.Max(0,r.Make))>=2)good.Add("созидание");
                    else risks.Add("мало созидания");
                    if(roles.Count(r=>r.Shoot>=2)>=2)
                    { good.Add("несколько завершителей");risks.Add("конкуренция за бросок"); }
                    else if(roles.Any(r=>r.Shoot>=2))good.Add("завершение");
                    else risks.Add("нет явного завершителя");
                }
                if(roles.Count(r=>r.Net>=2)>1)risks.Add("тесно на пятаке");
                if(roles.Count(r=>r.Make>=3)>1 && style!=0)risks.Add("несколько игроков ждут шайбу для розыгрыша");
                if(roles.Sum(r=>r.Battle)>=2)good.Add("борьба за шайбу");
                else if(!back)risks.Add("сложно вернуть шайбу");
                if(roles.Sum(r=>r.Cover)>=2)good.Add("страховка");
                else risks.Add("слабая страховка при потере");
                if(Members.Any(p=>p.Fatigue>=55))risks.Add("высокая усталость");
                return (good.Count>0?"Сильные стороны · "+string.Join(", ",good):"Равномерное распределение задач")+
                    (risks.Count==0?". Явных пробелов нет.":". Риски · "+string.Join(", ",risks)+".");
            }
        }
        internal string Explain(Player p)
        {
            var r=Get(p);
            string partner="";
            string reason=r.Task;
            if(brigade!=null)
            {
                int slot=Array.IndexOf(brigade.Ids,p.Id);
                if(slot>=0) partner=brigade.Scheme+", место «"+brigade.Role(slot)+"». ";
            }
            else if(Members.Length>1)
            {
                var mate=roles.Where((x,i)=>Members[i]!=p).OrderByDescending(x=>r.Cover*x.Join+r.Make*x.Shoot+
                    r.Shoot*x.Make+r.Join*x.Cover+r.Battle*x.Make).First();
                partner="Рядом «"+mate.Title+"». ";
                if(r.Shoot>=2 && mate.Make>=2)reason="Партнёр ведёт розыгрыш, этому игроку стоит открываться под бросок.";
                else if(r.Make>=2 && mate.Shoot>=2)reason="У партнёра есть бросок. Нужен игрок, который доставит ему шайбу.";
                else if(r.Cover>=2 && mate.Join>0)reason="Партнёр подключается, за его спиной нужна страховка.";
                else if(r.Join>=2 && mate.Cover>=2)reason="Партнёр страхует, можно смелее подключаться по флангу.";
                else if(r.Battle>=2 && mate.Battle==0)reason="Для возврата шайбы партнёру нужна помощь в единоборствах.";
            }
            return "Система «"+Hockey.Styles[style]+"». "+partner+reason+
                (p.Fatigue>40?" При подборе учтена усталость.":"");
        }
    }

    public partial class Career
    {
        // Each club knows its own roster at staff precision. Do not query another manager's scout.
        internal byte[] StaffVector42(Player p)
        {
            if(p.Profile31==null)return null;
            int span=StaffSkillSpan(p);
            var points=p.Profile31.Points;
            var result=new byte[points.Length];
            for(int i=0;i<result.Length;i++)result[i]=(byte)((Low(points[i],span)+Math.Min(99,High(points[i],span)))/2);
            return result;
        }

        internal UnitRoles42 EvenPlan42(Player[] players,int style,int line=0) => new UnitRoles42(this,players,style,0,line:line);

        internal UnitRoles42 BrigadePlan42(Player[] pool,Brigade418 unit,bool power,int style)
        {
            var players=unit.Ids.Select(id=>Array.Find(pool,p=>p.Id==id)).Where(p=>p!=null).Distinct().ToArray();
            return new UnitRoles42(this,players,style,power?1:2,unit);
        }

        internal Dictionary<string,Tactic42> LineRoles42(MatchSelection squad,int? system=null)
        {
            var result=new Dictionary<string,Tactic42>();
            foreach(var group in new[]{squad.Forwards,squad.Defenders,squad.Keepers})
            {
                int n=group==squad.Forwards?3:group==squad.Defenders?2:1;
                for(int i=0;i<group.Length;i+=n)
                {
                    var members=group.Skip(i).Take(n).ToArray();
                    var plan=EvenPlan42(members,system??Style,i/n+1);
                    foreach(var p in members) result[p.Id]=plan.Get(p);
                }
            }
            return result;
        }

        internal Decision42 Decision42(Player p,int phase)
        {
            if(!CanOrder42(p))throw new InvalidOperationException("Назначения доступны только своему штабу.");
            var squad=ClubSelection();
            var members=new[]{p};
            string name="Резерв · при выходе";
            Brigade418 group=null;
            int line=0;
            if(p.Position=="Вратарь")
                name=squad.Keepers.Contains(p)?"Вратарь":"Резерв · при выходе";
            else if(phase==0)
            {
                bool d=p.Position=="Защитник";int n=d?2:3;
                var all=d?squad.Defenders:squad.Forwards;
                int at=Array.IndexOf(all,p);
                if(at>=0) {line=at/n+1;members=all.Skip(at/n*n).Take(n).ToArray();name=CombinationName(d,at/n+1)+" · "+LineFit32.Places[at%n+(d?3:0)];}
            }
            else
            {
                var pool=squad.Skaters.ToArray();
                var units=Pick418(pool,Style,Request418(Club));
                int index=Array.FindIndex(units,(phase-1)*2,2,u=>u.Ids.Contains(p.Id));
                name="Вне бригады · при замене";
                if(index>=0)
                {
                    group=units[index];name=Brigade418.Title(index);
                    members=BrigadePlan42(pool,group,phase==1,Style).Members;
                }
            }
            var plan=new UnitRoles42(this,members,Style,phase,group,line:line);
            bool pinned=p.Order42(phase)!=null;
            var free=pinned?new UnitRoles42(this,members,Style,phase,group,p,line):plan;
            return new Decision42 { Current=plan.Get(p),Advice=free.Get(p),Pinned=pinned,Unit=name,Reason=free.Explain(p) };
        }
    }
}
