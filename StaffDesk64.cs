using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One read-only consultation form. It returns a navigation request or a mail reply.
    // The chosen editor will ask for its own confirmation through the normal rules.
    internal sealed class StaffDesk64 : Editor14
    {
        internal StaffOption64 Selected64;
        internal string Route64;
        internal int Reply64=-1;

        internal static string Section(string action)
        {
            switch(action)
            {
                case "budget":return "budget";
                case "projects":return "works";
                case "arena":return "venue";
                case "tickets":return "gate";
                case "commerce":return "store";
                case "sponsors":return "partners";
                default:return null;
            }
        }

        internal StaffDesk64(Font font,StaffPitch64[] pitches,string[] answers,string search=null)
        {
            Text="Совет штаба";
            Font=font;
            BackColor=Color.FromArgb(242,247,252);
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(650,460);
            var area=Screen.PrimaryScreen.WorkingArea;
            Size=new Size(Math.Min(845,area.Width),Math.Min(653,area.Height));
            var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Padding=new Padding(16)};
            Controls.Add(grid);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int n in new[]{40,-62,38,-38,50,answers.Length>0?52:0,26})
                grid.RowStyles.Add(n<0?new RowStyle(SizeType.Percent,-n):new RowStyle(SizeType.Absolute,n));
            var heading=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
            var choices=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
            TextBox Note()=>new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White,ForeColor=Color.FromArgb(20,54,86),Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle};
            var context=Note();var details=Note();
            var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
            var replies=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
            grid.Controls.Add(heading,0,0); grid.Controls.Add(context,0,1);
            grid.Controls.Add(choices,0,2); grid.Controls.Add(details,0,3);
            grid.Controls.Add(actions,0,4);grid.Controls.Add(replies,0,5);
            grid.Controls.Add(new Label{Text="Открытие раздела и ответ штабу не меняют состав или бюджет.",
                Dock=DockStyle.Fill,ForeColor=Color.FromArgb(62,88,111),AutoEllipsis=true},0,6);
            Button Link(FlowLayoutPanel row,string title,Action click,bool primary=false)
            {
                var b=new Button{Text=title,AutoSize=true,Height=35,FlatStyle=FlatStyle.Flat,
                    Padding=new Padding(8,3,8,3),BackColor=primary?Color.FromArgb(15,86,127):Color.White,
                    ForeColor=primary?Color.White:Color.FromArgb(18,68,99)};
                b.Click+=(s,e)=>{click();Accept14();};
                row.Controls.Add(b);return b;
            }
            if(search!=null)Link(actions,search,()=>Route64="search428",true);
            var open=Link(actions,"Открыть вариант",()=>Route64=Selected64.Action,true);
            var player=Link(actions,"Профиль",()=>Route64="player");
            var scout=Link(actions,"Назначить скаута",()=>Route64="scout");
            var lines=Link(actions,"Проверить звенья",()=>Route64="lines");
            foreach(string answer in answers)Link(replies,answer,()=>Reply64=Array.IndexOf(answers,answer));
            StaffPitch64 Topic()=>pitches[heading.SelectedIndex];
            choices.SelectedIndexChanged+=(s,e)=>{
                if(choices.SelectedIndex<0)return;
                Selected64=Topic().Options[choices.SelectedIndex];
                details.Text=Selected64.Detail;
                player.Visible=!string.IsNullOrEmpty(Selected64.PlayerId) && Selected64.Action!="player";
                scout.Visible=Selected64.Scout && Selected64.Action!="scout";
                lines.Visible=Topic().Author!="finance" && Selected64.Action!="lines";
                open.Text=Selected64.Action=="pp" || Selected64.Action=="pk"?"Спецбригады":
                    Selected64.Action=="deal" || Selected64.Action=="renew"?"К переговорам":
                    Selected64.Action=="scout"?"Выбрать скаута":Selected64.Action=="lines"?"Открыть звенья":
                    Selected64.Action=="budget"?"Проверить бюджет":"Открыть вариант";
            };
            heading.SelectedIndexChanged+=(s,e)=>{
                if(heading.SelectedIndex<0)return;
                context.Text=Topic().Body;
                choices.Items.Clear();
                foreach(var option in Topic().Options.Take(3))choices.Items.Add(option.Label);
                choices.SelectedIndex=0;
            };
            foreach(var p in pitches)heading.Items.Add(p.From+"   /   "+p.Subject);
            heading.SelectedIndex=0;
        }
    }

    internal partial class Office
    {
        void Consult64(ClubMessage m)
        {
            var key=m==null?"desk":Projection.LetterKey23(m,game.Inbox.IndexOf(m));
            var response64=Decision231.Estimate(game,Order.Local(game,"brief64",key));
            if(!response64.Result.Ok || response64.Briefs64.Length==0)
            {
                Desk14.Note(this,response64.Result.Ok?"У работающих специалистов нет срочных предложений. Для поиска кандидата откройте «Подбор».":response64.Result.Text,"Совет штаба");return;
            }
            var job=game.Linked428(m);
            var search=job!=null || game.Request428(m)!=null?SearchJob428.ActionText(job,game.Day):null;
            var f=new StaffDesk64(Font,response64.Briefs64,m==null?Array.Empty<string>():Projection.Replies23(m),search);
            var current=Current14(()=>m==null || game.Inbox.Contains(m));
            f.Accepted14=()=>{
                if(!current()){Desk14.Note(f,Stale14);return;}
                if(f.Reply64>=0)
                {
                    if(!Writable14())return;
                    Decide231(Order.Local(game,"reply",key).With(f.Reply64));
                    f.Close();
                }
                else if(f.Route64=="search428")OpenSearch428(m);
                else OpenStaffOption64(f.Selected64,f.Route64);
            };
            ShowDesk(f);
        }
        internal void OpenStaffOption64(StaffOption64 option,string action)
        {
            string section=StaffDesk64.Section(action);
            if(section!=null){OpenClub232(section);return;}
            var p=game.ScoutTarget36(option.PlayerId);
            if(option.PlayerId!=null && p==null){Desk14.Note(this,"Игрок больше недоступен.");return;}
            switch(action)
            {
                case "pp":case "pk": ViewBrigades();break;
                case "lines":pages.SelectedTab=tactics;if(p!=null)FocusRow42(lines,p.Id);break;
                case "goalie": if(p!=null)FocusRoster42(p);else pages.SelectedTab=squad28;break;
                case "training":if(p!=null)OpenAttributes(p);else pages.SelectedTab=pages.TabPages.Cast<TabPage>().FirstOrDefault(x=>x.Text=="Тренировки")??tactics;break;
                case "reserve":if(p!=null && game.Reserve82.Contains(p))CapForPlayer36(p);else OpenFarm(1,p?.Id);break;
                case "youth":OpenAcademy41(p?.Id);break;
                case "deal":OpenNegotiation36(p);break;
                case "scout":if(p!=null)OpenScoutPickerV2(p);break;
                case "renew":if(p?.Team==game.Club)RenewalDesk64(p,option.Years);break;
                case "player":if(p!=null)OpenProfile(p);break;
                case "market":ConsultHead();break;
            }
        }
    }

    internal sealed partial class CoopDesk
    {
        void Consult64(Letter letter64)
        {
            if(Busy || offline || State==null)return;
            Preview231(Order.Make(State,"brief64",letter64?.Key23??"desk"));
        }

        void Present64(Order o,Response r)
        {
            if(IsDisposed || offline || State==null || State.Club!=o.Club || State.League.Day!=o.Day)return;
            if(r.Briefs64==null || r.Briefs64.Length==0){Info("У работающих специалистов нет новых рекомендаций.");return;}
            var mail=State.Mail.FirstOrDefault(x=>x.Key23==o.Target);
            if(o.Target!="desk" && mail==null){Info("Обновите входящие.",true);return;}
            poll.Stop();
            try
            {
                var search=State.Sport?.Department9?.Search?.ActionText(mail);
                using(var f=new StaffDesk64(Font,r.Briefs64,mail?.Choices??Array.Empty<string>(),search))
                {
                    if(f.ShowDialog(this)!=DialogResult.OK)return;
                    if(f.Reply64>=0){Act("reply",o.Target,f.Reply64);return;}
                    if(f.Route64=="search428"){Search428(mail);return;}
                    OpenStaffOption64(f.Selected64,f.Route64);
                }
            }
            finally{if(!Busy && !IsDisposed && !offline && !hotseat)poll.Start();}
        }

        internal void OpenStaffOption64(StaffOption64 option,string action)
        {
            string section=StaffDesk64.Section(action);
            if(section!=null){ClubPanel.SelectSection(section);Tabs.SelectedTab=clubTab23;return;}
            var p=Person23(option.PlayerId)??State.Sport.Reserve.Select(x=>x.Person).FirstOrDefault(x=>x.Id==option.PlayerId);
            if(option.PlayerId!=null && p==null){Info("Обновите состав. Игрок недоступен.",true);return;}
            void SelectList(ListView list)
            {
                Tabs.SelectedTab=Tabs.TabPages.Cast<TabPage>().First(tab=>tab.Contains(list));
                var row=list.Items.Cast<ListViewItem>().FirstOrDefault(i=>(i.Tag as PlayerRow)?.Id==p?.Id);
                if(row!=null){list.SelectedItems.Clear();row.Selected=row.Focused=true;row.EnsureVisible();}
            }
            switch(action)
            {
                case "pp":case "pk":Units23();break;
                case "lines":SelectList(lines23);break;
                case "goalie":filter.SelectedIndex=0;search.Text="";SelectList(roster);break;
                case "training":if(p!=null)Compare23(p);else Tabs.SelectedIndex=2;break;
                case "reserve":case "youth":
                    if(Nhl82.Is(State.Club))OpenNhl82(false,p?.Id);
                    else{pool23.SelectedIndex=action=="youth"?2:0;SelectList(reserve23);}break;
                case "scout":if(p!=null)Scout23(p);break;
                case "deal":case "renew":
                    if(p==null)return;
                    if(p.Team!=State.Club && p.International36)Market82(p);
                    else if(p.Team>=0 && p.Team!=State.Club && (p.Rights24 || State.Leagues24?.Lower.Contains(p.Team)==true ||
                        State.Leagues24?.Lower.Contains(State.Club)==true))LeagueDialog24(p);
                    else if(Nhl82.Is(p.Team) && p.Team!=State.Club)OpenNhl82(true,p.Id);
                    else Negotiate64(p,false,option.Years);
                    break;
                case "player":if(p!=null)Inspect23(p);break;
                case "market":filter.SelectedIndex=3;search.Text="";Tabs.SelectedIndex=0;break;
            }
        }
    }
}
