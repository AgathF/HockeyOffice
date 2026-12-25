using System;
using System.IO;
using System.Linq;
using System.Globalization;
namespace HockeyOffice
{
    internal static class Opening17
    {
        [STAThread] static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            int seed=int.Parse(args[0]);
            string dir=Directory.CreateDirectory(Path.GetFullPath(args[1])).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            var timer=System.Diagnostics.Stopwatch.StartNew();
            var c=Career.NewOffice31(0,seed,true,false);
            int start=c.Transactions41.Count;
            for(int i=0;i<21;i++)
            {
                if(args.Length>2 && i==4) Saves.Write(c,Path.Combine(dir,"legacy.xml"));
                c.Advance();
                while(c.Decisions62.Count>0)Console.WriteLine(c.Decisions62.Dequeue());
            }
            c.Validate65();
            foreach(var d in c.Transactions41.Skip(start).Where(x=>x.Buyer>=1 && x.Buyer<=21))
            {
                if(d.After>c.Cap73(d.Buyer)*1000000L && d.After>=d.Before ||
                    d.Seller>=1 && d.Seller<=21 && d.SellerAfter>c.Cap73(d.Seller)*1000000L && d.SellerAfter>=d.SellerBefore)
                    throw new InvalidDataException("Payroll ceiling "+d.Id);
                Console.WriteLine("D|"+d.Day+"|"+d.Buyer+"|"+d.Kind+"|"+d.Player+"|"+d.Other+"|"+d.Fee+"|"+d.Wage);
            }
            foreach(var o in c.Offices62.Where(x=>x.Team>=1 && x.Team<=21).OrderBy(x=>x.Team))
                Console.WriteLine("O|"+o.Team+"|"+Hockey.Clubs[o.Team]+"|"+o.Course+"|"+
                    string.Join(",",o.Manager.Youth,o.Manager.Risk,o.Manager.Patience,o.Manager.Thrift,o.Manager.Veterans,
                        o.Manager.Stars,o.Manager.Activity,o.Manager.Loyalty,o.Manager.Trade,o.Manager.Tolerance,o.Manager.Term));
            Console.WriteLine("TIME "+c.Date+" "+timer.Elapsed.TotalSeconds);
        }
    }
}
