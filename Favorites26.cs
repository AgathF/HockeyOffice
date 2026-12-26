using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One baseline per star in the active manager's desk. No copy of the player or of a scouting report.
    public sealed class Favorite26
    {
        [XmlAttribute] public string Id, Access, Last, Rating;
        [XmlAttribute] public int Mask, Team, Price, End, Report=-1, Changed=-1, Checked=-1;
        [XmlAttribute] public bool Unread;
    }

    internal static class Alerts26
    {
        internal const int Price=1, Access=2, Report=4, End=8, Free=16, Move=32, All=63;
        internal static readonly string[] Names={
            "Компенсация снизилась на 10% или больше","Изменилась доступность для сделки",
            "Готов новый отчёт скаута","До конца договора осталось 60 дней",
            "Игрок стал свободным агентом","Игрок перешёл в другой клуб"};
        internal const string Subject="Сводка по избранным";
    }

    // Only the private view gets these fields. Never include a fee threshold or a hidden rating.
    internal sealed class FavoriteView26
    {
        public string Id, Last, Info;
        public int Mask, Changed;
        public bool Unread;
    }

    public sealed partial class ManagerDesk
    {
        public List<Favorite26> Favorites26=new List<Favorite26>();
        public bool ShouldSerializeFavorites26()=>Favorites26.Count!=0;
    }

    internal sealed partial class Decision231
    {
        internal Answer Favorite26()
        {
            var f=game.Star26(o.Target);
            if(o.Kind=="favoriteRead")
            {
                if(f==null || !f.Unread || f.Changed!=k)return invalid;
                f.Unread=false;
                return Answer.Yes("Изменения прочитаны.");
            }
            if(o.Kind=="favoriteOptions")
            {
                if(f==null || f.Mask==k)return invalid;
                f.Mask=k;
                return Answer.Yes("Уведомления сохранены.");
            }
            if((f!=null)==o.Confirm)return invalid;
            if(f!=null)
            {
                game.Favorites26.Remove(f);
                return Answer.Yes("Звезда снята. Игрок остался в списке интересов.");
            }
            var player=game.ScoutTarget36(o.Target);
            if(player==null || !Projection.Actions231(game,player).HasFlag(PlayerOptions231.Scout))return invalid;
            var baseline=game.Observe26(player);
            baseline.Mask=Alerts26.All;
            baseline.Rating=game.Rating36(player);
            if(!game.Watchlist.Contains(player.Id))game.Watchlist.Add(player.Id);
            game.Favorites26.Add(baseline);
            return Answer.Yes(player.Name+" · добавлен в избранное.");
        }
    }

    public partial class Career
    {
        public List<Favorite26> Favorites26=new List<Favorite26>();
        public bool ShouldSerializeFavorites26()=>Favorites26.Count!=0;
        internal Favorite26 Star26(string id)=>Favorites26.Find(x=>x.Id==id);

        internal void Forget26(string id)
        {
            Watchlist.RemoveAll(x=>x==id);
            Favorites26.RemoveAll(x=>x.Id==id);
        }

        // Match the quote in the actual editor. Another manager sets their own price.
        int Fee26(Player p)
        {
            if(p.Team<0 || Managed(p.Team) || Nhl82.Is(p.Team))return 0;
            if(Desk73(p.Team,Club))return Draft73(p,Club).Fee;
            var talk=Talks.FirstOrDefault(x=>x.PlayerId==p.Id && x.Seller==p.Team && x.BlockedUntil==0);
            return Quote(p,Club,true,2,1,talk?.FeeSteps??0).Ask;
        }

        internal int End26(Player p)
        {
            if(p.Team<0 || p.JuniorRights || p.ContractEnd41<2026 || p.NextTerm41>0)return -1;
            return (new DateTime(p.ContractEnd41,Nhl82.Is(p.Team)?6:5,Nhl82.Is(p.Team)?30:31)-Fixture.Start).Days;
        }

        internal Favorite26 Observe26(Player p)
        {
            var f=new Favorite26{Id=p.Id,Team=p.Team,End=End26(p),Checked=Day};
            f.Report=Reports.Where(r=>r.PlayerId==p.Id && Projection.PrivateReport9(this,r) && LocalReportV2(r,p))
                .Select(r=>r.ReadyDay).DefaultIfEmpty(-1).Max();
            if(p.Team==Club)f.Access="В вашем клубе";
            else if(p.JuniorRights || p.InSystem || !Players.Contains(p))f.Access="Права и резерв";
            else if(!Domestic82(Club,p))f.Access="Международный рынок";
            else
            {
                bool buy=DirectIssue87(p,Club)==null;
                bool swap=p.Team>=0 && ExchangeIssue87(p,Club)==null;
                f.Access=buy?(p.Team<0?"Доступен контракт":swap?"Переход или обмен":"Доступен переход"):
                    swap?"Доступен обмен":"Сделка недоступна";
                if(Advertised87(p))f.Access+=Ad87(p)?.Sale==true?" · выставлен на продажу":" · выставлен на обмен";
                if(buy && p.Team>=0)f.Price=Fee26(p);
            }
            return f;
        }

        internal FavoriteView26 FavoriteView26(Favorite26 star)
        {
            var p=ScoutTarget36(star.Id);
            if(p==null || p.Retired || p.Relief)return null;
            var now=Observe26(p);
            return new FavoriteView26{Id=p.Id,Mask=star.Mask,Changed=star.Changed,Unread=star.Unread,
                Last=star.Last==null?null:DateOf(star.Changed)+" · "+star.Last,
                Info=now.Access+(now.Price>0?"\r\nКлубу разово · "+now.Price+" млн ₽. Оклад отдельно.":"")+
                    (now.End>=Day?"\r\nДоговор до "+ContractText41(p):"")};
        }

        void Summary26(IEnumerable<string> changes)
        {
            var lines=string.Join("\r\n",changes);
            if(lines.Length==0)return;
            var mail=Inbox.LastOrDefault(m=>m.Day==Day && m.Subject==Alerts26.Subject);
            if(mail==null)
            {
                Receive("Скаутская служба",Alerts26.Subject,"Двойной щелчок откроет избранное.\r\n\r\n"+lines,Day);
                return;
            }
            mail.Body+="\r\n"+lines;
            mail.Seen=false;
        }

        internal void CheckFavorites26()
        {
            if(Favorites26.Count==0)return;
            var changes=new List<string>();
            foreach(var star in Favorites26.ToArray())
            {
                var p=ScoutTarget36(star.Id);
                if(p==null || p.Retired || p.Relief || !Watchlist.Contains(star.Id))
                {
                    Forget26(star.Id);
                    continue;
                }
                var now=Observe26(p);
                var rating=Rating36(p);
                var notes=new List<string>();
                bool wants(int bit)=>(star.Mask & bit)!=0;
                if(now.Team!=star.Team)
                {
                    if(now.Team<0 && wants(Alerts26.Free))notes.Add("стал свободным агентом");
                    if(now.Team>=0 && wants(Alerts26.Move))notes.Add("перешёл в «"+Hockey.Clubs[p.Team]+"»");
                }
                else
                {
                    if(star.Access!=now.Access && wants(Alerts26.Access))notes.Add(now.Access);
                    // Preserve the reference across smaller cuts, so two consecutive cuts can reach 10%.
                    if(now.Price>0 && now.Price<star.Price && wants(Alerts26.Price))
                    {
                        if(10L*now.Price<=9L*star.Price)notes.Add("компенсация снизилась с "+star.Price+" до "+now.Price+" млн ₽");
                        else now.Price=star.Price;
                    }
                }
                if(now.Report>star.Report && wants(Alerts26.Report))
                    notes.Add(OwnNow27(p)?"готов отчёт скаута · "+Potential(p):"готов отчёт скаута · оценка "+(star.Rating!=null && star.Rating!=rating?star.Rating+" → ":"")+rating);
                if(star.Checked<Day && now.End==Day+60 && star.End==now.End && wants(Alerts26.End))
                    notes.Add("до конца договора "+ContractText41(p)+" осталось 60 дней");
                star.Rating=rating;
                star.Team=now.Team;
                star.End=now.End;
                star.Checked=Day;
                star.Price=now.Price;
                star.Access=now.Access;
                star.Report=now.Report;
                if(notes.Count==0)continue;
                string detail=string.Join(" · ",notes);
                star.Last=star.Changed==Day?star.Last+"\r\n"+detail:detail;
                star.Changed=Day;
                star.Unread=true;
                changes.Add(p.Name+" — "+detail+".");
            }
            Summary26(changes);
        }
    }
}
