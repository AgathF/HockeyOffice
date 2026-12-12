using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public class ToolPosition { public string Page;public int Slot,X,Y,Order;public bool Hidden; }
    public partial class Career
    {
        public int CardsPercent=48,IceWidthPercent=60;
        public bool BoardFirst,HideIceCards;
        public List<ToolPosition> PageTools=new List<ToolPosition>();
    }
    partial class Office
    {
        readonly HashSet<Button> hiddenPageButtons=new HashSet<Button>();
        static readonly string[] MatchSpeeds={"×5","×10","×25","×100"};
        static readonly int[] MatchIntervals={1000,500,200,50};
        string TabKey(TabPage tab){return "office-"+pages.TabPages.IndexOf(tab);}
        ToolPosition Setting(string page,int slot){
            return game.PageTools.FirstOrDefault(x=>x.Page==page&&x.Slot==slot);
        }
        Button[] PageButtons(TabPage tab){return tab.Controls.OfType<Button>().Where(b=>b!=decline&&b!=counter).ToArray();}
        void ApplyOfficeTools(){
            if(pages==null||game==null)return;
            foreach(TabPage page in pages.TabPages){
                var buttons=PageButtons(page);
                for(int i=0;i<buttons.Length;i++){
                    var b=buttons[i];var config=Setting(TabKey(page),i);
                    if(config!=null&&config.Hidden){b.Visible=false;hiddenPageButtons.Add(b);}
                    else if(hiddenPageButtons.Remove(b))b.Visible=true;
                }
            }
        }
        Rectangle UserBounds(Control c,Rectangle bounds){
            var tab=c.Parent as TabPage;var b=c as Button;
            if(tab==null||b==null||game==null||game.PageTools.Count==0)return bounds;
            var config=Setting(TabKey(tab),Array.IndexOf(PageButtons(tab),b));
            if(config!=null)bounds.Offset(config.X,config.Y);
            return bounds;
        }
        void ConfigurePage(Form owner,string key,Button[] buttons,Action apply,bool match){
            if(!match&&FocusDesk("Настройки страницы"))return;
            if(match){var previous=owner.OwnedForms.FirstOrDefault(x=>x.Text=="Настройки страницы");if(previous!=null){previous.Activate();return;}}
            {
                var f=new Form{Text="Настройки страницы",StartPosition=FormStartPosition.CenterParent,Font=Font,ClientSize=new Size(610,380)};
                var list=new ListBox{Dock=DockStyle.Fill};
                var tools=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=88,AutoScroll=true};
                var layout=new FlowLayoutPanel{Dock=DockStyle.Top,Height=90,Visible=match,AutoScroll=true};
                f.Controls.Add(list);f.Controls.Add(tools);f.Controls.Add(layout);
                Func<int,int> order=i=>{var p=Setting(key,i);return p==null?i:p.Order;};
                int[] slots=null;
                Action<int> refresh=keep=>{
                    slots=Enumerable.Range(0,buttons.Length).OrderBy(order).ToArray();list.Items.Clear();
                    foreach(int i in slots){var p=Setting(key,i);list.Items.Add((p!=null&&p.Hidden?"Скрыта · ":"")+(!string.IsNullOrEmpty(buttons[i].AccessibleName)?buttons[i].AccessibleName:buttons[i].Text));}
                    if(slots.Length>0)list.SelectedIndex=Math.Max(0,Array.IndexOf(slots,keep));
                };
                Func<int,ToolPosition> edit=i=>{var p=Setting(key,i);if(p==null){p=new ToolPosition{Page=key,Slot=i,Order=i};game.PageTools.Add(p);}return p;};
                Action<string,FlowLayoutPanel,Action> add=(caption,bar,act)=>{var b=new Button{Text=caption,AutoSize=true};bar.Controls.Add(b);b.Click+=(s,e)=>act();};
                Action<int,int> move=(dx,dy)=>{
                    if(list.SelectedIndex<0)return;int i=slots[list.SelectedIndex];var p=edit(i);
                    if(match){int j=list.SelectedIndex+dx+dy;if(j<0||j>=slots.Length)return;int old=p.Order;var other=edit(slots[j]);p.Order=other.Order;other.Order=old;}
                    else{var b=buttons[i];Rectangle initial;if(!designBounds.TryGetValue(b,out initial))return;
                        var proposed=initial;
                        proposed.Offset(Math.Max(-initial.X,Math.Min(992-initial.Right,p.X+dx*16)),
                                        Math.Max(-initial.Y,Math.Min(540-initial.Bottom,p.Y+dy*12)));
                        bool occupied=designBounds.Any(pair=>pair.Key.Parent==b.Parent&&pair.Key!=b&&
                            UserBounds(pair.Key,pair.Value).IntersectsWith(proposed));
                        if(occupied){f.Text="Настройки страницы";list.Items[list.SelectedIndex]=b.Text+"   •   место занято";return;}
                        p.X=proposed.X-initial.X;p.Y=proposed.Y-initial.Y;}
                    apply();refresh(i);
                };
                add("←",tools,()=>move(-1,0));add("→",tools,()=>move(1,0));
                if(!match){add("↑",tools,()=>move(0,-1));add("↓",tools,()=>move(0,1));}
                add("Скрыть / показать",tools,()=>{if(list.SelectedIndex<0)return;int i=slots[list.SelectedIndex];var p=edit(i);p.Hidden=!p.Hidden;apply();refresh(i);});
                if(match){
                    add("Карточки ↑",layout,()=>{game.CardsPercent=Math.Min(80,game.CardsPercent+5);apply();});
                    add("Карточки ↓",layout,()=>{game.CardsPercent=Math.Max(20,game.CardsPercent-5);apply();});
                    add("Лёд шире →",layout,()=>{game.IceWidthPercent=Math.Min(85,game.IceWidthPercent+5);apply();});
                    add("Лёд уже ←",layout,()=>{game.IceWidthPercent=Math.Max(25,game.IceWidthPercent-5);apply();});
                    add("Поменять блоки местами",layout,()=>{game.BoardFirst=!game.BoardFirst;apply();});
                    add("Скрыть / показать карточки",layout,()=>{game.HideIceCards=!game.HideIceCards;if(game.HideIceCards)game.HideTacticalBoard=false;apply();});
                    add("Скрыть / показать доску",layout,()=>{game.HideTacticalBoard=!game.HideTacticalBoard;if(game.HideTacticalBoard)game.HideIceCards=false;apply();});
                }
                add("Сбросить",tools,()=>{game.PageTools.RemoveAll(x=>x.Page==key);
                    if(match){game.CardsPercent=48;game.IceWidthPercent=60;game.BoardFirst=game.HideIceCards=game.HideTacticalBoard=false;}apply();refresh(0);});
                add("Готово",tools,()=>f.Close());refresh(0);f.FormClosed+=(s,e)=>{if(busyDesk==null&&!closingDesks&&!IsDisposed&&(!match||key=="test"))Change(()=>"");};
                if(match)f.Show(owner);else ShowDesk(f);
            }
        }
        void MatchPageSettings(Form f,FlowLayoutPanel actions,MatchIceView ice,SplitContainer split,string key,Timer timer,Action paint){
            var originals=actions.Controls.Cast<Control>().ToArray();
            Font gameFont=null;
            EventHandler scale=(sender,args)=>{
                var old=gameFont;
                gameFont=new Font("Segoe UI",10*new[]{.85f,1f,1.25f,1.5f}[Math.Max(0,zoom.SelectedIndex)]);
                ice.Font=gameFont;
                ice.AutoScrollPosition=Point.Empty;ice.Arrange();
                if(old!=null)old.Dispose();
            };
            zoom.SelectedIndexChanged+=scale;scale(null,EventArgs.Empty);
            f.Disposed+=(s,e)=>{zoom.SelectedIndexChanged-=scale;if(gameFont!=null)gameFont.Dispose();};
            var buttons=originals.OfType<Button>().Where(b=>b.Visible || (b.Text!="Сыграть ещё раз" && b.Text!="До конца матча")||key=="test").ToArray();
            Action apply=()=>{
                var sorted=buttons.Select((b,i)=>new{Button=b,Pos=Setting(key,i),Index=i}).OrderBy(x=>x.Pos==null?x.Index:x.Pos.Order).ToArray();
                var sequence=originals.ToArray();int k=0;
                for(int i=0;i<sequence.Length;i++)if(buttons.Contains(sequence[i]))sequence[i]=sorted[k++].Button;
                for(int i=0;i<sequence.Length;i++)actions.Controls.SetChildIndex(sequence[i],i);
                foreach(var item in sorted)item.Button.Visible=item.Pos==null||!item.Pos.Hidden;
                if(split.ClientSize.Width>120){
                    int w=split.ClientSize.Width;
                    int minIce=Math.Min(330,w/2),minReport=Math.Min(175,w/4);
                    split.SplitterDistance=Math.Max(minReport,Math.Min(w-minIce-split.SplitterWidth,w*(100-Math.Max(25,Math.Min(85,game.IceWidthPercent)))/100));
                }
                ice.AutoScrollPosition=Point.Empty;ice.Arrange();
            };
            var settings=new Button{Text="Настройки страницы",AutoSize=true};actions.Controls.Add(settings);
            Action open=()=>{timer.Stop();paint();ConfigurePage(f,key,buttons,apply,true);};
            settings.Click+=(s,e)=>open();
            f.KeyPreview=true;f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;open();}};
            split.SplitterMoving+=(s,e)=>{if(split.Width>400)e.SplitX=Math.Max(Math.Min(175,split.Width/4),Math.Min(e.SplitX,split.Width-Math.Min(330,split.Width/2)-split.SplitterWidth));};
            split.SplitterMoved+=(s,e)=>{if(split.Capture&&split.Width>0)game.IceWidthPercent=Math.Max(25,Math.Min(85,100-(100*split.SplitterDistance/split.Width)));};
            f.Shown+=(s,e)=>apply();f.ResizeEnd+=(s,e)=>apply();
            f.SizeChanged+=(s,e)=>{if(f.Visible&&f.WindowState!=FormWindowState.Minimized)ice.Arrange();};
        }
    }
}
