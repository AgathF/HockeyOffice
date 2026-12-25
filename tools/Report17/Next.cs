using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;
using static Acceptance17.Read17;

namespace Acceptance17
{
    static class Next
    {
        static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var target=Path.GetFullPath(args[1]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(target,"home"));
            var c=Saves.Read(args[0]);
            Check(c.Club==0 && c.Room==null && c.BargainingSeed==42191,"K1");
            if(args[2]=="prepare"){
                Check(c.Day==30,"opening");
                c.Advance();c.Advance();Check(c.Day==32,"before decision");
                Saves.Write(c,Path.Combine(target,"before.xml"));
                return;
            }
            Check(c.Day==32,"day before");
            using(var log=new StreamWriter(Path.Combine(target,"ledger.csv"),false,new UTF8Encoding(false))){
                void Row(params object[] o)=>log.WriteLine(string.Join(";",o.Select(v=>Convert.ToString(v).Replace(';',','))));
                foreach(int i in new[]{32,33,34,35}){
                    int j=c.Transactions41.Count;var index=c.Accounts.Select(a=>a.Journal.Count).ToArray();
                    if(i!=32)c.Advance();
                    Check(c.Day==i,"clock");
                    foreach(int t in new[]{6,11,15}){
                        var a=c.Accounts[t];var p=c.Offices62.Single(x=>x.Team==t);
                        Row("balance",i,t,Cash17(c,t),a.Unpaid73,a.Debt,a.Accrued73,p.Course,
                            c.Players.Where(x=>x.Team==t&&!x.Retired).Sum(x=>x.Wage),index[t]);
                        foreach(var e in a.Journal.Skip(index[t]))
                            Row("flow",i,t,e.Day,e.Net,e.Salary,e.Travel,e.Trace65.Source);
                    }
                    foreach(var d in c.Transactions41.Skip(j).Where(x=>new[]{6,11,15}.Contains(x.Buyer) || x.Seller==11))
                        Row("move",i,d.Buyer,d.Seller,d.Kind,d.Player,d.Other,d.Fee,d.Wage,d.OtherWage,
                            d.CashAfter-d.CashBefore,d.SellerCashAfter-d.SellerCashBefore,d.FutureBefore,d.FutureAfter);
                }
                Call(c,"Validate65");
            }
        }
    }
}
