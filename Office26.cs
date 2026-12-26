using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal static class ManagerUi26
    {
        internal static string StarText(bool starred)=>starred?"★ Снять звезду":"☆ В избранное";

        internal static void Settings(Form owner,string player,FavoriteView26 star,Action<int> commit)
        {
            var f=new Form{Name="Alerts26"};
            Style(f,"Уведомления · "+player,510,385);
            var col=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,
                WrapContents=false,Padding=new Padding(16,10,10,12)};
            f.Controls.Add(col);
            col.Controls.Add(Label(player,13,true));
            col.Controls.Add(Label("Что включать в ежедневную сводку"));
            var boxes=Alerts26.Names.Select((name,i)=>new CheckBox{Text=name,AutoSize=true,
                Padding=new Padding(4,2,4,2),Checked=(star.Mask & (1<<i))!=0}).ToArray();
            col.Controls.AddRange(boxes);
            var save=Button("Сохранить",()=>{
                int mask=boxes.Select((b,i)=>b.Checked?1<<i:0).Sum();
                f.Close();
                if(mask!=star.Mask)commit(mask);
            },true);
            var cancel=Button("Отмена",()=>f.Close());
            col.Controls.Add(Row(save,cancel));
            f.AcceptButton=save;f.CancelButton=cancel;
            Desk14.Open(owner,f);
        }

        internal static void All(Form owner,Func<AgendaItem26[]> get,Action<AgendaItem26> open)
        {
            var f=new Form{Name="Agenda26"};
            Style(f,"Задачи менеджера",822,456);
            var rows=new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,
                Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle,ForeColor=Ink};
            rows.Columns.Add("Срок",126);
            rows.Columns.Add("Задача или событие",430);
            rows.Columns.Add("Перейти",195);
            AgendaItem26 Current()=>rows.SelectedItems.Count==0?null:rows.SelectedItems[0].Tag as AgendaItem26;
            var detail=TextArea();
            detail.Dock=DockStyle.Bottom;detail.Height=f.Font.Height*4;
            var head=Label("",12,true);
            var action=Button("Открыть",()=>{
                if(Current() is AgendaItem26 item){f.Close();open(item);}
            },true);
            var footer=Row(action,Button("Вернуться",()=>f.Close()));
            footer.Dock=DockStyle.Bottom;
            f.Controls.Add(rows);f.Controls.Add(detail);f.Controls.Add(footer);f.Controls.Add(Row(head));
            void SelectItem()
            {
                var item=Current();
                action.Enabled=item!=null;
                action.Text=item?.Button??"Открыть";
                detail.Text=item?.Detail??"Сейчас нет дел, требующих решения.";
            }
            rows.SelectedIndexChanged+=(s,e)=>SelectItem();
            rows.DoubleClick+=(s,e)=>action.PerformClick();
            f.AcceptButton=action;
            void FillTasks()
            {
                var items=get();
                head.Text="Требуют решения · "+items.Count(x=>!x.Notice)+"       К сведению · "+items.Count(x=>x.Notice);
                var old=Current();
                rows.BeginUpdate();
                rows.Items.Clear();rows.Groups.Clear();
                var groups=new[]{rows.Groups.Add("tasks","Требуют решения"),rows.Groups.Add("news","К сведению")};
                foreach(var t in items)
                {
                    var row=new ListViewItem(new[]{t.When,t.Title,t.Button}){Tag=t};
                    row.Group=groups[t.Notice?1:0];
                    row.ForeColor=t.Today && !t.Notice?Color.Sienna:t.Notice?Mint:Ink;
                    rows.Items.Add(row);
                    if(old!=null && old.Route==t.Route && old.Target==t.Target && old.Mail==t.Mail)row.Selected=true;
                }
                if(rows.Items.Count>0 && rows.SelectedItems.Count==0)rows.Items[0].Selected=true;
                rows.EndUpdate();
                SelectItem();
            }
            f.Shown+=(s,e)=>FillTasks();
            Desk14.Open(owner,f,FillTasks);
        }
    }

    internal partial class Office
    {
        readonly Button[] tasks26=new Button[3];
        Button all26,star26,options26,read26;
        Label empty26,interestTitle26,searchTitle26;
        Button report26;

        void BuildTasks26(TabPage home)
        {
            empty26=LabelAt(home,"На сегодня срочных дел нет.",16,52,715,42);
            empty26.TextAlign=ContentAlignment.MiddleLeft;
            for(int i=0;i<tasks26.Length;i++)
            {
                var b=ActionAt(home,"",16+248*i,51,240,(s,e)=>{
                    if(((Button)s).Tag is AgendaItem26 item)Jump26(item);
                });
                b.Height=45;
                b.TextAlign=ContentAlignment.MiddleCenter;
                b.UseMnemonic=false;
                // Draw the two lines independently. WinForms flat buttons drop line two on compact layouts.
                b.Paint+=(s,e)=>{
                    if(!(b.Tag is AgendaItem26 item))return;
                    int h=b.ClientSize.Height/2;
                    var flags=TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.HorizontalCenter|
                        TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
                    TextRenderer.DrawText(e.Graphics,item.When,b.Font,new Rectangle(4,1,b.Width-8,h),b.ForeColor,flags);
                    TextRenderer.DrawText(e.Graphics,item.Title,b.Font,new Rectangle(4,h-1,b.Width-8,h),b.ForeColor,flags);
                };
                tasks26[i]=b;
            }
            all26=ActionAt(home,"Все задачи",765,51,197,(s,e)=>{
                if(!Running14 && !FocusDesk("Задачи менеджера  ·  HockeyOffice"))
                    ManagerUi26.All(this,game.Agenda26,Jump26);
            });
            all26.Height=45;
        }

        void FitTasks26()
        {
            // Keep the four shortcuts in reach even with a horizontally scrollable page.
            int available=viewport.ClientSize.Width-pages.Left-2*tasks26[0].Left-14;
            if(available>=all26.Right || available<560)return;
            int width=available/4;
            int start=tasks26[0].Left;
            int i=0;
            foreach(var b in tasks26.Concat(new[]{all26}))
            {
                b.Left=start+i++*width;
                b.Width=width-5;
            }
        }

        void RefreshTasks26()
        {
            var all=game.Agenda26();
            int count=all.Count(t=>!t.Notice);
            all26.Text=count>0?"Все задачи · "+count:"Все задачи";
            empty26.Visible=all.Length==0;
            for(int i=0;i<3;i++)
            {
                var b=tasks26[i];
                var t=all.ElementAtOrDefault(i);
                b.Tag=t;
                b.Visible=t!=null;
                if(t==null)continue;
                b.AccessibleName=t.When+" · "+t.Title;
                b.Invalidate();
                b.AccessibleDescription=t.Detail;
                b.BackColor=t.Notice?ClubUi.Paper:t.Today?Color.FromArgb(153,68,17):ClubUi.Mint;
                b.ForeColor=t.Notice?ClubUi.Ink:Color.White;
            }
        }

        void Jump26(AgendaItem26 t)
        {
            if(Running14)return;
            switch(t.Route)
            {
                case "mail":
                    var message=game.Inbox.ElementAtOrDefault(t.Mail);
                    if(message==null)return;
                    mailCategory.SelectedIndex=0;
                    var row=letters.Items.Cast<ListViewItem>().FirstOrDefault(x=>x.Tag==message);
                    if(row==null)return;
                    row.Selected=true;row.Focused=true;
                    pages.SelectedTab=inbox;
                    row.EnsureVisible();ShowLetter();break;
                case "lines":pages.SelectedTab=tactics;break;
                case "budget":section=8;pages.SelectedTab=economyPage;RenderEconomy();break;
                case "cap":OpenCap82();break;
                case "draft":OpenDraft84();break;
                case "renew":
                    var p=game.ScoutTarget36(t.Target);
                    if(p!=null && p.Team==game.Club)OpenRenewal41(p);
                    break;
                case "report":
                    int index=game.Reports.Any(r=>r.PlayerId==t.Target && r.ReadyDay==t.Due && r.StartedDay>game.Day)?2:1;
                    OpenScoutTab36(index);
                    var hub=Desks.FirstOrDefault(d=>d.Name=="ScoutHubV2");
                    var list=hub?.Controls.OfType<TabControl>().Single().SelectedTab.Controls.OfType<ListView>().Single();
                    var job=list?.Items.Cast<ListViewItem>().FirstOrDefault(x=>(x.Tag as Player)?.Id==t.Target);
                    if(job!=null){job.Selected=true;job.Focused=true;job.EnsureVisible();}
                    break;
                case "stars":ShowStars26();break;
            }
        }

        void ShowStars26()
        {
            nameFilter.Clear();
            shortlistMode.SelectedIndex=game.Favorites26.Any(x=>x.Unread)?3:2;
            pages.SelectedTab=recruiting;
        }

        void Star26(Player p)
        {
            if(p!=null && game.ScoutTarget36(p.Id)==p)
                Decide231(NewOrder231("favorite",p,confirm:game.Star26(p.Id)==null));
        }

        void FitStars26()
        {
            int left=shortlist.Left;
            int width=viewport.ClientSize.Width-pages.Left-2*left-16;
            int h=shortlist.Font.Height;
            bool narrow=width<reportBody.Right-left;
            bool compact=narrow && width<43*h;
            interestTitle26.Text=compact?"Интересы":"Интересы и отчёты";
            searchTitle26.Text=compact?"Поиск":"Поиск по имени";
            report26.Text=compact?"Отчёт / задание":"Отчёт или наблюдение";
            if(!narrow)return;
            width=Math.Max(width,h*32);
            int gap=Math.Max(6,h/3);
            int right=left+width;
            void Span(Control c,int from,int to){c.Left=from;c.Width=to-from;}
            int title=compact?8*h:13*h;
            Span(interestTitle26,left,left+title);
            int button=(width-title)/3;
            Span(star26,left+title+gap,left+title+button);
            Span(options26,star26.Right+gap,star26.Right+button);
            Span(read26,options26.Right+gap,right);
            Span(shortlistMode,left,left+width/4);
            Span(searchTitle26,shortlistMode.Right+gap,shortlistMode.Right+gap+(compact?3:7)*h);
            Span(report26,right-width/4,right);
            Span(nameFilter,searchTitle26.Right+gap,report26.Left-gap);
            Span(shortlist,left,left+width*56/100);
            Span(reportBody,shortlist.Right+gap,right);
            Span(shortlistNote,left,right);
        }

        void BuildStars26()
        {
            star26=ActionAt(recruiting,"☆ В избранное",346,14,174,(s,e)=>Star26(ShortlistPlayer));
            options26=ActionAt(recruiting,"Уведомления…",532,14,204,(s,e)=>{
                var p=ShortlistPlayer;
                var star=game.Star26(p?.Id);
                if(star==null)return;
                var view=game.FavoriteView26(star);
                var order=NewOrder231("favoriteOptions",p);
                ManagerUi26.Settings(this,p.Name,view,mask=>{
                    if(game.Star26(p.Id)!=star || view.Mask!=star.Mask || game.Day!=order.Day)
                        Desk14.Note(this,Stale14);
                    else Decide231(order.With(mask));
                });
            });
            read26=ActionAt(recruiting,"Прочитано",749,14,192,(s,e)=>{
                var p=ShortlistPlayer;
                var star=game.Star26(p?.Id);
                if(star?.Unread==true)Decide231(NewOrder231("favoriteRead",p,star.Changed));
            });
            shortlist.MouseClick+=(s,e)=>{
                if(e.Button!=MouseButtons.Left)return;
                var hit=shortlist.HitTest(e.Location);
                if(hit.Item?.Tag is Player p && hit.SubItem==hit.Item.SubItems[3])Star26(p);
            };
        }

        string StarDetails26(Player p)
        {
            var star=game.Star26(p?.Id);
            star26.Enabled=p!=null && (star!=null || shortlistAssign.Enabled);
            star26.Text=ManagerUi26.StarText(star!=null);
            options26.Enabled=star!=null;
            read26.Enabled=star?.Unread==true;
            if(p==null)return "";
            string title=p.Name+" · "+p.Position+" · "+game.Rating36(p)+"\r\n"+game.ClubNameV2(p);
            if(star==null)return title;
            var view=game.FavoriteView26(star);
            if(view==null)return title;
            return title+(view.Last==null?"":"\r\n"+(view.Unread?"Новое · ":"")+view.Last)+"\r\n\r\n"+view.Info;
        }
    }
}
