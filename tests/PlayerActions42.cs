using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

namespace HockeyOffice
{
    internal static class CheckActions42
    {
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                string dir=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using (var app=new Office(i=>Path.Combine(dir,"ui-"+i+".xml")))
                {
                    app.Show();
                    Application.DoEvents();
                    app.ActionsSmoke42(dir,args.Skip(1).FirstOrDefault());
                    app.Close();
                }
                Console.WriteLine("PASS A1");
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e);return 1; }
        }
    }

    internal partial class Office
    {
        internal void ActionsSmoke42(string dir,string mode)
        {
            bool capture=mode=="capture";
            bool views=mode=="views" || capture;
            void Check(bool test,string name)
            {
                if (!test) throw new Exception(name);
                Console.WriteLine("OK "+name);
            }
            void Shot(Form form,string name,ContextMenuStrip popup=null)
            {
                Application.DoEvents();
                var rect=form.RectangleToScreen(form.ClientRectangle);
                if (popup!=null) rect=Rectangle.Union(rect,popup.Bounds);
                using (var output=new Bitmap(rect.Width,rect.Height))
                {
                    using (var frame=new Bitmap(form.Width,form.Height))
                    {
                        form.DrawToBitmap(frame,new Rectangle(Point.Empty,frame.Size));
                        using (var g=Graphics.FromImage(output)) g.DrawImageUnscaled(frame,form.Left-rect.Left,form.Top-rect.Top);
                    }
                    if (popup!=null)
                    {
                        using (var layer=new Bitmap(popup.Width,popup.Height))
                        {
                            popup.DrawToBitmap(layer,new Rectangle(Point.Empty,popup.Size));
                            using (var g=Graphics.FromImage(output)) g.DrawImageUnscaled(layer,popup.Left-rect.Left,popup.Top-rect.Top);
                        }
                    }
                    output.Save(Path.Combine(dir,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            ContextMenuStrip Right(ListView list,ListViewItem row)
            {
                row.EnsureVisible();
                Application.DoEvents();
                var b=row.Bounds;
                Point at=new Point(130,b.Top+b.Height/2);
                typeof(Control).GetMethod("OnMouseUp",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(list,
                    new object[]{new MouseEventArgs(MouseButtons.Right,1,at.X,at.Y,0)});
                Application.DoEvents();
                var popup=currentActions42;
                Check(popup!=null && popup.Visible && (string)popup.Tag==RowId42(row.Tag),"popup targets hit ID");
                return popup;
            }
            ToolStripMenuItem Item(ContextMenuStrip m,string prefix) =>
                m.Items.OfType<ToolStripMenuItem>().SelectMany(i=>new[]{i}.Concat(i.DropDownItems.OfType<ToolStripMenuItem>()))
                    .Single(i=>i.Text.StartsWith(prefix,StringComparison.Ordinal));
            void Click(ContextMenuStrip m,string prefix)
            {
                Item(m,prefix).PerformClick();
                if (!m.IsDisposed) m.Close();
                Application.DoEvents();
            }

            var account=game.Accounts[game.Club];
            var store=account.Retail6;
            int deals=store.Deals.Count;
            if (!views)
            {
                var quote=game.Offers6(game.Club).First();
                game.Sign6(game.Club,quote);
                Check(store.Deals.Count==deals+1 && store.Items.Count>0 && !ContractPolicy42.Bonuses &&
                      game.WinReserve41(game.Club)==0,"G6 store and sponsor, no salary bonus reserve");
            }

            pages.SelectedTab=squad28;
            positionFilter.SelectedIndex=2;
            ((SortableTable)roster).SortColumn(0);
            roster.Items[0].Selected=true;
            var defenderRow=roster.Items[2];
            var def=(Player)defenderRow.Tag;
            Check(SelectedFrom(roster)!=def && def.Position=="Защитник","sorted and filtered, different selection");
            var menu=Right(roster,defenderRow);
            Shot(this,"Roster-A1",menu);
            if (capture) menu.Close();
            else if (views)
            {
                Click(menu,"Изменить игровой номер");
                Check(Desks.Last().Text.Contains(def.Name),"number editor receives clicked player");
            }
            else {
                Click(menu,"Продлить");
                Check(Desks.Last().Text.Contains(def.Name),"renewal targets clicked player");
            }
            CloseDesks();

            pages.SelectedTab=market28;
            marketPosition.SelectedIndex=1;
            ((SortableTable)players).SortColumn(0);
            var rival=players.Items.Cast<ListViewItem>().Take(5).Last(i=>((Player)i.Tag).Team>=0);
            var target=(Player)rival.Tag;
            players.Items[0].Selected=true;
            menu=Right(players,rival);
            Shot(this,"Market-A1",menu);
            if (capture) { menu.Close(); return; }
            if (views)
            {
                Click(menu,"Назначить скаута");
                Check(Desks.Last().Name=="ScoutPickerV2" && (string)Desks.Last().Tag==target.Id,"scout receives exact target");
                CloseDesks();
                OpenFarm(1,game.Farm.First(x=>x.Team==game.Club).Id);
                Application.DoEvents();
                var list=Desks.Last().Controls.OfType<ListView>().Single();
                menu=Right(list,list.SelectedItems[0]);
                Click(menu,"Открыть профиль");
                Check(Desks.Count==2,"farm profile");
                CloseDesks();
                var junior=game.Youth41.First(p=>p.Team==game.Club);
                OpenAcademy41(junior.Id);
                Application.DoEvents();
                var school=Desks.Last().Controls.OfType<TabControl>().Single().SelectedTab.Controls.OfType<ListView>().Single();
                menu=Right(school,school.SelectedItems[0]);
                Click(menu,"Открыть профиль");
                Check(Desks.Last().Text.Contains(junior.Name),"academy profile");
                CloseDesks();
                return;
            }
            Click(menu,"Добавить");
            Check(game.Watchlist.Contains(target.Id) && game.Watchlist.Count==1,"only the target is watched");

            pages.SelectedTab=squad28;
            positionFilter.SelectedIndex=0;
            var pupil=game.Players.First(x=>x.Team==game.Club && x.BirthYear>0 && game.Date.Year-x.BirthYear<=23 && !x.Relief);
            MentorWindow42(pupil);
            Application.DoEvents();
            var mentors=Desks.Last();
            Check(mentors.Controls.OfType<ListView>().Single().Items.Count>0,"mentor candidates");
            Shot(mentors,"Mentors-A1");
            CloseDesks();

            // Two deliberately controlled box scores, no simulation or season advance.
            game.Day=5;
            for (int day=1;day<=3;day+=2)
            {
                var m=new PeriodGame { Home=game.Club,Away=1,Day=day,Period=3,Stage=0 };
                m.Squad.Add(new MatchPlayer {Id=def.Id,Name=def.Name,Played=true,Side=0,Defender=true,
                    IceSeconds=1220,EvenSeconds=1050,KillSeconds=170,Takeaways=3,Recoveries=2});
                game.Games.Add(m);
            }
            positionFilter.SelectedIndex=2;
            var subject=roster.Items.Cast<ListViewItem>().Single(i=>i.Tag==def);
            menu=Right(roster,subject);
            double morale=def.Morale;
            int trust=def.TrustOwner,rating=def.Overall;
            Click(menu,"Похвалить");
            var talk=Desks.Last();
            var say=(Button)talk.Controls.Find("Say42",true).Single();
            Check(say.Enabled,"defender eligible without goals or assists");
            say.PerformClick();
            Application.DoEvents();
            Check(def.Morale>morale && def.TrustOwner>trust && def.Overall==rating && !say.Enabled,"praise once, no skill boost");
            Shot(talk,"Talk-A1");
            var copy=Saves.Read(activeSave);
            Player saved=copy.FindPro(def.Id);
            Check(copy.Accounts[copy.Club].Retail6.Deals.Count==deals+1 && saved.Conversation.Day==5 &&
                copy.Watchlist.Contains(target.Id),"combined save and reload");
            copy.Day+=7;
            copy.DiscussForm42(saved,Feedback42.Support);
            Check(saved.Morale==def.Morale && saved.TrustOwner==def.TrustOwner && saved.Conversation.Day==5,
                "same games cannot be reused after a week");
            CloseDesks();
        }
    }
}
