using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class CoachDesk9Test
    {
        [STAThread] static int Main()
        {
            string dir=Directory.CreateDirectory("artifacts/qa-coaches9").FullName;
            string home=Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using(var owner=new Office(i=>Path.Combine(home,"career"+i+".xml")))
                owner.ProbeCoach9(dir);
            return 0;
        }
    }

    internal partial class Office
    {
        internal void ProbeCoach9(string dir)
        {
            game=Career.New(0,5126,true);
            var p=game.Players.First(x=>!x.Retired);
            var pupil=game.Youth41.First();
            int school=pupil.JuniorClub41;
            p.Retired=true;
            const string name="Испытание однофамильцев";
            var a=new StaffCandidate(name,1,77,5,0){FromId=p.Id,ReadyYear=game.SeasonYear,Certified9=true};
            var b=new StaffCandidate(name,1,99,5,0){FromId="qa-coach-former",ReadyYear=game.SeasonYear+2};
            game.Graduates.Add(a);game.Graduates.Add(b);
            game.StaffExits9.Add(new StaffExit9{Name=name,FromId="qa-coach-exit",Year=game.SeasonYear,Reason="Аттестация не пройдена"});
            game.Jobs9.Add(new Job9{Name=a.Name,FromId=a.FromId,Year=game.SeasonYear,Start=0,End=0,
                Title="Тренер школы",League="Школа",School=school,Club=History5.School(school),Alumni=1,AlumniIds=pupil.Id});
            game.Jobs9.Add(new Job9{Name=a.Name,FromId=a.FromId,Year=game.SeasonYear,Start=0,End=-1,
                Title="Помощник",League="ВХЛ",Club="Тестовый клуб",Slot=0});
            int jobs=game.Jobs9.Count;
            string key=CoachKey9(a.FromId,name);
            using(var f=CoachWindow9(key,0,out var reload))
            {
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-2700,0);
                f.Show();Application.DoEvents();
                var list=(DataGridView)f.Controls.Find("CoachList9",true).Single();
                var work=(DataGridView)f.Controls.Find("CoachJobs9",true).Single();
                var pupils=(DataGridView)f.Controls.Find("CoachPupils9",true).Single();
                var query=(TextBox)f.Controls.Find("CoachSearch9",true).Single();
                var reviews=(TextBox)f.Controls.Find("CoachReview9",true).Single();
                var former=(Button)f.Controls.Find("Former9",true).Single();
                var stage=(ComboBox)f.Controls.Find("CoachStage9",true).Single();
                var tabs=(TabControl)f.Controls.Find("CoachTabs9",true).Single();
                int n=list.Rows.Count;
                if(n<50 || work.Rows.Count!=2 || pupils.Rows.Count!=1 || !former.Enabled ||
                    (string)pupils.Rows[0].Tag!=pupil.Id)throw new Exception("jobs/pupil");
                using(var back=CoachLink9(p))using(var mentor=CoachLink9(pupil))
                    if(back==null || mentor==null)throw new Exception("links");
                foreach(var size in new[]{new Size(1140,725),new Size(860,575)})
                {
                    f.ClientSize=size;
                    ScoutingV2Smoke.Capture(f,Path.Combine(dir,"coaches-"+size.Width+".png"));
                    if(list.Height<115 || work.Height<86)throw new Exception("Insufficient heights");
                    tabs.SelectedIndex=1;
                }
                query.Text=name;
                if(list.Rows.Count!=3)throw new Exception("homonyms");
                stage.SelectedIndex=2;
                if(list.Rows.Count!=1 || work.Rows.Count>0 || pupils.Rows.Count>0 ||
                    reviews.Text.Contains("99") || !reviews.Text.Contains("Стажировка"))throw new Exception("intern");
                stage.SelectedIndex=6;
                if(list.Rows.Count!=1 || !reviews.Text.Contains("Аттестация"))throw new Exception("exit");
                ((Action<string,int>)f.Tag)(key,school);
                reload();
                if(work.Rows.Count!=2 || list.CurrentRow.Cells[0].Value.ToString()!=name || game.Jobs9.Count!=jobs)
                    throw new Exception("school filter");
                Console.WriteLine("PASS coach desk, rows {0}, two sizes, three homonyms, intern, exit, two jobs, alumnus, links, school",n);
                f.Close();
            }
        }
    }
}
