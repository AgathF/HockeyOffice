using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    // Allow lists only. No transport contract refers to Career, Player, Report,
    // Manager, ClubMessage, MatchPlayer or another persisted domain object.
    internal static class Wire
    {
        // Shared cards and department commands require the same projection policy.
        internal const int Protocol = 7, Fields = 17, Visibility = 13;
        internal static readonly string LanHello = "HO2."+Protocol+"."+Fields+"."+Visibility;
        internal static bool Compatible344(LeagueView view) =>
            view!=null && view.Schema==Fields && view.Policy==Visibility && view.Skills344==OpeningSkills341.Schema &&
            view.Client11==Snapshots11.Client && Snapshots11.Valid(view.Skills11,view.Opening11,view.World11);
        internal const int Limit = 8 * 1024 * 1024;
        internal static JavaScriptSerializer Json()
        {
            return new JavaScriptSerializer { MaxJsonLength = Limit, RecursionLimit = 20 };
        }
        internal static string Hash(string value)
        {
            using (var h = SHA256.Create())
                return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }
        internal static string Token()
        {
            byte[] data = new byte[24];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(data);
            return Convert.ToBase64String(data).Replace('/', '_').Replace('+', '-');
        }
        internal static string NewId() { return Guid.NewGuid().ToString("N"); }
    }

    internal sealed partial class Order
    {
        public string Room, Id, Kind, Target;
        public int Club, Day, Seller, Amount, Years, Role, Fee, Bonus, Option;
        public long Number, Revision=-1;
        public string Arg, Ref23;
        public string[] Take, Give;
        public bool Confirm;
        // Arg and Ref23 are both covered by the existing receipt digest.
        // A missing key must not silently cancel the current training focus.
        internal const string CoachFocus344 = "@coach";
        internal Order Focus344(string key)
        {
            Ref23=OpeningSkills341.Schema;
            Arg=key??CoachFocus344;
            return this;
        }
        // Keep receipt digest v1 across wire protocol upgrades for migrated rooms.
        // Hash a fixed tuple. Framework reflection may return JSON members in a different order after GC.
        internal string Digest()
        {
            if(Revision>=0) return Wire.Hash(Wire.Json().Serialize(new object[]{2,Room,Id,Kind,Target,
                Club,Day,Seller,Amount,Years,Role,Fee,Bonus,Option,Number,Confirm,Revision,Arg,Ref23,Take,Give}));
            return Wire.Hash(Wire.Json().Serialize(new object[]{1,Room,Id,Kind,Target,
                Club,Day,Seller,Amount,Years,Role,Fee,Bonus,Option,Number,Confirm}));
        }
        internal static Order Make(Overview v, string kind, string target = null)
        {
            return new Order { Room = v.League.Room, Club = v.Club, Day = v.League.Day,
                Id = Wire.NewId(), Number = v.Next, Revision=v.League.Version, Kind = kind, Target = target };
        }
    }

    internal sealed class Answer
    {
        public bool Ok, Repeat;
        public string Text;
        internal static Answer No(string text) { return new Answer { Text = text }; }
        internal static Answer Yes(string text) { return new Answer { Ok = true, Text = text }; }
    }

    internal sealed class SeatInfo
    {
        public int Slot, Club, ClubKey24;
        public bool Ready;
        public string Id, Name;
    }
    internal sealed partial class PlayerRow
    {
        public string Id, Name, Position, RatingText36, Group36, Pay422, ClubValue424, End424;
        public int Team, Rating, Age, Wage, Cut29, Back;
    }
    internal sealed partial class CardInfo
    {
        public string Id, Forecast, Fit, Contract, Scout, Talk, Request, Observed, Hand, Focus, CountryNote;
        public Dictionary<string, string> Skills = new Dictionary<string, string>();
        public Dictionary<string, string> Positions = new Dictionary<string, string>();
    }
    internal sealed class GameRow
    {
        public int Day, Home, Away, Goals, Against, Stage;
        public string Key,Finish22;
        public bool Forfeit, Replay, Future24, Full24;
    }
    internal sealed class RankRow
    {
        public int Club, Played, Wins, Points, Goals, Against;
    }
    internal sealed class LeagueView
    {
        public int Schema, Policy, Day, Year, Capacity;
        public long Version;
        public string Room, Skills344, Client11, World11, Skills11, Opening11;
        public SeatInfo[] Seats;
        public PlayerRow[] Players;
        public GameRow[] Games;
        public RankRow[] Lower24;
        public RankRow[] North82,Junior82;
        public RankRow[] Table;
    }
    internal sealed partial class BidInfo
    {
        public string Id, Player;
        public int Buyer, Seller, Salary, Cut29, Fee, Bonus, Term, Role, Until;
    }
    internal sealed partial class Letter
    {
        public int Index, Day;
        public string From, Subject, Body;
        public bool Read, Exchange;
    }
    internal sealed partial class Overview
    {
        public LeagueView League;
        public long Next;
        public int Club, Payroll, Cap, Floor, Cash, Style, Load, Price, After, Total;
        public string Goalie, NextGame;
        public bool Help;
        public string[] Feed;
        public GuestStaff36[] Staff36;
        // Kept outside LeagueView. A missing key is the same as six unknowns and an unknown side.
        public Dictionary<string,string> Ice=new Dictionary<string,string>(StringComparer.Ordinal);
        public Letter[] Mail;
        public BidInfo[] Offers;
    }
    internal sealed class PublicSkater
    {
        public string Id, Name;
        public int Side, Jersey, Goals, Assists, Shots, Ice, Saves, Against;
        public bool Goalie;
    }
    internal sealed class PublicShot
    {
        public int Second, Side;
        public string Shooter, ScreenBy42, Move322;
        public double X, Y, Chance;
        public bool Safe322;
        public bool Goal, Frozen;
    }
    internal sealed class PublicPenalty
    {
        public int Start, Released, Side;
        public string Player;
    }
    internal sealed class BroadcastData
    {
        public GameRow Game;
        public PublicSkater[] Squad;
        public PublicShot[] Shots;
        public PublicPenalty[] Box;
        public PublicMatch321 Decisions;
        public string Tracks;
        public League322 IceRules322;
        public GoalieClip322[] GoaliePlays;
        public bool Units, Pressure;
        public int[] Systems;

        // Only used by RinkBoard as a local replay. Never simulate from these data.
        internal PeriodGame ForBoard()
        {
            return new PeriodGame { Home = Game.Home, Away = Game.Away, Stage=Game.Stage, Period=3,
                Score=new[]{Game.Goals,Game.Against}, Rules=Decisions?.ForBoard(),
                DecidingShooter=Decisions?.Winner(), Shootout=Decisions?.Winner()!=null,
                IceRules322=IceRules322, Plays322=GoaliePlays?.ToList(),
                Systems = Systems, UnitMovement = Units, ReadPressure = Pressure, PositionFrames = Convert.FromBase64String(Tracks),
                Squad = Squad.Select(p => new MatchPlayer { Id=p.Id, Name=p.Name, Jersey=p.Jersey, Side=p.Side, Goalie=p.Goalie }).ToList(),
                ShotLog = Shots.Select(s => new LocatedShot { Side=s.Side, Second=s.Second, Shooter=s.Shooter,
                    Goal=s.Goal, X=s.X, Y=s.Y, Chance=s.Chance, Frozen=s.Frozen,
                    ScreenBy42=s.ScreenBy42, Move322=s.Move322, Safe322=s.Safe322 }).ToList(),
                BoxVisits = Box.Select(b => new PenaltyVisit { Start=b.Start, Side=b.Side, Released=b.Released, Player=b.Player }).ToList()
            };
        }
    }

    internal static partial class Projection
    {
        static partial void ClubView23(Career c, Manager m, Overview v);
        internal static SeatInfo[] Seats(RoomData room)
        {
            return room.Members.Select(m => new SeatInfo { Id=m.Id, Slot=m.Slot, Club=m.Club, ClubKey24=Registry7.Keys[m.Club], Name=m.Name, Ready=m.Ready }).ToArray();
        }
        internal static string GameId(PeriodGame g)
        {
            return g.Day + "-" + g.Home + "-" + g.Visitors + "-" + g.Stage;
        }
        static GameRow Summary(PeriodGame g)
        {
            return new GameRow { Day=g.Day, Home=g.Home, Away=g.Visitors, Stage=g.Stage,
                Goals=g.Score[0], Against=g.Score[1], Forfeit=g.Forfeit, Key=GameId(g),
                Replay=!g.SummaryOnly && g.FrameCount > 0 };
        }
        internal static LeagueView Public(Career c)
        {
            return new LeagueView { Schema=Wire.Fields, Policy=Wire.Visibility, Skills344=c.SkillsVersion341, Day=c.Day,
                Client11=Snapshots11.Client, World11=c.DataStamp11, Skills11=c.SkillsHash341, Opening11=c.OpeningHash11,
                Year=c.SeasonYear, Capacity=c.Room.Capacity, Version=c.Room.Version, Room=c.Room.Id,
                Seats=Seats(c.Room),
                Players=c.PublicPool24().Select(p => new PlayerRow {
                    Id=p.Id, Name=p.Name, Team=p.Team, Rights24=c.Rights73(p), LoanTo24=p.AffiliateId>0?Registry7.VSlot(p.AffiliateId):-1, Position=p.Position, Age=p.DisplayAge344(c.Date), Jersey=p.Jersey,
                    Listed=c.Advertised87(p), ForSale87=c.Ad87(p)?.Sale==true,
                    Wage=Nhl82.Is(p.Team) || c.Farm.Contains(p) || p.Team < 0 || c.Managed(p.Team) || p.TermsG41==null || p.TermsG41.Evidence=="model" ? 0 : p.Wage,
                    // Ratings depend on the viewer. Populate only inside AsManager.
                    Rating=0,
                    Back=p.Team < 0 ? 0 : p.ReturnDay }).ToArray(),
                Games=c.Games.Where(g => g.Period == 3 && (g.Day >= Career.August(c.SeasonYear) || !g.SummaryOnly))
                    .Select(Summary).Concat(c.World73?c.VhlGames.Where(g=>g.Year==c.SeasonYear).Select(LowerGame24):Enumerable.Empty<GameRow>()).OrderByDescending(g=>g.Day).ToArray(),
                Lower24=c.World73?LowerRank24(c,c.SeasonYear):null,
                North82=c.HasNhl82?NhlRank82(c,c.SeasonYear):null,
                Junior82=c.World73?c.JuniorRanks82(c.SeasonYear):null,
                Table=c.Standings().Select(t => new RankRow { Club=t.Club, Played=t.Played,
                    Points=t.Points, Goals=t.For, Against=t.Against, Wins=t.Wins+t.Overtime+t.Shootouts }).ToArray()
            };
        }
        internal static Overview Personal(Career c, Manager m, int after)
        {
            var v = new Overview { League=Public(c), Next=m.Receipts.Count+1, Club=m.Club };
            c.AsManager(m.Club, () => {
                var rows=v.League.Players.ToDictionary(x=>x.Id);
                var scanned=new HashSet<string>(c.Reports.Where(r=>r.ReadyDay<=c.Day && r.Scan31!=null && PrivateReport9(c,r) && r.Scan31.Intel9 && !r.Scan31.Migrated).Select(r=>r.PlayerId));
                foreach(var p in c.PublicPool24())
                {
                    rows[p.Id].Actions=Actions82(c,p);
                    rows[p.Id].Country64=c.MarketCountry64(p,m.Club);
                    rows[p.Id].Block87=c.Block87(p,m.Club);
                    rows[p.Id].International36=c.OnInternationalMarket85(p,m.Club);
                    Ratings36(c,p,rows[p.Id]);
                    rows[p.Id].Pay422=c.MarketPay14(p);
                    c.TradeRow424(p,rows[p.Id]);
                    if(p.AffiliateId>0)rows[p.Id].Group36=c.ClubNameV2(p);
                    string visible;
                    if(p.Team==m.Club || scanned.Contains(p.Id))
                    {
                        var card=c.View31(p);
                        visible=String.Concat(Skills31.Slots.Select(k=>card.Positions[k]))+card.Hand;
                    }
                    else visible="??????"+PublicPositions32.Hand(c,p);
                    if(visible!="???????") v.Ice.Add(p.Id,visible);
                }
                var ownPay=c.PublicPool24().Where(p=>p.Team==m.Club && !p.Retired && !p.Relief).ToDictionary(p=>p.Id);
                foreach(var row in v.League.Players.Where(x=>x.Team==m.Club))
                {
                    row.Wage=ownPay[row.Id].Wage;
                    row.Cut29=ownPay[row.Id].Cut29;
                }
                v.Sport=Sport23(c);
                v.International85=International85(c,m.Club);
                v.Sport.Additional36=Additional36(c,rows.Keys);
                if(c.HasNhl82 && Nhl82.Is(m.Club))
                {
                    v.Cap82=c.CapView82(m.Club);
                    v.Draft84=Draft84(c,m.Club);
                    v.Trades82=c.ExchangeView82(m.Club);
                }
                v.Leagues24=Board24(c,m);
                ClubView23(c,m,v);
                v.Payroll=c.Payroll(m.Club); v.Cap=c.Cap73(m.Club); v.Floor=c.Floor7(m.Club);
                v.Cash=c.Cash[m.Club]; v.Style=c.Style; v.Load=c.PracticePlan[m.Club];
                v.Help=c.DelegateDepth; v.Price=c.Accounts[m.Club].PricePlan;
                v.Goalie=c.NextStartingGoalie;
                var f=c.NextClubGame();
                v.NextGame=f == null ? "Ожидаем календарь" : c.DateOf(f.Day) + "   " +
                    Hockey.Clubs[f.Home] + " — " + Hockey.Clubs[f.Away];
                v.After=after < 0 || after > m.Feed.Count ? 0 : after;
                v.Total=m.Feed.Count;
                v.Feed=m.Feed.Skip(v.After).Take(500).ToArray();
                v.Staff36=Staff36(c);
                v.Mail=c.Inbox.Select((x,i) => new Letter { Index=i, Day=x.Day, From=x.Sender, Staff64=x.Staff64!=null, Search428=c.Source428(x), Choices=Replies23(x), Player=x.PlayerId, Key23=LetterKey23(x,i),
                    Offered=x.OfferedId, Take=x.Package42?.Take.ToArray(), Give=x.Package42?.Give.ToArray(), Payment=x.Package42?.Fee??0,
                    Subject=x.Subject, Body=NhlMoney82.Caption(m.Club,x.Body+(string.IsNullOrEmpty(x.Resolution)?"":"\r\n"+x.Resolution)), Read=x.Seen,
                    Exchange=x.Subject=="Предложение обмена" && string.IsNullOrEmpty(x.Resolution) }).Reverse().OrderByDescending(x=>x.Day).Take(250).ToArray();
                v.Offers=c.AgentOffers.Where(o => o.Club == m.Club && !o.Cross85).Select(o => new BidInfo {
                    Id=o.BidId, Player=o.PlayerId, Buyer=m.Club, Seller=-1, Fee=0,
                    Salary=o.Wage,Cut29=o.Cut29, Bonus=ContractPolicy42.Signing(o.Signing), Term=o.Years, Role=o.Role, Until=o.Due
                }).Concat(c.Room.Requests.Where(r => r.Seller == m.Club || r.Buyer == m.Club).Select(r =>
                    new BidInfo { Id=r.Id, Player=r.Player, Buyer=r.Buyer, Seller=r.Seller, Fee=r.Fee,
                        Counter=r.Counter23, Take=r.Bundle23?.Take.ToArray(), Give=r.Bundle23?.Give.ToArray(),
                        Salary=r.Buyer==m.Club ? r.Salary : 0, Bonus=r.Buyer==m.Club ? ContractPolicy42.Signing(r.Bonus) : 0,
                        Term=r.Buyer==m.Club ? r.Term : 0, Role=r.Buyer==m.Club ? r.Role : -1, Until=r.Until })).Concat(c.LeagueBids24.Where(x=>x.Has(m.Club)).Select(x=>x.View(c,m.Club))).ToArray();
            });
            return v;
        }
        internal static CardInfo Card(Career c, Manager m, string id)
        {
            Player p=Inspectable36(c,m.Club,id);
            if (p==null) return null;
            CardInfo result=null;
            c.AsManager(m.Club,()=>{
                result=PlayerCard231(c,p);
                result.Trend=c.TrendView428(p);
                result.History428=Seasons51(c,p);
                result.Youth9=c.YouthPage9(p);
                // Keep the host's data provenance out of every wire card.
                result.Notes231.Sources=null;
                if(Actions82(c,p).HasFlag(PlayerOptions231.Scout))
                {
                    result.Options36=Plans36(c,p);
                }
                if(Nhl82.Is(p.Team) || p.Team<0 && c.NhlMarket82(p))
                {
                    result.Contract=NhlMoney82.Caption(p.Team,result.Contract);
                    result.Notes231.Financial=NhlMoney82.Caption(p.Team,result.Notes231.Financial);
                    result.Talk=NhlMoney82.Caption(p.Team,result.Talk);
                    if(p.Team!=m.Club)result.Request=null;
                }
                result.Opinion23=NhlMoney82.Caption(m.Club,result.Opinion23);
            });
            return result;
        }
        internal static BroadcastData Replay(Career c, string id)
        {
            if(id!=null && id.StartsWith("m/"))return JuniorReplay82(c,id);
            if(id!=null && id.StartsWith("v/"))
            {
                var low=c.VhlGames.LastOrDefault(x=>Key24(x)==id);
                return low==null?null:new BroadcastData{Game=LowerGame24(low),Squad=low.Box.Read()};
            }
            var g = c.Games.LastOrDefault(x => x.Period==3 && GameId(x)==id);
            if (g==null) return null;
            var b=new BroadcastData { Game=Summary(g), Squad=Squad24(g) };
            if (!b.Game.Replay) return b;
            try
            {
                b.Systems=(int[])g.Systems.Clone(); b.Units=g.UnitMovement; b.Pressure=g.ReadPressure;
                b.Tracks=Convert.ToBase64String(g.PositionFrames);
                b.IceRules322=g.IceRules322; b.GoaliePlays=g.Plays322?.ToArray();
                b.Decisions=PublicMatch321.From(g);
                b.Shots=g.ShotLog.Select(s=>new PublicShot { Side=s.Side, Second=s.Second, Shooter=s.Shooter,
                    X=s.X, Y=s.Y, Chance=s.Chance, Goal=s.Goal, Frozen=s.Frozen,
                    ScreenBy42=s.ScreenBy42, Move322=s.Move322, Safe322=s.Safe322 }).ToArray();
                b.Box=g.BoxVisits.Select(s=>new PublicPenalty { Start=s.Start, Released=s.Released, Side=s.Side,
                    Player=s.Player }).ToArray();
                return b;
            }
            finally { g.ParkReplay(); }
        }
        internal static PublicSkater[] Squad24(PeriodGame g)=>(g.SummaryOnly?g.SummaryRoster():g.Squad).Select(p => new PublicSkater {
                Id=p.Id, Name=p.Name, Side=p.Side, Jersey=p.Jersey, Goalie=p.Goalie, Goals=p.Goals,
                Assists=p.Assists, Shots=p.Shots, Saves=p.Saves, Against=p.Against, Ice=p.IceSeconds
        }).ToArray();
    }
}
