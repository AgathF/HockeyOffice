using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HockeyOffice;

internal static class ScoutingV2Smoke
{
    internal static void Verify(bool value,string label)
    {
        if(!value)throw new InvalidOperationException(label);
        Console.WriteLine("OK "+label);
    }
    internal static void Capture(Form f,string path)
    {
        Application.DoEvents();
        using(var b=new Bitmap(f.Width,f.Height))
        {
            f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
            b.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
        Console.WriteLine("Image "+Path.GetFileName(path)+" "+f.Size+" DPI "+f.DeviceDpi);
    }
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            string root=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
            string save=Directory.CreateDirectory(Path.Combine(root,Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",save);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            foreach(bool g in new[]{false,true})
            {
                var keys=(g?SkillGuideV2.Net:SkillGuideV2.Field).SelectMany(s=>s.Select(d=>d.Key));
                Verify(keys.OrderBy(x=>x).SequenceEqual(Skills31.For(g).Select(d=>d.Key).OrderBy(x=>x)) &&
                    Skills31.For(g).All(d=>SkillGuideV2.Hint(d).Length>12) &&
                    Skills31.Roles.Where(r=>r.Goalie==g).All(r=>SkillGuideV2.Uses.ContainsKey(r.Key)),"groups "+Skills31.For(g).Length);
            }
            Verify(SkillGuideV2.Advantage(new[]{80,85},new[]{77,80})==0 &&
                SkillGuideV2.Advantage(new[]{77,81},new[]{80,88})==0 &&
                SkillGuideV2.Advantage(new[]{80,82},new[]{85,89})==-3,"intervals");
            using(var app=new Office(i=>Path.Combine(save,"ui-"+i+".xml")))
            {
                app.Show();Application.DoEvents();app.ExerciseScoutV2(root,save,args.Length>1?int.Parse(args[1]):0);app.Close();
            }
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}

namespace HockeyOffice
{
    public partial class Career
    {
        internal void CompleteScoutV2(Report r) { Day=r.ReadyDay;ManagerMorning(); }
    }
    internal partial class Office
    {
        internal void ExerciseScoutV2(string root,string save,int sample)
        {
            Action<bool,string> check=ScoutingV2Smoke.Verify;
            Action<Form,string> snap=(f,name)=>ScoutingV2Smoke.Capture(f,Path.Combine(root,name+".png"));
            var ours=game.Players.Where(x=>x.Team==game.Club && x.Position=="Нападающий").OrderByDescending(x=>x.Overall).Skip(sample).First();
            var other=game.Players.Where(x=>x.Team>=0 && x.Team!=game.Club && !x.Retired && x.Position=="Нападающий" &&
                ScoutPlanV2.Opening.ContainsKey(x.Id) && int.Parse(ScoutPlanV2.Opening[x.Id][3])>=30)
                .OrderByDescending(x=>x.Overall).ThenBy(x=>x.Name).Skip(sample).First();
            var goalie=game.Players.First(x=>x.Team==game.Club && x.Position=="Вратарь");
            var staff=ScoutProfile.Market.First(s=>game.EmployedThrough(s)>game.Day);
            OpenProfile(ours);
            OpenAttributes(ours);
            var first=Desks.OfType<SkillWindow31>().Last();
            check(first.FocusChoice.Enabled && first.Detail.Items.Count==28+Skills31.Roles.Count(role=>!role.Goalie),"own profile");
            snap(first,"Skills");
            first.Controls.OfType<TabControl>().Single().SelectedIndex=1;
            snap(first,"Specializations");
            first.Controls.OfType<TabControl>().Single().SelectedIndex=0;
            OpenProfile(other);var foreign=Desks.Last();
            check(foreign.Controls.OfType<TableLayoutPanel>().SelectMany(t=>t.Controls.OfType<Button>()).Any(b=>b.Text=="Назначить скаута"),"profile button");
            OpenAttributes(other);
            var second=Desks.OfType<SkillWindow31>().Last();snap(second,"Candidate");
            check(!second.FocusChoice.Enabled && second.Scout.Visible,"market player");
            second.Scout.PerformClick();Application.DoEvents();
            var picker=Desks.Last();check(picker.Name=="ScoutPickerV2","picker");
            snap(picker,"ScoutPicker");
            ((Button)picker.Controls.Find("AssignV2",true).Single()).PerformClick();
            var r=game.PendingV2(other);
            check(r!=null && game.Working(staff)==r && second.Scout.Text.Contains("Наблюдение"),"assignment");
            game.Hire(ScoutProfile.Market[2]);
            check(game.AssignmentIssue(other,ScoutProfile.Market[2])!=null && game.AssignmentIssue(ours,staff)!=null,"busy and duplicate");
            game.ToggleInterest(other);OpenScoutHubV2();snap(Desks.Last(),"Scouting");
            game.CompleteScoutV2(r);RefreshDesks();
            check(r.Scan31!=null && r.FinalTerms!=null && game.Inbox.Any(x=>x.PlayerId==other.Id && x.Subject=="Отчёт готов") &&
                game.AssignmentIssue(other,staff)!=null && game.AssignmentIssue(other,ScoutProfile.Market[2])==null,"ready and repeat guard");
            second.Scout.PerformClick();Application.DoEvents();
            check(Desks.Last().Name=="ScoutReportV2","report routed");
            snap(Desks.Last(),"Report");
            using(var timer=new Timer{Interval=300})
            {
                timer.Tick+=(s,e)=>{
                    timer.Stop();
                    var pickerForm=first.Ranking.FindForm();
                    try
                    {
                        var search=pickerForm.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<TextBox>().Single();
                        search.Text=other.Name;
                        first.Ranking.Items.Cast<ListViewItem>().Single(x=>(string)x.Tag==other.Id).Selected=true;
                        ((Button)pickerForm.AcceptButton).PerformClick();
                    }
                    finally { if(pickerForm!=null && pickerForm.Visible)pickerForm.Close(); }
                };
                timer.Start();
                ((Button)first.Controls.Find("CompareV2",true).Single()).PerformClick();
                check(first.Detail.Columns[3].Text==other.Name,"choose with name filter");
            }
            snap(first,"Comparison");
            OpenAttributes(goalie);var g=Desks.OfType<SkillWindow31>().Last();
            check(g.Detail.Items.Count==20+Skills31.Roles.Count(role=>role.Goalie),"goalie");
            g.Size=new Size(Math.Min(1180,g.Width),Math.Min(660,g.Height));snap(g,"Goalie");
            string file=Path.Combine(save,"roundtrip.xml");
            Saves.Write(game,file);var copy=Saves.Read(file);var saved=copy.FindPro(other.Id);
            check(copy.View31(saved).Skills.SequenceEqual(game.View31(other).Skills) && copy.Potential(saved)==game.Potential(other),"round trip");
            var known=copy.Potential(saved);
            saved.Ceiling=99;
            check(copy.Potential(saved)==known,"frozen ceiling band");
            saved.Ceiling=other.Ceiling;
            var expert=ScoutProfile.Market[2];
            int oldWidth=copy.Best(saved).Span;
            copy.Assign(saved,expert);
            var refined=copy.PendingV2(saved);
            check(refined!=null && refined.Span<oldWidth,"improved estimate");
            copy.CompleteScoutV2(refined);
            var bound=SkillGuideV2.Band(copy.Potential(saved).Split(' ')[0]);
            check(bound!=null && bound[1]>bound[0] && copy.AssignmentIssue(saved,expert)!=null,"no precise potential from repeats");
            var snapshot=copy.View31(saved);
            saved.Profile31.Points[0]=1;
            check(copy.View31(saved).Skills.SequenceEqual(snapshot.Skills),"frozen skills");
            var fresh=copy.Best(saved).Scan31;
            fresh.FutureLow=0;fresh.FutureWidth=0;fresh.League=null;fresh.Sample=0;
            string legacy=copy.Potential(saved);
            check(!string.IsNullOrWhiteSpace(legacy) && !legacy.Any(char.IsDigit),"legacy report without numeric forecast");
            copy.Day+=Career.ScoutExpiryV2;
            check(copy.View31(saved).Observed.Contains("устарело") && copy.AssignmentIssue(saved,staff)!=null,"aging and contract expiry");
            CloseDesks();
        }
    }
}
