using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class ClubUi
    {
        internal static readonly Color Ink=Color.FromArgb(21,46,68), Blue=Color.FromArgb(17,91,130),
            Mint=Color.FromArgb(0,116,100), Paper=Color.FromArgb(242,246,249);
        internal static string Date(int d) { return Fixture.Start.AddDays(d).ToString("dd.MM.yyyy"); }
        internal static string Team(int i) { return i<0 ? "Свободный агент" : Hockey.Clubs[i]; }
        internal static void Style(Form f,string title,int w,int h)
        {
            f.Text=title+"  ·  HockeyOffice";
            f.Font=new Font("Segoe UI",10f);
            f.ForeColor=Ink; f.BackColor=Paper;
            f.AutoScaleMode=AutoScaleMode.Dpi;
            f.StartPosition=FormStartPosition.CenterScreen;
            f.ClientSize=new Size(w,h);
        }
        internal static Label Label(string t,int size=10,bool bold=false)
        {
            return new Label { Text=t, AutoSize=true, Padding=new Padding(3,6,3,5),
                Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular), UseMnemonic=false };
        }
        internal static Button ActiveColor(Button button,Color active)
        {
            void update()=>button.BackColor=button.Enabled?active:Color.FromArgb(224,233,240);
            button.EnabledChanged+=(s,e)=>update();
            update();
            return button;
        }
        internal static Button Button(string t, Action action,bool main=false)
        {
            var b=new Button { Text=t, Name=t, AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink,
                Padding=new Padding(10,4,10,4), FlatStyle=FlatStyle.Flat, BackColor=main?Mint:Blue,
                ForeColor=Color.White, Cursor=Cursors.Hand, UseVisualStyleBackColor=false };
            b.FlatAppearance.BorderSize=0;
            b.Click+=(sender,e)=>action();
            return ActiveColor(b,b.BackColor);
        }
        internal static FlowLayoutPanel Row(params Control[] controls)
        {
            var row=new FlowLayoutPanel { Dock=DockStyle.Top, AutoSize=true,
                AutoSizeMode=AutoSizeMode.GrowAndShrink, Padding=new Padding(5,2,5,2) };
            row.Controls.AddRange(controls); return row;
        }
        internal static ComboBox Choice(IEnumerable<string> names,int width=160)
        {
            var c=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,Width=width,Margin=new Padding(4,7,4,4),
                IntegralHeight=true,MaxDropDownItems=16 };
            c.Items.AddRange(names.Cast<object>().ToArray());
            if(c.Items.Count>0)c.SelectedIndex=0;
            return c;
        }
        internal static TextBox Field(int width=165,int max=24,bool hidden=false)
        {
            return new TextBox { Width=width,MaxLength=max,UseSystemPasswordChar=hidden,Margin=new Padding(4,7,4,4) };
        }
        internal static NumericUpDown Number(int min,int max,int value)
        {
            return new NumericUpDown { Minimum=min,Maximum=max,Value=value,Width=72,Margin=new Padding(3,7,3,4) };
        }
        internal static Label Banner(string text)
        {
            var b=Label(text,14,true);
            b.AutoSize=false; b.Height=58; b.Dock=DockStyle.Top; b.BackColor=Ink; b.ForeColor=Color.White;
            b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(16,3,4,4);
            return b;
        }
        internal static TextBox TextArea()
        {
            return new TextBox { ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White,ForeColor=Ink,Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle };
        }
    }

    internal sealed partial class CoopLobby : Form
    {
        internal readonly TabControl Tabs=new TabControl { Dock=DockStyle.Fill, Padding=new Point(16,7) };
        readonly Label status=ClubUi.Label("");
        readonly ListBox saves=new ListBox { Dock=DockStyle.Fill,IntegralHeight=false };
        internal readonly ComboBox Count=ClubUi.Choice(new[]{"2 менеджера","3 менеджера","4 менеджера"},155);
        internal readonly ComboBox[] Clubs=new ComboBox[4];
        internal readonly TextBox[] Names=new TextBox[4], Pins=new TextBox[4];
        readonly FlowLayoutPanel[] entries=new FlowLayoutPanel[4];

        internal CoopLobby():this(LanRoutes.Windows){}
        readonly bool guestOnly;
        internal CoopLobby(LanRoutes network,bool guest=false)
        {
            guestOnly=guest;
            routes=network;
            ClubUi.Style(this,"Совместная карьера",900,602);
            MinimumSize=new Size(650,460);
            var head=ClubUi.Banner(guestOnly?"Присоединиться к игре":"Совместная карьера   ·   2–4 менеджера");
            status.Dock=DockStyle.Bottom;status.AutoSize=false;status.Height=58;status.Padding=new Padding(10,8,6,2);
            status.ForeColor=Color.Firebrick;
            var help=TermHelp21.Setting();
            help.Dock=DockStyle.Bottom;
            Controls.Add(Tabs); Controls.Add(help); Controls.Add(status); Controls.Add(head);
            if(guestOnly){NetworkTabs();InternetTab();return;}
            var page=Page("Один ПК");
            var list=new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true };
            page.Controls.Add(list);
            list.Controls.Add(ClubUi.Row(ClubUi.Label("Участники",11,true),Count,ClubUi.Label("Первый менеджер — хост.")));
            list.Controls.Add(ClubUi.Label("У каждого свой клуб и личный код от 4 знаков. Код понадобится при каждой смене."));
            for(int i=0;i<4;i++)
            {
                Names[i]=ClubUi.Field(145); Names[i].Text="Менеджер "+(i+1);
                Clubs[i]=ClubUi.Choice(Directory24.Names,215); Clubs[i].SelectedIndex=i; Pins[i]=ClubUi.Field(104,40,true);
                entries[i]=ClubUi.Row(ClubUi.Label((i+1).ToString(),11,true),Names[i],Clubs[i],ClubUi.Label("Код"),Pins[i]);
                entries[i].AutoSize=true;entries[i].WrapContents=false;
                list.Controls.Add(entries[i]);
            }
            Count.SelectedIndexChanged+=(a,b)=>ChangeCount();
            ChangeCount();
            list.Controls.Add(ClubUi.Row(ClubUi.Button("Создать на одном ПК",()=>Guard(StartLocal),true)));
            NetworkTabs();
            var load=Page("Продолжить");
            load.Controls.Add(saves);
            load.Controls.Add(ClubUi.Row(ClubUi.Button("Открыть партию",()=>Guard(Resume),true),
                ClubUi.Button("Обновить список",RefreshFiles),ClubUi.Button("Открыть резервную копию",()=>Guard(OpenBackup))));
            load.Controls.Add(ClubUi.Label("Хост загружает сохранение. Гости возвращаются через «Войти в LAN» или «Прямой IP».").DockTop());
            InternetTab();
            Tabs.SelectedIndexChanged+=(a,b)=>{status.Text="";RefreshFiles();};
            Shown+=(a,b)=>RefreshFiles();
        }

        partial void NetworkTabs();
        partial void ResumeNetwork(Session s);
        void ChangeCount()
        {
            for(int i=0;i<4;i++) entries[i].Visible=i<Count.SelectedIndex+2;
        }
        TabPage Page(string title)
        {
            var p=new TabPage(title) { BackColor=Color.White,Padding=new Padding(10),AutoScroll=true };
            Tabs.TabPages.Add(p);return p;
        }
        void Guard(Action action)
        {
            status.Text="";UseWaitCursor=true;
            try { action(); }
            catch(Exception e) { status.Text=e.Message; }
            finally { UseWaitCursor=false; RefreshFiles(); }
        }
        string Fresh(string mode)
        {
            return Path.Combine(Session.DirectoryPath, mode+"-"+DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")+"-"+Wire.NewId().Substring(0,6)+".hcoop");
        }
        void RefreshFiles()
        {
            if(guestOnly)return;
            saves.Items.Clear();
            if(Directory.Exists(Session.DirectoryPath))
            {
                foreach(var path in Directory.GetFiles(Session.DirectoryPath,"*.hcoop").OrderByDescending(File.GetLastWriteTimeUtc))
                    saves.Items.Add(Path.GetFileName(path));
                if(saves.Items.Count>0)saves.SelectedIndex=0;
            }
        }
        void StartLocal()
        {
            int n=Count.SelectedIndex+2;
            var people=Enumerable.Range(0,n).Select(i=>new Registration { Club=Directory24.At(Clubs[i].SelectedIndex), Name=Names[i].Text,Pin=Pins[i].Text }).ToArray();
            using(var s=Session.Create(Fresh("PC"),n,false,people))
            {
                foreach(var pin in Pins)pin.Clear();
                PlayLocal(s);
            }
        }
        string Selected()
        {
            if(saves.SelectedItem==null) throw new InvalidOperationException("Сначала выберите партию.");
            return Path.Combine(Session.DirectoryPath,saves.SelectedItem.ToString());
        }
        void OpenBackup()
        {
            string src=Selected()+".bak";
            if(!File.Exists(src))throw new IOException("Резервная копия появится после следующего сохранения.");
            if(MessageBox.Show(this,"Откроется предыдущий ход под новым именем. Исходная партия сохранится. Для сети остановите старого хоста. Продолжить?",
                "Восстановление",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            string dest=Fresh("Backup"); Session.CopyBackup(src,dest);
            using(var s=Session.Load(dest)) { if(s.Lan) ResumeNetwork(s); else PlayLocal(s); }
        }
        void Resume()
        {
            using(var s=Session.Load(Selected())) { if(s.Lan) ResumeNetwork(s); else PlayLocal(s); }
        }
        void PlayLocal(Session s)
        {
            UseWaitCursor=false;
            int first=0;
            while(true)
            {
                using(var pass=new PassScreen(s,first))
                {
                    if(pass.ShowDialog(this)!=DialogResult.OK) return;
                    using(var desk=new CoopDesk(q=>s.Handle(pass.User,q),pass.User.Slot==0,true,null))
                    {
                        if(desk.ShowDialog(this)!=DialogResult.Retry) return;
                        first=(pass.User.Slot+1)%s.Capacity;
                    }
                }
            }
        }
    }

    internal static class DockLabel
    {
        internal static Label DockTop(this Label l) { l.Dock=DockStyle.Top; return l; }
    }

    internal sealed class PassScreen : Form
    {
        internal Authority User;
        internal readonly ComboBox Person;
        internal readonly TextBox Code=ClubUi.Field(170,40,true);
        internal PassScreen(Session s,int first)
        {
            ClubUi.Style(this,"Передача управления",566,235);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            var names=s.Roster().Where(x=>!s.Lan || x.Slot==0).ToArray();
            Person=ClubUi.Choice(names.Select(x=>x.Name+"  ·  "+ClubUi.Team(x.Club)+(x.Ready?"  ·  готов":"")),365);
            Person.SelectedIndex=first;
            var note=ClubUi.Label("");note.ForeColor=Color.Firebrick;
            Person.SelectedIndexChanged+=(a,b)=>{Code.Clear();note.Text="";};
            var go=ClubUi.Button("Войти",()=>{
                try { User=s.Enter(names[Person.SelectedIndex].Slot,Code.Text);DialogResult=DialogResult.OK; }
                catch(Exception e) { note.Text=e.Message; }
                finally{Code.Clear();}
            },true);
            Controls.Add(note.DockTop());
            Controls.Add(ClubUi.Row(ClubUi.Label("Личный код"),Code,go,ClubUi.Button("В меню",Close)));
            Controls.Add(ClubUi.Row(ClubUi.Label("Менеджер"),Person));
            Controls.Add(ClubUi.Banner(s.Lan?"Вход хоста":"Передайте управление следующему менеджеру"));
            AcceptButton=go;Shown+=(a,b)=>Code.Focus();
        }
    }
}
