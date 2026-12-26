using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using HockeyOffice;

// Compile this caller against each delivered Windows executable. All probes are
// independent and run on copies. A direct review is not an Advance() observation.
static class ProbeStaff18
{
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static object Field(object o,string key)=>o.GetType().GetField(key,Flags)?.GetValue(o);
    static object Call(Career c,string name,params object[] args)=>
        typeof(Career).GetMethods(Flags).Single(m=>m.Name==name && m.GetParameters().Length==args.Length).Invoke(c,args);
    static string Key(string n)=>n.ToLowerInvariant().Replace('ё','е').Replace(" ","").Replace("-","").Replace("’","").Replace("'","");

    static void Audit(Career c,int t,object snapshot,string id)
    {
        var raw=((IEnumerable<StaffCandidate>)typeof(Career).GetProperty("PeopleMarket",Flags).GetValue(c))
            .Where(p=>p.Role==0).ToArray();
        var heads=raw.GroupBy(x=>Key(x.Name)).Select(g=>g.First()).ToArray();
        var occupied=new HashSet<string>(c.StaffDeals.Select(x=>Key(x.Name)));
        var legacy=raw.Where(p=>(p.Origin==null || (string)Call(c,"MarketOrigin",p)=="Свободен")
            && !c.StaffDeals.Any(d=>d.Name==p.Name)).ToArray();
        var open=heads.Where(p=>!occupied.Contains(Key(p.Name))).ToArray();
        decimal Price(StaffCandidate p)=>(decimal)Call(c,"Request23",p,null,t)+(int)Call(c,"Fee23",p,null,t);
        bool Pay(decimal amount)=>(bool)Call(c,"CanPayStaff62",snapshot,amount);
        var cash=Field(snapshot,"Cash17");
        var plan=c.Offices62.Single(x=>x.Team==t);
        Console.WriteLine($"IN {id} t={t} d={c.Day} g={Field(snapshot,"Games")} coach={c.HeadName(t)} managed={Call(c,"Managed",t)} course={plan.Course} v={plan.Board17.Version} low35={Field(cash,"Low")} danger={Field(cash,"Danger")} pay1={Pay(1)} raw={raw.Length} unique={heads.Length} jobs={c.StaffDeals.Count(d=>d.Role==0)} open={open.Length} legacy={legacy.Length} min={legacy.Select(Price).DefaultIfEmpty().Min()} pass={legacy.Count(p=>Pay(Price(p)))}");
        if(c.Day==0)
        {
            foreach(var g in raw.GroupBy(x=>Key(x.Name)).Where(g=>g.Count()>1))
                Console.WriteLine("DUP "+string.Join("/",g.Select(p=>p.Name+"-"+p.Native+"-"+p.Price)));
            Console.WriteLine("OUT "+string.Join("/",open.Select(p=>p.Name+"-"+p.Origin)));
        }
        Console.WriteLine("STAFF "+string.Join("/",c.StaffDeals.Where(d=>d.Club==t && d.Role<=2)
            .Select(d=>d.Role+"-"+d.Name+"-"+d.Until+"-"+d.Salary)));
    }

    [STAThread]
    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        var home=Directory.CreateDirectory(Path.Combine(Path.GetFullPath(args[1]),Guid.NewGuid().ToString("N"))).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        try
        {
            foreach(string line in File.ReadAllLines(args[0]).Where(l=>l.Length>0))
            {
                var parts=line.Split(' ');
                string file=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])),parts[0]+"-"+parts[1]+".xml");
                int t=int.Parse(parts[2]),n=int.Parse(parts[3]);
                var c=Saves.Read(file);
                if(c.Day!=int.Parse(parts[1]))throw new InvalidDataException("day");
                var a=c.Offices62.Single(x=>x.Team==t);
                int start=a.History17.Count;
                var snapshot=Call(c,"SnapshotFor62",t,null);
                Audit(c,t,snapshot,parts[0]);
                var timer=Stopwatch.StartNew();
                if(n==0)Call(c,"HeadReview62",snapshot,true);
                else for(int i=1;i<=n;i++)
                {
                    c.Advance();
                    if(c.Day!=int.Parse(parts[1])+i)throw new InvalidDataException("Advance");
                }
                timer.Stop();
                foreach(var e in a.History17.Skip(start))
                    Console.WriteLine($"EVENT {e.Day} {e.Trigger} {e.Coach} {e.Amount} {e.Reason} {e.Action}");
                Console.WriteLine($"END {line} {c.Day} {a.Course} {c.HeadName(t)} interim={a.Board17.Interim!=null} events={a.History17.Count-start} ms={timer.ElapsedMilliseconds}");
                if(args.Length>2 && n>0)Saves.Write(c,Path.Combine(home,parts[0]+"-"+parts[1]+"-"+t+".xml"));
            }
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
