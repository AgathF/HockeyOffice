using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        void CheckViews28(Action<Form,string> shot,Action<bool,string> check,string key)
        {
            var p=roster.Items.Cast<ListViewItem>().Select(row=>(Player)row.Tag).First(x=>!x.Relief && x.Profile31!=null);
            FocusRow42(roster,p.Id);
            var order=(SortableTable)roster;
            order.ClearSort();
            order.SortColumn(0);order.SortColumn(0);team28.Reveal();
            for(int i=0;i<team28.Modes.Length;i++)
            {
                team28.Modes[i].PerformClick();
                Application.DoEvents();
                shot(this,"squad28-"+key+"-"+i);
                check(team28.Mode==i && team28.CurrentId==p.Id && roster.Width>=team28.Width-70 &&
                    team28.Card.Enabled && roster.Bottom<team28.Actions.Top,"full roster, selection "+key+"/"+i);
                var row=roster.SelectedItems[0];
                string value(string caption)=>row.SubItems[roster.Columns.Cast<ColumnHeader>()
                    .Single(h=>h.Text.TrimEnd(' ','▲','▼')==caption).Index].Text;
                check(value("Амплуа")==p.Position && (i!=0 && i!=3 ||
                    value("Стиль")==game.VisibleFit(p)+"/100" &&
                    value("Освоение")==Math.Round(p.Familiarity[game.Style])+"/100") &&
                    (i!=3 || value("Потенциал")==game.PeakBand28(p) &&
                     value("Контракт до")==game.ContractText41(p) &&
                     value(Nhl82.Is(game.Club)?"Потолок, млн $":"Оклад, млн ₽")==game.RosterPay14(p)),
                    "position, style and combined view "+key+"/"+i);
                check(row.SubItems[i==2?2:3].Text==p.Overall.ToString() &&
                    (i!=0 || row.SubItems[1].Text==p.DisplayAge344(game.Date).ToString() &&
                        row.SubItems[7].Text.Length>0) &&
                    (i!=1 || row.SubItems[4].Text==game.PeakBand28(p) && row.SubItems[5].Text==game.Sample27(p).ToString()) &&
                    (i!=2 || row.SubItems[3].Text==game.RosterPay14(p) && row.SubItems[4].Text==game.ContractText41(p)),
                    "authorized fields "+key+"/"+i);
                check(team28.Controls.Cast<Control>().Where(c=>c.Visible).All(c=>team28.ClientRectangle.Contains(c.Bounds)) &&
                    team28.Modes.Last().Right<=positionFilter.Left && positionFilter.Right<=healthy21.Left &&
                    healthy21.Right<=team28.Club.Left && team28.Club.Bottom<roster.Top &&
                    team28.Right+pages.Left<=viewport.ClientSize.Width,"squad bounds "+key+"/"+i);
            }
            team28.Modes[0].PerformClick();
            check(order.Sorted14==0 && order.Descending14 && team28.CurrentId==p.Id,"restore sort by view");
            order.ClearSort();
            team28.Overview.PerformClick();Application.DoEvents();
            check(team28.Detailed && rosterMap.Visible && roster.Right<rosterMap.Left &&
                rosterCard.Parent.Bottom<team28.Actions.Top && rosterCard.Text.Contains(p.Name),"brief detail "+key);
            if(key=="1040-1")shot(this,"short28");
            team28.Overview.PerformClick();
        }
    }
}

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        // Mount the two real pages on an inert form. No session entry or transport.
        internal void CheckOffice28(Overview data,string dir)
        {
            using(var f=new Form{StartPosition=FormStartPosition.Manual,Location=new Point(-5000,-5000),
                ShowInTaskbar=false,Font=Font,ClientSize=new Size(930,480)})
            {
                var home=desk28.FindPage26();
                var squad=team28.FindPage26();
                var tabs=new TabControl{Dock=DockStyle.Fill};
                tabs.TabPages.Add(home);tabs.TabPages.Add(squad);
                f.Controls.Add(tabs);
                State=data;
                RenderOffice28(data,true);
                f.Show();Application.DoEvents();
                var check=new Action<bool,string>(PrivacyDesk9Test.Require);
                check(tabs.SelectedTab==home && desk28.Mail[0].Visible && desk28.Tasks[0].Visible,
                    "local manager home with mail and agenda");
                tabs.SelectedTab=squad;Application.DoEvents();
                var grid=team28.Grid;
                string id=team28.CurrentId;
                check(grid.Items.Count==data.Sport.Own.Count && id!=null && team28.Card.Enabled,"local manager roster");
                team28.Modes[1].PerformClick();
                check(team28.Mode==1 && grid.SelectedItems[0].SubItems[4].Text==data.Sport.Own[id].Squad28.Peak,
                    "local manager development");
                team28.Modes[2].PerformClick();
                RenderOffice28(data,false);
                check(team28.Mode==2 && team28.CurrentId==id &&
                    grid.SelectedItems[0].SubItems[3].Text==data.Sport.Own[id].Squad28.Pay,"local manager contracts on refresh");
                ScoutingV2Smoke.Capture(f,System.IO.Path.Combine(dir,"local-desk28.png"));
                f.Close();
            }
        }
    }
}
