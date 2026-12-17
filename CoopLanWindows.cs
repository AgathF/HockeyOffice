using System;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed class LanPicker
    {
        internal readonly ComboBox Items=Choice(new string[0],478);
        internal readonly NumericUpDown Port=Number(1024,65535,41531);
        internal readonly Label Help=CoopLobby.Note("");
        internal readonly Button Refresh;
        internal Action SelectionChanged;
        readonly LanRoutes routes;
        readonly bool direct;
        string last;
        internal LanAdapter Selected {get {return Items.SelectedItem as LanAdapter;}}
        internal LanPicker(LanRoutes routes,string previous,bool direct=false)
        {
            this.routes=routes;this.direct=direct;last=previous;
            Items.Name="LAN adapters";
            Items.DropDownWidth=645;
            Refresh=Button("Обновить адаптеры",Reload);
            Items.SelectedIndexChanged+=(a,b)=>{Describe();SelectionChanged?.Invoke();};
            Reload();
        }
        internal void RestoreLast()
        {
            last=LanPreference.Last(direct);
            Items.SelectedIndex=-1;
            Reload();
        }
        internal void Reload()
        {
            last=Selected?.Key??last;
            Items.Items.Clear();
            try
            {
                var entries=routes.List(direct);
                Items.Items.AddRange(entries);
                Items.SelectedIndex=Array.FindIndex(entries,x=>x.Key==last);
                Describe();
                if(Selected==null && last!=null)
                    Help.Text="Прошлый адаптер или его адрес недоступен. Выберите подключение заново.";
            }
            catch(LanFault e){Help.Text=e.Message;}
            finally {if(Selected==null)SelectionChanged?.Invoke();}
        }
        void Describe()
        {
            var a=Selected;
            Port.Enabled=a!=null && a.Kind!=LanKind.Pipe;
            if(a==null)Help.Text="Выберите сеть. Если нет Hamachi или Radmin VPN, включите клиент и обновите список.";
            else if(a.Virtual)Help.Text="Оба ПК должны быть в одной сети "+a.Title+". Проверьте, что друг виден в клиенте VPN.";
            else if(a.LocalPC)Help.Text="Только для отдельных окон на этом ПК. Для игры по очереди выберите «Один ПК».";
            else Help.Text="Для домашней сети подключите оба ПК к одной локальной сети. Гость войдёт по приглашению HO2.";
        }
        internal LanAdapter Require()
        {
            return routes.Check(Selected,direct);
        }
    }

    internal sealed class LanDiagnosticWindow : Form
    {
        readonly LanReport report;
        readonly Label result=Label("",10,true);
        readonly TextBox details=TextArea();
        readonly Button probe,copy;
        readonly LanInvite target;
        bool busy;

        // This form is passive until the guest explicitly requests a check of
        // the one address shown here. Host diagnostics never bind a socket.
        internal LanDiagnosticWindow(LanRoutes routes,LanAdapter adapter,int port,bool listening,
            LanInvite target=null,LanFault failure=null,bool guest=false,Func<IPEndPoint[]> listeners=null)
        {
            this.target=target;
            report=new LanReport {Host=!guest,Listening=listening,Adapter=adapter};
            Style(this,"Диагностика подключения",790,450);
            MinimumSize=new Size(650,425);AutoScroll=true;
            probe=Button("Проверить хоста",Probe,true);
            copy=Button("Скопировать отчёт",Copy);
            var controls=Row(probe,copy,Button("Закрыть",Close));
            controls.Dock=DockStyle.Bottom;
            var endpoint=guest?target?.Location:adapter?.Ip==null?null:new IPEndPoint(adapter.Ip,port).ToString();
            try
            {
                if(target!=null && adapter==null)adapter=report.Adapter=target.Resolve(routes);
                if(adapter!=null){routes.Check(adapter);report.CheckedLocal=true;}
                if(guest)
                {
                    if(target==null)throw failure??new LanFault("format");
                    if(target.Address!=null)
                    {
                        routes.To(target.Address,adapter,adapter.Ip);
                        report.CheckedRoute=true;
                    }
                }
                else
                {
                    if(adapter==null)throw failure??new LanFault("select");
                    if(!listening && adapter.Ip!=null)
                    {
                        var active=listeners!=null?listeners():IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
                        if(active.Any(x=>x.Port==port && (x.Address.Equals(adapter.Ip) || x.Address.Equals(IPAddress.Any))))
                            throw new LanFault("port");
                    }
                }
                report.Error=failure;
            }
            catch(Exception e){report.Error=LanFault.Map(e);}
            probe.Visible=guest && target?.Address!=null && report.CheckedRoute;
            result.MaximumSize=new Size(730,0);
            details.TabStop=false;
            Controls.Add(details);
            Controls.Add(Row(result));
            Controls.Add(Row(CoopLobby.Note(guest?
                "Проверка хоста отправит только приветствие игры. Секрет HO2 останется на этом ПК.":
                "Проверка локальная. Доступ извне и правила защиты она не проверяет.")));
            Controls.Add(Row(Label(guest?"Хост из HO2":"Выбор хоста",10,true),Label(endpoint??"—")));
            var description=adapter==null?"Нет подходящего адаптера":
                report.CheckedLocal?adapter.ToString():adapter.Title+"  ·  выбранная привязка недоступна";
            Controls.Add(Row(Label("На этом ПК",10,true),CoopLobby.Note(description,580)));
            Controls.Add(Banner("Диагностика   /   "+(guest?"Гость":"Хост")));
            Controls.Add(controls);
            FormClosing+=(a,b)=>b.Cancel=busy;
            Draw();
        }
        void Draw()
        {
            result.ForeColor=report.Error==null?Mint:Color.Firebrick;
            result.Text=report.Error?.Message??(report.Probed?"Хост ответил. Отпечаток и версия совпали.":
                report.Host?(report.Listening?"Приём открыт.":"Конфликт не обнаружен. Приём ещё не открыт."):
                "Формат HO2 подходит. Связь с хостом ещё не проверена.");
            details.Text=report.SafeText();
        }
        async void Probe()
        {
            if(busy || target==null || !report.CheckedRoute)return;
            busy=true;probe.Enabled=copy.Enabled=false;
            result.Text="Проверяем соединение и подлинность хоста…";
            report.Error=null;report.Probed=false;
            try
            {
                await Task.Run(()=>{using(var peer=new LanPeer(target,report.Adapter))peer.Probe();});
                report.Probed=true;
            }
            catch(Exception e)
            {
                report.Error=LanFault.Map(e);
                if(new[]{"down","changed","vpn","route"}.Contains(report.Error.Code))report.CheckedRoute=false;
                if(report.Error.Code=="down" || report.Error.Code=="changed")report.CheckedLocal=false;
            }
            finally
            {
                busy=false;
                if(!IsDisposed){copy.Enabled=true;probe.Enabled=report.CheckedRoute;Draw();}
            }
        }
        void Copy()
        {
            try {Clipboard.SetText(report.SafeText());copy.Text="Отчёт скопирован";}
            catch(System.Runtime.InteropServices.ExternalException){details.Focus();details.SelectAll();copy.Text="Нажмите Ctrl+C";}
        }
    }

    // One instance survives closing the invitation dialog and stays under the
    // desk's using scope. Never re-bind or swap an adapter without the host.
    internal sealed class LanAccess : Form
    {
        readonly Session room;
        readonly LanRoutes routes;
        readonly LanPicker picker;
        readonly Timer timer=new Timer {Interval=1900};
        readonly Button toggle;
        readonly Label state=Label("",11,true),notice=CoopLobby.Note(""),count=Label("",10,true);
        readonly Label[] rows;
        readonly Button[] copy;
        LanHost server;
        LanAdapter active;
        LanFault failure;
        internal string Summary
        {
            get {return server==null?"Приём остановлен. Откройте «Приглашения» для восстановления.":
                active.Title+(server.Endpoint==null?"":" · "+server.Endpoint)+" · приём открыт";}
        }
        internal LanAccess(Session session,LanAdapter chosen,int port,LanRoutes routes)
        {
            room=session;this.routes=routes;
            Style(this,"Менеджеры и приглашения",890,551);MinimumSize=new Size(710,485);AutoScroll=true;
            picker=new LanPicker(routes,chosen?.Key);
            picker.Port.Value=port;
            rows=new Label[room.Capacity];
            copy=new Button[room.Capacity];
            toggle=Button("Открыть приём",Toggle,true);
            Controls.Add(Row(notice));
            Controls.Add(Row(Button("В кабинет",()=>DialogResult=DialogResult.OK,true),
                Button("Диагностика подключения",()=>{
                    using(var f=new LanDiagnosticWindow(routes,picker.Selected,(int)picker.Port.Value,server!=null,null,failure))f.ShowDialog(this);
                })));
            Controls.Add(Row(CoopLobby.Note("Отправьте каждому гостю только его HO2. Для возврата в клуб понадобится тот же секрет.",830)));
            for(int i=room.Capacity-1;i>=1;i--)
            {
                int slot=i;
                rows[i]=Label("");rows[i].MaximumSize=new Size(505,0);
                copy[i]=CoopLobby.AccessButton("Скопировать HO2",()=>Copy(slot));
                Controls.Add(Row(copy[i],rows[i]));
            }
            Controls.Add(Row(count));
            Controls.Add(Row(picker.Help));
            Controls.Add(Row(Label("TCP"),picker.Port,toggle,state));
            Controls.Add(Row(picker.Items,picker.Refresh));
            Controls.Add(Banner("Совместная карьера   /   Приглашения"));
            picker.SelectionChanged=()=>{if(server==null){failure=null;Render();}};
            picker.Port.ValueChanged+=(a,b)=>{if(server==null)failure=null;};
            timer.Tick+=(a,b)=>MonitorBinding();
            Render();
        }
        internal void Open()
        {
            if(server!=null)return;
            try
            {
                active=picker.Require();
                server=new LanHost(room,active.Ip,(int)picker.Port.Value,false,active);
                LanPreference.Save(active);
                failure=null;
                notice.Text="При смене адреса или порта отправьте обновлённые HO2 прежним менеджерам.";
            }
            catch(Exception e)
            {
                failure=e is LanFault || e is System.Net.Sockets.SocketException?LanFault.Map(e):new LanFault("open");
                notice.Text=failure.Message;
            }
            Render();timer.Start();
        }
        void Toggle()
        {
            if(server==null){Open();return;}
            if(MessageBox.Show(this,"Отключить гостей? Клубы и сохранение останутся за менеджерами.",
                "Закрыть приём",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            Stop(new LanFault("closed"));
        }
        void Stop(LanFault why)
        {
            server?.Dispose();server=null;
            if(why.Code!="closed")picker.Reload();
            failure=why;
            notice.Text=why.Message;
            Render();
        }
        void MonitorBinding()
        {
            if(server!=null)
            {
                try {routes.Check(active);}
                catch(LanFault e){Stop(e);return;}
            }
            if(Visible)Render();
        }
        void Render()
        {
            bool open=server!=null;
            picker.Items.Enabled=picker.Refresh.Enabled=!open;
            picker.Port.Enabled=!open && picker.Selected?.Ip!=null;
            toggle.Enabled=open || picker.Selected!=null;
            toggle.Text=open?"Закрыть приём":"Открыть приём";
            state.ForeColor=open?Mint:Color.Firebrick;
            state.Text=open?"Приём открыт  ·  "+active.Title+(server.Endpoint==null?"":"  ·  "+server.Endpoint):"Приём закрыт";
            var seats=room.Roster();
            var host=seats.First(m=>m.Slot==0);
            count.Text="Участники "+seats.Length+" / "+room.Capacity+"    ·    "+
                (seats.Length==room.Capacity?"Партия заполнена":"Свободно "+(room.Capacity-seats.Length))+
                "    ·    Хост  "+host.Name+" / "+Team(host.Club)+(host.Ready?"  ·  готов":"  ·  не готов");
            for(int i=1;i<room.Capacity;i++)
            {
                var member=seats.FirstOrDefault(m=>m.Slot==i);
                bool present=open && room.LanPresent(i);
                rows[i].Text="Гость "+i+"   ·   "+(member==null?(present?"Выбирает клуб":"Место свободно"):
                    member.Name+" / "+Team(member.Club)+(present?"  ·  в сети":"  ·  нет связи")+(member.Ready?"  ·  готов":"  ·  не готов"));
                rows[i].ForeColor=present?Mint:Ink;
                copy[i].Enabled=open;
            }
        }
        void Copy(int slot)
        {
            if(server==null)return;
            MonitorBinding();
            if(server==null)return;
            try
            {
                Clipboard.SetText(server.Invites[slot-1]);
                notice.Text="HO2 гостя "+slot+" скопирован. Передайте его лично и очистите буфер обмена.";
            }
            catch(System.Runtime.InteropServices.ExternalException){notice.Text="Буфер обмена занят. Повторите копирование.";}
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){timer.Dispose();server?.Dispose();server=null;}
            base.Dispose(disposing);
        }
    }

    internal sealed partial class Session
    {
        internal bool LanPresent(int slot)
        {
            lock(gate)
            {
                DateTime last;
                return online.ContainsKey(slot) && (!seen.TryGetValue(slot,out last) || (DateTime.UtcNow-last).TotalSeconds<10);
            }
        }
    }
}
