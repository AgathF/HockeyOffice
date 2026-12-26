using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using HockeyOffice;

class Run28
{
    static Type T(string name)=>typeof(Career).Assembly.GetType("HockeyOffice."+name,true);
    static object Call(object owner,string name,params object[] args)
    {
        var type=owner as Type??owner.GetType();
        var flags=BindingFlags.Public|BindingFlags.NonPublic|(owner is Type?BindingFlags.Static:BindingFlags.Instance);
        return type.GetMethods(flags).Single(m=>m.Name==name && m.GetParameters().Length==args.Length)
            .Invoke(owner is Type?null:owner,args);
    }
    static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    static void Configure(Career c,bool dynamic)
    {
        void Submit(object cmd)
        {
            object a=Call(T("Decision231"),"Local",c,cmd,null);
            Check((bool)a.GetType().GetField("Ok").GetValue(a),"opening order "+a.GetType().GetField("Text").GetValue(a));
        }
        object Order(string k)=>Call(T("Order"),"Local",c,k,null);
        if(!c.DelegateDepth)Submit(Call(Order("help"),"Confirmed"));
        if(dynamic && !c.Leagues.Enabled)Submit(Call(Call(Order("dynamic24"),"With",1,false,null),"Confirmed"));
        if(c.Club>=52 && !c.AutoDraft84){
            var d=Call(Order("auto84"),"With",1,false,null);
            d.GetType().GetField("Years").SetValue(d,c.Draft84.Year);
            Submit(d);
        }
        foreach(string k in new[]{"budget/sponsors","budget/stock","budget/prices"})
            Submit(Call(T("Order"),"ClubLocal231",c,k,new[]{1}));
        var shop=c.Accounts[c.Club].Retail6;
        Check(shop.DelegatePrices && shop.DelegateDeals && shop.AutoStock,"shop");
    }
    static string root;
    static StreamWriter daily,changes;
    static string[] control=new string[52];
    static Career Seal(Career c)
    {
        string file=Path.Combine(root,c.Day+".xml");
        var sw=Stopwatch.StartNew();
        Saves.Write(c,file);
        long write=sw.ElapsedMilliseconds;
        sw.Restart();
        var b=Saves.Read(file);
        long read=sw.ElapsedMilliseconds;
        Check(c.Day==b.Day && c.Club==b.Club && c.Players.Count==b.Players.Count &&
            c.SeasonYear==b.SeasonYear && c.Pensions19.Count==b.Pensions19.Count &&
            c.Transactions41.Count==b.Transactions41.Count && c.Exits9.Count==b.Exits9.Count &&
            c.Youth41.Count==b.Youth41.Count,"roundtrip");
        for(int i=0;i<84;i++){
            var x=c.Accounts[i];var y=b.Accounts[i];
            Check(x.Unpaid73==y.Unpaid73 && x.Debt==y.Debt && x.Journal.Count==y.Journal.Count &&
                x.Remainder==y.Remainder && x.Accrued73==y.Accrued73 && x.Paid73==y.Paid73,"balance "+i);
        }
        Console.WriteLine("SAVE {0} {1} {2} {3} {4} {5}",c.Day,new FileInfo(file).Length,write,read,
            Process.GetCurrentProcess().WorkingSet64,Process.GetCurrentProcess().PeakWorkingSet64);
        return b;
    }
    static void Observe(Career c,double ms)
    {
        long sum=0;int n=0;
        for(int i=0;i<84;i++){
            long debt=c.Accounts[i].Unpaid73;
            if(debt>0){n++;sum+=debt;changes.WriteLine("{0};{1};wage;{2}",c.Day,i,debt);}
            if(i>=52)continue;
            var phase=c.Finance65[i].Control?.Phase.ToString()??"none";
            if(phase!=control[i]){
                if(phase!="none"||control[i]!=null)changes.WriteLine("{0};{1};stage;{2}",c.Day,i,phase);
                control[i]=phase;
            }
        }
        changes.Flush();
        daily.WriteLine("{0};{1};{2:F3};{3};{4};{5};{6};{7}",c.Day,c.SeasonYear,ms,n,sum,c.Transactions41.Count,c.Pensions19.Count,GC.GetTotalMemory(false));
    }
    [STAThread] static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        Career c=null;
        try{
            root=Path.GetFullPath(args[0]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            int seed=int.Parse(args[1]),end=int.Parse(args[4]);
            int club=int.TryParse(args[2],out int id)?id:(int)Call(T("NhlRules82"),"Team",args[2]);
            bool dyn=args[3]=="1";
            Check(!File.Exists(Path.Combine(root,"days.csv")),"existing profile");
            daily=new StreamWriter(Path.Combine(root,"days.csv")){AutoFlush=true};
            changes=new StreamWriter(Path.Combine(root,"changes.csv"));
            daily.WriteLine("day;year;ms;unpaidClubs;unpaid;deals;pensions;managedBytes");
            changes.WriteLine("day;club;event;value");
            if(args.Length>5)c=Saves.Read(Path.GetFullPath(args[5]));
            else {
                c=(Career)Call(typeof(Career),"NewOffice31",club,(int?)seed,true,false);
                Configure(c,dyn);
            }
            Console.WriteLine("START {0} {1} {2} {3}",club,seed,dyn,c.Day);
            Observe(c,0);
            if(args.Length<=5)c=Seal(c);
            var zero=new DateTime(2026,8,1);
            while(c.Day<end){
                int before=c.Day;
                string halt=(string)Call(c,"PauseDraft84")??(club>=52?(string)Call(c,"RegistrationForAdvance15",club):null);
                if(halt!=null){
                    if(!File.Exists(Path.Combine(root,c.Day+".xml")))Seal(c);
                    throw new InvalidOperationException(halt);
                }
                var sw=Stopwatch.StartNew();
                c.Advance();
                sw.Stop();
                var date=zero.AddDays(before+1);
                Check(c.Day==before+1 && c.SeasonYear==date.Year-(date.Month<8?1:0) && c.Club==club &&
                    c.BargainingSeed==seed && c.Leagues.Enabled==dyn && c.DelegateDepth && c.AutoDraft84==(club>=52) &&
                    c.Finance65.Length==84 && c.LastAccrual41==c.Day,"world");
                Observe(c,sw.Elapsed.TotalMilliseconds);
                if(c.Day%90==0 || date.Month==7 && date.Day==31 || date.Month==8 && date.Day==1 || c.Day==end)c=Seal(c);
            }
            Console.WriteLine("PASS "+c.Day);
            return 0;
        }catch(Exception e){Console.WriteLine("FAIL day "+c?.Day+" "+e);return 1;}
        finally{daily?.Dispose();changes?.Dispose();}
    }
}
