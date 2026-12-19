using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopLobby
    {
        readonly TextBox hostName=Field(),hostPin=Field(124,40,true),invite=Field(555,256,true);
        readonly ComboBox hostClub=Choice(Directory24.Names,210),capacity=Choice(new[]{"2 менеджера","3 менеджера","4 менеджера"},158);
        readonly Label destination=Label("",11,true),localPath=CoopLobby.Note("");
        readonly LanRoutes routes;
        LanPicker picker;
        LanAdapter preview;
        LanInvite target;
        LanFault lastError;
        Button connect;

        partial void NetworkTabs()
        {
            if(!guestOnly)HostTab();
            JoinTab();
        }
        void HostTab()
        {
            picker=new LanPicker(routes,routes==LanRoutes.Windows?LanPreference.Last():null);
            var create=Page("Создать LAN");
            var start=Button("Открыть партию",()=>Guard(CreateHost),true);
            picker.SelectionChanged=()=>start.Enabled=picker.Selected!=null;
            picker.SelectionChanged();
            create.Controls.Add(Row(start,Button("Диагностика подключения",()=>{
                using(var f=new LanDiagnosticWindow(routes,picker.Selected,(int)picker.Port.Value,false))f.ShowDialog(this);
            })));
            create.Controls.Add(Row(picker.Help));
            create.Controls.Add(Row(picker.Items,picker.Refresh));
            create.Controls.Add(Row(Label("2   Выберите сеть",12,true),Label("Порт TCP"),picker.Port));
            create.Controls.Add(Row(Label("Код хоста"),hostPin,Note("От 4 знаков. Нужен для загрузки партии. Гостям его не сообщайте.",510)));
            create.Controls.Add(Row(Label("Имя"),hostName,Label("Клуб"),hostClub,Label("Всего"),capacity));
            create.Controls.Add(Row(Label("1   Настройте партию",12,true),Note("В число участников входит хост.")));
            hostName.Text="Хост";

        }
        void JoinTab()
        {
            var join=Page("Войти в LAN");
            invite.Name="HO2";
            invite.TextChanged+=(a,b)=>{if(Tabs.Enabled)Preview();};
            connect=Button("Подключиться",Join,true);
            join.Controls.Add(Row(Note("При повторном входе используйте HO2 своего места. Если хост сменил адрес или порт, попросите его заново скопировать приглашение.")));
            join.Controls.Add(Row(connect,Button("Диагностика подключения",()=>GuestDiagnostics(this)),Button("Обновить адаптеры",Preview)));
            join.Controls.Add(Row(localPath));
            join.Controls.Add(Row(destination));
            join.Controls.Add(Row(invite,Button("Вставить",()=>{
                try {invite.Text=Clipboard.GetText().Trim();}
                catch(System.Runtime.InteropServices.ExternalException){status.Text="Буфер обмена занят. Вставьте HO2 с помощью Ctrl+V.";}
            })));
            join.Controls.Add(Row(Note("Адрес и порт уже внутри. Для Hamachi или Radmin VPN оба ПК должны быть в одной виртуальной сети.")));
            join.Controls.Add(Row(Label("Вставьте личное приглашение HO2",12,true)));
            Preview();
        }

        void Preview()
        {
            lastError=null;preview=null;target=null;status.Text="";
            destination.ForeColor=Ink;
            destination.Text="Ожидаем приглашение";
            localPath.Text="После вставки здесь появятся адрес хоста и выбранный маршрут.";
            if(!string.IsNullOrWhiteSpace(invite.Text))
            {
                try
                {
                    target=new LanInvite(invite.Text);
                    destination.Text="Хост  ·  "+target.Location;
                    preview=target.Resolve(routes);
                    localPath.Text="На этом ПК  ·  "+preview;
                    destination.ForeColor=Mint;
                }
                catch(LanFault e)
                {
                    lastError=e;localPath.Text=e.Message;
                    if(target==null)destination.Text="Проверьте приглашение";
                    destination.ForeColor=Color.Firebrick;
                }
            }
            connect.Enabled=preview!=null;
        }
        void GuestDiagnostics(Form owner)
        {
            using(var f=new LanDiagnosticWindow(routes,preview,0,false,target,lastError,true))f.ShowDialog(owner);
        }
        bool ChangeNetwork(CoopDesk desk,LanPeer peer)
        {
            using(var f=new LanRecovery(routes,target,peer))
            {
                if(f.ShowDialog(desk)!=DialogResult.OK)return false;
                // Keep the lobby in sync without resolving to a different
                // interface after the user has confirmed this one.
                invite.Text=f.ConfirmedText;
                target=f.Confirmed;
                preview=peer.Binding;
                lastError=null;
                localPath.Text="На этом ПК  ·  "+preview;
                destination.Text="Хост  ·  "+target.Location;
                destination.ForeColor=Mint;
                connect.Enabled=true;
                return true;
            }
        }

        void CreateHost()
        {
            var chosen=picker.Require();
            var owner=new Registration { Name=hostName.Text,Club=Directory24.At(hostClub.SelectedIndex),Pin=hostPin.Text };
            using(var s=Session.Create(Fresh("LAN"),capacity.SelectedIndex+2,true,new[]{owner}))
            {
                hostPin.Clear();
                PlayHost(s,s.Enter(0,owner.Pin),chosen,true);
            }
        }
        partial void ResumeNetwork(Session s)
        {
            UseWaitCursor=false;
            using(var pass=new PassScreen(s,0))
            {
                if(pass.ShowDialog(this)!=DialogResult.OK)return;
                if(s.Closed)throw new InvalidOperationException("Хост окончательно закрыл эту партию.");
                if(s.Direct){PlayInternet(s,pass.User);return;}
                picker.Reload();
                PlayHost(s,pass.User,picker.Selected,false);
            }
        }
        void PlayHost(Session s,Authority owner,LanAdapter chosen,bool open)
        {
            using(var access=new LanAccess(s,chosen,(int)picker.Port.Value,routes))
            {
                UseWaitCursor=false;
                if(open)access.Open();
                access.ShowDialog(this);
                CoopDesk desk=null;
                using(desk=new CoopDesk(q=>s.Handle(owner,q),true,false,()=>access.ShowDialog(desk)))
                {
                    desk.HostNetwork=access;
                    desk.ShowDialog(this);
                }
            }
            picker.RestoreLast();
        }

        async void Join()
        {
            if(preview==null || target==null)return;
            Tabs.Enabled=false;status.Text="Проверяем хоста и версию…";lastError=null;
            try
            {
                using(var peer=new LanPeer(target,preview))await GuestDesk(peer);
                status.Text="";
            }
            catch(Exception e)
            {
                lastError=LanFault.Map(e);
                status.Text=lastError.Message;
            }
            finally { if(!IsDisposed)Tabs.Enabled=true; }
        }
        async Task GuestDesk(LanPeer peer)
        {
            var r=await Task.Run(()=>peer.Call(new Query {Kind="sync"}));
            if(IsDisposed)return;
            if(r.Lobby!=null && peer.IsInternet)ClearTicket();
            while(r.Lobby!=null)
            {
                using(var pick=new Form())
                {
                    Style(pick,"Выбор клуба",624,235);
                    var name=Field(152);
                    var ids=r.Available24??Array.Empty<int>();
                    if(ids.Length==0)throw new IOException("Нет свободных клубов.");
                    var club=Choice(ids.Select(key=>Directory24.Label(Registry7.Slot(key))),220);
                    pick.Controls.Add(Label(r.Result.Text).DockTop());
                    pick.Controls.Add(Row(Label("Имя"),name,club,Button("Войти",()=>pick.DialogResult=DialogResult.OK,true)));
                    pick.Controls.Add(Label("Заняты   "+string.Join(", ",r.Lobby.Select(x=>Team(x.Club)))).DockTop());
                    pick.Controls.Add(Banner("Выберите свободный клуб"));
                    if(pick.ShowDialog(this)!=DialogResult.OK)return;
                    var q=new Query {Kind="join",Name=name.Text,Club=ids[club.SelectedIndex]};
                    r=await Task.Run(()=>peer.Call(q));
                }
            }
            if(!r.Result.Ok)throw new IOException(r.Result.Text);
            status.Text="";
            using(var f=new CoopDesk(peer.Call,false,false,null))
            {
                if(!peer.IsInternet)
                {
                    Func<bool> change=null;
                    if(target.Address!=null)change=()=>ChangeNetwork(f,peer);
                    f.GuestNetwork(()=>GuestDiagnostics(f),e=>lastError=LanFault.Map(e),change);
                }
                f.ShowDialog(this);
            }
        }
    }
}
