using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,int command);

        // Only answer the test calendar's own modal dialog on this UI thread.
        static void ConfirmSkip426(Form calendar,Button advance,DialogResult answer)
        {
            const int GW_OWNER=4,WM_COMMAND=0x111;
            using(var timer=new Timer{Interval=60})
            {
                timer.Tick+=(s,e)=>{
                    var box=GetActiveWindow();
                    if(box!=IntPtr.Zero && GetWindow(box,GW_OWNER)==calendar.Handle)
                    {
                        timer.Stop();
                        PostMessage(box,WM_COMMAND,(IntPtr)(int)answer,IntPtr.Zero);
                    }
                };
                timer.Start();
                advance.PerformClick();
            }
        }

        void CheckCalendar426(Action<Form,string> shot,Action<bool,string> check)
        {
            const string action="SimulateToDate426";
            Form calendar()=>Desks.Single(f=>f.Name=="LeagueOverview82");
            T field<T>(Form form,string name) where T:Control=>(T)form.Controls.Find(name,true).Single();
            int start=game.Day;
            menu21.Controls.OfType<Button>().Single(b=>b.Text=="Календарь").PerformClick();
            Application.DoEvents();
            var view=calendar();
            var month=field<HockeyMonth>(view,"SeasonMonth422");
            var table=field<ListView>(view,"SeasonTable422");
            var advance=field<Button>(view,action);
            var first=game.NextClubGame().Day;
            bool targets(int day)=>advance.Visible && advance.Enabled && advance.Text.Contains(game.DateOf(day));
            check(targets(first),"calendar opens with next match date");
            shot(view,"calendar");
            var size=view.Size;
            view.Size=view.MinimumSize;
            Application.DoEvents();
            check(advance.Parent.ClientRectangle.Contains(advance.Bounds) &&
                advance.Top==field<Button>(view,"MonthView422").Top && month.Days>=28,"action fits minimum window");
            view.Size=size;
            field<Button>(view,"CurrentMonth422").PerformClick();
            check(month.SelectedDay==start && !advance.Enabled,"today is read only");

            int empty=start+2;
            month.Refresh();
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var cells=(Dictionary<int,Rectangle>)typeof(HockeyMonth).GetField("cells",flags).GetValue(month);
            var r=cells[empty];
            var point=new Point(r.Left+r.Width/2,r.Top+r.Height/2);
            MouseAt(month,0x201,point);
            MouseAt(month,0x202,point);
            check(targets(empty) && month.AccessibleDescription.Contains("Нет событий") &&
                game.Day==start && !Running14,"click on empty day selects without advancing");
            field<Button>(view,"TableView422").PerformClick();
            check(table.SelectedItems.Count==0 && !advance.Enabled,"no stale date in table with no selection");
            field<Button>(view,"MonthView422").PerformClick();
            check(targets(empty),"empty day remains selected in month");
            void run(int day,bool cancel=false)
            {
                advance.PerformClick();
                var progress=busyDesk;
                check(Running14 && progress.Text.Contains(game.DateOf(day)),"simulation started for "+game.DateOf(day));
                if(cancel)progress.Controls.OfType<Button>().Single().PerformClick();
                var timer=System.Diagnostics.Stopwatch.StartNew();
                while(Running14 && timer.Elapsed.TotalSeconds<90)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(10);
                }
                check(!Running14 && game.Day==(cancel?start:day),cancel?"cancel before first tick":"reached "+game.DateOf(day));
                if(!cancel)
                {
                    check(!advance.Enabled && advanceDay.Enabled && header.Text==game.DateOf(day),"open calendar and office refreshed");
                    progress.Close();
                }
                Application.DoEvents();
            }
            run(empty,true);
            run(empty);
            check(Saves.Read(activeSave).Day==empty,"empty day autosaved");
            month.SelectDay(start);
            check(!advance.Enabled,"past date is read only");
            month.SelectDay(first);
            month.ShowGames(first);
            var row=table.Items.Cast<ListViewItem>().First(i=>((GameRow)i.Tag).Day>first);
            int match=((GameRow)row.Tag).Day;
            table.SelectedItems.Clear();row.Selected=row.Focused=true;
            check(table.Visible && targets(match),"table targets the newly selected match");
            run(match);
            var loaded=Saves.Read(activeSave);
            check(loaded.Day==match && loaded.PendingFixtures && advanceDay.Text=="Играть сегодня" &&
                loaded.MatchesOn(first).Any() && !loaded.MatchesOn(match).Any(),"earlier game played, target fixtures pending after reload");
            loaded.Advance();
            check(loaded.Day==match && !loaded.PendingFixtures && loaded.MatchesOn(match)
                .Count(g=>g.Home==loaded.Club || g.Visitors==loaded.Club)==1,"resume plays club match once on the selected day");
            field<Button>(view,"MonthView422").PerformClick();
            month.SelectDay(first);
            check(!advance.Enabled && field<Button>(view,"Протокол").Enabled,"played game keeps protocol only");
            field<ComboBox>(view,"LeagueYear22").SelectedIndex=1;
            Application.DoEvents();
            check(!calendar().Controls.Find(action,true).Any(),"archive has no simulation action");
            calendar().Close();

            // Two local managers on one PC. No listener or network client.
            string path=System.IO.Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME"),"hotseat426.xml");
            var people=new[]{0,1}.Select(i=>new Registration{Club=i,Name="GM"+i,Pin="TEST"+i}).ToArray();
            using(var room=Session.Create(path,2,false,people,426))
            {
                var season=Projection.Year(room.Model,room.Model.SeasonYear);
                foreach(int seat in new[]{1,0})
                {
                    var user=room.Enter(seat,people[seat].Pin);
                    using(var desk=new CoopDesk(q=>room.Handle(user,q),seat==0,true,null))
                    {
                        void wait()
                        {
                            Application.DoEvents();
                            while(desk.Busy){System.Threading.Thread.Sleep(10);Application.DoEvents();}
                        }
                        desk.Show();wait();
                        desk.ShowTotals(season,true);wait();
                        var local=desk.OwnedForms.Single(f=>f.Name=="LeagueOverview82");
                        if(seat!=0)
                        {
                            check(!desk.CanSkip && !local.Controls.Find(action,true).Any(),"second local manager has no skip action");
                            continue;
                        }
                        var grid=field<HockeyMonth>(local,"SeasonMonth422");
                        var skip=field<Button>(local,action);
                        grid.SelectDay(season.Through+32);
                        check(!skip.Enabled,"host limit blocks day 32");
                        grid.SelectDay(season.Through+31);
                        check(skip.Enabled,"host can select day 31");
                        grid.SelectDay(season.Through+2);
                        ConfirmSkip426(local,skip,DialogResult.No);
                        check(local.Visible && !desk.Busy && room.Model.Day==season.Through,"host declines, date unchanged");
                        ConfirmSkip426(local,skip,DialogResult.Yes);wait();
                        check(local.IsDisposed && room.Model.Day==season.Through+2 && desk.State.League.Day==room.Model.Day,
                            "confirmed host skip advances the local room to selected day");
                    }
                }
            }
        }
    }
}
