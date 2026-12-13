using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopLobby
    {
        readonly TextBox ipAddress=Field(155,15),ipInvite=Field(385,192,true);
        readonly NumericUpDown ipPort=Number(1024,65535,41532);
        readonly ComboBox savedKeys=Choice(new string[0],320);
        IpTicket[] keys;
        Button back;

        internal static Label Note(string text,int width=750)
        {
            var label=Label(text);
            label.MaximumSize=new Size(width,0);
            label.ForeColor=Blue;
            return label;
        }
        internal static Button AccessButton(string caption,Action handler)
        {
            var button=Button(caption,handler);
            button.EnabledChanged+=(a,b)=>button.BackColor=button.Enabled?Blue:Color.FromArgb(215,225,232);
            return button;
        }
        void InternetTab()
        {
            var page=Page("Игра через интернет");
            page.Name="IP";
            back=AccessButton("Вернуться",()=>ConnectInternet(true));
            page.Controls.Add(Row(Label("Мои места"),savedKeys,back));
            page.Controls.Add(Row(Label("Приглашение"),ipInvite,Button("Войти по IP",()=>ConnectInternet(false),true)));
            page.Controls.Add(Row(Label("IPv4 хоста"),ipAddress,Label("Порт"),ipPort));
            page.Controls.Add(Row(Label("Гость",12,true),Note("Первый вход по приглашению. Ключ возврата хранится в вашем профиле Windows.",580)));
            page.Controls.Add(Row(Button("Создать партию",NewInternet,true),
                Note("Приём выключен. Для существующей партии откройте «Продолжить».",495)));
            page.Controls.Add(Row(Label("Хост",12,true),Note("Выберите клуб и выдайте каждому гостю отдельное приглашение.",580)));
            var warning=Note("При прямом подключении хост и гость видят IP друг друга. Играйте только с теми, кому доверяете.");
            warning.ForeColor=Color.FromArgb(126,65,20);
            page.Controls.Add(Row(warning));
            page.Enter+=(a,b)=>LoadKeys();
            LoadKeys();
        }
        void LoadKeys()
        {
            try {keys=GuestKeys.Load();}
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {keys=new IpTicket[0];status.Text="Не удалось прочитать ключи возврата.";}
            savedKeys.Items.Clear();
            if(keys.Length==0)savedKeys.Items.Add("Нет сохранённых мест");
            foreach(var key in keys)savedKeys.Items.Add(key.Label);
            savedKeys.SelectedIndex=0;
            savedKeys.Enabled=back.Enabled=keys.Length>0;
        }
        void ClearTicket()
        {
            ipInvite.Clear();LoadKeys();
        }
        async void ConnectInternet(bool returning)
        {
            Tabs.Enabled=false;
            try
            {
                var ip=IpErrors.Address(ipAddress.Text,(int)ipPort.Value);
                var token=returning?keys[savedKeys.SelectedIndex]:IpTicket.Parse(ipInvite.Text);
                status.Text="Проверяем хоста и версию…";
                using(var peer=new LanPeer(ip,(int)ipPort.Value,token))await GuestDesk(peer);
                status.Text="";
            }
            catch(IpErrors error) {status.Text=error.Message;}
            catch(Exception) {status.Text="Не удалось войти. Проверьте адрес хоста и состояние партии.";}
            finally { if(!IsDisposed){Tabs.Enabled=true;LoadKeys();} }
        }
        void NewInternet()
        {
            using(var f=new Form())
            {
                Style(f,"Новая партия по IP",670,315);f.AutoScroll=true;
                var name=Field(145);name.Text="Хост";
                var pin=Field(160,40,true);
                var club=Choice(Hockey.Clubs,205);
                var total=Choice(new[]{"2 менеджера","3 менеджера","4 менеджера"},175);
                f.Controls.Add(Row(Button("Создать без подключения",()=>f.DialogResult=DialogResult.OK,true),Button("Отмена",f.Close)));
                f.Controls.Add(Row(Label("Всего с хостом"),total));
                f.Controls.Add(Row(Label("Личный код"),pin,Note("От 4 знаков. Нужен для загрузки.",290)));
                f.Controls.Add(Row(Label("Имя"),name,Label("Клуб"),club));
                f.Controls.Add(Banner("Карьера сохраняется у хоста"));
                if(f.ShowDialog(this)!=DialogResult.OK)return;
                Guard(()=>{
                    var owner=new Registration {Name=name.Text,Pin=pin.Text,Club=club.SelectedIndex};
                    using(var s=Session.Create(Fresh("IP"),total.SelectedIndex+2,true,new[]{owner},direct:true))
                        PlayInternet(s,s.Enter(0,owner.Pin));
                });
            }
        }
        void PlayInternet(Session s,Authority owner)
        {
            UseWaitCursor=false;
            using(var access=new IpAccess(s))
            {
                access.ShowDialog(this);
                using(var desk=new CoopDesk(q=>s.Handle(owner,q),true,false,()=>access.ShowDialog()))
                    desk.ShowDialog(this);
            }
        }
    }

    internal sealed class IpAccess : Form
    {
        readonly Session room;
        readonly ComboBox bind;
        readonly NumericUpDown port=Number(1024,65535,41532);
        readonly Button toggle;
        readonly Button[] actions;
        readonly Label[] rows;
        readonly Label state=Label("",11,true),notice=CoopLobby.Note("");
        readonly Timer timer=new Timer { Interval=1500 };
        LanHost server;

        internal IpAccess(Session s)
        {
            room=s;
            Style(this,"Доступ по IP",820,545);
            MinimumSize=new Size(650,460);AutoScroll=true;
            var addresses=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up)
                .SelectMany(n=>n.GetIPProperties().UnicastAddresses.Select(a=>a.Address))
                .Where(a=>a.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                .Concat(new[]{IPAddress.Loopback}).Distinct().Select(a=>a.ToString());
            bind=Choice(addresses,163);
            toggle=Button("Открыть приём",Toggle,true);
            bind.SelectedIndexChanged+=(a,b)=>RefreshAccess();
            actions=new Button[room.Capacity];
            rows=new Label[room.Capacity];
            Controls.Add(Row(notice));
            Controls.Add(Row(Button("В кабинет",()=>DialogResult=DialogResult.OK,true)));
            for(int i=room.Capacity-1;i>=1;i--)
            {
                int slot=i;
                rows[i]=Label("");rows[i].MaximumSize=new Size(385,0);
                actions[i]=CoopLobby.AccessButton("Пригласить",()=>Issue(slot));
                Controls.Add(Row(actions[i],rows[i]));
            }
            Controls.Add(Row(Label("Участники",11,true)));
            Controls.Add(Row(CoopLobby.Note("Сообщите гостю доступный извне IPv4 и порт отдельно. Адрес интерфейса за роутером может отличаться. Игра не меняет настройки доступа.")));
            Controls.Add(Row(Label("Интерфейс"),bind,Label("TCP"),port,toggle));
            Controls.Add(Row(state));
            Controls.Add(Row(CoopLobby.Note("После открытия хост и гость видят IP друг друга. Передавайте приглашения только лично. Выход из кабинета отключит гостей.")));
            Controls.Add(Banner("Закрытая партия   /   "+s.Model.Room.Id.Substring(0,8)));
            timer.Tick+=(a,b)=>RefreshAccess();
            VisibleChanged+=(a,b)=>{timer.Enabled=Visible;if(Visible)RefreshAccess();};
            RefreshAccess();
        }
        void Toggle()
        {
            notice.Text="";
            if(server!=null)Stop();
            else
            {
                try {server=new LanHost(room,IpErrors.Address(bind.Text,(int)port.Value),(int)port.Value,true);}
                catch(SocketException e)
                {
                    notice.Text=e.SocketErrorCode==SocketError.AddressAlreadyInUse?"Этот порт уже занят. Выберите другой.":IpErrors.Map(e).Message;
                }
                catch(Exception) {notice.Text="Не удалось включить приём. Проверьте интерфейс и сохранение.";}
            }
            RefreshAccess();
        }
        void Stop()
        {
            server?.Dispose();server=null;
        }
        void RefreshAccess()
        {
            bool open=server!=null;
            state.Text=open?"Приём открыт   ·   "+server.Endpoint:"Приём закрыт";
            if(bind.Text=="127.0.0.1")state.Text+="   ·   Только на этом ПК";
            state.ForeColor=open?Mint:Ink;
            toggle.Text=open?"Закрыть приём":"Открыть приём";
            port.Enabled=bind.Enabled=!open;
            var roster=room.Roster();
            for(int i=1;i<room.Capacity;i++)
            {
                var member=roster.FirstOrDefault(m=>m.Slot==i);
                rows[i].Text="№ "+i+"  ·  "+(member==null?"Выбор клуба":member.Name+" / "+Team(member.Club))+"  ·  "+room.AccessStatus(i);
                actions[i].Enabled=open && !room.Connected(i) && member==null;
            }
        }
        void Issue(int slot)
        {
            try
            {
                string code=server.Issue(slot).Encode();
                RefreshAccess();
                using(var f=new Form())
                {
                    Style(f,"Личное приглашение",685,260);f.AutoScroll=true;
                    var field=Field(410,192,true);field.ReadOnly=true;field.Text=code;
                    var copy=Button("Скопировать",()=>{
                        try{Clipboard.SetText(code);notice.Text="Приглашение скопировано. Очистите буфер после отправки.";f.Close();}
                        catch{field.UseSystemPasswordChar=false;field.Focus();field.SelectAll();}
                    },true);
                    f.Controls.Add(Row(Button("Закрыть",f.Close)));
                    f.Controls.Add(Row(field,copy));
                    f.Controls.Add(Row(CoopLobby.Note("Действует 15 минут для одного входа. Новое приглашение заменяет предыдущее. После входа используйте «Вернуться».",620)));
                    f.Controls.Add(Banner("Место "+slot+"   /   Передайте код только этому гостю"));
                    f.ShowDialog(this);
                }
            }
            catch(Exception) {notice.Text="Нельзя выдать приглашение. Проверьте место и доступность сохранения.";}
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){timer.Stop();timer.Dispose();Stop();}
            base.Dispose(disposing);
        }
    }
}
