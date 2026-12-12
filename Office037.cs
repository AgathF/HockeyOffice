using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        readonly Dictionary<float,Font> linkFonts=new Dictionary<float,Font>();
        Font LinkFont(Font font){
            Font result;
            if(!linkFonts.TryGetValue(font.SizeInPoints,out result))linkFonts[font.SizeInPoints]=result=new Font(font,FontStyle.Underline);
            return result;
        }
        void FinancialOpinion(){
            var p=Selected;
            if(p==null){reply.Text="Сначала выберите хоккеиста.";return;}
            if(game.ActiveFinancier()==null){
                reply.Text="Финансовый советник пока не нанят. Выберите его на рынке штаба.";
                OpenStaffMarket(5);return;
            }
            var dlg=new Form{Text="Совет финансиста · "+p.Name,Font=Font,ClientSize=new Size(500,290),StartPosition=FormStartPosition.CenterParent};
            var note=new TextBox{Multiline=true,ReadOnly=true,TabStop=false,BackColor=Color.White,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
            var link=new LinkLabel{Text=p.Name,Dock=DockStyle.Top,Height=34,TextAlign=ContentAlignment.MiddleLeft};
            link.LinkClicked+=(s,e)=>OpenProfile(p,dlg);
            dlg.Controls.Add(note);dlg.Controls.Add(link);
            int length=(int)years.Value,task=role.SelectedIndex,bonus=(int)signing.Value;
            Action draw=()=>{note.Text=game.BudgetOpinion(p,length,task,bonus);note.Select(0,0);};draw();ShowDesk(dlg,draw);
        }
        void OpenCounter(ClubMessage msg){
            if(msg==null||!string.IsNullOrEmpty(msg.Resolution))return;
            int seller=Array.IndexOf(Hockey.Clubs,msg.Sender);if(seller<0)return;
            var ours=game.Players.Where(x=>x.Team==game.Club&&!x.Retired).OrderBy(x=>x.Name).ToArray();
            var theirs=game.Players.Where(x=>x.Team==seller&&!x.Retired).OrderBy(x=>x.Name).ToArray();
            int a=Array.FindIndex(ours,x=>x.Id==msg.PlayerId),b=Array.FindIndex(theirs,x=>x.Id==msg.OfferedId);
            if(a<0||b<0||game.Day>msg.Day+5){Change(()=>game.CounterTrade(msg,null,null,0));return;}
            var d=new Form{Text="Контрпредложение · "+msg.Sender,Font=Font,ClientSize=new Size(565,350),StartPosition=FormStartPosition.CenterParent};
            Func<Player,string> name=p=>p.Name+" · "+p.Position+" · "+p.Wage+" млн ₽";
            var give=Choice(ours.Select(name).ToArray());var get=Choice(theirs.Select(name).ToArray());
            LabelAt(d,"Отдаём",14,12,100,26);Place(d,give,119,12,426,32);give.SelectedIndex=a;
            LabelAt(d,"Получаем",14,55,102,26);Place(d,get,119,55,426,32);get.SelectedIndex=b;
            var payer=Choice(new[]{"Доплачиваем мы","Доплачивает соперник"});Place(d,payer,14,100,245,32);
            var amount=Number(0,Math.Max(0,Math.Max(game.Cash[game.Club],game.Cash[seller])));Place(d,amount,273,100,125,32);
            LabelAt(d,"млн ₽",408,101,110,28);
            var preview=new LinkLabel();PlaceLinkedText(d,preview,14,144,530,48);
            Action redraw=()=>SetLinkedText(preview,"Сравнить · "+ours[give.SelectedIndex].Name+"  /  "+theirs[get.SelectedIndex].Name);
            give.SelectedIndexChanged+=(s,e)=>redraw();get.SelectedIndexChanged+=(s,e)=>redraw();redraw();
            var note=LabelAt(d,"Можно изменить обе стороны и доплату. До согласования исходное предложение остаётся в силе.",14,197,527,81);
            var send=ActionAt(d,"Отправить контрпредложение",14,292,330,(s,e)=>{});
            send.Click+=(s,e)=>{
                note.Text=Change(()=>game.CounterTrade(msg,theirs[get.SelectedIndex],ours[give.SelectedIndex],(payer.SelectedIndex==0?1:-1)*(int)amount.Value));
                if(!string.IsNullOrEmpty(msg.Resolution))send.Enabled=false;
            };
            ShowDesk(d,()=>{if(!string.IsNullOrEmpty(msg.Resolution)){note.Text=msg.Resolution;send.Enabled=false;}});
        }
        sealed class AwardNotice : Form{
            protected override bool ShowWithoutActivation {get{return true;}}
        }
        readonly Queue<int> notifications=new Queue<int>();
        AwardNotice notice;
        Career noticeOwner;
        void DisposeNotifications(){
            notifications.Clear();
            if(notice!=null)notice.Close();
            foreach(var font in linkFonts.Values)font.Dispose();
            linkFonts.Clear();
        }
        void EnqueueAward(int id){
            if(IsDisposed||Disposing||!IsHandleCreated)return;
            notifications.Enqueue(id);
            if(notice==null)DisplayAward();
        }
        void DisplayAward(){
            if(notice!=null||notifications.Count==0||IsDisposed||Disposing)return;
            int id=notifications.Dequeue();var award=Career.Awards[id-1];
            var toast=notice=new AwardNotice{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,
                BackColor=Color.FromArgb(14,46,68),ClientSize=new Size(408,113),Font=Font};
            var images=MedalArt.Sheets();Image badge;
            try{badge=MedalArt.Icon(id,award[3],true,images);}
            finally{foreach(var img in images)if(img!=null)img.Dispose();}
            var face=new PictureBox{Location=new Point(9,14),Size=new Size(84,84),Image=badge,SizeMode=PictureBoxSizeMode.Zoom};
            var title=new Label{Text="ДОСТИЖЕНИЕ ПОЛУЧЕНО",AutoEllipsis=true,ForeColor=Color.Gold,Bounds=new Rectangle(101,12,298,23)};
            var text=new Label{Text=award[1],ForeColor=Color.White,AutoEllipsis=true,Bounds=new Rectangle(101,37,295,68)};
            toast.Controls.AddRange(new Control[]{face,title,text});
            Form owner=Form.ActiveForm;
            if(owner==null || owner.IsDisposed || !owner.Visible || owner is AwardNotice)owner=this;
            var area=Screen.FromControl(owner).WorkingArea;
            toast.Location=new Point(Math.Max(area.Left,Math.Min(owner.Right,area.Right)-toast.Width-16),Math.Max(area.Top,Math.Min(owner.Bottom,area.Bottom)-toast.Height-18));
            var duration=new Timer{Interval=3900};
            duration.Tick+=(s,e)=>toast.Close();toast.Click+=(s,e)=>toast.Close();
            foreach(Control c in toast.Controls)c.Click+=(s,e)=>toast.Close();
            toast.FormClosed+=(s,e)=>{duration.Dispose();badge.Dispose();notice=null;
                if(notifications.Count>0 && IsHandleCreated&&!Disposing)BeginInvoke((Action)DisplayAward);};
            toast.Show(this);duration.Start();
        }
    }
}
