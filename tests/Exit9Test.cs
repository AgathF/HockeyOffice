using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Exit9Test
    {
        internal static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
        }
        [STAThread] static int Main(string[] args)
        {
            try
            {
                string home=Directory.CreateDirectory("artifacts/exit9-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                var game=Career.New(0,5126,true);
                game.AuditExit9();
                if(args.Length>0)
                {
                    var path=Path.Combine(home,"legacy.xml");
                    File.Copy(args[0],path);
                    var old=Saves.Read(path);
                    old.SearchDay9();
                    Require(old.Players.Any(p=>p.Search9>0 && p.SearchStop9>=old.Day),"migration");
                    var migrated=Path.Combine(home,"migrated.xml");
                    Saves.Write(old,migrated);
                    var c=Saves.Read(migrated);
                    c.Day+=170;
                    c.SearchDay9();
                    c.ValidateExits9();
                    Require(c.Outside9.Count>0,"old external pool");
                    var outside=Path.Combine(home,"outside.xml");
                    Saves.Write(c,outside);
                    var copy=Saves.Read(outside);
                    copy.ValidateExits9();
                    string Result(Career g)
                    {
                        g.Day+=425;
                        g.SearchDay9();
                        return string.Join(",",g.Exits9.Select(x=>x.Id))+"/"+string.Join(",",g.Players.Where(x=>x.Returns9>0).Select(x=>x.Id));
                    }
                    Require(Result(c)==Result(copy),"same outcome through save");
                    Console.WriteLine("PASS old slot copy, external pool, retirement and replay");
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal void AuditExit9()
        {
            var old=Farm.First(p=>p.JuniorRights && p.Id.StartsWith("academy-"));
            Farm.Remove(old);
            old.JuniorRights=false;old.Team=-1;old.AffiliateId=0;
            Players.Add(old);
            ContinueGenerated(old,21);
            int stop=old.SearchStop9;
            ContinueGenerated(old,21);
            Exit9Test.Require(stop>Day && old.SearchStop9==stop && !old.Retired && !Farm.Contains(old),"end of contract");
            SeasonYear=2027;Day=August(SeasonYear);
            FarmYear();AcademyYear41();PrepareDraft84(2028);
            var all=Players.Where(p=>p.Search9>0 && p.JuniorClub41>0).ToArray();
            Exit9Test.Require(all.Length>10 && all.All(p=>p.Team<0 && !Youth41.Contains(p)),"independent");
            SearchDay9();
            var free=all.Where(p=>!Committed9(p)).ToArray();
            var hold=free[0];hold.Holder9=1;
            var bid=free[1];var stale=free[2];
            Day+=170;
            AgentOffers.Add(new AgentOffer{PlayerId=bid.Id,Club=0,Due=Day+1});
            AgentOffers.Add(new AgentOffer{PlayerId=stale.Id,Club=1,Due=Day-1});
            SearchDay9();
            ValidateExits9();
            Exit9Test.Require(Players.Contains(hold) && Players.Contains(bid) && AgentOffers.All(o=>o.PlayerId!=stale.Id),"rights and pending vs stale");
            var gone=Outside9.ToArray();
            Exit9Test.Require(gone.Length>0 && gone.All(p=>!p.Retired && FindPro(p.Id)==null),"outside is not retirement");
            var minutes=gone.ToDictionary(p=>p.Id,p=>p.MinutesCredit);
            var training=gone.ToDictionary(p=>p.Id,p=>p.PracticeProgress);
            int moves=Transactions41.Count;
            SearchDay9();
            Exit9Test.Require(Transactions41.Count==moves,"daily replay");
            hold.Holder9=0;
            SeasonYear++;
            Day=August(SeasonYear)+260;
            SearchDay9();
            int returned=gone.Count(p=>p.Returns9>0);
            Exit9Test.Require(returned>0 && gone.Any(p=>p.Retired) && gone.All(p=>p.MinutesCredit==minutes[p.Id]) &&
                gone.Any(p=>p.PracticeProgress!=training[p.Id]),"return, training, no ice credit");
            Day+=200;
            SearchDay9();
            ValidateExits9();
            Exit9Test.Require(gone.All(p=>p.Retired && Transactions41.Count(d=>d.Player==p.Id && d.Kind=="завершение карьеры")==1),"single retirement");
            int count=Retirements;
            RetirePro(gone[0]);
            Exit9Test.Require(Retirements==count,"idempotence");
            Console.WriteLine("PASS independent={0} unencumbered={1} outside={2} came back={3} compact={4}",all.Length,free.Length,gone.Length,returned,Exits9.Count);
        }
    }
}
