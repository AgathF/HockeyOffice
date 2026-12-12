using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check034(){
            var c=Career.New(0);
            var records=LeagueData.ReadRows("ForeignPlayers.csv");
            foreach(var r in records){
                if(r[4]!=""){
                    var alias=new Player{Id=r[0]};
                    Expect(!c.Players.Any(x=>x.Id==r[0]) && c.Players.Any(x=>x.Id==ForeignQuota.Key(alias) && c.IsForeign(alias)==c.IsForeign(x)),"legacy alias "+r[1]);
                    continue;
                }
                var p=c.Players.Single(x=>x.Id==r[0]);
                Expect(p.Name==r[1] && c.IsForeign(p)==(r[3]=="1"),"status "+r[1]+" / "+p.Name);
            }
            Expect(c.ClubForeign().Count()==4 && Career.New(1).ClubForeign().Count()==3,"opening status");
            Expect(!c.IsForeign(c.Players.Single(x=>x.Id=="sapego")),"Belarus exemption");
            Expect(!ForeignQuota.Counts(c.Players.Single(x=>x.Id=="sim100065"),2027),"next-season status");
            foreach(int team in Hockey.Teams){
                var selection=c.SelectSquad(team,c.SystemFor(team),null);
                Expect(ForeignQuota.Applies(team)==(team!=8 && team!=9 && team!=21),"club exemption");
                Expect(!ForeignQuota.Applies(team)||selection.All.Count(c.IsForeign)<=5 && selection.Keepers.Count(c.IsForeign)<=1,"opening quota");
                Expect(selection.All.Select(ForeignQuota.Key).Distinct().Count()==selection.All.Count(),"unique squad");
            }
            var keeper=c.Players.Single(p=>p.Id=="sim100042");
            var other=c.Players.Single(p=>p.Id=="sim100260");
            keeper.Team=0;
            Expect(!c.CanRegister(0,other) && c.CanRegister(0,other,keeper) && c.CanRegister(9,other),"keeper sign and swap");
            Expect(c.Offer(other,50,2,1,25)==ForeignQuota.KeeperWarning,"keeper offer");
            other.Team=0;
            foreach(var p in c.Players.Where(p=>p.Team==0 && !c.IsForeign(p)))p.ReturnDay=c.Day+1;
            foreach(var p in c.Players.Where(p=>p.Team==4 && c.IsForeign(p)))p.Team=0;
            c.NextStartingGoalie=keeper.Id;
            var squad=c.ClubSelection();
            Expect(squad.All.Count()==5 && squad.Keepers.Single()==keeper,"forced goalie and four skaters");
            var m=c.CreateMatch(1,0,new[]{c.SystemFor(1),c.Style},new Player[]{null,keeper},true,7);
            Expect(m.Squad.Where(p=>p.Side==1).Select(p=>p.Id).OrderBy(x=>x).SequenceEqual(squad.All.Select(p=>p.Id).OrderBy(x=>x)),"live roster");
            var local=c.Players.First(p=>p.Team==0 && p.Position=="Вратарь" && !c.IsForeign(p));
            local.ReturnDay=c.Day;c.NextStartingGoalie=local.Id;
            squad=c.ClubSelection();
            Expect(squad.Keepers.First()==local && squad.Keepers.Count(c.IsForeign)==1 && squad.Skaters.Count()==4,"backup counted");
            foreach(var p in c.Players.Where(x=>x.Team==0 && !c.IsForeign(x)))p.ReturnDay=c.Day;
            squad=c.ClubSelection();
            Expect(squad.All.Count()==20 && squad.All.Count(c.IsForeign)<=5 && squad.Keepers[0]==local,"full bench after recovery");
            foreach(var p in c.Players.Where(x=>x.Team==0))p.Team=8;
            foreach(var p in c.Players.Where(x=>x.Team==8 && x.Position=="Вратарь" && !c.IsForeign(x)))p.ReturnDay=c.Day+1;
            var exempt=c.SelectSquad(8,c.SystemFor(8),keeper);
            Expect(exempt.Keepers.Count(c.IsForeign)==2 && exempt.All.Count(c.IsForeign)>5,"no quota outside Russia");
            string dir=Path.Combine(Path.GetTempPath(),"quota-"+Guid.NewGuid());
            Directory.CreateDirectory(dir);
            try{
                Func<int,string> slot=t=>Path.Combine(dir,"club-"+t+".xml");
                Saves.Write(Career.New(0),slot(0));
                using(var office=new Office(slot)){
                    office.Opacity=0;office.ShowInTaskbar=false;office.Show();Application.DoEvents();
                    var pages=Children(office).OfType<TabControl>().Single();
                    pages.SelectedTab=pages.TabPages.Cast<TabPage>().Single(p=>p.Text=="Мой состав");
                    Application.DoEvents();Preview032(pages.SelectedTab,"roster036");
                    var roster=Children(pages.SelectedTab).OfType<ListView>().Single();
                    Expect(roster.Items.Cast<ListViewItem>().Count(r=>r.SubItems[1].Text=="Легионер")==4,"highlighted roster status");
                    Expect(Children(pages.TabPages.Cast<TabPage>().Single(p=>p.Text=="Тренерский штаб")).OfType<Button>().Any(b=>b.Text=="Легионеры"),"staff link restored");
                    roster.Items.Cast<ListViewItem>().First(r=>((Player)r.Tag).Id=="plotnikov").Selected=true;
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Характеристики").PerformClick();Application.DoEvents();
                    var attributes=office.Desks.Single();
                    Expect(Children(attributes).OfType<TextBox>().Any(b=>b.Text.Contains("капитана")),"captain context");
                    Preview032(attributes,"traits036");attributes.Close();
                    pages.SelectedTab=pages.TabPages.Cast<TabPage>().Single(p=>p.Text=="Тренерский штаб");
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Легионеры").PerformClick();Application.DoEvents();
                    var f=office.Desks.Single();var grid=Children(f).OfType<ListView>().Single();
                    Expect(grid.Items.Count==4 && grid.Items.Cast<ListViewItem>().All(r=>r.Tag is Player),"foreign list");
                    Preview032(f,"foreign");grid.Items[0].Selected=true;
                    Children(f).OfType<Button>().Single().PerformClick();Application.DoEvents();
                    var profile=office.Desks.Single(x=>x!=f);
                    Expect(Children(profile).OfType<TextBox>().Any(b=>b.Text.Contains("Легионер · ")),"foreign card");
                    f.Close();Expect(profile.Visible && office.Enabled,"independent foreign profile");profile.Close();
                }
            }finally{Directory.Delete(dir,true);}
            Console.WriteLine("0.34: "+records.Length+" statuses, "+ForeignQuota.Unique(c.Players.Where(c.IsForeign)).Count()+" unique imports, 22 clubs, quotas, profile and roster passed.");
        }
    }
}
