using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void ReleaseScenarios()
        {
            var c=Career.New(0);
            var p=c.Players.Single(x=>x.Id=="free1");
            int initial=c.Payroll(0);
            c.Offer(p,42,2,1,0);c.Offer(p,43,2,1,0);
            Expect(c.AgentOffers.Count==1 && p.Team<0 && c.Payroll(0)==initial,"replace uncommitted offer");
            c.Advance();
            Expect(c.AgentOffers.Count==2 && c.AgentOffers.All(o=>o.Due==2),"two competing clubs share deadline");
            string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(c,file);c=Saves.Read(file);p=c.Players.Single(x=>x.Id=="free1");
                c.Advance();c.Advance();
                Expect(p.Team==0 && c.Payroll(0)==initial+43 && c.News.Count(n=>n.Text.Contains("Подписан "+p.Name))==1,"one winner after reload and repeat advance");
            }finally{if(File.Exists(file))File.Delete(file);}
            var fail=Career.New(0);p=fail.Players.Single(x=>x.Id=="free1");
            fail.Offer(p,45,3,2,0);fail.Advance();fail.OtherPayroll[0]+=950-fail.Payroll(0);
            fail.Advance();Expect(p.Team==1 && fail.Payroll(0)==950,"cap rechecked at award, second eligible bidder wins");
            var lost=Career.New(0);p=lost.Players.Single(x=>x.Id=="free1");
            lost.Offer(p,18,2,1,0);lost.Advance();lost.Advance();
            Expect(p.Team==1,"player prefers rival terms");
            var withdrawn=Career.New(1);p=withdrawn.Players.Single(x=>x.Id=="free3");
            withdrawn.Offer(p,50,2,1,0);withdrawn.Withdraw(p);withdrawn.Withdraw(p);
            Expect(!withdrawn.AgentOffers.Any(),"withdraw once or twice");
            var styles=Career.New(0);var skater=styles.Players.Single(x=>x.Id=="aim");
            double initialFast=skater.Familiarity[1],initialControl=skater.Familiarity[0];
            for(int day=0;day<14;day++)styles.Advance();
            Expect(skater.Familiarity[0]>initialControl && skater.Familiarity[1]<initialFast,"unused style decays");
            double remembered=skater.Familiarity[1];styles.AskStyle(1);
            Expect(styles.Style==1 && skater.Familiarity[1]==remembered,"switch restores retained learning");
            styles.SaveFriendlyLineup(new[]{skater.Id});styles.Advance();
            Expect(Math.Abs(skater.Familiarity[1]-remembered-1.8)<.00001,"participation accelerates learning");
            for(int i=0;i<130;i++)styles.Advance();
            Expect(Math.Abs(skater.Familiarity[1]-Career.StyleLimit(skater,1))<.001,"individual cap");
            var a=c.Profile(0,0,null);var b=c.Profile(1,1,null);
            var baseOdds=Career.Forecast(a,b,false);
            b.Goalie+=10;var strongGoalie=Career.Forecast(a,b,false);
            Expect(strongGoalie.HomeGoals<baseOdds.HomeGoals && strongGoalie.AwayGoals==baseOdds.AwayGoals,"opponent goalie acts on shooting side only");
            b.Goalie-=10;b.Defence+=8;Expect(Career.Forecast(a,b,false).HomeGoals<baseOdds.HomeGoals,"opponent defence");
            b.Defence-=8;a.Attack+=8;Expect(Career.Forecast(a,b,false).HomeGoals>baseOdds.HomeGoals,"own attack");
            var ca=Career.New(0);
            var open=Career.Forecast(ca.Profile(0,2,null),ca.Profile(1,2,null),false);
            var closed=Career.Forecast(ca.Profile(0,3,null),ca.Profile(1,3,null),false);
            Expect(open.HomeGoals+open.AwayGoals>closed.HomeGoals+closed.AwayGoals,"open and closed games have distinct totals");
            for(int home=0;home<2;home++){
                var starters=new[]{ca.Players.Single(x=>x.Id=="pleshkov"),ca.Players.Single(x=>x.Id==(home==0?"sam":"skotnikov"))};
                var odds=Career.Forecast(ca.Profile(home,ca.SystemFor(home),starters[home]),ca.Profile(1-home,ca.SystemFor(1-home),starters[1-home]),true);
                Console.WriteLine("Reference {0}: {1:F3} {2:F3} {3:F3}, goals {4:F2}/{5:F2}",home,odds.HomeWin,odds.Draw,odds.AwayWin,odds.HomeGoals,odds.AwayGoals);
            }
        }
        static void MatchDeskSmoke()
        {
            string prefix=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            using(var form=new Office(i=>prefix+i+".xml")){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();
                tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Матч-центр");
                Application.DoEvents();
                var labels=tabs.SelectedTab.Controls.OfType<Label>();
                var odds=labels.Single(l=>l.Text.Contains("Ожидаемые шайбы"));
                string old=odds.Text;
                tabs.SelectedTab.Controls.OfType<CheckBox>().Single().Checked=false;
                Expect(old!=odds.Text,"preview recalculates from normal control");
                bool checkedArchive=false;
                Exception archiveError=null;
                var timer=new System.Windows.Forms.Timer{Interval=220};
                timer.Tick+=(s,e)=>{
                    timer.Stop();
                    var dialog=form.OwnedForms.Single();
                    try{
                        var list=Children(dialog).OfType<ListView>().Single();
                        var details=Children(dialog).OfType<TextBox>().Single();
                        Expect(list.Items.Count==2 && details.Text.Contains("Рынок без маржи"),"market comparison renders");
                        Children(dialog).OfType<ComboBox>().Single().SelectedIndex=1;
                        Expect(list.Items.Count==66,"complete pilot season sample");
                        checkedArchive=true;
                    }catch(Exception ex){archiveError=ex;}finally{dialog.Close();}
                };timer.Start();
                tabs.SelectedTab.Controls.OfType<Button>().Single(x=>x.Text=="Архив сезона").PerformClick();
                timer.Dispose();if(archiveError!=null)throw archiveError;
                Expect(checkedArchive,"archive opened and closed");
            }
        }
    }
}
