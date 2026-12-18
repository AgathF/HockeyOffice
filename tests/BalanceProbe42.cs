using System;
using System.Linq;
using System.IO;
using System.Globalization;

namespace HockeyOffice
{
    internal static class BalanceProbe42
    {
        static void Print(string label,params double[] data) =>
            Console.WriteLine(label+";"+string.Join(";",data.Select(d=>d.ToString("0.#####",CultureInfo.InvariantCulture))));

        [STAThread] static int Main(string[] args)
        {
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory("artifacts/probe42").FullName);
            try
            {
                var c=Career.NewOffice31(20,42191,true);
                c.Day=35;
                foreach(string mode in args)
                {
                    if(mode=="form")
                    {
                        foreach(string position in new[]{"Нападающий","Вратарь"})
                        foreach(int dose in new[]{1,position=="Вратарь"?60:16,position=="Вратарь"?90:32})
                        foreach(int load in new[]{0,1,2})
                        {
                            var p=c.Players.First(x=>x.Team==20 && x.Position==position);
                            p.Progress33=null;p.Rhythm=80;p.Fatigue=30;
                            for(int d=0;d<6;d++)
                            {
                                if(d%2==0) Development33.GameLoad(p,2026,d,dose,League33.Khl);
                                Development33.Recover(p,2026,d,load,1,0,d%2==0);
                            }
                            double at=p.Efficiency();
                            for(int d=6;d<20;d++) Development33.Recover(p,2026,d,load,1,0,false);
                            Print(position,dose,load,at,p.Efficiency(),p.Fatigue,p.Rhythm);
                        }
                        Print("form",Development33.Form(79.99),Development33.Form(80.01));
                    }
                    else if(mode=="conditions")
                    {
                        // Change readiness uniformly, holding personnel, opposition and systems fixed.
                        foreach(int home in new[]{20,1,8})
                        {
                            var roster=c.Players.Where(x=>x.Team==home).ToArray();
                            double prior=0;
                            foreach(double form in new[]{79.99,80.01,95})
                            {
                                foreach(var p in roster){p.Rhythm=form;p.Fatigue=10;p.RehabDays=0;}
                                var m=c.CreateMatch(home,4,new[]{1,1},new Player[2],true,42191);
                                var unit=m.Squad.Where(x=>x.Side==0);
                                double mean=unit.Where(x=>!x.Goalie).Average(x=>x.Fit418);
                                if(Math.Abs(mean-1)>1e-8 || unit.Any(x=>x.Goalie && x.Fit418!=1))
                                    throw new Exception("condition applied twice");
                                if(form==80.01 && Math.Abs(m.Rates[0]-prior)>.005)throw new Exception("discontinuous rate");
                                prior=m.Rates[0];
                                Print(Hockey.Clubs[home],form,m.Rates[0],m.Rates[1],mean);
                            }
                        }
                        var f=c.Players.First(x=>x.Team==20 && x.Position=="Нападающий");
                        double wear(int age,int gap,int medicine)
                        {
                            f.BirthYear=2026-age;f.ClockGap=gap;f.Progress33=null;f.Fatigue=60;f.Rhythm=85;
                            f.ReturnDay=0;f.RecoveryLoss=0;
                            Development33.Recover(f,2026,1,0,medicine,0,false);
                            return f.Fatigue;
                        }
                        double youth=wear(23,0,0),veteran=wear(36,0,0),flight=wear(36,6,0),treated=wear(36,6,2);
                        Print("wear",youth,veteran,flight,treated);
                        if(!(youth<veteran && veteran<flight && treated<flight))throw new Exception("recovery effects");
                    }
                    else if(mode=="styles")
                    {
                        foreach(int home in new[]{20,1,8})for(int s=0;s<4;s++)
                        {
                            var margins=Enumerable.Range(0,4).Select(k=>{
                                var m=c.CreateMatch(home,4,new[]{s,k},new Player[2],true,42191);
                                return m.Rates[0]-m.Rates[1];
                            }).ToArray();
                            Print("profile "+home+" style "+s,margins);
                        }
                    }
                    else if(mode=="sample")
                    {
                        foreach(bool lower in new[]{false,true})
                        {
                            var clubs=c.Offices7.Where(t=>c.Lower7(t)==lower).ToArray();
                            for(int i=0;i<6;i++)
                            {
                                int a=clubs[i],b=clubs[clubs.Length-1-i];
                                var m=c.CreateMatch(a,b,new[]{c.SystemFor(a),c.SystemFor(b)},new Player[2],true,42200+i);
                                m.Stage=1;
                                while(m.NextPeriod()){}
                                Print(lower?"VHL":"KHL",a,b,m.Rates.Sum(),m.Squad.Sum(p=>p.Shots),m.ShotLog.Sum(x=>x.Chance),m.Score.Sum());
                            }
                        }
                    }
                    else throw new ArgumentException(mode);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
