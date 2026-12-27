using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // Room-only controls never participate in a sport or club decision.
    internal sealed class RoomControls231
    {
        readonly CoopDesk desk;
        readonly bool hotseat;
        readonly Label people=Label("",10,true);
        readonly NumericUpDown days=Number(1,31,1);
        readonly Button ready,retry,diagnostics,changeNetwork;
        readonly FlowLayoutPanel recovery;
        internal LanAccess HostNetwork;
        Action<Exception> guestFailure;
        Action diagnose;
        Func<bool> rebind;

        internal RoomControls231(CoopDesk owner,Panel body,Label money,bool host,bool hotseat,Action codes,Action reconnect)
        {
            desk=owner;
            this.hotseat=hotseat;
            retry=Button("Переподключиться",reconnect,true);
            diagnostics=Button("Диагностика",()=>{if(!desk.Busy)diagnose?.Invoke();});
            changeNetwork=Button("Сменить сеть",()=>{
                if(!desk.Busy && rebind!=null && rebind())reconnect();
            });
            recovery=Row(retry,changeNetwork,diagnostics);
            recovery.Dock=DockStyle.Bottom;recovery.Visible=false;
            desk.Controls.Add(recovery);
            ready=Button("Готов",()=>{
                var v=desk.State;
                if(v!=null && !desk.Busy)
                    desk.Fetch(DeskCommands231.Request(Order.Make(v,Seat(v).Ready?"cancel":"ready")));
            },true);
            var bar=Row(ready);
            if(hotseat)bar.Controls.Add(Button("Передать управление",()=>{ desk.DialogResult=DialogResult.Retry;desk.Close(); }));
            if(host)
            {
                bar.Controls.Add(Label("Дней"));
                bar.Controls.Add(days);
                bar.Controls.Add(Button("Пропустить…",()=>Skip(desk,(int)days.Value)));
                if(codes!=null)bar.Controls.Add(Button("Приглашения",codes));
            }
            bar.Controls.Add(Button("Выйти",desk.Close));
            body.Controls.Add(bar);
            body.Controls.Add(money.DockTop());body.Controls.Add(people.DockTop());
            people.ForeColor=Mint;
            body.Resize+=(a,b)=>{people.MaximumSize=money.MaximumSize=new Size(Math.Max(100,body.ClientSize.Width-10),0);};
        }

        static SeatInfo Seat(Overview v)=>v.League.Seats.First(x=>x.Club==v.Club);
        internal void GuestNetwork(Action inspect,Action<Exception> failure,Func<bool> change)
        {
            diagnose=inspect;guestFailure=failure;rebind=change;
        }
        internal void Connected(string[] online)
        {
            recovery.Visible=false;
            var v=desk.State;
            if(v==null)return;
            ready.Text=Seat(v).Ready?"Отменить готовность":"Готов";
            people.Text=string.Join("      ",v.League.Seats.Select(x=>x.Name+"  ·  "+Team(x.Club)+
                (x.Ready?" ✓":" …")+(!hotseat && online?.Contains(x.Name)!=true?" (нет связи)":"")))+
                (v.League.Seats.Length<v.League.Capacity?"     Ждём ещё "+(v.League.Capacity-v.League.Seats.Length):"");
            if(HostNetwork!=null)people.Text+="\r\n"+HostNetwork.Summary;
        }

        internal void AllowRetry(bool enabled)=>retry.Enabled=diagnostics.Enabled=changeNetwork.Enabled=enabled;
        internal string Paused(Exception fault)
        {
            guestFailure?.Invoke(fault);
            diagnostics.Visible=diagnose!=null;
            changeNetwork.Visible=rebind!=null;
            recovery.Visible=true;
            return diagnose==null?fault.Message:LanFault.Map(fault).Message;
        }

        internal int SkipLimit=>(int)days.Maximum;
        internal bool Skip(Form owner,int n)
        {
            if(!desk.CanSkip || n<1 || n>SkipLimit)return false;
            var state=desk.State;
            var order=Order.Make(state,"skip").With(n,true);
            if(MessageBox.Show(owner,"Хост переведёт дату на "+Date(state.League.Day+n)+
                ". Матчи пройдут автоматически, включая выбранный день. Сроки заявок могут истечь. Готовность сбросится, пропуск попадёт в журнал. Продолжить?",
                "Принудительный переход",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)
                !=DialogResult.Yes || !desk.CanSkip || state!=desk.State)return false;
            desk.Fetch(DeskCommands231.Request(order));
            return true;
        }
    }
}
