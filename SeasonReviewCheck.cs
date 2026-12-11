using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckReviewedSeason(){
            var c=Career.New(12);
            var covered=c.Players.Where(p=>p.Team==0 || p.Team==12).ToArray();
            Expect(covered.Length==49 && covered.All(p=>SeasonReview.For(p.Id)!=null),"both full rosters reviewed");
            var leader=c.Players.Single(p=>p.Id=="sim100034");
            var forward=c.Players.Single(p=>p.Id=="sim100403");
            Expect(c.ProposeSwap(leader,forward,0).Contains("доплат"),"leading scorer requires compensation");
            var old=LeagueData.ReadRows("SeasonReview.csv").Single(r=>r[0]==forward.Id)[13].Split(',').Select(int.Parse).ToArray();
            forward.Attributes=(int[])old.Clone();
            SeasonReview.For(forward.Id).Apply(forward);
            var expected=(int[])forward.Attributes.Clone();
            forward.Attributes=old;forward.Attributes[1]++;forward.Team=0;
            c.Season2025Reviewed=false;c.ReviewStartingSkills();c.ReviewStartingSkills();
            expected[1]++;
            Expect(forward.Attributes.SequenceEqual(expected),"migration preserves player progress and transfers exactly once");
            c=Career.New(12);
            var mix=new[]{c.SystemFor(12),c.SystemFor(0)};
            int[] shots=new int[4],goals=new int[4];double[] expectedGoals=new double[4];
            for(int seed=0;seed<128;seed++){
                var match=c.CreateMatch(12,0,mix,new Player[2],true,seed);
                while(match.NextPeriod()){}
                Expect(match.ShotLog.Count==match.Squad.Sum(p=>p.Shots) &&
                    match.ShotLog.Count(s=>s.Goal)==match.Squad.Sum(p=>p.Goals),"every shot and goal reconciles, including overtime");
                foreach(var s in match.ShotLog){shots[s.Zone]++;if(s.Goal)goals[s.Zone]++;expectedGoals[s.Zone]+=s.Chance;}
            }
            Expect(shots.All(n=>n>0) && expectedGoals[3]/shots[3]>expectedGoals[0]/shots[0],"crease more dangerous than point");
            Console.WriteLine("128 matches: shots "+string.Join("/",shots)+"; goals "+string.Join("/",goals)+"; mean chance "+
                string.Join("/",Enumerable.Range(0,4).Select(i=>(expectedGoals[i]/shots[i]).ToString("P1"))));
            c=Career.New(12);c.Day=9;c.Advance();
            var offers=c.Inbox.Where(m=>m.Subject=="Предложение обмена").ToArray();
            Expect(offers.Length>0 && !offers.Any(m=>m.OfferedId==leader.Id && m.PlayerId==forward.Id),"incoming trade filters");
            string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Func<int,string> slot=t=>Path.Combine(root,t+".xml");
            // The test office opens the first club by default.
            c=Career.New(0);c.Day=9;c.Advance();Saves.Write(c,slot(0));
            using(var form=new Office(slot)){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();tabs.SelectedIndex=2;
                var list=tabs.SelectedTab.Controls.OfType<ListView>().Single();
                var item=list.Items.Cast<ListViewItem>().First(i=>((ClubMessage)i.Tag).Subject=="Предложение обмена");
                item.Selected=true;Application.DoEvents();
                var msg=(ClubMessage)item.Tag;
                var accept=tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Принять обмен");
                var decline=tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Отказаться");
                var zoom=Children(form).OfType<ComboBox>().Single(b=>b.Items.Contains("125%"));
                foreach(string level in new[]{"85%","100%","125%","150%"}){
                    zoom.SelectedItem=level;Application.DoEvents();
                    var caption=TextRenderer.MeasureText(decline.Text,decline.Font);
                    Expect(accept.Visible && decline.Visible && !decline.Bounds.IntersectsWith(accept.Bounds)
                        && decline.Parent.ClientRectangle.Contains(decline.Bounds) && caption.Width<=decline.Width && caption.Height<=decline.Height,
                        "decline fits at "+level);
                }
                decline.PerformClick();
                var saved=Saves.Read(slot(0));
                Expect(saved.Inbox.Any(m=>m.OfferedId==msg.OfferedId && m.PlayerId==msg.PlayerId && m.Resolution=="Отказаться")
                    && saved.Players.Single(p=>p.Id==msg.PlayerId).Team==0,"decline persists without moving players");
            }
        }
    }
}
