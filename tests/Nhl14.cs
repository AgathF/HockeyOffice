using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace HockeyOffice
{
    public partial class Career
    {
        internal void Trace14(int t,bool detail)
        {
            var b=Book82(t); var e=b.Emergency88;
            var a=Main82(t).ToArray();var r=Subs82(t).ToArray();
            var v=Count82(t,b.Year);
            Console.WriteLine("{0} t={1} {2}/{3} floor={4} slots={5} signed={6} fit={7} calls={8} LT={9} carried={10}/{11} game={12} {13}",
                Day,t,v.Used,v.Limit(b.Year),v.Floor,v.Active,a.Length+r.Length,
                string.Join("/",CapPositions82.Select(role=>a.Count(p=>p.Position==role && Ready88(p)))),
                string.Join(",",e.Calls.Select(q=>q.Id+"@"+q.Since)),string.Join(",",b.Exempt),e.Carry,e.Deferred,
                MatchesOn(Day).Any(m=>m.Home==t || m.Visitors==t),CheckRegistration82(t));
            if(!detail)return;
            foreach(var p in a.Concat(r))
            {
                var rate=Rate82(p,b.Year);
                Console.WriteLine("{0} {1} {2} {3} {4} {5}/{6} {7} {8} {9}",
                    a.Contains(p)?"+":"-",p.Position[0],p.Id,p.Overall,p.ReturnDay,rate.Net,rate.Charge(true),
                    rate.Clause,Exempt87(p,out _)?"free":"waive",t==Club?ReserveIssue36(p,r.Contains(p)):"");
            }
        }
        static void Verify14(bool value,string label)
        {
            if(!value)throw new InvalidDataException(label);
        }

        string Stamp14(int t)
        {
            var b=Book82(t);var e=b.Emergency88;
            var v=Count82(t,b.Year);
            var active=Main82(t).ToArray();
            var reserve=Subs82(t).ToArray();
            Verify14(active.Concat(reserve).Select(p=>p.Id).Distinct().Count()==active.Length+reserve.Length,"duplicate player");
            Verify14(b.Exempt.Distinct().Count()==b.Exempt.Count && e.Calls.All(q=>active.Any(p=>p.Id==q.Id)),"duplicate relief or stale call");
            var common=Limits41(t,registered:true);
            Verify14(common.Cap==10*Math.Max(0,v.Used-v.Relief+v.Carry) && common.Floor==10*v.Floor &&
                common.Payroll==10*v.Cash,"common limits");
            string Id(Player p)=>p.Id+"@"+p.ReturnDay+"/"+p.WaiverUntil;
            return string.Join("|",Day,b.Year,b.ChargeDays,b.ChargeTotal,e.Carry,e.Deferred,e.Charged,
                v.Used,v.Floor,v.Active,v.Cash,v.Limit(b.Year),v.Exception,Money(t),
                string.Join(",",b.Exempt),string.Join(",",e.Calls.Select(q=>q.Id+"@"+q.Since)),
                string.Join(",",active.Select(Id)),string.Join(",",reserve.Select(Id)));
        }

        Career Load14(int t,string path,bool again)
        {
            string stamp=Stamp14(t);
            Saves.Write(this,path);
            var restored=Saves.Read(path);
            Verify14(restored.Stamp14(t)==stamp,"round trip on "+Day);
            if(again)
            {
                var copy=Saves.Read(path);
                copy.FinanceDay82();
                copy.ChargeDay88(copy.Book82(t));
                Verify14(copy.Stamp14(t)==stamp,"repeat finance on "+Day);
                Console.WriteLine("PASS repeated finance "+Day);
            }
            return restored;
        }

        void Human14(int t,string dir)
        {
            Verify14(DelegateDepth && Decision231.Local(this,Order.Local(this,"help")).Ok && !DelegateDepth,"manual management");
            int day=Day;
            Advance();
            Verify14(Day==day+1 && CheckRegistration82(t)!=null && !Book82(t).Exempt.Any(),"human must decide");
            Saves.Write(this,Path.Combine(dir,"manual.xml"));
            string stamp=Stamp14(t);
            Verify14(LocalCap82("register",null)!=null && Stamp14(t)==stamp,"refusal changes state");
            var q=CapView82(t).Rows.First(x=>x.Eligible && x.Active);
            Verify14(LocalCap82("ltir",q.Id)==null && LocalCap82("ltir",q.Id)!=null,"once-only approval");
            Verify14(LocalCap82("register",null)==null && CheckRegistration82(t)==null && Day==day+1,"same day filing");
            Console.WriteLine("PASS manual refusal / LTIR once / same-day filing "+Day);
        }

        internal static void Repeat14(string[] args)
        {
            string id=args[0],source=args[1],dir=args[2];
            bool old=args.Length==4 && args[3]=="baseline";
            int Index(string[] list)=>Array.IndexOf(list,id);
            int i=Index(new[]{"N1","N2","N3","VGK","SJS","CGY","Y1091","Y1456"});
            int from=new[]{117,848,87,180,425,1126,1091,1456}[i];
            int target=new[]{122,861,106,182,439,1154,1096,1461}[i];
            string code=new[]{"DAL","CHI","WSH","VGK","SJS","CGY","CHI","CHI"}[i];
            int t=NhlRules82.Team(code);
            var g=Saves.Read(source);
            Verify14(g.Day==from && g.Room==null && g.Offices7.Distinct().Count()==84,"point");
            if(i<=2)Verify14(g.Club==t && g.DelegateDepth && g.Dynamic7==(i==0) &&
                g.BargainingSeed==new[]{74699,186581,295013}[i],"NHL fixture");
            int end=old?target:target+new[]{2,0,1,2,2,1,1,1}[i];
            bool returned=i==0 || i==2;
            int attempts=0;
            while(true)
            {
                g.Trace14(t,g.Day==from || g.Day==target || g.Day==target-1);
                var reason=g.CheckRegistration82(g.Club);
                if(old && returned && g.Day==target)
                {
                    var v=g.Count82(t,g.CapYear82);
                    Verify14(reason!=null && v.Used-v.Limit(g.CapYear82)==(i==0?535333:242083),"baseline gap");
                    Console.WriteLine("PASS reproduced "+id+" "+reason);
                    return;
                }
                Verify14(reason==null && g.PauseDraft84()==null,reason??"draft");
                if(!old && returned && g.Day==target-1)
                {
                    string path=Path.Combine(dir,"before.xml");
                    var notices=g.Inbox.Where(m=>m.Subject.Contains("Возврат из IR / LTIR")).ToArray();
                    foreach(var msg in notices)Console.WriteLine("NOTICE "+msg.Day+" "+msg.Body);
                    string excess=NhlRules82.Usd(i==0?535333:242083);
                    Verify14(notices.Any(m=>m.Day==g.Day && m.Body.Contains("LTIR") && m.Body.Contains(excess)),"advance warning");
                    g=g.Load14(t,path,false);
                    if(i==2)Saves.Read(path).Human14(t,dir);
                }
                if(g.Day==target && old && i==3)
                    Verify14(g.CheckRegistration82(t)==null && g.Main82(t).Count(p=>p.WaiverUntil==g.Day+1)==2 &&
                        !g.MatchesOn(g.Day).Any(m=>m.Home==t || m.Visitors==t),"rest day waiver deferral");
                if(g.Day==target && old && i==4)
                    Verify14(g.Count82(t,g.CapYear82).Active==24 && g.CheckRegistration82(t)!=null,"baseline slots");
                if(g.Day==target && !old)
                {
                    if(returned)
                    {
                        var v=g.Count82(t,g.CapYear82);
                        Verify14(v.Used==(i==0?104535333:104242083) && v.Active==(i==0?20:21) &&
                            v.Relief==(i==0?1750000:3973228) && v.Exception==0 && v.Carry==0,"actual charge");
                        var player=g.Main82(t).Single(p=>g.Book82(t).Exempt.Contains(p.Id));
                        var injury=g.Injuries.Last(a=>a.PlayerId==player.Id && a.ReturnDay==player.ReturnDay);
                        int missed=g.NhlSchedule82(g.SeasonYear).Count(f=>(f.Home==t || f.Away==t) &&
                            f.Day>injury.Day && f.Day<player.ReturnDay);
                        Console.WriteLine("QUALIFY onset={0} return={1} days={2} games={3} cash={4} actual={5}",injury.Day,
                            player.ReturnDay,player.ReturnDay-injury.Day,missed,v.Cash,g.Money(t)/10m);
                        Verify14(player.ReturnDay-injury.Day>=24 && missed>=10,"LTIR basis");
                        Verify14(g.Book82(t).Exempt.Count==1 && g.Book82(t).Filed==g.CapYear82,"single active LTIR");
                        g=g.Load14(t,Path.Combine(dir,"after.xml"),true);
                    }
                    if(i==3 || i==4)Verify14(g.CheckRegistration82(t)==null && g.Count82(t,g.CapYear82).Active<=23,"AI roster");
                    if(i==5)
                    {
                        var v=g.Count82(t,g.CapYear82);
                        int left=23-v.Active;
                        long best=g.Subs82(t).Where(g.Ready88).Select(p=>g.Rate82(p,g.CapYear82).Net-g.Rate82(p,g.CapYear82).Charge(true))
                            .OrderByDescending(x=>x).Take(left).Sum();
                        long Gain(Player p)=>g.Rate82(p,g.CapYear82).Net-g.Rate82(p,g.CapYear82).Charge(true);
                        Verify14(g.CheckRegistration82(t)!=null && g.Main82(t).Count()+g.Subs82(t).Count()==50 &&
                            left==2 && best==2000000 && g.Subs82(t).Max(Gain)<=g.Main82(t).Min(Gain) &&
                            v.Floor+best<NhlRules82.Lower(g.CapYear82),"floor must remain visible even after swaps");
                        Console.WriteLine("CONTROL floor deficit={0} best recalls={1} remaining={2}",NhlRules82.Lower(g.CapYear82)-v.Floor,
                            best,NhlRules82.Lower(g.CapYear82)-v.Floor-best);
                    }
                    if(i>=6)
                    {
                        Verify14(g.Date==new DateTime(i==6?2029:2030,8,1) && g.SeasonYear==g.Date.Year,"year boundary");
                        g=g.Load14(t,Path.Combine(dir,"august.xml"),false);
                    }
                }
                if(g.Day>=target)
                {
                    foreach(var m in g.MatchesOn(g.Day).Where(m=>m.Home==t || m.Visitors==t))
                    {
                        attempts++;
                        Console.WriteLine("GAME {0} {1}/{2} {3}:{4} Forfeit={5}",g.Day,m.Home,m.Visitors,m.Score[0],m.Score[1],m.Forfeit);
                        Verify14(!m.Forfeit && m.Period==3,"club match");
                        if(i==4 || returned)Verify14(m.Squad.Count(q=>q.Goalie && m.TeamAt(q.Side)==t &&
                            !q.Id.StartsWith("ebug88-"))>=2,"regular pair");
                    }
                    if(i==1)
                    {
                        if(old)Saves.Write(g,Path.Combine(dir,"original.xml"));
                        Shootout14.Replay(g,old);
                        if(!old)Shootout14.Replay(g.Load14(t,Path.Combine(dir,"archive.xml"),false),false);
                    }
                }
                if(g.Day>=end)break;
                int prior=g.Day;
                g.Advance();
                Verify14(g.Day==prior+1,"lost day");
            }
            if(!old && (returned || i==3 || i==4))Verify14(attempts>0,"nearest match");
            Console.WriteLine("PASS {0} {1}...{2} matches={3}",id,from,g.Day,attempts);
        }
    }

    internal static class Nhl14
    {
        internal static int Main(string[] args)
        {
            try
            {
                if((args.Length!=3 && (args.Length!=4 || args[3]!="baseline")) || Directory.Exists(args[2]))throw new IOException("Use ID, local slot copy, new output directory");
                Directory.CreateDirectory(args[2]);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.GetFullPath(args[2]));
                if(args[0]=="components")
                {
                    Shootout14.Cases();
                    Shootout14.Detailed(Career.NewOffice31(NhlRules82.Team("DAL"),8293,true));
                    NhlFinance82Checks.Run();
                    Career.NewOffice31(NhlRules82.Team("DAL"),8293,true).IceCheck10();
                    Career.NewOffice31(NhlRules82.Team("DAL"),8293,true).LateCheck10();
                    return 0;
                }
                if(args[0]=="legacy")Shootout14.Legacy(Saves.Read(args[1]));
                else Career.Repeat14(args);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
