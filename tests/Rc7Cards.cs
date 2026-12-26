using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Reads only the two pairs in the supplied, isolated opening world.
    // PNG files are for the owner and live outside the source tree.
    internal static class Rc7Cards
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("RC7 cards · "+detail);
        }

        internal static void Run(Career c,string output)
        {
            Directory.CreateDirectory(output);
            var prior=c.Club;
            var reports=c.Reports;
            try
            {
                // Both pairs are teammates in the owner's frozen list of 276.
                Pair(c,"nhl8478967","nhl8480890","Силовой форвард","puck_battle",output);
                Pair(c,"sim100225","sim100226","Игра клюшкой","g_stick",output);
            }
            finally { c.Club=prior; c.Reports=reports; }
        }

        static void Pair(Career c,string left,string right,string role,string leadingKey,string output)
        {
            Player Find(string identity)=>c.Players.Concat(c.Reserve82)
                .Single(x=>x.Profile31?.Origin341?.RatingId==identity);
            var a=Find(left);
            var b=Find(right);
            bool goalie=a.Profile31.Goalie;
            var defs=Skills31.For(goalie);
            Check(a.Team>=0 && a.Team==b.Team && a.Position==b.Position,"same team and position");
            Check(defs.Length==(goalie?17:24) && defs.Select(d=>d.Group).Distinct().Count()==3 &&
                defs.All(d=>SkillGuideV2.Hint(d).Length>12),"catalogue");
            var players=new[]{a,b};
            c.Reports=new List<Report>();
            c.Club=a.Team==0?1:0;
            var publicCard=c.View31(a);
            Check(publicCard.Focus==null && publicCard.Development344!=null &&
                publicCard.Traits342==null && PrivacyDesk9Test.Intervals(publicCard) &&
                SkillGuideV2.BestTactic344(publicCard)!=null,"public estimates only");
            c.LearnClub9(c.Club,a,3);
            var scan=c.IntelSlice9(c.Club,a);
            var report=new Report {PlayerId=a.Id,Span=2,ReadyDay=c.Day,Author="Скаут",Scan31=scan};
            scan.Check(report,c.Club,c.Day);
            c.Reports.Add(report);
            var studied=c.View31(a);
            Check(PrivacyDesk9Test.Intervals(studied) && studied.Hand==publicCard.Hand &&
                Scouting36Checks.Spread(studied)<Scouting36Checks.Spread(publicCard),"scouting bounds and public side");
            c.Club=2;
            Check(c.View31(a).Skills.SequenceEqual(publicCard.Skills),"scout belongs to one club");
            c.Club=a.Team;
            c.Reports.Clear();
            var views=players.Select(p=>Projection.Compare23(c,p)).ToArray();
            var rows=players.Select(p=>{
                var row=Office.Summary31(p);
                row.Age=p.DisplayAge344(c.Date);
                row.Group36=c.ClubNameV2(p);
                row.RatingText36=c.Rating36(p);
                row.Rating=c.Mid36(p);
                return row;
            }).ToArray();
            for(int i=0;i<2;i++)
            {
                var p=players[i];
                var v=views[i];
                Check(v.AgeText344==p.AgeText344(c.Date) && v.Focus!=null && v.Development344!=null &&
                    v.Hand==PublicPositions32.Hand(c,p) && v.Skills.Count==defs.Length &&
                    PrivacyDesk9Test.Intervals(v),"own skill intervals");
                var midpoint=defs.Select(d=>SkillGuideV2.Band(v.Skills[d.Key])).Select(band=>(byte)((band[0]+band[1])/2)).ToArray();
                Check(SkillGuideV2.BestTactic344(v)==Tactic42.Leading344(p.Position,midpoint).Title,
                    "visible tactical profile");
                string json=Wire.Json().Serialize(v);
                Check(!new[]{"Origin341","Recovery344","NaturalFitness","Adjusted1000","Baseline1000",
                    "PriorMask","Ceiling","Weight100000","Used100343","Lost343"}.Any(json.Contains),"private fields");
            }
            var diff=SkillGuideV2.Differences344(defs,views[0],views[1]);
            var focusDef=defs.Single(d=>d.Key==leadingKey);
            var firstBand=SkillGuideV2.Band(views[0].Skills[focusDef.Key]);
            var secondBand=SkillGuideV2.Band(views[1].Skills[focusDef.Key]);
            if(firstBand[0]<=secondBand[1] && secondBand[0]<=firstBand[1])
                Check(!diff.Contains(focusDef.Name),"no inferred lead for overlapping intervals");
            string focus=null;
            using(var f=new SkillWindow31(rows[0],key=>focus=key,()=>{},()=>{}))
            {
                f.Opacity=0;
                f.InstallTactics42((phase,key)=>{});
                SportPresentation231.Compare(f,c.Club,rows,views,()=>{},false,"");
                f.RefreshGrowth33(c,a);
                f.Tactical.Refresh42(c,a,views[0]);
                f.ClientSize=new Size(74*f.Font.Height,51*f.Font.Height);
                f.Show();
                Application.DoEvents();
                var sheet=f.Controls.OfType<TabControl>().Single().TabPages[0].Controls.OfType<ProfileSheetV2>().Single();
                Check(sheet.AccessibleDescription.Contains("Сильные стороны") &&
                    sheet.AccessibleDescription.Contains("Слабые стороны"),"strengths and weaknesses");
                int selected=f.FocusChoice.SelectedIndex;
                f.FocusChoice.SelectedIndex=defs.Length;
                f.FocusChoice.Parent.Controls.OfType<Button>().Single(x=>x.Text=="Назначить").PerformClick();
                Check(focus==defs.Last().Key && f.FocusChoice.Items.Count==defs.Length+1,"focus uses stable key");
                f.FocusChoice.SelectedIndex=selected;
                int index=f.Role.Items.IndexOf(role);
                Check(index>=0,"missing role");
                f.Role.SelectedIndex=index;
                f.Compare(b.Id);
                Application.DoEvents();
                Check(f.Detail.Columns[3].Text==b.Name && f.Detail.Items.Count==defs.Length+
                    Skills31.Roles.Count(r=>r.Applies344(a.Position)) &&
                    sheet.AccessibleDescription.Split(new[]{"Ключевой навык · "},StringSplitOptions.None).Length==4,
                    "comparison and highlights");
                if(sheet.AutoScrollMinSize.Height>sheet.ClientSize.Height)
                    f.Height+=sheet.AutoScrollMinSize.Height-sheet.ClientSize.Height+8;
                Application.DoEvents();
                string file=goalie?"RC8-Goalies.png":"RC8-Skaters.png";
                using(var bitmap=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new Rectangle(Point.Empty,f.Size));
                    bitmap.Save(Path.Combine(output,file),System.Drawing.Imaging.ImageFormat.Png);
                }
                Console.WriteLine("PASS {0} · {1} skills · {2} · {3}",file,defs.Length,role,diff);
                if(!goalie)
                {
                    var tabs=f.Controls.OfType<TabControl>().Single();
                    tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Развитие");
                    Application.DoEvents();
                    using(var image=new Bitmap(f.Width,f.Height))
                    {
                        f.DrawToBitmap(image,new Rectangle(Point.Empty,f.Size));
                        image.Save(Path.Combine(output,"RC8-Development.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                f.Close();
            }
        }
    }
}
