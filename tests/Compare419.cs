using System;
using System.Linq;
using System.Globalization;
namespace HockeyOffice
{
    // Run on a private career, before and after the integration. No season simulation.
    public partial class Career
    {
        internal void Compare419(bool verify)
        {
            Action<bool,string> check=(ok,name)=>{if(verify && !ok)throw new Exception(name);};
            foreach(int team in new[]{20,0,1})
            {
                var club=Players.Where(x=>x.Team==team).ToArray();
                var f=club.First(x=>x.Position=="Нападающий");
                var g=club.First(x=>x.Position=="Вратарь");
                Console.WriteLine("team={0} cap={1} floor={2} low={3} cash={4}",team,Amount41(Limits41(team,registered:true).Cap),
                    Amount41(Limits41(team).Floor),Amount41(Forecast41(team).Low),Amount41(Money(team)));
                var logF=f.Progress33; double fatF=f.Fatigue,formF=f.Rhythm;
                double tired=0,baseForm=0;
                foreach(int load in new[]{0,1})
                {
                    f.Progress33=null;f.Fatigue=15;f.Rhythm=70;double nextDay=0;
                    for(int i=1;i<=11;i++)
                    {
                        if(i<=3)Development33.GameLoad(f,SeasonYear,Day+i,15,League33.Khl);
                        Development33.Recover(f,SeasonYear,Day+i,load,Medicine33(f),0,i<=3);
                        if(i==4){nextDay=f.Fatigue;if(load==0)tired=f.Fatigue;else check(f.Fatigue>tired,"fatigue after rest");}
                    }
                    Console.WriteLine(" 3x15 + 8 days load={0}, fatigue day 4={1:F2}, final fatigue={2:F2}, rhythm={3:F2}",load,nextDay,f.Fatigue,f.Rhythm);
                    if(load==0)baseForm=f.Rhythm;else check(f.Rhythm>baseForm && f.Fatigue>=2,"training over longer break");
                }
                f.Progress33=logF;f.Fatigue=fatF;f.Rhythm=formF;
                foreach(var p in new[]{f,g})
                {
                    double dose=Development33.NormalMinutes(p.Position);
                    foreach(var minutes in new[]{1.0,dose,p==g?60:2*dose}.Distinct())
                    {
                        var log=p.Progress33; double fat=p.Fatigue,form=p.Rhythm;
                        p.Fatigue=15;p.Rhythm=70;p.Progress33=null;
                        Development33.GameLoad(p,SeasonYear,Day,minutes,League33.Khl);
                        Development33.Recover(p,SeasonYear,Day,0,Medicine33(p),0,true);
                        Console.WriteLine(" {0} min={1} fatigue={2:F2} rhythm={3:F2}",p==g?"G":"F",minutes,p.Fatigue,p.Rhythm);
                        p.Progress33=log;p.Fatigue=fat;p.Rhythm=form;
                    }
                }
            }
            Console.WriteLine("eff 79.99 / 80.01 = {0:F6} / {1:F6}",Development33.Form(79.99),Development33.Form(80.01));
            var prospect=FindPro("sim100112");var veteran=FindPro("sim100448");
            if(prospect!=null && veteran!=null)
            {
                Console.WriteLine("Ufa-CSKA seller={0} buyer={1} request={2} cash=5 status={3}",prospect.Team,veteran.Team,
                    SwapNeed41(prospect,veteran),SwapIssue41(prospect,veteran,5)??"eligible");
                check(SwapNeed41(prospect,veteran)>5,"compensation for prospect");
            }
            var hidden=Players.First(x=>x.Team>=0 && x.Team!=Club && !x.Known && x.Profile31!=null && x.Position=="Нападающий");
            var pts=hidden.Profile31.Points; int oldCeiling=hidden.Ceiling;
            Func<double> signal=()=>PriceG41(hidden,Club).Club;
            hidden.Profile31.Points=pts.Select(x=>(byte)41).ToArray();hidden.Ceiling=hidden.Overall;
            double low=signal();
            hidden.Profile31.Points=pts.Select(x=>(byte)96).ToArray();hidden.Ceiling=99;
            double high=signal();
            hidden.Profile31.Points=pts;hidden.Ceiling=oldCeiling;
            Console.WriteLine("Unscouted same public info, change private values: {0:F2} / {1:F2}",low,high);
            check(Math.Abs(low-high)<.0001,"hidden skills changed offer");
            foreach(int t in new[]{0,1,20})
            {
                var defenders=Players.Where(x=>x.Team==t && x.Position=="Защитник").ToArray();
                var other=Players.First(x=>x.Team==(t==20?1:20) && x.Position=="Защитник");
                for(int i=0;i<defenders.Length;i++)
                {
                    defenders[i].Overall=i<2?88:i<6?80:65;
                    defenders[i].Profile31.Map=i<2 || i==2?"???3??":"????3?";
                }
                other.Overall=65;other.Profile31.Map="???3??";
                foreach(var q in Farm.Where(x=>x.Team==t && x.Position=="Защитник"))q.Overall=63;
                int gap=ReplacementG41(defenders[0],other);
                other.Overall=88;
                int equal=ReplacementG41(defenders[0],other);
                Console.WriteLine("team={0} losing one of two 88 D: replacement 65 / 88 = {1} / {2}",t,gap,equal);
                check(gap>equal && equal<=3,"defender assigned twice");
            }
        }
    }
    internal static class Compare419
    {
        public static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try {Career.New(20,42191).Compare419(args.Contains("check"));return 0;}
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
