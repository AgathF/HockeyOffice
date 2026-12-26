using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        internal static void Screens11(Career world,string root)
        {
            void Capture(Form f,string name)
            {
                Application.DoEvents();
                using(var bitmap=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new Rectangle(Point.Empty,f.Size));
                    bitmap.Save(Path.Combine(root,name+".png"),ImageFormat.Png);
                }
            }
            var players=world.Players.Concat(world.Reserve82).ToArray();
            int original=world.Club;
            try
            {
                foreach(var k in new[]{"nhl8474563","nhl8478399","nhl8479348","nhl8479543"})
                {
                    var p=players.Single(x=>x.Profile31?.Origin341?.RatingId==k);
                    world.Club=p.Team; // disposable local service check from the owning office
                    var view=Projection.Compare23(world,p);
                    var row=Summary31(p);
                    row.Group36=world.ClubNameV2(p);
                    row.Age=p.DisplayAge344(world.Date);
                    row.RatingText36=world.Rating36(p);
                    row.Rating=world.Mid36(p);
                    if(!PrivacyDesk9Test.Intervals(view) || !view.Skills["shot_block"].Contains("–") ||
                        !row.RatingText36.Contains("–"))throw new InvalidDataException("Owned card "+k);
                    using(var f=new SkillWindow31(row,key=>{},()=>{},()=>{}))
                    {
                        f.Opacity=0;
                        f.InstallTactics42((phase,key)=>{});
                        SportPresentation231.Compare(f,world.Club,new[]{row},new[]{view},()=>{},false,"");
                        f.RefreshGrowth33(world,p);
                        f.Tactical.Refresh42(world,p,view);
                        f.ClientSize=new Size(72*f.Font.Height,48*f.Font.Height);
                        f.Show();
                        Application.DoEvents();
                        var sheet=f.Controls.OfType<TabControl>().Single().TabPages[0].Controls.OfType<ProfileSheetV2>().Single();
                        if(sheet.AutoScrollMinSize.Height>sheet.ClientSize.Height)
                            f.Height+=sheet.AutoScrollMinSize.Height-sheet.ClientSize.Height+8;
                        Capture(f,k);
                        f.Close();
                        Console.WriteLine("PASS {0} · {1} {2} / {3}",k,p.Name,view.Skills["shot_block"],row.RatingText36);
                    }
                }
            }
            finally {world.Club=original;}
            string path=Path.Combine(root,"sample-2.xml");
            var c=Career.NewOffice31(2,4204,true);
            Saves.Write(c,path);
            using(var office=new Office(i=>Path.Combine(root,"sample-"+i+".xml")))
            {
                office.Opacity=0;
                office.Activate(c,path);
                office.Show();
                Application.DoEvents();
                office.OpenCareerMenu();
                var menu=office.Desks.Single(x=>x.Text=="Карьеры и сохранения");
                Capture(menu,"Career");
                menu.Close();
                var loan=Opening11.Changes.First(x=>x.Payer==2 && x.Assignment!=0);
                office.OpenFarm(1,loan.Source);
                var farm=office.Desks.Single(x=>x.Text=="ВХЛ и резерв");
                farm.ClientSize=new Size(1250,730);
                Capture(farm,"Loan");
                farm.Close();
                office.Close();
            }
            Console.WriteLine("PASS owner career and parent loan screens");
        }
    }
}
