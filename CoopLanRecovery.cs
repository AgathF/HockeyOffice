using System;
using System.Drawing;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // A disconnected desk retains its pending Order. This dialog only changes
    // the TCP endpoints. It never authenticates, sends an order or opens a port.
    internal sealed class LanRecovery : Form
    {
        readonly LanRoutes routes;
        readonly LanInvite previous;
        readonly LanPeer peer;
        readonly TextBox replacement=Field(490,256,true);
        readonly Label host=Label("",11,true),local=CoopLobby.Note("",685);
        readonly Label advice=CoopLobby.Note("",685);
        readonly Button confirm;
        LanAdapter candidate;
        internal LanInvite Confirmed {get;private set;}
        internal string ConfirmedText {get;private set;}

        internal LanRecovery(LanRoutes routes,LanInvite previous,LanPeer peer)
        {
            this.routes=routes;this.previous=previous;this.peer=peer;
            Style(this,"Восстановление связи",749,438);
            MinimumSize=new Size(620,410);AutoScroll=true;
            replacement.Name="Новый HO2";
            replacement.TextChanged+=(a,b)=>Preview();
            confirm=Button("Вернуться в клуб",Apply,true);
            Controls.Add(Row(confirm,Button("Обновить адаптеры",Preview),Button("Отмена",Close)));
            Controls.Add(Row(advice));
            Controls.Add(Row(local));
            Controls.Add(Row(host));
            Controls.Add(Row(replacement,Button("Вставить HO2",Paste)));
            Controls.Add(Row(CoopLobby.Note("Если хост сменил адрес или порт, вставьте новый HO2 своего места. Если менялась только ваша сеть, оставьте поле пустым.",685)));
            Controls.Add(Row(Label("Прежний хост",10,true),Label(previous.Location),
                Label("Ваш прежний адрес",10,true),Label(peer.Binding.Ip.ToString())));
            Controls.Add(Banner("Возвращение в свой клуб"));
            Preview();
        }
        void Paste()
        {
            try {replacement.Text=Clipboard.GetText().Trim();}
            catch(System.Runtime.InteropServices.ExternalException)
            {
                advice.ForeColor=Color.Firebrick;
                advice.Text="Буфер обмена занят. Вставьте HO2 с помощью Ctrl+V.";
                replacement.Focus();
            }
        }
        void Problem(LanFault fault)
        {
            confirm.Enabled=false;
            advice.ForeColor=Color.Firebrick;
            advice.Text=fault.Message;
        }
        void Preview()
        {
            confirm.Enabled=false;
            candidate=null;Confirmed=null;
            local.Text="";host.Text="Проверьте приглашение";
            try
            {
                var next=string.IsNullOrWhiteSpace(replacement.Text)?previous:new LanInvite(replacement.Text);
                next.CheckReturn(previous.Pin,previous.Token);
                host.Text="Хост  ·  "+next.Location;
                candidate=next.Resolve(routes);
                local.Text="На этом ПК  ·  "+candidate;
                advice.ForeColor=Mint;
                advice.Text="Сверьте оба адреса. При возврате игра проверит хоста и сверит последнее решение.";
                Confirmed=next;
                confirm.Enabled=true;
            }
            catch(LanFault e){Problem(e);}
        }
        void Apply()
        {
            if(candidate==null || Confirmed==null)return;
            try
            {
                peer.Rebind(Confirmed,candidate,routes);
                ConfirmedText=LanInvite.Encode(Confirmed.Location,Confirmed.Pin,Confirmed.Token);
                DialogResult=DialogResult.OK;
            }
            catch(LanFault e){Problem(e);}
        }
    }
}
