using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Attach public facts to the existing settlement. Do not copy the accountant's
    // ledger, player objects, bids, scouting reports or staff estimates.
    public sealed class PublicDeal5
    {
        [XmlAttribute] public string From, To, FromLeague, ToLeague, Name, ReturnName, Manager, Currency = "RUB";
        [XmlAttribute] public int Year;
        [XmlAttribute] public string Conditions;
        [XmlAttribute] public int FromClub=-1,ToClub=-1;
        [XmlElement("Asset")] public List<Asset5> Extra;
    }

    public sealed class Asset5
    {
        [XmlAttribute] public string Player, Name, Kind;
        [XmlAttribute] public bool Reverse;
    }

    internal sealed class Move5
    {
        internal string Id, Kind, Actor, Currency, From, To, FromLeague, ToLeague, Terms;
        internal int Day, Year, Buyer, Seller, Fee;
        internal int FromClub=-1,ToClub=-1;
        internal bool Has(Feeder5 t)
        {
            return FromLeague==t.League && (FromClub>0?FromClub==t.Id:From==t.Name) ||
                   ToLeague==t.League && (ToClub>0?ToClub==t.Id:To==t.Name);
        }
        internal Asset5[] Assets;
        internal bool HasClub(int t) { return t>=0 && (Seller==t || Buyer==t); }
        internal bool HasLeague(string league) { return league==null || FromLeague==league || ToLeague==league; }
        internal bool HasPlayer(string id) { return Assets.Any(a=>a.Player==id); }
        internal string Route { get { return From+(Kind.Contains("обмен")?" ⇄ ":" → ")+To; } }
        internal string Amount { get { return Fee==0?"—":Math.Abs((long)Fee)+" млн "+(Currency=="RUB"?"₽":Currency); } }
        internal string Side(bool reverse)
        {
            return string.Join(", ",Assets.Where(a=>a.Reverse==reverse).Select(a=>
                (a.Kind=="игрок"?"":a.Kind+" · ")+a.Name));
        }
        internal string Detail {
            get {
                var pieces=new List<string>{Id+"   ·   "+Route+"   ·   "+Actor,
                    Kind.Contains("обмен")?To+" получает "+Side(false):Side(false)+"   ·   "+Kind};
                if(Assets.Any(x=>x.Reverse)) pieces.Add(From+" получает "+Side(true));
                if(Fee!=0)pieces.Add((Fee>0?To:From)+" платит "+Amount);
                if(!string.IsNullOrEmpty(Terms))pieces.Add(Terms);
                return string.Join("\r\n",pieces);
            }
        }
        internal bool IsMatch(string league,string club,string player,string kind,string manager,int min,int max,int? from,int? to)
        {
            if(!HasLeague(league) || (club!=null && From!=club && To!=club && History5.Club(Buyer)!=club && History5.Club(Seller)!=club))return false;
            if((from.HasValue && Day<from.Value) || (to.HasValue && (Day<0 || Day>to.Value)))return false;
            if(Math.Abs((long)Fee)<min || Math.Abs((long)Fee)>max || manager!=null && Actor!=manager)return false;
            if(kind=="Покупка" || kind=="Продажа") {
                if(Kind!="переход" || club!=null && (kind=="Покупка"?To:From)!=club)return false;
            } else if(kind=="Между лигами") {
                if(FromLeague==ToLeague || FromLeague==null || ToLeague==null)return false;
            } else if(kind!=null && Kind!=kind)return false;
            return string.IsNullOrWhiteSpace(player) || Assets.Any(a=>History5.Contains(a.Name,player)||History5.Contains(a.Player,player)) || History5.Contains(Id,player);
        }
    }

    internal static partial class History5
    {
        internal const string K="КХЛ", V="ВХЛ", M="МХЛ", N="НХЛ", Missing="—";
        internal static bool Contains(string text,string part) { return text!=null && text.Replace('ё','е').IndexOf(part.Trim().Replace('ё','е'),StringComparison.CurrentCultureIgnoreCase)>=0; }
        internal static string Club(int t) { return (uint)t<Hockey.Clubs.Length?Hockey.Clubs[t]:Missing; }
        internal static readonly Dictionary<int,string> Junior=Career.JuniorClubs41().ToDictionary(r=>int.Parse(r[0]),r=>r[1]);
        internal static string School(int t) { return Junior.ContainsKey(t)?Junior[t]:"Школа"; }
        internal static string Farm(int id,int t) { return id>0?Affiliate.NameOf(id):"Резерв · "+Club(t); }
        internal static string Date(int day) { return day<0?Missing:Fixture.Start.AddDays(day).ToString("dd.MM.yyyy"); }
        internal static int Year(int day) { var d=Fixture.Start.AddDays(day);return d.Year-(d.Month<8?1:0); }
        internal static string StableName(string name,string id,Dictionary<string,Player> people)
        {
            Player p;
            return name??(people.TryGetValue(id,out p)?p.Name:id);
        }
        internal static Move5 Public(Decision41 d,Dictionary<string,Player> people)
        {
            var h=d.Public5;
            var parts=new List<Asset5>{new Asset5{Kind="игрок",Name=StableName(h?.Name,d.Player,people),Player=d.Player}};
            if(!string.IsNullOrEmpty(d.Other))
                parts.Add(new Asset5{Kind="игрок",Name=StableName(h?.ReturnName,d.Other,people),Player=d.Other,Reverse=true});
            if(h?.Extra!=null)parts.AddRange(h.Extra);
            string kind=d.Kind;
            if(kind=="права НХЛ")parts[0].Kind="права";
            if(kind=="обмен" && parts.Count>2)kind="пакетный обмен";
            bool up=kind=="вызов" || kind=="подмена";
            bool down=kind=="фарм";
            // Legacy rows know the parent, but not the identity of a particular affiliate.
            return new Move5{Id=d.Id,Day=d.Day,Year=h?.Year??Year(d.Day),Kind=kind,Buyer=d.Buyer,Seller=d.Seller,
                FromClub=h?.FromClub??-1,ToClub=h?.ToClub??-1,Actor=h?.Manager??d.Actor??Missing, Fee=d.Fee,Currency=h?.Currency??"RUB",
                From=h?.From??(up?"Резерв · клуб неизвестен":d.Seller>=0?Club(d.Seller):kind=="свободный агент"?"Свободный агент":Missing),
                To=h?.To??(down?"Резерв · клуб неизвестен":d.Buyer>=0?Club(d.Buyer):"Вне клуба"),
                FromLeague=h!=null?h.FromLeague:up?V:d.Seller>=0?K:null,ToLeague=h!=null?h.ToLeague:down?V:d.Buyer>=0?K:null,
                Assets=parts.ToArray(),Terms=h?.Conditions ?? (d.End>0 && d.Buyer>=0 && (kind=="свободный агент" || kind=="продление" || kind=="новичок")?"Договор до 31.05."+d.End:"")};
        }
        internal static IEnumerable<Move5> Moves(Career c,int year=0)
        {
            var people=People(c);
            var seen=new HashSet<string>();
            foreach(var d in c.Transactions41)
            {
                if(year!=0 && (d.Public5?.Year??Year(d.Day))!=year || !seen.Add(d.Id))continue;
                yield return Public(d,people);
            }
            foreach(var v in c.VhlMoves41.Where(v=>year==0 || v.Year==year))
            {
                string key="V-"+v.Year+"-"+v.Id;
                if(!seen.Add(key))continue;
                yield return new Move5{Id=key,Kind="переход ВХЛ",Day=v.Day5,Year=v.Year,FromLeague=V,ToLeague=v.To>0?V:null,
                    FromClub=v.From,ToClub=v.To,From=v.From5??Farm(v.From,v.Parent),To=v.To5??(v.To>0?Affiliate.NameOf(v.To):"Вне лиг"),
                    Actor=v.Day5<0?Missing:"ИИ",Seller=v.Parent,Buyer=-1,Currency="RUB",
                    Assets=new[]{new Asset5{Kind="игрок",Name=v.Name,Player=v.Id}}};
            }
        }
        internal static Dictionary<string,Player> People(Career c)
        {
            return c.Players.Concat(c.VhlPlayers41()).Concat(c.Youth41).Concat(c.Reserve82).GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>g.First());
        }
    }

    public partial class Career
    {
        string Actor5(int buyer,int seller,string role)
        {
            if(role=="ИИ")return role;
            int t=buyer>=0 && Managed(buyer)?buyer:seller;
            if(t<0 || !Managed(t))return role;
            var manager=Room?.Members.FirstOrDefault(x=>x.Club==t);
            return role+" · "+(manager==null?History5.Club(t):manager.Name+" ("+History5.Club(t)+")");
        }
        PublicDeal5 StartPublic5(Player p,Player other,string kind)
        {
            bool farm=p.InSystem;
            return new PublicDeal5 {Year=SeasonYear,Name=p.Name,ReturnName=other?.Name,Currency=Nhl82.Is(p.Team)?"USD":"RUB",
                FromClub=farm?p.AffiliateId:p.Team,FromLeague=farm?History5.V:p.Team>=0?LeagueName7(p.Team):null,
                From=farm?History5.Farm(p.AffiliateId,p.Team):p.Team>=0?History5.Club(p.Team):kind=="новичок"?"Школа":"Свободный агент"};
        }
        void ConfirmPublic5(Decision41 d,Player p)
        {
            var h=d.Public5;
            h.Manager=Actor5(d.Buyer,d.Seller,d.Actor);
            if(Nhl82.Is(d.Buyer) || Nhl82.Is(d.Seller))h.Currency="USD";
            h.ToClub=d.Buyer<0?-1:p.InSystem?p.AffiliateId:d.Buyer;
            h.ToLeague=d.Buyer<0?null:p.InSystem?History5.V:LeagueName7(d.Buyer);
            h.To=d.Buyer>=0?(p.InSystem?History5.Farm(p.AffiliateId,p.Team):History5.Club(d.Buyer)):
                d.Kind=="завершение карьеры"?"Завершил карьеру":"Свободный агент";
            if(d.Kind=="фарм" && p.WaiverUntil>Day){d.Kind="список отказов";h.To="Список отказов";h.ToLeague=History5.K;h.ToClub=d.Seller;}
            if(d.Kind=="отказы"){h.From=History5.Club(d.Seller);h.FromLeague=History5.K;h.FromClub=d.Seller;h.Manager=Actor5(d.Buyer,-1,Managed(d.Buyer)?"менеджер":"ИИ");}
            if(d.Kind=="завершение карьеры")h.Manager="Игрок";
        }
        // Settlement owns the single identifier and fee. The caller supplies
        // only additional public assets of the same accepted exchange, before Finish41.
        internal static void PackageAssets5(Decision41 d,params Asset5[] assets)
        {
            if(d.Kind!="обмен" || d.Public5==null || string.IsNullOrEmpty(d.Other))throw new ArgumentException("Нужен обмен");
            var ids=new HashSet<string>{d.Player,d.Other};
            var list=new List<Asset5>();
            foreach(var a in assets)
            {
                if(string.IsNullOrWhiteSpace(a.Name) || (a.Kind!="игрок" && a.Kind!="права" && a.Kind!="выбор драфта") ||
                    a.Kind=="игрок" && string.IsNullOrWhiteSpace(a.Player) || a.Player!=null && !ids.Add(a.Player))
                    throw new ArgumentException("Повтор или неполный актив");
                list.Add(new Asset5{Player=a.Player,Name=a.Name,Kind=a.Kind,Reverse=a.Reverse});
            }
            d.Public5.Extra=list;
        }
        // External early releases are distinct from expiry. The actual contract
        // engine must settle and clear the contract before calling this adapter.
        internal bool ConfirmRelease5(string receipt,Player p,int former,string role,Decision41 settlement=null)
        {
            if(string.IsNullOrWhiteSpace(receipt) || p==null || p.Team>=0 || p.Signed || p.Retired ||
                former<0 || former>=Hockey.Clubs.Length || Transactions41.Any(x=>x.Id==receipt))return false;
            if(settlement!=null)
            {
                if(settlement.Id!=receipt || settlement.Seller!=former || settlement.Player!=p.Id)return false;
                Finish41(settlement,p);
                return true;
            }
            Transactions41.Add(new Decision41 {Id=receipt,Day=Day,Kind="расторжение",Player=p.Id,Seller=former,Buyer=-1,Actor=role,
                Public5=new PublicDeal5{Year=SeasonYear,FromClub=former,From=History5.Club(former),To="Свободный агент",Name=p.Name,
                    FromLeague=LeagueName7(former),Currency=Nhl82.Is(former)?"USD":"RUB",Manager=Actor5(-1,former,role)}});
            return true;
        }

        // Non-monetary events which previously had no entry in G4.1.
        internal void Route5(Player p,string kind,int seller,int buyer,string from,string to,string l1,string l2,string role="ИИ")
        {
            string key="R-"+Day+"-"+kind+"-"+p.Id+"-"+seller+"-"+buyer;
            for(int i=Transactions41.Count-1;i>=0 && Transactions41[i].Day==Day;i--)if(Transactions41[i].Id==key)return;
            Transactions41.Add(new Decision41 {Id=key,Day=Day,Kind=kind,Seller=seller,Buyer=buyer,Player=p.Id,Actor=role,
                Public5=new PublicDeal5 {Year=SeasonYear,From=from,To=to,Name=p.Name,FromLeague=Nhl82.Is(seller)?History5.N:l1,ToLeague=Nhl82.Is(buyer)?History5.N:l2,
                    Currency=Nhl82.Is(seller)||Nhl82.Is(buyer)?"USD":"RUB",FromClub=l1==History5.M?p.JuniorClub41:l1==History5.V?p.AffiliateId:seller,
                    ToClub=l2==History5.V?p.AffiliateId:buyer,Manager=Actor5(buyer,seller,role)}});
        }
    }
}
