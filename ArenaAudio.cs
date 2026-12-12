using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Windows.Media;

namespace HockeyOffice
{
    internal sealed class ArenaAudio : IMessageFilter
    {
        static readonly string[] Names={"click","close","sign","goal","shot","whistle"};
        static readonly Dictionary<string,MediaPlayer> opened=new Dictionary<string,MediaPlayer>();
        static readonly string file=Path.Combine(Path.GetDirectoryName(Saves.FileFor(0)),"sound.cfg");
        static readonly int[] settings={1,1,3,3,33,45,38,43,60,55,26,32};
        // Preserve the sound.cfg layout. Slots 2–5 formerly held music settings.
        const int EffectOffset=6;
        static bool started;
        static bool Open(string name){
            if(opened.ContainsKey(name))return true;
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Sound",name+".mp3");
            if(!File.Exists(path))return false;
            var channel=new MediaPlayer();
            channel.Open(new Uri(path));opened.Add(name,channel);return true;
        }
        public bool PreFilterMessage(ref Message m){
            if(m.Msg==0x202 || (m.Msg==0x101&&(m.WParam.ToInt32()==32||m.WParam.ToInt32()==13))){
                var b=Control.FromHandle(m.HWnd) as ButtonBase;
                if(b!=null && b.Enabled)Effect(b.Text.StartsWith("Закры")||b.Text.StartsWith("Отмен")?"close":"click");
            }
            if(m.Msg==0x10 && Control.FromHandle(m.HWnd) is Form)Effect("close");
            return false;
        }
        internal static void Start(){
            try{
                if(File.Exists(file)){
                    var s=File.ReadAllLines(file);
                    for(int i=0;i<Math.Min(settings.Length,s.Length);i++){
                        int n;if(int.TryParse(s[i],out n)&&n>=0&&n<=(i<2?1:i<4?3:100)&&(i<2||i>3||n>0))settings[i]=n;
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            started=true;Application.AddMessageFilter(new ArenaAudio());
            Application.ApplicationExit+=(s,e)=>{foreach(var channel in opened.Values)channel.Close();};
            foreach(string name in Names)Open(name);
        }
        internal static bool Popups{get{return settings[1]==1;}}
        internal static bool Audible(int speed){return settings[0]==1 && speed<25;}
        internal static void StopRink(){
            foreach(var name in new[]{"goal","shot","whistle"})if(opened.ContainsKey(name))opened[name].Stop();
        }
        internal static void Effect(string name,int speed=1){
            if(!started||!Audible(speed))return;
            int index=Array.IndexOf(Names,name);
            if(index<0)return;
            int volume=settings[EffectOffset+index];
            if(volume==0||!Open(name))return;
            var channel=opened[name];channel.Volume=volume/100.0;
            channel.Position=TimeSpan.Zero;channel.Play();
        }
        internal static void Configure(Form parent){
            var f=new Form{Text="Звук и голы",ClientSize=new Size(460,408),Font=parent.Font,StartPosition=FormStartPosition.CenterParent};
            var master=new CheckBox{Left=18,Top=15,AutoSize=true,Text="Включить звук",Checked=settings[0]>0};
            var goals=new CheckBox{Left=18,Top=48,AutoSize=true,Text="Выездное уведомление и пауза после гола",Checked=Popups};
            master.CheckedChanged+=(s,e)=>{
                settings[0]=master.Checked?1:0;
                if(!master.Checked)foreach(var channel in opened.Values)channel.Stop();
            };
            goals.CheckedChanged+=(s,e)=>settings[1]=goals.Checked?1:0;
            f.Controls.Add(master);f.Controls.Add(goals);
            string[] titles={"Нажатие","Закрытие","Подписание","Гол","Бросок","Свисток"};
            for(int n=0;n<Names.Length;n++){
                int j=n,top=86+n*45;
                f.Controls.Add(new Label{Left=18,Top=top,Width=118,Text=titles[j]});
                var level=new TrackBar{Left=141,Top=top,Width=210,Height=32,Maximum=100,TickFrequency=20,Value=settings[EffectOffset+j]};
                level.ValueChanged+=(s,e)=>settings[EffectOffset+j]=level.Value;
                f.Controls.Add(level);
                var play=new Button{Left=365,Top=top,Text="Тест",Width=75,Height=30};
                play.Click+=(s,e)=>Effect(Names[j]);
                f.Controls.Add(play);
            }
            f.Controls.Add(new Label{Left=18,Top=355,Width=422,Height=48,Text="Ноль выключает канал. На скорости ×25 и выше звуки событий на льду отключаются."});
            f.FormClosed+=(s,e)=>{
                try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllLines(file,Array.ConvertAll(settings,x=>x.ToString()));}
                catch(Exception ex){MessageBox.Show(parent,"Не удалось сохранить звук. "+ex.Message);}
            };
            var office=parent as Office;
            if(office!=null)office.ShowDesk(f);else f.Show(parent);
        }
    }
}
