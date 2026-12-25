// Standalone probe referencing the actual unpacked Windows assembly. No test hooks in the game.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using HockeyOffice;

static class ReplayNhl15
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Get(object obj,string key)
    {
        var t=obj.GetType();
        var p=t.GetProperty(key,Flags);
        return p!=null?p.GetValue(obj):t.GetField(key,Flags).GetValue(obj);
    }
    static object Call(object obj,string key,params object[] args)
    {
        var m=obj.GetType().GetMethod(key,Flags);
        return m.Invoke(obj,args.Concat(m.GetParameters().Skip(args.Length).Select(p=>p.DefaultValue)).ToArray());
    }
    static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
    static Career c;
    static string path,label;
    static int[] teams;
    static bool old,detail;
    static StreamWriter log;
    static string Issue(int t)=>(string)Call(c,"CheckRegistration82",t);
    static Player[] Roster(int t,bool sub=false)=>((IEnumerable<Player>)Call(c,sub?"Subs82":"Main82",t)).ToArray();
    static bool Fit(Player p)=>(bool)Call(c,"Ready88",p);
    static object Total(int t)=>Call(c,"Count82",t,c.NhlPayroll82.Single(b=>b.Team==t).Year);
    static string Depth(Player[] a)=>string.Join("/",new[]{"Вратарь","Защитник","Нападающий"}.Select(r=>a.Count(p=>p.Position==r && Fit(p))));
    static string State(int t)
    {
        var b=c.NhlPayroll82.Single(x=>x.Team==t);
        var v=Total(t);
        var a=Roster(t);var r=Roster(t,true);
        Check(a.Concat(r).Select(x=>x.Id).Distinct().Count()==a.Length+r.Length,"duplicate");
        return string.Join(";",c.Day,t,a.Length+r.Length,Get(v,"Active"),Depth(a),Depth(r),Get(v,"Used"),Call(v,"Limit",b.Year),
            Get(v,"Floor"),Get(v,"Relief"),Get(v,"Exception"),b.Filed,b.Emergency88.Calls.Count,b.Emergency88.Deferred,
            b.ChargeDays,b.ChargeTotal,Call(c,"Available14",t),Issue(t)??"OK");
    }
    static void Inspect(int t)
    {
        var b=c.NhlPayroll82.Single(x=>x.Team==t);
        foreach(var p in Roster(t).Concat(Roster(t,true)))
        {
            var a=Call(c,"Rate82",p,b.Year);
            log.WriteLine("player;"+string.Join(";",c.Day,t,c.Reserve82.Contains(p)?"R":"A",p.Position[0],p.Overall,
                p.ReturnDay,p.WaiverUntil,Get(a,"Net"),Call(a,"Charge",true),Get(a,"Clause"),b.Exempt.Contains(p.Id),
                b.Emergency88.Calls.Any(q=>q.Id==p.Id),Call(c,"Exempt87",p,null),p.ClubEntryDay));
        }
    }
    static void World(int day,string[] args)
    {
        // RC13 controls arrive with v1 books and must migrate on the first step.
        int ledger=label.EndsWith("13",StringComparison.Ordinal) && day==int.Parse(args[2])?1:2;
        Check(c.Day==day && c.Room==null && c.Date==new DateTime(2026,8,1).AddDays(day) &&
            c.Club==int.Parse(args[5]) && c.BargainingSeed==int.Parse(args[6]) &&
            (bool)Get(c,"Dynamic7")==(args[7]=="1") && ((IEnumerable<int>)Get(c,"Offices7")).Distinct().Count()==84 &&
            c.Finance65.Length==84 && c.Finance65.All(x=>x.Version==ledger) &&
            c.SkillsHash341=="8cb6c3bf599259d86b3b09e03a40045d0b72dcb91490e31eb219515e4b30df23" &&
            c.OpeningHash11=="0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac" &&
            c.DataStamp11=="f937a3a536ec78c2136f00b6e5877f972d64f0f630f127e6f4d1f5de40ea7eb2","world "+day);
    }
    static int Main(string[] args)
    {
        Console.OutputEncoding=Encoding.UTF8;
        try{Run(args);return 0;}
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{log?.Dispose();}
    }
    static void Run(string[] args)
    {
        path=args[0];label=args[1];
        int from=int.Parse(args[2]),end=int.Parse(args[3]);
        teams=args[4].Split(',').Select(int.Parse).ToArray();
        old=bool.Parse(args[8]);bool capture=bool.Parse(args[9]);detail=bool.Parse(args[10]);
        log=new StreamWriter(Path.Combine(path,"trace.csv"),false,Encoding.UTF8){AutoFlush=true};
        c=Saves.Read(Path.Combine(path,"input.xml"));World(from,args);
        int games=0,denied=0,bad=0,technical=0,cups=0,shortSides=0,standby=0,carry=0,observed=0;
        bool late=label.EndsWith("stop") && c.Club<52;
        Check(!old || !late,"late baseline");
        var controlled=teams.Where(t=>t==c.Club).ToArray();
        var clock=new Stopwatch();
        int transactions=c.Transactions41.Count;
        while(true)
        {
            foreach(int t in teams)
            {
                log.WriteLine("day;"+State(t));
                if(label=="LAKgrace" && c.Day==120)
                {
                    int pending=Roster(t).Count(p=>p.WaiverUntil==c.Day+1);
                    Check(!c.Games.Any(g=>g.Day==c.Day && (g.Home==t || g.Visitors==t)) && Issue(t)==null &&
                        (int)Get(Total(t),"Active")==24 && pending==1,"off-day waiver grace");
                    if(!old)Check(Call(c,"MatchIssue15",t,1)!=null,"game requires full admission");
                    Console.WriteLine("PASS 24/23 with one pending waiver on off day");
                }
                if(detail && (c.Day==from || c.Day==end || c.Day==211 || c.Day==232 || c.Day==139 || c.Day==1154))Inspect(t);
            }
            foreach(var x in c.Transactions41.Skip(transactions).Where(x=>teams.Contains(x.Seller) || teams.Contains(x.Buyer)))
            {
                if(x.Kind=="Обмен НХЛ" && x.Seller>=52 && x.Buyer>=52)
                {
                    log.WriteLine("trade;"+string.Join(";",x.Day,x.Seller,x.Buyer)+";"+State(x.Buyer));
                    Check(c.Players.Any(p=>p.Team==x.Buyer && p.Id==x.Player) ||
                        c.Reserve82.Any(p=>p.Team==x.Buyer && p.Id==x.Player),"trade destination");
                }
                else if(x.Kind=="список отказов" || x.Kind=="Перевод в резерв" || x.Kind=="Вызов из резерва")
                    log.WriteLine("move;"+string.Join(";",x.Day,x.Seller,x.Buyer,x.Kind));
            }
            transactions=c.Transactions41.Count;
            if(c.Day>=end)break;
            if(old && c.Club>=52 && Issue(c.Club)!=null)
            {
                Check((c.Day==255 || c.Day==621) && Issue(c.Club).Contains("18"),"unexpected stop");
                Console.WriteLine("BLOCKED "+State(c.Club));break;
            }
            if(capture && ((label=="BUF" && c.Day==147) || (label=="FLA" && (c.Day==218 || c.Day==234)) ||
               (label=="NSH" && c.Day==1154) || (label=="CGY" && c.Day==1162)))
                Saves.Write(c,Path.Combine(path,"eve-"+c.Day+".xml"));
            if(!old && c.Club>=52)Check(Call(c,"RegistrationForAdvance15",c.Club)==null,"preflight");
            int next=c.Day+1;
            clock.Start();
            Call(c,"AdvanceToward",next);
            clock.Stop();
            World(next,args);
            if(!c.PendingFixtures)
            {
                log.WriteLine("ms;"+c.Day+";"+clock.ElapsedMilliseconds);
                continue;
            }
            var morning=new Dictionary<int,string>();
            foreach(var f in (Array)Call(c,"NhlToday82"))
            {
                int stage=(int)Call(c,"NhlStage82",f);
                if(stage==0)continue;
                foreach(int t in new[]{(int)Get(f,"Home"),(int)Get(f,"Away")})
                {
                    morning[t]=State(t);
                    if(stage==1 && Issue(t)!=null)denied++;
                    if(stage==1 && (long)Get(Total(t),"Exception")>0)carry++;
                    if(stage>1)
                    {
                        object[] query={t,0L};
                        var issue=typeof(Career).GetMethod("PlayoffIssue82",Flags).Invoke(c,query);
                        var b=c.NhlPayroll82.Single(z=>z.Team==t);
                        log.WriteLine("cup;"+string.Join(";",c.Day,t,query[1],(b.Year==2026?104000000:113500000)-b.Emergency88.Carry,issue??"OK"));
                    }
                }
            }
            clock.Start();c.Advance();clock.Stop();
            log.WriteLine("ms;"+c.Day+";"+clock.ElapsedMilliseconds);
            Check(!c.PendingFixtures && c.Day==next,"slate");
            var slate=c.Games.Where(g=>g.Day==next && g.Home>=52 && g.Stage>0).ToArray();
            Check(slate.Length*2==morning.Count,"match count");
            foreach(var g in slate)
            {
                games++;if(g.Stage>=2)cups++;
                if(g.Forfeit)
                {
                    technical++;
                    Check(g.Squad.Count==0 && g.Events.Any(e=>e.Contains("Отказ в допуске")),"technical protocol");
                    log.WriteLine("technical;"+string.Join(";",c.Day,g.Home,g.Visitors,g.Score[0],g.Score[1],g.Events.First(e=>e.Contains("Отказ в допуске"))));
                }
                if(teams.Contains(g.Home) || teams.Contains(g.Visitors))observed++;
                Check(g.Period==3 && g.MatchPoints.Sum()>=2,"result");
                foreach(int t in new[]{g.Home,g.Visitors})
                {
                    bool illegal=g.Stage==1 && !morning[t].EndsWith(";OK") && Issue(t)!=null;
                    if(illegal && !g.Forfeit)bad++;
                    int side=g.Home==t?0:1;
                    var players=g.Squad.Where(x=>x.Side==side).ToArray();
                    if(!g.Forfeit)
                    {
                        Check(players.Select(p=>p.Id).Distinct().Count()==players.Length,"duplicate on ice");
                        if(players.Count(p=>!p.Goalie)<18 || players.Count(p=>p.Goalie && !p.Id.StartsWith("ebug88-"))<2)shortSides++;
                        if(c.NhlPayroll82.Single(b=>b.Team==t).Emergency88.UsedLast)standby++;
                        if(g.Stage>1 && controlled.Contains(t))
                            Check(players.Count(p=>p.Goalie)==2 && players.Count(p=>!p.Goalie)==18,"playoff 18+2");
                        if(label=="VAN" && t==80 && c.Day==1224)
                            Check(g.OvertimeSeconds>0 && g.Score[side]==3 && g.Score[1-side]==4 &&
                                players.Single(p=>p.Id.StartsWith("ebug88-")).IceSeconds==2110,"EBUG");
                        if(label=="CBJ" && c.Day==861 && (t==56 || t==67))
                            Check(g.Shootout && g.Home==56 && g.Visitors==67 && g.Score[side]==(t==56?5:4) &&
                                g.MatchPoints[side]==(t==56?2:1) && players.Sum(p=>p.Goals)==4 &&
                                players.Sum(p=>p.Shots)==(t==56?26:32) && players.Sum(p=>p.Saves)==(t==56?28:22),"shootout");
                    }
                    log.WriteLine("game;"+morning[t]+";"+string.Join(";",g.Stage,side==0?g.Visitors:g.Home,g.Score[side],g.Score[1-side],
                        g.Forfeit,g.Shootout,players.Count(p=>p.Goalie),players.Count(p=>!p.Goalie),
                        players.Where(p=>p.Id.StartsWith("ebug88-")).Sum(p=>p.IceSeconds),g.MatchPoints[side],Issue(t)??"OK"));
                }
            }
        }
        Console.WriteLine(string.Join(" ","RESULT",label,c.Day-from,games,cups,denied,bad,technical,clock.ElapsedMilliseconds,shortSides,standby,carry,observed));
        if(!old)
        {
            Check(c.Day==end && bad==0 && (late || technical==0),"illegal game / technical outcome / halt");
            if(!label.EndsWith("early"))Check(observed>0,"target not exercised");
            if(label=="NSHearly")Check(Roster(68).Length+Roster(68,true).Length<50,"no contract room");
            if(label=="VAN")Check(c.Games.Any(g=>g.Day==1224 && g.Home==80 && g.Visitors==81 ||
                g.Day==1224 && g.Home==81 && g.Visitors==80),"VAN fixture");
            if(label=="CBJ")Check(c.Games.Any(g=>g.Day==861 && g.Home==56 && g.Visitors==67),"CBJ fixture");
            if(late)Check(technical==(label=="FLAstop"?2:label=="BUFstop" || label=="VGKstop"?1:0),"unexpected fallback count");
        }
    }
}
