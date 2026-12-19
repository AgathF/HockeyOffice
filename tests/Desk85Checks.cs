using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Desk85Checks
    {
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles();
            var c=Career.NewOffice31(14,8585,true);
            var view=Projection.International85(c,c.Club);
            var p=view.Players.First(x=>x.CanOffer && x.Fee>0);
            using(var f=new InternationalWindow85(c.Club,view,(k,id)=>Order.Local(c,k,id),
                o=>{throw new InvalidOperationException("view must not mutate");},()=>view,p.Id))
            {
                f.ShowInTaskbar=false;f.Opacity=0;
                f.Show();
                Application.DoEvents();
                T Field<T>(string name)=>(T)typeof(InternationalWindow85).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);
                var table=Field<SortableTable[]>("tables")[0];
                var quote=Field<Button>("quote");
                var offer=Field<Button>("offer");
                if(table.Items.Count!=view.Players.Length || table.SelectedItems.Count!=1 ||
                    ((MarketRow85)table.SelectedItems[0].Tag).Id!=p.Id || !quote.Enabled || !offer.Enabled)
                    throw new InvalidDataException("Market focus or controls");
                quote.PerformClick();
                if(!Field<Label>("notice").Text.Contains(p.Name) || Field<NumericUpDown>("wage").Value!=p.Wage)
                    throw new InvalidDataException("Missing terms");
                var find=Field<TextBox>("search");
                find.Text=p.Name;
                if(table.Items.Count==0 || table.Items.Count>=view.Players.Length)throw new InvalidDataException("Search filter");
                Field<TabControl>("tabs").SelectedIndex=1;
                if(!Field<Button>("cancel").Visible || offer.Visible)throw new InvalidDataException("Inbox controls");
                Console.WriteLine("PASS desk, {0} entries, focus, agent quote, search, inbox.",view.Players.Length);
                f.Close();
            }
        }
    }
}
