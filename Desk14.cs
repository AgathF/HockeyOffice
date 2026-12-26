using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Shared controls keep their synchronous contract when hosted by a network room.
    // In a solo career Office.Desks is the only window registry.
    internal static class Desk14
    {
        internal static Office Host(IWin32Window owner)
        {
            var form=(owner as Control)?.FindForm();
            return form as Office ?? Application.OpenForms.OfType<Office>().FirstOrDefault(o=>o.Desks.Contains(form));
        }

        internal static void Open(IWin32Window source,Form form,Action refresh=null)
        {
            var office=Host(source);
            if(office!=null)office.ShowDesk(form,refresh);
            else using(form)form.ShowDialog(source);
        }

        internal static void Note(IWin32Window source,string body,string title="HockeyOffice")
        {
            var office=Host(source);
            if(office!=null)office.Prompt14(title,body,null,null);
            else if(!(source is Control c) || !c.IsDisposed)MessageBox.Show(source,body,title);
        }

        internal static void Ask(IWin32Window source,string title,string body,Action yes,Func<bool> valid=null)
        {
            var office=Host(source);
            if(office==null)
            {
                if(DeskCommands231.Confirm(source,title,body))yes();
                return;
            }
            var editor=(source as Control)?.FindForm();
            office.Prompt14(title,body,yes,()=>editor!=null && !editor.IsDisposed &&
                (editor==office || office.Desks.Contains(editor)) && (valid==null || valid()));
        }

        internal static void Raise(Form f)
        {
            if(f==null || f.IsDisposed)return;
            if(f.WindowState==FormWindowState.Minimized)f.WindowState=FormWindowState.Normal;
            f.Activate();
        }

        // Use only for controls that really belong to their parent (e.g. the comparison
        // controls are lent by a card). Do not establish Win32 ownership.
        internal static void Lifetime(Form parent,Form child)
        {
            FormClosedEventHandler close=(s,e)=>{if(!child.IsDisposed)child.Close();};
            parent.FormClosed+=close;
            child.FormClosed+=(s,e)=>parent.FormClosed-=close;
        }
    }

    internal class Editor14 : Form
    {
        internal Action Accepted14;
        internal void Accept14()
        {
            if(IsDisposed || Disposing || !Visible)return;
            if(Modal){DialogResult=DialogResult.OK;return;}
            Accepted14?.Invoke();
        }
        internal void Cancel14(){if(Modal)DialogResult=DialogResult.Cancel;else Close();}
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Accepted14=null;
            base.OnFormClosed(e);
        }
    }

    internal partial class Office
    {
        internal const string Stale14="Условия изменились. Проверьте новые данные и повторите решение.";
        internal const string Busy14="Идёт расчёт дня или матч. Просмотр доступен. Для изменения карьеры завершите текущую операцию.";
        bool day14, exiting14;
        int career14;
        Button windows14;
        internal bool Running14=>day14 || busyDesk!=null;
        internal bool Writable14()
        {
            if(closingDesks || IsDisposed || Disposing || game==null)return false;
            if(!Running14)return true;
            reply.Text=Busy14;
            if(!Desks.Any(w=>w.Name=="Busy14"))Prompt14("Только просмотр",Busy14,null,null);
            return false;
        }

        // Capture the world, not just club or player names. Commands still recalculate
        // rules, ownership, cash and limits in Decision231 at the actual click.
        internal Func<bool> Current14(Func<bool> terms=null)
        {
            var world=game;
            int clubId=world.Club,day=world.Day,epoch=career14;
            return ()=>!IsDisposed && !closingDesks && career14==epoch && game==world &&
                game.Club==clubId && game.Day==day && (terms==null || terms());
        }

        private sealed class Note14 : Form
        {
            internal bool Passive;
            protected override bool ShowWithoutActivation=>Passive;
        }

        internal void Prompt14(string title,string body,Action yes,Func<bool> terms,bool exit=false)
        {
            if(closingDesks || IsDisposed || Disposing)return;
            bool question=yes!=null;
            if(exit && FocusDesk14(Desks.FirstOrDefault(x=>x.Name=="Exit14")))return;
            var f=new Note14{Text=title,Font=Font,BackColor=ClubUi.Paper,Passive=!question,
                Name=exit?"Exit14":question?"Confirm14":body==Busy14?"Busy14":"Notice14",
                MinimumSize=new Size(420,215),ClientSize=new Size(560,Math.Max(192,Math.Min(490,
                    TextRenderer.MeasureText(body,Font,new Size(505,1000),TextFormatFlags.WordBreak).Height+118)))};
            var text=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=body,
                ForeColor=ClubUi.Ink,BackColor=Color.White,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,TabStop=false};
            var controls=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
            var cancel=ClubUi.Button(question?"Отмена":"Закрыть",f.Close);
            controls.Controls.Add(cancel);
            f.CancelButton=cancel;
            f.Padding=new Padding(16,16,16,6);
            f.Controls.Add(text);f.Controls.Add(controls);
            Action check=null;
            if(question)
            {
                var current=exit?terms:Current14(terms);
                var status=new Label{Dock=DockStyle.Bottom,Height=40,ForeColor=Color.Maroon,Visible=false};
                f.Controls.Add(status);status.BringToFront();text.BringToFront();
                bool used=false;
                Button ok=null;
                check=()=>{
                    if(used || f.IsDisposed)return;
                    bool allowed=current==null || current();
                    ok.Enabled=allowed && (exit || !Running14);
                    status.Text=allowed?Busy14:Stale14;
                    status.Visible=!ok.Enabled;
                };
                ok=ClubUi.Button(exit?"Выйти":"Подтвердить",()=>{
                    if(used || !f.Visible || !Desks.Contains(f))return;
                    check();
                    if(!ok.Enabled)return;
                    used=true;
                    f.Close();
                    yes();
                },true);
                controls.Controls.Add(ok);
                check();
            }
            f.ActiveControl=cancel;
            ShowDesk(f,check);
        }

        internal int Jersey14(string id)=>game.Players.FirstOrDefault(x=>x.Id==id && x.Team==game.Club)?.Jersey??-1;
        internal HashSet<int> Taken14(string id)=>new HashSet<int>(game.Players.Where(x=>x.Team==game.Club && x.Id!=id).Select(x=>x.Jersey));
        internal Action Opened14;
        internal void Exit14()
        {
            exiting14=true;
            Close();
            if(!IsDisposed)exiting14=false;
        }

        private bool FocusDesk14(Form f)
        {
            if(f==null || f.IsDisposed)return false;
            Desk14.Raise(f);
            return true;
        }

        ContextMenuStrip windowMenu14;
        private void WindowList14(Control anchor)
        {
            windowMenu14?.Close();
            var menu=windowMenu14=new ContextMenuStrip();
            menu.Closed+=(s,e)=>{
                if(windowMenu14==menu)windowMenu14=null;
                if(IsHandleCreated && !IsDisposed && !closingDesks)BeginInvoke(new Action(menu.Dispose));
                else menu.Dispose();
            };
            foreach(var form in new Form[]{this}.Concat(Desks).Where(x=>!x.IsDisposed && x.Visible))
            {
                string name=form==this?"Офис · "+Hockey.Clubs[game.Club]:form.Text;
                if(form.WindowState==FormWindowState.Minimized)name+="  (свёрнуто)";
                var item=new ToolStripMenuItem(name.Replace("&","&&")){Checked=Form.ActiveForm==form};
                item.Click+=(s,e)=>{if(this==form || Desks.Contains(form))Desk14.Raise(form);};
                menu.Items.Add(item);
            }
            if(pages!=null && pages.TabCount>0)
            {
                menu.Items.Add(new ToolStripSeparator());
                var choose=new ToolStripMenuItem("Разделы офиса");
                foreach(TabPage page in pages.TabPages)
                {
                    var item=new ToolStripMenuItem(page.Text){Checked=page==pages.SelectedTab};
                    item.Click+=(s,e)=>{
                        if(!pages.TabPages.Contains(page))return;
                        Desk14.Raise(this);
                        pages.SelectedTab=page;
                        viewport.AutoScrollPosition=Point.Empty;
                    };
                    choose.DropDownItems.Add(item);
                }
                menu.Items.Add(choose);
            }
            menu.Show(anchor,anchor is Form?new Point(24,32):new Point(0,anchor.Height));
        }

        private void BusyState14()
        {
            if(advanceDay==null || IsDisposed)return;
            advanceDay.Enabled=!Running14;
            if(Running14)advanceDay.Text="Только просмотр";
            else RefreshAgenda();
            foreach(var f in Desks.Where(x=>x.Name=="Confirm14").ToArray())
                if(sync.TryGetValue(f,out var check))check();
        }

        private void CommitDay14()
        {
            busyDesk=null;
            day14=false;
            try{Change(()=>"");}
            finally{FinishBusyDesk();}
        }
    }
}
