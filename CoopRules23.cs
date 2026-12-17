using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One vocabulary for hotseat, LAN (including virtual adapters) and direct IP.
    // The parser validates the JSON shape. The session owns identity, freshness and legality.
    internal static partial class Rules23
    {
        static readonly Dictionary<string,Func<Order,bool>> Rules =
            new Dictionary<string,Func<Order,bool>>(StringComparer.Ordinal);
        static void Add(string kind, Func<Order,bool> valid) => Rules.Add(kind,valid);
        static partial void RegisterClub23();

        internal static bool Token(string s) => !String.IsNullOrWhiteSpace(s) && s.Length<=128 && !s.Any(char.IsControl);
        static bool Vector(string[] a) => a==null || a.Length>0 && a.Length<=40 && a.All(Token);
        static bool Money(int n) => n>=-10000 && n<=10000;
        static bool Id(string s) => Guid.TryParseExact(s,"N",out _);
        // A field not used by a command must retain its wire default.
        static bool Only(Order o, string fields)
        {
            return (fields.Contains("t") ? Token(o.Target) : o.Target==null) &&
                (fields.Contains("s") || o.Seller==0) && (fields.Contains("w") || o.Amount==0) &&
                (fields.Contains("y") || o.Years==0) && (fields.Contains("r") || o.Role==0) &&
                (fields.Contains("f") || o.Fee==0) && (fields.Contains("o") || o.Option==0) &&
                (fields.Contains("c") || !o.Confirm) && (fields.Contains("a") || o.Arg==null) &&
                (fields.Contains("b") || o.Ref23==null) && (fields.Contains("p") || o.Take==null) &&
                (fields.Contains("g") || o.Give==null);
        }
        static Rules23()
        {
            foreach(string k in new[]{"ready","cancel"}) Add(k,o=>Only(o,""));
            Add("skip",o=>Only(o,"oc") && o.Option>=1 && o.Option<=31);
            foreach(string k in new[]{"offer","renew","role"})
                Add(k,o=>Only(o,"tswyrfoc") && o.Role>=0 && o.Role<=2 && o.Option>=0 && o.Option<=2 &&
                    o.Fee>=0 && Money(o.Fee) && (o.Kind=="offer" || o.Fee==0) &&
                    o.Amount>=1 && o.Amount<=250 && o.Years>=1 && o.Years<=4);
            foreach(string k in new[]{"withdraw","accept","reject","recall","promote","graduate","draft","unmentor","discuss","psychology"})
                Add(k,o=>Only(o,"t"));
            Add("goalie",o=>Only(o,o.Target==null?"":"t"));
            Add("help",o=>Only(o,"c"));
            foreach(string k in new[]{"hire","price","load","style","unline"})
                Add(k,o=>Only(o,"o"));
            Add("read",o=>Only(o,"to") && o.Target.Length==44);
            Add("exchange",o=>Only(o,"toc") && o.Target.Length==44);
            foreach(string k in new[]{"scout","focus","number","intensity","feedback","reply","down"})
                Add(k,o=>Only(o,"to"));
            foreach(string k in new[]{"watch","list","claim"}) Add(k,o=>Only(o,"tc"));
            Add("rehab",o=>Only(o,"to"));
            Add("mentor",o=>Only(o,"ta") && Token(o.Arg));
            Add("tactic",o=>Only(o,"toa") && o.Option>=0 && o.Option<=2);
            Add("line",o=>Only(o,"orp") && o.Role>=0 && o.Role<=1 && o.Take?.Length==3-o.Role);
            Add("units",o=>Only(o,"pa") && o.Take?.Length==18 && o.Arg?.Length==4 && o.Arg.All(x=>x>='0' && x<='3'));
            Add("friendly",o=>Only(o,"pc") && o.Confirm);
            Add("autoUnits",o=>Only(o,""));
            Add("release",o=>Only(o,"torc") && o.Option>=0 && o.Option<=100 && (o.Role==0 || o.Role==1));
            Add("sell",o=>Only(o,"tsfc") && o.Fee>=0 && Money(o.Fee));
            Add("counter",o=>Only(o,"tf") && o.Fee>=0 && Money(o.Fee));
            Add("package",o=>Only(o,"spgfcb") && o.Take!=null && o.Give!=null && Money(o.Fee) &&
                (o.Ref23==null || Id(o.Ref23) || o.Ref23.Length==44));
            RegisterClub23();
        }

        internal static bool Valid(Query q)
        {
            if(q?.Kind=="club23") return ClubRead23(q);
            if(q==null || q.After<0 || q.Version< -1 || (q.Name!=null && (!Token(q.Name) || q.Name.Length>24)) ||
                (q.Kind!="join" && (q.Name!=null || q.Club!=0)) || (q.Kind!="season" && q.Year!=0)) return false;
            var o=q.Command;
            if(o!=null)
            {
                if(!Id(o.Room) || !Id(o.Id) || !Token(o.Kind) || o.Number<1 || o.Day<0 || o.Revision<0 ||
                    o.Bonus!=0 || (o.Arg!=null && !Token(o.Arg)) || (o.Ref23!=null && !Token(o.Ref23)) ||
                    !Vector(o.Take) || !Vector(o.Give) || !Rules.TryGetValue(o.Kind,out var validate) || !validate(o))return false;
            }
            switch(q.Kind)
            {
                case "join": return o==null && q.Target==null && Token(q.Name) && Hockey.Teams.Contains(q.Club);
                case "sync": case "season": return o==null && q.Target==null;
                case "game": case "compare": return o==null && Token(q.Target);
                case "card": return Token(q.Target) && (o==null || (!o.Confirm && o.Target==q.Target &&
                    (o.Kind=="offer" || o.Kind=="renew" || o.Kind=="role")));
                case "quote": return q.Target==null && o!=null && !o.Confirm &&
                    (o.Kind=="package" || o.Kind=="release" || o.Kind=="sell");
                case "act": return q.Target==null && o!=null && (o.Confirm ||
                    (o.Kind!="offer" && o.Kind!="renew" && o.Kind!="role" &&
                     o.Kind!="release" && o.Kind!="package" && o.Kind!="sell"));
                default: return false;
            }
        }
    }
}
