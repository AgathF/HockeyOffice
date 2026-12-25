using System;
using System.IO;
using System.Linq;
using static Acceptance17.Read17;
using static HockeyOffice.Windows17;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        static void ValidateControls17(string folder)
        {
            Check(!Directory.Exists(folder),"new control folder");
            Directory.CreateDirectory(folder);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",folder);
            // Synthetic maturity inputs analogous to the shipping game's FinanceChecks65.
            // These careers and ledgers are never used as performance or incidence observations.
            foreach(bool reversed in new[]{false,true}){
                c=Start(0,42191);
                void Mature(int day,int team,long amount,long balance)
                {
                    c.Day=day;
                    var a=c.Accounts[team];a.Accrued73+=amount-a.Accrued;a.Accrued=amount;
                    var charge=(long)Call(c,"Charge65",team,amount);
                    Call(c,"Post",team,new ClubEntry{Day=day,Costs=c.Money(team)-balance-charge,Description="Synthetic cost"});
                    Call(c,"Mature65",team);
                }
                Mature(15,3,240000000,-500000000);
                Mature(20,2,319000000,-500000000);
                Mature(25,0,175000000,-3000000);
                c.Day=55;
                int[] teams={0,2,3};
                if(reversed)Array.Reverse(teams);
                foreach(int t in teams){
                    var actor=t==0?Call(c,"Local232"):Call(c,"Computer232",t);
                    Call(c,"Economy16",actor,true);
                    Check((bool)Get(Call(c,"ApplyFund16",actor,319000000,true),"Applied"),"queue "+t);
                    Check(!(bool)Get(Call(c,"ApplyFund16",actor,1,true),"Applied"),"second application");
                }
                Call(c,"DecideFundDay16");Call(c,"DecideFundDay16");
                Call(c,"ValidateFund16");VerifyFund17(c);
                long Debt(int t)=>(long)Call(c,"FundDebt16",t);
                Check(Debt(3)==240000000 && Debt(2)==250000000 && Debt(0)==10000000 &&
                    c.Accounts[2].Unpaid73==69000000 && c.Money(2)==-500000000 &&
                    (long)Get(c.Fund16,"Free")==0,"fund queue result");
                void Reject(Action change,Action restore,string label)
                {
                    change();bool caught=false;
                    try{VerifyFund17(c);}catch(InvalidDataException){caught=true;}finally{restore();}
                    Check(caught,"accepted invalid "+label);VerifyFund17(c);
                }
                var b=c.Fund16;
                var r=b.Requests.Single(x=>x.Team==2);
                Reject(()=>b.Journal.Add(b.Journal[0]),()=>b.Journal.RemoveAt(b.Journal.Count-1),"second seed");
                Reject(()=>b.Requests.Add(r),()=>b.Requests.RemoveAt(b.Requests.Count-1),"duplicate claim");
                Reject(()=>r.Parts[2].Due++,()=>r.Parts[2].Due--,"maturity");
                Reject(()=>r.Approved++,()=>r.Approved--,"limit");
                Reject(()=>r.Reserved++,()=>r.Reserved--,"overcommit");
                Console.WriteLine(Line("PASS synthetic",reversed,Debt(3),Debt(2),Debt(0),"5 corruptions rejected"));
            }
        }
    }
}
