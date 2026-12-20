using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Rc6Quota
    {
        static void Check(bool valid,string reason)
        {
            if(!valid)throw new InvalidDataException(reason);
            Console.WriteLine("PASS "+reason);
        }

        static void Facts(Career c)
        {
            var rows=LeagueData.ReadRows("CountryFacts64.csv");
            Check(rows.Length>0 && rows.All(r=>r.Length==10 && r[6]!="" &&
                ForeignQuota.Evidence64(new Player{Id=r[0]})==r[5] &&
                ForeignQuota.Conflict64(new Player{Id=r[0]})==(r[8]=="1")),
                "opening rows and conflict flags read from executable · "+rows.Length);
            foreach(var id in new[]{"aim","ata"})
            {
                var player=c.Players.Single(p=>p.Id==id);
                Check(ForeignQuota.DisplayCountry(player)=="Россия" &&
                    ForeignQuota.Evidence64(player)=="citizen" && !c.CountsAt64(0,player),
                    id+" · "+c.View31(player).CountryNote);
            }
            var alex=c.Players.Single(p=>p.Id=="sim100421");
            var alias=new Player{Id="nhl8481543"};
            Check(ForeignQuota.Conflict64(alex) && ForeignQuota.Conflict64(alias) &&
                !c.CountsAt64(0,alex) && !c.CountsAt64(0,alias) &&
                c.CountryCard64(alex).Contains("Россия") && c.CountryCard64(alex).Contains("Германия"),
                "crosswalk and biographical conflict · "+c.CountryCard64(alex));
            var dual=c.Players.Single(p=>p.Id=="sim100357");
            Check(ForeignQuota.DisplayCountry(dual)=="Россия / Канада" &&
                !c.CountsAt64(0,dual) && c.CountsAt64(Registry7.Lower.First(),dual),
                "documented dual · "+dual.Name+" · "+c.MarketCountry64(dual,0));
            var hints=c.Players.Where(p=>ForeignQuota.Evidence64(p)=="bio" && p.Team>=0 &&
                p.Team<Registry7.First && string.IsNullOrEmpty(p.NhlCountry82)).ToArray();
            if(hints.Length>0)Check(hints.Any(p=>c.MarketCountry64(p,0).Contains("статус не подтверждён") &&
                !c.CountsAt64(0,p)),"a biography does not register a player");
        }

        static void Rules(Career c,int v,int nhl)
        {
            var unknown=new Player{Id="rc6-unknown",Position="Вратарь",Team=-1};
            Check(!c.CountsAt64(0,unknown) && c.MarketCountry64(unknown,0).Contains("статус не подтверждён") &&
                !c.MarketCountry64(unknown,0).Contains("Россия"),"unknown country and registration");
            var dual=new Player{Id="rc6-dual",Citizenships64="CAN|RUS",EligibleNation85="CAN",Position="Вратарь",Team=nhl};
            Check(!c.CountsAt64(nhl,dual) && !c.CountsAt64(0,dual) && c.CountsAt64(v,dual) &&
                c.RosterLimits24(v,new Player[0],new[]{dual},true)?.Contains("вратарь-легионер")==true,
                "same player, NHL → KHL / VHL loan · "+c.MarketCountry64(dual,v));
            dual.EligibleNation85="RUS";
            Check(!c.CountsAt64(v,dual),"VHL sports eligibility for Russia");
            var foreign=new Player{Id="rc6-can",Team=0,Position="Нападающий",NhlCountry82="CAN",EligibleNation85="CAN"};
            Check(c.Registration73(v,foreign,loan:true)?.Contains("Командированные")==true &&
                !ForeignQuota.CountsFor(8,foreign,2026,false) && ForeignQuota.CountsFor(8,foreign,2026,true),
                "KHL assignment sheet and foreign VHL destination");
            Check(ForeignQuota.Key(new Player{Id="sim100426"})=="sim100280" &&
                !c.CountsAt64(0,new Player{Id="sim100280",NhlCountry82="KAZ"}),"legacy alias preserves the exemption");
            var ex=new Player{Id="sim100065",NhlCountry82="CAN"};
            Check(ForeignQuota.CountsFor(0,ex,2026) && !ForeignQuota.CountsFor(0,ex,2027) &&
                !c.CountsAt64(0,new Player{Id="sim100085"}) &&
                !c.CountsAt64(0,new Player{Id="rc6-ee",Citizenships64="KAZ",EligibleNation85="KAZ"}) &&
                c.CountsAt64(0,new Player{Id="rc6-ee",Citizenships64="KAZ",EligibleNation85="CAN"}) &&
                c.CountsAt64(0,new Player{Id="rc6-ua",NhlCountry82="UKR"}) &&
                !c.CountsAt64(0,new Player{Id="rc6-rus",NhlCountry82="USA",RussianCitizen85=true}),
                "dated KHL, EAEU, dual and non-exempt registrations");
            var keeper=c.Players.First(p=>Nhl82.Is(p.Team) && p.Position=="Вратарь" && p.NhlCountry82=="CAN");
            Check(!c.CountsAt64(keeper.Team,keeper) && c.CountsAt64(0,keeper) && !c.CountsAt64(8,keeper) &&
                c.InternationalRow85(keeper,0).Detail.Contains("легионер") &&
                c.InternationalRow85(keeper,v).Detail.Contains("вратарь-легионер"),"international market and receiving club");

            var imports=Enumerable.Range(1,6).Select(i=>new Player{Id="rc6-"+i,NhlCountry82="CAN",
                Team=0,Position="Нападающий",BirthYear=2004}).ToArray();
            Check(c.RosterLimits24(v,imports.Take(5).ToArray(),new[]{imports[5]},true)?.Contains("легионер")==true,
                "VHL counts assigned skaters against the club limit");
            var own=c.Players.Where(p=>p.Team==0 && p.Position!="Вратарь" && !p.Retired && !c.CountsAt64(0,p)).Take(6).ToArray();
            foreach(var p in own){p.Citizenships64="CAN";p.EligibleNation85="CAN";}
            var candidate=new Player{Id="rc6-skater",Team=1,NhlCountry82="CAN",Position="Нападающий"};
            Check(c.ClubForeign().Count()>=6 && c.CanRegister(0,candidate) &&
                c.ClubSelection().All.Count(p=>c.CountsAt64(0,p))<=5,
                "KHL permits a sixth skater under contract, not six imports on a game sheet");
            foreach(var p in own){p.Citizenships64=null;p.EligibleNation85=null;}
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            var home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrWhiteSpace(home))throw new InvalidOperationException("Set isolated HOCKEY_HOME.");
            home=Directory.CreateDirectory(Path.Combine(home,"quota-"+Guid.NewGuid().ToString("N"))).FullName;
            int nhl=NhlRules82.Team("CHI"),v=Registry7.Lower.First();
            var people=CoopChecks.People(3);
            people[0].Club=0; people[1].Club=nhl; people[2].Club=v;
            string saved=Path.Combine(home,"saved.hcoop");
            using(var session=Session.Create(Path.Combine(home,"new.hcoop"),3,false,people,4264))
            {
                var c=session.Model;
                Facts(c);
                var visitor=session.Enter(1,people[1].Pin);
                var card=session.Handle(visitor,new Query{Kind="card",Target="ata"}).Card;
                Check(card.CountryNote.Contains("Россия") && card.CountryNote.Contains("НХЛ без лимита") &&
                    card.Skills.All(kv=>kv.Value=="?" || kv.Value.Contains("–") || kv.Value.Contains("-")) &&
                    card.Notes231.Sources==null && card.Focus==null,"rival card · public facts and masked skills");
                var view=Projection.Personal(c,c.Room.Members[2],0);
                int bytes=Encoding.UTF8.GetByteCount(Wire.Json().Serialize(new Response{View=view}));
                Check(bytes<Wire.Limit,"in-memory market projection "+bytes+" bytes / "+Wire.Limit);
                var market=view.League.Players.Single(r=>r.Id=="ata");
                Check(market.Country64==c.MarketCountry64(c.Players.Single(p=>p.Id=="ata"),v) &&
                    !market.Country64.Contains("НХЛ"),"personal market projection under receiving club");
                Rules(c,v,nhl);
                var a=c.Players.Single(p=>p.Id=="ata");
                a.Citizenships64="FIN|RUS";a.EligibleNation85="FIN";a.NhlCountry82="FIN";
                Saves.Write(c,saved);
            }
            using(var loaded=Session.Load(saved))
            {
                var c=loaded.Model;
                var a=c.Players.Single(p=>p.Id=="ata");
                Check(a.Citizenships64=="FIN|RUS" && a.NhlCountry82=="FIN" && a.EligibleNation85=="FIN" &&
                    !c.CountsAt64(0,a) && c.CountsAt64(v,a) && c.CountryCard64(a).Contains("Финляндия"),
                    "saved overrides survive reload · "+c.CountryCard64(a));
            }
            if(args.Length>0)
            {
                string copy=Path.Combine(home,"old.hcoop");
                File.Copy(args[0],copy);
                using(var old=Session.Load(copy))
                {
                    Facts(old.Model);
                    var a=old.Model.Players.Single(p=>p.Id=="ata");
                    Check(string.IsNullOrEmpty(a.Citizenships64) && !a.RussianCitizen85,"RC5 read-only enrichment");
                }
            }
            return 0;
        }
    }
}