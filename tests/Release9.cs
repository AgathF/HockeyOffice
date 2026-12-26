using System;
using System.IO;
using System.Linq;
namespace HockeyOffice
{
    public static partial class Saves
    {
        internal static Career Original9(string name)
        {
            using(var file=File.OpenRead(name))return Read41(file);
        }
    }

    internal static class Release9
    {
        internal static void Check(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
        static string[] Skills(Career c)
        {
            return c.Everyone31().Concat(c.Reserve82).Concat(c.DeferredAgents84).Concat(c.Draft84.Unsigned)
                .OrderBy(x=>x.Id,StringComparer.Ordinal).Select(p=>string.Join("|",p.Id,p.PracticeProgress.ToString("R"),
                    p.MinutesCredit.ToString("R"),p.Profile31==null?"-":Convert.ToBase64String(p.Profile31.Points),
                    p.Profile31?.Origin341?.Used100343,p.Profile31?.Origin341?.Lost343)).ToArray();
        }
        static void Old(string source,string root)
        {
            foreach(string item in new[]{"opening","july","after"})
            {
                string original=Path.Combine(source,item+".xml"),path=Path.Combine(root,item+".xml");
                File.Copy(original,path);
                var raw=Saves.Original9(path);
                var skills=Skills(raw);
                var c=Saves.Read(path);
                Check(raw.Migration9==0 && c.Migration9==2 && c.Day==raw.Day && Skills(c).SequenceEqual(skills),"import "+item);
                int n=c.Players.Count;
                c.Migrate9(path);
                Check(!c.Youth41.Any(x=>x.AgeIn(c.SeasonYear)>20)&&n==c.Players.Count && Skills(c).SequenceEqual(skills),"idempotence");
                Saves.Write(c,path);
                var loaded=Saves.Read(path);
                Check(loaded.Players.Count==n && Skills(loaded).SequenceEqual(skills),"second load");
                Saves.Write(loaded,path);
                Check(File.ReadAllBytes(original).SequenceEqual(File.ReadAllBytes(path+".pre-g9.bak")),"preserved backup");
                Console.WriteLine("PASS "+item+" profiles="+skills.Length+" day="+c.Day+" learned skills and backup");
                if(item=="july")loaded.AuditYear9(true);
            }
        }
        [STAThread] static int Main(string[] args)
        {
            var root=Directory.CreateDirectory("artifacts/qa9-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try {
                var c=Career.New(0,5126,true);
                c.AuditYear9(false);
                c=Career.New(0,5126,true);
                Check(c.Offices7.Count()==84 && c.Youth41.Select(x=>x.JuniorClub41).Distinct().Count()==34,"opening");
                var jp=new Player{BirthYear=2006,BirthMD9=531};
                Check(!c.AgeMhl9(jp),"31 May");
                jp.BirthMD9=601;
                Check(c.AgeMhl9(jp),"1 June");
                jp.BirthYear=2010;jp.Medical9=jp.School9=true;jp.JuniorDeal9=JuniorDeal9.School;
                Check(!c.AgeMhl9(jp),"unapproved");
                jp.Commission9=true;
                Check(c.AgeMhl9(jp),"approved");
                var p=c.Youth41.First(q=>q.Team==0 && q.AgeIn(2026)==17 && q.Registered9 && c.YouthDepth9(q));
                var mates=c.Youth41.Where(q=>q!=p && q.JuniorClub41==p.JuniorClub41 &&
                    q.Position==p.Position && q.Registered9).ToArray();
                var originalDeal=p.JuniorDeal9;
                p.JuniorDeal9=JuniorDeal9.ThreeWay;
                foreach(var q in mates)q.Registered9=false;
                Check(!Decision231.Local(c,Order.Local(c,"callMhl",p.Id)).Ok && c.Youth41.Contains(p),"last available player");
                foreach(var q in mates)q.Registered9=true;
                p.JuniorDeal9=originalDeal;
                p.BirthMD9=1226;
                Check(p.Age9(new DateTime(2026,9,1))<17 && c.KhlAge9(0,p),"December");
                p.Medical9=false;
                Check(!c.KhlAge9(9,p),"foreign");
                p.Medical9=true;
                Check(c.KhlAge9(9,p),"foreign medical");
                p.JuniorDeal9=JuniorDeal9.YouthOnly;
                Check(!Decision231.Local(c,Order.Local(c,"callMhl",p.Id)).Ok,"one-way");
                p.JuniorDeal9=JuniorDeal9.ThreeWay;
                var order=Order.Local(c,"callMhl",p.Id);
                var result=Decision231.Local(c,order);
                Check(result.Ok,result.Text);
                Check(!Decision231.Local(c,order).Ok && !c.Youth41.Contains(p) && c.Players.Contains(p),"repeat");
                Check(!Decision231.Local(c,Order.Local(c,"returnMhl",p.Id)).Ok,"same day");
                var slot=Path.Combine(root,"call.xml");
                Saves.Write(c,slot);
                c=Saves.Read(slot);
                p=c.Players.Single(x=>x.Id==p.Id);
                c.Advance();
                var back=Decision231.Local(c,Order.Local(c,"returnMhl",p.Id));
                Check(back.Ok && c.Youth41.Contains(p) && !c.Players.Contains(p),back.Text);
                Console.WriteLine("PASS 84 / 34, boundaries, registered two-way call, repeat, save, return");
                if(args.Length>0)Old(args[0],root);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
    public partial class Career
    {
        internal void AuditYear9(bool calendar)
        {
            var ids=Youth41.Where(p=>p.AgeIn(2027)>20).Select(p=>p.Id).ToArray();
            if(calendar)Advance();
            else{SeasonYear=2027;Day=August(2027);FarmYear();AcademyYear41();}
            var all=Everyone31().ToLookup(x=>x.Id);
            Release9.Check(SeasonYear==2027 && ids.All(id=>all[id].Count()==1),"destinations");
            Release9.Check(!Youth41.Any(x=>x.AgeIn(SeasonYear)>20 || x.Registered9&&!AgeMhl9(x)),"ineligible");
            Release9.Check(Youth41.Where(p=>p.Registered9).GroupBy(p=>p.JuniorClub41).All(g=>g.Count()<=35 && g.Count(p=>p.AgeIn(SeasonYear)==20)<=5),"limits");
            Console.WriteLine("PASS calendar="+calendar+" year "+SeasonYear+" graduates="+ids.Length+" free="+Players.Count(q=>ids.Contains(q.Id)&&q.Team<0)+" overage=0");
            if(calendar)return;
            int school=Youth41.First(p=>p.Team==0).JuniorClub41;
            foreach(var p in Youth41.Where(q=>q.JuniorClub41==school && Keeper42(q)))
            {
                p.BirthYear=2010;p.JuniorEnd9=2028;
            }
            SeasonYear=2028;Day=August(2028);FarmYear();AcademyYear41();
            Release9.Check(Youth41.Count(q=>q.JuniorClub41==school && Keeper42(q) && YouthAllowed9(q))==3,"expired goalies");
            var roster=Youth41.Select(q=>q.Id).ToArray();
            Replenish41();RegisterYouth9();
            Release9.Check(roster.SequenceEqual(Youth41.Select(q=>q.Id)) && roster.Distinct().Count()==roster.Length,"repeat intake");
            Console.WriteLine("PASS expired goalies and single intake");
        }
    }
}
