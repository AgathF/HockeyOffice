using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal enum IpEvent
    {
        Open,Stop,End,Invite,Revoke,Exclude,Accepted,Return,Refused,Expired,
        Version,Pin,Timeout,Unreachable,Permission,Busy,Disconnected,Invalid,State
    }

    // Enabled only by the diagnostic launcher. No packet, name, address,
    // error text, token, certificate or local path is accepted by this API.
    internal static class IpAudit
    {
        static readonly object gate=new object();
        static readonly string fileName="G21-"+Wire.NewId().Substring(0,10)+".csv";
        static readonly Dictionary<string,string> last=new Dictionary<string,string>();
        static object Ordered(object value)
        {
            var fields=value as IDictionary<string,object>;
            if(fields!=null)return fields.OrderBy(x=>x.Key,StringComparer.Ordinal)
                .Select(x=>new object[]{x.Key,Ordered(x.Value)}).ToArray();
            var items=value as object[];
            return items==null?value:items.Select(Ordered).ToArray();
        }
        internal static string Public(LeagueView view)
        {
            var json=Wire.Json();
            return Wire.Hash(json.Serialize(Ordered(json.DeserializeObject(json.Serialize(view)))));
        }
        internal static IpEvent Failure(string code)
        {
            switch(code)
            {
                case "version":return IpEvent.Version;
                case "expired":return IpEvent.Expired;
                case "pin":return IpEvent.Pin;
                case "timeout":return IpEvent.Timeout;
                case "address":return IpEvent.Unreachable;
                case "local":return IpEvent.Permission;
                case "busy":return IpEvent.Busy;
                case "offline":return IpEvent.Disconnected;
                default:return IpEvent.Refused;
            }
        }
        internal static void Record(IpEvent action,bool host,bool pipe,int slot=0,Overview display=null)
        {
            if(Environment.GetEnvironmentVariable("HOCKEY_G21_LOG")!="1")return;
            if(action==IpEvent.State && display==null)return;
            lock(gate)
            {
                try
                {
                    string root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                    if(string.IsNullOrEmpty(root))return;
                    string path=Path.Combine(root,"IP-Check-Logs",fileName);
                    if(File.Exists(path) && new FileInfo(path).Length>2*1024*1024)return;
                    string role=host?"host":"guest";
                    string key=role+"-"+slot;
                    var view=display?.League;
                    string digest=view==null?"":Public(view);
                    if(view!=null && last.ContainsKey(key) && last[key]==digest && File.Exists(path))return;
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    if(!File.Exists(path))File.AppendAllText(path,"utc;transport;role;slot;event;day;version;public_sha256\r\n",Encoding.UTF8);
                    File.AppendAllText(path,string.Join(";",DateTime.UtcNow.ToString("s",CultureInfo.InvariantCulture)+"Z",
                        pipe?"pipe-tls":"tcp-tls",role,slot.ToString(),action.ToString(),
                        view?.Day.ToString()??"",view?.Version.ToString()??"",digest)+"\r\n",Encoding.UTF8);
                    last[key]=digest;
                }
                catch(Exception) { /* Optional evidence must not affect a game or trigger a retry. */ }
            }
        }
    }
}
