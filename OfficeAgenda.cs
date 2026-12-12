using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        internal Fixture NextClubGame()
        {
            return NextStop(Club)??Schedule(SeasonYear+1).First(f=>f.Home==Club||f.Away==Club);
        }
        internal IEnumerable<ClubMessage> Decisions()
        {
            return Inbox.Where(m=>string.IsNullOrEmpty(m.Resolution) &&
                (m.Subject==Grievance || m.Subject=="Предложение обмена" || m.Subject=="После подписания" || m.Subject=="Обещанная роль" ||
                 m.Subject=="Запрос на усиление" || (m.Subject=="Конкуренция за игрока" && m.Day==Day)));
        }
        internal string EventBeforeDay()
        {
            if(PendingFixtures)return "На сегодня назначены матчи. Нажмите «Играть сегодня».";
            var match=NextClubGame();
            if(match!=null && match.Day==Day+1)return "Завтра "+Hockey.Clubs[match.Home]+" — "+Hockey.Clubs[match.Away]+". «Следующий день» открывает матч.";
            var offer=Decisions().FirstOrDefault(m=>(m.Subject=="Предложение обмена" && Day>=m.Day+4) || m.Subject=="Конкуренция за игрока");
            return offer==null?null:offer.Subject+" · "+offer.Sender+". Проверьте входящие.";
        }
        internal string AdvanceToEvent()
        {
            string stop=EventBeforeDay();
            if(stop!=null)return stop;
            int injuries=Injuries.Count,messages=Inbox.Count;
            Advance();
            var injury=Injuries.Skip(injuries).Select(i=>new{Case=i,Player=Players.Find(p=>p.Id==i.PlayerId)}).FirstOrDefault(x=>x.Player!=null&&x.Player.Team==Club);
            if(injury!=null)return injury.Player.Name+" · "+injury.Case.Description+" до "+DateOf(injury.Case.ReturnDay)+".";
            var offer=Inbox.Skip(messages).FirstOrDefault(m=>m.Subject=="Предложение обмена"||m.Subject=="Конкуренция за игрока");
            return offer==null?EventBeforeDay():offer.Subject+" · "+offer.Sender+". Проверьте входящие.";
        }
    }

    partial class Office
    {
        readonly Label nextFixture=new Label{AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
        Button decisions;
        void BuildAgenda()
        {
            Place(canvas,nextFixture,17,78,419,41);
            decisions=ActionAt(canvas,"Дела клуба",441,81,218,(s,e)=>{
                mailCategory.SelectedIndex=0;pages.SelectedTab=inbox;
                var priority=OrderedDecisions().FirstOrDefault();
                var row=letters.Items.Cast<ListViewItem>().FirstOrDefault(i=>i.Tag==priority);
                if(row!=null){row.Selected=true;row.Focused=true;row.EnsureVisible();}
            });
            ActionAt(canvas,"Календарь",670,81,137,(s,e)=>OpenLeague());
            ActionAt(canvas,"До ближайшего события",816,81,209,(s,e)=>RunCalendar(this,null));
        }
        IEnumerable<ClubMessage> OrderedDecisions()
        {
            return game.Decisions().OrderBy(m=>m.Subject=="Конкуренция за игрока"?0:m.Subject=="Предложение обмена"?1:2).ThenBy(m=>m.Day);
        }
        void RefreshAgenda()
        {
            advanceDay.Text=game.PendingFixtures?"Играть сегодня":"Следующий день";
            var f=game.NextClubGame();
            nextFixture.Text=f==null?"Следующий матч клуба пока не назначен":
                game.DateOf(f.Day)+"   "+Hockey.Clubs[f.Home]+" — "+Hockey.Clubs[f.Away];
            var pending=OrderedDecisions().ToArray();
            decisions.Text=pending.Length==0?"Дела клуба · нет задач":pending[0].Subject+" ("+pending.Length+")";
        }
        async void ManualDay(IWin32Window owner)
        {
            if(busyDesk!=null)return;
            await game.AdvanceAsync(create=>ViewOfficial(owner,create));
            Change(()=>"");
            FinishBusyDesk();
        }
        // Stop before playing the selected date, including its playoff series.
        async void RunCalendar(IWin32Window owner,int? target)
        {
            int end=target??Career.August(game.SeasonYear+1)+65;
            if(end<=game.Day){MessageBox.Show(owner,"Выберите будущую дату этого сезона.","Календарь");return;}
            using(var f=new Form{Text=target.HasValue?"Автосимуляция до "+game.DateOf(end):"До ближайшего события",
                ClientSize=new Size(500,145),Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false})
            using(var timer=new Timer{Interval=15}){
                var status=new Label{Dock=DockStyle.Fill,Padding=new Padding(12),TextAlign=ContentAlignment.MiddleLeft};
                var bar=new ProgressBar{Dock=DockStyle.Top,Minimum=game.Day,Maximum=end,Value=game.Day};
                var done=new Button{Dock=DockStyle.Bottom,Height=36,Text="Остановить после игрового дня"};
                string reason=null;int first=game.Day;
                f.Controls.Add(status);f.Controls.Add(bar);f.Controls.Add(done);
                Action paint=()=>{bar.Value=game.Day;status.Text=game.DateOf(game.Day)+"   ·   "+Hockey.Clubs[game.Club]+"\r\n"+(reason??"Лига играет. Действуют текущие настройки клуба.");};
                done.Click+=(s,e)=>f.Close();
                timer.Tick+=(s,e)=>{
                    if(target.HasValue)game.AdvanceToward(end);else reason=game.AdvanceToEvent();
                    if(game.Day==end && reason==null)reason=game.PendingFixtures?"Матчи на сегодня ещё не сыграны. Нажмите «Играть сегодня».":"Выбранная дата достигнута.";
                    if(reason!=null){timer.Stop();done.Text="Вернуться в клуб";done.Focus();}
                    else if((game.Day-first)%14==0){
                        try{Saves.Write(game,activeSave);}
                        catch(System.IO.IOException ex){reason="Автосохранение не удалось. "+ex.Message;}
                        catch(UnauthorizedAccessException ex){reason="Автосохранение не удалось. "+ex.Message;}
                        if(reason!=null){timer.Stop();done.Text="Вернуться в клуб";}
                    }
                    paint();
                };
                f.Shown+=(s,e)=>{paint();timer.Start();};
                f.FormClosing+=(s,e)=>timer.Stop();
                await RunBusyDesk(f);
                if(game.Day!=first)Change(()=>"");
                FinishBusyDesk();
            }
        }
    }
}
