using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Class9Test
    {
        internal static void Require(bool ok,string message)
        {
            if (!ok) throw new InvalidDataException(message);
        }
        [STAThread] static void Main()
        {
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory("artifacts/class9-"+Guid.NewGuid().ToString("N")).FullName);
            var c=Career.New(0,5126,true);
            c.AuditClass9();
        }
    }

    internal static partial class Projection
    {
        internal static void ClassRows9(Career c)
        {
            var rows=Sport23(c).Reserve;
            Class9Test.Require(rows.Where(r=>r.Prospect).Count()==6 &&
                rows.GroupBy(r=>r.Person.Id).All(g=>g.Count()==1),"unique local projection");
        }
    }

    public partial class Career
    {
        internal void AuditClass9()
        {
            int shortLists=0,full=0;
            foreach (int t in Offices7.Where(x=>!Nhl82.Is(x)))
            {
                Club=t;
                var list=ProspectClass();
                Class9Test.Require(list.All(p=>p.Team==t && p.JuniorRights && (Youth41.Contains(p) || Farm.Contains(p))) &&
                    list.Select(p=>p.Id).Distinct().Count()==list.Length,"identity");
                if(list.Length<6){shortLists++;Console.WriteLine("short "+t+" "+list.Length);}
                if(list.Select(p=>p.Position).Distinct().Count()==3)full++;
            }
            Console.WriteLine("opening under 6="+shortLists+" all positions="+full);
            Class9Test.Require(shortLists==0 && full==52,"all domestic teams");
            Club=0;
            Projection.ClassRows9(this);
            var six=ProspectClass();
            Class9Test.Require(six.Length==6 && six.SequenceEqual(ProspectClass()),"stable six");
            var kid=six.FirstOrDefault(x=>Youth41.Contains(x) && Draft84.Find(x.Id)!=null) ?? six.First(x=>Youth41.Contains(x));
            var claim=Draft84.Find(kid.Id);
            var profile=kid.Profile31;
            var ceiling=kid.Ceiling;
            int n=Transactions41.Count;
            var deal=kid.JuniorDeal9;
            kid.JuniorDeal9=JuniorDeal9.YouthOnly;
            Class9Test.Require(!Decision231.Local(this,Order.Local(this,"draft",kid.Id)).Ok,"one-way");
            kid.JuniorDeal9=deal;
            kid.LastFarmGame=Day;
            Class9Test.Require(!Decision231.Local(this,Order.Local(this,"draft",kid.Id)).Ok,"same-day");
            kid.LastFarmGame=-1;
            int day=Day;
            Day=August(2026)+200;
            Class9Test.Require(!Decision231.Local(this,Order.Local(this,"draft",kid.Id)).Ok,"window");
            Day=day;
            long payroll=AnnualWages(Club);
            var order=Order.Local(this,"draft",kid.Id);
            var reply=Decision231.Local(this,order);
            Class9Test.Require(reply.Ok,reply.Text);
            Class9Test.Require(!Decision231.Local(this,order).Ok && Transactions41.Count==n+1 && DraftPick==kid.Id &&
                Players.Contains(kid) && !Youth41.Contains(kid) && !Farm.Contains(kid) && kid.Signed && !kid.JuniorRights &&
                kid.Years==YouthYears9(kid) && kid.PaidCoaches9 && kid.Wage==3 && kid.Ceiling==ceiling && kid.Profile31==profile && Draft84.Find(kid.Id)==claim,"one contract");
            Class9Test.Require(AnnualWages(Club)==payroll+3*Million41 && Transactions41.Last().Public5.FromLeague==History5.M,"annual charge and record");
            Console.WriteLine("PASS school promotion, conflicts, rights, repeat, projection, wage");
            var slot=Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME"),"class.xml");
            Saves.Write(this,slot);
            var loaded=Saves.Read(slot);
            Class9Test.Require(loaded.DraftPick==kid.Id && loaded.ProspectClass().Length==0 &&
                loaded.Everyone31().Count(q=>q.Id==kid.Id)==1,"save");
            var other=Career.New(21,5126,true);
            var reserve=other.ProspectClass().First(p=>other.Farm.Contains(p));
            var before=other.Draft84.Find(reserve.Id);
            Class9Test.Require(before!=null,"generated date linked to draft register");
            var promoted=Decision231.Local(other,Order.Local(other,"draft",reserve.Id));
            Class9Test.Require(promoted.Ok && !other.Farm.Contains(reserve) && other.Players.Contains(reserve),promoted.Text);
            Class9Test.Require(other.Draft84.Find(reserve.Id)==before,"retained NHL register");
            other.SeasonYear++;
            other.Day=August(other.SeasonYear);
            other.FarmYear();
            other.AcademyYear41();
            Class9Test.Require(!other.Farm.Any(x=>x.Team==0 && x.Id.StartsWith("academy-2027-")),"duplicate school");
            var count=other.Farm.Count;
            other.AddClass(21);
            Class9Test.Require(other.Farm.Count==count && other.ProspectClass().Length==6,"bounded fallback");
            Class9Test.Require(other.Everyone31().GroupBy(p=>p.Id).All(g=>g.Count()==1),"unique IDs");
            Console.WriteLine("PASS save, reserve, annual supply, uniqueness");
        }
    }
}
