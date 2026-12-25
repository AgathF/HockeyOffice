using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Reflection;
using System.Security.Cryptography;
using HockeyOffice;
using static Acceptance17.Read17;

namespace Acceptance17
{
    static class Probe17
    {
        static StreamWriter log;
        static string Value(object v)=>(Convert.ToString(v)??"").Replace(';',',').Replace('\n',' ').Replace('\r',' ');
        static void Row(params object[] v)=>log.WriteLine(string.Join(";",v.Select(Value)));
        static string Hash(string path)
        {
            using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
        }
        static void Check(bool test,string msg){if(!test)throw new InvalidDataException(msg);}
        static string Fields(object obj)
        {
            if(obj==null)return "";
            return string.Join("|",obj.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public)
                .Where(f=>f.FieldType.IsPrimitive||f.FieldType.IsEnum||f.FieldType==typeof(string))
                .OrderBy(f=>f.Name,StringComparer.Ordinal).Select(f=>f.Name+"="+Value(f.GetValue(obj))));
        }
        static void Measure(Career c,int day,int seed,int offset)
        {
            Check(c.Club==0 && c.Room==null && c.Day==day && c.Date==new DateTime(2026,8,1).AddDays(day)
                && !(bool)Get(c,"Dynamic7") && !c.DelegateDepth && !c.AutoDraft84 && c.BargainingSeed==seed && c.Finance65.Length==84 && c.Finance65.All(x=>x.Version==2) && c.Fund16.Version==1
                && c.SkillsHash341=="8cb6c3bf599259d86b3b09e03a40045d0b72dcb91490e31eb219515e4b30df23"
                && c.OpeningHash11=="0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac"
                && c.DataStamp11=="f937a3a536ec78c2136f00b6e5877f972d64f0f630f127e6f4d1f5de40ea7eb2","world day "+day);
            Row("world",day,c.Club,seed,Get(c,"Dynamic7"),c.DelegateDepth,c.AutoDraft84,c.Transactions41.Count,c.Fund16.Journal.Sum(x=>x.Amount));
            foreach(var p in c.Offices62.Where(x=>x.Team>=0&&x.Team<=21).OrderBy(x=>x.Team))
            {
                Row("plan",day,p.Team,p.Course,p.LastMarket,p.Review,p.Warnings,Fields(p.Manager),Fields(p));
                foreach(var rec in BoardState(p))Row("board",day,p.Team,rec.GetType().Name,Fields(rec));
            }
            foreach(var t in Enumerable.Range(0,84)){
                var a=c.Accounts[t];
                var coach=c.StaffDeals.FirstOrDefault(x=>x.Club==t && x.Role==0);
                Row("club",day,t,Cash17(c,t),a.Unpaid73,a.Debt,a.Paid73,a.Accrued73,Fields(coach),a.Journal.Count);
            }
            foreach(var b in c.AgentOffers.OrderBy(x=>x.Club).ThenBy(x=>x.PlayerId))
                Row("bid",day,b.Club,b.PlayerId,b.Wage,b.Signing,b.Years,b.Due,b.Role);
            foreach(var d in c.Transactions41.Skip(offset)){
                Row("deal",day,d.Day,d.Id,d.Kind,d.Buyer,d.Seller,d.Player,d.Other,d.Fee,d.Wage,d.Signing,d.End,
                    d.Public5?.Name,d.Public5?.ReturnName,d.CashBefore,d.CashAfter,d.ForecastBefore,d.ForecastAfter,
                    d.SellerCashBefore,d.SellerCashAfter,d.PayrollBefore,d.PayrollAfter,d.FutureBefore,d.FutureAfter,d.OtherWage);
                if(d.Public5?.Extra!=null)foreach(var x in d.Public5.Extra)Row("extra",day,d.Id,x.Kind,x.Reverse,x.Player,x.Name);
            }
            foreach(var p in c.Players.Where(p=>p.Team>=1&&p.Team<=21 && !p.Retired && !p.InSystem)
                .OrderBy(p=>p.Id,StringComparer.Ordinal))
                Row("player",day,p.Team,p.Id,p.Position,p.Overall,p.Wage,p.ReturnDay,p.ContractEnd41,p.NextTerm41,p.NextWage41,p.Role);
            if(day==0)foreach(var p in c.Players.Concat(c.Farm).Concat(c.Reserve82).Concat(c.Youth41))
                Row("origin",day,p.Id,p.Position,p.Team,p.Overall,p.Wage);
            if(day==0)foreach(var t in Enumerable.Range(0,84))Row("name",day,t,((string[])Get(GameType("Hockey"),"Clubs"))[t]);
            log.Flush();
        }
        static int Main(string[] args)
        {
            try{
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                Check(args.Length==4 && Hash(typeof(Career).Assembly.Location)==args[0],"Windows pin");
                string root=Path.GetFullPath(args[1]);
                Check(!Directory.Exists(root) && Environment.GetEnvironmentVariable("HOCKEY_FINANCE_RC10")==null,"clean profile");
                Directory.CreateDirectory(root);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"home"));
                int seed=int.Parse(args[2]),reload=int.Parse(args[3]);
                using(log=new StreamWriter(Path.Combine(root,"observed.csv"),false,new UTF8Encoding(false)))
                using(var trace=new StreamWriter(Path.Combine(root,"local.csv"),false,new UTF8Encoding(false))){
                    var c=Start(0,seed);
                    int n=c.Transactions41.Count;
                    string[] prev={};
                    var timer=new Stopwatch();
                    for(int i=0;i<=21;i++){
                        if(i>0){timer.Start();c.Advance();timer.Stop();}
                        Measure(c,i,seed,n);
                        n=c.Transactions41.Count;
                        var q=((IEnumerable<string>)Get(c,"Decisions62")).ToArray();
                        int shared=Math.Min(prev.Length,q.Length);
                        while(shared>0&&!prev.Skip(prev.Length-shared).SequenceEqual(q.Take(shared)))shared--;
                        foreach(var s in q.Skip(shared))trace.WriteLine(i+";"+Value(s));
                        prev=q;
                        if(i==reload){
                            var file=Path.Combine(root,"before.xml");
                            Saves.Write(c,file);
                            c=Saves.Read(file);
                            prev=new string[0];
                        }
                    }
                    log.Close();trace.Close();
                    File.WriteAllText(Path.Combine(root,"done"),timer.Elapsed.TotalMilliseconds.ToString("R")+";"+Hash(Path.Combine(root,"observed.csv")));
                }
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
