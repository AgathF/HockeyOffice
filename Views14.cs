using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        static IEnumerable<Control> Descendants14(Control root)
        {
            foreach(Control c in root.Controls)
            {
                yield return c;
                if(c.HasChildren)foreach(var x in Descendants14(c))yield return x;
            }
        }

        static object Key14(object value)
        {
            if(value is Player p)return p.Id;
            if(value is PlayerRow player)return player.Id;
            if(value is ClubRow23 row)return row.Key;
            if(value is NhlCapRow82 cap)return cap.Id;
            if(value is ClubBid bid)return bid.Buyer;
            if(value is StaffCandidate staff)return staff;
            if(value is RankRow rank)return rank.Club;
            return value;
        }

        // Recreate neither the form nor its active control. Restore only surviving identities.
        internal static void Preserve14(Form form,Action update)
        {
            var restore=new List<Action>();
            foreach(var c in Descendants14(form).Where(x=>x.IsHandleCreated && !x.IsDisposed))
            {
                if(c is ListView list && list.View==View.Details && list.Items.Count>0)
                {
                    var top=list.TopItem;
                    int first=top?.Index??0;
                    object topKey=Key14(top?.Tag);
                    object key=Key14(list.SelectedItems.Count==1?list.SelectedItems[0].Tag:null);
                    int sorted=(list as SortableTable)?.Sorted14??-1;
                    bool descending=(list as SortableTable)?.Descending14??false;
                    string header=sorted<0 || sorted>=list.Columns.Count?null:list.Columns[sorted].Text.TrimEnd(' ','▲','▼');
                    restore.Add(()=>{
                        if(list.IsDisposed || !list.IsHandleCreated || list.Items.Count==0)return;
                        if(header!=null && sorted<list.Columns.Count && list.Columns[sorted].Text==header &&
                            list is SortableTable sortable && sortable.Sorted14<0)
                        {
                            sortable.SortColumn(sorted);
                            if(descending)sortable.SortColumn(sorted);
                        }
                        if(key!=null && (list.SelectedItems.Count!=1 || !Equals(key,Key14(list.SelectedItems[0].Tag))))
                        {
                            var row=list.Items.Cast<ListViewItem>().FirstOrDefault(r=>Equals(key,Key14(r.Tag)));
                            if(row!=null){list.SelectedItems.Clear();row.Selected=true;row.Focused=true;}
                        }
                        if(top!=null && list.Items.Count>0 && list.Visible)
                        {
                            var row=topKey==null?null:list.Items.Cast<ListViewItem>().FirstOrDefault(r=>Equals(topKey,Key14(r.Tag)));
                            list.TopItem=row??list.Items[Math.Min(first,list.Items.Count-1)];
                        }
                    });
                }
                else if(c is DataGridView grid && grid.RowCount>0)
                {
                    int first=grid.FirstDisplayedScrollingRowIndex;
                    int left=grid.HorizontalScrollingOffset;
                    var key=Key14(grid.CurrentRow?.Tag);
                    int col=grid.CurrentCell?.ColumnIndex??0;
                    var sorted=grid.SortedColumn;
                    var dir=grid.SortOrder;
                    restore.Add(()=>{
                        if(grid.IsDisposed || !grid.IsHandleCreated || grid.RowCount==0)return;
                        if(sorted!=null && sorted.DataGridView==grid && sorted.SortMode==DataGridViewColumnSortMode.Automatic)
                            grid.Sort(sorted,dir==SortOrder.Descending?System.ComponentModel.ListSortDirection.Descending:System.ComponentModel.ListSortDirection.Ascending);
                        if(key!=null && col<grid.ColumnCount && grid.Columns[col].Visible)
                        {
                            var row=grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r=>r.Visible && Equals(key,Key14(r.Tag)));
                            if(row!=null)grid.CurrentCell=row.Cells[col];
                        }
                        if(!grid.Visible || grid.RowCount==0 || grid.ClientSize.Height<=grid.ColumnHeadersHeight)return;
                        if(first>=0 && first<grid.RowCount && grid.Rows[first].Visible && !grid.Rows[first].Frozen)
                            grid.FirstDisplayedScrollingRowIndex=first;
                        if(left>0)grid.HorizontalScrollingOffset=left;
                    });
                }
                else if(c is ScrollableControl panel && panel.AutoScroll && panel.AutoScrollPosition!=Point.Empty)
                {
                    var p=panel.AutoScrollPosition;
                    restore.Add(()=>{if(!panel.IsDisposed)panel.AutoScrollPosition=new Point(-p.X,-p.Y);});
                }
            }
            update();
            if(!form.IsDisposed)foreach(var reset in restore)reset();
        }

        // Economy pages rebuild their controls. Carry only edited fields, scoped to
        // this career, section, product and field. Never copy a numeric value by row index.
        sealed class Default14
        {
            public object Value;
        }
        static object Value14(Control c)
        {
            if(c is NumericUpDown number)return number.Value;
            if(c is ComboBox choice)return choice.SelectedItem;
            if(c is CheckBox check)return check.Checked;
            return null;
        }
        internal static void Track14(Control parent)
        {
            foreach(var c in Descendants14(parent))
                if(!string.IsNullOrEmpty(c.AccessibleName) && (c.Tag==null || c.Tag is Default14) && Value14(c)!=null)
                    c.Tag=new Default14{Value=Value14(c)};
        }
        int rendered14=-1;
        string Page14(int page)=>page==9?"9/"+commerceState.Page+"/"+commerceState.Item:page.ToString();
        Action EconomyDraft14()
        {
            int old=rendered14;
            rendered14=section;
            if(shownCareer!=game || old!=section || (old!=1 && old!=9))return ()=>{};
            var key=Page14(old);
            var fields=Descendants14(economyBody).Where(c=>c.Tag is Default14)
                .Select(c=>new { c.AccessibleName, Initial=((Default14)c.Tag).Value, Value=Value14(c) })
                .Where(x=>!Equals(x.Initial,x.Value)).ToArray();
            return ()=>{
                if(fields.Length==0 || key!=Page14(section))return;
                var changes=new List<string>();
                foreach(var c in Descendants14(economyBody).Where(x=>x.Enabled && x.Tag is Default14).ToArray())
                {
                    var field=fields.FirstOrDefault(x=>x.AccessibleName==c.AccessibleName);
                    if(field==null || Equals(Value14(c),field.Value))continue;
                    if(!Equals(field.Initial,Value14(c)))changes.Add(field.AccessibleName+" · теперь "+Value14(c));
                    if(c is NumericUpDown n && field.Value is decimal v && v>=n.Minimum && v<=n.Maximum)n.Value=v;
                    if(c is CheckBox check && field.Value is bool flag)check.Checked=flag;
                    if(c is ComboBox choice && choice.Items.Contains(field.Value))choice.SelectedItem=field.Value;
                }
                if(changes.Count!=0)Desk14.Note(this,Stale14+"\r\n"+string.Join("\r\n",changes),"Экономика · проверьте черновик");
            };
        }

        private void Sync14(string player)
        {
            Preserve14(this,()=>RefreshAll(player));
            RefreshDesks();
        }
    }
}
