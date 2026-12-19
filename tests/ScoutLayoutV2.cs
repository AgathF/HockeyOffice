using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using HockeyOffice;

// Approximate Full HD with larger fonts and bounds without changing the Windows desktop DPI.
internal static class ScoutLayoutV2
{
    static void Check(bool ok,string message) {ScoutingV2Smoke.Verify(ok,message);}
    internal static void Zoom(Form form,float scale)
    {
        form.Scale(new SizeF(scale,scale));
        Action<Control> fonts=null;
        fonts=c=>{
            if(c==form || c is Label)
                c.Font=new Font(c.Font.FontFamily,c.Font.SizeInPoints*scale,c.Font.Style);
            foreach(Control child in c.Controls)fonts(child);
        };
        fonts(form);
        form.Size=new Size(Math.Min(1920,form.Width),Math.Min(1000,form.Height));
        form.PerformLayout();
    }
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            string root=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,Guid.NewGuid().ToString("N")));
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            var game=Career.New(1,31782);
            var goalie=game.Players.First(x=>x.Team==1 && x.Position=="Вратарь");
            var target=game.Players.Where(x=>x.Team>=0 && x.Team!=game.Club && x.Position=="Защитник" &&
                ScoutPlanV2.Opening.ContainsKey(x.Id)).OrderByDescending(x=>x.Overall).First();
            var staff=ScoutProfile.Market[2];
            game.Hire(staff);game.Assign(target,staff);
            game.CompleteScoutV2(game.PendingV2(target));
            var report=game.Best(target);
            var serial=new XmlSerializer(typeof(ScoutSlice31));
            var xml=new System.Xml.XmlDocument();
            using(var output=new StringWriter()){serial.Serialize(output,report.Scan31);xml.LoadXml(output.ToString());}
            foreach(var attr in new[]{"Sample","FutureLow","FutureWidth","League"})xml.DocumentElement.RemoveAttribute(attr);
            var old=(ScoutSlice31)serial.Deserialize(new StringReader(xml.OuterXml));
            old.Check(report,game.Club,game.Day);
            Check(old.FutureLow==0 && old.League==null,"legacy XML snapshot");
            using(var win=new Form())
            {
                ClubUi.Style(win,"Скаутский отчёт",1030,740);
                win.AutoScaleMode=AutoScaleMode.None;
                var sheet=new ProfileSheetV2();
                win.Controls.Add(sheet);win.Controls.Add(ClubUi.Banner(target.Name+"    /    Скаутский отчёт"));
                win.Show();Zoom(win,1.25f);sheet.Present(game.ReportSectionsV2(target,report));
                ScoutingV2Smoke.Capture(win,Path.Combine(root,"Defender125.png"));
                Check(sheet.ClientSize.Height>400 && sheet.AccessibleDescription.Contains("Конкуренция"),"125% report font and geometry");
            }
            using(var window=new SkillWindow31(Office.Summary31(goalie),i=>{}))
            {
                var view=Office.Summary31(goalie);view.Age=goalie.AgeIn(game.SeasonYear);
                window.StateLine=k=>game.ConditionV2(goalie);
                window.Populate(new[]{view},new[]{game.View31(goalie)});
                window.Show();Zoom(window,1.5f);
                var sheet=window.Controls.OfType<TabControl>().Single().TabPages[0].Controls.OfType<ProfileSheetV2>().Single();
                Check(sheet.Height>260 && sheet.Width>900 && sheet.Font.Size>=14,"150% goalie font and geometry");
                ScoutingV2Smoke.Capture(window,Path.Combine(root,"Goalie150.png"));
            }
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
