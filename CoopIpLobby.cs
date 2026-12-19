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
        Button back,forget;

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
            var page=Page("Прямой IP");
            page.Name="IP";
            back=AccessButton("Вернуться",()=>ConnectInternet(true));
            forget=AccessButton("Забыть место",()=>{
                if(MessageBox.Show(this,"Удалить ключ на этом ПК? Для возврата понадобится помощь хоста.",
                    "Забыть место",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                Guard(()=>{GuestKeys.Forget(keys[savedKeys.SelectedIndex]);LoadKeys();});
            });
            page.Controls.Add(Row(Label("Мои места"),savedKeys,back,forget));
            page.Controls.Add(Row(Label("Приглашение"),ipInvite,Button("Войти по IP",()=>ConnectInternet(false),true)));
            page.Controls.Add(Row(Label("IPv4 хоста"),ipAddress,Label("Порт"),ipPort));
            page.Controls.Add(Row(Label("Гость",12,true),Note("Первый вход по приглашению. Ключ возврата хранится в вашем профиле Windows.",580)));
            if(!guestOnly)
            {
                page.Controls.Add(Row(Button("Создать партию",NewInternet,true),
                    Note("Приём выключен. Для существующей партии откройте «Продолжить».",495)));
                page.Controls.Add(Row(Label("Хост",12,true),Note("Выберите клуб и выдайте каждому гостю отдельное приглашение.",580)));
            }
            var warning=Note("Прямое подключение по IP. Хост и гость видят IP друг друга. Для Hamachi и Radmin VPN используйте вкладки LAN.");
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
            savedKeys.DropDownWidth=Math.Max(savedKeys.Width,380);
            foreach(var key in keys)savedKeys.Items.Add(key.Label+"  ·  "+File.GetLastWriteTime(key.LocalFile).ToString("dd.MM HH:mm"));
            savedKeys.SelectedIndex=0;
            savedKeys.Enabled=back.Enabled=forget.Enabled=keys.Length>0;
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
                var club=Choice(Directory24.Names,218);
                var total=Choice(new[]{"2 менеджера","3 менеджера","4 менеджера"},175);
                f.Controls.Add(Row(Button("Создать без подключения",()=>f.DialogResult=DialogResult.OK,true),Button("Отмена",f.Close)));
                f.Controls.Add(Row(Label("Всего с хостом"),total));
                f.Controls.Add(Row(Label("Личный код"),pin,Note("От 4 знаков. Нужен для загрузки.",290)));
                f.Controls.Add(Row(Label("Имя"),name,Label("Клуб"),club));
                f.Controls.Add(Banner("Карьера сохраняется у хоста"));
                if(f.ShowDialog(this)!=DialogResult.OK)return;
                Guard(()=>{
                    var owner=new Registration {Name=name.Text,Pin=pin.Text,Club=Directory24.At(club.SelectedIndex)};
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
                if(s.Closed)return;
                CoopDesk desk=null;
                using(desk=new CoopDesk(q=>s.Handle(owner,q),true,false,()=>{
                    access.ShowDialog(desk);
                    if(s.Closed)desk.Close();
                }))desk.ShowDialog(this);
            }
        }
    }

    internal sealed class IpAccess : Form
    {
        readonly Session room;
        readonly ComboBox bind;
        readonly LanPicker picker;
        readonly NumericUpDown port;
        readonly Button toggle;
        readonly Button[] actions,revoke;
        readonly Label[] rows;
        readonly Label state=Label("",11,true),notice=CoopLobby.Note("");
        readonly Timer timer=new Timer { Interval=1500 };
        LanHost server;

        internal IpAccess(Session s)
        {
            room=s;
            Style(this,"Доступ по IP",880,610);
            MinimumSize=new Size(650,460);AutoScroll=true;
            picker=new LanPicker(LanRoutes.Windows,LanPreference.Last(true),true);
            bind=picker.Items;port=picker.Port;port.Value=41532;
            toggle=Button("Открыть приём",Toggle,true);
            picker.SelectionChanged=RefreshAccess;
            actions=new Button[room.Capacity];
            revoke=new Button[room.Capacity];
            rows=new Label[room.Capacity];
            Controls.Add(Row(notice));
            var end=Button("Завершить партию…",End);
            end.BackColor=Color.FromArgb(146,50,53);
            Controls.Add(Row(Button("В кабинет",()=>DialogResult=DialogResult.OK,true),end));
            for(int i=room.Capacity-1;i>=1;i--)
            {
                int slot=i;
                rows[i]=Label("");rows[i].MaximumSize=new Size(385,0);
                actions[i]=CoopLobby.AccessButton("Пригласить",()=>Issue(slot));
                revoke[i]=CoopLobby.AccessButton("Отозвать",()=>Remove(slot));
                Controls.Add(Row(actions[i],revoke[i],rows[i]));
            }
            var host=room.Roster().First(x=>x.Slot==0);
            Controls.Add(Row(Label("Участники",11,true),Label("Хост  ·  "+host.Name+" / "+Team(host.Club))));
            Controls.Add(Row(CoopLobby.Note("Сообщите гостю доступный извне IPv4 и порт отдельно. Адрес интерфейса за роутером может отличаться. Игра не меняет настройки доступа.")));
            Controls.Add(Row(Label("TCP"),port,toggle));
            Controls.Add(Row(bind,picker.Refresh));
            Controls.Add(Row(state));
            Controls.Add(Row(CoopLobby.Note("После открытия хост и гость видят IP друг друга. Передавайте приглашения только лично. Выход из кабинета отключит гостей.")));
            Controls.Add(Banner("Закрытая партия   /   "+s.Model.Room.Id.Substring(0,8)));
            timer.Tick+=(a,b)=>RefreshAccess();
            VisibleChanged+=(a,b)=>{if(!Disposing && !IsDisposed){timer.Enabled=Visible;if(Visible)RefreshAccess();}};
            RefreshAccess();
        }
        void Toggle()
        {
            notice.Text="";
            if(server!=null)Stop();
            else
            {
                try
                {
                    var selected=picker.Require();
                    server=new LanHost(room,selected.Ip,(int)port.Value,true);
                    LanPreference.Save(selected,true);
                }
                catch(LanFault e){notice.Text=e.Message;}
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
            if(room.Closed)return;
            bool open=server!=null;
            state.Text=open?"Приём открыт   ·   "+server.Endpoint:"Приём закрыт";
            if(picker.Selected?.LocalPC==true)state.Text+="   ·   Только на этом ПК";
            state.ForeColor=open?Mint:Ink;
            toggle.Text=open?"Закрыть приём":"Открыть приём";
            port.Enabled=bind.Enabled=picker.Refresh.Enabled=!open;
            toggle.Enabled=open || picker.Selected!=null;
            var roster=room.Roster();
            for(int i=1;i<room.Capacity;i++)
            {
                var member=roster.FirstOrDefault(m=>m.Slot==i);
                rows[i].Text="№ "+i+"  ·  "+(member==null?"Выбор клуба":member.Name+" / "+Team(member.Club))+"  ·  "+room.AccessStatus(i);
                bool assigned=room.MayReturn(i);
                actions[i].Text=member==null?"Пригласить":"Восстановить";
                actions[i].Enabled=open && !assigned;
                revoke[i].Enabled=assigned || room.Pending(i);
                revoke[i].Text=assigned?"Исключить":"Отозвать";
            }
        }
        bool Confirm(string message)
        {
            return MessageBox.Show(this,message,"Управление доступом",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        void Remove(int slot)
        {
            bool exclude=revoke[slot].Text=="Исключить";
            if(exclude && !Confirm("Отключить гостя № "+slot+" и отменить его ключ возврата? Клуб останется закреплён за ним."))return;
            try
            {
                if(server!=null)server.RemoveAccess(slot,exclude);
                else
                {
                    room.RemoveAccess(slot,exclude);
                    IpAudit.Record(exclude?IpEvent.Exclude:IpEvent.Revoke,true,false,slot);
                }
                notice.Text=exclude?"Гость отключён. Его ключ больше не действует.":"Приглашение отозвано.";
            }
            catch(Exception){notice.Text="Статус изменился или запись не удалась. Проверьте место ещё раз.";}
            RefreshAccess();
        }
        void End()
        {
            if(!Confirm("Завершить эту партию навсегда? Все подключения закроются, вернуться в эту партию будет нельзя. Для паузы выберите «Закрыть приём»."))return;
            Stop();
            try {room.EndInternet();IpAudit.Record(IpEvent.End,true,false);DialogResult=DialogResult.Abort;}
            catch(Exception){notice.Text="Приём остановлен. Окончательное закрытие не записано.";RefreshAccess();}
        }
        void Issue(int slot)
        {
            try
            {
                var member=room.Roster().FirstOrDefault(m=>m.Slot==slot);
                if(member!=null && !Confirm("Восстановить доступ к клубу «"+Team(member.Club)+"» и его личным данным? Передайте приглашение только прежнему менеджеру."))return;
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
