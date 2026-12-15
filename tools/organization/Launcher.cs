using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Reflection;

[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyTitle("HockeyOffice · Управление версиями")]
namespace HockeyOffice.Launcher
{
    internal static class Program
    {
        public static void OpenFolder(string path)
        {
            Package.Plain(path);
            if (!Directory.Exists(path)) throw new DirectoryNotFoundException(path);
            Process.Start(new ProcessStartInfo { FileName=path,UseShellExecute=true,Verb="open" });
        }
        public static void Error(Exception ex)
        {
            MessageBox.Show(ex.Message,"HockeyOffice",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var store=new Catalog(Directory.GetParent(Application.StartupPath).FullName);
                string action=args.FirstOrDefault()??"";
                if (action=="--setup" && args.Length==3)
                {
                    store.Install(args[1],new Manifest{file=Path.GetFileName(args[1]),zipSha256=Catalog.Stable});
                    store.Install(args[2],new Manifest{file=Path.GetFileName(args[2]),zipSha256=Catalog.Preview});
                    return 0;
                }
                var s=store.Read();
                switch (action)
                {
                    case "--play": store.Start(s.current); break;
                    case "--accepted": store.Start(s.accepted); break;
                    case "--preview": store.Start(s.versions.First(x=>x.zipSha256==Catalog.Preview).id); break;
                    case "--current-folder": OpenFolder(store.Folder(s.Get(s.current))); break;
                    case "--previous-folder": OpenFolder(store.Folder(s.Get(s.previous))); break;
                    default: Application.Run(new Manager(store)); break;
                }
                return 0;
            }
            catch(Exception e)
            {
                if (args.FirstOrDefault()=="--setup")
                    File.WriteAllText(Path.Combine(Application.StartupPath,"setup-error.log"),e.ToString());
                else Error(e);
                return 1;
            }
        }
    }

    internal sealed class Manager : Form
    {
        readonly Catalog store;
        Registry state;
        internal readonly ComboBox Versions=new ComboBox();
        internal readonly Label TitleLine, Status, FolderLine, Description, ProfileLine;
        readonly Label current, previous;
        readonly Button save, undo;
        static readonly Color Ink=Color.FromArgb(22,62,85), Blue=Color.FromArgb(28,82,118),
            Mint=Color.FromArgb(76,225,199), Pale=Color.FromArgb(231,241,245), Gray=Color.FromArgb(76,99,114);
        readonly ToolTip tip=new ToolTip();
        internal Build Selected { get {return Versions.SelectedItem as Build;} }
        Label Caption(Control parent,string text,int x,int y,int w,int h,float points,Color color,bool bold=false)
        {
            var l=new Label { Text=text, ForeColor=color, BackColor=Color.Transparent, TextAlign=ContentAlignment.MiddleLeft,
                Font=new Font("Segoe UI",points,bold?FontStyle.Bold:FontStyle.Regular),UseMnemonic=false,AutoEllipsis=true };
            l.SetBounds(x,y,w,h);
            parent.Controls.Add(l);
            return l;
        }
        Button ButtonAt(Control parent,string text,int x,int y,int w,int h,Color back,Color fore,Action click,float points=10)
        {
            var b=new Button { Text=text,BackColor=back,ForeColor=fore,FlatStyle=FlatStyle.Flat,
                Font=new Font("Segoe UI",points,FontStyle.Bold),Cursor=Cursors.Hand,UseVisualStyleBackColor=false };
            b.FlatAppearance.BorderSize=0;
            b.SetBounds(x,y,w,h);
            b.Click+=delegate {try{click();}catch(Exception e){Program.Error(e);}};
            parent.Controls.Add(b);
            return b;
        }
        public Manager(Catalog store)
        {
            this.store=store;
            Text="HockeyOffice   ·   Управление версиями";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font=new Font("Segoe UI",10);
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(780,537);
            BackColor=Color.FromArgb(241,246,248);
            var head=new Panel {BackColor=Ink,Bounds=new Rectangle(0,0,780,88)};
            Controls.Add(head);
            Caption(head,"HockeyOffice",26,9,350,43,21,Color.White,true);
            Caption(head,"УПРАВЛЕНИЕ ВЕРСИЯМИ",29,50,300,23,9,Mint,true);
            Caption(head,"БЫСТРЫЙ ЗАПУСК",432,14,314,22,9,Mint,true);
            current=Caption(head,"",432,36,320,34,13,Color.White,true);
            Caption(this,"Установленные сборки",28,100,330,28,10,Ink,true);
            Versions.Font=new Font("Segoe UI",11);
            Versions.DropDownStyle=ComboBoxStyle.DropDownList;
            Versions.AccessibleName="Установленные сборки";
            Versions.SetBounds(30,134,504,34);
            Versions.SelectedIndexChanged+=delegate{ShowSelection();};
            Controls.Add(Versions);
            ButtonAt(this,"Установить ZIP…",550,128,200,40,Blue,Color.White,Install);
            var card=new Panel {BackColor=Color.White,Bounds=new Rectangle(30,186,720,217)};
            Controls.Add(card);
            Status=Caption(card,"",20,10,474,24,9,Blue,true);
            TitleLine=Caption(card,"",18,32,472,40,17,Ink,true);
            Description=Caption(card,"",20,73,461,54,10,Ink);
            FolderLine=Caption(card,"",20,131,676,24,9,Gray);
            ProfileLine=Caption(card,"",20,155,678,23,9,Gray);
            var play=ButtonAt(card,"Играть",496,24,202,67,Mint,Ink,delegate { Play(Selected.id); },16);
            AcceptButton=play;
            save=ButtonAt(card,"Назначить для запуска",496,99,202,35,Pale,Ink,SetCurrent,9);
            ButtonAt(card,"Папка игры",12,181,125,30,Color.White,Blue,delegate { Program.OpenFolder(store.Folder(Selected)); });
            ButtonAt(card,"Сохранения",142,181,125,30,Color.White,Blue,delegate {
                string path=Catalog.Saves(Selected);
                Package.Plain(path);
                Directory.CreateDirectory(path);
                Program.OpenFolder(path);
            });
            ButtonAt(this,"Играть в основную",30,423,221,41,Ink,Color.White,delegate{Play(state.accepted);});
            ButtonAt(this,"Играть в G5 Preview",262,423,230,41,Blue,Color.White,
                delegate{Play(state.versions.First(x=>x.zipSha256==Catalog.Preview).id);});
            undo=ButtonAt(this,"Откатить выбор",505,423,245,41,Color.White,Blue,Undo);
            previous=Caption(this,"",29,477,721,38,10,Gray);
            LoadVersions(null);
        }
        void Play(string id) { store.Start(id); Close(); }
        internal void LoadVersions(string select)
        {
            state=store.Read();
            current.Text=state.Get(state.current).version;
            previous.Text=state.previous==null ? "Откат станет доступен после смены версии быстрого запуска." :
                "Предыдущий выбор — "+state.Get(state.previous).ToString();
            undo.Enabled=state.previous!=null;
            Versions.Items.Clear();
            Versions.Items.AddRange(state.versions.Cast<object>().ToArray());
            Versions.SelectedItem=state.Get(select??state.current);
        }
        void ShowSelection()
        {
            var b=Selected;
            if (b==null) return;
            bool accepted=b.status=="accepted";
            Status.ForeColor=accepted ? Color.FromArgb(0,112,94) : Color.FromArgb(157,84,8);
            Status.Text=(accepted?"ПРИНЯТАЯ ВЕРСИЯ":"ТЕСТОВАЯ ВЕРСИЯ")+(b.id==state.current?"    /    БЫСТРЫЙ ЗАПУСК":"");
            TitleLine.Text=b.version;
            Description.Text=b.description;
            FolderLine.Text="Игра    "+store.Folder(b);
            ProfileLine.Text="Карьеры    %LOCALAPPDATA%\\"+b.profile+@"\HockeyOfficePrototype\v0.10";
            tip.SetToolTip(TitleLine,(b.branch??"Ветка не указана")+"   "+b.sha+"\nSHA-256   "+b.zipSha256);
            tip.SetToolTip(ProfileLine,Catalog.Saves(b));
            tip.SetToolTip(FolderLine,store.Folder(b));
            save.Enabled=b.id!=state.current;
            save.Text=save.Enabled?"Для быстрого запуска":"Выбрана для запуска";
        }
        bool Yes(string text)
        {
            return MessageBox.Show(this,text,"HockeyOffice",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        void SetCurrent()
        {
            if (Yes("Запускать «"+Selected+"» через корневой ярлык?\nСтатус версии и папка её сохранений останутся прежними."))
                LoadVersions(store.Switch(Selected.id).id);
        }
        void Undo()
        {
            if (Yes("Вернуть быстрый запуск «"+state.Get(state.previous)+"»?\nФайлы карьер останутся на месте."))
                LoadVersions(store.Switch(null).id);
        }

        static string Pick(string title,string filter,string dir)
        {
            using (var d=new OpenFileDialog { Title=title,Filter=filter,InitialDirectory=dir,CheckFileExists=true,
                       RestoreDirectory=true,DereferenceLinks=false })
                return d.ShowDialog()==DialogResult.OK?d.FileName:null;
        }
        void Install()
        {
            string delivery=Path.Combine(Directory.GetParent(store.Game).FullName,@"Work-042-RC1\artifacts\delivery");
            string zip=Pick("Выберите доверенную сборку HockeyOffice","Windows ZIP|*.zip",
                Directory.Exists(delivery)?delivery:Path.Combine(store.Game,"Candidates"));
            if (zip==null) return;
            Package.Plain(zip);
            string dir=Path.GetDirectoryName(zip);
            string file=Path.GetFileName(zip);
            string[] manifests={ zip+".json", Path.ChangeExtension(zip,".json"), zip+".sha256" };
            string manifest=manifests.FirstOrDefault(File.Exists);
            if (manifest==null)
            {
                string[] auto=Directory.GetFiles(dir,"SHA256*.txt");
                if (auto.Length==1) manifest=auto[0];
            }
            if (manifest==null)
                manifest=Pick("Выберите манифест или нажмите «Отмена» для ручного ввода SHA-256",
                    "Контрольные суммы|*.txt;*.sha256;*.json|Все файлы|*.*",dir);
            Manifest m=new Manifest{file=file};
            if (manifest!=null)
            {
                try { m=Package.ReadManifest(manifest,zip); }
                catch (InvalidDataException ex)
                {
                    if (!Yes(ex.Message+"\nВыбрать другой манифест?")) return;
                    manifest=Pick("Манифест сборки или отмена для ручного ввода SHA-256",
                        "Контрольные суммы|*.txt;*.sha256;*.json|Все файлы|*.*",dir);
                    if (manifest!=null) m=Package.ReadManifest(manifest,zip);
                }
            }
            if (String.IsNullOrEmpty(m.version))
                m.version=Regex.Replace(Path.GetFileNameWithoutExtension(zip),"^HockeyOffice-Windows-","",RegexOptions.IgnoreCase);
            using (var prompt=new ImportPrompt(m,manifest))
            {
                if (prompt.ShowDialog(this)!=DialogResult.OK) return;
            }
            try
            {
                UseWaitCursor=true;
                var b=store.Install(zip,m);
                LoadVersions(b.id);
                MessageBox.Show(this,"Сборка доступна в списке. Быстрый запуск не изменён.","HockeyOffice");
            }
            finally { UseWaitCursor=false; }
        }
    }

    internal sealed class ImportPrompt : Form
    {
        public ImportPrompt(Manifest m,string manifest)
        {
            Text="HockeyOffice   ·   Проверка ZIP";
            AutoScaleMode=AutoScaleMode.None;
            Font=new Font("Segoe UI",10);
            BackColor=Color.White;
            StartPosition=FormStartPosition.CenterParent;
            ClientSize=new Size(644,395);
            FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;
            Controls.Add(new Label{Text=m.file+"\n"+(manifest==null?"Введите SHA-256 из доверенного отчёта.":Path.GetFileName(manifest)),
                AutoEllipsis=true,Bounds=new Rectangle(20,12,604,48)});
            var hash=Field("SHA-256 архива",m.zipSha256,65);
            hash.ReadOnly=manifest!=null;
            hash.Font=new Font("Consolas",9);
            hash.TabStop=!hash.ReadOnly;
            var title=Field("Сборка",m.version,104);
            var branch=Field("Ветка Git",m.branch,143);
            var sha=Field("Коммит",m.sha,182);
            var notes=Field("Изменения",m.description,221);
            Controls.Add(new Label{Text="Ветка и коммит необязательны. Сверьте SHA-256 с отчётом автора. Устанавливайте только доверенные сборки. Новая версия получит отдельный профиль и не запустится автоматически.",
                Bounds=new Rectangle(20,266,607,67)});
            var ok=new Button{Text="Установить",Bounds=new Rectangle(345,338,148,38),BackColor=Color.FromArgb(28,82,118),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            var cancel=new Button{Text="Отмена",Bounds=new Rectangle(504,338,116,38),DialogResult=DialogResult.Cancel};
            Controls.Add(ok);
            Controls.Add(cancel);
            CancelButton=cancel;
            ok.Click+=delegate{
                if (!Package.ValidHash(hash.Text.Trim()) || String.IsNullOrWhiteSpace(title.Text) ||
                    !Regex.IsMatch(sha.Text.Trim(),@"^([a-fA-F0-9]{40})?$") ||
                    !Regex.IsMatch(branch.Text.Trim(),@"^[a-zA-Z0-9._/-]{0,160}$"))
                { MessageBox.Show(this,"Проверьте название, SHA-256 (64 знака), ветку и SHA коммита (40 знаков или пусто)."); return; }
                m.zipSha256=hash.Text.Trim();
                m.version=title.Text.Trim();
                m.branch=branch.Text.Trim();
                m.sha=sha.Text.Trim();
                m.description=notes.Text.Trim();
                DialogResult=DialogResult.OK;
            };
        }
        TextBox Field(string caption,string value,int y)
        {
            Controls.Add(new Label{Text=caption,Bounds=new Rectangle(20,y+2,130,26)});
            var t=new TextBox{Text=value??"",Bounds=new Rectangle(152,y,471,26),MaxLength=360};
            Controls.Add(t);
            return t;
        }
    }
}
