using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal partial class Office
    {
        static Form ScoutFormV2(string title,int width,int height)
        {
            var f=new Form();
            Style(f,title,900,520);
            f.AutoScaleMode=AutoScaleMode.None;
            f.Size=new Size(f.Font.Height*width,f.Font.Height*height);
            f.MinimumSize=new Size(650,430);
            return f;
        }
        static ListViewItem ScoutRowV2(ListView list,object tag,params string[] values)
        {
            var row=new ListViewItem(values){Tag=tag,BackColor=list.Items.Count%2==0?Paper:Color.White};
            list.Items.Add(row);
            return row;
        }
        static SortableTable ScoutListV2(params string[] labels)
        {
            var list=new SortableTable();
            SkillWindow31.SetList(list,labels,labels.Select(x=>135).ToArray());
            list.Resize+=(a,b)=>{if(list.Visible && list.Items.Count>0)SkillWindow31.FitList(list);};
            return list;
        }
        Form ExistingScoutDesk36(string name,Player player=null)
        {
            Form f=Desks.FirstOrDefault(x=>!x.IsDisposed && x.Name==name && x.Tag as string==player?.Id);
            if(f!=null)
            {
                if(f.WindowState==FormWindowState.Minimized)f.WindowState=FormWindowState.Normal;
                f.Activate();
            }
            return f;
        }
        void AddProfileScoutV2(Player player,List<Button> buttons,ref Action refresh)
        {
            if(player.Relief || player.Retired)return;
            var scout=new Button {ForeColor=Color.White,BackColor=Mint,Name="ProfileScout36"};
            var report=new Button {Text="Отчёт скаута",Name="ProfileReport36"};
            var star=new Button{Name="ProfileStar26"};
            star.Click+=(s,e)=>Star26(player);
            scout.Click+=(s,e)=>PlayerScoutActionV2(player);
            report.Click+=(s,e)=>OpenScoutReportV2(player);
            Action redraw=()=>{
                var active=game.PendingV2(player);
                scout.Text=active!=null?"Задание до "+game.DateOf(active.ReadyDay):
                    game.Best(player)==null?"Назначить скаута":"Повторный анализ";
                scout.Enabled=!player.Relief && !player.Retired && game.ScoutTarget36(player.Id)==player;
                report.Enabled=game.Best(player)!=null;
                star.Text=ManagerUi26.StarText(game.Star26(player.Id)!=null);
                star.Enabled=scout.Enabled && player.Profile31!=null;
            };
            redraw();
            refresh+=redraw;
            buttons.Add(scout);
            buttons.Add(report);
            buttons.Add(star);
        }

        // Context menu and both profile views share this route, even when a
        // report is already available or the selected scout has a queue.
        void PlayerScoutActionV2(Player p)=>OpenScoutPickerV2(p);

        internal void OpenScoutPickerV2(Player player)
        {
            if(player==null || game==null || player.Retired || player.Relief || game.ScoutTarget36(player.Id)!=player)return;
            if(ExistingScoutDesk36("ScoutPickerV2",player)!=null)return;
            scoutTarget=player;
            ShowScout();
            var f=ScoutFormV2("Назначение скаута",57,35);
            f.Name="ScoutPickerV2";f.Tag=player.Id;
            var title=Banner("");
            title.Height=f.Font.Height*3;
            title.AutoEllipsis=true;
            var refresh=MountScoutDesk36(f,f,player);
            f.Controls.Add(title);
            Action fill=()=>{
                refresh();
                if(!f.IsDisposed)title.Text=player.Name+"    /    "+game.ClubNameV2(player)+"    /    "+player.Position;
            };
            f.Shown+=(a,b)=>fill();
            ShowDesk(f,fill);
        }

        internal void OpenScoutReportV2(Player p)
        {
            if(p==null || game.Best(p)==null || ExistingScoutDesk36("ScoutReportV2",p)!=null)return;
            var desk=game;int club=game.Club;
            var f=ScoutFormV2("Скаутский отчёт",58,43);
            f.Name="ScoutReportV2";f.Tag=p.Id;
            var title=Banner(p.Name+"    /    Скаутский отчёт");
            title.Height=f.Font.Height*3;
            var body=new ProfileSheetV2();
            var again=ClubUi.Button("Уточнить оценку",()=>OpenScoutPickerV2(p));
            var watch=ClubUi.Button(MarkCaption(p),()=>Mark(p));
            var talk=ClubUi.Button("Переговоры",()=>OpenNegotiation36(p));
            talk.Name="ReportNegotiation36";
            var row=ScoutActions36(ClubUi.Button("Характеристики и сравнение",()=>OpenAttributes(p),true),again,watch,talk);
            f.Controls.Add(body);f.Controls.Add(title);f.Controls.Add(row);
            Action redraw=()=>{
                if(desk!=game || club!=game.Club || game.Best(p)==null){f.Close();return;}
                body.Present(game.ReportSectionsV2(p,game.Best(p)));
                watch.Text=MarkCaption(p);
                watch.Visible=again.Visible=!p.Retired && !p.Relief;
                bool foreign=!p.Retired && p.Team!=game.Club;
                talk.Visible=foreign;
                if(foreign)talk.Text=OfferIssue36(p)==null?DealCaption36(p):"Условия перехода";
                again.Text=game.PendingV2(p)==null?"Повторный анализ":game.ScoutCaptionV2(p);
            };
            redraw();ShowDesk(f,redraw);
        }

        void OpenScoutHubV2()=>OpenScoutTab36(0);

        void OpenScoutTab36(int index)
        {
            var old=ExistingScoutDesk36("ScoutHubV2");
            if(old!=null)
            {
                old.Controls.OfType<TabControl>().Single().SelectedIndex=index;
                return;
            }
            var desk=game;int club=game.Club;
            var f=ScoutFormV2("Служба скаутинга",64,36);
            f.Name="ScoutHubV2";
            var head=Banner("");head.Height=f.Font.Height*3;head.AutoEllipsis=true;
            var tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(13,7)};
            var names=new[]{"Штат и рынок","В работе","Очередь","Отчёты","Наблюдение"};
            foreach(string name in names)tabs.TabPages.Add(new TabPage(name){BackColor=Paper});
            var refreshMarket=MountScoutDesk36(f,tabs.TabPages[0],null);
            var active=ScoutListV2("Хоккеист","Клуб","Скаут","Анализ","Начало","Отчёт к","Осталось");
            var queued=ScoutListV2("Хоккеист","Клуб","Скаут","Анализ","Начало","Отчёт к","До начала");
            var done=ScoutListV2("Хоккеист","Клуб","Скаут","Анализ","Оценка от","Уровень","Актуальность");
            var tracked=ScoutListV2("Хоккеист","Клуб","Позиция","Уровень","Статус");
            var lists=new[]{active,queued,done,tracked};
            var hints=new[]{"Для назначения откройте профиль хоккеиста и нажмите «Назначить скаута».",
                "Если скаут занят, следующее задание автоматически встанет в его очередь.",
                "Здесь появятся готовые отчёты. Уведомления о них придут во входящие.",
                "Щёлкните правой кнопкой по хоккеисту и добавьте его в список интересов."};
            bool filling=false;
            Action update=()=>{};
            foreach(var list in lists)
            {
                int i=Array.IndexOf(lists,list);
                var page=tabs.TabPages[i+1];
                Func<Player> chosen=()=>SelectedFrom(list);
                var profile=ClubUi.Button("Профиль",()=>OpenProfile(chosen(),f));
                var report=ClubUi.Button("Отчёт",()=>OpenScoutReportV2(chosen()),i==2);
                var picker=ClubUi.Button("Назначить скаута",()=>OpenScoutPickerV2(chosen()),i==3);
                var compare=ClubUi.Button("Сравнить",()=>OpenCompare36(chosen()));
                var watch=ClubUi.Button("",()=>Mark(chosen()));
                var foot=ScoutActions36(profile,compare,report,picker,watch);
                var hint=ClubUi.Label(hints[i]);hint.Dock=DockStyle.Top;
                var summary=i<2?new ScoutDetail36(f.Font,2):null;
                page.Controls.Add(list);page.Controls.Add(hint);
                if(summary!=null)page.Controls.Add(summary);
                page.Controls.Add(foot);
                Action buttons=()=>{
                    if(filling)return;
                    var p=chosen();
                    hint.Visible=list.Items.Count==0;
                    if(summary!=null)
                    {
                        var job=p==null?null:game.PendingV2(p);
                        summary.Visible=job!=null;
                        if(job!=null)
                        {
                            string cost=job.Cost36==0?"Входит в оклад":"Оплачено "+game.ScoutMoney36(job.Cost36);
                            string forecast=job.FutureWidth36>0?"   ·   прогноз через два сезона около "+job.FutureWidth36+" б.":"";
                            summary.Present(p.Name+"   /   "+job.Author+"   /   "+cost,
                                "Отчёт к "+game.DateOf(job.ReadyDay)+(game.OwnNow27(p)?"   ·   уточнение потенциала":"   ·   ориентир ширины общей оценки "+job.Span+" б."+forecast));
                        }
                    }
                    profile.Enabled=compare.Enabled=p!=null;
                    picker.Enabled=p!=null && !p.Relief && !p.Retired && game.PendingV2(p)==null;
                    picker.Text=p!=null && game.Best(p)!=null?"Повторный анализ":"Назначить скаута";
                    watch.Text=MarkCaption(p);
                    watch.Enabled=p!=null && (game.Watchlist.Contains(p.Id) || !p.Retired && !p.Relief);
                    report.Enabled=p!=null && game.Best(p)!=null;
                };
                update+=buttons;
                list.SelectedIndexChanged+=(a,b)=>buttons();
                list.KeyDown+=(a,b)=>{if(b.KeyCode==Keys.Enter && chosen()!=null)OpenProfile(chosen(),f);};
            }
            tabs.SelectedIndex=index;
            tabs.SelectedIndexChanged+=(a,b)=>{
                if(tabs.SelectedIndex==0 && !filling)refreshMarket();
                if(tabs.SelectedIndex>0)SkillWindow31.FitList(lists[tabs.SelectedIndex-1]);
                update();
            };
            f.Controls.Add(tabs);f.Controls.Add(head);
            Action fill=()=>{
                if(game!=desk || game.Club!=club){f.Close();return;}
                refreshMarket();
                filling=true;
                var before=lists.Select(SelectedFrom).ToArray();
                foreach(var list in lists){list.BeginUpdate();list.ClearSort();list.Items.Clear();}
                foreach(var r in game.Reports.Where(x=>x.ReadyDay>game.Day && Projection.PrivateReport9(game,x)).OrderBy(x=>x.ReadyDay))
                {
                    var p=game.ScoutTarget36(r.PlayerId);
                    if(p==null)continue;
                    bool waiting=r.StartedDay>game.Day;
                    ScoutRowV2(waiting?queued:active,p,p.Name,game.ClubNameV2(p),r.Author,
                        r.Deep36?"Углублённый":"Обычный",r.StartedDay<0?"—":game.DateOf(r.StartedDay),
                        game.DateOf(r.ReadyDay),((waiting?r.StartedDay:r.ReadyDay)-game.Day)+" дн.");
                }
                foreach(var key in game.Reports.Where(x=>x.ReadyDay<=game.Day && Projection.PrivateReport9(game,x)).OrderByDescending(x=>x.ReadyDay).Select(x=>x.PlayerId).Distinct())
                {
                    var p=game.ScoutTarget36(key);if(p==null)continue;
                    var r=game.Best(p);
                    if(r!=null)ScoutRowV2(done,p,p.Name,game.ClubNameV2(p),r.Author,r.Deep36?"Углублённый":"Обычный",
                        game.DateOf(r.ReadyDay),game.Rating36(p),game.AgePenaltyV2(r)==0?"Свежий":"Обновить");
                }
                foreach(var key in game.Watchlist)
                {
                    var p=game.ScoutTarget36(key);
                    if(p!=null)ScoutRowV2(tracked,p,p.Name,game.ClubNameV2(p),p.Position,game.Rating36(p),game.ScoutCaptionV2(p));
                }
                var staff=ScoutProfile.Market.Where(s=>game.EmployedThrough(s)>game.Day).ToArray();
                head.Text="В штате  "+staff.Length+" из "+ScoutProfile.Limit36+"     /     Свободно  "+staff.Count(s=>game.Queued36(s)==0)+
                    "     /     Средства клуба  "+game.ScoutMoney36(game.Cash[game.Club]);
                for(int i=0;i<lists.Length;i++)
                {
                    var list=lists[i];
                    tabs.TabPages[i+1].Text=names[i+1]+"  ·  "+list.Items.Count;
                    list.EndUpdate();
                    if(list.Items.Count>0)
                        (list.Items.Cast<ListViewItem>().FirstOrDefault(x=>x.Tag==before[i])??list.Items[0]).Selected=true;
                    SkillWindow31.FitList(list);
                }
                filling=false;update();
            };
            f.Shown+=(a,b)=>fill();ShowDesk(f,fill);
        }
    }
}
