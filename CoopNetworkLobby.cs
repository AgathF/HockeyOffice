using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopLobby
    {
        readonly TextBox hostName=Field(),hostPin=Field(124,40,true),invite=Field(570,256,true);
        readonly ComboBox hostClub=Choice(Hockey.OpeningClubs,176),capacity=Choice(new[]{"2 менеджера","3 менеджера","4 менеджера"},158);
        readonly NumericUpDown port=Number(1024,65535,41531);
        ComboBox addresses;
        IPAddress[] options;
        Button connect;

        partial void NetworkTabs()
        {
            options=Frames.Addresses();
            addresses=Choice(options.Select(x=>IPAddress.IsLoopback(x)?"127.0.0.1 · TCP на этом ПК":"LAN · "+x)
                .Concat(new[]{"На этом ПК · каналы Windows"}),265);
            if(options.Length==1)addresses.SelectedIndex=options.Length;
            addresses.SelectedIndexChanged+=(a,b)=>port.Enabled=addresses.SelectedIndex!=options.Length;
            port.Enabled=addresses.SelectedIndex!=options.Length;
            var create=Page("Создать LAN");
            create.Controls.Add(Row(Button("Открыть партию",()=>Guard(CreateHost),true)));
            create.Controls.Add(Row(Label("Имя"),hostName,hostClub,Label("Код хоста"),hostPin));
            create.Controls.Add(Label("Код от 4 знаков нужен хосту для продолжения. Друзьям вы выдадите отдельные приглашения.").DockTop());
            create.Controls.Add(Row(Label("Подключение"),addresses,Label("Порт"),port));
            create.Controls.Add(Row(Label("Всего вместе с хостом"),capacity));
            create.Controls.Add(Label("Для двух ПК выберите IPv4 общей локальной сети.",12,true).DockTop());
            hostName.Text="Хост";
            var join=Page("Войти в LAN");
            connect=Button("Подключиться",Join,true);
            join.Controls.Add(Row(connect));
            join.Controls.Add(Row(invite));
            join.Controls.Add(Label("Вставьте личное приглашение HO2. Для возврата в свой клуб используйте тот же код.").DockTop());
            join.Controls.Add(Label("Приглашение от хоста",12,true).DockTop());
        }
        IPAddress SelectedAddress { get { return addresses.SelectedIndex==options.Length ? null : options[addresses.SelectedIndex]; } }
        void CreateHost()
        {
            var owner=new Registration { Name=hostName.Text,Club=hostClub.SelectedIndex,Pin=hostPin.Text };
            using(var s=Session.Create(Fresh("LAN"),capacity.SelectedIndex+2,true,new[]{owner}))
            {
                hostPin.Clear();
                PlayHost(s,s.Enter(0,owner.Pin));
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
                using(var f=new Form())
                {
                    Style(f,"Возобновить партию",600,205);
                    var ip=Choice(addresses.Items.Cast<string>(),266);
                    ip.SelectedIndex=addresses.SelectedIndex;
                    var number=Number(1024,65535,(int)port.Value);
                    f.Controls.Add(Row(Button("Запустить хост",()=>f.DialogResult=DialogResult.OK,true)));
                    f.Controls.Add(Row(ip,Label("Порт"),number));
                    f.Controls.Add(Banner("Для прежних кодов выберите тот же адрес и порт"));
                    if(f.ShowDialog(this)!=DialogResult.OK)return;
                    addresses.SelectedIndex=ip.SelectedIndex;port.Value=number.Value;
                }
                PlayHost(s,pass.User);
            }
        }
        void PlayHost(Session s,Authority owner)
        {
            using(var server=new LanHost(s,SelectedAddress,(int)port.Value))
            {
                UseWaitCursor=false;
                Action show=()=>Invitations(server.Invites);
                show();
                using(var f=new CoopDesk(q=>s.Handle(owner,q),true,false,show))
                    f.ShowDialog(this);
            }
        }
        void Invitations(string[] codes)
        {
            using(var f=new Form())
            {
                Style(f,"Приглашения",770,340);
                f.Controls.Add(Row(Button("В кабинет",f.Close,true)));
                for(int i=codes.Length-1;i>=0;i--)
                {
                    string value=codes[i];
                    var input=Field(440,256);input.ReadOnly=true;input.Text=value;
                    f.Controls.Add(Row(Label("Гость "+(i+1)),input,Button("Копировать",()=>{
                        try{Clipboard.SetText(value);input.SelectAll();input.Focus();}
                        catch{input.Focus();input.SelectAll();MessageBox.Show(f,"Нажмите Ctrl+C для копирования.");}
                    })));
                }
                f.Controls.Add(Label("Храните коды до конца карьеры. Каждый даёт доступ к одному клубу.").DockTop());
                f.Controls.Add(Banner("Передайте каждому другу только его приглашение"));
                f.ShowDialog(this);
            }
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
                    var ids=Hockey.Teams.Where(i=>r.Lobby.All(x=>x.Club!=i)).ToArray();
                    var club=Choice(ids.Select(Team),205);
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
            using(var f=new CoopDesk(peer.Call,false,false,null))f.ShowDialog(this);
        }

        async void Join()
        {
            connect.Enabled=false;status.Text="Подключаемся…";
            try
            {
                using(var peer=new LanPeer(invite.Text))
                {
                    await GuestDesk(peer);
                }
            }
            catch(Exception e) { status.Text="Не удалось войти. "+e.GetBaseException().Message; }
            finally { if(!IsDisposed){connect.Enabled=true;if(status.Text=="Подключаемся…")status.Text="";} }
        }
    }
}
