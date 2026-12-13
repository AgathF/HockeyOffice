// ./compile release gui-vhl.exe GuiVhl tests/VhlGui41.cs
// XD=127 ./withx mono gui-vhl.exe
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HockeyOffice;
namespace HockeyOffice
{
    internal partial class Office
    {
        internal void CheckVhlGui()
        {
            OpenFarm();
            Application.DoEvents();
            var desk=Desks.Single(d=>d.Text=="ВХЛ и резерв");
            var list=desk.Controls.OfType<ListView>().Single();
            var buttons=desk.Controls.OfType<FlowLayoutPanel>().SelectMany(g=>g.Controls.OfType<Button>()).ToList();
            bool edited=false;
            foreach(var name in new string[]{"Составы ВХЛ","Календарь ВХЛ","Переходы","Резерв","Таблица ВХЛ","Статистика ВХЛ","Составы ВХЛ"})
            {
                var b=buttons.Single(x=>x.Text==name);
                b.PerformClick();
                Application.DoEvents();
                Console.WriteLine("{0}: {1} {2} {3}",name,list.Columns.Count,list.Items.Count,list.Size);
                if(name=="Составы ВХЛ")
                {
                    if(list.Items.Cast<ListViewItem>().Count(r=>((Player)r.Tag).Id.StartsWith("vhl"))!=875)
                        throw new Exception("incomplete VHL roster");
                    if(edited && list.Columns[0].Width!=277)throw new Exception("lost VHL widths");
                    list.Columns[0].Width=277;
                    Application.DoEvents();
                    edited=true;
                }
                if(name=="Календарь ВХЛ"&&list.Items.Count!=870)throw new Exception("incomplete VHL calendar");
            }
            foreach(ListViewItem item in list.Items)
                if(((Player)item.Tag).Team<0)
                {
                    list.SelectedItems.Clear();item.Selected=true;Application.DoEvents();
                    var p=(Player)item.Tag;
                    Console.WriteLine(p.Name+" "+p.Team+" "+p.AffiliateId);
                    buttons.Single(b=>b.Text=="Карточка игрока").PerformClick();Application.DoEvents();
                    if(Desks.Count()<2) throw new Exception("no profile");
                    break;
                }
        }
    }
}
class GuiVhl
{
    [STAThread] public static void Main()
    {
        var tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"vhldesk-"+Guid.NewGuid().ToString("N")));
        try
        {
        using (var office=new Office(i=>Path.Combine(tmp.FullName,"gui-"+i+".xml")))
        {
            office.Show(); Application.DoEvents();
            office.CheckVhlGui();
            office.Close();
            Console.WriteLine("OK");
        }
        }
        finally { tmp.Delete(true); }
    }
}
