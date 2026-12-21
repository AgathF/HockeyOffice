using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Threading;
using System.Collections.Generic;

namespace HockeyOffice
{
    // One terminal RC9 slot per career. Never advance or overwrite a source.
    internal static class Rc10Audit
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory(args[0]).FullName);
            foreach(string path in args.Skip(1))
            {
                var c=Saves.Read(path);
                int y=c.SeasonYear;
                var a=c.Accounts[0];
                Console.WriteLine("SKA;{0};{1};{2};{3};{4};{5};{6};{7};{8};{9};{10}",c.BargainingSeed,y,c.Club,a.Retail6.DelegateDeals,
                    a.Retail6.AutoStock,a.Journal.Sum(x=>x.Partners),a.Journal.Sum(x=>x.Merch),a.Unpaid73,
                    a.Accrued73-a.Paid73-a.Accrued-a.Unpaid73,c.Money(0),a.Journal.Sum(x=>x.Detail6?.StockPaid??0));
                var players=c.Everyone31().Concat(c.Reserve82).Concat(c.Draft84.Unsigned).ToDictionary(p=>p.Id);
                var sheet=c.Transactions41.Where(x=>x.Kind=="переход" && Nhl82.Is(x.Buyer) && x.Seller>=0 && !Nhl82.Is(x.Seller)).ToList();
                foreach(var d in sheet)
                {
                    players.TryGetValue(d.Player,out var p);
                    Console.WriteLine("INT;{0};{1};{2};{3};{4};{5};{6};{7}",c.BargainingSeed,d.Day,d.Player,d.Public5?.FromLeague,
                        p?.AgeIn(d.Public5?.Year??y),p?.Position,d.Fee,d.Wage);
                }
                foreach(var group in c.Draft84.Picks.Where(k=>k.Year<y && k.Year>=2027).GroupBy(k=>k.Year))
                {
                    var all=group.Select(k=>k.PlayerId).ToArray();
                    var signed=all.Where(id=>c.Draft84.Find(id)?.Entry>0).ToArray();
                    Console.WriteLine("DR;{0};{1};{2};{3};{4};{5};{6};{7}",c.BargainingSeed,group.Key,all.Length,signed.Length,
                        all.Count(id=>players.TryGetValue(id,out var p) && p.Position=="Вратарь"),
                        signed.Count(id=>c.Reserve82.Any(p=>p.Id==id)),signed.Count(id=>c.Players.Any(p=>p.Id==id && Nhl82.Is(p.Team))),
                        signed.Count(id=>players.TryGetValue(id,out var p) && p.AppearanceDays.Count>0));
                }
            }
        }
    }
}
