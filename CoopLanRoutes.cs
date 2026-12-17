using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace HockeyOffice
{
    internal enum LanKind { Home, Hamachi, Radmin, Loopback, Pipe, Other }

    // A snapshot, never a permission by itself. Index can change across reconnects.
    internal sealed class LanAdapter
    {
        internal readonly LanKind Kind;
        internal readonly string Id, Name, Type;
        internal readonly int Index;
        internal readonly IPAddress Ip, Mask;
        internal readonly bool Active;
        internal bool Virtual { get {return Kind==LanKind.Hamachi || Kind==LanKind.Radmin;} }
        internal bool LocalPC { get {return Kind==LanKind.Loopback || Kind==LanKind.Pipe;} }
        internal bool Available { get {return Active && Kind!=LanKind.Other;} }
        internal string Key { get {return Wire.Hash(Kind+"|"+Id+"|"+Ip);} }
        internal string Title
        {
            get
            {
                switch(Kind)
                {
                    case LanKind.Home:return "Домашняя LAN";
                    case LanKind.Hamachi:return "Hamachi";
                    case LanKind.Radmin:return "Radmin VPN";
                    case LanKind.Loopback:return "Этот ПК · TCP";
                    case LanKind.Pipe:return "Этот ПК · каналы Windows";
                    default:return "Прямой IP";
                }
            }
        }
        public override string ToString()
        {
            string label=Title+(LocalPC || Title==Name?"":"  ·  "+Name);
            return label+(Ip==null?"":"  ·  "+Ip)+(LocalPC?"":"  ·  "+Type)+(Active?"  ·  активен":"  ·  недоступен");
        }

        internal static readonly LanAdapter Pipes=new LanAdapter("pipe","","",0,null,null,true,"");
        internal static readonly LanAdapter Loop=new LanAdapter("loop","","",0,IPAddress.Loopback,null,true,"");
        internal LanAdapter(string id,string name,string description,int index,IPAddress ip,IPAddress mask,bool up,string type)
        {
            Id=id;Name=name;Index=index;Ip=ip;Mask=mask;Type=type;
            if(id=="pipe" || id=="loop")
            {
                Kind=id=="pipe"?LanKind.Pipe:LanKind.Loopback;
                Active=true;
                return;
            }
            // Interface aliases can be renamed by users. Never elevate an alias
            // or an IPv4 prefix to VPN status. Use the Windows device description.
            string driver=(description??"").ToLowerInvariant();
            if(driver.Contains("hamachi"))Kind=LanKind.Hamachi;
            else if(driver.Contains("radmin vpn"))Kind=LanKind.Radmin;
            else Kind=Frames.Local(ip)?LanKind.Home:LanKind.Other;
            Active=up && index>0 && Unicast(ip) && !IPAddress.IsLoopback(ip);
            if(Virtual)
            {
                // Both supported products use virtual IPv4 unicast. Ignore APIPA,
                // accidental public aliases, and a missing/invalid subnet mask.
                int expected=Kind==LanKind.Hamachi?25:26;
                Active=Active && ip.GetAddressBytes()[0]==expected && Prefix(mask)>=8 && Prefix(mask)<32;
            }
        }
        internal static bool Unicast(IPAddress ip)
        {
            if(ip==null || ip.AddressFamily!=AddressFamily.InterNetwork)return false;
            byte first=ip.GetAddressBytes()[0];
            return first!=0 && first<224;
        }
        static int Prefix(IPAddress mask)
        {
            if(mask==null || mask.AddressFamily!=AddressFamily.InterNetwork)return -1;
            int bits=0;bool end=false;
            foreach(byte b in mask.GetAddressBytes())
                for(int bit=128;bit!=0;bit>>=1)
                    if((b&bit)==0)end=true;
                    else if(end)return -1;
                    else bits++;
            return bits;
        }
        internal bool Allows(IPAddress peer)
        {
            if(!Available || !Unicast(peer))return false;
            if(LocalPC)return Kind==LanKind.Loopback && peer.Equals(IPAddress.Loopback);
            if(IPAddress.IsLoopback(peer) || peer.Equals(Ip))return false;
            if(!Virtual)return Frames.Local(peer);
            var p=peer.GetAddressBytes();var local=Ip.GetAddressBytes();var mask=Mask.GetAddressBytes();
            bool network=true,broadcast=true;
            for(int i=0;i<4;i++)
            {
                if((p[i]&mask[i])!=(local[i]&mask[i]))return false;
                network &= (p[i]&~mask[i])==0;
                broadcast &= (p[i]|mask[i])==255;
            }
            return Prefix(Mask)==31 || (!network && !broadcast);
        }
    }

    // Production and offline fixtures share exactly the same routing policy.
    internal sealed class LanRoutes
    {
        readonly Func<LanAdapter[]> read;
        readonly Func<IPAddress,int> route;
        internal static readonly LanRoutes Windows=new LanRoutes(Interfaces,Best);
        internal LanRoutes(Func<LanAdapter[]> interfaces,Func<IPAddress,int> best)
        {
            read=interfaces;route=best;
        }

        // MIB_IPFORWARDROW is 14 DWORDs. Windows expects the address bytes in
        // network order, copied verbatim into the DWORD. Zero source = OS choice.
        [StructLayout(LayoutKind.Sequential,Size=56)]
        struct ForwardRow { internal uint Destination,Mask,Policy,NextHop,Index,Type; }
        [DllImport("iphlpapi.dll",ExactSpelling=true)]
        static extern uint GetBestRoute(uint destination,uint source,out ForwardRow row);
        static int Best(IPAddress peer)
        {
            ForwardRow row;
            if(GetBestRoute(BitConverter.ToUInt32(peer.GetAddressBytes(),0),0,out row)!=0 ||
                row.Mask==0 || row.Type==2)return -1; // no default gateway fallback
            return (int)row.Index;
        }
        static LanAdapter[] Interfaces()
        {
            var list=new List<LanAdapter>();
            foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if(nic.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                try
                {
                    var p=nic.GetIPProperties();
                    var v4=p.GetIPv4Properties();
                    if(v4==null)continue;
                    foreach(var u in p.UnicastAddresses.Where(x=>x.Address.AddressFamily==AddressFamily.InterNetwork))
                        list.Add(new LanAdapter(nic.Id,nic.Name,nic.Description,v4.Index,u.Address,u.IPv4Mask,
                            nic.OperationalStatus==OperationalStatus.Up &&
                            u.DuplicateAddressDetectionState==DuplicateAddressDetectionState.Preferred,
                            nic.NetworkInterfaceType==NetworkInterfaceType.Wireless80211?"Wi-Fi":nic.NetworkInterfaceType.ToString()));
                }
                catch(NetworkInformationException) { } // hot unplug during enumeration
                catch(NotSupportedException) { }
            }
            return list.ToArray();
        }
        // Keep all active addresses for conflict detection, including those
        // that are not eligible LAN choices. Take one snapshot per decision.
        LanAdapter[] Active()
        {
            try {return read().Where(x=>x.Active).ToArray();}
            catch(NetworkInformationException){throw new LanFault("adapter");}
        }
        internal LanAdapter[] List(bool direct=false)
        {
            return Active().Where(x=>direct || x.Available).OrderBy(x=>x.Kind).ThenBy(x=>x.Name)
                .Concat(direct?new[]{LanAdapter.Loop}:new[]{LanAdapter.Loop,LanAdapter.Pipes}).ToArray();
        }
        internal LanAdapter Check(LanAdapter chosen,bool direct=false)
        {
            if(chosen==null)throw new LanFault("select");
            if(chosen.LocalPC && (!direct || chosen.Kind==LanKind.Loopback))return chosen;
            return CheckBinding(Active(),chosen,direct);
        }
        static LanAdapter CheckBinding(LanAdapter[] all,LanAdapter chosen,bool direct)
        {
            var current=all.FirstOrDefault(x=>(direct || x.Available) && x.Key==chosen.Key);
            if(current==null)throw new LanFault(all.Any(x=>x.Id==chosen.Id)?"changed":"down");
            if(current.Index!=chosen.Index || !Equals(current.Mask,chosen.Mask))throw new LanFault("changed");
            if(all.Count(x=>chosen.Ip.Equals(x.Ip))!=1)throw new LanFault("route");
            return current;
        }
        internal LanAdapter Host(IPAddress ip)
        {
            if(ip==null)return LanAdapter.Pipes;
            return Check(List().FirstOrDefault(x=>ip.Equals(x.Ip)));
        }
        internal LanAdapter To(IPAddress peer,LanAdapter chosen=null,IPAddress bound=null)
        {
            if(!LanAdapter.Unicast(peer))throw new LanFault("format");
            if(peer.Equals(IPAddress.Loopback))
            {
                if(chosen!=null && chosen.Kind!=LanKind.Loopback)throw new LanFault("route");
                if(bound!=null && !bound.Equals(peer))throw new LanFault("changed");
                return LanAdapter.Loop;
            }
            var all=Active();
            if(chosen!=null)
            {
                if(chosen.LocalPC)throw new LanFault("route");
                CheckBinding(all,chosen,false);
                if(bound!=null && !bound.Equals(chosen.Ip))throw new LanFault("changed");
                if(!chosen.Allows(peer))throw new LanFault("route");
            }
            if(all.Any(x=>peer.Equals(x.Ip)))throw new LanFault("route");
            var candidates=all.Where(x=>x.Allows(peer)).ToArray();
            if(candidates.Length==0 && !Frames.Local(peer))throw new LanFault("vpn");
            int index=route(peer);
            var matches=candidates.Where(x=>x.Index==index && (chosen==null || x.Key==chosen.Key)).ToArray();
            if(index<=0 || matches.Length!=1 || all.Count(x=>matches[0].Ip.Equals(x.Ip))!=1)
                throw new LanFault("route");
            return matches[0];
        }
    }

    internal static class LanPreference
    {
        // Only a one-way digest of the binding. Never persist HO2 or host PIN.
        static string PathFor(bool direct)
        {
            return Path.Combine(Session.DirectoryPath,direct?"direct.binding":"lan.binding");
        }
        internal static string Last(bool direct=false)
        {
            try {string p=PathFor(direct);return File.Exists(p) && new FileInfo(p).Length==44?File.ReadAllText(p):null;}
            catch(IOException){}catch(UnauthorizedAccessException){}
            return null;
        }
        internal static void Save(LanAdapter adapter,bool direct=false)
        {
            try {File.WriteAllText(PathFor(direct),adapter.Key);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
