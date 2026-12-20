using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Rc5Country
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            var home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(home))throw new InvalidOperationException("Run the isolated RC5 study.");
            int chi=NhlRules82.Team("CHI");
            var members=CoopChecks.People(3);
            members[0].Club=0;
            members[1].Club=chi;
            members[2].Club=Registry7.Lower.First();
            using(var session=Session.Create(Path.Combine(home,"country.hcoop"),3,false,members,4204))
            {
                var c=session.Model;
                var all=c.Players.Concat(c.Reserve82).GroupBy(p=>p.Id).Select(x=>x.First()).ToArray();
                var nhl=all.Where(p=>Nhl82.Is(p.Team)).ToArray();
                var y=c.SeasonYear;
                Check(nhl.Length>600 && nhl.All(p=>!ForeignQuota.CountsFor(p.Team,p,y)),"no NHL quota for "+nhl.Length+" players");
                var json=Wire.Json();
                foreach(var code in new[]{"RUS","BLR","CAN","USA"})
                {
                    var set=nhl.Where(p=>p.NhlCountry82==code).ToArray();
                    var example=set.First();
                    var card=c.View31(example);
                    Check(card.CountryNote.Contains("НХЛ без лимита") &&
                          json.Deserialize<CardInfo>(json.Serialize(card)).CountryNote==card.CountryNote,
                          code+" "+set.Length+" / "+example.Name+" / "+card.CountryNote);
                    if(code=="RUS" || code=="BLR")
                        Check(set.All(p=>!ForeignQuota.CountsFor(0,p,y)),code+" exempt in Russian club");
                }
                var keeper=nhl.First(p=>p.Position=="Вратарь" && p.NhlCountry82=="CAN");
                Check(!ForeignQuota.CountsFor(chi,keeper,y) && ForeignQuota.CountsFor(0,keeper,y)
                    && !ForeignQuota.CountsFor(8,keeper,y),"receiving club decides quota");
                Check(c.Registration73(members[2].Club,keeper)?.Contains("легионер")==true ||
                    c.RosterLimits24(members[2].Club,new Player[0],new[]{keeper})?.Contains("легионер")==true,"VHL import goalie refused");
                Check(!c.IsForeign(new Player{Id="sim100085",NhlCountry82="KAZ"}),"verified KAZ exemption");
                Check(!c.IsForeign(new Player{Id="test-KZ",NhlCountry82="KAZ",EligibleNation85="KAZ"})
                    && c.IsForeign(new Player{Id="test-KZ",NhlCountry82="KAZ",EligibleNation85="CAN"}),"EAEU eligibility");
                Check(!c.IsForeign(new Player{Id="test-dual",NhlCountry82="USA",RussianCitizen85=true}),"Russian dual citizen");
                Check(c.IsForeign(new Player{Id="test-UA",NhlCountry82="UKR"}),"no blanket regional exemption");
                Check(!c.IsForeign(new Player{Id="test-RU",NhlCountry82=" rus "}),"normalized country");
                Check(!ForeignQuota.Profile(new Player{Id="missing",Team=-1},y).Contains("Россия"),"unknown country remains unknown");
                Check(c.IsForeign(new Player{Id="sim100065"}) && !ForeignQuota.CountsFor(0,new Player{Id="sim100065"},2027),"dated exemption");
                foreach(var group in all.Where(p=>p.Team>=0).GroupBy(p=>Nhl82.Is(p.Team)?"NHL":c.Lower7(p.Team)?"VHL":"KHL"))
                    Console.WriteLine(group.Key+" country known "+group.Count(p=>ForeignQuota.Country(p)!="")+"/"+group.Count());
            }
            return 0;
        }
    }
}
