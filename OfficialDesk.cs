using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        static string MatchForecast(PeriodGame m)
        {
            var odds=CloseGames.Forecast(m.Rates[0],m.Rates[1],m.TiedPace);
            return string.Format("Прогноз за 60 минут    П1 {0:P0}    Х {1:P0}    П2 {2:P0}    ·    Ожидаемые шайбы {3:F2} — {4:F2}",
                odds.HomeWin,odds.Draw,odds.AwayWin,odds.HomeGoals,odds.AwayGoals);
        }
        static string MatchFigures(PeriodGame m)
        {
            var sides=Enumerable.Range(0,2).Select(side=>{
                var squad=m.Squad.Where(p=>p.Side==side).ToArray();
                return Hockey.Clubs[m.TeamAt(side)]+"   ·   броски "+squad.Sum(p=>p.Shots)+"   ·   удаления "+m.Penalties[side]+
                    "   ·   голы в большинстве "+m.PowerGoals[side]+"   ·   "+
                    string.Join(", ",squad.Where(p=>p.Goalie&&p.Played).Select(p=>p.Name+" · "+PositionStats.KeeperLine(new[]{p})));
            });
            return string.Join("\r\n",sides);
        }
        string MatchLineup(PeriodGame m)
        {
            var blocks=Enumerable.Range(0,2).Select(side=>{
                var rows=m.Squad.Where(p=>p.Side==side).Select(sk=>{
                    var p=game.Players.Find(x=>x.Id==sk.Id);
                    string unit=sk.Goalie?(sk.Played?"Стартовый вратарь":"Запасной вратарь"):sk.Defender?"Пара "+(1+sk.Order/2):"Тройка "+(1+sk.Order/3);
                    return unit+"   ·   №"+sk.Jersey+" "+sk.Name+(game.IsForeign(p)?" · легионер":"")+string.Format("   ·   усталость {0:F0}/100   ·   {1}",p.Fatigue,Career.FormNames[p.FormTier()]);
                });
                var foreigners=m.Squad.Where(sk=>sk.Side==side && game.IsForeign(game.Players.Find(p=>p.Id==sk.Id))).ToArray();
                string limit=ForeignQuota.Applies(m.TeamAt(side))?"Легионеры "+foreigners.Length+" из "+ForeignQuota.Limit+
                    "  ·  Вратари "+foreigners.Count(sk=>sk.Goalie)+" из 1":"Российский лимит не действует";
                return Hockey.Clubs[m.TeamAt(side)]+"   ·   "+Hockey.Styles[m.Systems[side]]+"\r\n"+limit+"\r\n"+string.Join("\r\n",rows);
            });
            return string.Join("\r\n\r\n",blocks);
        }
        Size MatchWindowSize(){
            var area=Screen.FromControl(this).WorkingArea;
            return new Size(Math.Max(720,Math.Min(1400,area.Width-64)),Math.Max(480,Math.Min(1120,area.Height-78)));
        }
        async System.Threading.Tasks.Task<PeriodGame> ViewOfficial(IWin32Window owner,Func<string,PeriodGame> lineup)
        {
            var match=lineup(game.NextStartingGoalie);
            using(var f=new Form{Text=Career.StageName(match.Stage)+" · "+game.DateOf(game.Day)+" · При закрытии матч будет доигран автоматически",
                ClientSize=MatchWindowSize(),MinimumSize=new Size(675,460),Font=Font,StartPosition=FormStartPosition.CenterParent})
            using(var timer=new Timer{Interval=200}){
                var heading=new Label{Dock=DockStyle.Top,AutoEllipsis=true,Height=63,Padding=new Padding(8,4,0,0)};
                var stats=new Label{Dock=DockStyle.Top,AutoEllipsis=true,Height=61,Padding=new Padding(8,2,0,0)};
                var panel=new SplitContainer{Dock=DockStyle.Fill,Size=new Size(1080,360),SplitterDistance=380};
                var body=new MatchReportBox();
                var ice=new MatchIceView(game){Dock=DockStyle.Fill};
                panel.Panel1.Controls.Add(body);panel.Panel2.Controls.Add(ice);
                var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,AutoScroll=true};
                var keepers=game.Players.Where(p=>p.Team==game.Club&&p.Position=="Вратарь"&&p.ReturnDay<=game.Day).ToArray();
                var choose=Choice(new[]{"Вратарь · выбор тренера"}.Concat(keepers.Select(p=>p.Name+(game.IsForeign(p)?" · Л":""))).ToArray());choose.Width=176;
                choose.SelectedIndex=Array.FindIndex(keepers,p=>p.Id==game.NextStartingGoalie)+1;
                var period=new Button{Text="Смотреть период",AutoSize=true};
                var quick=new Button{Text="Быстрый результат",AutoSize=true};
                var shotView=Choice(new[]{"События","Голы и моменты","Броски по зонам","Действия игроков"});shotView.Width=193;shotView.DropDownWidth=230;
                var speed=Choice(MatchSpeeds);speed.Width=78;speed.SelectedIndex=2;speed.SelectedIndexChanged+=(s,e)=>timer.Interval=MatchIntervals[speed.SelectedIndex];
                actions.Controls.AddRange(new Control[]{choose,period,quick,shotView,speed});
                f.Controls.Add(panel);f.Controls.Add(stats);f.Controls.Add(heading);f.Controls.Add(actions);
                string forecast=MatchForecast(match);
                Action render=()=>{
                    bool finished=match.Period>=3;
                    heading.Text=Hockey.Clubs[match.Home]+"   "+match.Score[0]+" : "+match.Score[1]+"   "+Hockey.Clubs[match.Visitors]+
                        "     ·     "+(finished?match.Outcome():MatchPlayer.Clock(match.ClockSeconds))+"\r\n"+forecast;
                    stats.Text=MatchFigures(match);ice.ShowShift(match);
                    body.Display(shotView.SelectedIndex==3?string.Join("\r\n",match.ActionSummary()):shotView.SelectedIndex==1?string.Join("\r\n",match.Moments()):shotView.SelectedIndex==2?string.Join("\r\n",match.ShotDetails()):match.ClockSeconds==0?MatchLineup(match):string.Join("\r\n",match.Events),!finished && match.ClockSeconds>0);
                    choose.Enabled=match.ClockSeconds==0&&!timer.Enabled;
                    period.Enabled=!finished;period.Text=timer.Enabled?"Пауза":match.PlayingOvertime?"Смотреть овертайм":"Смотреть период";quick.Text=finished?"В клуб":"Быстрый результат";
                };
                actions.Controls.Add(RinkButton(f,()=>{timer.Stop();render();return match;}));
                shotView.SelectedIndexChanged+=(s,e)=>render();
                choose.SelectedIndexChanged+=(s,e)=>{
                    match=lineup(choose.SelectedIndex==0?null:keepers[choose.SelectedIndex-1].Id);forecast=MatchForecast(match);render();
                };
                var broadcast=new Broadcast(f,game,()=>match,timer,speed,actions,render);
                timer.Tick+=(s,e)=>{int before=match.Period;broadcast.Before(match);match.Step(5,true);if(match.Period!=before)timer.Stop();broadcast.After(match);render();};
                period.Click+=(s,e)=>{if(timer.Enabled)timer.Stop();else timer.Start();render();};
                quick.Click+=(s,e)=>{
                    timer.Stop();if(match.Period>=3){f.Close();return;}
                    while(match.NextPeriod()){}shotView.SelectedIndex=1;render();
                };
                f.FormClosing+=(s,e)=>{
                    timer.Stop();while(match.Period<3&&match.NextPeriod()){}
                };
                render();MatchPageSettings(f,actions,ice,panel,"official",timer,render);await RunBusyDesk(f);
            }
            return match;
        }
    }
}
