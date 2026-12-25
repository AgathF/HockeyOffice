using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;
using static Acceptance17.Read17;
namespace Acceptance17
{
    // Projections and a single legal command on isolated copies, outside the scored runs.
    static class Savings
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidDataException(what);}
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            int day=int.Parse(args[0]),end=int.Parse(args[1]);
            var root=Path.GetFullPath(args[2]);var file=Path.Combine(root,"input.xml");
            bool save=args[3]=="cuts";
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,args[3]));
            var c=Saves.Read(file);
            Check(c.Club==0 && c.BargainingSeed==42191 && c.Day==day && c.Room==null,"K1");
            var list=new[]{6,8,11,13,16,17,12};
            var start=c.Accounts.Select(a=>a.Journal.Count).ToArray();
            using(var log=new StreamWriter(Path.Combine(root,args[3]+".csv"),false,new UTF8Encoding(false))){
                void Row(params object[] o)=>log.WriteLine(string.Join(";",o));
                void Look(int t,string step){
                    var a=c.Accounts[t];
                    var p=Call(c,"Project65",t,end-day);
                    var x=(long[])Get(p,"Parts");
                    var q=Get(p,"Plan");
                    Check(x.Take(8).Sum()==x[8],"project components");
                    Row("look",c.Day,t,step,x[0],x[1],x[2],x[3],-x[4],-x[5],-x[6],-x[7],x[8],Get(q,"Low"),Get(q,"Payroll"),Get(q,"Charges"),
                        a.Unpaid73,a.Debt,Call(c,"FundDebt16",t),Call(c,"AnnualWages",t),a.Transport,a.CampMode);
                }
                foreach(int t in list)Look(t,"original");
                if(save)foreach(int t in new[]{11,16}){
                    var result=Call(c,"Economy16",Call(c,"Computer232",t),true);
                    Row("order",c.Day,t,Get(result,"Applied"),Call(c,"Economy16",t));
                }
                foreach(int t in list)Look(t,"opening");
                for(int d=day+1;d<=end;d++){
                    c.Advance();Check(c.Day==d && !c.PendingFixtures,"halt");
                    foreach(int t in list){
                        var a=c.Accounts[t];var flow=a.Journal.Skip(start[t]).ToArray();
                        start[t]+=flow.Length;
                        Row("day",d,t,Cash17(c,t),a.Unpaid73,a.Debt,Call(c,"FundDebt16",t),a.Transport,a.CampMode,
                            flow.Sum(e=>e.Salary),flow.Sum(e=>e.Due73),flow.Sum(e=>e.FundFlow16),
                            flow.Sum(e=>e.Travel),flow.Sum(e=>e.Camp),flow.Sum(e=>e.StaffCost),flow.Sum(e=>e.Investment),
                            flow.Sum(e=>e.Partners),flow.Sum(e=>e.Net),Call(c,"AnnualWages",t));
                    }
                }
                Call(c,"Validate65");
            }
        }
    }
}
