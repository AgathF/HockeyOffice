using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static class Check
    {
        static void Expect(bool ok,string name) { if(!ok)throw new Exception(name); }
        [STAThread] static void Main()
        {
            var g=Career.New(0);
            var player=g.Players.First(p=>p.Id=="free1");
            Expect(g.Potential(player)=="Неизвестен","initial scouting");
            g.Scout(player);
            for(int i=0;i<3;i++) g.Advance();
            Expect(g.Potential(player).Contains("скаута") && g.Journal.Last().Contains("Запрос"),"scouting and coach inbox");
            int oldFit=Hockey.Fit(player,g.Style);
            g.AskStyle(1);
            Expect(g.Style==1 && Hockey.Fit(player,1)!=oldFit,"style affects fit");
            int payroll=g.Payroll(0);
            g.Offer(player,300,2,1,0);
            Expect(g.Talks.Count==0,"cap check before round");
            for(int i=0;i<3;i++) g.Offer(player,1,1,0,0);
            Expect(g.Talks[0].BlockedUntil==8,"cooldown set");
            g.Offer(player,25,2,2,0); Expect(player.Team==-1,"cooldown respected");
            for(int i=0;i<5;i++) g.Advance();
            g.Offer(player,25,2,2,0);
            Expect(player.Team==0 && g.Payroll(0)==payroll+25,"free agent signed once");
            g.Offer(player,25,2,2,0); Expect(g.Payroll(0)==payroll+25,"duplicate");
            var other=g.Players.First(p=>p.Id=="lis"); int before=g.Cash[0],seller=g.Payroll(1);
            g.Offer(other,45,2,1,0); Expect(other.Team==1,"club compensation");
            g.Offer(other,45,2,1,30);
            Expect(other.Team==0 && g.Cash[0]==before-30 && g.Payroll(1)==seller-40,"transfer");
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try {
                Saves.Write(g,path); Saves.Write(g,path);
                var restored=Saves.Read(path);
                Expect(restored.Day==8 && restored.Payroll(0)==g.Payroll(0) && restored.Potential(restored.Players.First(p=>p.Id=="free1")).Contains("скаута"),"save and load");
            } finally { if(File.Exists(path))File.Delete(path); }
            var away=Career.New(1); away.AskStyle(3); Expect(away.Style==3,"other coach adaptability");
            var home=Career.New(0); home.AskStyle(3); Expect(home.Style==0,"coach refusal");
            using(var form=new Office())
            {
                form.Opacity=0; form.ShowInTaskbar=false; form.Show(); Application.DoEvents();
                var tabs=form.Controls.OfType<TabControl>().Single();
                var list=tabs.TabPages[0].Controls.OfType<ListView>().Single();
                Expect(list.Items.Count==10 && list.SelectedItems.Count==1,"desktop roster selection");
                Expect(tabs.TabPages[0].Controls.OfType<Label>().Any(l=>l.Text.Contains("Потенциал:")),"desktop player card");
                form.Controls.OfType<Panel>().First().Controls.OfType<ComboBox>().Single().SelectedIndex=1;
                Expect(list.Items[0].SubItems[1].Text=="Северсталь","desktop switch club");
                form.Close();
            }
            Console.WriteLine("Passed: negotiation, scouting, tactics, budget, save/load and desktop smoke checks.");
        }
    }
}
