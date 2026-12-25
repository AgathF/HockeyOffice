using static Acceptance17.Read17;
using static HockeyOffice.Windows17;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // One process, one solo career. Only this file issues commands.
    internal static partial class Rc12CareerStudy
    {
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
        static readonly string Bin = AppDomain.CurrentDomain.BaseDirectory;
        static string segment, mode, identity, parent, variant, pending;
        static int club, seed, start, end, interval;
        static bool dynamic;
        static int financeVersion=1;
        static int ExpectedFormat=>int.Parse(File.ReadAllText(Path.Combine(Bin,"schema.txt")));
        // The schedule source (CF1) and the serialized book have separate schemas.
        static readonly string Product=FileVersionInfo.GetVersionInfo(typeof(Career).Assembly.Location).ProductVersion;
        static readonly bool Integrated=Product=="0.42.0-rc16-integration" || Product=="0.42.0-rc17-ai";
        static int LedgerVersion => Integrated ? 2 : financeVersion;
        static Career c;
        static StreamWriter log;
        static readonly Stopwatch wall = Stopwatch.StartNew();
        static double loadMs;
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidDataException(reason);
        }
        static string Hex(byte[] value)=>BitConverter.ToString(value).Replace("-","").ToLowerInvariant();
        static string Hash(Stream stream)
        {
            using(var sha=SHA256.Create())return Hex(sha.ComputeHash(stream));
        }
        static string FileHash(string path){using(var input=File.OpenRead(path))return Hash(input);}
        static string S(object x)=> x is double d?d.ToString("R"):x is bool b?(b?"1":"0"):
            (Convert.ToString(x)??"").Replace(';',',').Replace('\r',' ').Replace('\n',' ');
        static string Line(params object[] v)=>string.Join(";",v.Select(S));
        static void Row(params object[] v)=>log.WriteLine(Line(v));
        static void OrderOk(Career game,object order)
        {
            var r=Call(GameType("Decision231"),"Local",game,order);
            Check((bool)Get(r,"Ok") && !(bool)Get(r,"Repeat"),"order "+Get(order,"Kind")+" "+Get(r,"Text"));
        }
        static void Configure()
        {
            Check(c.Day==0 && c.Date==new DateTime(2026,8,1),"Opening date");
            var shop=c.Accounts[club].Retail6;
            Check(!shop.DelegateDeals && !shop.AutoStock && !shop.DelegatePrices,"Office not manual at opening");
            if(!c.DelegateDepth)OrderOk(c,Call(Call(GameType("Order"),"Local",c,"help"),"Confirmed"));
            if(dynamic && !c.Dynamic())OrderOk(c,Call(Call(Call(GameType("Order"),"Local",c,"dynamic24"),"With",1),"Confirmed"));
            if(IsNorth(club) && !c.AutoDraft84)
            {
                var draft=Call(Call(GameType("Order"),"Local",c,"auto84"),"With",1);
                draft.GetType().GetField("Years").SetValue(draft,c.Draft84.Year);
                OrderOk(c,draft);
            }
            if(mode=="delegated")
                foreach(var k in new[]{"budget/sponsors","budget/stock","budget/prices"})
                    OrderOk(c,Call(GameType("Order"),"ClubLocal231",c,k,new[]{1}));
            if(mode=="commerce10")
                foreach(var k in new[]{"partners/auto","store/auto"})
                    OrderOk(c,Call(GameType("Order"),"ClubLocal231",c,k,new[]{1}));
        }
        static string Field(Career game,string name)=>
            (string)typeof(Career).GetField(name)?.GetValue(game);
        static void World(Career g,int day)
        {
            Check(g.Day==day && g.Date==Epoch.AddDays(day) && day>=August(g.SeasonYear) &&
                day<August(g.SeasonYear+1) && g.Room==null && g.HasNhl82 && g.World73 &&
                g.Offices().Distinct().Count()==84 && !(bool)Get(GameType("ContractPolicy42"),"Bonuses"),"Day or world");
            Check(g.BargainingSeed==seed && g.Club==club && g.Dynamic()==dynamic,"Wrong seed / club / dynamic");
            int ledger=LedgerVersion;
            Check((bool)Get(g,"Active65") && g.Finance65.Length==84 && g.Finance65.All(x=>x.Version==ledger),"Inactive G6.5 or wrong ledger schema");
            const string raw61="8cb6c3bf599259d86b3b09e03a40045d0b72dcb91490e31eb219515e4b30df23";
            const string raw6="8bab020b209b02660f9eef7df434e9a74a1431a1b91f97c389759aebcd96c2a2";
            const string moves="0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac";
            bool full=variant=="full";
            Check(g.SkillsVersion341==(string)Get(GameType("OpeningSkills341"),"Schema") && g.SkillsHash341==(full?raw61:raw6) &&
                (full?Field(g,"OpeningHash11")==moves && Field(g,"DataStamp11")==FileHash(Path.Combine(Bin,"Snapshots11.json"))
                :Field(g,"DataStamp11")==null && Field(g,"OpeningHash11")==null),"Wrong world snapshot");
            var shop=g.Accounts[club].Retail6;
            Check(g.DelegateDepth && g.AutoDraft84==IsNorth(club) &&
                shop.DelegateDeals==(mode!="manual") && shop.AutoStock==(mode!="manual") &&
                shop.DelegatePrices==(mode=="delegated"),"Delegation mismatch");
            Check(g.LastAccrual41==g.Day,"Accrual day mismatch");
        }
        static void Begin()
        {
            pending=Directory.CreateDirectory(Path.Combine(segment,"pending-"+Guid.NewGuid().ToString("N"))).FullName;
            log=new StreamWriter(Path.Combine(pending,"rows.csv"),false,Utf8,65536);
        }
        static void Seal(string status)
        {
            var timer=Stopwatch.StartNew();
            World(c,c.Day);
            c.Validate65();
            Payroll(c);
            var before=State(c);
            string tmp=Path.Combine(pending,"slot.tmp");
            double prep=timer.Elapsed.TotalMilliseconds;
            timer.Restart();
            Saves.Write(c,tmp);
            using(var f=File.Open(tmp,FileMode.Open,FileAccess.Write))f.Flush(true);
            double write=timer.Elapsed.TotalMilliseconds;
            timer.Restart();
            var copy=Saves.Read(tmp);
            double read=timer.Elapsed.TotalMilliseconds;
            timer.Restart();
            World(copy,c.Day);
            Check(copy.Format84==ExpectedFormat,"save schema");
            var after=State(copy);
            foreach(var pair in before)
                Check(pair.Value==after[pair.Key],"Roundtrip "+pair.Key+" at day "+c.Day+
                    " "+pair.Value+" != "+after[pair.Key]);
            foreach(var pair in before)Row("state",c.Day,pair.Key,pair.Value);
            File.Move(tmp,Path.Combine(pending,"slot.xml"));
            string slot=Path.Combine(pending,"slot.xml");
            string digest=FileHash(slot);
            log.Dispose();log=null;
            string rows=FileHash(Path.Combine(pending,"rows.csv"));
            using(var proc=Process.GetCurrentProcess())
            {
                string receipt=Line("rc12.1",identity,parent,start,c.Day,status,digest,rows,
                    new FileInfo(slot).Length,write,read,prep+timer.Elapsed.TotalMilliseconds,
                    proc.WorkingSet64,proc.PeakWorkingSet64,wall.Elapsed.TotalMilliseconds,loadMs);
                File.WriteAllText(Path.Combine(pending,"seal"),receipt+"\n",Utf8);
            }
            string link=FileHash(Path.Combine(pending,"seal"));
            Directory.Move(pending,Path.Combine(segment,"day-"+c.Day.ToString("D5")));
            parent=link;start=c.Day;
            Console.WriteLine(Line("verified",c.Date.ToString("yyyy-MM-dd"),status,"slot",digest,
                "write_ms",Math.Round(write),"read_ms",Math.Round(read)));
            // Verification never replaces the running world. Only a new process loads a checkpoint.
        }
        static string HaltReason()=>c.PauseDraft84()??(IsNorth(club)?c.RegistrationForAdvance15(club):null);
        static void Run(string source,string expected)
        {
            if(start<0)
            {
                Check(source=="-" && parent=="root","Opening only");
                c=Start(club,seed);
                Configure();
                World(c,0);
                Begin();
                Observe(true);
                Seal("opening");
            }
            else
            {
                Check(FileHash(source)==expected && Path.GetFileName(source)=="slot.xml","Checkpoint SHA");
                var watch=Stopwatch.StartNew();
                c=Saves.Read(source);
                loadMs=watch.Elapsed.TotalMilliseconds;
                World(c,start);
                Check(c.Format84==ExpectedFormat,"Old slot");
                c.Validate65();
                VerifySourceState(source);
                ResumeJournal13();
                Resume17();
                Console.WriteLine(Line("resume",start,expected,"load_ms",Math.Round(loadMs)));
            }
            if(start==end)return;
            Begin();
            while(c.Day<end)
            {
                string issue=HaltReason();
                if(issue!=null)
                {
                    Row("failure",c.Day,issue);
                    if(c.Day>start)Seal("blocked");
                    throw new InvalidOperationException(issue);
                }
                int previous=c.Day,y=c.SeasonYear;
                var clock=Stopwatch.StartNew();
                AdvanceObserved14();
                double elapsed=clock.Elapsed.TotalMilliseconds;
                clock.Restart();
                World(c,previous+1);
                bool boundary=c.Day==August(y+1);
                Check(c.SeasonYear==y+(boundary?1:0),"Season change");
                Observe(false);
                issue=HaltReason();
                if(issue!=null)Row("failure",c.Day,issue);
                bool stop=File.Exists(Path.Combine(segment,"..","STOP"));
                Row("day",c.Day,y,elapsed,clock.Elapsed.TotalMilliseconds,boundary,GC.GetTotalMemory(false));
                log.Flush();
                // Preserve both sides of the filing date even with a large interval.
                bool filing=IsNorth(club) && c.Date==Rules.Filing(c.SeasonYear).AddDays(-1);
                if(c.Day==end || boundary || c.Day+1==August(c.SeasonYear+1) || filing || c.Day-start>=interval || issue!=null || stop)
                {
                    Seal(issue!=null?"blocked":boundary?"annual":stop?"paused":"verified");
                    if(issue!=null)throw new InvalidOperationException(issue);
                    if(stop || c.Day==end)return;
                    Begin();
                }
            }
        }
        static void Inputs()
        {
            var assembly=typeof(Career).Assembly;
            Console.WriteLine(Line("version",FileVersionInfo.GetVersionInfo(assembly.Location).ProductVersion));
            foreach(string k in assembly.GetManifestResourceNames().OrderBy(x=>x,StringComparer.Ordinal))
                using(var f=assembly.GetManifestResourceStream(k))Console.WriteLine(Line("resource",k,Hash(f)));
            Check(Profiles.Length==84 && (long)Call(typeof(Career),"Cost85",0,100)==100000000 && (long)Call(typeof(Career),"Cost85",82,100)==10000000 &&
                Scale(0)==1m && Scale(82)==10m,"RUB / USD / FX100");
        }
        static int Limit14(bool matrix,bool four)=>matrix?August(four?2030:2036):31;
        static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Utf8;
            try
            {
                Check(Environment.GetEnvironmentVariable("HOCKEY_FINANCE_RC10")==null,"Legacy override");
                if(args.Length==1 && args[0]=="check-horizon")
                {
                    int last=Limit14(true,true);
                    Check(last==1461 && Limit14(true,false)==3653 && Limit14(false,true)==31 &&
                        Epoch.AddDays(last)==new DateTime(2030,8,1) &&
                        Epoch.AddDays(last+1)==new DateTime(2030,8,2),"Season boundaries");
                    Console.WriteLine("PASS 1461 / 3653 / 31");return 0;
                }
                if(args.Length==1 && args[0]=="check-forfeit"){CheckForfeit14();return 0;}
                if(args.Length==2 && args[0]=="self17"){ValidateControls17(args[1]);return 0;}
                if(args.Length==5 && args[0]=="spot17"){Spot17(args[1],args[2],args[3],int.Parse(args[4]));return 0;}
                if(args.Length==1 && args[0]=="inputs"){Inputs();return 0;}
                if(args.Length==3 && args[0]=="beyond14"){Beyond14(args[1],args[2]);return 0;}
                if(args.Length==3 && args[0]=="direct14"){Direct14(args[1],args[2]);return 0;}
                if(args.Length==3 && args[0]=="compare"){Compare(args[1],args[2]);return 0;}
                Check(args.Length==14 || args.Length==15,"Use tools/RC12Checks/rc12.mjs");
                if(args.Length==15)
                    Check(args[14].StartsWith("CF") && int.TryParse(args[14].Substring(2),out financeVersion) &&
                        financeVersion>0 && args[13]!="accepted","Finance version or horizon");
                bool four=args[13]=="accepted4";
                Check(!four || args.Length==15 && Product=="0.42.0-rc17-ai","Wrong game for four seasons");
                segment=Path.GetFullPath(args[0]);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(segment,"home"));
                variant=args[1];identity=args[2];mode=args[3];seed=int.Parse(args[4]);
                club=int.TryParse(args[5],out int t)?t:Rules.Team(args[5]);
                dynamic=args[6]=="1";start=int.Parse(args[7]);end=int.Parse(args[8]);interval=int.Parse(args[9]);
                parent=args[10];
                bool matrix=(four || args[13]=="accepted") && variant=="full" && mode=="delegated";
                Check(matrix || args[13]=="short","Invalid study scope");
                Check((variant=="full" || variant=="finance") && new[]{"manual","delegated","commerce10"}.Contains(mode) &&
                    start>=-1 && end>=Math.Max(0,start) && end<=Limit14(matrix,four) &&
                    interval>=1 && interval<=366,"Out of scope");
                using(File.Open(Path.Combine(segment,"..","writer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                    Run(args[11],args[12]);
                return 0;
            }
            catch(Exception e)
            {
                if(segment!=null)File.WriteAllText(Path.Combine(segment,"error.txt"),
                    Line(c?.Day??start,e.GetType().Name,e.Message)+"\n"+e,Utf8);
                Console.Error.WriteLine(e);
                return 1;
            }
            finally{log?.Dispose();}
        }
    }
}
