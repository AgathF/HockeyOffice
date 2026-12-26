using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Office9Test
    {
        [STAThread] static void Main(string[] args)
        {
            var root=Directory.CreateDirectory("artifacts/qa9-office-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            var results=new List<string>{"level;seed;setup;operations;days;coverage;MAE;width;coverage_fraction"};
            foreach(int seed in new[]{5126,9127,20261226})
            foreach(int level in new[]{0,3})
            {
                var c=Career.NewOffice31(0,seed,solo73:true);
                string row=c.ProbeOffice9(root,level,seed);
                results.Add(row);
                Console.WriteLine(row);
                if(seed==5126 && level==3)
                    using(var office=new Office(i=>Path.Combine(root,i+".xml")))office.UiOffice9(c,root);
            }
            if(args.Length>0)File.WriteAllLines(args[0],results);
        }
    }

    internal partial class Office
    {
        internal void UiOffice9(Career c,string root)
        {
            game=c;
            using(var f=LocalDepartment9(out var reload))
            {
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-2700,0);
                f.Show();Application.DoEvents();reload();
                var grid=(DataGridView)f.Controls.Find("Options9",true).Single();
                if(grid.Rows.Count!=11)throw new Exception("commands");
                foreach(var size in new[]{new Size(1020,660),new Size(780,570)})
                {
                    f.ClientSize=size;
                    ScoutingV2Smoke.Capture(f,Path.Combine(root,"office-"+size.Width+".png"));
                    if(grid.Height<130)throw new Exception("height");
                }
            }
        }
    }

    public partial class Career
    {
        internal string ProbeOffice9(string root,int level,int seed)
        {
            void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
            var d=OfficeIntel9(Club);
            long start=Money(Club);
            var preview=DepartmentView9();
            Check(preview.Options.Length==11 && Money(Club)==start,"previews");
            var denied=Order.Local(this,"department9").With(3);
            denied.Club=1;
            Check(!Decision231.Local(this,denied).Ok,"club");
            Accounts[Club].Unpaid73=Million41;
            Check(!Decision231.Local(this,Order.Local(this,"department9").With(1)).Ok && Money(Club)==start,"wages");
            Accounts[Club].Unpaid73=0;
            var order=Order.Local(this,"department9").With(level);
            var kids=Youth41.Where(p=>p.Team!=Club).ToArray();
            string traits=string.Join(",",kids.Select(x=>x.Id+"/"+x.Overall+"/"+x.Ceiling+"/"+x.Attributes.Sum()));
            if(level>0)
            {
                var ok=Decision231.Local(this,order);
                Check(ok.Ok,ok.Text);
                Check(!Decision231.Local(this,order).Ok && !Decision231.Local(this,Order.Local(this,"department9").With(level)).Ok,"repeat");
            }
            Check(Department9(Club)==level && start-Money(Club)==d.Investment+d.Running,"ledger");
            var target=Players.First(p=>p.Team==Club && !p.Relief && !p.Retired);
            var trip=Decision231.Local(this,Order.Local(this,"trip9").With(5));
            Check(trip.Ok,trip.Text);
            var scout=ScoutProfile.Market.First(s=>s.Name==d.Scout);
            Check(FireIssue36(scout)!=null && PlanV2(target,scout).StartDay>=d.Through,"busy");
            Check(!Decision231.Local(this,Order.Local(this,"trip9").With(3)).Ok,"overlap");
            int days=d.Through-Day;
            var set=d.Targets.ToArray();
            if(seed==5126)
            {
                var slot=Path.Combine(root,"trip"+level+".xml");
                Saves.Write(this,slot);
                var c=Saves.Read(slot);
                var copy=c.OfficeIntel9(Club);
                Check(copy.Targets.SequenceEqual(set) && copy.Through==d.Through,"resume");
                c.Day=copy.Through;
                c.OfficeDay9();
                Check(copy.Trips==1 && copy.Completed==set.Length,"replay");
            }
            Day=d.Through;
            OfficeDay9();
            Check(d.Completed==set.Length && d.Trips==1,"one trip");
            Check(Decision231.Local(this,Order.Local(this,"delegate9").With(1)).Ok,"delegate");
            for(int i=1;i<=35;i++){Day++;OfficeDay9();}
            Check(d.Trips>1 && d.Seen.Count>0 && start-Money(Club)==d.Investment+d.Running,"coverage");
            Check(traits==string.Join(",",kids.Select(x=>x.Id+"/"+x.Overall+"/"+x.Ceiling+"/"+x.Attributes.Sum())),"true skills");
            Validate65();CheckOffice9();CheckIntel9();
            var players=d.Seen.Select(ScoutTarget36).ToArray();
            double error=0,width=0,hits=0;
            foreach(var p in players)
            {
                Band9(Club,p,out int lo,out int hi);Check(lo<hi,"no exact");
                error+=Math.Abs(Estimate9(Club,p)-p.Overall);width+=hi-lo;
                if(p.Overall>=lo && p.Overall<=hi)hits++;
            }
            EndOffice9();
            Check(!string.IsNullOrEmpty(d.Annual),"year");
            int n=players.Length;
            return string.Format(CultureInfo.InvariantCulture,"{0};{1};{2};{3};{4};{5};{6:F3};{7:F2};{8:F3}",
                level,seed,d.Investment,d.Running,days,n,error/n,width/n,hits/n);
        }
    }
}
