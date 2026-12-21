using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace HockeyOffice
{
    public partial class Career
    {
        internal int LowerPlan9(int year)=>FieldFor7(year).Custom?FieldFor7(year).Lower.Count:VhlSource41.Dates.Length;
    }

    // Private, read-only annual observer. The per-player intermediates stay
    // under artifacts. Only group statistics may leave the working copy.
    internal static class Rc9Report
    {
        static readonly string[] leagues={History5.K,History5.V,History5.N};
        static readonly Dictionary<string,StreamWriter> files=new Dictionary<string,StreamWriter>();
        static string root;
        static void Row(string key,params object[] values)
        {
            if(!files.TryGetValue(key,out var w))
                files.Add(key,w=new StreamWriter(Path.Combine(root,key+".csv"),false,Encoding.UTF8));
            w.WriteLine(string.Join(";",values.Select(v=>Convert.ToString(v).Replace(';',',').Replace('\r',' ').Replace('\n',' '))));
        }
        static void Observe(Career c)
        {
            int y=c.SeasonYear-1;
            if(c.Day!=Career.August(y+1) || !c.HasNhl82 || !c.World73 || c.Offices7.Distinct().Count()!=84)
                throw new InvalidDataException("Not a full-world August slot");
            var roster=new HashSet<string>();
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                var lim=c.Limits41(t);
                var floor=c.FloorChecks41.SingleOrDefault(x=>x.Year==y && x.Team==t);
                Row("club",t,Hockey.Clubs[t],c.LeagueName7(t),c.Money(t),a.Debt,a.Unpaid73,c.AnnualWages(t),
                    lim.Cap,c.Cap73(t)*1000000L,lim.Floor,c.Minimum41(t),a.OpeningMillions*1000000L+a.Journal.Sum(x=>x.Net)-c.Money(t),
                    floor?.LegacyDays,floor?.InterimDays,floor?.CapDays,floor?.FinalBase,floor?.Levy,floor?.Closed,
                    a.Journal.Sum(x=>x.Net),a.Journal.Sum(x=>x.Salary),a.Journal.Sum(x=>x.DebtFlow),a.Journal.Where(x=>x.DebtFlow>0).Sum(x=>x.DebtFlow),
                    a.Journal.Sum(x=>x.Rescue73),a.Journal.Sum(x=>x.Bonus),a.Journal.Sum(x=>(long)x.Signing),a.Journal.Sum(x=>x.Interest),
                    a.Journal.Sum(x=>x.Tickets+x.Food+x.Drinks+x.Merch+x.Parking),a.Journal.Sum(x=>x.Founder+x.Region+x.League+x.Partners));
                IEnumerable<Player> group=c.Lower7(t)?c.LowerRoster7(Registry7.VId(t)):
                    c.Players.Where(p=>p.Team==t && !p.InSystem);
                foreach(var p in group.Where(p=>!p.Retired && !p.JuniorRights && !p.Relief))
                {
                    if(!roster.Add(p.Id))Row("double",t,p.Id);
                    Row("active",p.Id,t,c.LeagueName7(t));
                }
            }
            var sub=new HashSet<Player>(c.Reserve82);
            var farm=new HashSet<Player>(c.Farm);
            var junior=new HashSet<Player>(c.Youth41);
            foreach(var p in c.Everyone31().Concat(c.Reserve82).Concat(c.DeferredAgents84).Concat(c.Draft84.Unsigned))
            {
                var values=p.Profile31?.Points;
                Row("pool",p.Id,p.Position,p.AgeIn(y+1),p.Overall,
                    p.Retired?"retired":sub.Contains(p)?"sub":junior.Contains(p)?"youth":farm.Contains(p)?"farm":p.Team<0?"free":"team",
                    p.Team,p.ReturnDay>c.Day?1:0,values?.Length,values==null?0:values.Max()-values.Min(),
                    p.Profile31?.Origin341?.Used100343,p.Profile31?.Origin341?.Lost343);
            }
            Row("world",c.Day,c.Club,c.SeasonYear,c.BargainingSeed,c.Dynamic7,c.EmergencyCalls,c.FarmCalls,c.FarmSends,
                c.WaiversFiled,c.WaiversWon,c.Retirements,c.Graduates.Count,c.StaffMoves,c.HeadMoves,c.OfficialSheets.Count,
                c.FieldFor7().Links.Count(x=>x.Dependent),c.Transactions41.Count,c.Seasons5.Count);
            if(y<2026)return;
            var old=c.FieldFor7(y);
            foreach(int t in c.Khl7().Except(c.Khl7(y)))
            {
                var link=old.Links.FirstOrDefault(x=>x.Affiliate==Registry7.VId(t) && x.Dependent);
                Row("promotion",t,link?.Parent,c.FieldFor7().Links.Any(x=>x.Dependent && x.Affiliate==Registry7.VId(t)));
            }
            var stats=new YearStats5(c,y);
            foreach(var r in stats.Totals.Where(x=>x.Games>0))
                Row("ice",r.Id,r.League,r.Stage,r.Age,r.Games,r.Seconds,r.Role,r.Goals,r.Assists);
            var all=c.SeasonMatches(y).Where(m=>m.Stage>0 && m.Period==3).ToArray();
            foreach(var m in all)
                Row("game",Nhl82.Is(m.Home)?History5.N:History5.K,m.Stage,m.Day,m.Home,m.Visitors,
                    m.Score[0],m.Score[1],m.Shootout?1:0,m.Forfeit?1:0,m.SummaryOnly?0:1);
            foreach(var g in c.VhlGames.Where(g=>g.Year==y))
                Row("game",History5.V,g.Stage+1,g.Day,Registry7.VSlot(g.Home),Registry7.VSlot(g.Away),g.A,g.B,0,g.Forfeit24?1:0,g.Full24?1:0);
            foreach(string l in leagues)
            {
                int planned=l==History5.N?c.NhlSchedule82(y).Length:l==History5.K?c.Schedule(y).Length:
                    c.LowerPlan9(y);
                var saved=c.Seasons5.Where(r=>r.Year==y && r.League==l).ToArray();
                var s=saved.FirstOrDefault();
                int? winner=l==History5.N?c.NhlChampion82(y):l==History5.K?stats.Final?.Champion():
                    c.VhlGames.LastOrDefault(g=>g.Year==y && g.Stage>0)?.Winner;
                if(l==History5.V && winner.HasValue)winner=Registry7.VSlot(winner.Value);
                Row("history",l,planned,saved.Length,s?.Clubs.Count,s?.Score,s?.Champion,winner,s?.Name(s.Champion),
                    c.Seasons5.Count(k=>k.League==l && k.Year>=2026 && k.Year<=y));
            }
            var picks=c.Draft84.Picks.Where(p=>p.Year==y+1 && !string.IsNullOrEmpty(p.PlayerId)).ToArray();
            Row("draft",picks.Length,picks.Select(p=>p.Number).Distinct().Count(),picks.Select(p=>p.PlayerId).Distinct().Count(),
                picks.Count(p=>p.Owner!=p.Original),picks.Count(p=>p.Owner==c.Club),c.Draft84.Unsigned.Count);
            foreach(var b in c.Transactions41.Where(x=>x.Day>Career.August(y) && x.Day<=c.Day)
                    .GroupBy(x=>new{x.Kind,x.Buyer,x.Seller}))
                Row("deals",b.Key.Kind,b.Key.Buyer,b.Key.Seller,b.Count(),b.Sum(x=>(long)x.Fee),b.Sum(x=>(long)x.Signing));
        }

        static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Encoding.UTF8;
            string dest=Path.GetFullPath(args[0]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dest);
            foreach(string raw in args.Skip(1))
            {
                var slot=new FileInfo(raw);
                string id=slot.Directory.Name;
                string series=slot.Directory.Parent.Name;
                root=Path.Combine(dest,series,id,Path.GetFileNameWithoutExtension(raw));
                if(File.Exists(Path.Combine(root,"ready")))continue;
                Directory.CreateDirectory(root);
                try {Observe(Saves.Read(slot.FullName));}
                catch(Exception e){Console.Error.WriteLine(raw+" "+e);return 1;}
                finally {foreach(var w in files.Values)w.Dispose();files.Clear();}
                File.WriteAllText(Path.Combine(root,"ready"),slot.Length.ToString());
                Console.WriteLine(series+"/"+id+"/"+slot.Name);
            }
            return 0;
        }
    }
}
