using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        internal readonly List<Form> Desks=new List<Form>();
        readonly Dictionary<Form,Action> sync=new Dictionary<Form,Action>();
        bool closingDesks,exitAfterDay;
        internal Form busyDesk;
        readonly List<Control> pausedControls=new List<Control>();
        // Keep native title bars available while a single operation owns the career.
        System.Threading.Tasks.Task RunBusyDesk(Form window){
            if(busyDesk!=null)throw new InvalidOperationException("Сначала завершите текущую игровую операцию.");
            busyDesk=window;
            foreach(var form in Desks.Concat(new Form[]{this}))
                foreach(Control child in form.Controls)
                    if(child.Enabled){pausedControls.Add(child);child.Enabled=false;}
            var done=new System.Threading.Tasks.TaskCompletionSource<bool>();
            ShowDesk(window);
            window.FormClosed+=(s,e)=>done.TrySetResult(true);
            return done.Task;
        }
        void FinishBusyDesk(){
            busyDesk=null;
            foreach(var c in pausedControls)if(!c.IsDisposed)c.Enabled=true;
            pausedControls.Clear();
            if(exitAfterDay&&!IsDisposed)BeginInvoke(new Action(Close));
        }
        // Independent top-level windows can sit behind the main office or move to another display.
        internal void ShowDesk(Form window,Action refresh=null){
            if(closingDesks){window.Dispose();return;}
            var screen=Screen.FromControl(this).WorkingArea;
            int offset=28*(Desks.Count%6);
            window.StartPosition=FormStartPosition.Manual;
            window.Size=new Size(Math.Min(screen.Width,window.Width),Math.Min(screen.Height,window.Height));
            window.Location=new Point(Math.Max(screen.Left,Math.Min(screen.Right-window.Width,Left+(Width-window.Width)/2+offset)),
                Math.Max(screen.Top,Math.Min(screen.Bottom-window.Height,Top+(Height-window.Height)/2+offset)));
            Desks.Add(window);
            if(refresh!=null)sync.Add(window,refresh);
            window.FormClosed+=(s,e)=>{Desks.Remove(window);sync.Remove(window);};
            window.Show();
        }
        void CloseDesks(){
            if(closingDesks)return;closingDesks=true;
            try{foreach(var window in Desks.ToArray())if(!window.IsDisposed)window.Close();Desks.Clear();sync.Clear();}
            finally{closingDesks=false;}
        }
        void RefreshDesks(){
            foreach(var pair in sync.ToArray())if(!pair.Key.IsDisposed&&pair.Key.Visible)pair.Value();
        }
        bool FocusDesk(string name){
            var existing=Desks.FirstOrDefault(x=>x.Text==name);
            if(existing==null)return false;
            if(existing.WindowState==FormWindowState.Minimized)existing.WindowState=FormWindowState.Normal;
            existing.Activate();return true;
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            base.OnFormClosing(e);
            if(!e.Cancel&&busyDesk!=null){
                e.Cancel=true;exitAfterDay=true;
                var pending=busyDesk;
                BeginInvoke(new Action(()=>{if(!pending.IsDisposed)pending.Close();}));
                return;
            }
            if(!e.Cancel){
                foreach(var settings in Desks.Where(d=>d.Text=="Настройки страницы").ToArray())settings.Close();
                CloseDesks();
            }
        }
        void MarkSeen(ClubMessage m){
            if(busyDesk!=null||m==null||m.Seen||pages.SelectedTab!=inbox||!Visible||refreshing)return;
            m.Seen=true;
            foreach(ListViewItem item in letters.SelectedItems)
                if(item.Tag==m){item.ForeColor=Color.Black;item.SubItems[3].Text=string.IsNullOrEmpty(m.Resolution)?"Прочитано":"Отвечено";}
            CountUnread();
            try{Saves.Write(game,activeSave);}catch(Exception ex){reply.Text="Ошибка записи отметки • "+ex.Message;}
        }
        void CountUnread(){
            int pending=game.Inbox.Count(m=>!m.Seen);
            inbox.Text=pending==0?"Входящие клуба":"Входящие клуба ("+pending+")";
        }
    }
}
