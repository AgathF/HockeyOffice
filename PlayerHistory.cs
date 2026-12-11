using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class HockeyHistory
    {
        static readonly Lazy<string[][]> History=new Lazy<string[][]>(Read);
        static string[][] Read()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PlayerHistory.csv");
            if(!File.Exists(path))return new string[0][];
            return File.ReadAllLines(path).Skip(1).Select(l=>l.Split(';')).Where(c=>c.Length==11).ToArray();
        }
        public static IEnumerable<string[]> Rows(string id){return History.Value.Where(r=>r[0]==id);}
        public static string PreviousClub(Player p)
        {
            if(p.Team<0)return "Свободный агент";
            var all=Rows(p.Id).Where(r=>r[2]==Hockey.Clubs[p.Team] && r[3]=="КХЛ").ToArray();
            if(all.Length==0)return "Матчи КХЛ за этот клуб до 01.08.2026: нет подтверждённых записей";
            return string.Format("КХЛ за {0} до 01.08.2026: {1} матч. ({2} в регулярке, {3} в плей-офф) по архиву",
                Hockey.Clubs[p.Team],all.Sum(r=>int.Parse(r[5])),all.Where(r=>r[4]=="РЧ").Sum(r=>int.Parse(r[5])),
                all.Where(r=>r[4]=="ПО").Sum(r=>int.Parse(r[5])));
        }
    }
    partial class Office
    {
        void OpenPlayerHistory(Player p)
        {
            if(p==null)return;
            using(var dialog=new Form{Text=p.Name+" · история и статистика",ClientSize=new Size(910,480),MinimumSize=new Size(600,360),StartPosition=FormStartPosition.CenterParent,Font=Font}){
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                string[] columns={"Сезон","Клуб","Лига","Этап","И","Г","П","О","Штр","ПШ"};
                int[] widths={105,185,105,95,50,50,50,50,55,55};
                for(int i=0;i<columns.Length;i++)table.Columns.Add(columns[i],widths[i]);
                var note=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Bottom,Height=65,BackColor=Color.White};
                var top=new Label{Dock=DockStyle.Top,Height=46,Padding=new Padding(6),Text=HockeyHistory.PreviousClub(p)};
                foreach(var r in HockeyHistory.Rows(p.Id).OrderByDescending(row=>row[1]).ThenBy(row=>row[4]=="ПО")){
                    string points=r[6]!=""&&r[7]!=""?(int.Parse(r[6])+int.Parse(r[7])).ToString():"";
                    table.Items.Add(new ListViewItem(new[]{r[1],r[2],r[3],r[4],r[5],r[6],r[7],points,r[8],r[9]}.Select(v=>v==""?"—":v).ToArray()){Tag=r[10]});
                }
                var played=from m in game.Games where m.Period==3 from sk in m.Squad where sk.Played&&sk.Id==p.Id
                    let date=new DateTime(2026,8,1).AddDays(m.Day)
                    group sk by new {Year=date.Month>=8?date.Year:date.Year-1,Team=sk.Side==0?m.Home:1-m.Home};
                foreach(var g in played){
                    table.Items.Insert(0,new ListViewItem(new[]{g.Key.Year+"/"+(g.Key.Year+1),Hockey.Clubs[g.Key.Team],"Карьера","Контрольные",g.Count().ToString(),
                        g.Sum(x=>x.Goals).ToString(),g.Sum(x=>x.Assists).ToString(),g.Sum(x=>x.Goals+x.Assists).ToString(),g.Sum(x=>x.Minutes).ToString(),
                        p.Position=="Вратарь"?g.Sum(x=>x.Against).ToString():"—"}){Tag="Контрольные матчи этой карьеры. Броски в створ: "+g.Sum(x=>x.Shots)+" · отражённые броски: "+g.Sum(x=>x.Saves)+
                            (g.Any(x=>x.IceSeconds>0)?" · время на льду в "+g.Count(x=>x.IceSeconds>0)+" матчах с учётом смен: "+MatchPlayer.Clock(g.Sum(x=>x.IceSeconds))+" · ББ "+MatchPlayer.Clock(g.Sum(x=>x.PowerSeconds))+" · БМ "+MatchPlayer.Clock(g.Sum(x=>x.KillSeconds)):" · время на льду не записывалось")});
                }
                const string guide="РЧ — регулярный чемпионат, ПО — плей-офф, ПШ — пропущенные шайбы. Прочерк означает, что показатель отсутствует. Выберите строку для источника.";
                note.Text=guide;
                table.SelectedIndexChanged+=(s,e)=>note.Text=guide+(table.SelectedItems.Count==0?"":"\r\n"+table.SelectedItems[0].Tag);
                dialog.Controls.Add(table);dialog.Controls.Add(top);dialog.Controls.Add(note);dialog.ShowDialog(this);
            }
        }

        void OpenMatch()
        {
            var existing=game.Games.FirstOrDefault(g=>g.Day==game.Day);
            if(existing==null && game.MatchDays.Contains(game.Day)){
                MessageBox.Show(this,"За сегодня уже заполнен ручной протокол. Для нового контрольного матча перейдите на следующий день.");return;
            }
            int home=homeClub.SelectedIndex<0?game.Club:homeClub.SelectedIndex;
            var goalies=new Player[2];
            for(int i=0;i<2;i++)goalies[i]=game.Players.FirstOrDefault(p=>p.Team==(i==0?home:1-home)&&p.Name==trialGoalie[i].Text);
            var match=existing??game.CreateMatch(home,trialStyle.Select((c,i)=>c.SelectedIndex<0?game.SystemFor(i==0?home:1-home):c.SelectedIndex).ToArray(),goalies,homeAdvantage.Checked,Guid.NewGuid().GetHashCode());
            using(var dialog=new Form{Text="Контрольный матч · "+game.DateOf(game.Day),ClientSize=new Size(815,480),StartPosition=FormStartPosition.CenterParent,Font=Font}){
                var top=new Label{Dock=DockStyle.Top,Height=66,Padding=new Padding(8)};
                var events=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
                var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,Padding=new Padding(4)};
                var next=new Button{AutoSize=true};bar.Controls.Add(next);
                var archive=new ComboBox{Width=270,DropDownStyle=ComboBoxStyle.DropDownList};
                var archiveGames=new[]{match}.Concat(game.Games.Where(g=>g!=match).OrderByDescending(g=>g.Day)).ToList();
                foreach(var g in archiveGames)archive.Items.Add(game.DateOf(g.Day)+" · "+Hockey.Clubs[g.Home]+" — "+Hockey.Clubs[1-g.Home]);
                bar.Controls.Add(archive);archive.SelectedIndex=0;
                var view=Choice(new[]{"События","Смены хозяев","Смены гостей"});bar.Controls.Add(view);
                Action render=()=>{
                    var g=archiveGames[archive.SelectedIndex];
                    top.Text=string.Format("{0}   {1}:{2}   {3}     ·     {4}\r\nБроски {5}:{6}   ·   удаления {7}:{8}   ·   голы в большинстве {9}:{10}   ·   в меньшинстве {11}:{12}",
                        Hockey.Clubs[g.Home],g.Score[0],g.Score[1],Hockey.Clubs[1-g.Home],g.Period==3?"завершён за 60 минут":g.Period*20+" мин",
                        g.Squad.Where(p=>p.Side==0).Sum(p=>p.Shots),g.Squad.Where(p=>p.Side==1).Sum(p=>p.Shots),
                        g.Penalties[0],g.Penalties[1],g.PowerGoals[0],g.PowerGoals[1],g.ShortGoals[0],g.ShortGoals[1]);
                    events.Text=g.Events.Count==0?"Стартовые вратари: "+string.Join(" и ",g.Squad.Where(p=>p.Goalie&&p.Played).Select(p=>p.Name))+
                        "\r\nТри периода по 20 минут. При переходе на следующий день начатая встреча доигрывается автоматически.":string.Join("\r\n",g.Events);
                    if(view.SelectedIndex>0)events.Text=BenchReport.Text(g,view.SelectedIndex-1);
                    events.SelectionStart=view.SelectedIndex==0?events.TextLength:0;events.ScrollToCaret();
                    next.Text=g.Period>=3?"Матч завершён":"Сыграть период "+(g.Period+1);
                    next.Enabled=g==match && g.Period<3;
                };
                view.SelectedIndexChanged+=(s,e)=>render();archive.SelectedIndexChanged+=(s,e)=>render();
                next.Click+=(s,e)=>{Change(()=>{game.PlayPeriod(match);return "";});render();};
                dialog.Controls.Add(events);dialog.Controls.Add(top);dialog.Controls.Add(bar);render();dialog.ShowDialog(this);
            }
        }
    }
}
