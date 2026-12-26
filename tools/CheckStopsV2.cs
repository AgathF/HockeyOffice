using System;
using System.IO;
using System.Linq;
using HockeyOffice;

// Standalone caller compiled against the Windows ZIP. No test hooks in the game.
internal static class CheckStopsV2
{
    static int[] Paused(Career c)
    {
        return c.Leagues.Seasons.Last(x=>x.Year==c.SeasonYear).Paused16;
    }
    static bool Deal(Decision41 d)
    {
        return d.Kind=="обмен" || d.Kind=="переход" || d.Kind=="свободный агент" || d.Kind=="продление" || d.Kind=="покупка";
    }
    static long Body(FundBook16 f)
    {
        return f.Requests.Sum(r=>r.Parts.Sum(p=>p.Amount-p.Paid));
    }
    static string Stamp(Career c)
    {
        var f=c.Fund16;
        return c.Day+"|"+f.Journal.Count+"|"+f.Journal.Sum(x=>x.Amount)+"|"+Body(f)+"|"+
            string.Join(",",f.Requests.Select(r=>r.Team+"/"+r.Year+"/"+r.Approved+"/"+r.Reserved+"/"+r.Issued))+"|"+
            string.Join(",",c.Accounts.Select((a,i)=>i+"/"+c.Cash[i]+"/"+a.Remainder+"/"+a.Debt+"/"+a.Accrued+"/"+a.Unpaid73+"/"+a.Journal.Count))+"|"+
            string.Join(",",c.Transactions41.Select(d=>d.Id+"/"+d.Kind+"/"+d.Player+"/"+d.Other+"/"+d.Wage+"/"+d.Fee))+"|"+
            string.Join(",",c.Players.OrderBy(p=>p.Id,StringComparer.Ordinal).Select(p=>p.Id+"/"+p.Team+"/"+p.Wage+"/"+p.ContractEnd41+"/"+p.NextTerm41+"/"+p.ListedUntil42))+"|"+
            string.Join(",",c.StaffDeals.OrderBy(d=>d.Name,StringComparer.Ordinal).Select(d=>d.Club+"/"+d.Name+"/"+d.Role+"/"+d.Salary+"/"+d.Until))+"|"+
            string.Join(",",c.Offices62.OrderBy(a=>a.Team).Select(a=>a.Team+"/"+a.Course+"/"+a.Board17.Sequence+"/"+a.Board17.Decision));
    }
    static void Check(Career c,int first)
    {
        var paused=Paused(c);
        if(c.Players.Any(p=>p.ListedUntil42>c.Day && (paused.Contains(p.Team) || paused.Contains(p.ListedBy42))) ||
           c.Transactions41.Skip(first).Any(d=>Deal(d) && (paused.Contains(d.Seller) || paused.Contains(d.Buyer))) ||
           c.AgentOffers.Any(o=>paused.Contains(o.Club)) ||
           c.InternationalBids85.Any(o=>paused.Contains(o.Buyer) || paused.Contains(o.Seller)) ||
           c.LeagueBids24.Any(o=>paused.Contains(o.Buyer) || paused.Contains(o.Seller)))
            throw new InvalidDataException("Suspended seller or buyer on day "+c.Day);
        var f=c.Fund16;
        if(f.Journal.Count(x=>x.Source=="seed")!=1 || f.Journal.Sum(x=>x.Amount)<f.Requests.Sum(x=>x.Reserved) ||
           Body(f)!=f.Requests.Sum(r=>r.Issued)-f.Journal.Where(x=>x.Source=="return16").Sum(x=>x.Amount))
            throw new InvalidDataException("Fund mismatch");
        typeof(Career).GetMethod("Validate65",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
            .Invoke(c,null);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            string root=Path.GetDirectoryName(Path.GetFullPath(args[0]));
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"profile"));
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            var career=Saves.Read(args[0]);
            int end=int.Parse(args[1]), from=career.Day, first=career.Transactions41.Count;
            var owed=career.Accounts.Select(a=>a.Unpaid73).ToArray();
            if(career.Format84!=6 || career.Room!=null || from!=(end==735?730:731))throw new InvalidDataException("Input");
            for(int i=from+1;i<end;i++)
            {
                career.Advance();
                Check(career,first);
                if(career.Day!=i)throw new InvalidDataException("Date did not advance");
            }
            string file=Path.Combine(root,"after.xml");
            Saves.Write(career,file);
            var loaded=Saves.Read(file);
            if(Stamp(career)!=Stamp(loaded))throw new InvalidDataException("Save/load state");
            career.Advance();
            loaded.Advance();
            Check(career,first);Check(loaded,first);
            if(career.Day!=end || loaded.Day!=end || Stamp(career)!=Stamp(loaded))
                throw new InvalidDataException("Day, obligations or decisions differ");
            var inactive=Paused(career);
            foreach(int t in inactive)
            {
                var a=career.Accounts[t];
                if(owed[t]+a.Journal.Where(e=>e.Day>from).Sum(e=>e.Due73-e.Salary)!=a.Unpaid73)
                    throw new InvalidDataException("Wage ledger "+t);
            }
            var fund=career.Fund16;
            Console.WriteLine("paused={0}, owed={1}, deals={2}, openAds={3}, fund={4}, held={5}, body={6}",
                inactive.Length,inactive.Sum(t=>career.Accounts[t].Unpaid73),career.Transactions41.Skip(first).Count(Deal),
                career.Players.Count(p=>p.ListedUntil42>career.Day),fund.Journal.Sum(e=>e.Amount),fund.Requests.Sum(r=>r.Reserved),Body(fund));
            Console.WriteLine("PASS Windows ZIP {0} {1} -> {2} save/reload",Path.GetFileName(root),from,end);
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
