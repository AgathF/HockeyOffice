using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class LanRefusal : UnauthorizedAccessException
    {
        internal readonly string Code;
        internal LanRefusal(string code):base(new LanFault(code).Message){Code=code;}
    }

    internal sealed class LanFault : IOException
    {
        internal readonly string Code;
        internal LanFault(string code) : base(Advice(code)) { Code=code; }

        static string Advice(string code)
        {
            switch(code)
            {
                case "select":return "Выберите активный адаптер. При необходимости обновите список.";
                case "adapter":return "Не удалось получить список адаптеров Windows. Обновите список.";
                case "open":return "Приём не запущен. Проверьте адаптер, доступ к сохранению и хранилищу сертификатов Windows.";
                case "down":return "Адаптер отключён или недоступен. Включите его и обновите список.";
                case "changed":return "Адрес или интерфейс изменился. Обновите список и выберите его заново. Если изменился адрес хоста, нужен новый HO2.";
                case "vpn":return "Нет подходящей виртуальной сети. Проверьте адрес хоста и подключение обоих ПК к одной сети Hamachi или Radmin VPN.";
                case "route":return "Нет подходящего маршрута через выбранный адаптер. Сверьте сеть и адрес хоста. Проверьте, нет ли конфликта маршрутов.";
                case "port":return "Порт занят. Закройте второй экземпляр хоста или выберите другой порт и выдайте новые HO2.";
                case "timeout":return "Время ожидания истекло. Проверьте приём у хоста, общую сеть и разрешения игры. Причина не установлена.";
                case "refused":return "Соединение отклонено. Уточните у хоста, открыт ли приём на адресе и порту из HO2.";
                case "closed":return "Хост прекратил приём. Попросите его снова открыть партию.";
                case "format":return "Приглашение повреждено или неполное. Скопируйте всю строку HO2 из окна хоста.";
                case "denied":return "Приглашение недействительно. Попросите хоста скопировать приглашение именно вашего места.";
                case "seat":return "Это приглашение другого места или хоста. Попросите новый HO2 для своего места в прежней партии.";
                case "version":return "Версии игры или режима несовместимы. Используйте один архив и вкладку «Войти в LAN».";
                case "full":return "Партия заполнена. Для возврата нужен HO2 вашего места. Для нового участника нужна свободная позиция.";
                case "pin":return "Подлинность хоста не подтверждена. Секрет не отправлен. Сверьте приглашение лично с хостом.";
                case "local":return "Windows запретила доступ к сокету. Проверьте разрешения игры, сохраняя защиту включённой.";
                case "busy":return "Слишком много попыток. Подождите минуту и попробуйте снова.";
                default:return "Соединение потеряно. Проверьте сеть и приём у хоста, затем переподключитесь.";
            }
        }
        internal static LanFault Map(Exception error)
        {
            if(error is LanFault)return (LanFault)error;
            if(error is IpErrors)return new LanFault(((IpErrors)error).Code);
            if(error is LanRefusal)return new LanFault(((LanRefusal)error).Code);
            if(error is UnauthorizedAccessException)return new LanFault("denied");
            if(error is AuthenticationException)return new LanFault("pin");
            if(error is TimeoutException)return new LanFault("timeout");
            var socket=error.GetBaseException() as SocketException;
            switch(socket?.SocketErrorCode)
            {
                case SocketError.AddressAlreadyInUse:return new LanFault("port");
                case SocketError.AddressNotAvailable:return new LanFault("changed");
                case SocketError.AccessDenied:return new LanFault("local");
                case SocketError.NetworkDown:return new LanFault("down");
                case SocketError.NetworkUnreachable:
                case SocketError.HostUnreachable:return new LanFault("route");
                case SocketError.TimedOut:return new LanFault("timeout");
                case SocketError.ConnectionRefused:return new LanFault("refused");
                default:return new LanFault("lost");
            }
        }
    }

    internal sealed class LanInvite
    {
        internal readonly string Pin,Token,PipeRoom;
        internal readonly IPAddress Address;
        internal readonly int Port;
        internal string Location {get {return Address==null?"канал Windows":new IPEndPoint(Address,Port).ToString();}}
        internal static string Encode(string location,string fingerprint,string secret)
        {
            return "HO2|"+location+"|"+fingerprint+"|"+secret;
        }
        internal LanInvite(string input)
        {
            var f=(input??"").Trim().Split('|');
            if(f[0]!="HO2" && f[0].StartsWith("HO",StringComparison.Ordinal))throw new LanFault("version");
            if(f.Length!=4 || f[0]!="HO2" || f[2].Length!=43 ||
                !f[2].All(c=>"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_".Contains(c)) ||
                !IpTicket.TokenValid(f[3]))throw new LanFault("format");
            Pin=f[2];Token=f[3];
            var ep=f[1].Split(':');
            if(ep.Length!=2)throw new LanFault("format");
            if(ep[0]=="pc" && Guid.TryParseExact(ep[1],"N",out _)){PipeRoom=ep[1];return;}
            if(!IPAddress.TryParse(ep[0],out Address) || Address.ToString()!=ep[0] || !LanAdapter.Unicast(Address) ||
                !int.TryParse(ep[1],out Port) || Port<1 || Port>65535 || Port.ToString()!=ep[1])
                throw new LanFault("format");
        }
        internal LanAdapter Resolve(LanRoutes routes)
        {
            return PipeRoom==null?routes.To(Address):LanAdapter.Pipes;
        }
        internal void CheckReturn(string pin,string token)
        {
            // A new endpoint cannot change the certificate or the seat secret.
            if(Address==null || Pin!=pin || Token!=token)throw new LanFault("seat");
        }
    }

    // Only controlled values are included, never raw exception text, adapter
    // names, addresses, fingerprints, player data, credentials or room IDs.
    internal sealed class LanReport
    {
        internal bool Host,CheckedLocal,CheckedRoute,Listening,Probed;
        internal LanAdapter Adapter;
        internal LanFault Error;
        internal string SafeText()
        {
            return "HockeyOffice "+Application.ProductVersion+"  /  "+Wire.LanHello+
                "\r\nРоль — "+(Host?"хост":"гость")+"   ·   Сеть — "+(Adapter?.Title??"не определена")+
                "\r\nАдаптер — "+(CheckedLocal?"активен":"не подтверждён")+
                (Host?"   ·   Приём — "+(Listening?"открыт":"не подтверждён"):
                "\r\nМаршрут — "+(CheckedRoute?"подходит":"не подтверждён")+
                "\r\nTLS, отпечаток и версия — "+(Probed?"подтверждены":"не подтверждены"))+
                "\r\nРезультат — "+(Error==null?(Probed?"совместимо, место не занималось":"локальная проверка пройдена"):
                    Error.Code+" · "+Error.Message);
        }
    }
}
