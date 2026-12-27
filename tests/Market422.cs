using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        void CheckViews422(Action<Form,string> shot,Action<bool,string> check)
        {
            T field<T>(Control parent,string name) where T:Control=>(T)parent.Controls.Find(name,true).Single();
            void type(Control parent,string key,string text)=>field<TextBox>(parent,key+"422").Text=text;
            void choose(Control parent,string key)=>field<Button>(parent,key+"422").PerformClick();
            using(var range=new MarketFilters422())
            {
                type(range,"AgeMin","18");type(range,"AgeMax","22");
                type(range,"RatingMin","75");type(range,"SalaryMax","90,5");
                check(range.Matches(18,"70–80","≈ 81–100 млн ₽") && range.Matches(22,"75","0,905 млн USD") &&
                    !range.Matches(23,"99","85 млн ₽") && !range.Matches(20,"74","85 млн ₽") &&
                    !range.Matches(20,"75","91 млн ₽") && !range.Matches(20,"75","—"),"visible midpoints, unknown salary and inclusive bounds");
                var mode=field<ComboBox>(range,"RangeMode422");
                mode.SelectedIndex=1;
                check(!range.Matches(21,"70–80","80 млн ₽") && !range.Matches(21,"75–85","81–100 млн ₽") &&
                    range.Matches(21,"75–85","80–90 млн ₽"),"whole estimate");
                mode.SelectedIndex=2;
                check(range.Matches(21,"69–75","90,5–110 млн ₽") && !range.Matches(21,"69–74","20 млн ₽"),"intersection");
                range.Reset(true);
                type(range,"SalaryMax","0.905");
                check(range.Matches(28,"—","90,5 млн ₽") && !range.Matches(28,"—","0,91 млн USD"),"USD and RUB on the same game scale");
            }
            ClientSize=new Size(1580,930);
            pages.SelectedTab=market28;
            Application.DoEvents();
            int total=players.Items.Count;
            pool73.SelectedIndex=1;
            marketPosition.SelectedItem="Нападающий";
            type(marketRanges,"AgeMin","20");type(marketRanges,"AgeMax","30");
            type(marketRanges,"RatingMin","65");type(marketRanges,"RatingMax","85");
            type(marketRanges,"SalaryMin","10");type(marketRanges,"SalaryMax","60");
            check(players.Items.Count>0 && players.Items.Count<total && players.Items.Cast<ListViewItem>().All(row=>{
                var p=(Player)row.Tag;
                return p.Position=="Нападающий" && Show73(p,1,-1) && p.DisplayAge344(game.Date)>=20 &&
                    p.DisplayAge344(game.Date)<=30 && marketRanges.Matches(p.DisplayAge344(game.Date),
                        game.PublicRating82(p),game.MarketPay14(p));
            }),"main market, six bounds with league and position");
            var withPhoto=players.Items.Cast<ListViewItem>().FirstOrDefault(i=>System.IO.File.Exists(Mammoth9.Portrait(((Player)i.Tag).Id)));
            if(withPhoto!=null){players.SelectedItems.Clear();withPhoto.Selected=true;withPhoto.EnsureVisible();}
            shot(this,"market");
            type(marketRanges,"AgeMin","32");
            check(!marketRanges.Valid && players.Items.Count==0 && Selected==null && !send.Enabled &&
                filterSummary.Text==MarketFilters422.Invalid,"invalid interval clears stale offer · "+filterSummary.Text);
            ResetMarket();
            check(!marketRanges.Active && marketRanges.Valid && players.Items.Count==total,"reset all market restrictions");
            pool73.SelectedIndex=3;
            type(marketRanges,"SalaryMax","30");
            check(players.Items.Count>0 && players.Items.Cast<ListViewItem>().All(r=>
                ((Player)r.Tag).Team<0 && r.SubItems[10].Text.StartsWith("≈ ")),"free agents use estimates");
            ResetMarket();
            using(var f=MarketWindow73(1))
            {
                f.Show(this);Application.DoEvents();
                var grid=Descendants14(f).OfType<DataGridView>().Single();
                type(f,"AgeMax","25");type(f,"RatingMin","60");type(f,"SalaryMax","50");
                check(grid.RowCount>0 && grid.Rows.Cast<DataGridViewRow>().All(row=>
                    (int)row.Cells[4].Value<=25 && row.Cells[6].Value.ToString()!="—"),"league market filters");
                shot(f,"leagues");
                f.Close();
            }
            OpenInternational85();
            Application.DoEvents();
            var intl=Desks.OfType<InternationalWindow85>().Single();
            var foreign=field<SortableTable>(intl,"InternationalTable85_0");
            int all=foreign.Items.Count;
            type(intl,"AgeMax","26");type(intl,"RatingMin","70");type(intl,"SalaryMax","500");
            check(foreign.Items.Count>0 && foreign.Items.Count<all && foreign.Items.Cast<ListViewItem>().All(i=>
                ((MarketRow85)i.Tag).Age<=26 && i.SubItems[3].Text==((MarketRow85)i.Tag).Rating422 &&
                i.SubItems[4].Text==((MarketRow85)i.Tag).Pay422),"international filters and visible fields");
            shot(intl,"international");
            intl.Size=intl.MinimumSize;
            Application.DoEvents();
            var smallFilters=field<MarketFilters422>(intl,"MarketFilters422");
            shot(intl,"international-small");
            check(smallFilters.Controls.Cast<Control>().All(c=>smallFilters.ClientRectangle.Contains(c.Bounds)) &&
                field<ComboBox>(smallFilters,"RangeMode422").Width>=138 && foreign.ClientSize.Height>=90,
                "market controls and players fit narrow window");
            var tabs=intl.Controls.Find("InternationalTable85_0",true).Single().Parent.Parent as TabControl;
            tabs.SelectedIndex=1;
            check(!field<MarketFilters422>(intl,"MarketFilters422").Visible,"incoming bids are never hidden by player filters");
            intl.Close();

            ClientSize=new Size(2010,950);
            pages.SelectedTab=squad28;
            Application.DoEvents();
            string id=team28.CurrentId;
            foreach(int mode in new[]{0,2,3})
            {
                team28.Modes[mode].PerformClick();
                shot(this,mode==3?"all":mode==2?"contracts":"match");
                check(team28.CurrentId==id,"same player in "+team28.Modes[mode].Text);
            }
            var sort=(SortableTable)roster;
            sort.SortColumn(5);
            int[] levels=roster.Items.Cast<ListViewItem>().Select(row=>(int)Math.Round(((Player)row.Tag).Familiarity[game.Style])).ToArray();
            check(levels.SequenceEqual(levels.OrderBy(n=>n)),"sort by current system familiarity");
            team28.Modes[0].PerformClick();team28.Modes[3].PerformClick();
            check(sort.Sorted14==5 && team28.CurrentId==id,"combined view sort survives switching");
            ClientSize=new Size(1250,785);
            menu21.Controls.OfType<Button>().Single(b=>b.Text=="Календарь").PerformClick();
            Application.DoEvents();
            var calendar=Desks.Single(d=>d.Name=="LeagueOverview82");
            var month=field<HockeyMonth>(calendar,"SeasonMonth422");
            var table=field<SortableTable>(calendar,"SeasonTable422");
            var simulate=field<Button>(calendar,"SimulateToDate426");
            var clubBox=field<ComboBox>(calendar,"LeagueClub22");
            var stages=field<ComboBox>(calendar,"SeasonStage422");
            shot(calendar,"month");
            check(month.Visible && !table.Visible && !Descendants14(calendar).OfType<TextBox>().Any(b=>b.Visible) &&
                month.Days>=28 && clubBox.Text==Hockey.Clubs[game.Club] &&
                month.SelectedDay==game.NextClubGame().Day,"calendar button opens club month on next game");
            var initialSize=calendar.Size;
            int initialDays=month.Days;
            calendar.Size=calendar.MinimumSize;
            Application.DoEvents();month.Refresh();
            shot(calendar,"month-small");
            check(month.Days==initialDays,"club month at minimum window size");
            calendar.Size=initialSize;
            Application.DoEvents();
            month.MoveMonth(1);month.Refresh();
            var another=Fixture.Start.AddDays(month.SelectedDay);
            check(month.Days==DateTime.DaysInMonth(another.Year,another.Month),"monthly navigation");
            var item=table.Items.Cast<ListViewItem>().First(r=>((GameRow)r.Tag).Day>=month.SelectedDay);
            var fixture=(GameRow)item.Tag;
            month.SelectDay(fixture.Day);
            choose(calendar,"TableView");Application.DoEvents();
            check(!month.Visible && table.Visible && table.SelectedItems.Count==1 && table.SelectedItems[0].Tag==fixture,
                "month to table keeps game");
            shot(calendar,"table");
            var other=table.Items[1];
            table.SelectedItems.Clear();other.Selected=true;
            choose(calendar,"MonthView");Application.DoEvents();
            int selected=((GameRow)other.Tag).Day;
            check(month.SelectedDay==selected && month.AccessibleDescription.Contains(Hockey.Clubs[game.Club]),"table to month keeps date");
            month.ShowGames(selected);
            check(table.Visible && table.SelectedItems[0]==other,"open day from month");
            stages.SelectedIndex=2;
            choose(calendar,"MonthView");Application.DoEvents();
            check(table.Items.Count==0 && month.AccessibleDescription.Contains("Нет событий") && !simulate.Enabled,"empty playoff calendar");
            month.SelectDay(game.Day+1);
            check(simulate.Enabled && simulate.Text.Contains(game.DateOf(game.Day+1)),"date independent of fixture filter");
            stages.SelectedIndex=0;
            clubBox.SelectedIndex=0;
            var division=field<ComboBox>(calendar,"League82");
            for(int i=0;i<division.Items.Count;i++)
            {
                division.SelectedIndex=i;
                month.Refresh();
                check(month.Days>=28 && simulate.Enabled==(month.SelectedDay>game.Day) &&
                    (!simulate.Enabled || simulate.Text.Contains(game.DateOf(month.SelectedDay))) &&
                    (table.Items.Count==0 || table.Items.Cast<ListViewItem>()
                    .Any(r=>((GameRow)r.Tag).Day==month.SelectedDay)),"projected month "+division.Text);
            }
            choose(calendar,"TableView");
            calendar.Close();
            ClubCalendar21();Application.DoEvents();
            calendar=Desks.Single(d=>d.Name=="LeagueOverview82");
            check(field<SortableTable>(calendar,"SeasonTable422").Visible,"calendar remembers last view on reopen");
            calendar.Close();
        }
    }
}
