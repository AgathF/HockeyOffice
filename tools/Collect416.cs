// Standalone .NET Framework utility. No networking, game code or script host.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

internal static class Collect416
{
    const string Header="utc;transport;role;slot;event;day;version;public_sha256";
    const string Stamp=@"[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z";
    const string Events="Open|Stop|End|Invite|Revoke|Exclude|Accepted|Return|Refused|Expired|Version|Pin|Timeout|Unreachable|Permission|Busy|Disconnected|Invalid";
    static void Check(bool success){if(!success)throw new InvalidDataException();}
    static int Main(string[] args)
    {
        try {
            Check(args.Length==1 && (args[0]=="host" || args[0]=="guest"));
            string role=args[0],root=AppDomain.CurrentDomain.BaseDirectory;
            string mode=File.ReadAllText(Path.Combine(root,"Scenario.txt")).Trim();
            Check(mode=="LAN" || mode=="IP");
            var log=new DirectoryInfo(Path.Combine(root,"IP-Check-Private","IP-Check-Logs"));
            Check(log.Exists && (log.Attributes & FileAttributes.ReparsePoint)==0 &&
                (log.Parent.Attributes & FileAttributes.ReparsePoint)==0);
            string prefix="^"+Stamp+";tcp-tls;"+role+";[0-3];";
            var state=new Regex(prefix+"State;[0-9]{1,9};[0-9]{1,19};[a-zA-Z0-9+/]{43}=$");
            var action=new Regex(prefix+"("+Events+");;;$");
            var rows=new List<string>();
            int snapshots=0;
            foreach(var file in log.GetFiles("G21-*.csv"))
            {
                Check(file.Length<3*1024*1024 && (file.Attributes & FileAttributes.ReparsePoint)==0);
                using(var reader=new StreamReader(file.FullName,new UTF8Encoding(false,true)))
                {
                    Check(reader.ReadLine()==Header);
                    string line;
                    while((line=reader.ReadLine())!=null)
                    {
                        if(state.IsMatch(line)){
                            Check(Convert.FromBase64String(line.Split(';')[7]).Length==32);
                            snapshots++;
                        }else Check(action.IsMatch(line));
                        rows.Add(line);
                    }
                }
            }
            if(snapshots==0){
                Console.Error.WriteLine("Нет общих состояний. Проверьте подключение и роль.");
                return 2;
            }
            string name="0.41.6-"+mode+"-"+role+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)+".csv";
            using(var output=new StreamWriter(new FileStream(Path.Combine(root,name),FileMode.CreateNew,FileAccess.Write),Encoding.UTF8))
            {
                output.WriteLine(Header);
                foreach(var row in rows.OrderBy(r=>r.Substring(0,20),StringComparer.Ordinal))output.WriteLine(row);
            }
            Console.WriteLine("Передайте только этот CSV рядом с игрой  "+name);
            return 0;
        }catch(Exception){
            Console.Error.WriteLine("Сбор не выполнен. Проверьте роль, папку, формат журнала и доступ к ней.");
            return 1;
        }
    }
}
