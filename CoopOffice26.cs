using System;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        readonly FlowLayoutPanel tasks26=Row();

        FavoriteView26 Star26(PlayerRow p)=>State.Sport.Favorites26?.FirstOrDefault(f=>f.Id==p.Id);
        void ToggleStar26(PlayerRow p)=>Act("favorite",p.Id,0,Star26(p)==null);
        void ReadStar26(PlayerRow p)
        {
            var star=Star26(p);
            if(star?.Unread==true)Act("favoriteRead",p.Id,star.Changed);
            else Info("Нет новых изменений по этому игроку.");
        }
        void Options26(PlayerRow p)
        {
            var view=Star26(p);
            if(view==null){Info("Сначала отметьте игрока звездой.");return;}
            var state=State;
            ManagerUi26.Settings(this,p.Name,view,mask=>{
                if(!ValidDesk26(state))return;
                Act("favoriteOptions",p.Id,mask);
            });
        }
        bool ValidDesk26(Overview state)
        {
            if(!Busy && !offline && State?.Club==state.Club && State.League.Room==state.League.Room &&
                State.Next==state.Next && State.League.Version==state.League.Version)return true;
            Info("Данные клуба изменились. Откройте список заново.");
            return false;
        }
        void RenderTasks26(Overview state)
        {
            var all=state.Sport.Agenda26??Array.Empty<AgendaItem26>();
            tasks26.SuspendLayout();
            while(tasks26.Controls.Count>0)tasks26.Controls[0].Dispose();
            tasks26.Controls.Add(Button("Все задачи · "+all.Count(x=>!x.Notice),()=>{
                if(ValidDesk26(state))
                    ManagerUi26.All(this,()=>all,t=>Jump26(state,t));
            },true));
            foreach(var item in all.Take(3))
                tasks26.Controls.Add(Button((item.Notice?"К сведению":item.When)+" · "+item.Title,()=>Jump26(state,item)));
            tasks26.ResumeLayout();
        }
        void ShowStars26()
        {
            find23.Clear();position23.SelectedIndex=0;min23.Value=0;maxAge23.Value=99;
            scope23.SelectedIndex=State.Sport.Favorites26.Any(f=>f.Unread)?9:8;
            Tabs.SelectedTab=scouts23.FindPage26();
        }
        void Jump26(Overview state,AgendaItem26 item)
        {
            if(!ValidDesk26(state))return;
            bool SelectRow(ListView table,Func<object,bool> find)
            {
                var row=table.Items.Cast<ListViewItem>().FirstOrDefault(x=>find(x.Tag));
                if(row==null)return false;
                Tabs.SelectedTab=table.FindPage26();
                row.Selected=true;row.Focused=true;row.EnsureVisible();return true;
            }
            switch(item.Route)
            {
                case "mail":
                    if(!SelectRow(inbox,x=>((Letter)x).Index==item.Mail))ClubMail23();
                    break;
                case "bid":SelectRow(bids,x=>((BidInfo)x).Id==item.Target);break;
                case "lines":Tabs.SelectedTab=lines23.FindPage26();break;
                case "budget":ClubPanel.SelectSection("budget");Tabs.SelectedTab=clubTab23;break;
                case "cap":OpenNhl82(false);break;
                case "draft":OpenDraft84();break;
                case "renew":if(Person23(item.Target) is PlayerRow p)Negotiate23(p,false);break;
                case "report":
                    find23.Clear();position23.SelectedIndex=0;min23.Value=0;maxAge23.Value=99;
                    scope23.SelectedIndex=State.Sport.Reports.Any(r=>r.Player==item.Target &&
                        r.Started>state.League.Day && r.Due==item.Due)?5:1;
                    SelectRow(scouts23,x=>((PlayerRow)x).Id==item.Target);break;
                case "stars":ShowStars26();break;
            }
        }
    }

    internal static class ParentTab26
    {
        internal static TabPage FindPage26(this Control c)
        {
            while(c!=null && !(c is TabPage))c=c.Parent;
            return c as TabPage;
        }
    }
}
