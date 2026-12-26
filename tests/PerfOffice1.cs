using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        // Create native control handles, but do not display a window or wait for paint.
        internal void ProbeMarket1()
        {
            if(game==null || game.Room!=null || game.Club!=0) throw new InvalidDataException("solo club 0 only");
            var listHandle=players.Handle;
            if(pendingMarket21)PerfStudy1.Time("openMarket",ApplyMarket);
            PerfStudy1.Metric("initial.rows",players.Items.Count,"count");
            PerfStudy1.Time("selectFree",()=>pool73.SelectedIndex=3);
            if(players.Items.Cast<ListViewItem>().Any(item=>((Player)item.Tag).Team>=0))
                throw new InvalidDataException("free filter");
            PerfStudy1.Metric("free.rows",players.Items.Count,"count");
            for(int i=1;i<=3;i++)
            {
                PerfStudy1.Time("filter"+i,()=>ApplyMarket());
                PerfStudy1.Time("type"+i,()=>marketQuery.Text="иван");
                PerfStudy1.Metric("type.rows"+i,players.Items.Count,"count");
                PerfStudy1.Time("erase"+i,()=>marketQuery.Clear());
            }
            PerfStudy1.Time("all",()=>pool73.SelectedIndex=0);
            using(var f=MarketWindow73(3))
            {
                var grid=(DataGridView)f.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<DataGridView>().Single();
                var gridHandle=grid.Handle;
                for(int i=1;i<=3;i++) PerfStudy1.Time("grid"+i,(Action)f.Tag);
                PerfStudy1.Metric("grid.rows",grid.Rows.Count,"count");
            }
        }

        internal void ProbeDay1()
        {
            int before=game.Day;
            day14=true;
            BusyState14();
            PerfStudy1.Time("step",()=>game.Advance());
            PerfStudy1.Time("commitDay",()=>CommitDay14());
            if(game.Day!=before+1 || Saves.Read(activeSave).Day!=game.Day) throw new InvalidDataException("day commit");
        }
    }
}
