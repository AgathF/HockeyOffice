using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HockeyOffice
{
    // Research only. No changes to the game project, ledgers or input files.
    public partial class Career
    {
        [STAThread]
        public static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=new UTF8Encoding(false);
            string home=Directory.CreateDirectory("artifacts/observe-v1-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
            bool replay=args.Length==4 && args[0]=="replay";
            if(!replay && (args.Length<2 || args[0]!="read"))
                throw new ArgumentException("read slot.xml [more.xml ...] | replay slot.xml endDay team");
            foreach(string path in args.Skip(1).Take(replay?1:args.Length-1))
            {
                var game=Saves.Read(path);
                if(!game.Active65 || game.Room!=null || game.Dynamic7)
                    throw new InvalidDataException("Expected a solo CF1 career with fixed leagues.");
                if(replay)game.WatchV1(int.Parse(args[2]),int.Parse(args[3]));
                else game.AuditV1();
            }
        }

        // All published figures use completed seasons. Each arrears series
        // is reconstructed from actual invoices and cash, including carry.
        void AuditV1()
        {
            var clubs=Vhl7();
            if(Day!=August(SeasonYear) || !clubs.SequenceEqual(Registry7.Lower))
                throw new InvalidDataException("Expected the opening field on 1 August.");
            Console.WriteLine($"snapshot day={Day} year={SeasonYear} clubs={clubs.Length} overPlan={clubs.Count(t=>AnnualWages(t)>LowerBudget15(t))} negative={clubs.Count(t=>Money(t)<0)} unpaid={clubs.Count(t=>Accounts[t].Unpaid73>0)}");
            foreach(var group in clubs.GroupBy(t=>Shortage15(LowerPool15(t))==""?"ready":"short"))
                Console.WriteLine($"group={group.Key} teams={group.Count()} owing={group.Count(t=>Accounts[t].Unpaid73>0)} ids={string.Join(",",group.Where(t=>Accounts[t].Unpaid73>0).OrderBy(t=>t))}");
            foreach(int t in new[]{24,27})
            {
                var a=Accounts[t];
                var b=Finance65[t];
                var players=ContractsOf41(t).ToArray();
                var ready=LowerPool15(t);
                var people=StaffDeals.Where(x=>x.Club==t && x.Until>Day).ToArray();
                var quotes=players.Select(p=>ReleaseTerms42(p,false,100)).ToArray();
                Console.WriteLine($"club={t} cash={Money(t)} arrears={a.Unpaid73} payroll={AnnualWages(t)} plan={LowerBudget15(t)} cap={Cap73(t)}m ref={ReferencePay15(t)} bps={Terms65.All[t].Bps} signed={players.Length} available={string.Join("/",FarmRoles.Select(r=>r.Substring(0,1)+ready.Count(p=>p.Position==r)))} help={Draw65(t)} bad={b.Bad} parent={Parent14(t)}");
                Console.WriteLine($"quotes={quotes.Count(q=>q.Departure!=null)} denied={quotes.Count(q=>q.Issue!=null)} now={quotes.Sum(q=>q.Now+q.Bonus)} later={quotes.Sum(q=>q.Future)} staff={people.Length} staffExit={people.Sum(q=>Severance62(q))}m");
            }
            foreach(var d in Transactions41.Where(x=>x.Day==1065 && (x.Seller==24 || x.Buyer==24)))
                Console.WriteLine($"exchange={d.Kind} from={d.Seller} to={d.Buyer} old={d.Previous}m wage={d.Wage}m end={d.End} fee={d.Fee}m buyerPayroll={d.PayrollBefore}->{d.PayrollAfter} buyerLow={d.ForecastAfter} sellerCap={d.SellerBefore}->{d.SellerAfter}");
            var daily=new Dictionary<int,long[]>();
            var age=new Dictionary<int,int[]>();
            foreach(int t in clubs)
            {
                var balance=daily[t]=new long[Day+1];
                var oldest=age[t]=new int[Day+1];
                var ledger=Accounts[t].Journal.ToLookup(e=>e.Day);
                var bills=new SortedDictionary<int,long>();
                for(int d=0;d<=Day;d++)
                {
                    foreach(var e in ledger[d])
                    {
                        if(e.Due73>0)bills.Add(d,e.Due73);
                        if(e.Salary<=0)continue;
                        int k=e.Trace65.Due;
                        if(!bills.ContainsKey(k) || bills[k]<e.Salary || k!=bills.First().Key)
                            throw new InvalidDataException("Invalid wage history");
                        bills[k]-=e.Salary;
                        if(bills[k]==0)bills.Remove(k);
                    }
                    balance[d]=bills.Values.Sum();
                    oldest[d]=bills.Count==0?-1:d-bills.First().Key;
                }
                if(balance[Day]!=Accounts[t].Unpaid73)throw new InvalidDataException("Wage balance mismatch");
                foreach(var year in Finance65[t].History)
                    if(balance[August(year.Year+1)-1]!=year.Arrears)throw new InvalidDataException("Closing mismatch");
            }
            // Only explicit buyer rows. A single exchange row may also have an
            // OtherWage. Do not mix it with the agreed wage of the incoming leg.
            var incoming=Transactions41.Where(x=>clubs.Contains(x.Buyer) && x.Buyer!=x.Seller && x.Wage>0 &&
                (x.Kind=="переход" || x.Kind=="свободный агент" || x.Kind=="обмен")).ToList();
            var items=incoming.Select(d=>d.Wage*Million41*100m/ReferencePay15(d.Buyer)).OrderBy(v=>v).ToArray();
            if(items.Length>0)Console.WriteLine($"incoming={items.Length} shareP50={items[(items.Length-1)/2]:F2} shareP90={items[(items.Length-1)*9/10]:F2} over10={items.Count(v=>v>10)} over15={items.Count(v=>v>15)} over20={items.Count(v=>v>20)}");
            for(int y=2026;y<SeasonYear;y++)
            {
                int start=August(y),end=August(y+1);
                var days=Enumerable.Range(start,end-start).ToArray();
                var games=VhlGames.Where(g=>g.Year==y).ToArray();
                var bad=games.Where(g=>g.Forfeit24).ToArray();
                var entries=clubs.SelectMany(t=>Accounts[t].Journal.Where(e=>e.Day>=start && e.Day<end)).ToArray();
                bool Cited(VhlGame g,int t)=>(Registry7.VId(t)==g.Home || Registry7.VId(t)==g.Away) &&
                    (g.Reason15??"").Contains(Hockey.Clubs[t]+" · ");
                if(bad.Any(g=>!clubs.Any(t=>Cited(g,t))))throw new InvalidDataException("Unknown forfeit reason");
                int withArrears=bad.Count(g=>clubs.Any(t=>Cited(g,t) && daily[t][g.Day]>0));
                int CountAt(int n)=>clubs.Count(t=>days.Any(d=>age[t][d]>=n));
                int Exposed(int n)=>clubs.Count(t=>days.Any(d=>age[t][d]>=n && daily[t][d]>=5000000L));
                int InARow(int t)
                {
                    int run=0,peak=0;
                    foreach(int d in days)
                    {
                        run=daily[t][d]>0?run+1:0;
                        peak=Math.Max(peak,run);
                    }
                    return peak;
                }
                Console.WriteLine($"season={y} games={games.Length} tech={bad.Length} debtOnDay={withArrears} delayed={CountAt(1)} d14={CountAt(14)} d30={CountAt(30)} d60={CountAt(60)} material30={Exposed(30)} material60={Exposed(60)} continuous60={clubs.Count(t=>InARow(t)>=60)} close={clubs.Count(t=>daily[t][end-1]>0)}");
                Console.WriteLine($"help owner={entries.Where(e=>e.Trace65.Source!="farmAid").Sum(e=>e.Rescue73)} parent={entries.Where(e=>e.Trace65.Source=="farmAid").Sum(e=>e.Rescue73)} pool={entries.Sum(RecoveryIncome15)}");
                foreach(int t in clubs)
                {
                    int lost=bad.Count(g=>Cited(g,t));
                    if(lost==0 && t!=24 && t!=27 && days.All(d=>age[t][d]<30))continue;
                    Console.WriteLine($"   t={t} tech={lost} open={daily[t][start]} peak={days.Max(d=>daily[t][d])} age={days.Max(d=>age[t][d])} days={days.Count(d=>daily[t][d]>0)} run={InARow(t)} closing={daily[t][end-1]}");
                }
            }
        }

        // Optional observation of an unmodified RC19 simulation, in memory only.
        void WatchV1(int finish,int t)
        {
            if(finish<=Day || !Lower7(t))throw new ArgumentException("Expected a later day and a VHL slot.");
            DelegateDepth=true;
            int first=Transactions41.Count;
            for(;;)
            {
                if(Day>=finish-5 || Day%60==0 || Date.Month==8 && new[]{1,10,11,16,25,31}.Contains(Date.Day) || Day>=finish-60 && LeagueBids24.Any(x=>x.Has(t)))
                {
                    var cal=Calendar18(t);
                    Console.WriteLine($"{Date:yyyy-MM-dd} day={Day} club={t} cash={Money(t)} low={Forecast41(t).Low} payroll={AnnualWages(t)} budget={LowerBudget15(t)} until={cal.Until} free={cal.Free} debt={Accounts[t].Unpaid73}");
                    var ready=LowerPool15(t);
                    var needed=FarmRoles.Where(pos=>ready.Count(p=>p.Position==pos)<MinimumSide15(pos)).ToArray();
                    var rights=Farm.Where(p=>p.Team==t && p.JuniorRights && needed.Contains(p.Position) &&
                        RecallReady18(p,Day) && RecallSafe15(p) && CanRegister(t,p)).ToArray();
                    int feeOK=rights.Count(p=>YouthMoney9(t,TutorPay9(p,p.Wage,p.Years))==null);
                    long room=YouthRoom9(t);
                    Console.WriteLine($"   shortage={Shortage15(ready)} candidates={rights.Length} feeOK={feeOK} window={RegistrationWindow42(t,Date)} low35={cal.Low35} signed={ContractsOf41(t).Count()} head={cal.HeadPlan} youthRoom={room}");
                    foreach(var b in LeagueBids24.Where(x=>x.Has(t)))
                    {
                        var alt=Calendar18(t,b);
                        var s=alt.Sheets[0];
                        var send=(b.Buyer==t?b.Give:b.Take).Select(l=>l.Resolve(this)).ToArray();
                        var take=b.Buyer==t?b.Take:b.Give;
                        long delta=(take.Sum(l=>l.Wage)-send.Sum(p=>p.Wage))*Million41;
                        Console.WriteLine($"queued day={b.Registration18} source={b.Seller} buyer={b.Buyer} fee={b.Fee} out={string.Join(",",send.Select(p=>p.Wage))} in={string.Join(",",take.Select(p=>p.Wage+"x"+p.Years))} noBidFree={alt.Free} costNoHoles={Hold18(t,alt,s,delta)} through={alt.Until} holes={s.Vacancies}");
                    }
                }
                if(Day>=finish)break;
                int prior=Day;
                Advance();
                if(Day!=prior+1)throw new InvalidDataException("Calendar stopped");
                for(;first<Transactions41.Count;first++)
                {
                    var d=Transactions41[first];
                    if(d.Buyer!=t && d.Seller!=t)continue;
                    Console.WriteLine($"{d.Day} {d.Kind} {d.Seller} to {d.Buyer} {d.Previous} to {d.Wage} {d.End} fee {d.Fee} {d.PayrollBefore} to {d.PayrollAfter}");
                }
            }
        }
    }
}
