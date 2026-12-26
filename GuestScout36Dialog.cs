using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        void Scout23(PlayerRow p)
        {
            if(!p.Actions.HasFlag(PlayerOptions231.Scout)){Info("Игрок недоступен для наблюдения.");return;}
            Inspect23(p,card=>{
                if(card.Options36==null){Info("Обновите профиль игрока.",true);return;}
                Office36(p,card);
            });
        }

        // The modal pins a single host revision. Any order uses that revision,
        // never a projection refreshed in the middle of a confirmation.
        void Office36(PlayerRow player=null,CardInfo card=null,int selected=-1,bool deep=false)
        {
            if(Busy || offline || State==null)return;
            var state=State;
            bool plan=player!=null;
            bool own=plan && state.Club>=0 && player.Team==state.Club;
            poll.Stop();
            try
            {
                using(var f=new Form{Name=plan?"GuestAssignment36":"GuestMarket36",Padding=new Padding(8)})
                {
                    Style(f,plan?"Назначение скаута":"Штат и рынок скаутов",1040,575);
                    var area=Screen.FromControl(this).WorkingArea;
                    f.MinimumSize=new Size(Math.Min(635,area.Width),Math.Min(420,area.Height));
                    f.Size=new Size(Math.Min(f.Width,area.Width),Math.Min(f.Height,area.Height));
                    var staff=state.Staff36;
                    int day=state.League.Day;
                    var title=Banner(plan?player.Name+"  /  "+(player.Group36??Team(player.Team))+"  /  "+player.Position:
                        "Служба скаутинга    ·    в штате "+staff.Count(s=>s.Hired)+" из "+ScoutProfile.Limit36);
                    title.AutoEllipsis=true;
                    var grid=plan?Table("Скаут|175","Специализация|270","Задания|87","Начало|100","Отчёт к|100",own?"Прогноз|93":"Ориентир|93","Доплата|112"):
                        Table("Скаут|172","Специализация|263","Стаж|58","Точность|84","Молодёжь|96","Потенциал|95","Задания|80","За год|118","Договор до|108");
                    var note=TextArea();note.Dock=DockStyle.Bottom;note.Height=f.Font.Height*6+12;
                    var mode=Choice(new[]{"Обычный анализ","Углублённый анализ"},211);
                    mode.SelectedIndex=deep?1:0;
                    var suggest=ClubUi.Label("",10,true);suggest.ForeColor=Mint;
                    var active=new CheckBox{AutoSize=true,Text="Только штат",Margin=new Padding(5,9,3,3)};
                    active.Checked=plan && staff.Any(x=>x.Hired);
                    var top=plan?Row(mode,active,suggest):Row(active,ClubUi.Label("Оклад оплачивается сразу на год. Продление доступно за 60 дней до окончания договора."));
                    GuestStaff36 Current()=>Selected(grid) as GuestStaff36;
                    GuestPlan36 Quote(GuestStaff36 s)=>card?.Options36.First(x=>x.Index==s.Index && x.Deep==(mode.SelectedIndex==1));
                    Order order=null;
                    void Confirm(string kind)
                    {
                        var s=Current();
                        if(s==null)return;
                        var q=Quote(s);
                        bool assign=kind=="scout";
                        string question=assign?mode.Text+" · "+player.Name+"\r\nНачало "+Date(q.Start)+
                                " · отчёт к "+Date(q.Due)+" · оплата "+q.Cost+".\r\nПодтвердить назначение?":
                            kind=="scoutFire"?"Расторгнуть договор? Оплата не возвращается.":
                            (kind=="hire"?"Нанять до "+Date(day+ScoutProfile.Term36):"Продлить до "+Date(s.Until+ScoutProfile.Term36))+
                                "? Сразу спишется "+s.Price+".";
                        if(MessageBox.Show(f,question,s.Name,MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                            MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                        order=Order.Make(state,assign && q.Deep?"scoutDeep":kind,assign?player.Id:null).With(s.Index);
                        f.DialogResult=DialogResult.OK;
                    }
                    var assignNow=Button("Назначить",()=>Confirm("scout"),true);
                    var hire=Button("Нанять",()=>Confirm("hire"),!plan);
                    var renew=Button("Продлить",()=>Confirm("scoutRenew"));
                    var fire=Button("Уволить",()=>Confirm("scoutFire"));fire.BackColor=Color.FromArgb(146,65,57);
                    var close=Button("Закрыть",f.Close);f.CancelButton=close;
                    var buttons=Row(assignNow,hire,renew,fire,close);buttons.Dock=DockStyle.Bottom;
                    void Describe()
                    {
                        var s=Current();
                        assignNow.Visible=plan;
                        hire.Visible=s!=null && !s.Hired;
                        renew.Visible=s!=null && s.Hired && (!plan || s.RenewIssue==null);
                        fire.Visible=!plan && s!=null && s.Hired;
                        if(s==null){note.Text="Выберите скаута.";assignNow.Enabled=false;return;}
                        hire.Enabled=s.HireIssue==null;
                        renew.Enabled=s.RenewIssue==null;
                        fire.Enabled=s.FireIssue==null;
                        hire.Text="Нанять за "+s.Price;renew.Text="Продлить за "+s.Price;
                        string details=s.Name+"   ·   "+s.Grade+"   ·   "+s.Specialty+
                            (s.Hired?"   ·   договор до "+Date(s.Until):"   ·   годовой оклад "+s.Price)+
                            "\r\nСтаж "+s.Experience+" г.   ·   Точность "+s.Accuracy+"   ·   Молодёжь "+s.Youth+
                            "   ·   Потенциал "+s.Potential+"   ·   Обычный срок "+s.Days+" дн.";
                        if(plan)
                        {
                            var q=Quote(s);
                            assignNow.Enabled=s.Hired && q.Issue==null;
                            hire.Enabled=!s.Hired && q.HireIssue==null;
                            assignNow.Text=q.Start>day?"В очередь":"Назначить";
                            details+="\r\n"+q.League+"   ·   матчей "+q.Games+"   ·   начало "+Date(q.Start)+
                                "   ·   отчёт к "+Date(q.Due)+"   ·   оплата "+q.Cost+
                                "\r\n"+q.Reason+(own?"   ·   Скаут уточнит потенциал. «Прогноз» показывает навык скаута по шкале до 100.":"   ·   Ориентир ширины общей оценки "+q.Width+" б., прогноза через два сезона "+q.FutureWidth+
                                " б. Точность зависит от наблюдений и состояния игрока.");
                            string block=s.Hired?q.Issue:q.HireIssue??"Сначала наймите скаута. Задание подтверждается отдельно.";
                            if(!String.IsNullOrEmpty(block))details+="\r\n"+block;
                        }
                        else if(!s.Hired)details+="\r\n"+(s.HireIssue??"Свободен для найма.");
                        else details+="\r\n"+(s.RenewIssue??"Доступно продление на год.")+" "+s.FireIssue+
                            "\r\n"+String.Join("   ·   ",state.Sport.Reports.Where(r=>r.Author==s.Name && r.Due>day)
                                .OrderBy(r=>r.Due).Select(r=>r.Name+" к "+Date(r.Due)).DefaultIfEmpty("Нет активных заданий."));
                        note.Text=details;
                    }
                    void Draw()
                    {
                        var visible=staff.Where(s=>!active.Checked || s.Hired)
                            .OrderByDescending(s=>s.Hired)
                            .ThenByDescending(s=>plan?(s.Hired?Quote(s).Issue:Quote(s).HireIssue)==null:s.HireIssue==null)
                            .ThenByDescending(s=>plan?Quote(s).Score:s.Accuracy).ThenBy(s=>s.Name).ToArray();
                        var best=plan?visible.FirstOrDefault(s=>(s.Hired?Quote(s).Issue:Quote(s).HireIssue)==null):null;
                        suggest.Text=best==null?"":(best.Hired?"Рекомендуем · ":"Рекомендуем нанять · ")+best.Name;
                        Fill(grid,visible.Select(s=>{
                            var q=Quote(s);
                            string count=s.Hired?s.Count+"/"+ScoutProfile.QueueLimit36:"—";
                            var item=plan?Item(s,s.Name,s.Specialty,count,Date(q.Start),Date(q.Due),own?s.Potential.ToString():"≈ "+q.Width+" б.",q.Cost):
                                Item(s,s.Name,s.Specialty,s.Experience,s.Accuracy,s.Youth,s.Potential,count,s.Price,s.Hired?Date(s.Until):"—");
                            if(s==best || !plan && s.Hired)item.ForeColor=Mint;
                            return item;
                        }),s=>((GuestStaff36)s).Index.ToString());
                        var chosen=grid.Items.Cast<ListViewItem>().FirstOrDefault(i=>((GuestStaff36)i.Tag).Index==selected);
                        if(chosen!=null){chosen.Selected=true;chosen.Focused=true;chosen.EnsureVisible();}
                        selected=-1;
                        Describe();
                    }
                    f.Controls.Add(grid);f.Controls.Add(top);f.Controls.Add(note);f.Controls.Add(buttons);f.Controls.Add(title);
                    grid.SelectedIndexChanged+=(a,b)=>Describe();
                    mode.SelectedIndexChanged+=(a,b)=>Draw();active.CheckedChanged+=(a,b)=>Draw();
                    f.Shown+=(a,b)=>Draw();
                    if(f.ShowDialog(this)!=DialogResult.OK || order==null)return;
                    if(plan && (order.Kind=="hire" || order.Kind=="scoutRenew"))
                    {
                        // Re-read dates and eligibility after changing the contract.
                        string issue=Submit82(order);
                        bool keepMode=mode.SelectedIndex==1;
                        if(issue==null && Person23(player.Id) is PlayerRow current)
                            Inspect23(current,x=>{if(x.Options36!=null)Office36(current,x,order.Option,keepMode);});
                        return;
                    }
                    Send23(order);
                }
            }
            finally{if(!Busy && !offline && !hotseat && !IsDisposed)poll.Start();}
        }
    }
}
