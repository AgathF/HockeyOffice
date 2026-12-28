using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal enum Audience231 { Both, Participants, Turn }
    internal enum Impact231 { Private, Public, Roster }

    // One registration per decision, including allowed draft route and invalidation.
    internal static partial class Rules23
    {
        internal sealed class Rule
        {
            internal Func<Order,bool> Shape;
            internal Func<Decision231,Answer> Apply;
            internal Func<Decision231,Response,Answer> Preview;
            internal string Route;
            internal Audience231 Audience;
            internal Impact231 Impact;
        }
        static readonly Dictionary<string,Rule> Rules = new Dictionary<string,Rule>(StringComparer.Ordinal);
        static void Add(string kind, Func<Order,bool> shape, Func<Decision231,Answer> apply,
            Impact231 impact=Impact231.Private, Audience231 audience=Audience231.Both,
            string route=null, Func<Decision231,Response,Answer> preview=null)
        {
            if((apply==null)!=(audience==Audience231.Turn) || (route==null)!=(preview==null))
                throw new InvalidOperationException(kind);
            Rules.Add(kind,new Rule{Shape=shape,Apply=apply,Impact=impact,Audience=audience,Route=route,Preview=preview});
        }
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
        static bool Contract(Order o) => Only(o,"tswyrfoca") &&
            (o.Arg==null || (o.Kind=="renew" || o.Kind=="offer" && o.Seller<0) && Pay29.Valid(o.Club,o.Amount,o.Cut29)) && o.Role>=0 && o.Role<=2 && o.Option>=0 && o.Option<=2 &&
            o.Fee>=0 && Money(o.Fee) && (o.Kind=="offer" || o.Fee==0) &&
            o.Amount>=1 && o.Amount<=Pay29.MaxWage && o.Years>=1 && o.Years<=4;
        static bool Units(Order o) => Only(o,"pab") && o.Take?.Length==18 && o.Arg?.Length==4 &&
            o.Arg.All(x=>x>='0' && x<='3') && (o.Ref23==null ||
            o.Ref23.Length==18 && o.Ref23.All(x=>x=='0'||x=='1'));

        static Rules23()
        {
            foreach(string k in new[]{"ready","cancel"}) Add(k,o=>Only(o,""),null,audience:Audience231.Turn);
            Add("skip",o=>Only(o,"oc") && o.Option>=1 && o.Option<=31,null,audience:Audience231.Turn);
            Add("number",o=>Only(o,"to"),d=>d.Number(),Impact231.Public);
            Add("captain64",o=>Only(o,"t"),d=>d.Letter64(2));
            Add("alternate64",o=>Only(o,"t"),d=>d.Letter64(1));
            Add("removeLetter64",o=>Only(o,"t"),d=>d.Letter64(0));
            Add("tactic",o=>Only(o,"toa") && o.Option>=0 && o.Option<=2,d=>d.Tactic());
            Add("coachRoles",o=>Only(o,"t"),d=>d.CoachRoles());
            Add("line",o=>Only(o,"orp") && o.Role>=0 && o.Role<=1 && o.Take?.Length==3-o.Role,d=>d.Line());
            Add("unline",o=>Only(o,"o"),d=>d.Unline());
            Add("autoUnits",o=>Only(o,""),d=>d.AutoUnits());
            Add("units",Units,d=>d.Units());
            Add("friendly",o=>Only(o,"pc") && o.Confirm,d=>d.Friendly());
            Add("goalie",o=>Only(o,o.Target==null?"":"t"),d=>d.Goalie());
            Add("focus",o=>Only(o,"tab") && o.Ref23==OpeningSkills341.Schema && Token(o.Arg),d=>d.Focus());
            Add("intensity",o=>Only(o,"to"),d=>d.Intensity());
            Add("style",o=>Only(o,"o"),d=>d.Style());
            Add("load",o=>Only(o,"o"),d=>d.Load());
            Add("psychology",o=>Only(o,"t"),d=>d.Psychology());
            Add("discuss",o=>Only(o,"t"),d=>d.Discuss());
            Add("feedback",o=>Only(o,"to"),d=>d.Feedback());
            Add("mentor",o=>Only(o,"ta") && Token(o.Arg),d=>d.Mentor());
            Add("unmentor",o=>Only(o,"t"),d=>d.Unmentor());
            Add("watch",o=>Only(o,"tc"),d=>d.Watch());
            Add("favorite",o=>Only(o,"tc"),d=>d.Favorite26());
            Add("favoriteOptions",o=>Only(o,"to") && o.Option>=0 && o.Option<=Alerts26.All,d=>d.Favorite26());
            Add("favoriteRead",o=>Only(o,"to") && o.Option>=0,d=>d.Favorite26());
            Add("scout",o=>Only(o,"to"),d=>d.Scout());
            Add("department9",o=>Only(o,"o") && o.Option>=1 && o.Option<=3,d=>d.Department9(),Impact231.Public);
            Add("search428",o=>Only(o,"tab") && Token(o.Arg) && Token(o.Ref23) && Criteria428.Parse(o.Arg)!=null,d=>d.Search428());
            Add("trip9",o=>Only(o,"o") && o.Option>=0 && o.Option<=6,d=>d.Department9());
            Add("delegate9",o=>Only(o,"o") && o.Option>=0 && o.Option<=1,d=>d.Department9());
            Add("scoutDeep",o=>Only(o,"to"),d=>d.Scout());
            // Availability changes for every manager. No terms are published.
            Add("hire",o=>Only(o,"o"),d=>d.Scout(),Impact231.Public);
            Add("scoutRenew",o=>Only(o,"o"),d=>d.Scout());
            Add("scoutFire",o=>Only(o,"o"),d=>d.Scout(),Impact231.Public);
            Add("help",o=>Only(o,"c"),d=>d.Help());
            Add("list",o=>Only(o,"tc"),d=>d.List(),Impact231.Public);
            foreach(string k in new[]{"down","rehab"}) Add(k,o=>Only(o,"to"),d=>d.Down(),Impact231.Roster);
            Add("promote",o=>Only(o,"t"),d=>d.Promote(),Impact231.Roster);
            Add("callMhl",o=>Only(o,"t"),d=>d.Move9(true),Impact231.Roster);
            Add("returnMhl",o=>Only(o,"t"),d=>d.Move9(false),Impact231.Roster);
            Add("graduate",o=>Only(o,"t"),d=>d.Graduate(),Impact231.Roster);
            Add("claim",o=>Only(o,"tc"),d=>d.Claim());
            Add("draft",o=>Only(o,"tc"),d=>d.Draft(),Impact231.Roster);
            Add("read",o=>Only(o,"to") && o.Target.Length==44,d=>d.Read());
            Add("expiredSwap",o=>Only(o,"to") && o.Target.Length==44,d=>d.ExpiredSwap());
            Add("readAll",o=>Only(o,""),d=>d.ReadAll());
            Add("reply",o=>Only(o,"to") && o.Target.Length==44,d=>d.Reply());
            Add("exchange",o=>Only(o,"toc") && o.Target.Length==44,d=>d.Exchange());

            Add("offer",Contract,d=>d.Offer(),route:"card",preview:ContractPreview);
            Add("renew",Contract,d=>d.Renew(),route:"card",preview:ContractPreview);
            Add("role",Contract,d=>d.Role(),route:"card",preview:ContractPreview);
            Add("withdraw",o=>Only(o,"t"),d=>d.Withdraw());
            Add("release",o=>Only(o,"torc") && o.Option>=0 && o.Option<=100 && (o.Role==0 || o.Role==1),
                d=>d.Release(),Impact231.Roster,route:"quote",preview:TradePreview);
            Add("sell",o=>Only(o,"tsfc") && o.Fee>=0 && Money(o.Fee),d=>d.Sell(),route:"quote",preview:TradePreview);
            Add("package",o=>Only(o,"spgfcb") && o.Take!=null && o.Give!=null && Money(o.Fee) &&
                (o.Ref23==null || Id(o.Ref23) || o.Ref23.Length==44),d=>d.Package(),route:"quote",preview:TradePreview);
            foreach(string k in new[]{"accept","reject","recall"})
                Add(k,o=>Only(o,"t"),d=>d.Respond(),audience:Audience231.Participants);
            Add("counter",o=>Only(o,"tf") && o.Fee>=0 && Money(o.Fee),d=>d.Counter(),audience:Audience231.Participants);
            Add("price",o=>Only(o,"o"),d=>d.Price());
            // The second contract and sporting rights exist only with the G7.3 league registry.
            Add("leagueTrade",o=>Only(o,"c") && o.Confirm || LeagueShape24(o),d=>d.LeagueTrade(),Impact231.Private,
                route:"quote",preview:(d,r)=>d.LeagueTrade(r));
            Register24();
            RegisterNhl82();
            RegisterDraft84();
            RegisterYouthMarket9();
            RegisterInternational85();
            RegisterListings87();
            RegisterClub23();
            // Read-only, so Confirm cannot satisfy both Only and the act route.
            Add("brief64",o=>Only(o,"t") && (o.Target=="desk" || o.Target.Length==44),d=>Answer.No("Только консультация."),
                route:"quote",preview:(d,r)=>d.Brief64(r));
        }

        static Answer ContractPreview(Decision231 d,Response r)=>d.PreviewContract(r.Card);
        static Answer TradePreview(Decision231 d,Response r)=>d.PreviewTrade(r);
        internal static Rule Find(Order o)=>o?.Kind!=null && Rules.TryGetValue(o.Kind,out var rule)?rule:null;
        internal static bool Allowed(Order o,bool shared,string route)
        {
            var rule=Find(o);
            if(rule==null || !LeagueRoute82(o) || (shared ? o.Kind=="leagueTrade" && o.Target==null :
                rule.Audience==Audience231.Participants || rule.Audience==Audience231.Turn))return false;
            if(o.Bonus!=0 || o.Arg!=null && !Token(o.Arg) || o.Ref23!=null && !Token(o.Ref23) ||
                !Vector(o.Take) || !Vector(o.Give) || !rule.Shape(o))return false;
            return route=="act" ? rule.Route==null || o.Confirm : rule.Route==route && !o.Confirm;
        }

        internal static bool Valid(Query q)
        {
            if(q?.Candidate36!=null && q.Kind!="compareList36")return false;
            if(q?.Kind=="club23") return ClubRead23(q);
            if(q==null || q.After<0 || q.Version< -1 || (q.Name!=null && (!Token(q.Name) || q.Name.Length>24)) ||
                (q.Kind!="join" && (q.Name!=null || q.Club!=0)) || (q.Kind!="season" && q.Year!=0)) return false;
            var o=q.Command;
            if(o!=null && (!Id(o.Room) || !Id(o.Id) || !Token(o.Kind) || o.Number<1 || o.Day<0 || o.Revision<0 ||
                !Allowed(o,true,q.Kind)))return false;
            switch(q.Kind)
            {
                case "join": return o==null && q.Target==null && Token(q.Name) && Registry7.Slot(q.Club)>=0;
                case "sync": case "season": return o==null && q.Target==null;
                case "game": case "compare": case "seasons51": return o==null && Token(q.Target);
                case "compareList36": return o==null && Token(q.Target) && Token(q.Candidate36) && q.Target!=q.Candidate36;
                case "card": return Token(q.Target) && (o==null || o.Target==q.Target);
                case "quote": case "act": return q.Target==null && o!=null;
                default: return false;
            }
        }
    }
}
