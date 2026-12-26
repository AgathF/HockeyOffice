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
        static FlowLayoutPanel ScoutActions36(params Button[] buttons)
        {
            var row=ClubUi.Row(buttons);
            row.Dock=DockStyle.Bottom;
            foreach(var button in buttons)
            {
                var activeColor=button.BackColor;
                button.EnabledChanged+=(a,b)=>button.BackColor=button.Enabled?activeColor:Color.FromArgb(229,234,240);
            }
            return row;
        }

        // Both views use the same staff, terms and decision path. The player
        // view adds the expected result of this specific assignment.
        Action MountScoutDesk36(Form window,Control host,Player target)
        {
            var career=game;
            int home=game.Club;
            bool picking=target!=null, filling=false;
            Func<bool> current=()=>game==career && game.Club==home &&
                (!picking || (!target.Retired && !target.Relief && game.ScoutTarget36(target.Id)==target));
            var staff=picking
                ? ScoutListV2("Скаут","Специализация","Занятость","Отчёт к",game.OwnNow27(target)?"Прогноз":"Разброс","Доплата","Оклад за год")
                : ScoutListV2("Скаут","Специализация","Стаж","Точность","Юниоры","Прогноз","Срок","Задания","За год","В штате до");
            staff.Name="SpecialistsV2";
            var mode=ClubUi.Choice(new[]{"Обычный анализ","Углублённый анализ"},window.Font.Height*10);
            mode.Name="Deep36";
            var advice=ClubUi.Button("",()=>{});
            advice.Name="Recommend36";
            var detail=new ScoutDetail36(window.Font,picking?5:4);
            var hireNow=ClubUi.Button("Нанять",()=>{},!picking);
            var renew=ClubUi.Button("Продлить",()=>{});
            var fire=ClubUi.Button("Уволить",()=>{});
            fire.BackColor=Color.FromArgb(141,65,58);
            var assignNow=ClubUi.Button("Назначить",()=>{},true);
            assignNow.Name="AssignV2";
            var results=ClubUi.Button("Открыть отчёт",()=>OpenScoutReportV2(target));
            var dept=ClubUi.Button("Скаутский отдел",OpenDepartment9);
            dept.Visible=!picking;
            var foot=ScoutActions36(assignNow,hireNow,renew,fire,results,dept,ClubUi.Button("Закрыть",window.Close));
            host.Controls.Add(staff);
            if(picking)
                host.Controls.Add(ClubUi.Row(ClubUi.Label("Глубина"),mode,advice));
            host.Controls.Add(detail);
            host.Controls.Add(foot);

            var plans=new Dictionary<ScoutProfile,ScoutPlanV2>();
            var issues=new Dictionary<ScoutProfile,string>();
            ScoutProfile best=null;
            Func<ScoutProfile> selected=()=>staff.SelectedItems.Count==0?null:staff.SelectedItems[0].Tag as ScoutProfile;
            Func<ScoutProfile,bool> employed=s=>game.EmployedThrough(s)>game.Day;
            Action<ScoutProfile> select=s=>{
                foreach(ListViewItem row in staff.Items)
                    if(row.Tag==s){row.Selected=true;row.Focused=true;row.EnsureVisible();break;}
            };
            Action describe=()=>{
                if(filling || !current())return;
                var s=selected();
                bool hired=s!=null && employed(s);
                hireNow.Visible=s!=null && !hired;
                renew.Visible=hired && (!picking || game.RenewIssue36(s)==null);
                fire.Visible=hired && !picking;
                results.Visible=picking && game.Best(target)!=null;
                assignNow.Visible=picking;
                assignNow.Enabled=false;
                if(s==null){detail.Present("Выберите скаута в таблице.");return;}
                string hireIssue=hired?null:game.HireIssue36(s);
                string renewal=hired?game.RenewIssue36(s):null;
                string dismissal=hired?game.FireIssue36(s):null;
                hireNow.Enabled=hireIssue==null;
                hireNow.Text="Нанять за "+game.ScoutMoney36(s.Price);
                renew.Text="Продлить за "+game.ScoutMoney36(s.Price);
                renew.Enabled=renewal==null;
                fire.Enabled=dismissal==null;
                string contract=hired?"В штате до "+game.DateOf(game.EmployedThrough(s)):
                    "Наём на год за "+game.ScoutMoney36(s.Price);
                string headline=s.Name+"   ·   "+ScoutPlanV2.Grade(s)+"   ·   "+s.Specialty36;
                string scores="Стаж "+s.Experience+" г.   ·   Точность "+s.Accuracy+"   ·   Молодёжь "+s.Youth+
                    "   ·   Потенциал "+s.Potential+"   ·   "+contract;
                if(picking)
                {
                    var plan=plans[s];
                    var pending=game.PendingV2(target);
                    string issue=pending!=null?pending.Author+(pending.StartedDay>game.Day?
                        " начнёт "+game.DateOf(pending.StartedDay)+".":" уже изучает игрока.")+" Отчёт к "+game.DateOf(pending.ReadyDay)+".":
                        issues[s]??(hired?null:"Сначала наймите скаута. Затем подтвердите задание.");
                    if(!hired)hireNow.Enabled=issues[s]==null;
                    assignNow.Enabled=issue==null && hired;
                    assignNow.Text=plan.StartDay>game.Day?"В очередь":"Назначить";
                    string timing="Начало "+game.DateOf(plan.StartDay)+"   ·   "+plan.Days+" дн.   ·   Отчёт к "+game.DateOf(plan.ReadyDay)+
                        "   ·   "+(plan.Cost==0?"Задание входит в оклад":"Доплата "+game.ScoutMoney36(plan.Cost));
                    string expectation=game.OwnNow27(target)?"Рейтинг и навыки известны. Скаут уточнит потенциал. «Прогноз» показывает навык скаута по шкале до 100.":"Примерный разброс оценки — "+plan.Width+" б., прогноза на два сезона — "+plan.FutureWidth+
                        " б. Чем уже интервал, тем точнее оценка.";
                    detail.Present(headline+"   /   "+plan.Reason36,scores,timing,expectation,issue);
                }
                else
                {
                    int count=game.Queued36(s);
                    string load=count==0?"Нет заданий":("В работе и очереди "+count+" из "+ScoutProfile.QueueLimit36);
                    string terms=hired?String.Join(" ",new[]{renewal,dismissal}.Where(x=>x!=null)):hireIssue;
                    detail.Present(headline,scores,load+"   ·   Годовой оклад вносится сразу. Обычный анализ входит в оклад.",
                        terms);
                }
            };
            Action<bool> fill=chooseBest=>{
                if(!current()){window.Close();return;}
                var prev=chooseBest?null:selected();
                ScoutProfile focusAfterRefresh=null;
                filling=true;
                staff.BeginUpdate();
                try
                {
                    staff.ClearSort();
                    staff.Items.Clear();
                    plans.Clear();issues.Clear();
                    var pool=ScoutProfile.Market;
                    foreach(var s in pool)
                    {
                        if(!picking)continue;
                        var plan=game.PlanV2(target,s,mode.SelectedIndex==1);
                        plans[s]=plan;
                        issues[s]=game.AssignmentIssue36(target,s,plan,true);
                    }
                    // Rank only actionable assignments first. If the club has
                    // nobody available, offer a hire without placing the order.
                    var ordered=pool.OrderByDescending(s=>picking && issues[s]==null && employed(s))
                        .ThenByDescending(employed)
                        .ThenByDescending(s=>picking?plans[s].Score36:s.Accuracy)
                        .ThenBy(s=>s.Price).ToArray();
                    if(picking)
                    {
                        best=ordered.FirstOrDefault(s=>issues[s]==null);
                        advice.Visible=best!=null;
                        if(best!=null)advice.Text=(employed(best)?"Рекомендуем  ·  ":"Для найма  ·  ")+best.Name;
                    }
                    foreach(var s in ordered)
                    {
                        bool hired=employed(s);
                        int jobs=game.Queued36(s);
                        string wage=game.ScoutMoney36(s.Price);
                        string focus=s.Specialty36;
                        ListViewItem row;
                        if(picking)
                        {
                            var plan=plans[s];
                            string load=!hired?"На рынке":jobs==0?"Свободен":"Заданий "+jobs+"/"+ScoutProfile.QueueLimit36;
                            row=ScoutRowV2(staff,s,s.Name,focus,load,game.DateOf(plan.ReadyDay),
                                game.OwnNow27(target)?s.Potential.ToString():"≈ "+plan.Width+" б.",plan.Cost>0?game.ScoutMoney36(plan.Cost):"В окладе",wage);
                            if(best==s)row.BackColor=Color.FromArgb(218,244,237);
                        }
                        else
                            row=ScoutRowV2(staff,s,s.Name,focus,s.Experience.ToString(),s.Accuracy.ToString(),
                                s.Youth.ToString(),s.Potential.ToString(),s.Days+" дн.",hired?jobs+"/"+ScoutProfile.QueueLimit36:"—",wage,
                                hired?game.DateOf(game.EmployedThrough(s)):"На рынке");
                        row.ToolTipText=s.Specialty36+"   ·   "+ScoutPlanV2.Grade(s);
                        if(hired)row.ForeColor=Mint;
                    }
                    var pending=picking?game.PendingV2(target):null;
                    focusAfterRefresh=prev??best??ordered.FirstOrDefault(s=>s.Name==pending?.Author)??ordered.FirstOrDefault();
                }
                finally{staff.EndUpdate();filling=false;}
                SkillWindow31.FitList(staff);
                select(focusAfterRefresh);
                describe();
            };
            staff.SelectedIndexChanged+=(a,b)=>describe();
            mode.SelectedIndexChanged+=(a,b)=>fill(true);
            advice.Click+=(a,b)=>select(best);
            Action<int> contractAction=kind=>{
                var s=selected();
                if(!current() || s==null)return;
                string ask=kind==2?"Расторгнуть договор? Клуб не получит обратно внесённый оклад.":
                    (kind==1?"Продлить договор на год?":"Нанять скаута на год?")+
                    " Сразу спишется "+game.ScoutMoney36(s.Price)+".";
                int until=game.EmployedThrough(s);
                Desk14.Ask(window,s.Name,ask,()=>{
                    string result=kind==2?FireScout36(s):kind==1?RenewScout36(s):HireScout231(s);
                    if(kind==0 && employed(s))specialists.SelectedItem=s;
                    if(!window.IsDisposed)detail.Notice(result);
                },()=>current() && game.EmployedThrough(s)==until);
            };
            hireNow.Click+=(a,b)=>contractAction(0);
            renew.Click+=(a,b)=>contractAction(1);
            fire.Click+=(a,b)=>contractAction(2);
            assignNow.Click+=(a,b)=>{
                var s=selected();
                if(!current() || s==null || !picking)return;
                bool deep=mode.SelectedIndex==1;
                string issue=game.AssignmentIssue(target,s,deep);
                if(issue!=null){fill(false);return;}
                var plan=plans[s];
                void Apply()
                {
                    if(!current())return;
                    string text=Scout231(s,target,deep);
                    scoutReply.Text=text;
                    if(game.PendingV2(target)!=null)window.Close();
                    else detail.Notice(text);
                }
                if(plan.Cost<=0)Apply();
                else Desk14.Ask(window,target.Name,
                    "Поручить углублённый анализ? "+s.Name+" подготовит отчёт к "+game.DateOf(plan.ReadyDay)+
                    ". Сразу спишется "+game.ScoutMoney36(plan.Cost)+".",Apply,()=>{
                        if(!current() || game.AssignmentIssue(target,s,deep)!=null)return false;
                        var next=game.PlanV2(target,s,deep);
                        return next.ReadyDay==plan.ReadyDay && next.Cost==plan.Cost;
                    });
            };
            return ()=>fill(false);
        }

        // A bounded summary keeps the table and action bar on
        // screen. Long explanations wrap and scroll on a narrow desktop.
        sealed class ScoutDetail36:Panel
        {
            readonly Label[] lines;
            internal ScoutDetail36(Font font,int count)
            {
                Font=font;
                Dock=DockStyle.Bottom;
                Height=(font.Height+7)*count+16;
                AutoScroll=true;
                BackColor=Color.White;
                lines=Enumerable.Range(0,count).Select(i=>ClubUi.Label("",10,i==0)).ToArray();
                lines[0].ForeColor=Mint;
                if(count>2)lines[lines.Length-1].ForeColor=Color.Sienna;
                foreach(var line in lines){line.Padding=Padding.Empty;Controls.Add(line);}
                SizeChanged+=(a,b)=>PlaceLines();
            }
            internal void Present(params string[] values)
            {
                AutoScrollPosition=Point.Empty;
                for(int i=0;i<lines.Length;i++)lines[i].Text=i<values.Length?values[i]??"":"";
                if(lines.Length>2)lines[lines.Length-1].ForeColor=Color.Sienna;
                PlaceLines();
            }
            internal void Notice(string text)
            {
                var last=lines[lines.Length-1];
                last.Text=text;
                last.ForeColor=Ink;
                PlaceLines();
            }
            void PlaceLines()
            {
                int top=AutoScrollPosition.Y+7;
                int width=Math.Max(120,ClientSize.Width-SystemInformation.VerticalScrollBarWidth-30);
                SuspendLayout();
                foreach(var line in lines)
                {
                    line.Visible=line.Text.Length>0;
                    if(line.Text.Length==0)continue;
                    line.MaximumSize=new Size(width,0);
                    line.Location=new Point(13,top);
                    top+=line.GetPreferredSize(new Size(width,0)).Height+4;
                }
                ResumeLayout(true);
            }
        }
    }
}
