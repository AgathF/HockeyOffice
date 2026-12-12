using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check037(){
            var c=Career.New(0);
            var stylePlayer=new Player{Position="Нападающий",Attributes=new[]{80,70,97,96,60,55},Teamwork=85,Contact=18};
            Expect(Hockey.Fit(stylePlayer,0)>Hockey.Fit(stylePlayer,2)+10,"style responds to skills");
            int low=Hockey.Fit(stylePlayer,2);stylePlayer.Contact=90;
            Expect(Hockey.Fit(stylePlayer,2)>low+5,"forecheck contact");
            for(int i=0;i<4;i++){
                c.Style=i;c.RequestReinforcement();var message=c.Inbox.Last();var p=c.Players.Single(x=>x.Id==message.PlayerId);
                Expect(message.Body.Contains(p.Name)&&message.Body.Contains("Нужен "+p.Position.ToLowerInvariant())&&(i!=3||p.Position=="Защитник")&&(i!=1||p.Position=="Нападающий"),"request matches candidate");
            }
            var advisor=Career.Candidates.Last(x=>x.Role==5&&x.Native<0);c.SignStaff(advisor);
            var fa=c.Players.First(x=>x.Team<0);
            Expect(c.BudgetOpinion(fa,2,1,0).Contains("Клубу 0 ₽"),"free agent has no compensation");
            var target=c.Players.Single(x=>x.Id=="lis");
            string terms=c.BudgetOpinion(target,2,1,0);target.Ceiling=99;
            Expect(terms.Contains(advisor.Name)&&terms==c.BudgetOpinion(target,2,1,0)&&c.Talks.Count==0,"advice does not spend a round or use potential");
            var market=Career.New(12);
            var star=market.Players.Single(x=>x.Id=="sim100034");
            var offer=market.Players.Single(x=>x.Id=="sim100403");
            int direct=int.Parse(market.AskingTerms(star,2,1).Split(new[]{"Клуб запрашивает "},StringSplitOptions.None)[1].Split(' ')[0]);
            string answer=market.ProposeSwap(star,offer,0);
            Expect(int.Parse(answer.Split(new[]{"доплату "},StringSplitOptions.None)[1].Split(' ')[0])<direct,"trade credit against direct quote");
            c=Career.New(0);c.Day=9;c.Advance();
            var trade=c.Inbox.First(x=>x.Subject=="Предложение обмена");
            var get=c.Players.Single(x=>x.Id==trade.OfferedId);var give=c.Players.Single(x=>x.Id==trade.PlayerId);
            int seller=get.Team,budget=c.Cash.Sum();
            c.CounterTrade(trade,get,give,-c.Cash[seller]-1);
            Expect(string.IsNullOrEmpty(trade.Resolution)&&give.Team==0&&get.Team==seller,"no movement after refusal");
            c.CounterTrade(trade,get,give,1);
            Expect(give.Team==seller&&get.Team==0&&c.Cash.Sum()==budget&&trade.Resolution.Contains("Контрпредложение"),"revised offer executed");
            int settled=c.Cash[0];c.Respond(trade,"Принять обмен");c.CounterTrade(trade,get,give,1);
            Expect(c.Cash[0]==settled,"counter cannot settle twice");
            var m=new PeriodGame{Flexibility=new[]{85,85}};
            var starter=new MatchPlayer{Goalie=true,Id="start",Against=4,Saves=6};var backup=new MatchPlayer{Goalie=true};
            Expect(m.ReplaceStarter(starter,backup,1420,3),"early hook");starter.Saves=41;
            Expect(!m.ReplaceStarter(starter,backup,1420,3),"high volume protects starter");
            CheckLateGame();
            CheckOffice037();
            Console.WriteLine("0.37: fit, coach requests, quotes, counters, roster, links, advisor and notices passed.");
        }
        static void CheckLateGame(){
            var c=Career.New(0);
            bool empty=false,regroup=false,save=false;int shots=0;
            for(int seed=1;seed<=96;seed++){
                var full=c.CreateMatch(0,new[]{0,1},new Player[2],true,seed);
                while(full.NextPeriod()){}
                if(full.Regrouped.Any(t=>t>0))regroup=true;
                if(full.ExtraSeconds.Sum()==0)continue;
                if(full.EmptyNetGoals.Sum()>0)empty=true;
                shots+=full.ShotDetails().Count();
                Expect(full.ShotLog.Where(s=>s.Empty).All(s=>s.Keeper==null && s.Goal && s.Second>3300 && s.Second<=3600),"no goalie charged on empty goal");
                Expect(!full.EmptyNet.Any(x=>x)&&full.Squad.Sum(s=>s.Against)+full.EmptyNetGoals.Sum()==full.Squad.Sum(s=>s.Goals),"empty goal attribution and overtime reset");
                if(save)continue;
                var live=c.CreateMatch(0,new[]{0,1},new Player[2],true,seed);
                while(live.Period<3&&!live.EmptyNet.Any(x=>x))live.Step(live.Elapsed<3300?300:5);
                if(!live.EmptyNet.Any(x=>x))continue;
                int side=live.EmptyNet[0]?0:1;
                var ids=side==0?live.HomeIceIds:live.AwayIceIds;
                Expect(live.Score[side]<live.Score[1-side] && ids.Distinct().Count()==6&&ids.All(id=>live.Squad.Any(p=>p.Id==id&&!p.Goalie&&!p.Dismissed)),"actual sixth skater");
                Expect(live.DeploymentCaption(live.FrameCount-1).Contains("пустые ворота"),"replay shows empty net");
                var serializer=new System.Xml.Serialization.XmlSerializer(typeof(PeriodGame));
                using(var stream=new MemoryStream()){
                    serializer.Serialize(stream,live);stream.Position=0;live=(PeriodGame)serializer.Deserialize(stream);
                }
                while(live.NextPeriod()){}
                Expect(live.PositionFrames.SequenceEqual(full.PositionFrames)&&live.Events.SequenceEqual(full.Events),"same result after reload on six skaters");save=true;
            }
            Expect(empty&&save&&regroup&&shots>0,"empty goals and regrouping observed");
        }
        static void CheckOffice037(){
            string root=Path.Combine(Path.GetTempPath(),"office37-"+Guid.NewGuid());Directory.CreateDirectory(root);
            Func<int,string> slot=i=>Path.Combine(root,i+".xml");
            try{
                var c=Career.New(0);c.Day=9;c.Advance();c.SignStaff(Career.Candidates.Last(x=>x.Role==5&&x.Native<0));
                var hurt=c.Players.Single(p=>p.Id=="plotnikov");
                hurt.ReturnDay=c.Day+9;c.Injuries.Add(new Injury{PlayerId=hurt.Id,ReturnDay=hurt.ReturnDay,Day=c.Day,Description="Ушиб плеча"});
                Saves.Write(c,slot(0));
                using(var form=new Office(slot)){
                    form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                    var tabs=Children(form).OfType<TabControl>().Single();
                    Action<int> tab=i=>{tabs.SelectedIndex=i;Application.DoEvents();};
                    Action<string> click=title=>{Children(tabs.SelectedTab).OfType<Button>().Single(b=>b.Text==title).PerformClick();Application.DoEvents();};
                    tab(0);var roster=Children(tabs.SelectedTab).OfType<ListView>().Single();
                    var row=roster.Items.Cast<ListViewItem>().First(x=>((Player)x.Tag).Id==hurt.Id);
                    Expect(row.SubItems[2].Text.Contains("9 дн.")&&row.SubItems[3].Text=="Ушиб плеча","injury and recovery");
                    Preview032(tabs.SelectedTab,"roster037");
                    click("Динамика сезона");
                    var progress=form.Desks.Single();
                    var grid=Children(progress).OfType<DataGridView>().Single();
                    Expect(grid.Rows.Count>15 && grid.Columns.Count==9,"season rows");
                    grid.Sort(grid.Columns[6],System.ComponentModel.ListSortDirection.Descending);
                    grid.CurrentCell=grid.Rows[1].Cells[0];Application.DoEvents();
                    Expect(Children(progress).OfType<TextBox>().Single().Text.StartsWith(grid.Rows[1].Cells[0].Value.ToString()),"detail follows sorted player");
                    Preview032(progress,"progress038");progress.Close();
                    tab(4);click("Обсудить кандидата");
                    var consult=form.Desks.Single();
                    Expect(Children(consult).OfType<LinkLabel>().Single().Links.Cast<LinkLabel.Link>().Any(l=>l.LinkData is Player),"candidate link");
                    Preview032(consult,"consult037");consult.Close();
                    tab(7);var lines=Children(tabs.SelectedTab).OfType<ListView>().Single();
                    Expect(lines.Items[0].SubItems[1].Font.Underline,"clickable line");Preview032(tabs.SelectedTab,"lines037");
                    tab(1);Preview032(tabs.SelectedTab,"market037");click("Совет финансиста");
                    var advice=form.Desks.Single();Preview032(advice,"advisor037");advice.Close();
                    tab(2);var inbox=Children(tabs.SelectedTab).OfType<ListView>().Single();
                    inbox.Items.Cast<ListViewItem>().First(x=>((ClubMessage)x.Tag).Subject=="Предложение обмена").Selected=true;
                    Application.DoEvents();click("Контрпредложение");var d=form.Desks.Single();
                    Expect(Children(d).OfType<ComboBox>().Count()==3,"edit two players and payer");Preview032(d,"counter037");d.Close();
                    var state=(Career)typeof(Office).GetField("game",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(form);
                    state.Unlock(59);state.Unlock(59);Application.DoEvents();
                    var notice=form.OwnedForms.Single(f=>f.Visible&&f.FormBorderStyle==FormBorderStyle.None);
                    Expect(form.Enabled,"toast does not block");Preview032(notice,"award037");notice.Close();Application.DoEvents();
                    Expect(!form.OwnedForms.Any(f=>f.Visible&&f.FormBorderStyle==FormBorderStyle.None),"no duplicate toast");
                }
            }finally{Directory.Delete(root,true);}
        }
    }
}
