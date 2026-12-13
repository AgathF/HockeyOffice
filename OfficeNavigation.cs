using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office : IMessageFilter
    {
        TabControl pages;
        readonly List<TabPage> visits=new List<TabPage>();
        int visit=-1;bool jumping;
        Button back,forward,scoutOffer,shortOffer;
        void InitNavigation(TabControl tabs,Panel bar){
            pages=tabs;
            back=ActionAt(bar,"←",6,18,38,(s,e)=>Navigate(-1));
            forward=ActionAt(bar,"→",47,18,38,(s,e)=>Navigate(1));
            back.AccessibleName="Назад";forward.AccessibleName="Вперёд";
            pages.SelectedIndexChanged+=(s,e)=>RecordVisit();
            RecordVisit();Application.AddMessageFilter(this);
        }
        void RecordVisit(){
            if(!jumping && pages.SelectedTab!=null && (visit<0||visits[visit]!=pages.SelectedTab)){
                visits.RemoveRange(visit+1,visits.Count-visit-1);visits.Add(pages.SelectedTab);visit++;
            }
            back.Enabled=visit>0;forward.Enabled=visit>=0&&visit+1<visits.Count;
        }
        void ResetVisits(){if(pages!=null){visits.Clear();visit=-1;RecordVisit();}}
        void Navigate(int move){
            int next=visit+move;if(next<0||next>=visits.Count)return;
            jumping=true;try{visit=next;pages.SelectedTab=visits[visit];}finally{jumping=false;}RecordVisit();
        }
        public bool PreFilterMessage(ref Message msg){
            if(busyDesk!=null||Form.ActiveForm!=this || pages==null)return false;
            if(msg.Msg==0x020B||msg.Msg==0x020C){
                int button=(int)((msg.WParam.ToInt64()>>16)&0xffff);
                if(button==1||button==2){if(msg.Msg==0x020C)Navigate(button==1?-1:1);return true;}
            }
            if(msg.Msg==0x0319){
                int cmd=(int)((msg.LParam.ToInt64()>>16)&0xfff);
                if(cmd==1||cmd==2){Navigate(cmd==1?-1:1);return true;}
            }
            return false;
        }
        protected override void WndProc(ref Message msg){
            if(busyDesk==null && msg.Msg==0x0319 && pages!=null && Form.ActiveForm==this){
                int cmd=(int)((msg.LParam.ToInt64()>>16)&0xfff);
                if(cmd==1||cmd==2){Navigate(cmd==1?-1:1);msg.Result=new IntPtr(1);return;}
            }
            base.WndProc(ref msg);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keys){
            if(busyDesk!=null)return base.ProcessCmdKey(ref msg,keys);
            if(keys==(Keys.Alt|Keys.Left)||keys==Keys.BrowserBack){Navigate(-1);return true;}
            if(keys==(Keys.Alt|Keys.Right)||keys==Keys.BrowserForward){Navigate(1);return true;}
            if(keys==Keys.Escape && pages!=null){OpenCareerMenu();return true;}
            Control focus=FromHandle(msg.HWnd);
            if(pages!=null && !(focus is TextBoxBase) && !(focus is NumericUpDown) && !(focus!=null && focus.Parent is NumericUpDown)){
                int key=(int)keys;
                int digit=key>=(int)Keys.D0&&key<=(int)Keys.D9?key-(int)Keys.D0:
                    key>=(int)Keys.NumPad0&&key<=(int)Keys.NumPad9?key-(int)Keys.NumPad0:-1;
                if(digit>=0){int index=(digit+9)%10;if(index<pages.TabCount){pages.SelectedIndex=index;return true;}}
            }
            return base.ProcessCmdKey(ref msg,keys);
        }
        void ApproachPlayer(Player p){
            if(p==null||p.Team==game.Club)return;
            ResetMarket();pages.SelectedTab=pages.TabPages[1];
            foreach(ListViewItem row in players.Items)row.Selected=(row.Tag as Player)==p;
            if(players.SelectedItems.Count>0)players.SelectedItems[0].EnsureVisible();Defaults();Details();wage.Focus();
        }
        void OpenScoutMarket(){
            {
                var dlg=new Form{Text="Свободные скауты",ClientSize=new Size(700,340),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var list=new SortableTable{Dock=DockStyle.Fill};SetupTable(list);
                list.Columns.Add("Скаут",225);list.Columns.Add("Дни",70);list.Columns.Add("Интервал оценки",145);list.Columns.Add("За 30 дней, млн ₽",165);
                var sign=new Button{Dock=DockStyle.Bottom,Height=38,Text="Нанять на 30 дней"};
                var note=new Label{Dock=DockStyle.Bottom,Height=36,Padding=new Padding(5)};
                Action fill=()=>{list.Items.Clear();
                    foreach(var scout in ScoutProfile.Market.Where(x=>game.EmployedThrough(x)<=game.Day))
                        list.Items.Add(new ListViewItem(new[]{scout.Name,scout.Days.ToString(),scout.Span.ToString(),scout.Price.ToString()}){Tag=scout});
                    if(list.Items.Count>0)list.Items[0].Selected=true;else note.Text="Все доступные скауты работают в клубе.";
                    sign.Enabled=list.SelectedItems.Count>0&&game.Cash[game.Club]>=((ScoutProfile)list.SelectedItems[0].Tag).Price;
                };
                list.SelectedIndexChanged+=(s,e)=>sign.Enabled=list.SelectedItems.Count>0 && game.Cash[game.Club]>=((ScoutProfile)list.SelectedItems[0].Tag).Price;
                sign.Click+=(s,e)=>{if(list.SelectedItems.Count==0)return;var x=(ScoutProfile)list.SelectedItems[0].Tag;
                    note.Text=Change(()=>game.Hire(x));specialists.SelectedItem=x;fill();};
                dlg.Controls.Add(list);dlg.Controls.Add(note);dlg.Controls.Add(sign);fill();dlg.Shown+=(s,e)=>{if(list.Items.Count>0 && list.SelectedItems.Count==0)list.Items[0].Selected=true;};ShowDesk(dlg,fill);
            }
        }
        void RefreshEmployed(){
            var old=CurrentScout;var employed=ScoutProfile.Market.Where(x=>game.EmployedThrough(x)>game.Day).ToArray();
            specialists.Items.Clear();specialists.Items.AddRange(employed);
            specialists.SelectedItem=employed.Contains(old)?old:employed.OrderBy(x=>game.Working(x)!=null).ThenBy(x=>x.Span).FirstOrDefault();
        }
    }
}
