using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Keep the original order of a package. The first incoming contract can
    // have individual terms, independently of the current visual ordering.
    internal sealed class TradeTable424 : SortableTable
    {
        readonly List<ListViewItem> entries=new List<ListViewItem>();
        internal IEnumerable<ListViewItem> Picks=>entries.Where(row=>row.Index>=0 && row.Checked);
        internal string[] Ids()=>Picks.Select(row=>((PlayerRow)row.Tag).Id).ToArray();

        internal TradeTable424(bool package=true)
        {
            View=View.Details;
            CheckBoxes=package;
            FullRowSelect=true;
            MultiSelect=false;
            HideSelection=false;
            Dock=DockStyle.Fill;
            ShowItemToolTips=true;
            DoubleBuffered=true;
            Columns.Add("Хоккеист",185);
            Columns.Add("Ценность",96);
            Columns.Add("Зарплата",99);
            Columns.Add("Рейтинг",84);
            Columns.Add("Лет",53);
            Columns.Add("Амплуа",78);
            Columns.Add("Контракт до",123);
            Resize+=(s,e)=>Columns[0].Width=Math.Max(165,ClientSize.Width-537);
        }

        internal void AddPick(object tag,string name,string role,string value,string pay,string rating,int age,
            string end,bool selected=false,bool available=true)
        {
            string position=role=="Вратарь"?"ВР":role=="Защитник"?"З":"Н";
            var item=new ListViewItem(new[]{name,value,pay,rating,age.ToString(),position,end})
            {
                Tag=tag,
                ToolTipText=name+" · "+role+" · "+end+"\r\nЦенность для нашего клуба ≈ "+value+
                    (CheckBoxes?" млн ₽":" балл.")+(available?"":"\r\nНедоступен · резерв, договор или пауза после перехода")
            };
            if(!available)item.ForeColor=Color.DimGray;
            Items.Add(item);
            if(CheckBoxes){entries.Add(item);item.Checked=selected;}
            else if(selected){item.Selected=true;item.Focused=true;}
        }

        internal void AddRow(PlayerRow p,bool selected)
        {
            AddPick(p,p.Name,p.Position,p.ClubValue424??"—",p.Pay422?.Replace(" млн ₽","")??"—",
                p.RatingText36??"—",p.Age,p.End424??"—",selected);
        }

        public override int Compare(object a,object b)
        {
            string x=((ListViewItem)a).SubItems[Sorted14].Text,y=((ListViewItem)b).SubItems[Sorted14].Text;
            int order;
            if(Sorted14==2 || Sorted14==3)order=ComparePay14(x,y);
            else if(Sorted14==5)order=string.CompareOrdinal(x,y);
            else if(Sorted14==6)
            {
                DateTime End(string s)=>DateTime.TryParseExact(s.TrimStart('≈',' ').Split(' ')[0],
                    "dd.MM.yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)?date:DateTime.MinValue;
                order=End(x).CompareTo(End(y));
            }
            else return base.Compare(a,b);
            if(order==0)order=string.Compare(((ListViewItem)a).Text,((ListViewItem)b).Text,StringComparison.CurrentCulture);
            return Descending14?-order:order;
        }

        // Native checkbox lists also toggle the check when a name is double-clicked.
        // Only the checkbox and Space may change the offer.
        protected override void WndProc(ref Message m)
        {
            const int WM_LBUTTONDBLCLK=0x203;
            if(CheckBoxes && m.Msg==WM_LBUTTONDBLCLK)
            {
                var pt=new Point(m.LParam.ToInt32());
                var hit=HitTest(pt);
                if(hit.Item!=null && (hit.Location & ListViewHitTestLocations.StateImage)==0)
                    OnMouseDown(new MouseEventArgs(MouseButtons.Left,2,pt.X,pt.Y,0));
                return;
            }
            base.WndProc(ref m);
        }
    }

    public partial class Career
    {
        internal string TradeEnd424(Player p)=>ContractText41(p)+(p.NextTerm41>0?" +"+p.NextTerm41:"");
        internal void TradeRow424(Player p,PlayerRow row)
        {
            if(p.Team<0 || Nhl82.Is(p.Team) || Nhl82.Is(Club) || p.Retired || p.Relief ||
                p.InSystem || p.JuniorRights || p.AffiliateId>0)return;
            row.ClubValue424=PriceG41(p,Club).Club.ToString("0.0");
            row.End424=TradeEnd424(p);
        }
    }
}
