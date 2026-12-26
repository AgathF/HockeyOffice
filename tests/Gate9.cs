using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Gate9
    {
        static void Check(bool condition,string label)
        {
            if(!condition)throw new InvalidDataException(label);
        }

        static Player[] Roster(int t,int skaters,int goalies)
        {
            return Enumerable.Range(0,skaters+goalies).Select(i=>new Player{Id="test9-"+i,Team=t,
                Position=i>=skaters?"Вратарь":i<6?"Защитник":"Нападающий",BirthYear=1999,
                Citizenships64="RUS",EligibleNation85="RUS"}).ToArray();
        }

        [STAThread] public static int Main()
        {
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory(
                "artifacts/qa-gate9-"+Guid.NewGuid().ToString("N")).FullName);
            var c=Career.NewOffice31(0,5126,true);
            var clubs=c.Khl7();
            int extra=0;
            foreach(int t in clubs)
            {
                var roster=c.SelectSquad(t,c.SystemFor(t),null);
                string issue=c.CheckSide15(t);
                Check(issue==null,issue);
                Check(c.KhlSheet9(t,roster.All.ToArray())==null,"opening "+t);
                extra+=Math.Max(0,roster.Skaters.Count()-18);
            }
            Console.WriteLine("PASS opening KHL="+clubs.Length+" rejected=0 extra="+extra);
            var p=Roster(0,13,2);
            Check(c.KhlSheet9(0,p)==null && c.KhlSheet9(0,p.Skip(1).ToArray())!=null &&
                c.KhlSheet9(0,Roster(0,18,1))!=null && c.KhlSheet9(0,Roster(0,18,4))!=null,"minimum and keepers");
            p[0].BirthYear=2009;
            Check(c.KhlAge9(0,p[0]) && !c.KhlAge9(8,p[0]),"17");
            p[0].Medical9=true;
            Check(c.KhlAge9(8,p[0]),"17 with clearance");
            p[0].BirthYear=2010;
            Check(c.KhlSheet9(0,p)!=null && !c.KhlAge9(8,p[0]),"16");
            p=Roster(0,20,3);
            p[0].BirthYear=p[1].BirthYear=2006;
            Check(c.KhlSheet9(0,p)!=null,"two U20");
            p[0].BirthYear=2007;
            Check(c.KhlSheet9(0,p)==null && c.KhlSheet9(0,p.Skip(1).ToArray())==null,"23 and 22");
            p[0].EligibleNation85="CAN";
            Check(!c.ForeignPlayer9(p[0]) && c.KhlSheet9(0,p)!=null,"national eligibility, not passport");
            foreach(var x in p)x.Team=9;
            Check(c.KhlSheet9(9,p)==null,"foreign club");
            foreach(var x in p.Skip(9))x.Citizenships64="USA";
            Check(!c.KhlLocals9(9,p),"nine citizens");
            p[9].Citizenships64="BLR";
            Check(c.KhlLocals9(9,p),"ten citizens");
            p=Roster(0,18,2);
            foreach(var x in p.Take(4).Concat(p.Skip(18)))x.Citizenships64=x.EligibleNation85="CAN";
            Check(c.KhlSheet9(0,p)!=null,"six imports");
            p[0].Citizenships64="CAN|RUS";
            Check(c.KhlSheet9(0,p)!=null,"two imported goalies");
            p[18].Citizenships64="RUS";
            p[0].Citizenships64="CAN";
            Check(c.KhlSheet9(0,p)==null,"five imports");
            p[1].LastFarmGame=c.Day;
            Check(c.KhlSheet9(0,p)!=null,"same day");
            Console.WriteLine("PASS KHL 16/17, medical, national eligibility, 9/10, 5/6, 13+2 to 20+3, same day");
            var sample=c.Players.Where(x=>x.Team==0 && !x.Retired && x.Position!="Вратарь" &&
                !c.ForeignPlayer9(x)).ToArray();
            foreach(var x in sample){x.BirthYear=2009;x.EligibleNation85="RUS";}
            var s=c.SelectSquad(0,c.SystemFor(0),null);
            Check(s.Skaters.Count()>18 && c.KhlSheet9(0,s.All.ToArray())==null,"automatic extra places");
            var g=c.CreateMatch(0,1,new[]{c.SystemFor(0),c.SystemFor(1)},new Player[2],true,5126);
            Check(g.Squad.Count(x=>x.Side==0)==s.All.Count(),"in match");
            Check(c.KhlProtocol9(0,g)==null && c.KhlProtocol9(1,g)==null,"actual match protocol");
            var first=s.Forwards[0];
            first.ReturnDay=c.Day+1;
            Check(c.KhlProtocol9(0,g)!=null && c.KhlProtocol9(1,g)==null,"stale match protocol");
            first.ReturnDay=c.Day;
            while(g.NextPeriod()){}
            Console.WriteLine("PASS actual match, home dressed="+s.All.Count());
            return 0;
        }
    }
}
