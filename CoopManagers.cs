using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HockeyOffice
{
    // Only the host serializes these classes. They are never transport contracts.
    public sealed class RoomData
    {
        public int Format, Capacity;
        public bool Lan;
        public string Id, ClubOrder;
        public long Version;
        public List<Manager> Members = new List<Manager>();
        public List<TransferTag> Transfers = new List<TransferTag>();
        public List<TransferRequest> Requests = new List<TransferRequest>();
        public List<string> Invitations = new List<string>();
        public List<IpSeat> Direct;
        public string Certificate;
        public string Key;
    }

    public sealed class TransferTag
    {
        public string Id, Player;
        public int Day, Buyer, Seller;
    }

    public sealed partial class TransferRequest
    {
        public string Id, Player;
        public int Buyer, Seller, Fee, Salary, Term, Role, Bonus, Until;
    }

    public sealed class Manager
    {
        public string Id, Name, Credential;
        public int Club, Slot;
        public int ClubKey24=-1;
        public bool ShouldSerializeClubKey24()=>ClubKey24>=0;
        public bool Ready;
        public ManagerDesk Private;
        public List<Receipt> Receipts = new List<Receipt>();
        public List<string> Feed = new List<string>();
    }

    public sealed class Receipt
    {
        public string Id, Fingerprint, Text;
        public long Number;
        public bool Ok;
    }

    // One instance of Career runs the simulation. The primary desk stays in the
    // original fields so that the solo XML layout and hot paths are unchanged.
    public sealed partial class ManagerDesk
    {
        public int Style, LastStyleDay = -10;
        public bool Help,AutoDraft84;
        public string Goalie;
        public List<Talk> Talks = new List<Talk>();
        public List<Talk> Swaps = new List<Talk>();
        public List<Report> Reports = new List<Report>();
        public List<ScoutContract> Scouts = new List<ScoutContract>();
        public List<ClubMessage> Mail = new List<ClubMessage>();
        public List<int> Dates = new List<int>();
        public TrophyBook Badges = new TrophyBook();

        internal void Capture(Career c)
        {
            CaptureSport23(c); AutoDraft84=c.AutoDraft84;
            Style = c.Style; LastStyleDay = c.LastStyleDay; Help = c.DelegateDepth;
            Goalie = c.NextStartingGoalie; Talks = c.Talks; Swaps = c.SwapTalks;
            Reports = c.Reports; Scouts = c.Scouts; Mail = c.Inbox;
            Dates = c.MatchDays; Badges = c.Badges;
        }
        internal void Apply(Career c, int club)
        {
            ApplySport23(c); c.AutoDraft84=AutoDraft84;
            c.Club = club; c.Style = Style; c.LastStyleDay = LastStyleDay;
            c.DelegateDepth = Help; c.NextStartingGoalie = Goalie;
            c.Talks = Talks; c.SwapTalks = Swaps; c.Reports = Reports;
            c.Scouts = Scouts; c.Inbox = Mail; c.MatchDays = Dates; c.Badges = Badges;
        }
    }

    public partial class Career
    {
        public RoomData Room;
        internal bool Managed(int team)
        {
            if (team == Club) return true;
            if (Room != null)
                foreach (var m in Room.Members)
                    if (m.Club == team) return true;
            return false;
        }
        internal ManagerDesk Desk(int team)
        {
            return Room.Members.First(m => m.Club == team).Private;
        }
        internal bool Assisted(int team)
        {
            return team == Club ? DelegateDepth : Desk(team).Help;
        }

        // Calls are serialized by the session. Never carry this scope over await.
        internal void AsManager(int team, Action action)
        {
            if (team == Club) { action(); return; }
            int previous = Club;
            var outgoing = Room.Members.First(m => m.Club == previous);
            var incoming = Desk(team);
            var prior=outgoing.Private; // nested guest -> host -> guest scopes
            outgoing.Private = new ManagerDesk();
            outgoing.Private.Capture(this);
            incoming.Apply(this, team);
            try { action(); }
            finally
            {
                incoming.Capture(this);
                outgoing.Private.Apply(this, previous);
                outgoing.Private = prior;
            }
        }

        void ForManagers(Action action)
        {
            if (Room == null) { action(); return; }
            foreach (var m in Room.Members) AsManager(m.Club, action);
        }

        void MailTo(int team, string sender, string subject, string body, int day,
                    string player = null, string other = null)
        {
            if (!Managed(team)) return;
            var box = team == Club ? Inbox : Desk(team).Mail;
            box.Add(new ClubMessage { Day = day, Sender = sender, Subject = subject,
                Body = body, PlayerId = player, OfferedId = other });
        }

        void NotifyBidders(IEnumerable<AgentOffer> bids, Player p, string result)
        {
            foreach (var bid in bids.Where(b => Managed(b.Club)))
            {
                var history = bid.Club == Club ? Talks : Desk(bid.Club).Talks;
                history.RemoveAll(t => t.PlayerId == p.Id);
                MailTo(bid.Club, p.Name, "Решение по контракту", result, Day, p.Id);
            }
        }

        Player ManagerGoalie(int team)
        {
            if (!Managed(team)) return null;
            string id = team == Club ? NextStartingGoalie : Desk(team).Goalie;
            if(World73 && Lower7(team))return Eligible73(team).FirstOrDefault(p=>p.Id==id && Keeper42(p) &&
                p.ReturnDay<=Day && p.AssignedDay<Day && p.LastFarmGame!=Day);
            return Players.FirstOrDefault(p => p.Team == team && p.Position == "Вратарь" &&
                   !p.Retired && !p.InSystem && p.ReturnDay <= Day && p.Id == id);
        }

        void FinishManagerGame(PeriodGame game)
        {
            foreach (var manager in Room.Members)
            {
                if (manager.Club == Club || (game.Home != manager.Club && game.Visitors != manager.Club)) continue;
                manager.Private.Goalie = null;
                if (!game.Forfeit && !manager.Private.Dates.Contains(game.Day)) manager.Private.Dates.Add(game.Day);
            }
        }

        internal string BuyingIssue(Player p, int buyer, int seller, int wage, int years, int role, int fee, int bonus,int cut29=0)
        {
            bonus=ContractPolicy42.Signing(bonus);
            if (p == null || p.Team != seller || seller == buyer || p.Retired || p.InSystem || p.Relief || p.JuniorRights || p.WaiverUntil>Day)
                return "Игрок сменил клуб или недоступен. Обновите список.";
            if (wage < 1 || wage > SalaryCap || years < 1 || years > 4 || role < 0 || role > 2 ||
                fee < 0 || fee > 10000 || bonus < 0 || bonus > 30 || (seller < 0 && fee != 0))
                return "Проверьте параметры. Для свободного агента компенсация равна нулю.";
            if (seller>=0 && Nhl82.Is(buyer)) return "В НХЛ приобретение действующего договора возможно только через обмен.";
            if (!CanRegister(buyer, p)) return Registration73(buyer,p)??"Игрок не проходит ограничения заявки. Проверьте лимиты или состав обмена.";
            var reason=BidIssue41(p,buyer,wage,years,bonus,fee,cut29);
            if(reason!=null)return reason;
            if (fee + bonus > Math.Max(0, Cash[buyer]))
                return PaymentShortage(buyer,"компенсацию клубу",(fee+bonus)*Million41);
            if (seller >= 0)
            {
                if (p.Position == "Вратарь" && Players.Count(x => x.Team == seller && !x.Retired && x.Position == p.Position) <= 1)
                    return "Нельзя продать последнего вратаря.";
            }
            return null;
        }

        internal string PlayerConsent(TransferRequest r, Player p)
        {
            var terms = Quote(p, r.Buyer, false, r.Term, r.Role, 0);
            return r.Salary<MinimumOffer41(p,r.Buyer,r.Term,r.Role) || r.Salary + ContractPolicy42.Signing(r.Bonus) / r.Term < terms.Accept
                ? "Агент просит " + terms.Ask + " млн ₽ за сезон. Измените условия." : null;
        }

        void RecordTransfer(Player p, int buyer, string id)
        {
            Room.Transfers.Add(new TransferTag { Id=id ?? Wire.NewId(), Day=Day, Player=p.Id, Buyer=buyer, Seller=p.Team });
            foreach(var m in Room.Members.Where(x=>x.Club==p.Team))
            {
                if(m.Club==Club) { if(NextStartingGoalie==p.Id) NextStartingGoalie=null; }
                else if(m.Private.Goalie==p.Id) m.Private.Goalie=null;
            }
        }

        internal void CompleteRequest(TransferRequest r, Player p)
        {
            var request=Begin41("переход",p,r.Buyer,r.Fee,r.Bonus);
            PayFee41(request);
            p.MarketAdjustmentAtSigning = MarketAdjustment(p);
            EndPlayerCommitments(p);
            MovePlayer(p, r.Buyer, r.Id);
            p.Wage = r.Salary; p.Years = r.Term; p.Signed = true; p.Role = Hockey.Roles[r.Role];
            p.ContractStartSeason = Date.Month >= 6 && Date.Month < 8 ? SeasonYear + 1 : SeasonYear;
            StartContract41(p);
            p.ClubEntryDay = p.ReviewFrom = Day;
            p.AppearanceDays.Clear();
            PaySigning(p, r.Bonus);
            Finish41(request,p,hire:true);
            foreach (var m in Room.Members)
            {
                var history = m.Club == Club ? Talks : m.Private.Talks;
                history.RemoveAll(t => t.PlayerId == p.Id);
            }
            Log(p.Name + " переходит в «" + Hockey.Clubs[p.Team] + "».");
        }
    }
}
