using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal class SortableTable : ListView, IComparer
    {
        static readonly CultureInfo Russian=CultureInfo.GetCultureInfo("ru-RU");
        static readonly Regex Parts=new Regex(@"[+-]?\d+(?:[,.]\d+)?|[^\d]+",RegexOptions.Compiled);
        static readonly string[] Positions={"Вратарь","Защитник","Нападающий"};
        int column=-1, direction=1;
        string caption;
        protected override void OnColumnClick(ColumnClickEventArgs e)
        {
            SortColumn(e.Column);
            base.OnColumnClick(e);
        }
        internal void SortColumn(int index)
        {
            if(column>=0)Columns[column].Text=caption;
            direction=column==index?-direction:1;
            column=index;
            caption=Columns[index].Text;
            Columns[index].Text=caption+(direction>0?" ▲":" ▼");
            ListViewItemSorter=this;
            Sort();
        }
        internal void ClearSort()
        {
            if(column>=0)Columns[column].Text=caption;
            column=-1;ListViewItemSorter=null;
        }
        static string SurnameFirst(string name)
        {
            int split=name.LastIndexOf(' ');
            return split<0?name:name.Substring(split+1)+" "+name.Substring(0,split);
        }
        static int Natural(string a,string b)
        {
            var left=Parts.Matches(a);var right=Parts.Matches(b);
            for(int i=0;i<Math.Min(left.Count,right.Count);i++){
                string x=left[i].Value,y=right[i].Value;
                double nx,ny;
                int result=double.TryParse(x.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out nx)
                    && double.TryParse(y.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out ny)
                    ?nx.CompareTo(ny):Russian.CompareInfo.Compare(x,y,CompareOptions.IgnoreCase);
                if(result!=0)return result;
            }
            return left.Count.CompareTo(right.Count);
        }
        public int Compare(object a,object b)
        {
            var left=(ListViewItem)a;var right=(ListViewItem)b;
            string x=left.SubItems[column].Text,y=right.SubItems[column].Text;
            if(caption=="Амплуа" || caption=="Позиция")
                return direction*Array.IndexOf(Positions,x).CompareTo(Array.IndexOf(Positions,y));
            if(caption=="Хоккеист"){x=SurnameFirst(x);y=SurnameFirst(y);}
            DateTime dx,dy;
            if(caption=="Дата" && left.Tag is ClubMessage && right.Tag is ClubMessage)
                return direction*((ClubMessage)left.Tag).Day.CompareTo(((ClubMessage)right.Tag).Day);
            if(DateTime.TryParseExact(x,new[]{"dd.MM.yyyy","dd.MM","dd.MM.yyyy HH:mm"},Russian,DateTimeStyles.None,out dx)
                && DateTime.TryParseExact(y,new[]{"dd.MM.yyyy","dd.MM","dd.MM.yyyy HH:mm"},Russian,DateTimeStyles.None,out dy))
                return direction*dx.CompareTo(dy);
            int cmp=Natural(x,y);
            return direction*(cmp==0?Russian.CompareInfo.Compare(left.Text,right.Text,CompareOptions.IgnoreCase):cmp);
        }
    }
}
