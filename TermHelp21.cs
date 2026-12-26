using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One non-activating explanation per UI thread. Only display strings enter this layer.
    internal static class TermHelp21
    {
        internal const int Delay=1000;
        internal const string Guide="Задержите курсор над выделенным словом на секунду. Отключить подсказки — «Карьера» → «Настройки страницы».";
        internal const string Rating="Рейтинг и навыки своих игроков точные. Матчи, отдел скаутинга и отчёты скаутов уточняют потенциал. У соперников показан диапазон оценок.";
        static string SettingsFile=>Path.Combine(Path.GetDirectoryName(Saves.FileFor(0)),"profile.hints");
        static bool Read()
        {
            try {return !File.Exists(SettingsFile) || File.ReadAllText(SettingsFile).Trim()!="off";}
            catch(IOException){return true;}
            catch(UnauthorizedAccessException){return true;}
        }
        internal static bool Enabled {get;private set;}=Read();
        static event Action Changed;
        [ThreadStatic] static Display current;

        internal static CheckBox Setting()
        {
            var box=new CheckBox {Name="TermHints21",Text="Подсказки к терминам (1 сек.)",AutoSize=true,
                Checked=Enabled,Margin=new Padding(8,7,6,3),AccessibleDescription=Guide};
            Action sync=()=>box.Checked=Enabled;
            Changed+=sync;
            box.Disposed+=(s,e)=>Changed-=sync;
            box.CheckedChanged+=(s,e)=>{
                if(Enabled==box.Checked)return;
                Enabled=box.Checked;
                current?.Dispose();
                Changed?.Invoke();
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
                    File.WriteAllText(SettingsFile,Enabled?"on":"off");
                }
                catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException)
                {
                    box.Text="Подсказки к терминам (только до выхода)";
                }
            };
            return box;
        }

        internal static void Mark(Label label,string help,bool dark=false)
        {
            label.ForeColor=dark?Color.FromArgb(153,233,220):ClubUi.Mint;
            label.AccessibleDescription=help;
            label.Cursor=Cursors.Help;
            label.MouseEnter+=(s,e)=>Request(label,label.ClientRectangle,help);
            label.MouseLeave+=(s,e)=>Cancel(label);
        }

        internal static void Request(Control source,Rectangle area,string help)
        {
            current?.Dispose();
            if(Enabled && !string.IsNullOrWhiteSpace(help) && source.Visible && source.FindForm()!=null)
                current=new Display(source,area,help);
        }

        internal static void Cancel(Control source)
        {
            if(current?.Source==source)current.Dispose();
        }

        // Do not steal focus from an editor or mouse events from the highlighted term.
        sealed class Bubble : Form
        {
            protected override bool ShowWithoutActivation=>true;
            protected override CreateParams CreateParams
            {
                get {var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}
            }
        }

        sealed class Display : IDisposable
        {
            internal readonly Control Source;
            readonly Form owner;
            readonly Timer timer=new Timer{Interval=Delay};
            readonly Rectangle area;
            readonly string help;
            Bubble popup;

            internal Display(Control source,Rectangle region,string text)
            {
                Source=source;owner=source.FindForm();area=region;help=text;
                source.Disposed+=Stop;
                source.VisibleChanged+=Stop;
                source.MouseLeave+=Stop;
                source.MouseDown+=Stop;
                source.MouseWheel+=Stop;
                owner.Deactivate+=Stop;
                owner.LocationChanged+=Stop;
                owner.SizeChanged+=Stop;
                timer.Tick+=Show;
                timer.Start();
            }
            void Stop(object sender,EventArgs e)=>Dispose();
            void Show(object sender,EventArgs e)
            {
                timer.Stop();
                if(popup!=null || Source.IsDisposed || !Source.Visible || owner.IsDisposed){Dispose();return;}
                var target=Source.RectangleToScreen(area);
                var work=Screen.FromRectangle(target).WorkingArea;
                var font=Source.Font;
                int gap=Math.Max(5,font.Height/3);
                int width=Math.Min(work.Width-4*gap,20*font.Height);
                var size=TextRenderer.MeasureText(help,font,new Size(width,int.MaxValue),
                    TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak);
                size.Width+=gap*3;size.Height+=gap*2;
                int x=Math.Max(work.Left,Math.Min(work.Right-size.Width,target.Left));
                int y=target.Top-size.Height-gap;
                if(y<work.Top)y=Math.Min(work.Bottom-size.Height,target.Bottom+gap);
                popup=new Bubble {Name="TermHelp21",FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,
                    StartPosition=FormStartPosition.Manual,BackColor=ClubUi.Ink,Bounds=new Rectangle(new Point(x,y),size)};
                popup.Controls.Add(new Label{Text=help,UseMnemonic=false,Font=font,ForeColor=Color.White,
                    Dock=DockStyle.Fill,Padding=new Padding(gap,0,gap,0),TextAlign=ContentAlignment.MiddleLeft});
                popup.Show(owner);
                timer.Interval=8000;timer.Start();
            }
            public void Dispose()
            {
                if(current==this)current=null;
                timer.Dispose();
                Source.Disposed-=Stop;
                Source.VisibleChanged-=Stop;
                Source.MouseLeave-=Stop;
                Source.MouseDown-=Stop;
                Source.MouseWheel-=Stop;
                owner.Deactivate-=Stop;
                owner.LocationChanged-=Stop;
                owner.SizeChanged-=Stop;
                popup?.Dispose();
            }
        }
    }
}
