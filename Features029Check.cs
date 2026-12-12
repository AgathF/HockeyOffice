using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check029(){
            var game=Career.New(0);
            var p=game.Players.First(x=>x.Team==0);
            double eastern=p.EfficiencyAt(7);
            p.Relocate(7);
            Expect(eastern<.98 && eastern==p.Efficiency() && p.ClockGap==7,"seven eastbound zones, projected once");
            p.Relocate(6);
            Expect(p.ClockGap==7 && Career.OvernightVenue(0,7,new Fixture{Home=6,Day=3},0)==6,"Far East road series");
            for(int i=0;i<7;i++)p.Acclimate();
            p.Relocate(0);
            Expect(p.ClockGap== -7,"return after acclimatisation");
            p.Acclimate();
            Expect(p.ClockGap== -6,"rolling recovery");
            var visitor=game.Players.First(x=>x.Team==6);
            visitor.Relocate(0);visitor.Acclimate();visitor.Relocate(7);
            Expect(visitor.ClockGap==1,"short westbound trip and immediate return");
            var book=game.Accounts[0];var capacity=game.Capacity(0);
            var regular=game.Gate(0,6,40,1,false);
            book.Ticket*=3;
            Expect(game.Gate(0,6,40,1,false).Crowd<regular.Crowd && regular.Crowd<=capacity,"price elasticity and seat limit");
            book.Ticket/=3;
            long opening=game.Money(0);
            game.Invest(3);Expect(game.Money(0)==opening,"extension requires land");
            game.Invest(1);
            Expect(book.Plots==0 && book.Work==1,"land purchase pending");
            game.Day=book.Completion;game.CompleteWorks(0);game.Invest(3);
            Expect(game.Capacity(21)==capacity,"construction in progress");
            game.Day=book.Completion;game.CompleteWorks(0);game.Day=0;
            Expect(game.Capacity(21)==capacity+750 && book.UsedPlots==1,"shared venue and land use");
            long paid=game.Money(0);game.Invest(3);Expect(game.Money(0)==paid,"cannot spend the same plot twice");
            var m=new PeriodGame{Day=40,Home=0,Away=6,Stage=1,Period=3};
            var gate=game.Gate(0,6,40,1,false);
            using(var stats=new ScoringTable()){
                m.Squad.Add(new MatchPlayer{Id="test",Side=0,Played=true,Name="Игрок",Goals=1,Assists=2});
                m.Squad.Add(new MatchPlayer{Id="goalie",Side=1,Played=true,Goalie=true,Name="Вратарь",Saves=27,Against=3,IceSeconds=3600});
                stats.ShowSeason(new[]{m});
                var grid=Children(stats).OfType<DataGridView>().Single();
                Expect(grid.Rows.Count==1 && (double)grid.Rows[0].Cells[5].Value==3,"skater points");
                Children(stats).OfType<ComboBox>().Single(x=>x.Items.Count==4).SelectedIndex=3;
                Expect(grid.Rows.Count==1 && (double)grid.Rows[0].Cells[6].Value==90 && (double)grid.Rows[0].Cells[7].Value==3,"goalie percentage and GAA");
            }
            game.SettleGate(m);game.SettleGate(m);
            Expect(game.Money(0)==paid+gate.Net && book.Journal.Count(j=>j.Capacity>0)==1,"one match receipt including fractional millions");
            game.Day=40;
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(game,path);var copy=Saves.Read(path);copy.SettleGate(m);
                Expect(copy.Money(0)==game.Money(0) && copy.Capacity(21)==capacity+750 && copy.Players.First(x=>x.Id==p.Id).ClockGap== -6,"finance and flight round trip");
                game.Accounts=null;Saves.Write(game,path);var old=Saves.Read(path);
                Expect(old.Accounts[0].Opened==40 && old.Cash[0]==game.Cash[0] && old.Accounts[0].Journal.Count==0,"start books once for legacy save");
            }finally{if(File.Exists(path))File.Delete(path);}
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{
                using(var form=new Office(t=>Path.Combine(dir,t+".xml"))){
                    form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                    var tabs=Children(form).OfType<TabControl>().Single();
                    tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Экономика");
                    Application.DoEvents();
                    var page=tabs.SelectedTab;var map=Children(page).OfType<ClubMap>().Single();
                    map.SelectClub(7);
                    Expect(map.Selected==7 && map.Width>200 && Children(page).OfType<Label>().Any(l=>l.Text.Contains("Хабаровск")),"interactive arena map");
                    foreach(string name in new[]{"Продажи","Инвестиции","Финансы","Переезды","Стратегия","Прогноз","Болельщики и штаб","Карта арен"}){
                        Children(page).OfType<Button>().Single(b=>b.Text==name).PerformClick();Application.DoEvents();
                        if(name=="Продажи"){
                            Expect(Children(page).OfType<Label>().Any(l=>l.Text=="Билет"&&l.Height>=18),"price captions visible");
                            Expect(!Children(page).OfType<Button>().Any(l=>l.Text.Contains("расчётную цену")),"no recommended price");
                            var price=Children(page).OfType<NumericUpDown>().First();price.Value=1800;
                            Children(page).OfType<Button>().Single(b=>b.Text=="Применить цены и условия").PerformClick();
                            Expect(Children(page).OfType<Label>().Any(l=>l.Text.Contains("1800 ₽")),"ticket price applied");
                        }
                        if(name=="Прогноз")Expect(Children(page).OfType<ListView>().Count()==2,"forecast and salaries");
                        if(name=="Стратегия")Expect(Children(page).OfType<Button>().Any(x=>x.Text=="Подписать"),"commercial contract choices");
                        if(name=="Финансы"||name=="Переезды")Expect(Children(page).OfType<ListView>().Any(),"office ledger accessible");
                    }
                }
            }finally{
                foreach(var file in Directory.GetFiles(dir,"*.xml"))File.Delete(file);
                if(!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
            }
            Console.WriteLine("0.29: travel and returns, pricing, investment, ledger, saves and office pages passed.");
        }
    }
}
