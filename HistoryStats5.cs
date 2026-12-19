using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // The accumulator is read only after the referee has confirmed the goal.
    // No RNG, possession changes or line selection. Penalty shots and shootouts
    // do not award plus/minus. A power-play goal counts for neither side.
    public partial class MatchPlayer
    {
        internal int Balance5;
    }
    public partial class PeriodGame
    {
        internal static void Goal5(int side,MatchPlayer[][] onIce,bool advantage)
        {
            if(advantage)return;
            for(int s=0;s<2;s++)
                if(onIce[s]!=null)foreach(var p in onIce[s])if(!p.Goalie)p.Balance5+=s==side?1:-1;
        }
    }

    // Only the statistic absent from G1.2 needs its own seasonal accumulator.
    public sealed class Balance5
    {
        [XmlAttribute] public string Id;
        [XmlAttribute] public int Year,Team,Stage,Games,Value;
        internal string Key { get {return Year+"/"+Team+"/"+Stage+"/"+Id;} }
    }

    public partial class Career
    {
        [XmlArrayItem("B")] public List<Balance5> Balances5=new List<Balance5>();
        public int LastGame5, HistoryStart5=-1;
        private Dictionary<string,Balance5> plusIndex5;
        internal void RecordGame5(PeriodGame m)
        {
            if(m.Stage<=0 || m.Forfeit || m.Period!=3 || Games.Count<=LastGame5 || Games.Last()!=m)return;
            LastGame5=Games.Count;
            if(plusIndex5==null)plusIndex5=Balances5.ToDictionary(b=>b.Key);
            foreach(var p in m.Squad.Where(p=>p.Played && !p.Goalie))
            {
                var b=new Balance5 {Year=SeasonYear,Team=m.TeamAt(p.Side),Stage=Math.Min(2,m.Stage),Id=p.Id};
                Balance5 row;
                if(!plusIndex5.TryGetValue(b.Key,out row)){row=b;Balances5.Add(row);plusIndex5.Add(row.Key,row);}
                row.Games++;
                row.Value+=p.Balance5;
            }
        }
        // Per-career transient cache. Old seasons never need to replay frames or
        // read skills. Invalidate the live season on the next official result.
        private readonly Dictionary<int,YearStats5> stats5=new Dictionary<int,YearStats5>();
        internal YearStats5 Stats5(int year)
        {
            YearStats5 stats;
            if(!stats5.TryGetValue(year,out stats) || year>=SeasonYear && (stats.Size!=Games.Count || stats.Day!=Day || stats.Juniors!=JuniorGames41.Count || stats.Minors!=VhlGames.Count))
                stats5[year]=stats=new YearStats5(this,year);
            return stats;
        }
        internal IEnumerable<int> Years5()
        {
            return PastSeasons.Select(b=>b.Year).Concat(new[]{SeasonYear}).Distinct().OrderByDescending(y=>y);
        }
    }

    // Both feeder leagues use a single keeper per side. Old seasons have
    // no per-game decisions, so show them only with complete coverage.
    public sealed class GoalieLog5
    {
        [XmlAttribute] public int Games,Wins,Clean;
        internal static void Record(ref GoalieLog5 log,bool won,int allowed)
        {
            if(log==null)log=new GoalieLog5();
            log.Games++;if(won)log.Wins++;if(allowed==0)log.Clean++;
        }
    }

    internal sealed class Line5
    {
        internal int Year,Team,Stage,Games,Goals,Assists,Seconds,Shots,Pim,Power,Kill,PPG,SHG,Hits,Steals;
        internal int Starts,Wins,Saves,Against,Shutouts,Plus,Tracked,ClubWins,Age,GoalieGames;
        internal string League,Id,Name,Role,TeamName;
        internal bool Goalie {get{return Role=="Вратарь";}}
        internal bool Defence {get{return Role=="Защитник";}}
        internal int Points {get{return Goals+Assists;}}
        internal int Faced {get{return Saves+Against;}}
        internal double SaveRate {get{return (double)Saves/Math.Max(1,Faced);}}
        internal double Per60(int value) {return 3600.0*value/Math.Max(1,Seconds);}
        internal string StageName {get{return Stage==1?"Регулярка":"Плей-офф";}}
        internal string Rate {get{return Faced>0?(SaveRate*100).ToString("F2")+"%":"—";}}
        internal string Gaa {get{return Seconds>0?Per60(Against).ToString("F2"):"—";}}
        internal string PM {get{return Tracked==Games && Games>0?Plus.ToString("+0;-0;0"):"—";}}
        internal string Result {get{return Goalie?Rate+" ОБ  ·  КН "+Gaa:Points+" очк. ("+Goals+" + "+Assists+")";}}
        internal string Label {get{return Name+"  ·  "+Result;}}
        internal string Key {get{return Year+"/"+Team+"/"+Stage+"/"+Id;}}
        internal static Line5 Combine(IEnumerable<Line5> lines)
        {
            var a=lines.First();
            var r=new Line5 {Year=a.Year,Stage=a.Stage,Team=-1,TeamName="Итого",League=a.League,Id=a.Id,Role=a.Role,Age=a.Age,Name=a.Name};
            foreach(var x in lines)
            {
                r.Games+=x.Games;r.Goals+=x.Goals;r.Assists+=x.Assists;r.Seconds+=x.Seconds;r.Shots+=x.Shots;
                r.Pim+=x.Pim;r.Power+=x.Power;r.Kill+=x.Kill;r.PPG+=x.PPG;r.SHG+=x.SHG;r.Hits+=x.Hits;r.Steals+=x.Steals;
                r.GoalieGames+=x.GoalieGames;r.Starts+=x.Starts;r.Wins+=x.Wins;r.Saves+=x.Saves;r.Against+=x.Against;r.Shutouts+=x.Shutouts;
                r.Plus+=x.Plus;r.Tracked+=x.Tracked;r.ClubWins+=x.ClubWins;
                if(x.Seconds>=a.Seconds)a=x;
            }
            // Dominant club only for the award caption. Never write an extra
            // total row back into the set of stints.
            r.Team=a.Team;
            return r;
        }
        internal void Add(MatchPlayer p,bool won,bool start,bool finish,bool solo,bool clean)
        {
            Games++;Goals+=p.Goals;Assists+=p.Assists;Shots+=p.Shots;Pim+=p.Minutes;Seconds+=p.IceSeconds;
            Power+=p.PowerSeconds;Kill+=p.KillSeconds;PPG+=p.PPG41;SHG+=p.SHG41;Hits+=p.BodyChecks;Steals+=p.Takeaways;
            if(won)ClubWins++;
            if(!p.Goalie)return;
            GoalieGames++;Against+=p.Against;Saves+=p.Saves;
            if(start)Starts++;
            if(finish && won)Wins++;
            if(solo && clean && p.Against==0 && p.IceSeconds>0)Shutouts++;
        }
    }

    internal sealed class YearStats5
    {
        internal readonly int Size,Year,Day,Juniors,Minors;
        internal readonly List<Line5> Rows=new List<Line5>();
        internal readonly List<Record5> Best=new List<Record5>();
        internal readonly List<Record5> NorthBest82=new List<Record5>();
        internal readonly List<Line5> Totals;
        internal readonly List<Coach5> Coaches;
        internal readonly List<Coach5> NorthCoaches82;
        internal readonly Dictionary<int,string> Clubs;
        internal readonly TableRow[] Table;
        internal readonly List<CupSeries> Series;
        internal CupSeries Final {get{return Series.FirstOrDefault(x=>x.Stage==5 && x.Champion()>=0);}}
        internal YearStats5(Career c,int year)
        {
            Year=year;Size=c.Games.Count;Day=c.Day;Juniors=c.JuniorGames41.Count;Minors=c.VhlGames.Count;
            var saved=c.Seasons5.FirstOrDefault(x=>x.Year==year && x.League==History5.K);
            Clubs=c.Khl7(year).ToDictionary(t=>t,t=>saved?.Clubs.FirstOrDefault(x=>x.Team==t)?.Name??History5.Club(t));
            Table=c.Standings(year);
            Series=c.Bracket(year);
            var people=History5.People(c);
            var players=new Dictionary<string,Line5>();
            var coaches=new Dictionary<string,Coach5>();
            var records=new Records5(year);
            var northRecords=new Records5(year);
            var northClubs=Nhl82.Teams.ToDictionary(t=>t,History5.Club);
            foreach(var m in c.SeasonMatches(year).Where(g=>g.Stage>0 && g.Period==3))
            {
                int stage=Math.Min(2,m.Stage);
                if(m.Forfeit)continue;
                // SummaryRoster maps the compact G1 table, never opens a replay.
                var roster=m.SummaryOnly?m.SummaryRoster():m.Squad;
                bool nhl=Nhl82.Is(m.Home);
                var competition=nhl?northRecords:records;
                var names=nhl?northClubs:Clubs;
                competition.Game(m,names);
                for(int s=0;s<2;s++)
                {
                    bool won=m.Score[s]>m.Score[1-s];
                    int t=m.TeamAt(s);
                    var keepers=roster.Where(p=>p.Played && p.Goalie && p.Side==s).ToArray();
                    string coach=m.MatchCoaches?.ElementAtOrDefault(s);
                    if(!string.IsNullOrWhiteSpace(coach))
                    {
                        string key=t+"/"+coach;
                        Coach5 v;
                        if(!coaches.TryGetValue(key,out v))coaches[key]=v=new Coach5{Name=coach,Team=t};
                        v.Games++;
                        if(won){v.Wins++;if(stage==2)v.CupWins++;}
                        if(m.Stage==5 && won)v.FinalWins++;
                    }
                    foreach(var p in roster)
                    {
                        if(!p.Played || p.Side!=s || string.IsNullOrEmpty(p.Id))continue;
                        string key=t+"/"+stage+"/"+p.Id;
                        Line5 row;
                        if(!players.TryGetValue(key,out row))
                        {
                            Player person;
                            people.TryGetValue(p.Id,out person);
                            players[key]=row=new Line5 {Year=year,Stage=stage,Team=t,TeamName=names[t],League=nhl?History5.N:History5.K,
                                Id=p.Id,Name=p.Name??person?.Name??p.Id,Role=p.Goalie?"Вратарь":p.Defender?"Защитник":"Нападающий",
                                Age=person?.BirthYear>0?year-person.BirthYear:0};
                        }
                        row.Add(p,won,keepers.FirstOrDefault()==p,keepers.LastOrDefault()==p,keepers.Length==1,
                            m.Score[1-s]==0 || m.Shootout && m.Score[1-s]==1 && !won);
                        competition.Player(m,p,row);
                    }
                }
            }
            foreach(var b in c.Balances5.Where(b=>b.Year==year))
            {
                Line5 r;
                if(players.TryGetValue(b.Team+"/"+b.Stage+"/"+b.Id,out r)){r.Tracked=b.Games;r.Plus=b.Value;}
            }
            Rows.AddRange(players.Values);
            Coaches=coaches.Values.Where(v=>!Nhl82.Is(v.Team)).ToList();
            NorthCoaches82=coaches.Values.Where(v=>Nhl82.Is(v.Team)).ToList();
            Best.AddRange(records.Leaders);
            NorthBest82.AddRange(northRecords.Leaders);
            foreach(var v in c.VhlStats.Where(v=>v.Year==year))
                Rows.Add(Minor(History5.V,v.Id,v.Name,v.Position,v.Team,v.Stage,v.Games,v.Minutes,v.Goals,v.Assists,v.Shots,v.Against,v.Decisions5,people));
            foreach(var j in c.JuniorStats41.Where(j=>j.Year==year))
                Rows.Add(Minor(History5.M,j.Id,j.Name,j.Position,j.Team,j.Stage,j.Games,j.Minutes,j.Goals,j.Assists,j.Shots,j.Against,j.Decisions5,people));
            Totals=Rows.GroupBy(x=>new{x.Id,x.League,x.Stage}).Select(g=>Line5.Combine(g)).ToList();
        }
        Line5 Minor(string league,string id,string name,string role,int team,int stage,int games,int mins,int goals,int assists,int shots,int against,GoalieLog5 log,Dictionary<string,Player> people)
        {
            Player p;
            people.TryGetValue(id,out p);
            return new Line5{Year=Year,League=league,Id=id,Name=name,Role=role,Team=team,Age=p?.BirthYear>0?Year-p.BirthYear:0,
                TeamName=league==History5.V?Affiliate.NameOf(team):History5.School(team),Stage=stage==0?1:2,Games=games,
                Seconds=mins*60,Goals=goals,Assists=assists,Shots=role=="Вратарь"?0:shots,Saves=role=="Вратарь"?shots-against:0,Against=against,
                GoalieGames=log?.Games??0,Starts=log?.Games??0,Wins=log?.Wins??0,Shutouts=log?.Clean??0};
        }
        internal IEnumerable<Line5> Leaders(int stage)
        {
            return Totals.Where(x=>x.League==History5.K && x.Stage==stage && !x.Goalie && x.Points>0)
                .OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).ThenBy(x=>x.Games).ThenBy(x=>x.Id,StringComparer.Ordinal);
        }
    }

    internal sealed class Coach5
    {
        internal string Name;
        internal int Team,Games,Wins,CupWins,FinalWins;
        internal double Merit {get{return 100.0*Wins/Math.Max(1,Games)+CupWins*2+Math.Min(10,Games*.13);}}
    }
}
