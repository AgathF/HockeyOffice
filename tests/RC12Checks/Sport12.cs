using static Acceptance17.Read17;
using static HockeyOffice.Windows17;
using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{


    internal static partial class Rc12CareerStudy
    {
        static readonly string[] leagues={"КХЛ","ВХЛ","НХЛ"};
        static Player[] Active(int t)=>(c.Lower7(t)?c.LowerRoster7(VId(t)):
            c.Players.Where(p=>p.Team==t && !p.InSystem)).Where(p=>!p.Retired && !p.Relief && !p.JuniorRights).ToArray();

        static void Roster(int t,Player[] active)
        {
            bool north=IsNorth(t),lower=c.Lower7(t);
            var registered=lower?c.Eligible73(t).ToArray():active;
            var healthy=registered.Where(p=>p.ReturnDay<=c.Day && p.WaiverUntil==0 &&
                (!lower || p.AffiliateId==0 || p.AssignedDay<c.Day)).ToArray();
            int goal=healthy.Count(p=>p.Position=="Вратарь"),def=healthy.Count(p=>p.Position=="Защитник");
            int fw=healthy.Count(p=>p.Position=="Нападающий");
            int imports=registered.Count(p=>c.CountsAt64(t,p)),foreignNet=registered.Count(p=>p.Position=="Вратарь" && c.CountsAt64(t,p));
            bool quota=lower && (registered.Length>42 || registered.Count(p=>p.Team==t)>32 ||
                registered.Count(p=>p.AgeIn(c.SeasonYear)>=25)>17 || registered.Count(p=>p.AgeIn(c.SeasonYear)>=29)>7 ||
                imports>(int)Get(GameType("ForeignQuota"),"Limit") || foreignNet>c.KeeperLimit64(t));
            var lim=c.Limits41(t);
            long cap=lim.Cap,ceiling=c.Cap73(t)*1000000L,floor=lim.Floor,minimum=c.Minimum41(t);
            int seats=registered.Length,max=lower?42:0;
            string issue="",recall="",period=lower?"club":"league";
            if(north)
            {
                var n=c.North12(t);
                int y=Rules.Year(c.Date);
                bool summer=c.Date<Rules.Filing(y);
                bool cup=c.Date>new DateTime(y+1,4,10);
                period=summer?"summer":cup?"cup":"regular";
                seats=n.Active;max=summer || cup || c.Max12()==int.MaxValue?0:c.Max12();
                floor=n.Floor;minimum=summer || cup?0:Rules.Lower(y);
                cap=summer?lim.Cap/10:n.Used;ceiling=summer?Rules.Upper(y)*11/10:n.Limit(y);
                issue=c.CheckRegistration82(t)??"";
                if(t==81 || t==58 || t==75 || issue!="" || summer && (n.Low!=lim.Cap/10 || cap>ceiling))
                    Row("limits13",c.Day,t,period,n.Low,n.High,n.Used,n.Relief,n.Carry,n.Exception,
                        n.Kept,n.Bought,n.Over,n.Bonuses,n.Cash,c.NhlPayroll82.Single(z=>z.Team==t).Filed);
                if(summer)Check(lim.Cap==10*Math.Max(0,n.Low+n.Carry-n.Relief),"Summer adapter "+t);
                if(issue!="" && !cup)recall=c.LegalRecall12(t,n);
                // Only the submitted playoff group is subject to the playoff ceiling.
                if(cup){cap=0;ceiling=0;}
            }
            var violations=new List<string>();
            if(max>0 && seats>max)violations.Add("places");
            if(quota)violations.Add("quota");
            if(floor<minimum)violations.Add("floor");
            if(ceiling>0 && cap>ceiling)violations.Add(lower?"clubBudget":"cap");
            if(issue!="")violations.Add("registration");
            if(goal<2)violations.Add("goalies");
            if(def<6)violations.Add("defenders");
            if(fw<12)violations.Add("forwards");
            Row("roster",c.Day,t,c.LeagueName7(t),period,active.Length,registered.Length,seats,max,goal,def,fw,
                imports,foreignNet,cap,ceiling,floor,minimum,string.Join("|",violations),issue,recall,
                active.Length-registered.Length,active.Count(p=>p.ReturnDay>c.Day),north?"USD":"RUB");
        }

        static void Sport(bool opening)
        {
            int d=c.Day,y=c.SeasonYear;
            bool august=d==August(y);
            bool control=opening || d==1 || c.Date.Day==1 || c.Date.AddDays(1).Day==1 || c.Date==Rules.Filing(y) ||
                c.Date==Rules.Deadline(y) || (c.Date.Month==1 && c.Date.Day>=24 && c.Date.Day<=26) ||
                c.Date==new DateTime(y+1,5,31) || c.Date==new DateTime(y+1,6,30) || d==August(y+1)-1;
            var upperFailures=new HashSet<int>(c.MatchesOn(d).Where(m=>m.Forfeit).SelectMany(m=>new[]{m.Home,m.Visitors}));
            var lowerFailures=new HashSet<int>(c.VhlGames.Where(m=>m.Day==d && m.Forfeit24)
                .SelectMany(m=>new[]{Slot(m.Home),Slot(m.Away)}));
            var seen=new HashSet<string>();
            if(august && !opening)foreach(int t in c.Offices().Where(x=>c.Suspended16(x) && c.LeagueName7(x,y-1)!=c.LeagueName7(x)))
                Row("change",d,t,c.LeagueName7(t,y-1),c.LeagueName7(t));
            foreach(int t in c.Playing().OrderBy(t=>t))
            {
                bool north=IsNorth(t);
                bool inspect=control || (!north && !c.Lower7(t) && c.Date==c.Registration41(t,y));
                if(north)
                {
                    var b=c.NhlPayroll82.Single(z=>z.Team==t);var e=b.Emergency88;
                    inspect|=e.LastGame==d && (e.UsedLast || e.ShortLast) || c.Players.Any(p=>p.Team==t && p.ReturnDay==d && d>0);
                    Row("medical",d,t,string.Join("|",e.Ir.OrderBy(s=>s,StringComparer.Ordinal)),
                        string.Join("|",e.Calls.Select(x=>x.Id+":"+x.Since+":"+(x.Exception?1:0))),
                        e.Carry,e.Deferred,inspect?S(c.Carry12(t)):"",e.LastGame==d && e.UsedLast,e.Appearances,
                        e.LastGame==d && e.ShortLast,b.Year);
                }
                // Include actual forfeits as well as scheduled controls.
                if(!inspect && !lowerFailures.Contains(t) && !upperFailures.Contains(t))continue;
                var active=Active(t);
                Roster(t,active);
                if(!august)continue;
                foreach(var p in active)
                {
                    Check(seen.Add(p.Id),"Duplicate active assignment "+t);
                    Row("active",d,t,c.LeagueName7(t),p.Id,p.Position,p.AgeIn(y),p.Overall);
                }
                if(!opening && c.LeagueName7(t)!=c.LeagueName7(t,y-1))
                    Row("change",d,t,c.LeagueName7(t,y-1),c.LeagueName7(t));
            }
            foreach(var x in c.Injuries.Where(x=>x.Day==d))Row("injury",d,x.PlayerId,x.ReturnDay);
            // Capture short NHL stints between August snapshots, including those with no minutes.
            if(y>=2027 || c.Date.Year>=2027)
            {
                var signed=new HashSet<string>(c.Draft84.Register.Where(x=>x.Entry>0 && x.Year>=2027).Select(x=>x.Id));
                foreach(var p in c.Players.Where(x=>IsNorth(x.Team) && !x.Retired && !x.InSystem && signed.Contains(x.Id)))
                    Row("main",d,p.Id,p.Team);
            }
            foreach(var m in c.MatchesOn(d).Where(x=>x.Period==3 || x.Forfeit))
            {
                bool north=IsNorth(m.Home);
                var sk=m.Compact()?m.SummaryRoster():m.Squad;
                bool detail=!m.Compact() && !m.Forfeit;
                bool shots=detail && m.TrackLocations && m.ShotLog.Count>0;
                Row("game",d,north?"НХЛ":"КХЛ",m.Stage,m.Home,m.Visitors,m.Score[0],m.Score[1],m.Forfeit,
                    m.Shootout,sk.Sum(p=>p.Shots),sk.Sum(p=>p.Saves),shots?S(m.ShotLog.Sum(s=>s.Chance)):"",
                    detail?S(m.Penalties.Sum()):"",detail?S(m.PowerGoals.Sum()):"",detail?S(m.ControlSeconds.Sum()):"",
                    sk.Where(p=>p.Id!=null && p.Id.StartsWith("ebug88-") && p.Played).Sum(p=>p.IceSeconds),
                    detail?S(m.PassAttempts.Sum()):"",detail?S(m.CompletedPasses.Sum()):"");
                foreach(int side in new[]{0,1})
                {
                    int t=m.TeamAt(side);
                    var sheet=sk.Where(p=>p.Side==side).ToArray();
                    var played=sheet.Where(p=>p.Played||p.IceSeconds>0).ToArray();
                    Admission17(t,m.Stage,m.Forfeit,false,sheet.Select(p=>p.Id).ToArray(),played.Select(p=>p.Id).ToArray(),
                        sheet.Count(p=>p.Goalie),played.Count(p=>p.Goalie),sheet.Sum(p=>p.Goals),sheet.Sum(p=>p.Against),
                        m.Score[side],m.Score[1-side],m.Forfeit?string.Join(" | ",m.Events):"");
                    if(!m.Forfeit && m.Stage>0)
                    {
                        var own=sk.Where(p=>p.Side==side && p.Played).ToArray();
                        var ids=new HashSet<string>(own.Where(x=>!x.Goalie).Select(x=>x.Id));
                        var skaters=c.Players.Where(x=>ids.Contains(x.Id)).ToArray();
                        Row("load",d,t,m.Stage,own.Sum(p=>p.IceSeconds),ids.Count,skaters.Length,
                            skaters.Sum(x=>x.Fatigue),skaters.Sum(x=>x.Rhythm),skaters.Count(x=>x.FormTier()==4),
                            m.Score[side],m.Score[1-side],own.Sum(x=>x.Shots),own.Sum(x=>x.Saves),
                            shots?S(m.ShotLog.Where(s=>s.Side==side).Sum(s=>s.Chance)):"");
                    }
                    if(north && m.Stage>0)
                    {
                        var e=c.NhlPayroll82.Single(b=>b.Team==t).Emergency88;
                        bool usedEbug=sk.Any(p=>p.Side==side && p.Played && p.Id!=null && p.Id.StartsWith("ebug88-"));
                        Row("ebug",d,t,e.LastGame==d && e.UsedLast && !usedEbug,usedEbug,
                            sk.Where(p=>p.Side==side && p.Goalie && p.Played).Sum(p=>p.IceSeconds));
                    }
                }
                Technical14(d,north?"НХЛ":"КХЛ",m.Stage,m.Home,m.Visitors,m.Score[0],m.Score[1],m.Forfeit,
                    t=>m.Shootout?"Буллиты · см. протокол":north?c.NhlPayroll82.Single(b=>b.Team==t).Emergency88.Reason:
                        "КХЛ · нет кода причины в протоколе");
            }
            foreach(var v in c.VhlGames.Where(g=>g.Day==d))
            {
                var sk=Unpack(v.Sheet24);
                Row("game",d,"ВХЛ",v.Stage+1,Slot(v.Home),Slot(v.Away),v.A,v.B,
                    v.Forfeit24,"",sk.Length==0?"":S(sk.Sum(p=>p.Shots)),sk.Length==0?"":S(sk.Sum(p=>p.Saves)),
                    "","","","","","","");
                foreach(int side in new[]{0,1}){
                    var sheet=sk.Where(p=>p.Side==side).ToArray();
                    var played=sheet.Where(p=>p.Ice>0).ToArray();
                    Admission17(Slot(side==0?v.Home:v.Away),v.Stage+1,v.Forfeit24,!v.Full24,
                        sheet.Select(p=>p.Id).ToArray(),played.Select(p=>p.Id).ToArray(),
                        sheet.Count(p=>p.Goalie),played.Count(p=>p.Goalie),sheet.Sum(p=>p.Goals),sheet.Sum(p=>p.Against),
                        side==0?v.A:v.B,side==0?v.B:v.A,v.Reason15);
                }
                Technical14(d,"ВХЛ",v.Stage+1,Slot(v.Home),Slot(v.Away),v.A,v.B,v.Forfeit24,
                    t=>"ВХЛ · проверьте предматчевый состав");
            }
            if(august && !opening)Annual(y-1);
        }

        static void Technical14(int d,string league,int stage,int home,int away,int a,int b,bool flag,Func<int,string> reason)
        {
            if(!flag)return;
            int loser=a==b?-1:a<b?home:away;
            Row("technical",d,loser,stage,loser<0?"Разбор · нет подтверждённого проигравшего":reason(loser),league,home,away);
        }

        static void CheckForfeit14()
        {
            using(var buffer=new System.IO.MemoryStream())
            {
                log=new System.IO.StreamWriter(buffer,Utf8);
                foreach(var test in new[]{(4,5,true),(4,5,false),(0,5,true),(5,0,true),(0,0,true)})
                    Technical14(1,"N",1,56,67,test.Item1,test.Item2,test.Item3,t=>"test");
                log.Flush();
                var lines=Utf8.GetString(buffer.ToArray()).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);
                Check(string.Join(",",lines.Select(l=>l.Split(';')[2]))=="56,56,67,-1","Forfeit flag / side");
                log.Dispose();log=null;
                Console.WriteLine("PASS Forfeit 4:5 +/- 0:5 5:0 0:0");
            }
        }

        static void Annual(int y)
        {
            Audit13(y);
            var stats=YearStats(c,y);
            foreach(string l in leagues)
            {
                var history=c.Seasons5.Where(h=>h.League==l && h.Year==y).ToArray();
                int plan=l=="НХЛ"?c.NhlSchedule82(y).Length:l=="КХЛ"?c.Schedule(y).Length:c.LowerCalendar14Test(y).Length;
                Row("season",c.Day,y,l,plan,history.Length,history.FirstOrDefault()?.Champion,history.FirstOrDefault()?.Clubs.Count,
                    c.Seasons5.Count(s=>s.League==l && s.Year>=2026 && s.Year<=y));
                foreach(var r in stats.Where(x=>x.League==l && x.Games>0))
                    Row("ice",c.Day,y,l,r.Stage,r.Id,r.Age,r.Role,r.Games,r.Seconds,r.Goals,r.Assists,r.Shots,r.Saves,r.Against,r.Pim);
                if(l=="ВХЛ")
                {
                    int rank=0;
                    foreach(var t in c.VhlTable(y))
                        Row("table",c.Day,y,l,++rank,Slot(t.Id),t.Games,t.Wins,t.For,t.Against,t.Points);
                }
                else
                {
                    int rank=0;
                    foreach(var t in l=="НХЛ"?c.NhlStandings82(y):c.Standings(y))
                        Row("table",c.Day,y,l,++rank,t.Club,t.Played,t.Wins+t.Overtime+t.Shootouts,t.For,t.Against,t.Points);
                }
            }
            foreach(var x in c.FloorChecks41.Where(x=>x.Year==y))
                Row("finalFloor",c.Day,y,x.Team,x.Closed,x.InterimDays,x.CapDays,x.FinalBase,x.Levy);
            var active=new HashSet<string>(c.Players.Where(p=>IsNorth(p.Team) && !p.InSystem && !p.Retired).Select(p=>p.Id));
            var signed=c.Draft84.Register.ToDictionary(x=>x.Id,x=>x.Entry);
            foreach(var p in c.Draft84.Picks.Where(k=>k.Year>=2027 && k.Year<=y+1 && !string.IsNullOrEmpty(k.PlayerId)))
                Row("draft",c.Day,p.Year,p.Number,p.PlayerId,signed.TryGetValue(p.PlayerId,out int entry)?entry:0,active.Contains(p.PlayerId));
            foreach(var x in c.Transactions41.Where(x=>x.Day>=August(y) && x.Day<c.Day && x.Kind=="переход" &&
                IsNorth(x.Buyer) && x.Seller>=0 && !IsNorth(x.Seller)))
                Row("move",c.Day,x.Day,x.Player,x.Public5?.FromLeague??c.LeagueName7(x.Seller,y),x.Seller,x.Buyer);
        }
    }
}
