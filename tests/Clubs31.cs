using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Clubs31
    {
        [STAThread] public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            PositionChecks.output=Directory.CreateDirectory(args[1]).FullName;
            var tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Wire.NewId())).FullName;
            Func<int,string> slot=i=>Path.Combine(tmp,"club-"+i+".xml");
            string old=Environment.GetEnvironmentVariable("HOCKEY_OPENING31");
            try
            {
                var invalid=Path.Combine(tmp,"broken.ho31");
                File.WriteAllText(invalid,"HO31|strict|2026/27|2026-08-01\n");
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",invalid);
                bool denied=false;
                try { Career.NewOffice31(0,42191); } catch(InvalidDataException){denied=true;}
                PositionChecks.Expect(denied,"hash");
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",Path.GetFullPath(Path.Combine(args[0],"strict","opening.ho31")));
                var dated=Career.NewOffice31(0,42191);
                PositionChecks.Expect(dated.OpeningHash31==Career.Dated31 &&
                    dated.Players.Count(p=>p.Team>=0 && p.Profile31.Map!="??????")==97 &&
                    dated.Everyone31().All(p=>String.IsNullOrEmpty(p.Profile31?.Shoots)),"strict hand or role");
                Saves.Write(dated,Path.Combine(tmp,"dated.xml"));
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",Path.GetFullPath(Path.Combine(args[0],"archive","opening.ho31")));
                PositionChecks.Expect(Saves.Read(Path.Combine(tmp,"dated.xml")).OpeningHash31==Career.Dated31,"mode override");
                var absent=Career.New(0,42191);
                absent.CheckMissingYouth31(File.ReadAllBytes(Environment.GetEnvironmentVariable("HOCKEY_OPENING31")));
                foreach(var t in Hockey.Teams)
                {
                    var game=Career.NewOffice31(t,42191);
                    game.ValidateProfiles31();
                    Console.WriteLine("Validated opening "+t+" "+game.Players.Count);
                }
                using(var f=new Office(slot))
                {
                    f.Show();Application.DoEvents();
                    f.CheckAll31();
                    f.Close();
                }
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                using(var f=new Office(i=>Path.Combine(tmp,"ordinary-"+i+".xml")))
                {
                    f.Show();Application.DoEvents();
                    f.PublicCards32();
                    f.Close();
                }
                Console.WriteLine("PASS 22 clubs / 66 club and zoom pairs / both modes / tamper rejection");
            }
            finally{ Environment.SetEnvironmentVariable("HOCKEY_OPENING31",old); }
        }
    }

    public partial class Career
    {
        internal void CheckMissingYouth31(byte[] bytes)
        {
            var junior=Youth41.Single(p=>p.Id=="mhl1768183502");
            Youth41.Remove(junior);
            var reserve=Farm.First(p=>p.Id.StartsWith("academy-") && p.Position==junior.Position);
            reserve.Name=junior.Name;reserve.BirthYear=junior.BirthYear;
            SeedOpening31(bytes);
            PositionChecks.Expect(reserve.Profile31.Map=="??????" && reserve.Profile31.Catches==null,"namesake");
            Console.WriteLine("PASS absent MHL ID never filled on a generated namesake");
        }
    }

    internal partial class Office
    {
        internal void PublicCards32()
        {
            pages.SelectedIndex=0;
            LoadClub31(0);
            Application.DoEvents();
            var own=game.Players.First(p=>p.Team==0 && p.Position=="Нападающий");
            var visitor=game.Players.First(p=>p.Team!=0 && p.Team>=0 && p.Position=="Защитник" && !p.Known);
            foreach(var p in new[]{own,visitor})
            {
                bool staff=p==own;
                OpenProfile(p);
                Application.DoEvents();
                var form=Desks.Last();
                var map=ProfileIce(form);
                AssertIce(staff ? map.AccessibleDescription.Contains("Хорошо") ||
                    map.AccessibleDescription.Contains("Уверенно") || map.AccessibleDescription.Contains("Природная")
                    : map.AccessibleDescription.StartsWith("Защитник · амплуа"),"ordinary card "+p.Id);
                PositionChecks.Capture(form,staff?"own-public":"visitor-public");
                form.Close();
            }
        }

        internal void CheckAll31()
        {
            pages.SelectedIndex=0;
            int checks=0,roles=0;
            foreach(int team in Hockey.Teams)
            {
                if(game.Club!=team) LoadClub31(team);
                pages.SelectedTab=squad28;
                if(!team28.Detailed)team28.Overview.PerformClick();
                Application.DoEvents();
                AssertIce(game.Club==team && game.OpeningHash31==Career.Archive31,"correct opening");
                AssertIce(game.Players.Count(p=>p.Team>=0 && p.Profile31.Map!="??????")==373,"archive");
                var items=roster.Items.Cast<ListViewItem>().ToArray();
                var player=items.Select(it=>(Player)it.Tag).Where(x=>x.Profile31.Map!="??????")
                    .OrderByDescending(x=>x.Profile31.Map.Count(ch=>ch!='?')).First();
                var row=items.Single(x=>x.Tag==player);
                roles+=items.Count(it=>((Player)it.Tag).Profile31.Map!="??????");
                foreach(var pct in new[]{100,125,150})
                {
                    zoom.SelectedIndex=1+(pct-100)/25;
                    ClientSize=new Size(1040*pct/100,690*pct/100);
                    viewport.AutoScrollPosition=Point.Empty;
                    roster.SelectedItems.Clear();row.Selected=row.Focused=true;
                    row.EnsureVisible(); Application.DoEvents();
                    AssertProfile(rosterMap,player.Profile31.Map.Replace('?','-'));
                    CheckRosterBounds();
                    if(team==0 && pct==100) PositionChecks.Capture(this,"club-roster");
                    OpenProfile(player);
                    var profile=Desks.Last();
                    CheckProfileBounds(profile);
                    AssertProfile(ProfileIce(profile),player.Profile31.Map.Replace('?','-'));
                    if(team==0) PositionChecks.Capture(profile,"club-profile-"+pct);
                    profile.Size=new Size(440,330);
                    CheckProfileBounds(profile);
                    profile.Close();checks++;
                }
                if(team==0)
                {
                    zoom.SelectedIndex=1;
                    OpenAttributes(player);
                    var f=(SkillWindow31)Desks.Last();
                    var peer=items.Select(x=>(Player)x.Tag).First(p=>p!=player && (p.Position=="Вратарь")==player.Profile31.Goalie);
                    f.Compare(peer.Id);
                    f.Detail.SortColumn(2);
                    PositionChecks.Capture(f,"club-skills");
                    f.Controls.OfType<TabControl>().Single().SelectedIndex=1;
                    f.Ranking.SortColumn(3);f.Ranking.SortColumn(3);
                    PositionChecks.Capture(f,"club-roles");
                    f.FocusChoice.SelectedIndex=1;
                    FindAction(f,"Назначить").PerformClick();
                    AssertIce(Saves.Read(activeSave).FindPro(player.Id).Profile31.Focus==player.Profile31.Keys[0].Key,"training persistence");
                    f.Close();
                }
                Console.WriteLine("club "+team+" "+Hockey.Clubs[team]+" rows="+items.Length+" 100/125/150 narrow + regular");
            }
            AssertIce(checks==66,"every zoom");
            Console.WriteLine("PASS roster entries with known roles "+roles);
        }
    }
}
