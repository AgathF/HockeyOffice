using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Arena
    {
        internal readonly string City,Name;
        internal readonly int Seats,Zone,Ticket,Condition,LandPrice;
        internal readonly double Demand;
        internal static readonly Arena[] All=LeagueData.ReadRows("Arenas.csv").OrderBy(r=>int.Parse(r[0])).Select(r=>new Arena(r)).ToArray();
        Arena(string[] row){
            City=row[1];Name=row[2];Seats=int.Parse(row[3]);Zone=int.Parse(row[4]);
            Ticket=int.Parse(row[5]);Demand=LeagueData.Number(row[6]);Condition=int.Parse(row[7]);LandPrice=int.Parse(row[8]);
        }
    }

    public partial class Player
    {
        // Local clock minus the player's adapted clock, in hours. Reverse trips cancel only unadapted hours.
        public double ClockGap,RoadFatigue;
        internal int Origin {get{return LocationClub<0?Team:LocationClub;}}
        internal double GapAt(int venue){
            if(venue<0||Origin<0)return ClockGap;
            return ClockGap+Arena.All[venue].Zone-Arena.All[Origin].Zone;
        }
        internal double EfficiencyAt(int venue){
            return Efficiency(Career.Trip(this,venue),GapAt(venue));
        }
        internal double ActionFit(int venue){
            // Team goal rates include the full travel penalty already. Use only a fraction again
            // on repeated actions, or a single long flight is compounded across an entire possession.
            double baseFit=Efficiency(-Math.Min(Fatigue,RoadFatigue),0);
            return baseFit+.20*(EfficiencyAt(venue)-baseFit);
        }
        internal static double ClockPenalty(double gap){
            return Math.Min(.023,Math.Abs(gap)*.0026);
        }
        internal void Relocate(int venue){
            double added=Math.Min(100-Fatigue,Career.Trip(this,venue));
            RoadFatigue=Math.Min(Fatigue,RoadFatigue)+added;
            Fatigue+=added;
            ClockGap=GapAt(venue);LocationClub=venue;
        }
        internal void Acclimate(){
            RoadFatigue=Math.Max(0,RoadFatigue-8);
            ClockGap=Math.Sign(ClockGap)*Math.Max(0,Math.Abs(ClockGap)-1);
        }
        internal string JetLagText(){
            return Math.Abs(ClockGap)<.01?"Адаптирован":Math.Abs(ClockGap).ToString("0.#")+" ч · −"+ClockPenalty(ClockGap).ToString("P1");
        }
    }
    public partial class Career
    {
        internal Fixture NextStop(int team){
            var next=Schedule(SeasonYear).FirstOrDefault(f=>(f.Day>Day || PendingFixtures && f.Day==Day) && (f.Home==team||f.Away==team));
            if(next!=null)return next;
            var pair=Series.FirstOrDefault(x=>x.Champion()<0 && (x.Home==team||x.Away==team));
            if(pair==null)return null;
            return new Fixture{Day=pair.NextDay(),Home=pair.Venue(),Away=pair.Venue()==pair.Home?pair.Away:pair.Home};
        }
        internal static int OvernightVenue(int team,int from,Fixture next,int day){
            if(next==null||next.Home==team)return team;
            int until=next.Day-day;
            if(until<=2)return next.Home;
            // Keep the team on the road between nearby away fixtures instead of flying home twice.
            if(from!=team && until<=4 && LeagueData.Distance(from,next.Home)<
                .8*(LeagueData.Distance(from,team)+LeagueData.Distance(team,next.Home)))return next.Home;
            return team;
        }
        void PlanTrip(int team){
            var group=Players.Where(p=>p.Team==team && p.ReturnDay<=Day+1).ToArray();
            if(group.Length==0)return;
            int from=group.GroupBy(x=>x.Origin).OrderByDescending(g=>g.Count()).First().Key;
            int stop=OvernightVenue(team,from,NextStop(team),Day);
            RoadNight(team,stop);
            foreach(var p in group){
                double before=p.RoadFatigue,km=LeagueData.Distance(p.Origin,stop);
                p.Relocate(stop);
                if(km<400)continue;
                double change=(p.RoadFatigue-before)*new[]{0,.25,-.22}[Accounts[team].Transport];
                change=Math.Min(change,100-p.Fatigue);
                p.RoadFatigue=Math.Max(0,p.RoadFatigue+change);p.Fatigue=Math.Max(0,p.Fatigue+change);
            }
            if(from!=stop && LeagueData.Distance(from,stop)>5)RecordTrip(team,from,stop);
        }
    }
}
