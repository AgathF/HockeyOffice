using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;

namespace HockeyOffice
{
    // Only the hashes and expiry live in the host's .hcoop. Never a projection.
    public sealed class IpSeat
    {
        public string InviteHash, ReturnHash;
        public long ExpiresUtc;
    }

    internal sealed partial class Session
    {
        const int IpRoomFormat=21, ClosedFormat=22;
        internal bool Closed { get {return Data.Format==ClosedFormat;} }
        readonly Dictionary<int,Authority> online=new Dictionary<int,Authority>();
        internal bool Direct { get { return Data.Format==IpRoomFormat || Closed; } }
        internal static bool ValidRoom(RoomData d)
        {
            if(d.Format==1)return d.Direct==null || d.Direct.Count==0;
            bool closed=d.Format==ClosedFormat;
            return (d.Format==IpRoomFormat || closed) && d.Lan && d.Invitations.Count==0 &&
                d.Direct!=null && d.Direct.Count==d.Capacity-1 && d.Direct.All(x=>x!=null &&
                (x.InviteHash==null || x.ReturnHash==null) &&
                (x.InviteHash==null || (x.InviteHash.Length==44 && x.ExpiresUtc>0 && x.ExpiresUtc<=DateTime.MaxValue.Ticks)) &&
                (x.ReturnHash==null || x.ReturnHash.Length==44) &&
                (!closed || (x.InviteHash==null && x.ReturnHash==null))) && Guid.TryParseExact(d.Id,"N",out _);
        }
        bool Current(Authority a)
        {
            Authority current;
            return a.Slot==0 || (online.TryGetValue(a.Slot,out current) && current==a);
        }
        internal bool Connected(int slot) { lock(gate)return online.ContainsKey(slot); }
        void StoreAccess()
        {
            try { Persist(); }
            catch
            {
                try { Restore(); } catch { fault=true; }
                throw;
            }
        }
        IpSeat Seat(int slot)
        {
            if(lease==null || fault || !Direct || Closed || slot<1 || slot>=Capacity)
                throw new InvalidOperationException("Место недоступно.");
            return Data.Direct[slot-1];
        }
        string Digest(int slot,string type,string secret)
        {
            return Wire.Hash(Data.Id+"|"+slot+"|"+type+"|"+secret);
        }
        static bool EqualHash(string expected,string actual)
        {
            if(expected==null || expected.Length!=actual.Length)return false;
            int bits=0;
            for(int i=0;i<actual.Length;i++)bits|=actual[i]^expected[i];
            return bits==0;
        }
        internal bool MayReturn(int slot) { lock(gate)return Seat(slot).ReturnHash!=null; }
        internal bool Pending(int slot) { lock(gate)return Seat(slot).InviteHash!=null; }

        // Host operations never enter the Query / Order dispatch table.
        internal void RemoveAccess(int slot,bool exclude)
        {
            lock(gate)
            {
                var seat=Seat(slot);
                // Revocation racing with redemption must not silently kick a signed-in guest.
                if(!exclude && seat.ReturnHash!=null)
                    throw new InvalidOperationException("Гость уже вошёл. Для отключения выберите «Исключить».");
                if(exclude && seat.ReturnHash==null)throw new InvalidOperationException("Место уже отключено.");
                Data.Direct[slot-1]=new IpSeat();
                var member=Data.Members.Find(m=>m.Slot==slot);
                if(exclude && member!=null)
                {
                    member.Ready=false;
                    Data.Version++;
                }
                StoreAccess();
                online.Remove(slot);seen.Remove(slot);
            }
        }
        internal void EndInternet()
        {
            lock(gate)
            {
                Seat(1);
                Data.Format=ClosedFormat;
                Data.Certificate=Data.Key=null;
                for(int i=1;i<Capacity;i++)Data.Direct[i-1]=new IpSeat();
                StoreAccess();
                online.Clear();seen.Clear();
            }
        }
        internal static void CopyBackup(string source,string destination)
        {
            // Never put an unmodified backup with live credentials in the selectable slot list.
            using(var original=Load(source))
            {
                if(!original.Direct){File.Copy(source,destination);return;}
                if(original.Closed)throw new InvalidOperationException("Эта партия окончательно закрыта.");
                var data=original.Data;
                data.Id=Wire.NewId();
                data.Key=Wire.Token();
                data.Certificate=null;
                foreach(var m in data.Members)m.Ready=false;
                for(int i=1;i<data.Capacity;i++)data.Direct[i-1]=new IpSeat();
                if(File.Exists(destination))throw new IOException("Слот уже существует.");
                Saves.Write(original.game,destination);
            }
        }

        internal IpTicket Issue(int slot,string pin)
        {
            lock(gate)
            {
                var seat=Seat(slot);
                if(seat.ReturnHash!=null)throw new InvalidOperationException("Место уже занято.");
                var invite=new IpTicket(Data.Id,slot,pin,Wire.Token(),false);
                seat.InviteHash=Digest(slot,"I",invite.Secret);
                seat.ExpiresUtc=DateTime.UtcNow.AddMinutes(15).Ticks;
                StoreAccess();
                return invite;
            }
        }
        internal string AccessStatus(int slot)
        {
            lock(gate)
            {
                var seat=Seat(slot);
                if(seat.ReturnHash!=null)return online.ContainsKey(slot)?"В сети":"Может вернуться";
                if(seat.InviteHash==null)return "Нет приглашения";
                var expiry=new DateTime(seat.ExpiresUtc,DateTimeKind.Utc);
                return DateTime.UtcNow>=expiry?"Срок истёк":"Вход до "+expiry.ToLocalTime().ToString("HH:mm");
            }
        }
        internal Authority Admit(string proof,out string result)
        {
            lock(gate)
            {
                result="denied";
                var f=proof.Split('|');
                if(!Direct || Closed || lease==null || fault || f.Length!=5 || f[0]!=Data.Id ||
                    !IpTicket.SlotValid(f[1]) || !IpTicket.TokenValid(f[3]))return null;
                int slot=f[1][0]-'0';
                if(slot>=Capacity)return null;
                var seat=Seat(slot);
                if(f[2]=="I")
                {
                    if(!IpTicket.TokenValid(f[4]) || f[3]==f[4] ||
                        !EqualHash(seat.InviteHash,Digest(slot,"I",f[3])))return null;
                    if(DateTime.UtcNow.Ticks>=seat.ExpiresUtc){result="expired";return null;}
                    seat.ReturnHash=Digest(slot,"R",f[4]);
                    seat.InviteHash=null;seat.ExpiresUtc=0;
                    StoreAccess(); // Commit the exchange before acknowledging it.
                }
                else if(f[2]!="R" || f[4]!="" || !EqualHash(seat.ReturnHash,Digest(slot,"R",f[3])))return null;
                var auth=new Authority(Data.Id,slot);
                online[slot]=auth;
                result="ok";
                return auth;
            }
        }
    }

    internal sealed class IpTicket
    {
        // Stored return tickets can be upgraded independently of live protocol negotiation.
        internal static readonly string Hello="HO21.1."+Wire.Protocol+"."+Wire.Fields+"."+Wire.Visibility;
        internal readonly string Room,Pin,Secret;
        internal readonly int Slot;
        internal readonly bool Returning;
        internal IpTicket(string room,int slot,string pin,string secret,bool returning)
        {
            Room=room;Slot=slot;Pin=pin;Secret=secret;Returning=returning;
        }
        internal string Encode()
        {
            return string.Join("|",Hello,Room,Slot.ToString(),Pin,Returning?"R":"I",Secret);
        }
        internal static bool SlotValid(string s) { return s=="1" || s=="2" || s=="3"; }
        static bool Safe(string value,int length)
        {
            const string chars="abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-_";
            return value.Length==length && value.All(c=>chars.IndexOf(c)>=0);
        }
        internal static bool TokenValid(string value) { return Safe(value,32); }
        internal static IpTicket Parse(string raw,bool returning=false)
        {
            var f=(raw??"").Trim().Split('|');
            // Migrate the stored, protected return key only. Live handshakes still require this build.
            if(returning && (f[0]=="HO21.1.3.3.3" || f[0]=="HO21.1.4.4.4" ||
                f[0]=="HO21.1.4.5.4" || f[0]=="HO21.1.5.6.4" || f[0]=="HO21.1.6.7.4" ||
                f[0]=="HO21.1.6.8.5" || f[0]=="HO21.1.6.9.5" || f[0]=="HO21.1.6.11.7"))f[0]=Hello;
            if(f[0]!=Hello && f[0].StartsWith("HO",StringComparison.Ordinal))throw IpErrors.Refused("version");
            if(f.Length!=6 || f[0]!=Hello || !Guid.TryParseExact(f[1],"N",out _) ||
                !SlotValid(f[2]) || !Safe(f[3],43) || f[4]!=(returning?"R":"I") || !TokenValid(f[5]))
                throw IpErrors.Refused("denied");
            return new IpTicket(f[1],f[2][0]-'0',f[3],f[5],returning);
        }
        internal string Proof(IpTicket next)
        {
            return string.Join("|",Room,Slot.ToString(),Returning?"R":"I",Secret,next==null?"":next.Secret);
        }
        internal string Label { get { return "Партия "+Room.Substring(0,8)+"  ·  место "+Slot; } }
        internal string LocalFile;
    }

    // One protected, distinct record per exchange. A failed attempt can never
    // overwrite a working return key. No IP, invitation or game data is stored.
    internal static class GuestKeys
    {
        static readonly byte[] Scope=Encoding.UTF8.GetBytes("HockeyOffice.G21.return.v1");
        static string Folder { get {return Path.Combine(Session.DirectoryPath,"Return");} }
        internal static string Save(IpTicket ticket)
        {
            if(!ticket.Returning)throw new InvalidOperationException();
            byte[] data=ProtectedData.Protect(Encoding.UTF8.GetBytes(ticket.Encode()),Scope,DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(Folder);
            string path=Path.Combine(Folder,Wire.NewId()+".hreturn");
            using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            { f.Write(data,0,data.Length);f.Flush(true); }
            return path;
        }
        internal static void Forget(IpTicket key)
        {
            if(key.LocalFile!=null)File.Delete(key.LocalFile);
        }
        internal static IpTicket[] Load()
        {
            var list=new List<IpTicket>();
            if(Directory.Exists(Folder))
                foreach(var file in new DirectoryInfo(Folder).GetFiles("*.hreturn").OrderByDescending(f=>f.LastWriteTimeUtc))
                {
                    try
                    {
                        if(file.Length>4096)continue;
                        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(file.FullName),Scope,DataProtectionScope.CurrentUser);
                        var ticket=IpTicket.Parse(Encoding.UTF8.GetString(bytes),true);
                        ticket.LocalFile=file.FullName;
                        list.Add(ticket);
                    }
                    catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is CryptographicException) {}
                }
            return list.ToArray();
        }
    }

    internal sealed class IpErrors : IOException
    {
        internal readonly string Code;
        IpErrors(string code,string message) : base(message) { Code=code; }
        internal static IpErrors Refused(string code)
        {
            switch(code)
            {
                case "version":return new IpErrors(code,"Разные версии входа или игры. Проверьте сборку и режим.");
                case "expired":return new IpErrors(code,"Срок приглашения истёк. Запросите новое у хоста.");
                case "pin":return new IpErrors(code,"Сертификат хоста не совпал. Вход остановлен до отправки ключа.");
                case "timeout":return new IpErrors(code,"Время ожидания истекло. Проверьте адрес, порт и приём у хоста. По тайм-ауту нельзя установить наличие CGNAT.");
                case "address":return new IpErrors(code,"Адрес недоступен. Проверьте IPv4, порт и открыт ли приём у хоста.");
                case "local":return new IpErrors(code,"Windows запретила доступ к сокету. Проверьте разрешения приложения.");
                case "key":return new IpErrors(code,"Не удалось защитить ключ возврата в профиле Windows. Приглашение не отправлено.");
                case "busy":return new IpErrors(code,"Слишком много попыток. Подождите минуту и попробуйте ещё раз.");
                case "offline":return new IpErrors(code,"Связь с хостом прервана. Проверьте, открыт ли доступ, и повторите вход.");
                default:return new IpErrors("denied","Приглашение неверно, отозвано или уже использовано. Для повторного входа выберите «Вернуться».");
            }
        }
        internal static IpErrors Map(Exception error)
        {
            if(error is IpErrors)return (IpErrors)error;
            var cause=error.GetBaseException() as SocketException;
            if(error is TimeoutException || cause?.SocketErrorCode==SocketError.TimedOut)return Refused("timeout");
            if(cause?.SocketErrorCode==SocketError.AccessDenied)return Refused("local");
            if(cause!=null && (cause.SocketErrorCode==SocketError.HostUnreachable ||
                cause.SocketErrorCode==SocketError.NetworkUnreachable || cause.SocketErrorCode==SocketError.ConnectionRefused ||
                cause.SocketErrorCode==SocketError.AddressNotAvailable))return Refused("address");
            return Refused("offline");
        }
        internal static IPAddress Address(string input,int port)
        {
            string value=(input??"").Trim();
            IPAddress ip;
            if(!IPAddress.TryParse(value,out ip) || ip.AddressFamily!=AddressFamily.InterNetwork ||
                ip.ToString()!=value || ip.GetAddressBytes()[0]==0 || ip.GetAddressBytes()[0]>=224 ||
                port<1 || port>65535)throw Refused("address");
            return ip;
        }
    }
}
