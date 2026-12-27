using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class Job7
    {
        [XmlAttribute] public int From,Team,Year,Deadline;
        [XmlAttribute] public bool Accepted;
    }
    public sealed class Desk7
    {
        [XmlAttribute] public int Team,PickYear;
        public string Pick;
        public ManagerDesk Private;
        public List<string> Watch;
    }

    public partial class Career
    {
        public List<Job7> Jobs7=new List<Job7>();
        public List<Desk7> Stored7=new List<Desk7>();
        public bool ShouldSerializeJobs7()=>Jobs7.Count>0;
        public bool ShouldSerializeStored7()=>Stored7.Count>0;

        internal string[] OfficeNames7()
        {
            return Offices7.Select(t=>Hockey.Clubs[t]).ToArray();
        }
        internal void OfferJobs7()
        {
            // Solo prototype: a vacancy is a lack of confidence by the board.
            // There is no separate market for general managers in GK1.
            bool paused=Suspended16(Club);
            foreach(int t in Khl7().Where(t=>t<Registry7.First && t!=Club && !Managed(t) && (paused || Accounts[t].Trust<45))
                .OrderBy(t=>Accounts[t].Trust).Take(2))
            {
                Jobs7.Add(new Job7{From=Club,Team=t,Year=SeasonYear,Deadline=paused?August(SeasonYear+1)-1:Day+14});
                Receive("Правление","Вакансия · "+Hockey.Clubs[t],"До "+DateOf(Jobs7.Last().Deadline)+
                    " можно принять приглашение в разделе лицензирования. Без вашего согласия клуб не сменится.",Day);
            }
        }
        internal IEnumerable<Job7> Vacancies7() => Jobs7.Where(j=>!j.Accepted && j.From==Club &&
            j.Year==SeasonYear && Day<=j.Deadline && Khl7().Contains(j.Team) && !Managed(j.Team) && (Lower7(Club) || Suspended16(Club)));
        internal string AcceptJob7(int t)
        {
            var j=Vacancies7().FirstOrDefault(x=>x.Team==t);
            if(Room!=null || j==null)return "Вакансия уже закрыта.";
            var old=new Desk7{Team=Club,Private=new ManagerDesk(),Watch=Watchlist,Pick=DraftPick,PickYear=DraftYear};
            old.Private.Capture(this);
            old.Private.Badges=new TrophyBook();
            Stored7.RemoveAll(d=>d.Team==Club);Stored7.Add(old);
            var prior=Stored7.Find(d=>d.Team==t);
            var next=prior?.Private??new ManagerDesk{Style=ClubStyle(t)};
            next.Badges=Badges;
            next.Apply(this,t);
            if(prior==null)TakeOffice232(t);
            Stored7.Remove(prior);
            DraftYear=prior?.PickYear??0;DraftPick=prior?.Pick;Watchlist=prior?.Watch??new List<string>();
            StarterScoutGranted=Scouts.Count!=0;GrantStarterScout();
            j.Accepted=true;
            if(FieldFor7()!=null)FieldFor7().Manager=t;
            Log("Менеджер принял предложение клуба «"+Hockey.Clubs[t]+"».");
            return "Новый клуб · "+Hockey.Clubs[t];
        }

        internal Fixture[] Fixtures7(int team,int year)
        {
            if(Suspended16(team,year))return Array.Empty<Fixture>();
            if(Nhl82.Is(team))return Fixtures82(team,year);
            var field=FieldFor7(year);
            if(!Lower7(team,year))return Schedule(year);
            if(field?.Custom!=true)
                return VhlSource41.Dates.Select(r=>VhlFixture41(r,year)).Where(g=>g.Home==Registry7.VId(team)||g.Away==Registry7.VId(team))
                    .Select(g=>new Fixture{Day=g.Day,Home=Registry7.VSlot(g.Home),Away=Registry7.VSlot(g.Away)}).OrderBy(g=>g.Day).ToArray();
            return field.Lower.Where(d=>d.Home==team||d.Away==team)
                .Select(d=>new Fixture{Day=August(year)+d.Day,Home=d.Home,Away=d.Away}).ToArray();
        }

        internal TableRow ClubRow7(int t,int y)
        {
            if(Suspended16(t,y))return new TableRow{Club=t};
            if(Nhl82.Is(t))return NhlStandings82(y).Single(r=>r.Club==t);
            if(!Lower7(t,y))return Standings(y).Single(r=>r.Club==t);
            var row=VhlTable(y).Single(r=>r.Id==Registry7.VId(t));
            return new TableRow{Club=t,Played=row.Games,Points=row.Points,For=row.For,Against=row.Against,Wins=row.Wins};
        }

        internal int PlayingV7(Player p) => p.AffiliateId>0?p.AffiliateId:Registry7.VId(p.Team);

        bool Reserved7(int home)
        {
            var s=FieldFor7();
            if(s?.Custom!=true || (home!=0 && home!=21))return false;
            int venue=Calendar7.Venue(s,home);
            return Games.Any(m=>m.Day==Day && m.Stage>0 && Calendar7.Venue(s,m.Home)==venue) ||
                VhlGames.Any(g=>g.Day==Day && Calendar7.Venue(s,Registry7.VSlot(g.Home))==venue);
        }

        internal IEnumerable<Player> LowerRoster7(int id)
        {
            int t=Registry7.VSlot(id);
            if(Offices7.Contains(t))
                return Players.Where(p=>p.Team==t && !p.Retired && !p.InSystem).Concat(Farm.Where(p=>p.AffiliateId==id && !p.Retired));
            return VhlPlayers41().Where(p=>p.AffiliateId==id);
        }

        internal IEnumerable<VhlGame> LowerCalendar7(int year)
        {
            var s=FieldFor7(year);
            if(s==null)return Enumerable.Empty<VhlGame>();
            return s.Lower.Select(f=>new VhlGame{Year=year,Day=August(year)+f.Day,Home=Registry7.VId(f.Home),Away=Registry7.VId(f.Away)});
        }

        internal void FinishLower7(VhlGame g)
        {
            if(World73 && !g.Forfeit24 && g.Day==Day)RecordFarmRoles427(g,Farm,false);
            int home=Registry7.VSlot(g.Home),away=Registry7.VSlot(g.Away);
            if(!g.Forfeit24 && Offices7.Contains(home) && Day>Accounts[home].LastGate)
            {
                var receipt=Gate(home,away,Day,g.Stage+1,g.A>g.B,scale:.72);
                FinishGate6(home,away,g.Stage+1,receipt);
                receipt.Description="ВХЛ · "+Hockey.Clubs[away];
                Post(home,receipt);AfterGate(home,receipt,g.A>g.B);
                Accounts[home].LastGate=Day;
                if(!Alternative7(home))Building(home).Condition=Math.Max(30,Building(home).Condition-.16);
            }
            // In a three-league world PlanTrip already posted travel when the
            // next venue was confirmed, including a trip between two road games.
            if(!World73 && g.Stage>0 && Offices7.Contains(away))RecordTrip(away,away,home);
            if(Managed(home) || Managed(away))
            {
                string score=Hockey.Clubs[home]+"   "+g.A+":"+g.B+(g.Extra?" ОТ":"")+"   "+Hockey.Clubs[away];
                if(g.Forfeit24)score+=" · технический результат · "+g.Reason15;
                Log("ВХЛ · "+score);
                foreach(int participant in new[]{home,away})MailTo(participant,"ВХЛ",g.Stage==0?"Регулярный чемпионат":StageName(g.Stage+1),
                    score+"\r\nПротоколы и таблица доступны в календаре ВХЛ.",Day);
            }
            if(g.Stage==4)CloseLower86(g);
        }

        internal long AdvanceDeduction7(int t)
        {
            if(Active65 || Starting65 || t<Registry7.First || Leagues==null)return 0;
            if(World73)return SeasonYear==2026?120*Million:0;
            return Leagues.Seasons.FirstOrDefault(x=>x.K.Contains(t))?.Year==SeasonYear ? 120*Million:0;
        }
    }
}
