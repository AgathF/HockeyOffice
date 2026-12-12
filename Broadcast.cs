using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career {public bool HideFacts;}
    internal sealed class Broadcast
    {
        readonly Timer ticker=new Timer{Interval=20000},slide=new Timer{Interval=16};
        readonly Panel card=new Panel{BackColor=Color.FromArgb(8,63,90),Visible=false,Height=88};
        readonly Label caption=new Label{Dock=DockStyle.Fill,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12)};
        readonly Label fact=new Label{BackColor=Color.FromArgb(225,243,250),ForeColor=Color.FromArgb(18,67,90),Dock=DockStyle.Bottom,Height=44,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(9,0,9,0)};
        readonly Timer clock;
        readonly ComboBox speed;
        readonly Control controls;
        readonly Button resume=new Button{Dock=DockStyle.Right,Width=125,BackColor=Color.White};
        readonly Action draw;
        int sequence,shots,penalties,total;
        int[] goals;
        bool resumeClock;
        internal Broadcast(Form f,Career c,Func<PeriodGame> current,Timer timer,ComboBox pace,Control bar,Action render){
            clock=timer;speed=pace;controls=bar;draw=render;
            var options=new Button{Text="Звук и голы",AutoSize=true};
            options.Click+=(s,e)=>{clock.Stop();draw();ArenaAudio.Configure(f);};
            controls.Controls.Add(options);
            speed.SelectedIndexChanged+=(s,e)=>{if(speed.SelectedIndex>=2)ArenaAudio.StopRink();};
            fact.AutoEllipsis=true;fact.Visible=!c.HideFacts;
            var facts=new CheckBox{Text="Факты",AutoSize=true,Checked=!c.HideFacts,Margin=new Padding(7,7,5,0)};
            facts.CheckedChanged+=(s,e)=>{c.HideFacts=!facts.Checked;fact.Visible=facts.Checked;};
            controls.Controls.Add(facts);
            f.Controls.Add(fact);fact.SendToBack();
            card.Controls.Add(caption);card.Controls.Add(resume);f.Controls.Add(card);
            Action position=()=>{card.Width=Math.Min(f.ClientSize.Width-24,690);card.Left=(f.ClientSize.Width-card.Width)/2;};
            f.Resize+=(s,e)=>position();
            Action change=()=>{if(!c.HideFacts)fact.Text=Fact(c,current(),sequence++);};
            facts.CheckedChanged+=(s,e)=>change();ticker.Tick+=(s,e)=>change();
            slide.Tick+=(s,e)=>{card.Top=Math.Min(12,card.Top+9);if(card.Top>=12)slide.Stop();};
            resume.Click+=(s,e)=>{slide.Stop();card.Hide();controls.Enabled=true;if(resumeClock)clock.Start();draw();};
            f.Shown+=(s,e)=>{position();change();ticker.Start();ArenaAudio.ChangeScene(true);};
            f.FormClosed+=(s,e)=>{ticker.Dispose();slide.Dispose();ArenaAudio.StopRink();ArenaAudio.ChangeScene(false);};
        }
        internal static string Fact(Career c,PeriodGame m,int sequence){
            int side=sequence%2,team=m.TeamAt(side);
            var ids=side==0?m.HomeIceIds:m.AwayIceIds;
            var ice=m.Squad.Where(p=>p.Side==side&&ids.Contains(p.Id)).ToArray();
            int year=Fixture.Start.AddDays(m.Day).Year;if(Fixture.Start.AddDays(m.Day).Month<8)year--;
            var past=c.SeasonMatches(year).Where(g=>g.Day<m.Day&&g.Period==3&&g.Stage>0&&!g.Forfeit).OrderByDescending(g=>g.Day).ToArray();
            var recent=past.Where(g=>g.Home==team||g.Visitors==team).ToArray();
            var items=new List<string>();
            if(recent.Length>0){
                Func<PeriodGame,bool> won=g=>g.Score[g.Home==team?0:1]>g.Score[g.Home==team?1:0];
                bool win=won(recent[0]);
                items.Add((win?"Побед подряд • ":"Поражений подряд • ")+recent.TakeWhile(g=>won(g)==win).Count());
                var h2h=recent.Where(g=>g.Home==m.TeamAt(1-side)||g.Visitors==m.TeamAt(1-side)).ToArray();
                if(h2h.Length>0)items.Add("Очные встречи в сезоне • побед "+h2h.Count(won)+" из "+h2h.Length);
            }
            var hot=ice.OrderByDescending(x=>x.Goals+x.Assists).FirstOrDefault();
            if(hot!=null&&hot.Goals+hot.Assists>=2)items.Insert(0,hot.Name+" уже набрал "+(hot.Goals+hot.Assists)+" очк. в этом матче");
            var totals=past.SelectMany(g=>g.Squad).Where(x=>x.Played&&!x.Goalie).GroupBy(x=>x.Id)
                .Select(g=>new{Id=g.Key,Stats=new[]{g.Sum(x=>x.Goals),g.Sum(x=>x.Assists),g.Sum(x=>x.Goals+x.Assists)}}).ToArray();
            for(int j=0;j<3;j++){
                var star=totals.Where(x=>ids.Contains(x.Id)).OrderByDescending(x=>x.Stats[j]).FirstOrDefault();
                if(star==null||star.Stats[j]==0)continue;
                int rank=1+totals.Count(x=>x.Stats[j]>star.Stats[j]);
                if(rank<=10)items.Add(ice.First(p=>p.Id==star.Id).Name+" • "+(rank==1?"лидер лиги":"место "+rank)+" по "+new[]{"голам","передачам","очкам"}[j]+" до игры • "+star.Stats[j]);
            }
            var goalie=ice.FirstOrDefault(x=>x.Goalie);
            if(goalie!=null){
                var history=past.SelectMany(g=>g.Squad).Where(p=>p.Played&&p.Id==goalie.Id).ToArray();
                if(history.Sum(x=>x.IceSeconds)>0)items.Add(goalie.Name+" • до игры • "+PositionStats.KeeperLine(history));
                if(goalie.Saves>0)items.Add(goalie.Name+" уже отразил "+goalie.Saves+" бросков");
            }
            foreach(var sk in ice.Where(x=>!x.Goalie)){
                var p=c.Players.Find(x=>x.Id==sk.Id);
                if(p!=null&&m.Day==c.Day)items.Add(p.Name+" • №"+p.Jersey+" • "+(p.Team==c.Club?"рейтинг "+p.Overall+" • ":"")+"контракт "+p.Wage+" млн ₽ за сезон");
            }
            if(items.Count==0)items.Add("Стартовая заявка • "+m.Squad.Count(x=>x.Side==side&&!x.Goalie)+" полевых, вратарей "+m.Squad.Count(x=>x.Side==side&&x.Goalie));
            return (side==0?"ХОЗЯЕВА   /   ":"ГОСТИ   /   ")+Hockey.Clubs[team]+"     "+items[(sequence/2)%items.Count];
        }
        internal void Before(PeriodGame m){
            shots=m.Squad.Sum(x=>x.Shots);penalties=m.Penalties.Sum();total=m.Score.Sum();goals=m.Squad.Select(x=>x.Goals).ToArray();
        }
        internal void After(PeriodGame m){
            int rate=new[]{5,10,25,100}[speed.SelectedIndex];
            if(m.Score.Sum()==total){
                if(m.Penalties.Sum()>penalties)ArenaAudio.Effect("whistle",rate);
                else if(m.Squad.Sum(x=>x.Shots)>shots)ArenaAudio.Effect("shot",rate);
                return;
            }
            ArenaAudio.Effect("goal",rate);if(!ArenaAudio.Popups)return;
            var scorer=m.Squad.Where((x,i)=>x.Goals>goals[i]||x.WinningShootout).FirstOrDefault();
            resumeClock=clock.Enabled&&m.Period<3;clock.Stop();controls.Enabled=false;
            caption.Text=(m.Shootout?"РЕШАЮЩИЙ БУЛЛИТ":"ГОЛ")+"    "+Hockey.Clubs[m.Home]+"   "+m.Score[0]+" : "+m.Score[1]+"   "+Hockey.Clubs[m.Visitors]+
                "\r\n"+MatchPlayer.Clock(m.ClockSeconds)+(scorer==null?"":"    №"+scorer.Jersey+"  "+scorer.Name);
            card.Top=-card.Height;card.Show();card.BringToFront();resume.Text=resumeClock?"Продолжить":"Закрыть";resume.Focus();slide.Start();
        }
    }
}
