using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class TacticalSmoke42
    {
        internal static void Check(bool ok,string label)
        {
            if(!ok)throw new Exception(label);
            Console.WriteLine("OK "+label);
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                string dir=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
                string home=Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                bool ui=!args.Contains("--episodes");
                bool episodes=!args.Contains("--ui");
                if(ui)
                {
                    if(args.Length>1 && File.Exists(args[1]))
                    {
                        var old=Saves.Read(Path.GetFullPath(args[1]));
                        var unit=old.ClubSelection();
                        Check(unit.All.All(p=>p.Instructions42==null) && old.LineRoles42(unit).Count==unit.All.Count(),"old career -> automatic assignments");
                    }
                    using(var office=new Office(i=>Path.Combine(home,"t"+i+".xml")))
                    {
                        office.Show(); Application.DoEvents();
                        office.TestDesk42(dir); office.Close();
                    }
                }
                if(episodes)PeriodGame.TestEpisodes42(home);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void TestDesk42(string dir)
        {
            Action<bool,string> check=TacticalSmoke42.Check;
            Action<Form,string> snap=(form,name)=>ScoutingV2Smoke.Capture(form,Path.Combine(dir,name+".png"));
            var squad=game.ClubSelection();
            var skater=squad.Forwards.First();
            Console.WriteLine("First lineup: "+string.Join(" ",game.LineRoles42(squad).Values.Select(r=>r.Key)));
            int wage=skater.Wage; string promise=skater.Role;
            check(!ContractPolicy42.Bonuses && game.Accounts[game.Club].Retail6!=null,"salary and commerce");
            pages.SelectedTab=tactics; Application.DoEvents();
            var row=lines.Items.Cast<ListViewItem>().First(x=>x.Tag==skater);
            row.Selected=true;row.Focused=true;
            ((Button)tactics.Controls.Find("LineRoles42",true).Single()).PerformClick();
            Application.DoEvents();
            var f=Desks.OfType<SkillWindow31>().Last();
            var panel=f.Tactical;
            check(panel.Visible && panel.Choices.Items.Count==8 && panel.Pin.Enabled,"lines -> roles");
            void Set(string code)
            {
                var choice=panel.Choices.Items.Cast<ListViewItem>().Single(x=>((Tactic42)x.Tag).Key==code);
                choice.Selected=true;choice.Focused=true;Application.DoEvents();
                panel.Pin.PerformClick();Application.DoEvents();
                check(skater.Order42(panel.Phase.SelectedIndex)==code,"pin "+code+" phase "+panel.Phase.SelectedIndex);
            }
            Set("sniper");Set("creator");
            panel.Phase.SelectedIndex=1;Set("sniper");
            panel.Phase.SelectedIndex=2;Set("check");
            var loaded=Saves.Read(activeSave);
            var saved=loaded.FindPro(skater.Id);
            check(saved.Order42(0)=="creator" && saved.Order42(1)=="sniper" && saved.Order42(2)=="check" &&
                saved.Wage==wage && saved.Role==promise,"saved three orders, promise and pay unchanged");
            panel.Auto.PerformClick();Application.DoEvents();
            check(skater.Order42(2)==null && skater.Order42(0)=="creator" && skater.Order42(1)=="sniper","reset only PK");
            panel.Phase.SelectedIndex=0;
            snap(f,"T1-Roles");
            CloseDesks();Application.DoEvents();snap(this,"T1-Squad");OpenCombination(false);
            var editor=Desks.OfType<LineEditor32>().Single();
            snap(editor,"T1-Lines");
            ((Button)editor.Controls.Find("assignRole0",true).Single()).PerformClick();Application.DoEvents();
            check(Desks.Last() is SkillWindow31,"edit direct from trio");
            CloseDesks();
            var d=squad.Defenders;
            game.SetOrder42(d[0],0,"attack");game.SetOrder42(d[1],0,"attack");
            var pair=game.EvenPlan42(d.Take(2).ToArray(),game.Style);
            check(pair.Summary.Contains("слабая страховка") && pair.Summary.Contains("два варианта"),"two offensive defenders flag coverage");
            var triple=squad.Forwards.Take(3).ToArray();
            foreach(var p in triple)game.SetOrder42(p,0,"sniper");
            check(game.EvenPlan42(triple,game.Style).Summary.Contains("мало созидания"),"three finishers permitted");
            OpenCombination(true);snap(Desks.OfType<LineEditor32>().Single(),"T1-Pair");CloseDesks();
            var g=squad.Keepers.First();
            OpenTactics42(g);Application.DoEvents();
            var goalie=Desks.OfType<SkillWindow31>().Last();
            check(goalie.Tactical.Choices.Items.Count==5,"goalie styles");snap(goalie,"T1-Goalie");CloseDesks();
            var other=game.Players.First(x=>x.Team>=0 && x.Team!=game.Club && x.Position=="Нападающий" && !x.Known && !x.Retired && game.Best(x)==null);
            check(!game.SetOrder42(other,0,"sniper") && !game.SetOrder42(d[0],0,"sniper"),"foreign club and wrong position rejected");
            OpenTactics42(other);Application.DoEvents();
            var foreign=Desks.OfType<SkillWindow31>().Last().Tactical;
            check(!foreign.Pin.Visible && foreign.Choices.Items.Cast<ListViewItem>().All(i=>i.SubItems[1].Text=="?"),"unknown skater masked");
            CloseDesks();ViewBrigades();snap(Desks.OfType<BrigadeEditor418>().Single(),"T1-Special");CloseDesks();
        }
    }
}
