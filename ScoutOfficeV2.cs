using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal partial class Office
    {
        string ScoutLineV2(ScoutProfile s,Player p)
        {
            var plan=p==null?null:game.PlanV2(p,s);
            return ScoutPlanV2.Grade(s)+"   ·   "+(plan==null?"базовый срок "+s.Days+" дн.":
                plan.Days+" дн.   ·   до "+plan.Width+" значений навыка");
        }
        static Form ScoutFormV2(string title,int width,int height)
        {
            var f=new Form();
            Style(f,title,900,520);
            f.AutoScaleMode=AutoScaleMode.None;
            f.Size=new Size(f.Font.Height*width,f.Font.Height*height);
            f.MinimumSize=new Size(650,390);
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
            return list;
        }
        void AddProfileScoutV2(Player player,System.Collections.Generic.List<Button> buttons,ref Action refresh)
        {
            if(player.Team==game.Club || player.Retired)return;
            var scout=new Button {Text=game.ScoutCaptionV2(player),ForeColor=Color.White,BackColor=Mint};
            scout.Click+=(s,e)=>PlayerScoutActionV2(player);
            refresh+=()=>{scout.Text=game.ScoutCaptionV2(player);scout.Enabled=player.Team!=game.Club && !player.Retired;};
            buttons.Add(scout);
        }
        void PlayerScoutActionV2(Player p)
        {
            if(p==null)return;
            if(game.PendingV2(p)==null && game.Best(p)!=null && game.AgePenaltyV2(game.Best(p))==0)
                OpenScoutReportV2(p);
            else OpenScoutPickerV2(p);
        }

        // Integration point for another partial Office, including the player menu.
        internal void OpenScoutPickerV2(Player player)
        {
            if(player==null || game==null)return;
            if(player.Team!=game.Club) {scoutTarget=player;ShowScout();}
            var desk=game;int club=game.Club;
            var f=ScoutFormV2("Выбор скаута",53,22);
            f.Name="ScoutPickerV2";f.Tag=player.Id;
            var title=Banner(player.Name+"    /    "+game.ClubNameV2(player));
            title.Height=f.Font.Height*3;
            var list=ScoutListV2("Специалист","Квалификация","Занятость","Отчёт к","Интервал","30 дней");
            list.Name="SpecialistsV2";
            var note=ClubUi.Label("");note.AutoSize=false;note.Dock=DockStyle.Bottom;
            note.Height=f.Font.Height*4+10;note.Padding=new Padding(12,4,8,2);
            var results=ClubUi.Button("Открыть отчёт",()=>OpenScoutReportV2(player));
            var hireNow=ClubUi.Button("Нанять",()=>{});
            var assignNow=ClubUi.Button("Назначить",()=>{},true);
            assignNow.Name="AssignV2";
            var foot=ClubUi.Row(assignNow,hireNow,results,ClubUi.Button("Закрыть",f.Close));foot.Dock=DockStyle.Bottom;
            f.Controls.Add(list);f.Controls.Add(title);f.Controls.Add(note);f.Controls.Add(foot);
            Func<ScoutProfile> selected=()=>list.SelectedItems.Count==0?null:list.SelectedItems[0].Tag as ScoutProfile;
            bool filling=false;
            Action describe=()=>{
                if(filling)return;
                var s=selected();
                var active=game.PendingV2(player);
                string issue=game.AssignmentIssue(player,s);
                assignNow.Enabled=issue==null;
                hireNow.Visible=s!=null && game.EmployedThrough(s)<=game.Day;
                if(s!=null)
                {
                    hireNow.Text="Нанять за "+s.Price+" млн ₽";
                    hireNow.Enabled=game.Cash[game.Club]>=s.Price;
                }
                results.Visible=game.Best(player)!=null;
                note.Text=(active==null?"":active.Author+"  ·  осталось "+(active.ReadyDay-game.Day)+" дн.   ")+
                    (issue??"Задание входит в оплаченный договор.")+"\r\n"+
                    (s!=null && game.EmployedThrough(s)>game.Day?"Договор до "+game.DateOf(game.EmployedThrough(s))+". ":"")+
                    "Интервал — число возможных значений навыка. Чем меньше, тем точнее.";
            };
            Action fill=()=>{
                if(game!=desk || game.Club!=club){f.Close();return;}
                var prev=selected();
                filling=true;list.BeginUpdate();list.ClearSort();list.Items.Clear();
                foreach(var s in ScoutProfile.Market.OrderByDescending(x=>game.EmployedThrough(x)>game.Day)
                    .ThenBy(x=>game.Working(x)!=null).ThenBy(x=>x.Span))
                {
                    bool hired=game.EmployedThrough(s)>game.Day;
                    var busy=game.Working(s);
                    var plan=game.PlanV2(player,s);
                    string availability=busy!=null?"До "+game.DateOf(busy.ReadyDay):hired?"Свободен":"Доступен для найма";
                    var row=ScoutRowV2(list,s,s.Name,ScoutPlanV2.Grade(s),availability,
                        busy==null?game.DateOf(game.Day+plan.Days):busy.PlayerId==player.Id?game.DateOf(busy.ReadyDay):"—",
                        "до "+(busy!=null && busy.PlayerId==player.Id?busy.Span:plan.Width),s.Price+" млн ₽");
                    if(hired && busy==null)row.ForeColor=Mint;
                    if(s==prev)row.Selected=true;
                }
                if(prev==null)list.Items[0].Selected=true;
                list.EndUpdate();SkillWindow31.FitList(list);
                filling=false;describe();
            };
            list.SelectedIndexChanged+=(a,b)=>describe();
            hireNow.Click+=(a,b)=>{
                var s=selected();
                if(s!=null && game==desk && game.Club==club && game.EmployedThrough(s)<=game.Day)
                    Change(()=>game.Hire(s));
            };
            assignNow.Click+=(a,b)=>{
                var s=selected();
                if(game!=desk || game.Club!=club || game.AssignmentIssue(player,s)!=null){describe();return;}
                Change(()=>game.Assign(player,s));
                if(game.PendingV2(player)!=null)f.Close();
            };
            f.Shown+=(a,b)=>fill();
            ShowDesk(f,fill);
        }

        internal void OpenScoutReportV2(Player p)
        {
            if(p==null || game.Best(p)==null)return;
            var desk=game;int club=game.Club;
            var f=ScoutFormV2("Скаутский отчёт",58,43);
            f.Name="ScoutReportV2";f.Tag=p.Id;
            var title=Banner(p.Name+"    /    Скаутский отчёт");
            title.Height=f.Font.Height*3;
            var body=new ProfileSheetV2();
            var again=ClubUi.Button("Уточнить оценку",()=>OpenScoutPickerV2(p));
            var watch=ClubUi.Button(MarkCaption(p),()=>Mark(p));
            var row=ClubUi.Row(ClubUi.Button("Характеристики и сравнение",()=>OpenAttributes(p),true),again,watch);
            row.Dock=DockStyle.Bottom;
            f.Controls.Add(body);f.Controls.Add(title);f.Controls.Add(row);
            Action redraw=()=>{
                if(desk!=game || club!=game.Club || game.Best(p)==null){f.Close();return;}
                body.Present(game.ReportSectionsV2(p,game.Best(p)));
                watch.Text=MarkCaption(p);
                watch.Visible=game.Players.Contains(p) && !p.Retired;
                again.Visible=!p.Retired && p.Team!=game.Club;
                again.Text=game.PendingV2(p)==null?"Уточнить оценку":game.ScoutCaptionV2(p);
            };
            redraw();ShowDesk(f,redraw);
        }

        void OpenScoutHubV2()
        {
            var desk=game;int club=game.Club;
            var f=ScoutFormV2("Управление скаутингом",54,31);
            f.Name="ScoutHubV2";
            var head=Banner("");head.Height=f.Font.Height*3;
            var tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(16,7)};
            var staff=ScoutListV2("Специалист","Квалификация","Занятость","Хоккеист","Осталось","Договор до");
            var active=ScoutListV2("Хоккеист","Клуб","Скаут","Осталось","Отчёт к");
            var done=ScoutListV2("Хоккеист","Клуб","Скаут","Оценка от","Актуальность");
            var tracked=ScoutListV2("Хоккеист","Клуб","Позиция","Рейтинг","Статус");
            var lists=new[]{staff,active,done,tracked};
            foreach(var list in lists)
            {
                var page=new TabPage(new[]{"Специалисты","Наблюдения","Отчёты","Интересы"}[Array.IndexOf(lists,list)]);
                page.Controls.Add(list);tabs.TabPages.Add(page);
            }
            Func<Player> chosen=()=>SelectedFrom(lists[tabs.SelectedIndex]);
            var profile=ClubUi.Button("Карточка игрока",()=>OpenAttributes(chosen()),true);
            var report=ClubUi.Button("Открыть отчёт",()=>OpenScoutReportV2(chosen()));
            var picker=ClubUi.Button("Выбрать скаута",()=>OpenScoutPickerV2(chosen()));
            var foot=ClubUi.Row(profile,report,picker,ClubUi.Button("Рынок скаутов",OpenScoutMarket));foot.Dock=DockStyle.Bottom;
            f.Controls.Add(tabs);f.Controls.Add(head);f.Controls.Add(foot);
            Action buttons=()=>{
                var p=chosen();profile.Enabled=p!=null;
                picker.Enabled=p!=null && p.Team!=game.Club && !p.Retired;
                report.Enabled=p!=null && game.Best(p)!=null;
            };
            foreach(var list in lists)
            {
                list.SelectedIndexChanged+=(a,b)=>buttons();
                list.DoubleClick+=(a,b)=>OpenAttributes(chosen());
                list.KeyDown+=(a,b)=>{if(b.KeyCode==Keys.Enter)OpenAttributes(chosen());};
            }
            tabs.SelectedIndexChanged+=(a,b)=>buttons();
            Action fill=()=>{
                if(game!=desk || game.Club!=club){f.Close();return;}
                var before=chosen();
                foreach(var list in lists){list.BeginUpdate();list.ClearSort();list.Items.Clear();}
                int available=0,busy=0;
                foreach(var s in ScoutProfile.Market.Where(x=>game.EmployedThrough(x)>game.Day || game.Working(x)!=null))
                {
                    var r=game.Working(s);var p=r==null?null:game.FindPro(r.PlayerId);
                    if(r==null)available++;else busy++;
                    ScoutRowV2(staff,p,s.Name,ScoutPlanV2.Grade(s),r==null?"Свободен":"Занят",p?.Name??"—",
                        r==null?"—":(r.ReadyDay-game.Day)+" дн.",game.DateOf(game.EmployedThrough(s)));
                }
                foreach(var r in game.Reports.Where(x=>x.ReadyDay>game.Day).OrderBy(x=>x.ReadyDay))
                {
                    var p=game.FindPro(r.PlayerId);
                    if(p!=null)ScoutRowV2(active,p,p.Name,game.ClubNameV2(p),r.Author,(r.ReadyDay-game.Day)+" дн.",game.DateOf(r.ReadyDay));
                }
                foreach(var key in game.Reports.Where(x=>x.ReadyDay<=game.Day).OrderByDescending(x=>x.ReadyDay).Select(x=>x.PlayerId).Distinct())
                {
                    var p=game.FindPro(key);if(p==null)continue;
                    var r=game.Best(p);if(r!=null)ScoutRowV2(done,p,p.Name,game.ClubNameV2(p),r.Author,game.DateOf(r.ReadyDay),
                        game.AgePenaltyV2(r)==0?"Свежий":"Обновить");
                }
                foreach(var key in game.Watchlist)
                {
                    var p=game.FindPro(key);
                    if(p!=null)ScoutRowV2(tracked,p,p.Name,game.ClubNameV2(p),p.Position,p.Overall.ToString(),game.ScoutCaptionV2(p));
                }
                head.Text="Свободно  "+available+"     /     Занято  "+busy+"     /     Отчёты  "+done.Items.Count+"     /     Интересы  "+tracked.Items.Count;
                foreach(var list in lists)
                {
                    if(list.Items.Count>0)
                        (list.Items.Cast<ListViewItem>().FirstOrDefault(x=>before!=null && x.Tag==before)??list.Items[0]).Selected=true;
                    list.EndUpdate();SkillWindow31.FitList(list);
                }
                buttons();
            };
            f.Shown+=(a,b)=>fill();ShowDesk(f,fill);
        }
    }
}
