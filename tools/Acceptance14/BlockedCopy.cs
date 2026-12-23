// Separate one-day diagnostic on a copy, excluded from the series. Compile against
// the shipping Windows binary. Never grant a bypass, write a slot or issue a trade.
using System;
using System.Linq;
using System.Reflection;
using System.Globalization;
using HockeyOffice;
internal static class BlockedCopy
{
    static string Command(Career c,string method,params object[] args)
    {
        return (string)typeof(Career).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(c,args);
    }
    static void Positions(Career c)
    {
        var roster=c.Players.Where(p=>p.Team==c.Club && !p.Retired && p.ReturnDay<=c.Day && p.WaiverUntil==0);
        var reserves=c.Reserve82.Where(p=>p.Team==c.Club && !p.Retired && p.ReturnDay<=c.Day && p.WaiverUntil==0);
        Console.WriteLine("day={0} club={1} assisted={2} main={3} healthyF={4} reserveF={5}",
            c.Day,c.Club,c.DelegateDepth,roster.Count(),roster.Count(p=>p.Position=="Нападающий"),
            reserves.Count(p=>p.Position=="Нападающий"));
    }
    [STAThread]
    static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        var c=Saves.Read(args[0]);
        int start=c.Day;
        if(!c.DelegateDepth||c.PendingFixtures||c.Day!=int.Parse(args[1])||c.Club!=int.Parse(args[2]))return 2;
        Positions(c);
        string reason=Command(c,"CheckRegistration82",c.Club);
        Console.WriteLine("before="+reason);
        if(String.IsNullOrEmpty(reason))return 3;
        // Exact Office -> Decision231.Local action confirmed by the manager in this diagnostic only.
        string response=Command(c,"LocalCap82","auto",null);
        Console.WriteLine("advisor="+(response??"OK"));
        Positions(c);
        reason=Command(c,"CheckRegistration82",c.Club);
        Console.WriteLine("after="+(reason??"OK"));
        if(reason!=null || response!=null || c.Day!=start)return 4;
        c.Advance();
        Positions(c);
        if(c.Day!=start+1||c.PendingFixtures)return 5;
        Console.WriteLine("PASS "+c.Date.ToString("yyyy-MM-dd"));
        return 0;
    }
}
