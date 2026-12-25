using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using HockeyOffice;
using static Acceptance17.Read17;

namespace Acceptance17
{
    // These are strictly copies, outside the scored runs. Never restore one into a matrix.
    static class Controls
    {
        static StreamWriter log;
        static readonly int[] teams={0,4,6,8,11,12,13,16,20};
        static void Row(params object[] v)=>log.WriteLine(string.Join(";",v.Select(x=>
            (Convert.ToString(x)??"").Replace(';',',').Replace('\n',' ').Replace('\r',' '))));
        static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
        static void Set(object o,string field,object value)=>o.GetType()
            .GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(o,value);
        static void ReadDay(Career c,int[] counts,int events)
        {
            foreach(int t in teams){
                var a=c.Accounts[t];var b=c.Finance65[t];var p=c.Offices62.Single(x=>x.Team==t);
                var coach=c.StaffDeals.FirstOrDefault(x=>x.Club==t && x.Role==0);
                var debt=c.Fund16.Requests.Where(x=>x.Team==t).SelectMany(x=>x.Parts).Sum(x=>x.Amount-x.Paid);
                var bills=b.Bills.Where(x=>x.Source=="pay" && x.Value<x.Paid).ToArray();
                Check(-bills.Sum(x=>x.Value-x.Paid)==a.Unpaid73,"arrears");
                Row("stock",c.Day,t,Cash17(c,t),a.Unpaid73,a.Debt,debt,a.Accrued73,a.Paid73,a.Transport,a.CampMode,
                    p.Course,p.Warnings,p.Review,p.RenewDay,coach?.Name,coach?.Until,bills.Select(x=>c.Day-x.Due).DefaultIfEmpty().Max(),
                    c.Players.Where(x=>x.Team==t&&!x.Retired).Sum(x=>x.Wage),c.Leagues.Reviews.LastOrDefault()?.Stage);
                foreach(var e in a.Journal.Skip(counts[t]))
                    Row("entry",c.Day,t,e.Day,e.Trace65.Source,e.Trace65.Contract,e.Net,e.FundFlow16,e.Salary,e.Due73,
                        e.League,e.Partners,e.Travel,e.Camp,e.Investment,e.StaffCost,e.Founder,e.Region,e.Trace65.WageFund16);
                counts[t]=a.Journal.Count;
                if(c.Leagues.Reviews.Any(x=>x.Year==c.SeasonYear&&x.Stage==4)){
                    var v=c.Leagues.Reviews.Single(x=>x.Year==c.SeasonYear).Cases.Single(x=>x.Team==t);
                    Row("license",c.Day,t,v.Decision,v.Arrears,v.Plan,v.Funds,v.Finance16?.Principal);
                }
            }
            foreach(var d in c.Transactions41.Skip(events).Where(d=>teams.Contains(d.Buyer)||teams.Contains(d.Seller)))
                Row("move",c.Day,d.Buyer,d.Kind,d.Player,d.Other,d.Seller,d.Fee,d.Wage,d.End,d.CashBefore,d.CashAfter,d.FutureBefore,d.FutureAfter);
        }
        static void Replay(Career c,int steps,bool economy)
        {
            var n=c.Accounts.Select(a=>a.Journal.Count).ToArray();int start=c.Day;
            int events=c.Transactions41.Count;
            ReadDay(c,n,events);
            if(economy){
                foreach(int t in teams.Where(x=>x!=c.Club)){
                    var command=Call(c,"Economy16",Call(c,"Computer232",t),true);
                    Row("economy",c.Day,t,Get(command,"Applied"));
                }
            }
            for(int i=1;i<=steps;i++){
                c.Advance();Check(c.Day==start+i,"halt");ReadDay(c,n,events);events=c.Transactions41.Count;
            }
            Call(c,"Validate65");
        }
        // RC16 staff rule unit inputs: no direct edit to warning, recommendation, hiring or payment.
        static void Bench(Career c,string mode)
        {
            int t=mode=="human"?0:4;
            if(mode!="cash")c.Cash[t]+=600;
            else c.Cash[t]=0;
            var a=c.Offices62.Single(x=>x.Team==t);
            var s=Call(c,"SnapshotFor62",t);
            int target=mode=="youth"?17:3;
            Set(s,"Target",target);
            a.Year=c.SeasonYear;
            void Review(string phase,int games,int rank,double trend,int injured)
            {
                Set(s,"Rank",rank);Set(s,"Games",games);Set(s,"Points",games/2);Set(s,"Trend",trend);Set(s,"Injured",injured);
                var old=c.StaffDeals.FirstOrDefault(x=>x.Club==t&&x.Role==0);
                long before=Cash17(c,t);
                int exit=(int)Call(c,"Severance62",old);
                var changed=(bool)Call(c,"HeadReview62",s,true);
                var next=c.StaffDeals.FirstOrDefault(x=>x.Club==t&&x.Role==0);
                Row("bench",c.Day,t,mode,phase,target,games,rank,trend,injured,a.Course,a.Warnings,
                    old?.Name,next?.Name,changed,exit,next?.Salary,before-Cash17(c,t),c.Accounts[t].LastBoardReview);
                if(changed)Check(old?.Name!=next?.Name && before-Cash17(c,t)==(exit+next.Salary)*1000000L,"one staff payment");
                if(t==c.Club)Check(!changed && Cash17(c,t)==before,"human");
                a.Games=games;
            }
            int position=mode=="rank"?2:21,injuries=mode=="injury"?10:0;
            Review("first",32,position,-.35,injuries);
            c.Day+=21;
            Review("second",41,mode=="recover"?2:position,mode=="recover"?.35:-.35,injuries);
            Review("repeat",41,mode=="recover"?2:position,mode=="recover"?.35:-.35,injuries);
        }
        static int Main(string[] args)
        {
            try{
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                string dir=Path.GetFullPath(args[0]);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(dir,"home"));
                var c=Saves.Read(Path.Combine(dir,"input.xml"));
                Check(c.Day==int.Parse(args[1])&&c.BargainingSeed==int.Parse(args[2])&&c.Club==int.Parse(args[3])&&
                    c.Room==null&&c.Fund16.Version==1&&c.Finance65.Length==84,"input");
                using(log=new StreamWriter(Path.Combine(dir,"local.csv"),false,new UTF8Encoding(false)){AutoFlush=true}){
                    if(args[4]=="flow"||args[4]=="economy")Replay(c,int.Parse(args[5]),args[4]=="economy");
                    else Bench(c,args[4]);
                }
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
