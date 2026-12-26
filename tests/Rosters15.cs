using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace HockeyOffice
{
    internal static class Rosters15
    {
        internal static string Root;
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Root=Directory.CreateDirectory("artifacts/qa15-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                foreach(string s in args.DefaultIfEmpty("all")){
                    if(s=="all" || s=="sport")Career.TestDomestic15();
                    if(s=="all" || s=="cash")Career.TestRecovery15();
                    if(s=="inherit" && args.Length==2){
                        using(var hash=SHA256.Create())using(var stream=File.OpenRead(args[1]))
                            if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","")!=
                                "8FD58488223C1CF0DEDE04E6C939AA81E94B03D151863D7A9E1B9B430A9E5C95")
                                throw new InvalidDataException("V1 input");
                        Career.TestInherited15(Saves.Read(args[1]));
                        break;
                    }
                    if(s!="all" && s!="sport" && s!="cash")throw new ArgumentException(s);
                }
                Console.WriteLine("PASS "+Root);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        static void Assert15(bool ok,string s)
        {
            if(!ok)throw new InvalidDataException(s);
        }
        static Career Fresh15(int t)
        {
            var c=NewOffice31(t,42191,true);
            Assert15(c.Day==0 && c.Date==new DateTime(2026,8,1) && c.Offices7.Distinct().Count()==84 &&
                c.Room==null && c.Finance65.All(x=>x.Version==2) && c.ValidData11 &&
                c.OpeningHash11==Snapshots11.Delta && c.SkillsHash341==Snapshots11.Full &&
                c.Vhl7().Count(i=>c.Parent14(i)>=0)==11 && c.Vhl7().Count(i=>c.Parent14(i)<0)==19,"opening");
            return c;
        }
        static Career Reload15(Career c,string name)
        {
            c.Validate65();
            string path=Path.Combine(Rosters15.Root,name+".xml");
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            copy.Validate65();
            Assert15(copy.Day==c.Day && c.Offices7.All(t=>c.Money(t)==copy.Money(t) &&
                c.Accounts[t].Unpaid73==copy.Accounts[t].Unpaid73 && c.Accounts[t].Accrued==copy.Accounts[t].Accrued &&
                c.Accounts[t].Journal.Count==copy.Accounts[t].Journal.Count),"cash reload "+name);
            return copy;
        }
        VhlGame Game15(int a,int b,bool full,int stage=0)
        {
            int before=VhlGames.Count,home=Registry7.VId(a),away=Registry7.VId(b);
            FarmGame(home,away,stage);
            Assert15(pending73.Count==(full?1:0),"path");
            if(full){
                PlayLower24(pending73.Single(),null).GetAwaiter().GetResult();
                pending73.Clear();
            }
            var g=VhlGames.Last();
            Assert15(VhlGames.Count==before+1 && g.Home==home && g.Away==away && g.Day==Day && g.Stage==stage,"fixture");
            var lines=Sheets24.Unpack(g.Sheet24);
            if(g.Forfeit24)Assert15(lines.Length==0 && g.Reason15!=null && !g.Extra,"technical sheet");
            else{
                Assert15(g.Full24==full && g.A!=g.B && lines.Select(x=>x.Id).Distinct().Count()==lines.Length,"sheet");
                foreach(int side in new[]{0,1}){
                    var unit=lines.Where(x=>x.Side==side).ToArray();
                    int score=side==0?g.A:g.B,against=side==0?g.B:g.A;
                    var gks=unit.Where(p=>p.Goalie && p.Ice>0).ToArray();
                    Assert15(gks.Length>=1 && unit.Count(p=>!p.Goalie)>=15 && (full || gks.Length==1),"depth");
                    int goals=unit.Sum(x=>x.Goals);
                    Assert15(goals==score || full && g.Extra && goals+1==score,"goals");
                    Assert15(full?unit.Sum(x=>x.Shots)==goals+lines.Where(x=>x.Side!=side).Sum(x=>x.Saves):
                        gks.Sum(x=>x.Against)==against,"goalie record");
                }
            }
            return g;
        }
        void Injure15(int t,string pos)
        {
            foreach(var p in DomesticPool15(t).Where(p=>p.Position==pos))p.ReturnDay=Day+10;
        }

        internal static void TestDomestic15()
        {
            var c=Fresh15(0);c.Day=5;
            const int a=50,b=44;
            var first=c.Game15(a,b,false);
            var table=c.VhlTable(2026);
            Assert15(!first.Forfeit24 && table.Sum(x=>x.Points)==(first.Extra?3:2) && table.Sum(x=>x.Wins)==1 &&
                table.Sum(x=>x.Games)==2 && c.VhlStats.Sum(x=>x.Goals)==first.A+first.B,"regular");
            c=Reload15(c,"simple");
            Assert15(c.VhlGames.Single().Sheet24==first.Sheet24,"simple saved");
            c.Day++;
            c.Injure15(a,"Вратарь");
            var rights=c.Farm.Where(p=>p.Team==a && p.JuniorRights && Keeper42(p)).ToList();
            long prior=c.AnnualWages(a);
            int moves=c.Transactions41.Count;
            var second=c.Game15(a,b,false,1);
            Assert15(!second.Forfeit24 && c.Transactions41.Count>moves &&
                c.AnnualWages(a)==prior+rights.Where(p=>c.Players.Contains(p) && !p.Relief).Sum(p=>p.Wage*Million41) &&
                c.VhlTable(2026).Sum(x=>x.Games)==2,"emergency Reserve "+second.Reason15+" salary="+c.AnnualWages(a)+" prior="+prior);
            c=Reload15(c,"called");
            Assert15(c.AnnualWages(a)>prior && c.VhlGames.Count==2,"called reload");
            c.Day++;
            c.Injure15(a,"Вратарь");
            foreach(var p in c.Farm.Where(p=>p.Team==a && Keeper42(p)))p.WaiverUntil=c.Day+1;
            var games=c.VhlStats.Sum(x=>x.Games);
            int gate=c.Accounts[a].LastGate;
            var tech=c.Game15(a,b,false);
            Assert15(tech.Forfeit24 && tech.A==0 && tech.B==5 && c.Accounts[a].LastGate==gate &&
                c.VhlStats.Sum(x=>x.Games)==games && c.VhlTable(2026).Sum(x=>x.Points)==(first.Extra?5:4),"unplayable");
            c=Reload15(c,"technical");
            Assert15(c.VhlGames.Last().Reason15==tech.Reason15 && c.VhlGames.Last().Forfeit24,"technical reload");
            c.Day++;
            c.Injure15(b,"Защитник");
            foreach(var p in c.Farm.Where(p=>p.Team==a || p.Team==b))p.ReturnDay=c.Day+5;
            int pts=c.VhlTable(2026).Sum(x=>x.Points);
            var both=c.Game15(a,b,false);
            Assert15(both.Forfeit24 && both.Winner<0 && both.A+both.B==0 && c.VhlTable(2026).Sum(x=>x.Points)==pts,"double");
            c.Day++;
            var highest=c.VhlTable(2026).First(x=>x.Id==both.Home || x.Id==both.Away).Id;
            var cup=c.Game15(a,b,false,2);
            Assert15(cup.Forfeit24 && cup.Winner==highest && cup.A+cup.B==5,"double cup");
            Console.WriteLine("PASS simple regular/cup, paid emergency, no gate or fake statistics, double refusal, save");

            c=Fresh15(a);c.Day=4;c.DelegateDepth=false;
            var full=c.Game15(a,b,true);
            Assert15(full.Full24 && !full.Forfeit24,"detailed");
            c=Reload15(c,"full");
            c.Day++;c.Injure15(a,"Вратарь");
            int size=c.Players.Count;
            var manual=c.Game15(b,a,true,1);
            Assert15(manual.Forfeit24 && manual.B==0 && manual.A==5 && size==c.Players.Count &&
                manual.Reason15.Contains("Вратарь"),"manual");
            c.Day++;
            var own=c.Farm.First(p=>p.Team==a && Keeper42(p) && p.JuniorRights && c.CanRegister(a,p));
            var other=c.Farm.First(p=>p.Team==b && Keeper42(p));
            Assert15(!Decision231.Local(c,Order.Local(c,"promote",other.Id)).Ok,"wrong club");
            var order=Order.Local(c,"promote",own.Id);
            var reply=Decision231.Local(c,order);
            Assert15(reply.Ok && c.Players.Contains(own),"promote "+reply.Text);
            long salary=c.AnnualWages(a);
            Decision231.Local(c,order);
            Assert15(c.Players.Count(p=>p.Id==own.Id)==1 && c.AnnualWages(a)==salary,"repeat");
            c=Reload15(c,"manual");
            Assert15(c.Players.Single(p=>p.Id==own.Id).Team==a && c.AnnualWages(a)==salary,"manual reload");
            Console.WriteLine("PASS full regular/cup, manual decision, ownership and replay protection");

            c=Fresh15(0);c.Day=10;
            var used=c.LowerPool15(a).First(p=>!Keeper42(p));
            used.AppearanceDays.Add(c.Day);
            Assert15(!c.LowerPool15(a).Contains(used),"two appearances in a day");
            used.AppearanceDays.Clear();
            foreach(var p in c.LowerPool15(a).Where(Keeper42).Skip(1))p.ReturnDay=c.Day+6;
            salary=c.AnnualWages(a);
            c.Backup15(a);
            string keeper=c.Players.Single(p=>p.Team==a && p.Relief).Id;
            Assert15(c.LowerPool15(a).Count(Keeper42)==2 && c.AnnualWages(a)==salary,"temporary backup");
            c=Reload15(c,"backup");
            Assert15(!c.Game15(a,b,false).Forfeit24 && c.AnnualWages(a)==salary,"backup appearance");
            c.Day++;c.FarmMorning();
            Assert15(c.Players.Any(x=>x.Id==keeper && x.Relief) && c.AnnualWages(a)==salary,"hold during temporary injury");
            c.Day+=5;c.FarmMorning();
            Assert15(c.Farm.Single(x=>x.Id==keeper).JuniorRights && c.Players.All(x=>x.Id!=keeper),"return after backup");
            Console.WriteLine("PASS temporary backup, same employer and salary, save and return");

            c=Fresh15(a);c.Day=40;c.DelegateDepth=true;
            c.Injure15(a,"Вратарь");
            moves=c.Transactions41.Count;
            Assert15(c.CheckSide15(a)!=null && c.Transactions41.Count==moves &&
                !c.Players.Any(p=>p.Team==a && p.Relief),"summer mandate in September");
            var assigned=c.Farm.First(p=>!p.JuniorRights && p.AffiliateId>0 &&
                c.Lower7(Registry7.VSlot(p.AffiliateId)) && p.Team!=Registry7.VSlot(p.AffiliateId));
            int host=Registry7.VSlot(assigned.AffiliateId);
            c.Injure15(host,assigned.Position);
            assigned.ReturnDay=c.Day;
            Assert15(!c.RecallSafe15(assigned),"last loan protection");
            Console.WriteLine("PASS one appearance, mandate expiry, protect loan at short host");

            c=Fresh15(a);c.DelegateDepth=false;
            c.Day=(new DateTime(2027,6,1)-Fixture.Start).Days;
            const int target=b;
            // A new career starts with only a small reserve. Leave enough existing
            // contracts to cover the places it cannot fill, then expire the rest.
            var keep=FarmRoles.SelectMany(pos=>c.ContractsOf41(target).Where(p=>!p.InSystem && p.Position==pos)
                .OrderBy(x=>x.Wage).Take(Math.Max(0,MinimumSide15(pos)-
                    c.Farm.Count(p=>p.Team==target && p.JuniorRights && p.Position==pos))+1)).ToArray();
            foreach(var p in c.ContractsOf41(target).Concat(c.ContractsOf41(a)).ToArray()){
                p.ContractEnd41=c.SeasonYear+1;p.NextTerm41=p.NextWage41=0;
            }
            foreach(var p in keep)p.ContractEnd41++;
            foreach(var p in c.ContractsOf41(target).Where(p=>Keeper42(p) && !keep.Contains(p)))p.Morale=10;
            c.ReviewDeals41();c.StaffDomestic15();
            var renewed=c.Transactions41.Where(x=>x.Day==c.Day && x.Buyer==target && x.Kind=="продление").ToList();
            Assert15(Shortage15(c.LowerPool15(target))=="" && c.Transactions41.Any(x=>x.Buyer==target && x.Kind=="вызов") &&
                c.AnnualWages(target)<=c.Cap73(target)*Million41 && !c.Transactions41.Any(x=>x.Buyer==a &&
                    (x.Kind=="вызов" || x.Kind=="продление")),"June prevention, manual opt out "+
                        Shortage15(c.LowerPool15(target))+" payroll "+c.AnnualWages(target)+" "+
                        string.Join(", ",c.Transactions41.Where(x=>x.Buyer==target || x.Buyer==a)
                            .GroupBy(x=>x.Buyer+" "+x.Kind).Select(g=>g.Key+" "+g.Count())));
            Console.WriteLine("PASS June roll, AI renewals "+renewed.Count+", paid replacements, manual opt out");

            c=Fresh15(0);c.Day=10;
            c.Injure15(1,"Защитник");
            foreach(var p in c.Farm.Where(p=>p.Team==1 && p.Position=="Защитник"))p.ReturnDay=c.Day+4;
            int gates=c.Accounts[1].LastGate;
            var result=c.OfficialMatch(1,1,2,null).GetAwaiter().GetResult();
            Assert15(result.Forfeit && result.Score.SequenceEqual(new[]{0,5}) && result.MatchPoints.SequenceEqual(new[]{0,2}) &&
                result.Squad.Count==0 && c.Accounts[1].LastGate==gates && c.Standings().Sum(x=>x.Points)==2,"KHL");
            c=Reload15(c,"khl");
            Assert15(c.MatchesOn(c.Day).Single().Forfeit && c.Standings().Sum(x=>x.Points)==2,"KHL reload");
            Console.WriteLine("PASS KHL no gate, points, calendar, reload");
        }

        // Isolated manager experiment on a copy. No change of owner in Replay15.
        internal static void TestInherited15(Career c)
        {
            const int t=13;
            c.Validate65();
            Assert15(c.Day==1126 && c.Club==24 && c.Room==null && c.Lower7(t) &&
                c.Limits41(t,registered:true).Cap==516000000 && c.Cap73(t)==376,"V1");
            c.Club=t;c.TakeOffice232(t);c.DelegateDepth=false;
            long before=c.Limits41(t,registered:true).Cap;
            long due=c.Accounts[t].Unpaid73;
            foreach(var p in c.Players.Where(x=>x.Team==t && c.Block73(x,t)==null).OrderByDescending(x=>x.Wage).ToList()){
                foreach(var q in c.Players.Where(x=>x.Team!=t && x.Team>=0 && !Nhl82.Is(x.Team) &&
                        x.Position==p.Position && x.Wage<p.Wage && c.Block73(x,x.Team)==null)
                        .OrderBy(x=>x.Wage).ThenBy(x=>x.Overall).ToList()){
                    var d=c.Draft73(q,t,p);
                    if(c.Cross73(t,q.Team)){
                        d.Years=Math.Min(3,p.ContractEnd41-c.FinanceYear41);
                        if(d.Years<1)continue;
                        d.Wage=Math.Max(c.Wage73(q,t,d.Years,d.Role),(q.Wage*(q.ContractEnd41-c.FinanceYear41)+d.Years-1)/d.Years);
                        d.ReturnYears=4;
                        d.ReturnWage=Math.Max(c.Wage73(p,q.Team,4,d.ReturnRole),(p.Wage*(p.ContractEnd41-c.FinanceYear41)+3)/4);
                    }
                    d.Fee=0;
                    if(!c.ReducingSwap14(d) || !c.Check73(d).Accepted)continue;
                    d.Fee=1;Assert15(!c.Check73(d).Accepted,"purchase despite arrears");d.Fee=0;
                    if(!Decision231.Local(c,Order.Local(c,"leagueTrade").Confirmed(),new Reviewed231{League=d}).Ok)continue;
                    c.Advance();
                    var copy=Reload15(c,"inherit");
                    long after=copy.Limits41(t,registered:true).Cap;
                    Assert15(after<before && copy.Players.Count(x=>x.Id==q.Id && x.Team==t)==1 &&
                        copy.Players.Any(x=>x.Id==p.Id && x.Team!=t) && copy.Accounts[t].Unpaid73==due &&
                        Shortage15(copy.LowerPool15(t))=="","swap");
                    Console.WriteLine("PASS V1 manager experiment. Swap "+before+" -> "+after+", debt "+due);
                    return;
                }
            }
            throw new InvalidDataException("No reducing proposal");
        }

        internal static void TestRecovery15()
        {
            var c=Fresh15(0);
            int t=c.Khl7().First(i=>i>0 && c.AnnualWages(i)<=c.ReferencePay15(i)*120/100 && !c.Finance65[i].Bought);
            c.Day=30;c.TestMaturity65(t,60000000,-10000000);
            c.Adjust14(0,2000000000);
            c.Recover15();
            Assert15(c.RecoveryUsed15(t)==0,"shortfall too recent");
            c.Day=60;c.TestMaturity65(t,20000000,-10000000);
            c.Finance65[t].Bought=true;c.Recover15();
            Assert15(c.RecoveryUsed15(t)==0,"purchase guard");
            c.Finance65[t].Bought=false;
            long old=c.Money(t),sent=c.Money(0),due=c.Accounts[t].Unpaid73;
            c.Recover15();
            Assert15(c.RecoveryUsed15(t)==0 && c.Money(0)==sent && c.Accounts[t].Unpaid73==due,"KHL no redistribution");
            // A historical pair remains a paid transfer, never a loan.
            long paid=10000000;
            c.PairRecovery15(0,t,paid);
            c.PayWages65(t,false,paid);
            Assert15(c.Money(t)==old && c.Money(0)==sent-paid && c.FundDebt16(t)==0,"historical pair");
            var wages=c.Finance65[t].Bills.Where(x=>x.Source=="pay").OrderBy(x=>x.Due).ToList();
            Assert15(wages.First().Remaining==-60000000+paid && wages.Last().Paid==0,"FIFO");
            c=Reload15(c,"pool");c.Recover15();
            Assert15(c.RecoveryUsed15(t)==paid && c.Accounts[t].Unpaid73==due-paid,"pool repeated");
            c.Day=91;c.Recover15();
            Assert15(c.RecoveryUsed15(t)==paid && c.Accounts[t].Unpaid73==due-paid,"no new pair");
            c.Validate65();
            c.Accounts[t].Journal.First(e=>e.Trace65.Source==Pool15).Trace65.Peer=t;
            bool failed=false;try{c.Validate65();}catch(InvalidDataException){failed=true;}
            Assert15(failed,"broken peer");
            Console.WriteLine("PASS KHL no new donation, historical pair and FIFO, reload, corrupt pair");

            c=Fresh15(0);
            int lower=c.Vhl7().First(i=>c.Parent14(i)<0 && c.AnnualWages(i)<=c.ReferencePay15(i)*105/100);
            int donor=c.Vhl7().First(i=>i!=lower);
            c.Day=30;c.TestMaturity65(lower,10000000,-5000000);
            c.Day=60;c.Adjust14(0,2000000000);
            foreach(int i in c.Vhl7().Where(i=>i!=lower))c.Adjust14(i,Terms65.All[i].Reserve);
            c.Recover15();
            Assert15(c.RecoveryUsed15(lower)==0 && c.Accounts[lower].Unpaid73==10000000,"no cross-league funding");
            c.Adjust14(donor,600000000);
            c.Recover15();
            long used=c.RecoveryUsed15(lower);
            Assert15(used>0 && used<=c.ReferencePay15(lower)/4*2/12 && c.RecoveryUsed15(donor)==-used &&
                c.Money(lower)==-5000000 && c.Accounts[lower].Unpaid73==10000000-used,"VHL ceiling and pair");
            c.Validate65();
            Console.WriteLine("PASS no surplus, no cross-league source, VHL payment "+used);

            c=Fresh15(0);
            const int parent=11,farm=51;
            var bill=c.Finance65[parent].Bills.First(x=>x.Peer==farm && x.Source=="farm");
            c.Day=bill.Due;
            long avail=1271316,total=-bill.Value;
            long earlier=-c.Finance65[parent].Bills.Where(x=>x.Source=="farm" && x.Due==c.Day && x.Peer<farm).Sum(x=>x.Remaining);
            c.Adjust14(parent,avail+earlier);long before=c.Money(farm);
            c.Sweep14();c.Sweep14();
            Assert15(c.Money(parent)==0 && c.Money(farm)-before==avail && -bill.Remaining==total-avail,"partial");
            c=Reload15(c,"part");
            var field=c.FieldFor7();
            c.Day=August(2027);c.CloseAugust14();c.SeasonYear++;
            c.Leagues.Seasons.Add(new Field7{Year=2027,K=field.K,V=field.V,West=field.West,
                Alternative=field.Alternative,ManagedLinks=true,Links=field.Links});
            c.NewYear65();c.NewYear65();
            c.Adjust14(parent,total-avail);before=c.Money(farm);
            c.Sweep14();c.Sweep14();
            Assert15(c.Money(farm)-before==total-avail && c.Money(parent)==0 &&
                c.Finance65[parent].Bills.Single(x=>x.Id==bill.Id).Remaining==0,"August carry");
            c.Validate65();
            Console.WriteLine("PASS parent and farm "+total+" partial "+avail+" August "+(total-avail));
        }
    }
}
