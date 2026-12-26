using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    internal static class Careers19
    {
        [STAThread] static int Main()
        {
            try
            {
                string root=Directory.CreateDirectory("artifacts/careers19-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                var c=Career.NewOffice31(0,5126,solo73:true);
                c.AuditPensions19(root);
                c.AuditUnattached19(root);
                c.AuditPlaces19();
                Career.NewOffice31(0,5126,solo73:true).AuditCalls19();
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        static void Require19(bool ok,string part)
        {
            if(!ok)throw new InvalidDataException(part);
        }

        internal void AuditPensions19(string root)
        {
            var directory=PeopleMarket.ToArray();
            var headYears=Khl7().Select(t=>StaffStage19(NamedStaff41(Post23(t,0).Name))).ToArray();
            Require19(headYears.Length==22 && headYears.Sum()==1201 && headYears.Min()==42 && headYears.Max()==66,
                "opening years");
            var idle=Graduates.First(x=>x.Origin==StaffPool18.Break && !StaffDeals.Any(d=>d.Name==x.Name));
            var active=Graduates.First(x=>x.FromId==null && Named18(x.Name) && StaffDeals.Any(d=>d.Name==x.Name));
            var adviser=Candidates.First(x=>x.Role==5 && x.Native<0);
            var prior=Path.Combine(root,"prior.xml");
            Saves.Write(this,prior);
            idle.CoachBirth9=active.CoachBirth9=SeasonYear-80;
            var bid=new StaffBid23{Name=idle.Name,Team=1,Until=Day+1};
            StaffBids23.Add(bid);
            Require19(!Pension19For(active) && !Pension19For(idle),"contract and offer protected");
            StaffBids23.Remove(bid);
            Require19(Pension19For(idle) && !Pension19For(idle) && !FreeForTrial18(idle) &&
                !ReadyStaff9(idle) && NamedStaff41(idle.Name)==null &&
                StaffAvailability232(0,idle,null)!=null && !PeopleMarket.Contains(idle),"retired coach cannot re-enter");
            var last=new StaffCandidate(adviser.Name,5,80,5,0){CoachBirth9=SeasonYear-80};
            Require19(Pension19For(last) && !PeopleMarket.Contains(adviser) &&
                StaffAvailability232(0,adviser,null)!=null && Pensioned19(" "+adviser.Name.ToUpperInvariant()),
                "canonical adviser identity");
            Require19(!Pension19For(new StaffCandidate("Штаб · клуб",2,80,3,0){CoachBirth9=1930}),"department is not a person");
            var path=Path.Combine(root,"pension.xml");
            Saves.Write(this,path);
            var copy=Saves.Read(path);
            var previous=Saves.Read(prior);
            Require19(copy.Pensions19.Count==2 && !copy.PeopleMarket.Any(s=>s.Name==idle.Name || s.Name==adviser.Name) &&
                copy.NamedStaff41(adviser.Name)==null && previous.PeopleMarket.Count()==directory.Length &&
                previous.NamedStaff41(adviser.Name)!=null && previous.NamedStaff41(idle.Name)!=null,"per career and replay");
            Console.WriteLine("PASS pension, alias, coach, advisor, bid, active contract, old and new saves");
        }

        internal void AuditUnattached19(string root)
        {
            var agents=Players.Where(p=>p.Team<0 && !p.Retired && !p.Signed && !p.JuniorRights &&
                !p.InSystem && p.Search9==0 && !Committed9(p) && !BlockMarket82(p)).Take(12).ToArray();
            Require19(agents.Length==12,"free sample");
            FreeDay19();
            var first=agents[0];
            Require19(agents.All(p=>p.FreeFrom19==Day+1 && p.ReviewFree19==365),"opening observation");
            first.Team=0;
            FreeDay19();
            Require19(first.FreeFrom19==0 && first.ReviewFree19==0,"reset after employment");
            first.Team=-1;
            FreeDay19();
            Require19(!new JavaScriptSerializer().Serialize(first).Contains("ReviewFree19"),"private review clock");
            string path=Path.Combine(root,"free.xml");
            Saves.Write(this,path);
            var copy=Saves.Read(path);
            Require19(copy.Players.Single(x=>x.Id==first.Id).FreeFrom19==1,"reloaded day zero");
            string Run(Career c)
            {
                var picks=agents.Select(p=>c.Players.Single(x=>x.Id==p.Id)).ToArray();
                c.Day=364;c.FreeDay19();
                Require19(picks.All(x=>!x.Retired),"first year protected");
                c.Day=365;
                var offer=new AgentOffer{Club=0,PlayerId=picks[2].Id,Due=366};
                c.AgentOffers.Add(offer);
                picks[1].Holder9=1;
                picks[3].ReturnDay=386;
                picks[4].ContactUntil19=370;
                c.FreeDay19();
                Require19(picks[1].FreeFrom19==0 && picks[2].ReviewFree19==365 &&
                    picks[3].ReviewFree19==365 && picks[4].ReviewFree19==365,"right, offer, injury and conversation");
                c.AgentOffers.Remove(offer);
                picks[1].Holder9=0;
                for(int month=13;month<=78;month++){
                    c.Day=(Fixture.Start.AddMonths(month)-Fixture.Start).Days;
                    c.FreeDay19();
                    int exits=c.Retirements;
                    c.FreeDay19();
                    Require19(exits==c.Retirements,"one review per interval");
                }
                c.ValidateExits9();
                Require19(picks.Count(p=>p.Retired)>6 && picks.Where(p=>p.Retired).All(p=>
                    c.Transactions41.Count(d=>d.Player==p.Id && d.Kind=="завершение карьеры")==1),"single terminal route");
                return string.Join(",",c.Exits9.Select(x=>x.Id+"/"+x.Day))+" | "+string.Join(",",c.Graduates.Select(x=>x.FromId));
            }
            int start=Day;
            Require19(Run(this)==Run(copy),"free career replay");
            Day=start;
            Require19(LeaveRisk19(24,22,75,0)<LeaveRisk19(24,35,64,3) &&
                LeaveRisk19(12,26,69,0)<LeaveRisk19(24,26,69,0),"risk gradient");
            foreach(int age in new[]{22,32}){
                const int n=10000;
                int left=n;
                var counts=new List<int>();
                var done=new bool[n];
                for(int month=12;month<=36;month+=6){
                    for(int i=0;i<n;i++)
                    {
                        if(done[i] || Development33.Sample("audit-"+i,5126+1+month,"unattached")>=
                            LeaveRisk19(month,age+month/12,age==22?72:65,0))continue;
                        done[i]=true;left--;
                    }
                    counts.Add(left);
                }
                Require19(counts[2]>0 && counts[2]<n && counts[4]<counts[2],"no blanket cutoff");
                Console.WriteLine("active of 10000, age "+age+", 12-36m "+string.Join(",",counts));
            }
            Console.WriteLine("PASS ordinary free agents, calendar, replay, offers, rights, return, one entry");
        }

        internal void AuditCalls19()
        {
            var junior=Youth41.Where(p=>p.Team==Club && YouthAllowed9(p)).ToArray();
            int called=0;
            foreach(var p in junior)
            {
                if(!Decision231.Local(this,Order.Local(this,"callMhl",p.Id)).Ok)continue;
                called++;
                Require19(p.Called9 && !Youth41.Contains(p) && Players.Contains(p),"one roster");
                Require19(YouthDepth9(p),"school keeps its minimum by position");
            }
            Require19(called>0 && called<junior.Length,"no empty school");
            Day+=29;
            foreach(var p in junior.Where(x=>x.Called9))
                Require19(!Available42(p,Club) && ListingIssue87(p,false)!=null && ListingIssue87(p,true)!=null &&
                    Issue41(Club,null,p)!=null && Issue41(1,p)!=null && Issue41(Club,p,p,sendDown:true)!=null,
                    "cannot trade a temporary call");
            foreach(var p in junior.Where(x=>x.Called9))
                Require19(Decision231.Local(this,Order.Local(this,"returnMhl",p.Id)).Ok,"can return to school");
            Console.WriteLine("PASS school recalls "+called+"/"+junior.Length+" no sale or exchange after 29 days");
        }

        internal void AuditPlaces19()
        {
            var p=Youth41.First(x=>x.Team==0 && x.Position=="Нападающий");
            p.Signed=false;p.Holder9=0;p.JuniorEnd9=SeasonYear;
            p.Sights9=null;p.Press9=new byte[]{55};
            Require19(!ReserveOffer19(p,0),"weak surplus");
            p.Holder9=1;p.HeldUntil9=SeasonYear+1;
            Require19(ReserveOffer19(p,0),"acquired rights");
            p.Holder9=0;p.Press9[0]=76;
            Require19(ReserveOffer19(p,0),"strong prospect");
            Require19(MarketTag19(true,true,false)=="На продаже" && MarketTag19(false,false,false)=="Продажа / обмен" &&
                MarketTag19(false,true,false)=="На обмене" && MarketTag19(false,false,true)=="На обмене","market labels");
            var ledger=new ClubAccount();
            for(int i=0;i<600;i++)ledger.Journal.Add(new ClubEntry{Day=i/2,Capacity=i%11==0?100:0});
            Require19(ledger.RecentGates19(12,214).SequenceEqual(ledger.Journal.Where(e=>e.Capacity>0 &&
                e.Day<=214).Reverse().Take(12)),"receipt order");
            Console.WriteLine("PASS surplus, rights, prospect, newest receipts");
        }
    }
}
